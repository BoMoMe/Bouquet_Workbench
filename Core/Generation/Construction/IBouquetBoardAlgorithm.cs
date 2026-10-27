using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal interface IBouquetBoardAlgorithm
    {
        BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit, CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null);
    }
}
