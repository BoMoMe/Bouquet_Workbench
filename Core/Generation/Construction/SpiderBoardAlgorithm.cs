using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class SpiderBoardAlgorithm : IBouquetBoardAlgorithm
    {
        sealed class Pattern { public uint Path, Flowers, Gaps; public int Start, End; }
        sealed class Placement { public Pattern Pattern; public int Depth; }
        const uint Full = (1u << 25) - 1;
        static readonly List<Pattern> patterns = Patterns();
        readonly SpiderSettings settings;
        readonly bool freeFlow;
        public SpiderBoardAlgorithm(SpiderSettings settings = null, bool freeFlow = false)
        { this.settings = settings ?? new SpiderSettings(); this.freeFlow=freeFlow; }
        static List<Pattern> Patterns()
        {
            var result = new List<Pattern>();
            for (int a = 0; a < 25; a++) for (int b = a + 1; b < 25; b++)
            {
                var path = BouquetDrag.Path(a, b);
                if (path.Count < 2) continue;
                uint span = 0; foreach (int i in path) span |= 1u << i;
                for (int subset = 0; subset < 1 << (path.Count - 2); subset++)
                {
                    uint flowers = (1u << a) | (1u << b);
                    for (int i = 1; i < path.Count - 1; i++) if ((subset & (1 << (i - 1))) != 0) flowers |= 1u << path[i];
                    int count = ExperimentBoardSearch.Count(flowers);
                    if (count > 3 || path.Count - count > 2) continue;
                    result.Add(new Pattern { Path = span, Flowers = flowers, Gaps = span & ~flowers, Start = a, End = b });
                }
            }
            return result;
        }
        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit, CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null)
        {
            Validate(availableTypes);
            var tier = freeFlow ? BouquetDifficulty.Regular : profileDifficulty ?? BouquetBoardExperiments.Difficulty(number);
            int minimum = tier == BouquetDifficulty.Easy ? settings.easyMinimumDepth : tier == BouquetDifficulty.Medium ? settings.mediumMinimumDepth : settings.hardMinimumDepth;
            int maximum = tier == BouquetDifficulty.Easy ? settings.easyMaximumDepth : tier == BouquetDifficulty.Medium ? settings.mediumMaximumDepth : settings.hardMaximumDepth;
            if (!freeFlow && settings.solutionMode != SpiderSolutionMode.ExactCutOrder && (minimum < 2 || maximum > 10 || minimum > maximum || maximum > settings.maximumCuts)) throw new ArgumentException("Spider depth ranges must be ordered and between 2 and 10.");
            // A unique ordered solution requires every constructed group to depend on
            // the next: independent groups necessarily create multiple valid orders.
            int targetDepth = settings.solutionMode == SpiderSolutionMode.ExactCutOrder ? random.Next(settings.minimumCuts, settings.maximumCuts + 1) : freeFlow ? 0 : random.Next(minimum, maximum + 1);
            int types = random.Next(settings.minimumTypes, settings.maximumTypes + 1);
            var groups = new List<Placement>();
            int budget = Math.Max(1000, Math.Min(1000000, settings.constructionNodeLimit));
            BouquetLevel result = null;
            Pack(0, 0, targetDepth, types, groups, random, Math.Max(1000,Math.Min(500000,searchNodeLimit)), cancellation, ref budget, ref result);
            if (result != null) { result.Number = number; result.Difficulty = tier; result.Theme = "Spider"; }
            return result;
        }
        void Validate(int availableTypes)
        {
            if (settings.minimumTypes < 2 || settings.minimumTypes > settings.maximumTypes || settings.minimumTypes > settings.maximumCuts || settings.maximumTypes > availableTypes || settings.maximumTypes > 12)
                throw new ArgumentException("Spider type range must fit the available catalog and legal groups on a 5x5 board.");
            if (settings.minimumCuts < 9 || settings.maximumCuts > 12 || settings.minimumCuts > settings.maximumCuts)
                throw new ArgumentException("Spider cut range must fit pairs/triples on 25 cells (9-12).");
            if (settings.maximumFlowersPerType < 2 || settings.minimumTypes * settings.maximumFlowersPerType < 25)
                throw new ArgumentException("Spider per-type capacity cannot cover a full board.");
        }
        bool Pack(uint occupied, int depth, int targetDepth, int types, List<Placement> groups,
            Random random, int solutionSearchLimit, CancellationToken cancellation, ref int budget, ref BouquetLevel result)
        {
            cancellation.ThrowIfCancellationRequested();
            if (--budget <= 0) return false;
            int empty = 25 - ExperimentBoardSearch.Count(occupied);
            if (empty == 0)
            {
                if ((targetDepth > 0 && depth != targetDepth) || groups.Count < types || groups.Count < settings.minimumCuts || groups.Count > settings.maximumCuts) return false;
                result = Color(groups, types, random, solutionSearchLimit, cancellation);
                return result != null;
            }
            if (empty == 1 || groups.Count + (empty + 2) / 3 > settings.maximumCuts || groups.Count + empty / 2 < settings.minimumCuts || depth + empty / 2 < targetDepth) return false;
            var options = new List<Pattern>();
            if (depth < targetDepth && groups.Count > 0)
            {
                // Extend the deepest open portion of the web before filling unrelated cells.
                uint frontier = 0;
                foreach (var g in groups) if (g.Depth == depth) frontier |= g.Pattern.Gaps & ~occupied;
                if (frontier == 0) return false;
                foreach (var p in patterns) if ((p.Path & occupied) == 0 && (p.Flowers & frontier) != 0) options.Add(p);
            }
            else
            {
                // Complete the web by covering the most constrained empty cell first.
                List<Pattern> best = null;
                for (int i = 0; i < 25; i++) if ((occupied & (1u << i)) == 0)
                {
                    var choices = new List<Pattern>();
                    foreach (var p in patterns) if ((p.Path & occupied) == 0 && (p.Flowers & (1u << i)) != 0) choices.Add(p);
                    if (choices.Count == 0) return false;
                    if (best == null || choices.Count < best.Count) best = choices;
                }
                options = best;
            }
            OrderWithDiagonalPreference(options, random, settings.solutionMode == SpiderSolutionMode.ExactCutOrder ? 2 : 4);
            foreach (var p in options)
            {
                int nextDepth = 1;
                foreach (var g in groups) if ((g.Pattern.Gaps & p.Flowers) != 0) nextDepth = Math.Max(nextDepth, g.Depth + 1);
                if (targetDepth > 0 && nextDepth > targetDepth) continue;
                groups.Add(new Placement { Pattern = p, Depth = nextDepth });
                if (Pack(occupied | p.Flowers, Math.Max(depth, nextDepth), targetDepth, types, groups, random, solutionSearchLimit, cancellation, ref budget, ref result)) return true;
                groups.RemoveAt(groups.Count - 1);
                if (budget <= 0) break;
            }
            return false;
        }
        // A soft construction preference, independent of profile/depth/solution rules.
        // Both diagonal slopes receive the same weight; cardinal options remain available
        // for constrained cells and backtracking instead of rejecting otherwise valid webs.
        static void OrderWithDiagonalPreference(List<Pattern> options, Random random, int weight)
        {
            BouquetBoardExperiments.Shuffle(options, random);
            var diagonal = new List<Pattern>();
            var cardinal = new List<Pattern>();
            foreach (var p in options)
                if (p.Start / 5 != p.End / 5 && p.Start % 5 != p.End % 5) diagonal.Add(p);
                else cardinal.Add(p);
            options.Clear();
            int d = 0, c = 0;
            while (d < diagonal.Count && c < cardinal.Count)
            {
                int diagonalWeight = (diagonal.Count - d) * weight;
                if (random.Next(diagonalWeight + cardinal.Count - c) < diagonalWeight)
                    options.Add(diagonal[d++]);
                else options.Add(cardinal[c++]);
            }
            while (d < diagonal.Count) options.Add(diagonal[d++]);
            while (c < cardinal.Count) options.Add(cardinal[c++]);
        }
        BouquetLevel Color(List<Placement> groups, int types, Random random, int solutionSearchLimit, CancellationToken cancellation)
        {
            int count = groups.Count, blocked = 0, joins = 0;
            var conflicts = new bool[count, count];
            for (int a = 0; a < count; a++)
            {
                int blockers = 0;
                for (int b = a + 1; b < count; b++) if ((groups[a].Pattern.Gaps & groups[b].Pattern.Flowers) != 0)
                { conflicts[a,b] = conflicts[b,a] = true; blockers++; }
                if (blockers > 0) blocked++;
                if (blockers >= 2) joins++;
            }
            // Branching is retained for independent-order and legacy modes; it would
            // contradict strict single-order uniqueness.
            if (!freeFlow && settings.solutionMode != SpiderSolutionMode.ExactCutOrder && joins == 0) return null;
            for (int attempt = 0; attempt < (settings.requireUniqueSolution ? 48 : 1); attempt++)
            {
                var colors = new int[count]; var totals = new int[types + 1];
                if (!Assign(groups, conflicts, colors, totals, cancellation, random)) continue;
                var cells = new int[25]; var solution = new List<Cut>();
                for (int g = 0; g < count; g++)
                {
                    for (int i = 0; i < 25; i++) if ((groups[g].Pattern.Flowers & (1u << i)) != 0) cells[i] = colors[g];
                    solution.Add(new Cut(groups[g].Pattern.Start, groups[g].Pattern.End));
                }
                solution.Reverse();
                if (settings.requireUniqueSolution)
                {
                    int solutions = settings.solutionMode == SpiderSolutionMode.ExactCutOrder
                        ? BouquetBoardExperiments.CountSolutions(cells, solutionSearchLimit, cancellation)
                        : BouquetBoardExperiments.CountSolutionCutSets(cells, solutionSearchLimit, cancellation);
                    if (solutions != 1) continue;
                }
                int depth = 0; foreach (var g in groups) depth = Math.Max(depth, g.Depth);
                return new BouquetLevel { Cells = cells, Solution = solution, Dependencies = blocked, DependencyChainLength = depth };
            }
            return null;
        }
        bool Assign(List<Placement> groups,bool[,] conflicts,int[] colors,int[] totals,CancellationToken cancellation,Random random)
        {
            int types=totals.Length-1;
            for(int index=0;index<groups.Count;index++)
            {
                cancellation.ThrowIfCancellationRequested();
                // Introduce all types before repeating. Strict mode may permute subsequent
                // cycles to avoid alternate pairings; legacy mode keeps its fixed order.
                int type=index%types+1;
                if (settings.requireUniqueSolution && index >= types)
                {
                    var choices = new List<int>();
                    for (int t=1;t<=types;t++)
                    {
                        bool used=false;
                        for(int previous=index-index%types;previous<index;previous++) if(colors[previous]==t)used=true;
                        if(!used)choices.Add(t);
                    }
                    BouquetBoardExperiments.Shuffle(choices,random);
                    type=0;
                    foreach(int t in choices)
                    {
                        if(totals[t]+ExperimentBoardSearch.Count(groups[index].Pattern.Flowers)>settings.maximumFlowersPerType)continue;
                        bool blocked=false;for(int previous=0;previous<index;previous++)if(conflicts[index,previous]&&colors[previous]==t)blocked=true;
                        if(!blocked){type=t;break;}
                    }
                    if(type==0)return false;
                }
                int flowers=ExperimentBoardSearch.Count(groups[index].Pattern.Flowers);
                if(totals[type]+flowers>settings.maximumFlowersPerType)return false;
                for(int previous=0;previous<index;previous++)
                    if(conflicts[index,previous]&&colors[previous]==type)return false;
                colors[index]=type;totals[type]+=flowers;
            }
            return true;
        }
    }
}
