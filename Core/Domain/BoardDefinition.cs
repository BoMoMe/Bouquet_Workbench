using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Domain
{
    // Flower numbers are local to this immutable definition; saved identity uses FlowerIds.
    public sealed class BoardDefinition
    {
        private readonly int[] cells;
        public string Id { get; }
        public int Revision { get; }
        public int Size { get; }
        public IReadOnlyList<string> FlowerIds { get; }
        public IReadOnlyList<BoardCut> Solution { get; }
        public int FlowerCount { get; }

        public BoardDefinition(string id, int revision, int size, IReadOnlyList<string> flowerIds,
            IReadOnlyList<int> cells, IReadOnlyList<BoardCut> solution)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A stable content ID is required.", nameof(id));
            if (revision < 1) throw new ArgumentOutOfRangeException(nameof(revision));
            BoardGeometry.ValidateSize(size);
            if (cells == null || cells.Count != size * size) throw new ArgumentException("Cell count must match board size.", nameof(cells));
            if (flowerIds == null || flowerIds.Count == 0) throw new ArgumentException("A flower mapping is required.", nameof(flowerIds));
            var names = new string[flowerIds.Count];
            var unique = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < names.Length; i++)
            {
                string value = flowerIds[i];
                if (string.IsNullOrWhiteSpace(value) || !unique.Add(value)) throw new ArgumentException("Flower IDs must be nonempty and unique.", nameof(flowerIds));
                names[i] = value;
            }
            this.cells = new int[cells.Count];
            int count = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i] < 0 || cells[i] > names.Length) throw new ArgumentException("A cell references an unknown flower.", nameof(cells));
                this.cells[i] = cells[i];
                if (cells[i] > 0) count++;
            }
            if (count == 0) throw new ArgumentException("A level cannot be empty.", nameof(cells));
            var cuts = new BoardCut[solution == null ? 0 : solution.Count];
            for (int i = 0; i < cuts.Length; i++) cuts[i] = solution[i];
            Id = id; Revision = revision; Size = size; FlowerCount = count;
            FlowerIds = new ReadOnlyCollection<string>(names);
            Solution = new ReadOnlyCollection<BoardCut>(cuts);
        }

        public int[] CopyCells() => (int[])cells.Clone();

        public bool HasValidCertificate()
        {
            if (Solution.Count == 0) return false;
            var board = new BoardState(this);
            foreach (var cut in Solution)
                if (!board.TryCut(cut.Start, cut.End, out _)) return false;
            return board.IsSolved;
        }
    }
}
