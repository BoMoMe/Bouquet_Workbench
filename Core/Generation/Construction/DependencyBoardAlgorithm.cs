using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class DependencyBoardAlgorithm : IBouquetBoardAlgorithm
    {
        sealed class Pattern
        {
            public uint Path, Flowers, Gap;
            public int Start, End;
        }
        const uint Full = (1u << 25) - 1;
        static readonly List<Pattern> links = Patterns(true);
        static readonly List<Pattern> solids = Patterns(false);
        readonly DependencyChainSettings settings;
        readonly bool freeFlow;
        public DependencyBoardAlgorithm(DependencyChainSettings settings = null, bool freeFlow = false)
        { this.settings = settings ?? new DependencyChainSettings(); this.freeFlow=freeFlow; }

        static List<Pattern> Patterns(bool withGap)
        {
            var result = new List<Pattern>();
            for (int a = 0; a < 25; a++) for (int b = a + 1; b < 25; b++)
            {
                var path = BouquetDrag.Path(a, b);
                int count = path.Count;
                if (count < (withGap ? 3 : 2) || count > (withGap ? 4 : 3)) continue;
                uint mask = 0; foreach (int i in path) mask |= 1u << i;
                if (!withGap) result.Add(new Pattern { Path = mask, Flowers = mask, Start = a, End = b });
                else for (int hole = 1; hole < count - 1; hole++)
                {
                    uint gap = 1u << path[hole];
                    result.Add(new Pattern { Path = mask, Flowers = mask & ~gap, Gap = gap, Start = a, End = b });
                }
            }
            return result;
        }
        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit, CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null)
        {
            if (availableTypes < 2) throw new ArgumentException("Dependency requires at least two flower types to create blockers.");
            var tier = freeFlow ? BouquetDifficulty.Regular : profileDifficulty ?? BouquetBoardExperiments.Difficulty(number);
            int minimum = freeFlow ? 2 : tier == BouquetDifficulty.Easy ? settings.easyMinimum : tier == BouquetDifficulty.Medium ? settings.mediumMinimum : settings.hardMinimum;
            int maximum = freeFlow ? 8 : tier == BouquetDifficulty.Easy ? settings.easyMaximum : tier == BouquetDifficulty.Medium ? settings.mediumMaximum : settings.hardMaximum;
            if (minimum < 2 || maximum > 8 || minimum > maximum)
                throw new ArgumentException("Dependency chain ranges must be ordered and between 2 and 8 cuts.");
            int length = random.Next(minimum, maximum + 1);
            var chain = new List<Pattern>(); var filler = new List<Pattern>();
            int budget = Math.Max(1000, Math.Min(1000000, settings.constructionNodeLimit));
            var failed = new HashSet<ulong>();
            if (!Extend(0, 0, length, chain, filler, random, cancellation, failed, ref budget)) return null;
            var cells = new int[25]; var solution = new List<Cut>();
            // Only adjacent chain groups must differ: a matching flower cannot block a cut.
            int previousType = 0;
            foreach (var group in chain)
            {
                int type = BouquetBoardExperiments.ChooseType(random, availableTypes, previousType);
                Paint(cells, group, type);
                previousType = type;
            }
            foreach (var group in filler)
                Paint(cells, group, BouquetBoardExperiments.ChooseType(random, availableTypes));
            // Resolve the constructed chain first; filler cuts remain available from the start.
            for (int i = chain.Count - 1; i >= 0; i--) solution.Add(new Cut(chain[i].Start, chain[i].End));
            foreach (var group in filler) solution.Add(new Cut(group.Start, group.End));
            return new BouquetLevel { Number = number, Cells = cells, Solution = solution, Difficulty = tier,
                Theme = "Dependency", Dependencies = length - 1, DependencyChainLength = length };
        }
        static void Paint(int[] cells, Pattern group, int type)
        { for (int i = 0; i < 25; i++) if ((group.Flowers & (1u << i)) != 0) cells[i] = type; }
        static bool Extend(uint occupied, uint gap, int remaining, List<Pattern> chain, List<Pattern> filler,
            Random random, CancellationToken cancellation, HashSet<ulong> failed, ref int budget)
        {
            cancellation.ThrowIfCancellationRequested();
            if (--budget <= 0 || 25 - ExperimentBoardSearch.Count(occupied) < 2 * remaining) return false;
            if (remaining == 0)
                return Fill(occupied, filler, random, cancellation, new HashSet<uint>(), ref budget);
            // Occupancy + open hole + remaining depth completely describe future construction choices.
            ulong key = occupied | ((ulong)gap << 25) | ((ulong)remaining << 50);
            if (failed.Contains(key)) return false;
            var options = new List<Pattern>();
            foreach (var p in remaining == 1 ? solids : links)
                if ((p.Path & occupied) == 0 && (gap == 0 || (p.Flowers & gap) != 0)) options.Add(p);
            BouquetBoardExperiments.Shuffle(options, random);
            foreach (var p in options)
            {
                chain.Add(p);
                if (Extend(occupied | p.Flowers, p.Gap, remaining - 1, chain, filler, random, cancellation, failed, ref budget)) return true;
                chain.RemoveAt(chain.Count - 1);
                if (budget <= 0) break;
            }
            failed.Add(key); return false;
        }
        static bool Fill(uint occupied, List<Pattern> filler, Random random, CancellationToken cancellation,
            HashSet<uint> failed, ref int budget)
        {
            cancellation.ThrowIfCancellationRequested();
            if (occupied == Full) return true;
            if (--budget <= 0 || failed.Contains(occupied)) return false;
            List<Pattern> options = null;
            for (int i = 0; i < 25; i++) if ((occupied & (1u << i)) == 0)
            {
                var choices = new List<Pattern>();
                foreach (var p in solids) if ((p.Flowers & occupied) == 0 && (p.Flowers & (1u << i)) != 0) choices.Add(p);
                if (choices.Count == 0) { failed.Add(occupied); return false; }
                if (options == null || choices.Count < options.Count) options = choices;
            }
            BouquetBoardExperiments.Shuffle(options, random);
            foreach (var p in options)
            {
                filler.Add(p);
                if (Fill(occupied | p.Flowers, filler, random, cancellation, failed, ref budget)) return true;
                filler.RemoveAt(filler.Count - 1);
                if (budget <= 0) break;
            }
            failed.Add(occupied); return false;
        }
    }
}
