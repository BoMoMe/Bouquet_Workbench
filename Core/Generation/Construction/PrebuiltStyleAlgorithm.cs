using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    // Construct new geometry from the final cut backwards. No shipped board is sampled.
    // Earlier cuts fill the holes of later cuts, producing a branching blocker graph.
    internal sealed class PrebuiltStyleAlgorithm : IBouquetBoardAlgorithm
    {
        sealed class Pattern
        {
            public uint Span, Flowers, Gaps;
            public int Start, End, Count;
        }
        sealed class Placement
        {
            public Pattern Pattern;
            public int Depth;
        }

        const int CellCount = 25;
        // All 643 full reference boards have ten or eleven recorded pair/triple cuts.
        const int MinimumCuts = 10, MaximumCuts = 11;
        const int MaximumGaps = 2;
        // Observed full-board frequencies, not a difficulty schedule.
        const int ReferenceFullBoards = 643, ReferenceElevenCuts = 454, ReferenceDepthSeven = 589;
        static readonly List<Pattern> patterns = BuildPatterns();
        readonly GenerationTuning tuning;
        readonly bool freeFlow;

        public PrebuiltStyleAlgorithm(GenerationTuning tuning, bool freeFlow)
        { this.tuning = tuning.Copy(); this.freeFlow = freeFlow; }

        static List<Pattern> BuildPatterns()
        {
            var result = new List<Pattern>();
            for (int start = 0; start < CellCount; start++)
                for (int end = start + 1; end < CellCount; end++)
                {
                    var path = BouquetDrag.Path(start, end);
                    if (path.Count < 2) continue;
                    uint span = 0;
                    foreach (int cell in path) span |= 1u << cell;
                    for (int subset = 0; subset < 1 << (path.Count - 2); subset++)
                    {
                        uint flowers = (1u << start) | (1u << end);
                        for (int i = 1; i < path.Count - 1; i++)
                            if ((subset & (1 << (i - 1))) != 0) flowers |= 1u << path[i];
                        int count = ExperimentBoardSearch.Count(flowers);
                        if (count > 3 || path.Count - count > MaximumGaps) continue;
                        result.Add(new Pattern { Start = start, End = end, Span = span, Flowers = flowers,
                            Gaps = span & ~flowers, Count = count });
                    }
                }
            return result;
        }

        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit,
            CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null)
        {
            tuning.Validate(GenerationMethod.PrebuiltStyle);
            if (availableTypes < tuning.PrebuiltStyleMaximumTypes)
                throw new ArgumentException("Prebuilt Style type range exceeds the available flower catalog.");
            int targetDepth = freeFlow ? 0 : tuning.PrebuiltStyleMinimumDepth == 6 && tuning.PrebuiltStyleMaximumDepth == 7
                ? (random.Next(ReferenceFullBoards) < ReferenceDepthSeven ? 7 : 6)
                : random.Next(tuning.PrebuiltStyleMinimumDepth, tuning.PrebuiltStyleMaximumDepth + 1);
            int typeCount = random.Next(tuning.PrebuiltStyleMinimumTypes, tuning.PrebuiltStyleMaximumTypes + 1);
            int cutCount = random.Next(ReferenceFullBoards) < ReferenceElevenCuts ? MaximumCuts : MinimumCuts;
            int budget = tuning.ConstructionNodes;
            var groups = new List<Placement>();
            BouquetLevel result = null;
            Pack(0, 0, targetDepth, cutCount, typeCount, groups, random, cancellation, ref budget, ref result);
            if (result != null)
            {
                result.Number = number;
                result.Difficulty = profileDifficulty ?? BouquetDifficulty.Regular;
                result.Theme = "Prebuilt Style";
            }
            return result;
        }

        bool Pack(uint occupied, int depth, int targetDepth, int cutCount, int typeCount,
            List<Placement> groups, Random random, CancellationToken cancellation, ref int budget, ref BouquetLevel result)
        {
            cancellation.ThrowIfCancellationRequested();
            if (--budget < 0) return false;
            int empty = CellCount - ExperimentBoardSearch.Count(occupied), remaining = cutCount - groups.Count;
            if (empty == 0)
            {
                if (remaining != 0 || (targetDepth > 0 && depth != targetDepth)) return false;
                result = Color(groups, typeCount, random, cancellation, ref budget);
                return result != null;
            }
            if (empty < 2 * remaining || empty > 3 * remaining || remaining <= 0 || depth + remaining < targetDepth) return false;

            var options = new List<Pattern>();
            if (groups.Count > 0 && depth < targetDepth)
            {
                uint frontier = 0;
                foreach (var group in groups)
                    if (group.Depth == depth) frontier |= group.Pattern.Gaps & ~occupied;
                if (frontier == 0) return false;
                foreach (var pattern in patterns)
                    if ((pattern.Span & occupied) == 0 && (pattern.Flowers & frontier) != 0) options.Add(pattern);
            }
            else if (groups.Count == 0)
            {
                // Every full source board starts reverse construction with A . A . A
                // spanning a complete row, column or long diagonal. Later groups fill its holes.
                foreach (var pattern in patterns)
                    if (ExperimentBoardSearch.Count(pattern.Span) == 5 && pattern.Count == 3 &&
                        (pattern.Flowers & (1u << ((pattern.Start + pattern.End) / 2))) != 0) options.Add(pattern);
            }
            else
            {
                List<Pattern> best = null;
                for (int cell = 0; cell < CellCount; cell++) if ((occupied & (1u << cell)) == 0)
                {
                    var choices = new List<Pattern>();
                    foreach (var pattern in patterns)
                        if ((pattern.Span & occupied) == 0 && (pattern.Flowers & (1u << cell)) != 0) choices.Add(pattern);
                    if (choices.Count == 0) return false;
                    if (best == null || choices.Count < best.Count) best = choices;
                }
                options = best;
            }
            // After the initial fork, the source mostly extends one hole at a time.
            // Weighted sampling changes search order, never removes feasible placements.
            if (groups.Count > 0 && depth < targetDepth)
            {
                var weighted = new List<KeyValuePair<Pattern, double>>();
                foreach (var pattern in options)
                {
                    double weight = ExperimentBoardSearch.Count(pattern.Gaps) > 1 ? tuning.PrebuiltStyleExtraGapWeightPercent / 100.0 : 1.0;
                    weighted.Add(new KeyValuePair<Pattern, double>(pattern, -Math.Log(1.0 - random.NextDouble()) / weight));
                }
                weighted.Sort((a, b) => a.Value.CompareTo(b.Value));
                options.Clear();
                foreach (var pair in weighted) options.Add(pair.Key);
            }
            else BouquetBoardExperiments.Shuffle(options, random);
            foreach (var pattern in options)
            {
                int nextDepth = 1;
                foreach (var group in groups)
                    if ((group.Pattern.Gaps & pattern.Flowers) != 0) nextDepth = Math.Max(nextDepth, group.Depth + 1);
                if (targetDepth > 0 && nextDepth > targetDepth) continue;
                groups.Add(new Placement { Pattern = pattern, Depth = nextDepth });
                if (Pack(occupied | pattern.Flowers, Math.Max(depth, nextDepth), targetDepth, cutCount, typeCount,
                    groups, random, cancellation, ref budget, ref result)) return true;
                groups.RemoveAt(groups.Count - 1);
                if (budget <= 0) break;
            }
            return false;
        }

        BouquetLevel Color(List<Placement> groups, int typeCount, Random random, CancellationToken cancellation, ref int budget)
        {
            int count = groups.Count, blocked = 0, branches = 0, depth = 0;
            var conflicts = new bool[count, count];
            for (int a = 0; a < count; a++)
            {
                int blockers = 0;
                for (int b = a + 1; b < count; b++)
                    if ((groups[a].Pattern.Gaps & groups[b].Pattern.Flowers) != 0)
                    { conflicts[a, b] = conflicts[b, a] = true; blockers++; }
                if (blockers > 0) blocked++;
                if (blockers > 1) branches++;
                depth = Math.Max(depth, groups[a].Depth);
            }
            // One chain alone does not reproduce the reference's interlocking decisions.
            if (!freeFlow && branches == 0) return null;
            var colors = new int[count];
            var totals = new int[typeCount + 1];
            if (!Assign(0, 0, groups, conflicts, colors, totals, random, cancellation, ref budget)) return null;
            var cells = new int[CellCount];
            var solution = new List<Cut>();
            for (int g = count - 1; g >= 0; g--)
            {
                var pattern = groups[g].Pattern;
                for (int i = 0; i < CellCount; i++) if ((pattern.Flowers & (1u << i)) != 0) cells[i] = colors[g];
                solution.Add(new Cut(pattern.Start, pattern.End));
            }
            return new BouquetLevel { Cells = cells, Solution = solution, Dependencies = blocked, DependencyChainLength = depth };
        }

        bool Assign(int index, int used, List<Placement> groups, bool[,] conflicts, int[] colors, int[] totals,
            Random random, CancellationToken cancellation, ref int budget)
        {
            cancellation.ThrowIfCancellationRequested();
            if (--budget < 0) return false;
            int missingFlowers = 0, remainingFlowers = 0;
            for (int type = 1; type < totals.Length; type++)
                missingFlowers += Math.Max(0, tuning.PrebuiltStyleMinimumFlowersPerType - totals[type]);
            for (int g = index; g < groups.Count; g++) remainingFlowers += groups[g].Pattern.Count;
            if (missingFlowers > remainingFlowers || totals.Length - 1 - used > groups.Count - index) return false;
            if (index == groups.Count) return missingFlowers == 0;

            // Every full source certificate introduces all types before reusing any.
            // Afterwards labels are flexible, rather than Spider's repeating color cycle.
            var choices = new List<int>();
            if (used < totals.Length - 1) choices.Add(used + 1);
            else for (int type = 1; type < totals.Length; type++) choices.Add(type);
            BouquetBoardExperiments.Shuffle(choices, random);
            foreach (int type in choices)
            {
                int flowers = groups[index].Pattern.Count;
                if (totals[type] + flowers > tuning.PrebuiltStyleMaximumFlowersPerType) continue;
                bool conflict = false;
                for (int prior = 0; prior < index; prior++)
                    if (conflicts[index, prior] && colors[prior] == type) { conflict = true; break; }
                if (conflict) continue;
                colors[index] = type; totals[type] += flowers;
                if (Assign(index + 1, Math.Max(used, type), groups, conflicts, colors, totals, random, cancellation, ref budget)) return true;
                totals[type] -= flowers; colors[index] = 0;
                if (budget <= 0) break;
            }
            return false;
        }
    }
}
