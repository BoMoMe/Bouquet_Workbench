# MG recorded bot baseline

Workbench-owned experiment, independent of Unity. No generator rules or acceptance criteria were changed. This is a policy benchmark, not a calibrated human difficulty index.

## Dataset

`Data/Studies/mg-baseline-2026-11-04/dataset.json` freezes 150 layouts: 50 each at 5×5, 6×6 and 7×7. Seeds 10000–10049, node 1, fixed type cycle, all three MG biases 0.5, minimum four groups, five–six types. Construction budget 200,000 nodes; 60-second safety deadline. Every consecutive successful board is included irrespective of fill. Generation failure is logged and stops recording rather than substituting an easier seed. There were no generation failures.

| Size | Boards | Fully filled | Mean fill |
| --- | ---: | ---: | ---: |
| 5×5 | 50 | 25 | 97.76% |
| 6×6 | 50 | 14 | 97.06% |
| 7×7 | 50 | 17 | 97.76% |

Snapshots contain cells, certified solution, generator revision, request settings, analysis, timings and hashes. `boards/` preserves each complete accepted generation record and timeline. Recording finished for all sizes before bot testing began. Hashes pin the exact layout/certificate and generation sources. `bot_rules.py` is a frozen copy of the tested policy implementation. A minimal unused certificate-check lookup was removed during final cleanup; legal-cut and bot policy behavior was unchanged.

## Bots

All bots use legal horizontal, vertical and diagonal cuts with empty gaps allowed. Partial cuts of longer same-type runs remain legal. Identical removal sets from different endpoints count as one decision. No boosts, retries, undo, construction groups or certificate access during play. Certificates are used separately for dataset validation only.

- **Random:** uniformly chooses a distinct legal removal set.
- **Rare-type greedy:** prefers eliminating an entire type; otherwise the least numerous remaining type, then the largest cut. This represents the player's observed rare-type-first shortcut strategy.
- **Two-step / four-step:** evaluates every immediate move, then considers at most five future moves per state, ordered by the same heuristic. Fixed horizon includes the current move. Scores prefer clearing, then fewer permanently stranded flowers, then fewer remaining flowers. A flower is geometrically stranded if it has no aligned same-type partner anywhere, even ignoring blockers. Explicit dead ends inside the horizon receive a lower score.

Planners are bounded beam searches, not exact solvers. Their forecast counts measure work but not difficulty. Fixed beam tie ordering uses endpoint order; action ties use a seeded RNG. Deeper search is not guaranteed to outperform a shallower policy on every individual board. All policies have 16 reproducible trials, seeded by `boardSeed * 100000 + boardSize * 1000 + trialIndex`. Trials vary tie-breaking and are not 16 separate levels.

Each result stores every chosen endpoint pair, flower count removed, available distinct choices, final remaining count, completion and forecast states. Failure means the policy reached no legal cuts. It does not assert that the original board was unsolvable. No timeouts or interrupted searches are being labeled losses.

## Results

Completion over 800 attempts per policy and board size:

| Size | Random | Rare type | Two-step | Four-step |
| --- | ---: | ---: | ---: | ---: |
| 5×5 | 1.25% | 11.875% | 37.875% | 56.375% |
| 6×6 | 0% | 1.25% | 6.625% | 13% |
| 7×7 | 0% | 0% | 5.125% | 6.375% |

In this sample, larger boards resist these policies more strongly, and deeper planning improves aggregate completion. These observations do not establish player success probabilities, fun, exact solution depth, or universal Easy/Medium/Hard thresholds. Type range was held at five–six for all sizes, so size also changes per-type occupancy. Full-fill-only boards were not selected. Policy differences and failure replays are the useful baseline signals; zero bot clears alone is insufficient to label a board hard for humans.

The report uses board-level averages, not falsely independent pooled trials. Conservative 95% Hoeffding bounds use 50 sampled boards as the units, under an independent-board sampling assumption; these are deliberately wide. Seeded procedural samples are not a substitute for human calibration. Individual 16-trial percentages are descriptive.

## Ownership and reproduction

- `Tools/bot_rules.py`: board-specific bit-mask move enumeration and policy strategies. Python integer masks handle all three sizes; no Unity dependency.
- `Tools/bot_study.py`: record first, evaluate frozen snapshots, cache results by board/hash/version/trials, export report. Atomic JSON writes allow resuming interruptions. A changed bot implementation is rejected when resuming an existing run; create a separate study for changed policies.
- `Tools/verify_bot_study.py`: independent rule-enumeration, live API parity, certificate and deterministic-play regressions; `--audit` replays all recorded trials offline.
- `wwwroot/studies/mg-baseline-2026-11-04/`: derived summary and per-board replay exports, with filters/sorting. **Watch** replays frozen cells using colored primitives; original board links open the main workbench.

With the workbench running on localhost:5187:

```text
python Tools/bot_study.py record --count 50
python Tools/bot_study.py test --trials 16
python Tools/bot_study.py report
python Tools/verify_bot_study.py
python Tools/verify_bot_study.py --audit
```

The study path is intentionally fixed for this baseline. Do not edit its conditions to mix in new settings. For a new experimental population, use a distinct study directory and report URL. `report` reuses cached results without rerunning bots; it checks source snapshot hashes and rejects mixed bot revisions. Existing generated board storage, prebuilt data, themes, methods and historical findings are preserved.

Validation: all 150 clearing certificates replayed; all 9,600 bot trajectories replayed (132,686 valid cuts), terminal outcomes checked; 144 checks against the workbench preview API plus exhaustive endpoint enumeration on sampled states and three sizes; JS syntax and browser report/replay stepping verified.

## Stronger solving bots

The primary **Bot playtests** link now opens `/studies/mg-baseline-2026-11-04/solving/`. The earlier policy experiment is retained and linked there. All three stronger bots solved all 150 frozen boards (450 verified solutions); they never read the stored clearing sequence while searching. Compare search effort rather than completion alone.

| Size | Largest-first median / max states | Constraint-first median / max states |
| --- | ---: | ---: |
| 5×5 | 11 / 32 | 11 / 52 |
| 6×6 | 17 / 2,738 | 17 / 715 |
| 7×7 | 213 / 242,584 | 244.5 / 211,472 |

`Tools/solving_bots.py` owns certificate-blind search strategies: largest-cut-first depth-first search, rare-type-first depth-first search, and a minimum-remaining-flowers best-first frontier. They share failed-state memory where applicable, complete-type safe removal and a necessary-condition prune. That prune exactly tests whether each remaining type can clear in isolation after ignoring every other type. Failure implies the full state cannot clear; success alone proves nothing about cross-type blockers. It preserves removal order within the type. A fixed-flower-first restriction would be unsound and is explicitly covered by the 6×6 seed-10000 regression.

Best-first and largest-first produce identical expanded-state totals in this dataset: their frontier ordering is strongly correlated as flower counts decrease. They are retained as implementations but should not be treated as independent difficulty evidence. Future policy comparisons should prioritize genuinely different decision rules. Depth-first backtracks and expanded states quantify discarded search branches; successful replay contains only the winning moves. Type-only feasibility uses cached internal subsearches, so expanded full-board states do not include all deduction work. Wall-clock measurements include that work, but depend on the machine and Python runtime. No optimal-cut claim or human difficulty threshold is assigned.

Budgets are one million expanded full-board states and 30 seconds per bot/board. No run exhausted a budget. Budget exhaustion remains unknown rather than unsolvable. `Tools/solving_study.py` records per-board status, expansion/backtrack/prune counts, tracked frontier estimates, elapsed time, successful cut count and complete replay. Results and a frozen source copy live under `Data/Studies/mg-baseline-2026-11-04/solving-bots-v1/`. The derived web export is under the report's `solving/` folder. The original 150 layouts and weak-policy findings are unchanged.

```text
python Tools/solving_study.py
python Tools/verify_solving_bots.py
```

Validation: 450 successful replays, 7,386 legal cuts, 2,437 known-solution-prefix checks of necessary-condition pruning, deterministic replay and budget-status regressions, plus JS syntax. The study runner verifies source/layout hashes before reusing cached results. Solving from cells uses no generator or certificate oracle; validation separately replays each returned solution through the cut rules.
