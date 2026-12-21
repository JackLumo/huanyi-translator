"""Build repeatable Windows distributions from explicit, versioned allowlists."""
from __future__ import annotations

import hashlib
import re
import shutil
import sys
import zipfile
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / "build"
RUNTIME = "离线组件"
MANIFEST = BUILD / "payload.tsv"
PINNED = ROOT / "src" / "Resources" / "runtime.sha256"
SOURCES = ROOT / "tools" / "files.txt"
BLOCK = 1024 * 1024


def digest(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(BLOCK), b""):
            h.update(chunk)
    return h.hexdigest()


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def check_file(path: Path) -> None:
    require(path.is_file() and not path.is_symlink(), f"Missing or linked input: {path.name}")


def source_files() -> dict[str, Path]:
    result = {}
    lines = SOURCES.read_text(encoding="utf-8").splitlines()
    require(lines == sorted(set(lines)), "Source list must be unique and sorted")
    for name in lines:
        require(re.fullmatch(r"[A-Za-z0-9._/-]+", name) is not None, "Invalid source name")
        parts = PurePosixPath(name).parts
        require(parts and not name.startswith("/") and ".." not in parts, "Invalid source path")
        path = ROOT / name
        check_file(path)
        require(path.resolve() == path and path.resolve().is_relative_to(ROOT), "Linked source directory")
        result[name] = path
    for scope in ("src", "tests", "tools", "docs", ".github", "licenses"):
        for path in (ROOT / scope).rglob("*"):
            if path.is_file() and "__pycache__" not in path.parts:
                require(path.relative_to(ROOT).as_posix() in result, f"Unlisted source: {path.name}")
    return result


def program_files(runtime: Path, source: dict[str, Path]) -> dict[str, Path]:
    files = {
        "HuanYi.exe": BUILD / "HuanYi.exe",
        "README.txt": source["docs/QUICKSTART.txt"],
        "LICENSE": source["LICENSE"],
        "SECURITY.md": source["SECURITY.md"],
        "runtime.sha256": PINNED,
        RUNTIME + "/常用短语.txt": source["docs/phrases.example.txt"],
    }
    check_file(files["HuanYi.exe"])
    files.update({k: v for k, v in source.items() if k.startswith("licenses/")})
    for line in PINNED.read_text(encoding="ascii").splitlines():
        expected, name = line.split("  ", 1)
        require(re.fullmatch(r"[a-zA-Z0-9._-]+", name) is not None, "Invalid runtime name")
        candidate = runtime / name
        check_file(candidate)
        require(digest(candidate) == expected, f"Unexpected runtime file: {name}")
        files[RUNTIME + "/" + name] = candidate
    return dict(sorted(files.items()))


def manifest(files: dict[str, Path]) -> bytes:
    return "".join(f"{digest(p)}\t{p.stat().st_size}\t{n}\n" for n, p in files.items()).encode()


def archive(path: Path, files: dict[str, Path]) -> None:
    # Storing all entries avoids compression library variation between builders.
    with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_STORED) as out:
        for name, src in files.items():
            entry = zipfile.ZipInfo(name, date_time=(2026, 1, 1, 0, 0, 0))
            entry.create_system = 0
            entry.external_attr = 0x20
            entry.file_size = src.stat().st_size
            with src.open("rb") as stream, out.open(entry, "w") as target:
                shutil.copyfileobj(stream, target, length=BLOCK)


def main() -> None:
    action, runtime, *extra = sys.argv[1:]
    require(action in {"prepare", "bundle"}, "Use Package.ps1")
    source = source_files()
    program = program_files(Path(runtime), source)
    verified = manifest(program)
    if action == "prepare":
        MANIFEST.write_bytes(verified)
        return
    require(verified == MANIFEST.read_bytes(), "Release inputs changed during compilation")
    version = re.search(r'AssemblyVersion\("(\d+\.\d+\.\d+)\.0"\)', (ROOT / "src/Main.cs").read_text(encoding="utf-8"))
    require(version is not None, "Missing version")
    stem = "HuanYi-" + version.group(1)
    require(version.group(0) in source["tools/Launcher.cs"].read_text(encoding="utf-8"), "Launcher version mismatch")
    output = Path(extra[0]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    binary = output / (stem + "-win-x64.exe")
    portable = output / (stem + "-win-x64.zip")
    sources = output / (stem + "-source.zip")
    sums = output / "SHA256SUMS.txt"
    for path in (binary, portable, sources, sums):
        require(not path.is_symlink() and not path.exists(), "Use an empty output directory")
    with binary.open("xb") as dest:
        for path in (BUILD / "Launcher.exe", *program.values()):
            with path.open("rb") as src:
                shutil.copyfileobj(src, dest, length=BLOCK)
    archive(portable, program)
    archive(sources, source)
    hashes = [f"{digest(p)}  {p.name}\n" for p in (binary, portable, sources)]
    sums.write_bytes("".join(hashes).encode("ascii"))
    print(f"Packaged {len(program)} program files and {len(source)} source files")
    print("".join(hashes), end="")


if __name__ == "__main__":
    main()
