using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Domain
{
    public enum BoardSearchStatus { Found, Unsolvable, BudgetExceeded }

    public sealed class BoardSearchResult
    {
        public BoardSearchStatus Status { get; }
        public IReadOnlyList<BoardCut> Solution { get; }
        public bool IsMinimum { get; }
        public int VisitedNodes { get; }
        internal BoardSearchResult(BoardSearchStatus status, List<BoardCut> solution, bool minimum, int nodes)
        {
            Status = status; Solution = new ReadOnlyCollection<BoardCut>(solution.ToArray());
            IsMinimum = minimum; VisitedNodes = nodes;
        }
    }
}
