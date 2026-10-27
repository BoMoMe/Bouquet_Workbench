using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal enum DependencyGuardStatus { Preserved, Bypass, Unknown }

    internal sealed class DependencyGuardResult
    {
        public DependencyGuardStatus Status;
        public uint State, Move, ProtectedFlowers, Blockers;
        public int States;
    }

    internal static class PushInsertDependencyGuard
    {
        // A bounded traversal of winning states, independent of the recorded cut
        // order. Losing alternatives remain valid traps. Preserved is returned
        // only after the reachable winning-state queue has been exhausted.
        public static DependencyGuardResult Check(int[] cells, uint[] flowers, uint[] blockers,
            int nodeLimit, CancellationToken cancellation)
        {
            if (cells == null || cells.Length != 25 || flowers == null || blockers == null || flowers.Length != blockers.Length || nodeLimit < 1)
                throw new ArgumentException("Dependency guard needs a 5x5 board, paired dependency masks and a positive budget.");
            var search = new ExperimentBoardSearch(cells, nodeLimit, cancellation);
            var queue = new Queue<uint>(); var seen = new HashSet<uint>();
            queue.Enqueue(search.Initial); seen.Add(search.Initial);
            int visited = 0;
            try
            {
                while (queue.Count > 0)
                {
                    cancellation.ThrowIfCancellationRequested();
                    uint state = queue.Dequeue();
                    if (++visited > nodeLimit) return new DependencyGuardResult { Status = DependencyGuardStatus.Unknown, States = visited };
                    var moves = search.Moves(state);
                    // Test immediate witnesses before expanding the next layer.
                    foreach (var move in moves)
                    {
                        for (int d = 0; d < flowers.Length; d++)
                        {
                            if ((move.Mask & flowers[d]) == 0 || (state & blockers[d]) == 0) continue;
                            if (search.Solve(state & ~move.Mask))
                                return new DependencyGuardResult { Status = DependencyGuardStatus.Bypass,
                                    State = state, Move = move.Mask, ProtectedFlowers = flowers[d],
                                    Blockers = state & blockers[d], States = visited };
                        }
                    }
                    foreach (var move in moves)
                    {
                        uint child = state & ~move.Mask;
                        if (!seen.Contains(child) && search.Solve(child)) { seen.Add(child); queue.Enqueue(child); }
                    }
                }
                return new DependencyGuardResult { Status = DependencyGuardStatus.Preserved, States = visited };
            }
            catch (ExperimentSearchLimitException)
            { return new DependencyGuardResult { Status = DependencyGuardStatus.Unknown, States = visited }; }
        }
    }
}
