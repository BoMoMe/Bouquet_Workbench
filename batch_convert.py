#!/usr/bin/env python3
"""Batch runner for convert_levels.py.

Run from the repo root:

    python batch_convert.py

It will iterate over all sub‑directories of
``Data/LevelBanks - Copy/progression-v2`` and invoke ``convert_levels.py``
for each one, writing the output to ``Packed``.
"""

import pathlib
import subprocess
import sys

ROOT = pathlib.Path("Data/LevelBanks - Copy/progression-v2")
OUT_DIR = pathlib.Path("Packed")

def main() -> None:
    for d in ROOT.iterdir():
        if d.is_dir():
            print(f"Processing {d.name}")
            subprocess.run(
                [sys.executable, "convert_levels.py", "--src", str(d), "--out", str(OUT_DIR)],
                check=True,
            )


if __name__ == "__main__":  # pragma: no cover
    main()
