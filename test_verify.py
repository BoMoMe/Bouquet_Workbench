#!/usr/bin/env python3
"""Simple verification that the conversion is loss‑less.

Run with:

    python test_verify.py "Data/LevelBanks - Copy/progression-v2/5x5-relief-2a-6types"
"""

import json
import sys
from pathlib import Path

try:
    import zstandard as zstd  # type: ignore
except Exception:  # pragma: no cover - fallback to zlib
    zstd = None  # type: ignore[assignment]
    import zlib


def main(src_dir: str) -> None:
    src_path = Path(src_dir).resolve()
    packed_file = Path("Packed") / f"{src_path.name}.zst"
    if not packed_file.is_file():
        print(f"❌  Packed file not found: {packed_file}")
        sys.exit(1)

    # Load the first board from the original JSON set
    orig_board_path = next(src_path.glob("*.json"))
    with orig_board_path.open("r", encoding="utf-8") as fp:
        orig_data = json.load(fp)

    # Decompress and parse the packed blob
    compressed_bytes = packed_file.read_bytes()
    if zstd:  # pragma: no cover - when available
        decompressed = zstd.ZstdDecompressor().decompress(compressed_bytes)
    else:
        decompressed = zlib.decompress(compressed_bytes)

    boards = json.loads(decompressed.decode("utf-8"))
    first_board = boards[0]

    if orig_data == first_board:
        print("Verification succeeded – the first board matches exactly.")
    else:
        print("❌  Mismatch between original and packed data!")
        sys.exit(1)


if __name__ == "__main__":  # pragma: no cover - script entry
    if len(sys.argv) != 2:
        print("Usage: python test_verify.py <source_dir>")
        sys.exit(1)
    main(sys.argv[1])
