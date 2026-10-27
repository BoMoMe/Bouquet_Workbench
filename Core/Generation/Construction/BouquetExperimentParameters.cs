using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    [Serializable]
    internal sealed class BouquetExperimentParameters
    {
        public BouquetBoardAlgorithm algorithm = BouquetBoardAlgorithm.Spider;
        public BouquetGenerationProfile profile = BouquetGenerationProfile.DifficultyCycle;
        public int seed = 0;
        public int candidates = 48;
        public int searchNodeLimit = 50000;
    }

    // Algorithms construct boards only. Scheduling, palette and difficulty selection live outside them.
    // Return null when a bounded attempt fails; never return an uncertified board as a fallback.
}
