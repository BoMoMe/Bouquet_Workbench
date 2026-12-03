internal static class ManualPivotProof
{
    internal static bool IsProvenDead(int[] cells, int size, IReadOnlyList<int> pivots, CancellationToken cancellation)
    {
        var cuts = new List<(ulong Ends, ulong Matching, ulong Blocking)>();
        ulong occupied = 0;
        for (int start = 0; start < cells.Length; start++)
        {
            if (cells[start] == 0) continue;
            occupied |= 1UL << start;
            for (int end = start + 1; end < cells.Length; end++)
            {
                if (cells[start] != cells[end]) continue;
                AddPath(LabGeometry.Trace(size, start, end));
                foreach (int pivot in pivots)
                {
                    if (pivot == start || pivot == end) continue;
                    bool horizontalFirst = start / size == pivot / size && end % size == pivot % size;
                    bool verticalFirst = start % size == pivot % size && end / size == pivot / size;
                    if (horizontalFirst || verticalFirst)
                        AddPath(LabGeometry.Trace(size, new Bomome.Bouquet.Domain.BoardCut(start, end, pivot)));
                }

                void AddPath(int[] span)
                {
                    if (span.Length == 0) return;
                    ulong matching = 0, blocking = 0;
                    foreach (int cell in span)
                    {
                        if (cells[cell] == cells[start]) matching |= 1UL << cell;
                        else if (cells[cell] != 0) blocking |= 1UL << cell;
                    }
                    cuts.Add(((1UL << start) | (1UL << end), matching, blocking));
                }
            }
        }

        var visited = new HashSet<ulong>();
        return Search(occupied);

        bool Search(ulong state)
        {
            cancellation.ThrowIfCancellationRequested();
            // Exhaustion or budget limit cannot prove that the Pivot is required.
            if (state == 0 || visited.Count >= 100000) return false;
            if (!visited.Add(state)) return true;
            foreach (var cut in cuts)
            {
                if ((state & cut.Ends) != cut.Ends || (state & cut.Blocking) != 0) continue;
                if (!Search(state & ~cut.Matching)) return false;
            }
            return true;
        }
    }
}
