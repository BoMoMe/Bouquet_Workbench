using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class BouquetBoardMetrics
    {
        public int OpeningCuts, SafeOpeningCuts, DeferredTraps, BlockedGroups, GapCuts;
        public double Pressure => 100.0 * (OpeningCuts - SafeOpeningCuts) / Math.Max(1, OpeningCuts)
            + 2 * BlockedGroups + GapCuts + 2 * DeferredTraps;
    }
}
