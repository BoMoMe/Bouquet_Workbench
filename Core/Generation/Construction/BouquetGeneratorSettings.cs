using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    [Serializable]
    internal sealed class BouquetGeneratorSettings
    {
        public bool difficultySizedBoards;
        public int largerBoardStartLevel = 79;
        public int challengeFullBoardLevel = 159;
        public int mediumCandidateCount = 192, hardCandidateCount = 768;
        public bool hardOnlyExperiment;
        public int hardExperimentTier = 1;
        public int boardSize = 5;
        public int levelsPerStage = 3, maximumStage = 12;
        public int initialFlowers = 10, maximumFlowers = 22;
        public int initialTypes = 3, stagesPerNewType = 2;
        public int maximumTypes = 8;
        public int diagonalStage = 2, gapStage = 2;
        public int candidateCount = 48, placementAttempts = 240;
        public int seed = 0;
        // -1 rotates themes; 0..10 locks one theme for previews or a themed campaign.
        public int themeIndex = -1;
        // Legacy serialized intervals retained for compatibility; the phased progression replaces them.
        public int hardEvery = 8, pinchEvery = 20;
    }
}
