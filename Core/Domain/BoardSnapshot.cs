using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Domain
{
    public sealed class BoardSnapshot
    {
        private readonly int[] cells;
        public BoardDefinition Definition { get; }
        public int Size => Definition.Size;
        public int Revision { get; }
        public int Moves { get; }
        public int Remaining { get; }
        public bool IsSolved => Remaining == 0;
        public IReadOnlyList<int> Collected { get; }

        internal BoardSnapshot(BoardDefinition definition, int[] cells, int moves, int revision)
        {
            Definition = definition; this.cells = (int[])cells.Clone(); Moves = moves; Revision = revision;
            var totals = new int[definition.FlowerIds.Count + 1];
            foreach (int type in definition.CopyCells()) if (type > 0) totals[type]++;
            int remaining = 0;
            foreach (int type in cells) if (type > 0) { totals[type]--; remaining++; }
            Collected = new ReadOnlyCollection<int>(totals); Remaining = remaining;
        }

        public int GetCell(int index)
        {
            if (index < 0 || index >= cells.Length) throw new ArgumentOutOfRangeException(nameof(index));
            return cells[index];
        }
        public int[] CopyCells() => (int[])cells.Clone();
    }
}
