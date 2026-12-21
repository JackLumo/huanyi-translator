"""Rebuild the embedded language index from langdetect 1.0.9 profiles."""
from __future__ import annotations

import argparse
from collections import Counter
import json
import math
from pathlib import Path
import struct

CODES = "en fr es de pt it cs pl nl tr vi id tl ru uk ar fa ur hi mr".split()


def build(profiles: Path, output: Path) -> None:
    vocabulary: dict[str, list[int]] = {}
    for i, code in enumerate(CODES):
        data = json.loads((profiles / code).read_text(encoding="utf-8"))
        counts: Counter[str] = Counter()
        for token, n in data["freq"].items():
            if not 2 <= len(token) <= 3:
                continue
            term = token.lower()
            if all(ch.isalpha() or ch == " " for ch in term):
                counts[term] += n
        for term, count in counts.items():
            freq = count / data["n_words"][len(term) - 1]
            weights = vocabulary.setdefault(term, [0] * len(CODES))
            weights[i] = min(255, round(18 * math.log(1 + freq * 100000)))
    with output.open("xb") as stream:
        stream.write(struct.pack("<ii", len(CODES), len(vocabulary)))
        for term, weights in vocabulary.items():
            data = term.encode("utf-8")
            stream.write(bytes([len(data)]) + data + bytes(weights))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("profiles", type=Path, help="Path to langdetect/profiles")
    parser.add_argument("output", type=Path, help="New profiles.bin file")
    args = parser.parse_args()
    build(args.profiles, args.output)
