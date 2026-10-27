using System;

namespace Bomome.Bouquet.Domain
{
    // Rating uses a playable reference solution when an exact optimum is not proven.
    // Solver time budgets must not reduce the reward for matching/beating that target.
    public static class BoardRating
    {
        public static int TargetCuts(int certifiedCuts, int? provenMinimum)
        {
            if (certifiedCuts < 1) throw new ArgumentOutOfRangeException(nameof(certifiedCuts));
            if (provenMinimum.HasValue && provenMinimum.Value < 1) throw new ArgumentOutOfRangeException(nameof(provenMinimum));
            return provenMinimum.HasValue ? Math.Min(certifiedCuts, provenMinimum.Value) : certifiedCuts;
        }
        public static int Stars(int moves, int targetCuts, bool ratingBoostUsed)
        {
            if (moves < 0) throw new ArgumentOutOfRangeException(nameof(moves));
            if (targetCuts < 1) throw new ArgumentOutOfRangeException(nameof(targetCuts));
            int stars = moves <= targetCuts ? 3 : 2;
            return ratingBoostUsed ? stars - 1 : stars;
        }
    }
}
