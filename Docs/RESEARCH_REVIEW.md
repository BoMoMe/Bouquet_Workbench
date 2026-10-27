# Research review: Buttons & Scissors and Bouquet generation

Reviewed 2026-10-26. Scope: three supplied local PDFs, current PushInsert/Spider boundaries and a cheap 20-board reference diagnostic. No generator rules, production code, profiles or acceptance thresholds changed.

## Sources and reliability

- `Single-Player_and_Two-Player_Buttons_Scissors_Game.pdf`: 21-page full paper, arXiv:1607.01826v1, 6 July 2016. Primary source below; page references are PDF pages.
- `extended-bands.pdf`: 12-page extended abstract of the same work. Same central results, with several proofs shortened.
- `jcdcgg-bands.pdf`: two-page JCDCG2 2015 abstract. Earlier presentation, not independent corroboration. Uses a minimum cut-length parameter rather than the later cut-size-set notation. Its 2-row claim should not be adopted: the later full paper treats a related 2-row statement as an open conjecture (p21).

These are complexity papers, not production generation recipes or a disclosure of how KyWorks generated the extracted commercial levels. Worst-case NP-completeness does not establish human difficulty on a particular 5x5 board. Two-player outcomes, turn parity, and rule variants cannot be imported as single-player clearing guarantees.

## 1. Complete-type removal is always safe

**Paper result:** Remark 2, pp2-3: deleting every button of one color from a solvable board leaves a solvable board. Other-color moves from an existing solution remain possible because removing a different color removes blockers rather than partners.

**Direct consequence under Bouquet rules:** If one legal cut removes every remaining flower of its type, making that cut cannot destroy solvability. This applies to any type count, not only pairs/triples. It assumes an otherwise solvable ordinary-cut state, with no rule-changing booster mechanics.

This is an explanation for the user's small-type elimination strategy. We cannot create an authentic losing choice out of an exposed cut that removes an entire type. We can delay its availability, reduce how much it immediately simplifies the board, and place meaningful partial-type choices before it. Safe progress is not a flaw to eliminate everywhere.

**Do not overextend it:** removing only part of a type can be disastrous. A row of three same-type flowers can be cleared as a triple, while taking a pair strands the last flower. Likewise a polynomial solver for monochrome boards does not mean every legal monochrome move is safe.

**Useful persisted diagnostic:** whole-type legal cuts and the fixed-point cascade obtainable by repeatedly taking them. Evaluate at the initial board and specified recorded-solution prefixes, and separately along actual human routes when available. This is not a difficulty score or an exhaustive route analysis.

## 2. Frequency matters through partner choices, not palette size alone

**Paper result:** Theorem 4, p7: with at most three buttons of each color, solvability has a greedy polynomial-time algorithm. On a solvable board each such color must be removed in one cut. With a maximum frequency of four, deciding solvability is already NP-complete (Theorem 5, pp7-9).

**Application:** a type appearing in several construction groups can create a choice about which flowers should be paired or collected together. Counts in the current 3-8 range allow this, but merely setting every count to four or increasing counts does not create a hard or enjoyable puzzle. Alignment, shared partners, blockers and downstream consequences still matter. More colors are not inherently harder: the two-color problem is already NP-complete (Theorem 2, p3).

**Proposed experiment:** keep flower totals/type distributions comparable, but compare repeated-type groups with intentionally overlapping candidate cuts against the existing mostly fixed-partition construction. Measure whether legal partial-type choices preserve or destroy a complete covering, rather than rewarding palette size.

## 3. Pairing decisions and ordering decisions are different

**Paper evidence:** the monochrome solver constructs possible 2/3-button cuts, selects a covering (matching), then builds a directed blocker graph to find an executable order (pp4-7). The later graph-decycling reduction explicitly combines blocking relationships with choices over which paired vertices to remove (pp12-14, Fig8).

**Our interpretation:** a long fixed chain mostly asks which group to remove first. Stronger ambiguity can also ask which flowers belong together. A single graph of the constructor's fixed groups does not describe all those alternative partitions.

PushInsert deliberately supplies a valid partition and an ordering, then rejects winning bypasses of its protected dependencies. That is a useful guarantee. It is not proof that players must discover a subtle partition, and strengthening the guard alone can preserve an obvious chain. A separate choice-oriented experiment should preserve at least one clearing certificate without requiring all successful solutions to obey the original constructor's group identities.

**Proposed candidate family:** certificate-preserving mutations/type assignments that create competing partial-type cuts sharing flowers, with delayed consequences and multiple viable ways to satisfy local regions. Use bounded search to label observed winning/losing/unknown alternatives. Do not simply require uniqueness or ban every alternative winning line.

## 4. Branches and multi-blockers are supported by the theory

Fig8(a-c), p13, explicitly models one-in/one-out, two-in/one-out and one-in/two-out blocking structures. These are single-player constructions and conceptually relevant to our fork/join dependencies.

Our PushInsert can already produce branching and multiple geometric blockers, but it prefers recent parents and does not specifically search for a diverse branch topology. A useful experiment can favor several interacting branches over a single obvious spine, while retaining valid replay.

Do not directly copy the AND/OR gadget on p15: that figure belongs to a two-player, color-restricted game. Likewise the p10-12 one-color variable/wire gadgets require cuts of size 3 or 4; Bouquet allows pairs, so those exact gadgets do not retain their proofs. Small Bouquet-compatible motifs need independent validation, including every unintended horizontal, vertical and diagonal alignment.

## 5. Pairs and triples are sufficient for solvability, not for optimal scoring

Remark 1, p3, proves unrestricted cuts of size >=2 and cuts restricted to sizes 2/3 have the same solvability. A larger legal monochrome segment can be partitioned into 2s/3s without introducing blockers.

This supports using pair/triple construction groups and could reduce branching in a solver whose only question is whether a board clears. It does not say that the construction groups must touch (that is an extra PushInsert restriction), that only pair/triple cuts should be offered to players, or that a solver may discard large cuts when finding a minimum cut count. Splitting a large cut changes scoring and route statistics. The current rating/minimum-cut search should retain larger legal cuts.

## 6. Direction is a structural/artistic lever, not a theorem of difficulty

The papers prove hardness under restricted directions as well. They do not establish a target diagonal ratio or show that diagonals make a particular small board harder. The user's preference for diagonal-rich boards remains valuable empirical feedback. Keep the current preference available, but compare decision structure independently of direction mix.

## Reference diagnostic: complete-type cleanup onset

Reproduce: `python Tools/analyze_safe_purges.py`.

Sample: 20 midpoint-stratified entries across the 650 original 5x5 boards, spanning the pack inventory. Positions are measured after floor(fraction * recorded-cut-count) cuts. Fractions are of certificate cuts, not flowers removed. No generated-board comparison, expensive search, or claim about all winning/human routes was made.

| Recorded solution progress | Boards with a whole-type cut | Boards entirely clearable by a whole-type cascade | Mean fraction of remaining flowers removable by cascade |
| --- | ---: | ---: | ---: |
| Initial | 0/20 | 0/20 | 0% |
| First quarter | 0/20 | 0/20 | 0% |
| Half | 12/20 | 12/20 | 60% |
| Three quarters | 20/20 | 20/20 | 100% |

This sample supports delaying obvious safe elimination early, while allowing satisfying cleanup later. It argues against demanding uncertainty until the last cut. It does not establish a universal halfway target or a difficulty profile.

Each sampled board now retains `researchAnalyses.whole-type-purge-v1`, including fingerprint, version, conditions, timestamp, prefix states and actual cascade cuts. Repeat runs reuse matching caches and preserve all existing analysis, notes and solver results. Summary and sampled IDs are in `Docs/research-safe-purge-sample.json`. All 2,600 boards were not reanalyzed for this experiment.

## Recommended next work, in order

1. Add cheap whole-type-cascade onset measurements to a matched 20-reference/20-generated experiment. Keep modes, counts and board size explicit. Inspect human route logs too, where available.
2. Measure partial-type decisions: distinct legal cuts sharing a flower, winning/losing/unknown outcomes, immediate singleton creation versus failures discovered later, and how early easy cleanup begins. Bound state search and cache versioned results per board.
3. Try a separate choice-oriented variant while preserving PushInsert as a baseline. Combine shared-partner decisions with small fork/join structures. Preserve a certificate, allow legitimate alternative solutions, and avoid installing difficulty thresholds before playtest evidence.
4. Compare blind playtest impressions with the metrics. Only port a generation change after it improves the desired experience, not merely a structural score.

The best actionable direction from these papers is to improve **which flowers belong together**, alongside **when their lines become clear**. They do not justify replacing the generator with a full SAT reduction or assuming the commercial prebuilt generator used these techniques.
