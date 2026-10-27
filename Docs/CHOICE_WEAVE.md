# Choice Weave (workbench experiment)

Added 2026-10-26. Current revision: **choice-weave-v3-fixed-type-order**. V2 introduced logical type cycling; V3 fixes the chosen catalogue identities across boards as well. Game-specific research method, implemented only in this workbench. It preserves the supplied C# baseline and does not modify the MVP. Select **Choice Weave** under Generation method; it always runs Free Flow.

## Goal and construction

Seek difficult clearing decisions through repeated flower identities, competing partial-type cuts and delayed losing consequences. A fixed blocker chain is a baseline, not the only permitted winning solution. The papers and research diagnostic motivating this are in RESEARCH_REVIEW.md.

1. `Experiments/ChoiceWeaveConstructor.cs` is an explicit fork of the snapshotted PushInsertAlgorithm. It retains central pair/triple seeds, collision-free outward endpoint pushes, gap insertions, reverse-solvable geometry, bounded backtracking and diagonal-first finishing. The baseline remains unchanged.
2. The fork omits the fixed-group winning-bypass guard and the same-type filler-contact prohibition. Those restrictions suppress the competing cross-group choices this experiment seeks. Blocking relationships still receive distinct types in the initial assignment; every candidate must replay a valid clearing certificate.
3. Logical flower types are allocated in strict construction-group order: A, B, C, ... through the selected palette, then A again. Every chosen type is used before any repeats. Later pushes keep a group's assigned type. If the required next type conflicts with a blocker or flower-count limit, geometry backtracks rather than skipping/reordering a type. `ChoiceWeaveGenerator` searches layouts and retains the best fully evaluated candidate. Arbitrary recoloring/type-swap optimization has been removed because it would break this rule. Catalogue IDs are no longer randomized at presentation: every board uses 1, 2, 3, ... up to its selected type count, then repeats. The first group always has type 1, the second always type 2, etc. A five-type board uses 1–5 and a six-type board uses 1–6. Seeded rotation/reflection still varies geometry. Themes are unaffected.
4. `ChoicePressureEvaluator` samples early/middle prefixes of the stored certificate. Each legal move is checked with exact bounded solvability search. It counts winning cuts, immediate singleton mistakes, losing cuts with at least one subsequent non-singleton move, and overlaps between partial-type cuts.
5. It also tests complete-type purge cascades and a fixed smallest-type-first policy. Complete-type legal clearing is always safe, so the method favors delaying obvious initial elimination rather than pretending it can become a trap.
6. The selected board goes through the shared presentation transform and final certificate verification. Actual accepted geometry history, final flower assignment and analysis are stored with the board. Rejected geometry/backtracking trials are not falsely presented as accepted timeline steps.

Multiple winning routes are allowed. No new Easy/Medium/Hard gates, uniqueness requirements, exact chain lengths or required percentage of losing cuts are imposed. The score is a selection heuristic within the available search budget.

## Content and tuning

Current board support: 5x5. Default full board: 25 flowers, 5-6 types, 3-8 flowers per type. Partial flower totals are permitted when feasible. These are existing PushInsert content-limit fields, reused explicitly rather than a second conflicting set. PreferredChainDepth and RankCandidates do not drive this method; they are not shown as Choice Weave controls.

| Control | Default | Purpose |
| --- | ---: | --- |
| Layouts | 24 | Geometry candidates; also capped by Candidates |
| Decision States | 10 | Maximum certificate-prefix states scored, stopping before the last quarter of flowers |
| Policy Trials | 12 | Seeded smallest-type greedy trials used during selection |
| Search Nodes | 50,000 | Exact evaluator state-search ceiling per assignment |
| Construction Nodes | 200,000 | Existing geometry/backtracking work limit |
| Time Budget Milliseconds | 15,000 in UI | Overall selection deadline |

The participation toggle requires each geometric group to block another or have a blocker. It does not force all winning solutions to obey those fixed group identities; that difference from baseline protected No fillers is intentional.

For an exact-search node failure, the assignment is unknown and is excluded from ranking. If the time deadline interrupts selection, the best previously fully scored, certified board may be published with `selectionStoppedByBudget=true`. If none exists, return NoCandidate/BudgetExceeded with no board. Explicit caller cancellation propagates. No easy or unverified substitute is installed.

## Scoring v1

A decision state has at least one winning cut and one delayed losing cut. Here delayed means the wrong move does not immediately strand a singleton and has a further non-singleton move; it does not promise that every human will miss the error.

Score = 100 * decision states + 15 * log2(1 + delayed losing cuts) + 5 * log2(1 + conflicting partial-cut pairs) + 60 * greedy failure fraction + 40 * min(0.75, cleanup onset fraction) - 120 * initial purge fraction.

These terms are intentionally explicit, not hidden behind a universal difficulty label. Cleanup onset uses the first stored-certificate prefix from which a complete-type-only cascade clears everything. Partial cuts and state counts can recur across prefixes, and longer certificates provide more sampled opportunities. A higher score is not a proof of optimal human difficulty or fun. The best conceivable puzzle is not claimed; this is a reproducible candidate-search method with measured improvements.

`choiceAnalysis` records the score, counts and per-state breakdown. A board may also have `researchAnalyses.choice-pressure-v1-...` from the common Analyse choices button/API. The same definitions and search settings are used for baseline/prebuilt comparisons. Exact search is ordinary-cut only, not boosters or score-minimization.

## Ownership and API

- Core snapshot: original rules/search and baseline generators, unchanged.
- Experiments/ChoiceWeaveConstructor: isolated geometry/type-construction fork.
- Experiments/ChoiceWeaveGenerator: content limits, layout search, selection, cancellation, final composition.
- Experiments/ChoicePressureEvaluator: versioned decision metrics and fixed diagnostic policy.
- Program.cs: string-based method routing, bounded job admission, common analysis endpoint.
- WorkbenchData.cs: persistent boards/analyses. New method revision/options are included in its identity; baseline board IDs retain their previous format.
- wwwroot/app.js: method-specific controls, pressure summary, analysis button and existing history/play interface.

No new external package, shared service or Unity dependency is added. No automatic change is made to production generation. Algorithm changes must bump the method revision; changed metric definitions must bump the analysis/cache version.

## Measured comparison

Reproduce `python Tools/compare_choice_weave.py` followed by `python Tools/choice_weave_held_out.py`. Full settings, per-board IDs and cached results are in choice-weave-v2-cyclic-types-comparison.json and choice-weave-v2-cyclic-types-held-out.json (pass the new comparison path to the held-out script). Original v1 reports are preserved separately and do not describe the current cyclic allocation. These contain 20 generated boards per method (seeds 0-19, node 1, same flower settings) and 20 midpoint-stratified original 5x5 references, not the full corpus.

| Diagnostic | PushInsert | Choice Weave | Prebuilt sample |
| --- | ---: | ---: | ---: |
| Selection-policy clears (12 trials/board) | 95/240 (39.6%) | 17/240 (7.1%) | 40/240 (16.7%) |
| Independent smallest-type policy clears | 456/640 (71.3%) | 187/640 (29.2%) | 395/640 (61.7%) |
| Independent random viable-cut clears | 188/640 (29.4%) | 265/640 (41.4%) | 191/640 (29.8%) |
| Canonical layouts in generated sample | 17/20 | 13/20 | Not measured |
| Median generation on this desktop | 45 ms | 417 ms | Not applicable |
| Maximum generation on this desktop | 733 ms | 610 ms | Not applicable |

Independent policies use Python RNG with unseen fixed seeds, no solver oracle, and reject both singleton leftovers and flowers with no aligned same-type partner. The selection policy rejects singletons only. Hence percentages between the two policy families are not directly interchangeable. Generation optimizes the first policy, so its result is in-sample; the independent policies are a separate diagnostic on the same boards, not a human study. All 60 boards completed the common exact analysis without Unknown. Choice Weave had zero initial full-type purge opportunities in this sample.

The cyclic revision still resists the smallest-type policy more strongly than these baselines, but random viable-cut play clears it MORE often. This restriction therefore does not uniformly improve difficulty. It also produced seven repeated canonical layouts in the 20-seed sample. There is no recent-history exclusion. Do not reuse the stronger v1 difficulty claims for v2; further geometry experiments and blind playtesting are needed.

## Verification

- Built and JavaScript syntax checked; only two inherited unused-field compiler warnings.
- 20 new generated boards independently replayed in Python; all respect flower totals/type bounds and finish their actual generation history on the published board.
- Tested deterministic repeated requests, a partial 22-flower no-fillers request, Free Flow normalization, unsupported-size rejection and node-budget exhaustion without fallback.
- Baseline smoke tests, original history tests, full corpus cache verification and unchanged Core SHA-256 checks passed.
- Per-board held-out policy results are cached with version/conditions, not recomputed on UI refresh.

## Fixed cross-board identities (v3)

The presentation pass now preserves logical type IDs instead of shuffling the palette per seed. Ten matched seeds were checked against v2: geometry, recorded cuts and choice-pressure results are identical after undoing the old type renaming. Thus the v2 diagnostic table above remains applicable to v3; the original v1 figures still do not. Regenerate saved v1/v2 boards to obtain the fixed order. Method revision participates in board identity, so existing boards/notes are preserved.
