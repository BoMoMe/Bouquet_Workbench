using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    // Game-owned candidate selection, not a difficulty tier. Unknown search rejects
    // the candidate; it never becomes evidence of a trap.
    internal static class PrebuiltDecisionQuality
    {
        // Sample alternative winning routes for two cuts after the early-middle checkpoint. Bound the
        // breadth separately from the shared search-node and generation-time budgets.
        const int FollowupCuts = 2, MaximumStates = 24;

        public static double Evaluate(BouquetLevel board, int searchNodes, CancellationToken cancellation)
        {
            var search = new ExperimentBoardSearch(board.Cells, searchNodes, cancellation);
            uint state = search.Initial;
            foreach (var cut in board.Solution)
            {
                if (ExperimentBoardSearch.Count(state) * 4 <= ExperimentBoardSearch.Count(search.Initial) * 3) break;
                foreach (int cell in BouquetDrag.Path(cut.Start, cut.End)) state &= ~(1u << cell);
            }
            var frontier = new List<uint> { state };
            var seen = new HashSet<uint>();
            double quality = 0;
            int evaluated = 0;
            try
            {
                for (int step = 0; step <= FollowupCuts; step++)
                {
                    var next = new List<uint>();
                    foreach (uint current in frontier)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        if (evaluated == MaximumStates) break;
                        if (!seen.Add(current) || current == 0) continue;
                        int safe = 0, losses = 0, deferred = 0;
                        var moves = search.Moves(current);
                        foreach (var move in moves)
                        {
                            uint child = current & ~move.Mask;
                            if (search.Solve(child)) { safe++; next.Add(child); }
                            else
                            {
                                losses++;
                                if (!search.HasSingleton(child)) deferred++;
                            }
                        }
                        // Require a consequential, non-obvious decision in the early middle.
                        // Later stages may naturally simplify; do not force unique solutions.
                        if (step == 0 && (safe == 0 || losses == 0 || deferred == 0)) return -1;
                        if (safe > 0 && losses > 0)
                            quality += 1.0 + (double)deferred / moves.Count;
                        evaluated++;
                    }
                    frontier = next;
                }
                return evaluated == 0 ? -1 : quality / evaluated;
            }
            catch (ExperimentSearchLimitException) { return -1; }
        }
    }
}
