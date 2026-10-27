using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class InterlockWeaveAlgorithm : IBouquetBoardAlgorithm
    {
        sealed class Pattern { public uint Path, Flowers; public int Start, End; }
        static readonly List<Pattern> patterns = Patterns();
        static List<Pattern> Patterns()
        {
            var result = new List<Pattern>();
            for (int a = 0; a < 25; a++) for (int b = a + 1; b < 25; b++)
            {
                var path = BouquetDrag.Path(a, b); if (path.Count < 2) continue;
                uint span = 0; foreach (int i in path) span |= 1u << i;
                for (int subset = 0; subset < 1 << (path.Count - 2); subset++)
                {
                    uint flowers = (1u << a) | (1u << b);
                    for (int j = 1; j < path.Count - 1; j++) if ((subset & (1 << (j - 1))) != 0) flowers |= 1u << path[j];
                    result.Add(new Pattern { Path = span, Flowers = flowers, Start = a, End = b });
                }
            }
            return result;
        }
        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit, CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null)
        {
            var groups = new List<Pattern>(); int budget = 1500;
            if (!Pack(0, groups, random, cancellation, ref budget)) return null;
            var cells = new int[25]; var solution = new List<Cut>();
            for (int g = 0; g < groups.Count; g++)
            {
                var group = groups[g];
                int type = BouquetBoardExperiments.ChooseType(random, availableTypes);
                for (int i = 0; i < 25; i++) if ((group.Flowers & (1u << i)) != 0) cells[i] = type;
                solution.Add(new Cut(group.Start, group.End));
            }
            solution.Reverse();
            return new BouquetLevel { Cells = cells, Solution = solution };
        }
        static bool Pack(uint occupied, List<Pattern> groups, Random random, CancellationToken cancellation, ref int budget)
        {
            cancellation.ThrowIfCancellationRequested();
            if (occupied == (1u << 25) - 1) return true;
            if (--budget <= 0 || ExperimentBoardSearch.Count(occupied) == 24) return false;
            // Choose the empty cell with the fewest ways to cover it, then randomize its legal patterns.
            List<Pattern> choices = null;
            for (int i = 0; i < 25; i++) if ((occupied & (1u << i)) == 0)
            {
                var options = new List<Pattern>();
                foreach (var p in patterns) if ((p.Path & occupied) == 0 && (p.Flowers & (1u << i)) != 0) options.Add(p);
                if (options.Count == 0) return false;
                if (choices == null || options.Count < choices.Count) choices = options;
            }
            BouquetBoardExperiments.Shuffle(choices, random);
            foreach (var pattern in choices)
            {
                groups.Add(pattern);
                if (Pack(occupied | pattern.Flowers, groups, random, cancellation, ref budget)) return true;
                groups.RemoveAt(groups.Count - 1);
                if (budget <= 0) break;
            }
            return false;
        }
    }
}
