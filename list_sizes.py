#!/usr/bin/env python3
"""Print the size of each sub‑folder under Packed/minified.

Run with:
    python list_sizes.py
"""

import pathlib

root = pathlib.Path("Packed/minified")
for d in root.iterdir():
    if not d.is_dir():
        continue
    total = sum(p.stat().st_size for p in d.rglob('*'))
    print(f"{d.name}: {total/1024:.2f} KB")
