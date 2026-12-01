#!/usr/bin/env python3
"""Loss‑less conversion of LevelBank JSON files.

The script reads every ``*.json`` file in the supplied source directory,
serialises them into a single binary blob using :mod:`json` (with minimal
whitespace) and compresses that blob with either zstandard (if installed)
or the standard library :mod:`zlib`.  The resulting file is written as
``<folder_name>.zst`` in the output directory.

Usage example for the 5×5 boards:

    python convert_levels.py \
        --src "Data/LevelBanks - Copy/progression-v2/5x5-relief-2a-6types" \
        --out Packed

The script is intentionally lightweight – it requires only the standard
library, but will automatically use zstandard for a better compression
ratio if that dependency is available.
"""

from __future__ import annotations

import argparse
import json
import os
import sys
import zlib
from pathlib import Path

try:  # Optional, better compression if the user has it installed.
    import zstandard as zstd
except Exception:  # pragma: no cover - fall back to zlib
    zstd = None


def gather_json_files(src_dir: Path) -> list[Path]:
    """Return a sorted list of absolute paths to ``*.json`` files.

    Parameters
    ----------
    src_dir:
        Directory containing the level JSON files.
    """
    if not src_dir.is_dir():
        raise FileNotFoundError(f"Source directory does not exist: {src_dir}")
    return sorted([p for p in src_dir.iterdir() if p.suffix.lower() == ".json"])


def load_boards(json_paths: list[Path]) -> list[dict]:
    """Load each JSON file into a Python dict.

    The function preserves the exact data from the original files; no
    transformations are performed.
    """
    boards = []
    for path in json_paths:
        try:
            with path.open("r", encoding="utf-8") as fp:
                boards.append(json.load(fp))
        except Exception as exc:  # pragma: no cover - defensive
            print(f"⚠️  Skipping {path}: {exc}", file=sys.stderr)
    return boards


def pack_and_compress(boards: list[dict]) -> bytes:
    """Serialize *boards* to JSON and compress.

    The JSON string is produced with ``separators=(',', ':')`` so that no
    unnecessary whitespace is included.  The resulting UTF‑8 bytes are then
    compressed with zstandard if available, otherwise with the standard
    library :func:`zlib.compress`.
    """
    json_bytes = json.dumps(boards, separators=(',', ':')).encode("utf-8")
    if zstd:
        compressor = zstd.ZstdCompressor()
        return compressor.compress(json_bytes)
    # Fallback to zlib – good enough for a proof‑of‑concept.
    return zlib.compress(json_bytes, level=9)


def write_output(blob: bytes, out_dir: Path, folder_name: str) -> None:
    """Write *blob* to ``<out_dir>/<folder_name>.zst``.

    The file extension is always ``.zst`` for consistency – even if zlib
    was used internally.
    """
    out_dir.mkdir(parents=True, exist_ok=True)
    out_path = out_dir / f"{folder_name}.zst"
    with out_path.open("wb") as fp:
        fp.write(blob)
    # Use plain ASCII for compatibility with all terminals.
    print(f"Packed {len(blob)} bytes -> {out_path}")


def main() -> None:  # pragma: no cover - entry point
    parser = argparse.ArgumentParser(description="Convert LevelBank JSON to loss‑less binary.")
    parser.add_argument("--src", required=True, help="Source folder containing the .json files")
    parser.add_argument("--out", default="Packed", help="Output directory for the .zst file")
    args = parser.parse_args()

    src_dir = Path(args.src).resolve()
    out_dir = Path(args.out).resolve()
    folder_name = src_dir.name

    json_paths = gather_json_files(src_dir)
    if not json_paths:
        print("❌  No JSON files found in source folder.", file=sys.stderr)
        sys.exit(1)

    boards = load_boards(json_paths)
    blob = pack_and_compress(boards)
    write_output(blob, out_dir, folder_name)


if __name__ == "__main__":  # pragma: no cover - script execution
    main()
