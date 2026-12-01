#!/usr/bin/env python3
"""Generate a *minified* copy of the level‑bank JSON files.

The original `convert_levels.py` produced a compressed binary blob.  For
Android builds and for keeping a clean git history we just want the same
JSON data, but with all whitespace removed.

Usage:
    python minify_levels.py --src "Data/LevelBanks - Copy/progression-v2" \
                            --out "Packed/minified"

If no arguments are supplied it defaults to the paths used in this
repo.  The script preserves the folder hierarchy – every sub‑folder of
``src`` is recreated under ``out`` and each ``*.json`` file inside it
is rewritten with `separators=(',', ':')`.

The result can be committed to git; the files are plain text and do not
contain any compression artefacts, so diffing works as expected.
"""

from __future__ import annotations

import argparse
import json
import pathlib
import sys
from pathlib import Path

def minify_json(src: Path, dst: Path) -> None:
    """Copy a JSON file from *src* to *dst*, removing whitespace.

    The function reads the entire file into memory – it is fine for the
    ~100 KB size of each board – and writes the minified representation
    using ``json.dumps(..., separators=(',', ':'))``.
    """
    with src.open("r", encoding="utf-8") as fp:
        data = json.load(fp)
    dst.parent.mkdir(parents=True, exist_ok=True)
    with dst.open("w", encoding="utf-8", newline='') as fp:  # no newlines
        fp.write(json.dumps(data, separators=(',', ':')))


def process_folder(root_src: Path, root_dst: Path) -> None:
    """Recursively minify every JSON file in *root_src*.

    The folder structure is mirrored under *root_dst*.  Files that are
    not ``.json`` (e.g., a manifest.json) are copied verbatim – the
    manifest itself is left untouched because it contains useful
    metadata for the game.
    """
    for src in root_src.rglob("*.json"):
        # Preserve relative path inside the output tree
        dst = root_dst / src.relative_to(root_src)
        minify_json(src, dst)


def main() -> None:
    parser = argparse.ArgumentParser(description="Create a whitespace‑free copy of level JSON files.")
    parser.add_argument("--src", default="Data/LevelBanks - Copy/progression-v2", help="Source root folder")
    parser.add_argument("--out", default="Packed/minified", help="Output root folder (whitespace free)"
)
    args = parser.parse_args()

    src_root = Path(args.src).resolve()
    out_root = Path(args.out).resolve()
    if not src_root.is_dir():
        print(f"❌ Source folder does not exist: {src_root}", file=sys.stderr)
        sys.exit(1)

    process_folder(src_root, out_root)
    print(f"✅ Minified JSON written to {out_root}")


if __name__ == "__main__":  # pragma: no cover
    main()
