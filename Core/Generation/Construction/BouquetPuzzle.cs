using System;
using System.Collections.Generic;
using Bomome.Bouquet.Domain;

namespace Bomome.Bouquet.Generation.Construction
{
    // Compatibility vocabulary for retained algorithms; all rule decisions use the production domain.
    internal static class BouquetPuzzle
    {
        public static int GridSize(int[] cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            int size = (int)Math.Sqrt(cells.Length);
            BoardGeometry.ValidateSize(size);
            if (size * size != cells.Length) throw new ArgumentException("Board must be square.", nameof(cells));
            return size;
        }
        public static List<int> Selection(int[] cells, int start, int end)
        {
            var preview = BoardRules.Preview(cells, GridSize(cells), start, end);
            return preview.IsValid ? new List<int>(preview.Flowers) : new List<int>();
        }
    }
}
