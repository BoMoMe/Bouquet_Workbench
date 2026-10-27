using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Bomome.Bouquet.Domain
{
    // Snapshot-only search. A budget limit is unknown, never a proof of unsolvability.
    public sealed class BoardSolver
    {
        private readonly struct Move
        {
            public readonly ulong Flowers, Blockers, Ends;
            public readonly BoardCut Cut;
            public Move(ulong flowers, ulong blockers, ulong ends, BoardCut cut)
            { Flowers = flowers; Blockers = blockers; Ends = ends; Cut = cut; }
        }
        private sealed class BudgetExceeded : Exception { }
        private readonly List<Move> moves = new List<Move>();
        private readonly List<ulong> species = new List<ulong>();
        private readonly Dictionary<ulong, int> failed = new Dictionary<ulong, int>();
        private readonly List<BoardCut> solution = new List<BoardCut>();
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private readonly CancellationToken cancellation;
        private readonly int nodeLimit;
        private readonly int timeLimitMilliseconds;
        private readonly ulong initial;
        private int nodes;

        private BoardSolver(BoardSnapshot board, int nodeLimit, int timeLimitMilliseconds, CancellationToken cancellation)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (nodeLimit < 1) throw new ArgumentOutOfRangeException(nameof(nodeLimit));
            if (timeLimitMilliseconds < 1) throw new ArgumentOutOfRangeException(nameof(timeLimitMilliseconds));
            this.nodeLimit = nodeLimit; this.timeLimitMilliseconds = timeLimitMilliseconds; this.cancellation = cancellation;
            var cells = board.CopyCells();
            var masks = new Dictionary<int, ulong>();
            for (int i = 0; i < cells.Length; i++) if (cells[i] > 0)
            {
                initial |= 1UL << i;
                masks.TryGetValue(cells[i], out ulong mask); masks[cells[i]] = mask | (1UL << i);
            }
            species.AddRange(masks.Values);
            for (int a = 0; a < cells.Length; a++)
            {
                cancellation.ThrowIfCancellationRequested();
                for (int b = a + 1; b < cells.Length; b++) if (cells[a] > 0 && cells[a] == cells[b])
                {
                    var path = BoardGeometry.Trace(board.Size, a, b);
                    if (path.Length < 2) continue;
                    ulong flowers = 0, blockers = 0;
                    foreach (int i in path)
                    {
                        if (cells[i] == cells[a]) flowers |= 1UL << i;
                        else if (cells[i] > 0) blockers |= 1UL << i;
                    }
                    moves.Add(new Move(flowers, blockers, (1UL << a) | (1UL << b), new BoardCut(a, b)));
                }
            }
            moves.Sort((a, b) =>
            {
                int order = Count(b.Flowers).CompareTo(Count(a.Flowers));
                if (order != 0) return order;
                order = a.Cut.Start.CompareTo(b.Cut.Start);
                return order != 0 ? order : a.Cut.End.CompareTo(b.Cut.End);
            });
        }

        public static BoardSearchResult Find(BoardSnapshot board, int nodeLimit, int timeLimitMilliseconds,
            bool minimum = false, CancellationToken cancellation = default)
        {
            cancellation.ThrowIfCancellationRequested();
            var solver = new BoardSolver(board, nodeLimit, timeLimitMilliseconds, cancellation);
            try
            {
                int maximum = Count(solver.initial) / 2;
                if (minimum)
                {
                    for (int depth = solver.LowerBound(solver.initial); depth <= maximum; depth++)
                        if (solver.Search(solver.initial, depth)) return solver.Result(BoardSearchStatus.Found, true);
                }
                else if (solver.Search(solver.initial, maximum)) return solver.Result(BoardSearchStatus.Found, false);
                return solver.Result(BoardSearchStatus.Unsolvable, false);
            }
            catch (BudgetExceeded) { return solver.Result(BoardSearchStatus.BudgetExceeded, false); }
        }

        private BoardSearchResult Result(BoardSearchStatus status, bool minimum)
        {
            return new BoardSearchResult(status, status == BoardSearchStatus.Found ? solution : new List<BoardCut>(), minimum, nodes);
        }

        private void CheckBudget()
        {
            cancellation.ThrowIfCancellationRequested();
            if (++nodes > nodeLimit || watch.ElapsedMilliseconds >= timeLimitMilliseconds) throw new BudgetExceeded();
        }

        private int LowerBound(ulong state)
        {
            int bound = 0;
            foreach (ulong mask in species)
            {
                int count = Count(mask & state);
                if (count == 1) return int.MaxValue;
                if (count > 0) bound++;
            }
            return bound;
        }

        private bool Search(ulong state, int depth)
        {
            CheckBudget();
            if (state == 0) return true;
            if (depth <= 0 || LowerBound(state) > depth) return false;
            if (failed.TryGetValue(state, out int prior) && prior >= depth) return false;
            var distinct = new HashSet<ulong>();
            foreach (var move in moves)
            {
                if ((move.Ends & state) != move.Ends || (move.Blockers & state) != 0) continue;
                ulong flowers = move.Flowers & state;
                if (Count(flowers) < 2 || !distinct.Add(flowers)) continue;
                solution.Add(move.Cut);
                if (Search(state & ~flowers, depth - 1)) return true;
                solution.RemoveAt(solution.Count - 1);
            }
            failed[state] = depth;
            return false;
        }

        private static int Count(ulong state)
        {
            int count = 0;
            while (state != 0) { state &= state - 1; count++; }
            return count;
        }
    }
}
