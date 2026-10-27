using System;
using System.Collections.Generic;

namespace Bomome.Bouquet.Domain
{
    public static class BoardRules
    {
        public static CutPreview Preview(IReadOnlyList<int> cells, int size, int start, int end)
        {
            BoardGeometry.ValidateSize(size);
            if (cells == null || cells.Count != size * size) throw new ArgumentException("Cell count must match board size.", nameof(cells));
            if (start < 0 || end < 0 || start >= cells.Count || end >= cells.Count)
                return new CutPreview(CutStatus.OutsideBoard, null, null, null);
            if (cells[start] == 0) return new CutPreview(CutStatus.EmptyStart, null, null, null);
            int[] path = BoardGeometry.Trace(size, start, end);
            if (path.Length == 0) return new CutPreview(CutStatus.NotStraight, path, null, null);
            var flowers = new List<int>(); var blockers = new List<int>();
            foreach (int index in path)
            {
                if (cells[index] == cells[start]) flowers.Add(index);
                else if (cells[index] > 0) blockers.Add(index);
            }
            var status = blockers.Count > 0 ? CutStatus.Blocked : flowers.Count < 2 ? CutStatus.TooFewFlowers : CutStatus.Valid;
            return new CutPreview(status, path, flowers.ToArray(), blockers.ToArray());
        }
    }
}
