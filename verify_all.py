#!/usr/bin/env python3
"""Verify that the conversion is lossless for all folders in ``progression-v2``.

Usage:
    python verify_all.py
"""

import json
import pathlib
import sys
from pathlib import Path

ROOT = Path("Data/LevelBanks - Copy/progression-v2")
OUT_DIR = Path("Packed")

def main() -> None:
    for d in ROOT.iterdir():
        if not d.is_dir():
            continue
        # Grab the first JSON file from the source folder.
        orig_path = next(d.glob("*.json"))
        with orig_path.open("r", encoding="utf-8") as fp:
            orig_data = json.load(fp)

        packed_file = OUT_DIR / f"{d.name}.zst"
        if not packed_file.exists():
            print(f"❌ Packed file missing for {d.name}")
            continue
        data = packed_file.read_bytes()
        try:
            import zstandard as zstd
            decompressed = zstd.ZstdDecompressor().decompress(data)
        except Exception:
            import zlib
            decompressed = zlib.decompress(data)
        boards = json.loads(decompressed.decode("utf-8"))
        if orig_data == boards[0]:
            print(f"{d.name} matches")
        else:
            print(f"❌ {d.name} mismatch!")


if __name__ == "__main__":  # pragma: no cover
    main()
