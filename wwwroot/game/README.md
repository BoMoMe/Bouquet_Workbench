# Bloomline web game

The static game lives in wwwroot/game. Run python -m http.server 5192 --bind 127.0.0.1 --directory wwwroot from the Workbench root, then open http://127.0.0.1:5192/game/. Use another port if the Workbench server is already running.

The provisional set contains three tutorials, twelve regular MG puzzles and twelve from the visible-partner bud trial. The sequence and content live in levels.json. The standalone game uses matching shapes and the Workbench cut rules, with browser-local saves, undo and reset. Each file is served relative to the game directory so it works at a GitHub Pages repository subpath.

For GitHub Pages, push the source to the chosen repository. In Settings > Pages choose GitHub Actions, then run Publish Bloomline from Actions. The workflow publishes only wwwroot/game. To publish from a separate site-only repository instead, use the contents of that folder as its root and select Deploy from a branch in Pages settings.
