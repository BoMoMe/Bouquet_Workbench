using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class ExperimentBoardSearch
    {
        internal struct Move { public uint Mask, Blockers, Ends; public int Start, End; }
        readonly List<Move> lines = new List<Move>();
        readonly List<uint> types = new List<uint>();
        readonly Dictionary<uint, bool> known = new Dictionary<uint, bool>();
        readonly Dictionary<uint, bool> alternativeSets = new Dictionary<uint, bool>();
        readonly Dictionary<uint, int> solutionCounts = new Dictionary<uint, int>();
        readonly Dictionary<uint, Move> winning = new Dictionary<uint, Move>();
        readonly CancellationToken cancellation;
        readonly int limit;
        int visited;
        public uint Initial { get; private set; }
        public ExperimentBoardSearch(int[] cells, int nodeLimit, CancellationToken token)
        {
            limit = nodeLimit; cancellation = token;
            var masks = new SortedDictionary<int, uint>();
            for (int i = 0; i < 25; i++) if (cells[i] > 0)
            { Initial |= 1u << i; masks.TryGetValue(cells[i], out uint mask); masks[cells[i]] = mask | (1u << i); }
            types.AddRange(masks.Values);
            for (int a = 0; a < 25; a++) if (cells[a] > 0)
                for (int b = a + 1; b < 25; b++) if (cells[a] == cells[b])
                {
                    var path = BouquetDrag.Path(a, b);
                    if (path.Count < 2) continue;
                    var move = new Move { Start = a, End = b, Ends = (1u << a) | (1u << b) };
                    foreach (int p in path) if (cells[p] == cells[a]) move.Mask |= 1u << p; else if (cells[p] > 0) move.Blockers |= 1u << p;
                    lines.Add(move);
                }
        }
        internal static int Count(uint mask) { int n = 0; while (mask != 0) { mask &= mask - 1; n++; } return n; }
        public bool HasSingleton(uint state)
        { foreach (uint type in types) if (Count(type & state) == 1) return true; return false; }
        public List<Move> Moves(uint state)
        {
            var result = new List<Move>(); var seen = new HashSet<uint>();
            foreach (var line in lines)
            {
                if ((line.Ends & state) != line.Ends || (line.Blockers & state) != 0) continue;
                var move = line; move.Mask &= state;
                if (seen.Add(move.Mask)) result.Add(move);
            }
            result.Sort((a, b) => { int order = Count(b.Mask).CompareTo(Count(a.Mask)); return order != 0 ? order : a.Mask.CompareTo(b.Mask); });
            return result;
        }
        public bool Solve(uint state)
        {
            cancellation.ThrowIfCancellationRequested();
            if (state == 0) return true;
            if (known.TryGetValue(state, out bool result)) return result;
            if (++visited > limit) throw new ExperimentSearchLimitException();
            if (HasSingleton(state)) { known[state] = false; return false; }
            foreach (var move in Moves(state)) if (Solve(state & ~move.Mask))
            { winning[state] = move; known[state] = true; return true; }
            known[state] = false; return false;
        }
        public int CountSolutions(uint state)
        {
            cancellation.ThrowIfCancellationRequested();
            if (state == 0) return 1;
            if (solutionCounts.TryGetValue(state, out int count)) return count;
            if (++visited > limit) throw new ExperimentSearchLimitException();
            if (HasSingleton(state)) return solutionCounts[state] = 0;
            int total = 0;
            foreach (var move in Moves(state))
            {
                total += CountSolutions(state & ~move.Mask);
                if (total >= 2) return solutionCounts[state] = 2;
            }
            return solutionCounts[state] = total;
        }
        public bool HasAlternativeCutSet(uint state, HashSet<uint> expected)
        {
            cancellation.ThrowIfCancellationRequested();
            if(state==0)return false;
            if(alternativeSets.TryGetValue(state,out bool knownAlternative))return knownAlternative;
            if(++visited>limit)throw new ExperimentSearchLimitException();
            if(HasSingleton(state))return alternativeSets[state]=false;
            foreach(var move in Moves(state))
            {
                uint next=state&~move.Mask;
                if(!expected.Contains(move.Mask) ? Solve(next) : HasAlternativeCutSet(next,expected))
                    return alternativeSets[state]=true;
            }
            return alternativeSets[state]=false;
        }
        public List<Cut> Solution()
        {
            if (!Solve(Initial)) return null;
            var cuts = new List<Cut>(); uint state = Initial;
            while (state != 0) { var move = winning[state]; cuts.Add(new Cut(move.Start, move.End)); state &= ~move.Mask; }
            return cuts;
        }
    }
}
