"""Explicit build-time download of public, pinned runtime files. No app data is read."""
from __future__ import annotations

import argparse
from contextlib import contextmanager
import hashlib
import json
from pathlib import Path, PurePosixPath
import shutil
import tempfile
import time
import urllib.error
import urllib.request
import zipfile

ROOT = Path(__file__).resolve().parents[1]
MODEL = "https://huggingface.co/tencent/Hy-MT2-1.8B-GGUF/resolve/6c541cd9ceb0f6ae60efb2c29fb597a498203db1/"
OCR = ROOT / "tools/ocr-models.json"
ARCHIVES = (
    ("https://github.com/ggml-org/llama.cpp/releases/download/b13435/llama-b13435-bin-win-cpu-x64.zip",
     "370cb8d2d0c1735a5fb83eec6d4a6916f39566b9fbb864baee9f0d409b47189c", False),
    ("https://github.com/microsoft/onnxruntime/releases/download/v1.32.0/onnxruntime-win-x64-1.32.0.zip",
     "aaa1d04fcf86bd31e84b90bc0cbde80e632bd0720dcc5d8ba05c4fe45c09d127", True),
)
BLOCK = 1024 * 1024


def hashes() -> dict[str, str]:
    result = {}
    for line in (ROOT / "src/Resources/runtime.sha256").read_text(encoding="ascii").splitlines():
        digest, name = line.split("  ", 1)
        if name in result or not name.isascii() or not name.replace(".", "").replace("_", "").replace("-", "").isalnum():
            raise ValueError("Invalid file name")
        result[name] = digest
    return result


def verify(path: Path, expected: str) -> None:
    value = hashlib.sha256()
    with path.open("rb") as stream:
        for data in iter(lambda: stream.read(BLOCK), b""):
            value.update(data)
    if value.hexdigest() != expected:
        raise ValueError(f"Failed SHA-256 check: {path.name}")


@contextmanager
def download(url: str, expected: str, parent: Path):
    with tempfile.TemporaryDirectory(dir=parent) as scratch:
        path = Path(scratch) / "download"
        if not url.startswith("https://"):
            raise ValueError("HTTPS required")
        for attempt in range(3):
            address = url + ("?download=true" if attempt == 1 and url.startswith("https://huggingface.co/") else "")
            req = urllib.request.Request(address, headers={"User-Agent": "HuanYi-builder/1.8"})
            try:
                with urllib.request.urlopen(req, timeout=120) as response, path.open("wb") as out:
                    if not response.geturl().startswith("https://"):
                        raise ValueError("Unexpected download protocol")
                    shutil.copyfileobj(response, out, length=BLOCK)
                break
            except (urllib.error.URLError, TimeoutError, ConnectionError):
                if attempt == 2:
                    raise
                time.sleep(2 ** attempt)
        verify(path, expected)
        yield path


def unpack(archive: Path, ort: bool, dest: Path, remaining: dict[str, str]) -> None:
    with zipfile.ZipFile(archive) as package:
        for entry in package.infolist():
            name = PurePosixPath(entry.filename.replace("\\", "/"))
            key = name.name
            if ort:
                if name.as_posix() != "onnxruntime-win-x64-1.32.0/lib/onnxruntime.dll":
                    continue
                key = "HuanYiOnnx.dll"
            if key not in remaining or not key.endswith(".dll"):
                continue
            path = dest / key
            with package.open(entry) as src, path.open("xb") as out:
                shutil.copyfileobj(src, out, length=BLOCK)
            verify(path, remaining.pop(key))


def labels(config: Path) -> bytes:
    # Only the one-code-point list at the end of the pinned configurations is
    # accepted. The original file has already been authenticated by SHA-256.
    data = config.read_text(encoding="utf-8").split("  character_dict:\n")
    if len(data) != 2:
        raise ValueError("Missing OCR character table")
    characters = []
    for line in data[1].splitlines():
        if not line.startswith("  - "):
            raise ValueError("Unexpected table format")
        item = line[4:]
        if len(item) > 1 and item.startswith("'") and item.endswith("'"):
            item = item[1:-1].replace("''", "'")
        if len(item) != 1:
            raise ValueError("Unexpected character entry")
        characters.append(item)
    return ("\n".join(characters) + "\n").encode("utf-8")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("target", type=Path, help="A new directory for the runtime")
    args = parser.parse_args()
    dest = args.target.resolve()
    if dest.exists():
        raise FileExistsError("Specify a new directory")
    dest.parent.mkdir(parents=True, exist_ok=True)
    remaining = hashes()
    sources = json.loads(OCR.read_text(encoding="utf-8"))
    with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
        work = Path(tmp)
        folder = work / "components"
        folder.mkdir()
        for url, expected, ort in ARCHIVES:
            print("Checking native dependencies")
            with download(url, expected, work) as path:
                unpack(path, ort, folder, remaining)
        for name, expected in remaining.items():
            if name.endswith(".gguf"):
                url, raw_digest = MODEL + name, expected
            elif name in sources:
                spec = sources.pop(name)
                url, raw_digest = spec["url"], spec["sha256"]
            else:
                raise ValueError(f"Missing archive entry: {name}")
            print(f"Fetching and verifying {name}", flush=True)
            with download(url, raw_digest, work) as path:
                if url.endswith("/inference.yml"):
                    (folder / name).write_bytes(labels(path))
                else:
                    path.rename(folder / name)
                verify(folder / name, expected)
        if sources:
            raise ValueError("Unused OCR source")
        folder.rename(dest)
    print("Verified all files")


if __name__ == "__main__":
    main()
