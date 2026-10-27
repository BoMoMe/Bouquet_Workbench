using System;
using System.Collections.Generic;

namespace Bomome.Bouquet.Domain
{
    public sealed class BoardState
    {
        private readonly BoardDefinition definition;
        private int[] cells;
        private int moves;
        private int revision;
        private readonly Stack<BoardChange> history = new Stack<BoardChange>();
        public int Size => definition.Size;
        public bool CanUndo => history.Count > 0;
        public bool IsSolved
        {
            get { foreach (int type in cells) if (type > 0) return false; return true; }
        }
        public BoardSnapshot Snapshot => new BoardSnapshot(definition, cells, moves, revision);

        public BoardState(BoardDefinition definition)
        {
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
            cells = definition.CopyCells();
        }

        public CutPreview Preview(int start, int end) => BoardRules.Preview(cells, Size, start, end);

        public bool TryCut(int start, int end, out BoardChange change)
        {
            var preview = Preview(start, end);
            change = null;
            if (!preview.IsValid) return false;
            var before = Snapshot;
            var affected = new int[preview.Flowers.Count];
            for (int i = 0; i < affected.Length; i++) { affected[i] = preview.Flowers[i]; cells[affected[i]] = 0; }
            moves++;
            change = Commit(BoardCommandKind.Cut, before, affected);
            return true;
        }

        public bool TrySwap(int first, int second, out BoardChange change)
        {
            change = null;
            if (first < 0 || second < 0 || first >= cells.Length || second >= cells.Length ||
                first == second || cells[first] == 0 || cells[second] == 0 || cells[first] == cells[second]) return false;
            var before = Snapshot;
            int type = cells[first]; cells[first] = cells[second]; cells[second] = type;
            change = Commit(BoardCommandKind.Swap, before, new[] { first, second });
            return true;
        }

        public bool TryHarvest(int flowerType, out BoardChange change)
        {
            change = null;
            if (flowerType < 1 || flowerType > definition.FlowerIds.Count) return false;
            var affected = new List<int>();
            for (int i = 0; i < cells.Length; i++) if (cells[i] == flowerType) affected.Add(i);
            if (affected.Count == 0) return false;
            var before = Snapshot;
            foreach (int index in affected) cells[index] = 0;
            moves++;
            change = Commit(BoardCommandKind.Harvest, before, affected.ToArray());
            return true;
        }

        public bool TryUndo(out BoardChange change)
        {
            change = null;
            if (!CanUndo) return false;
            var prior = history.Pop(); var before = Snapshot;
            cells = prior.Before.CopyCells(); moves = prior.Before.Moves; revision++;
            var affected = new int[prior.Cells.Count];
            for (int i = 0; i < affected.Length; i++) affected[i] = prior.Cells[i];
            change = new BoardChange(BoardCommandKind.Undo, before, Snapshot, affected);
            return true;
        }

        // Detached newest-first history for a bounded safe-rewind planner.
        public IReadOnlyList<BoardSnapshot> RewindSnapshots()
        {
            var states = new List<BoardSnapshot> { Snapshot };
            foreach (var change in history) states.Add(change.Before);
            return states.AsReadOnly();
        }

        private BoardChange Commit(BoardCommandKind kind, BoardSnapshot before, int[] affected)
        {
            revision++;
            var change = new BoardChange(kind, before, Snapshot, affected);
            history.Push(change);
            return change;
        }
    }
}
