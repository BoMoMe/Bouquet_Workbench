# Bloomline web game

The static game lives in wwwroot/game. Run python -m http.server 5192 --bind 127.0.0.1 --directory wwwroot from the Workbench root, then open http://127.0.0.1:5192/game/. Use another port if the Workbench server is already running.

The default campaign uses four introductory puzzles, then generates certified boards locally in a Web Worker. It ports Unity's PrebuiltProgressionPolicy revision 1, including introduction limits, recovery scoring, challenge eligibility at level 25 and 7×7 eligibility at level 40. The browser generator uses reverse construction with longer blocker chains for harder families. It is a separate generator from MG. Each generated assignment is saved before play and retained on retry or reload. Timing excludes background time and overlays. Browser save namespaces keep campaign progress separate from the fixed showcase and lab.

Open ?mode=showcase for the 39 existing fixed puzzles, including the 24 two-bud boards. Open ?lab=split for the split-match experiment. The standalone game uses matching shapes and the Workbench cut rules, with browser-local saves, undo and reset. Each file is served relative to the game directory so it works at a GitHub Pages repository subpath.

For GitHub Pages, push the source to the chosen repository. In Settings > Pages choose GitHub Actions, then run Publish Bloomline from Actions. The workflow publishes only wwwroot/game. To publish from a separate site-only repository instead, use the contents of that folder as its root and select Deploy from a branch in Pages settings.
