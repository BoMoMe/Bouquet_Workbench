using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Domain
{
    public enum BoardCommandKind { Cut, Swap, Harvest, Undo }

    public sealed class BoardChange
    {
        public BoardCommandKind Kind { get; }
        public BoardSnapshot Before { get; }
        public BoardSnapshot After { get; }
        public IReadOnlyList<int> Cells { get; }
        internal BoardChange(BoardCommandKind kind, BoardSnapshot before, BoardSnapshot after, int[] cells)
        {
            Kind = kind; Before = before; After = after;
            Cells = new ReadOnlyCollection<int>((int[])cells.Clone());
        }
    }
}
