using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Domain
{
    public enum CutStatus { Valid, OutsideBoard, EmptyStart, NotStraight, Blocked, TooFewFlowers }

    public sealed class CutPreview
    {
        public CutStatus Status { get; }
        public bool IsValid => Status == CutStatus.Valid;
        public IReadOnlyList<int> Path { get; }
        public IReadOnlyList<int> Flowers { get; }
        public IReadOnlyList<int> Blockers { get; }
        internal CutPreview(CutStatus status, int[] path, int[] flowers, int[] blockers)
        {
            Status = status;
            Path = new ReadOnlyCollection<int>(path ?? Array.Empty<int>());
            Flowers = new ReadOnlyCollection<int>(flowers ?? Array.Empty<int>());
            Blockers = new ReadOnlyCollection<int>(blockers ?? Array.Empty<int>());
        }
    }
}
