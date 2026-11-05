# Bouquet Workbench

Local .NET 8 + plain HTML/CSS/JS generation lab, independent of Unity. Run `Start.cmd` or `dotnet run`, then open http://127.0.0.1:5187. Loopback only; Ctrl+C stops it. No third-party frontend dependencies.

## Compare and tune

Choose method, profile, count (1–100), seed and node. **Advance seed** increments per card and updates the input after the batch; off holds it fixed. **Advance level / node** is independent because generation uses both. Turn both off to replay identical requests. Keep existing boards compares methods/settings side by side. Requests run sequentially per batch with two CPU jobs admitted globally; Stop retains completed cards.

Method tuning shows shared budgets and only that method's controls; each method retains its settings. Reset method tuning restores workbench defaults. Profiles are Easy, Medium, Hard, Free Flow and Cycle (node-based Easy→Medium→Hard). Enable node advancement to cycle within a batch. PushInsert and PrebuiltStyle intrinsically use Free Flow, so profile is disabled there and the previous choice retained for other methods. Spider Free Flow overrides solution constraints exactly as the MVP does. Invalid settings report errors; no silent relaxation.

## Timeline and play

Each card starts at the full board. The default timeline uses actual PushInsert generation history: empty → seed → endpoint push → insertion (repeated) → full board → recorded clearing solution. Timeline source can switch to final-group reconstruction. Previous, Next and scrubbing work across all phases. From empty / Original jump to checkpoints; Previous all / Next all above the comparison desk step every board together, stopping each at its own timeline boundaries and skipping busy boards.

Click two flowers to cut (straight horizontal/vertical/diagonal, empty gaps allowed). A manual cut truncates the future and starts your branch; Previous/Next undo/redo it. Reset history restores the recorded timeline. Actual history records only the accepted construction branch, not rejected trials or backtracking. Flower identities are displayed using their final assignment, although the algorithm assigns types after geometry. Push/insert coordinates are mapped into the final board orientation. Prebuilt and other methods without trace data explicitly use reconstructed final-group placements; their original push history is unknown. Older generated records acquire trace data when regenerated with their original request. Numbers supplement primitive colors for accessibility.

Check solvable uses the copied MVP solver with 100k nodes / 2 seconds. Results persist per board, exact cell state, solver revision and budget; repeated checks reuse them. BudgetExceeded means unknown, never unsolvable. Minimum is labelled only when proven. Solver supports square 5–7 only; other shapes explicitly report Unsupported.

## Corpus and durable analysis

All **2,600 boards / 28 packs** from the supplied BNS dump are under `Data/Boards/`: 650 each of 5×5, 6×5, 6×6 and 7×7. No 9×9 pack exists in this dump. Every recorded cut was replayed; every certificate clears its board. Original layouts/palette identities/order are retained without rotation or profile filtering.

Each JSON stores stable ID, source pack/level/SHA-256, fingerprint, width/height, row-major cells (0 empty), solution endpoints, certification, cached `analysis`, `findings`, and `solverResults`. `Data/prebuilt-index.json` is a compact inventory; `prebuilt-manifest.json` records source hashes and validation. The library UI loads a pack/range.

`geometry-v1` statistics include type counts, initial legal cuts, certificate direction counts, gaps, construction groups, dependency edges/depth and branching. They are calculated on extraction/generation and saved, not recomputed on every render. These dependencies are certificate-relative, not a proof of forced player order or difficulty. Extraction does not perform exhaustive search. Add observations under each card's Findings & saved statistics; Save finding appends to its JSON. Generated boards are stored too, retaining notes on repeated requests/layouts.

Re-extract with `python Tools/extract_prebuilt.py DUMP_ROOT`. Existing fingerprints are checked and annotations preserved. New analyses should include their version/conditions and preserve unrelated findings. The dump and MVP are never modified.

## Themes

Visual theme offers lavender/midnight primitives. Drop a folder into `Themes`, e.g. `Themes/Clay Flowers/01.png` ... `12.png`, then Refresh image folders. PNG/JPG/JPEG/WebP/GIF, alphabetical order (use zero-padded names), first image = type 1; shorter sets repeat cyclically. Transparent images fit without stretching. Appearance never changes rule identities. No restart needed. See Themes/README.md.

## Sessions and ownership

Export retains boards, settings, current timeline/cut log, findings and statistics. Import accepts a session or individual board, validates certificates, and starts a fresh playback. Known IDs reload authoritative disk annotations. Current desk layout/history is session-local until exported; settings/theme persist in browser localStorage. Unrecognized imported boards remain session-only.

`Core/` remains a byte-identical C# baseline snapshot from the MVP. The build excludes its GenerationService.cs and compiles Instrumentation/TracedGenerationService.cs instead: a copy with only a successful-candidate observation callback and the instance construction method required for that callback. No random draws, generation decisions or selection rules are added. Instrumentation/GenerationTrace.cs captures candidate operations, selects the published winner, maps its history to final orientation/types, and validates final-state equality. Trace data is saved/exported with each board and enriches older matching records without replacing findings/statistics. `Core/provenance.json` records commit, paths and hashes, including the uncommitted No fillers feature at snapshot time. No live sibling dependency. `Program.cs` owns HTTP composition; `WorkbenchData.cs` owns local storage and the larger/rectangular geometry adapter; `wwwroot/` owns UI. Game saves, wallet and assets are untouched. The synthetic catalogue contains 12 numbered, untagged flowers, so exact MVP parity also requires its real catalogue. Accepted experimental changes need explicit review/porting plus regression seeds.

Specialized generators require 5×5; ReverseConstruction supports square 5–7. Generic imported cut playback supports shapes up to 16×16; this does not enable larger generation or solving (the inherited solver uses 64-bit occupancy). Prebuilt boards use the library, not the generation dropdown.

## Verification

`dotnet build` compiles actual copied sources (two inherited unused-field warnings); `node --check wwwroot/app.js` checks syntax. Against the running server: `python smoke_test.py` covers generation/determinism/replay/failures/solver; `python Tools/verify_workbench.py` covers corpus integrity, cache reuse, profiles and rectangular play.

## Algorithm and experiment philosophy

Open **How it works** in the header ([field guide](http://127.0.0.1:5187/guide.html)) for the checked implementation walkthrough, push/insert example, no-fillers semantics, proof limitations and workbench methodology. The guide distinguishes accepted PushInsert generation history from certificate-based reconstruction.

## Research review

[Buttons & Scissors research review](Docs/RESEARCH_REVIEW.md) distinguishes applicable results, rule-mismatched gadgets and proposed experiments. A 20-board cached complete-type-purge diagnostic is saved per sampled board and summarized in Docs/research-safe-purge-sample.json; rerun with python Tools/analyze_safe_purges.py.


## Choice Weave experiment

Select **Choice Weave** for certificate-preserving geometry search focused on competing pairings and delayed losing decisions. Logical types now cycle strictly across construction groups before repeating; arbitrary recoloring has been removed (revision v3-fixed-type-order, with identical catalogue IDs 1→2→3 across all boards). It retains existing flower limits and always uses Free Flow. Its controls and recorded pressure metrics are workbench-only; the baseline/MVP are untouched. See [Choice Weave guide](Docs/CHOICE_WEAVE.md) for algorithm, scoring, budgets, measured comparisons and limitations. `python Tools/verify_choice_weave.py` runs its regression checks. **Analyse choices** applies the same cached diagnostic to any supported saved 5x5 board.

## Manual generator (MG), chain step

MG is currently **5×5 only**. It places the centered three-flower A_A_A seed, then repeatedly inserts gapped groups directly blocking the previous group and ends with one touching, gapless opening group. No fillers or unrelated construction rules are added.

All controls appear together in Generator tuning, which opens automatically for Manual:

- Seed bias, 0–1: diagonal probability, with remaining probability split equally across horizontal/vertical.
- Chain orientation bias, 0–1: the same category preference for each new group. Each category starts with an equally sampled axis. If no gapped placement fits, this group tries another axis/category. The configured bias remains unchanged for later groups.
- Chain group count bias, 0–1: probability of three flowers; otherwise two. Sizes are drawn once per depth and are not rerolled to bypass a difficult placement.
- Minimum groups: default **4**, including the seed.
- Flower type range: default **5–6**, independently tunable. A midpoint-stratified 20-board 5×5 reference sample contained nine five-type and eleven six-type boards. These are distinct-type limits, not per-type flower-frequency restrictions.

Each new group has exactly one flower in the previous group's cut span. Intermediate groups have at least one gap somewhere in their line; the final opening group has no gaps and is the first cut in the recorded solution. It can contain adjacent flowers as long as another gap exists. Its line is clear of earlier flowers so reverse construction remains clearable. Existing groups are not moved during these insertion steps. The first pass uses types 1→2→3 in the same order across boards. After every palette type has appeared, each new group chooses randomly among eligible types with the fewest existing same-type adjacent flowers (horizontal, vertical and diagonal). Neighbors are counted once per existing flower, even if they touch multiple new flowers. The previous group's type is excluded to preserve its blocking dependency; A is otherwise eligible. Seeded tie-breaking keeps repeated requests reproducible.

The search retries earlier placements when a later group cannot fit. It retains the longest **completed** chain found: as many intermediate gapped groups as fit, followed by a touching opening group. A branch without an opening is ineligible. The opening uses the existing group-count and orientation biases/fallback; no new tuning values are introduced. Node/time limits use the existing generation tuning budgets. A minimum-group/type-count failure publishes no shorter substitute. A budget-limited successful result is labelled searchLimited; maximumProven refers only to the sampled size/preferences and fallback policy, not every possible random draw. The type count is chosen within the configured range and number of available groups; therefore a default minimum of five distinct types also requires at least five groups even when Minimum groups is four.

Accepted placement history, orientation fallbacks, selected type count, group count and a reverse clearing certificate are saved with the board. Previous/Next covers construction and clearing. Prior seed-only records remain intact under their older revision. Unspecified bias inputs are left blank and require entry; entered values persist with the other generator preferences.

Run `python Tools/verify_manual_chain.py` for the 20-board chain check and focused geometry/bias/failure regressions. `verify_manual_seed.py` checks the retained seed prefix. No MVP generator is modified.

### Terminal opening check

MG rejects a touching opening if either endpoint can move outward along its line into empty cells to form a valid gapped group while retaining exactly one blocker in the previous group's span. Pushes cannot cross occupied cells or leave the board. Such a group is not a terminal opening; the existing gapped-placement/backtracking search continues. This gate applies to both two- and three-flower openings. It does not require every other flower on the board to be immovable.

Display & playback → **Show flower type numbers** controls the default type labels on image and primitive tiles. It starts off and remembers the browser preference. Construction-group overlays remain controlled separately.

The **Same type cycle across boards** toggle defaults on and persists with generation settings. Turning it off varies the type palette deterministically per seed/node for newly generated boards, preserving groups, dependencies, counts and clearing solutions. Existing and prebuilt boards are unchanged.

### MG island filler pass
After the terminal opening, identify vacant cells with no vacant in-bounds neighbor among all eight directions. For each island, try a matching pair using an existing type and an aligned vacant counterpart anywhere on the board. Candidate pairs minimize existing same-type eight-neighbor contacts, with seeded random tie-breaking. The pair may unlock during the chain solution. Accept only a full clearing certificate where the pair removes exactly its two flowers and every earlier recorded cut retains its exact removal set. Failed islands remain empty in `islandFillers.unfilled`; no general filler pass is added. Construction history shows island and counterpart separately. This preserves a clearing route, but does not claim all alternative legal cuts are prevented.

Board statistics appear above the comparison desk and inside each card. Fill rate counts occupied cells in the original board. Cut direction and 2/3/4+ flower-cut rates use the saved clearing certificate, not the current playback state or every possible solution. Batch percentages pool all loaded boards (failed boards excluded), weighted by cell/cut counts.

### MG final adjacent pair
After island filling, if exactly two vacant cells remain and touch in any of eight directions, try an existing matching type with minimal same-type neighbor contacts and seeded random ties. Keep the original cut removal sets and insert a verified pair cut. Additionally explore all reachable legal-cut states (50,000-state cap per type): reject a type if any cut can combine a final-pair flower with existing flowers. Unknown/budget-limited candidates are rejected. If none pass, leave both cells empty and record the reason in `finalPair`. The generation timeline records accepted final pairs.

Final-pair testing fallback: when strict type checks fail, fill the adjacent pair with a random unused type within Maximum flower types, or randomly among least-occupied existing types. Remove this pair first in the saved certificate so the previous clearing route remains valid. `finalPair.fallback` marks this relaxed experiment, and `shortcutSafe` records whether the shortcut check passed. Cards flag fallback usage.

### Terminal triple middle-gap continuation
Before fillers, chain search also tries non-expandable touching triples whose middle flower is not the parent blocker. Remove that middle flower to retain a gapped endpoint pair, then continue the chain using the existing placement rules (the next group must occupy the new middle gap). Only a completed continuation ending in a new opening can be retained. This is an explicit two-flower exception to a sampled triple size. History shows the terminal triple followed by middle removal, and `middleGapConversions` counts accepted conversions.

Orientation continuation: MG now backtracks across all four orientations, trying the biased category and sampled axis first, then other axes/categories. A valid preferred placement no longer hides an alternative that can extend the chain. Longest completed-chain selection still uses the existing work budget; bias controls search preference, not a hard orientation restriction.

Final aligned fill (v13) supersedes the adjacent-pair restriction: when exactly two or three vacant cells remain, all must lie on one legal horizontal/vertical/diagonal line. Try types in seeded random order within Maximum flower types. Insert their cut wherever a full certificate preserves existing removal sets. Gaps are allowed; intervening blockers may clear first. Leave cells empty only if no type preserves the clearing sequence. Shortcut status remains reported separately and does not require uniqueness of solution.

Single-island pair extension (v14): if one empty cell remains, find a two-flower group in the saved clearing sequence whose flowers touch in eight directions and align with the island. Fill the island with that type and extend that cut to remove exactly those three flowers. All other cuts must retain their removal sets and the full board must clear. Report `finalPair.mode: island-pair-extension`; leave empty when no candidate verifies.

### Remaining-pocket fill (v15)
The final pass partitions remaining eight-neighbor-connected empty pockets into aligned two/three-flower cuts. Search prioritizes placements that block earlier added filler groups, then existing cuts, before independent cuts. Types are tried in seeded random order within the configured maximum. Each addition inserts its clearing cut into the existing certificate, preserving all earlier removal sets. A bounded 10,000-node search retains the greatest verified fill found, preferring more dependencies at equal fill; leftover singletons or budget-limited gaps may remain. `pocketFillers` records accepted groups, dependencies, remaining cells and budget status; timeline frames show each fill. A full clearing certificate is always verified.

Neighbor-aware final fillers (v16): choose each final aligned fill/pocket group sequentially against the current board, including earlier accepted fillers. Count distinct existing same-type flowers in all eight directions around every group cell, excluding the group itself. Try zero-contact types first with seeded random ties, then minimum-contact alternatives that preserve the certificate. Pocket search minimizes total neighbor contacts before dependency count when fill counts tie. This reduces clusters without adding new types beyond the configured maximum.

### MG 6×6 experiment
MG supports 5×5 and 6×6 via Board settings. The middle 2×2 is the **core** on 6×6 (cells 14, 15, 20, 21). Pick one core cell with the seeded RNG and run A_A_A through it. Existing biases and flower-type limits remain tunable; no new difficulty profile is added. All fillers use board dimensions and reachable-state masks use 64 bits. Saved boards record core and seedCenter.

MG geometry optimization caches ordered line/placement templates and uses bit masks without changing generation rules or RNG order. See [MG performance](Docs/MG_PERFORMANCE.md) for measured timings, exact-output verification and reproduction commands.

### MG 7×7 core
7×7 uses the middle **3×3 core**, rows/columns 3–5 in one-based coordinates. Select its seed center with the existing seeded row/column sampling, then apply A_A_A along the sampled orientation. This generalizes the seed-safe core width to board size minus four: 1×1 on 5×5, 2×2 on 6×6, 3×3 on 7×7. Existing 5×5/6×6 random draws and revisions stay unchanged.

Board size is in **Build a comparison** and retains each method’s saved size. **100% fill only** is a persisted opt-in batch filter: accept only boards whose original cells are fully occupied, retrying successive seeds when Advance seed is enabled. Search stops at 20 attempts per requested board, capped at 200 total; cancellation keeps accepted boards. With Advance seed off, a rejected partial board stops the search instead of silently changing its seed. Generator rules are unchanged and rejected boards remain saved for analysis.
## Recorded bot playtests

Open **Bot playtests** in the workbench header, or `/studies/mg-baseline-2026-11-04/`. The first frozen study contains 50 MG boards at each of 5×5, 6×6 and 7×7. Four policies run 16 seeded trials per board (9,600 complete playthroughs), without boosters or access to the certificate. Inspect aggregate/per-board results, filter by size, sort by planning advantage, and use **Watch** to step any saved bot trial forward/backward. Board links open the original workbench construction timeline.

Sources, conditions, limitations, reproduction commands and initial findings: [Bot study](Docs/BOT_STUDY.md). Dataset and cached trial traces live in `Data/Studies/mg-baseline-2026-11-04/`; the web report is a derived export. Generation rules and existing board analyses remain unchanged.

The primary bot report now uses **stronger solving bots**: all three clear all 150 recorded boards. It compares states searched, backtracks and timing, and replays successful solutions. The initial weak-policy experiment remains accessible through its report link. Run `python Tools/solving_study.py` and validate with `python Tools/verify_solving_bots.py`; see the stronger-bots section in [Bot study](Docs/BOT_STUDY.md).

## Parameter-grid playtest page

Open `/playtest/` for a separate, single-board player for the 640 saved 5×5 parameter samples. Select diagonal bias, fixed type count, requested minimum groups and one of twenty boards. The effective group minimum is displayed explicitly. Click endpoints or drag to cut; cut validity uses the existing `/api/preview` rules. Undo/redo, reset and previous/next board controls are independent of the comparison desk. Themes come from the existing image-folder catalogue. Progress is stored per board ID in this browser (`bouquet.playtest.v1.*`), without altering authored board files or marking manual play as bot analysis. No generation or solution display is performed. The sample overview links to this page; the main workbench layout is unchanged.

`wwwroot/playtest/samples.json` is a derived snapshot export of the parameter-grid manifest and cells. The recorded study files remain the source of truth. It intentionally omits clearing solutions and construction history. Validation: JavaScript syntax, served page, 32 × 20 snapshot inventory and absence of solution data verified. Interactive browser input has not been verified in this change.

### Blind human playtests

`/playtest/` now chooses uniformly at random without replacement from distinct exact cell layouts in the parameter grid. The 640 sample records contain **140 unique exact layouts**; overlapping samples retain all memberships, and no identical layout is repeated in a session. Parameters and reference solutions are hidden during play. This replaces manual sample navigation on this dedicated page only.

Session data uses `bouquet.blind-playtest.v2` in browser local storage, separate from previous manual practice. It resumes unfinished trials and pending ratings, records active focused/visible time (hidden, unfocused and closed-page time excluded), timestamped successful cuts, rejected cut attempts, undo, redo, reset, skip and request errors. Same-cell selections/cancellations and network errors are not wrong moves. Reset retains trial telemetry and time. A successful clear freezes solve time and opens a mandatory 1–10 difficulty slider before the next puzzle (10 hardest). Skipped trials are retained without a difficulty rating. Export playtest data downloads the entire session JSON; nothing is transmitted externally or saved to server by this page.

Comparison with the recorded certificate uses the final surviving cut path, separately from all attempted/undone cuts. It measures cut-count difference, matching removal groups irrespective of endpoint direction/order, ordered-prefix agreement and exact sequence agreement. A valid alternative clearing sequence is not an error, and the reference certificate is not assumed optimal. Full event logs preserve discarded branches for later analysis. Reference data is a derived static export from the frozen study, loaded but never displayed.

The page shows descriptive rated-board averages by diagonal bias, type count and effective minimum groups: difficulty, active seconds, undos, wrong moves and differing removal groups. Exact duplicates with conflicting memberships are excluded from the affected parameter average instead of attributing them arbitrarily. These are exploratory summaries, not causal findings; sample imbalance, shared layouts, practice effects and the generator’s type/minimum coupling remain confounds. No human pattern is claimed before actual ratings exist.

Validation: 640 reference self-comparisons and reversed-endpoint equivalents plus alternative-order regression (`node Tools/verify_playtest_metrics.cjs`); JS syntax and initial blind-page browser rendering checked. Full clear→rating→next interaction has not yet been exercised end to end.

Extreme-rating view: the human playtest summary now includes only endpoint ratings **1 and 10**, with per-parameter counts and individual trial time/undo/wrong-move/reference-deviation values. No averages are computed. Ratings 2–9 and telemetry for every trial remain saved/exportable; existing records are preserved. Conflicting layout memberships remain excluded from parameter attribution. This replaces the previous descriptive-average view.

Manual trial start: saving a rating or skipping now enters a waiting screen. **Next puzzle** explicitly chooses/reveals the next board and starts its active timer; first entry also waits for this button. An unfinished saved trial resumes as before. Each new event includes its active-time interval from the previous action; cuts additionally record interval since the previous successful cut (first cut measured from start) and cumulative successful-cut ordinal. Undo/reset do not erase the action timeline. A visible timeline and the JSON export retain these events. Waiting/rating time is excluded from solve time. Existing events are preserved without fabricated historical interval values.

Flower-head display palette: exclude `flower_04.png` (pink ruffled flower) while retaining `flower_02.png` (pink rose) so these visually similar heads never co-occur in the comparison or human playtest boards. Source images and numeric puzzle types are unchanged; other visual themes are unaffected. This is presentation-only, including existing saved trials.

### Six-by-six parameter grid

`Tools/record_parameter_grid_6x6.py` records the same 32 combinations × 20 successful boards at 6×6: both diagonal probabilities 0.25/0.75; fixed types 5/6/7/8; requested minimum groups 3/4/5/6; group-size bias 0.5; 200,000 construction nodes and 60-second safety deadline; shared seeds starting at 20000. Failures are logged rather than silently relaxed. Generator logic is unchanged. `Tools/export_parameter_grid_6x6.py` validates certificates/type counts and exports `/playtest/6x6/` after the full recording completes. The player deduplicates identical exact layouts and preserves all sample memberships. It uses a separate browser session key (`bouquet.blind-playtest.6x6.v2`), while existing 5×5 trials stay under their original key. Cut rules, reference comparisons, coordinates and rendering use dataset dimensions. The same manual Next, active-time, timeline and extreme-rating controls apply.

Human reset review: `Playtests/5x5-reset-board-review.json` records the first proven dead state per failed attempt for trials #4 and #17 in the supplied export. The certificate-blind search exhausted the reachable search space from each reported state. Trial #4 repeated the same endpoint cut in both failed attempts; #17 failed through different cuts. These are actual loss-of-clearability decisions, not merely differences from a chosen reference ordering.

### Playtest assistance and pause

Both `/playtest/` and `/playtest/6x6/` expose Hint, Super Undo and Pause/Resume. Hint first verifies an applicable reference remainder; otherwise it asks the existing bounded solver and independently replays its returned path before highlighting endpoints. No proved path means no hint, never a guessed cut. Super Undo checks earlier surviving history states from nearest to oldest and rewinds to the first verified solvable state, truncating redo history. A budget-limited solver does not prove a state losing; the rewind can pass over unknown states to an older proved state. Original-board reference replay provides the final fallback. It may therefore rewind farther than strictly necessary.

Pause hides the board, clears current selection, blocks board actions and stops active time. Resume restores it. Pause state persists across reloads. Hint requests/results, successful rewind and removed-cut counts, unavailable proofs, errors, pause and resume are recorded in the action timeline/export. Existing Undo remains a single-step operation. Assisted results should be separated from unaided trials in subsequent analysis. Validation: JS syntax, existing reference comparisons, and 1,280 original-board proof / impossible-singleton checks across both sizes; full browser interaction not yet verified.

Super Undo correction: it now proves the current state before checking earlier history. A currently solvable board is untouched and records `superUndoNotNeeded`. A solver budget exhaustion is unknown and leaves the board untouched (`superUndoUnknown`). Only an explicitly proven `Unsolvable` current state triggers the backward search for a verified clearing state. Refresh both player pages for the revised script.

Coverage-first selection replaces uniform layout selection on both human playtest pages. On Next, count prior trial memberships per requested parameter sample, restrict to samples with unseen layouts, choose randomly among the least-exposed samples, then randomly select one of that sample’s unseen layouts. Every equivalent membership of a played layout receives exposure credit. Existing history is included, no layouts repeat, and combinations exhausted through duplicate coverage are not forced to repeat. Each new trial records `selectionSample` and `selectionPolicy`; old trials are preserved. This prioritizes unexposed combinations without promising independently varied minima that MG’s type-count floor cannot produce.
