using System;
using Bomome.Bouquet.Domain;

namespace Bomome.Bouquet.Generation
{
    [Serializable]
    public sealed class GenerationTuning
    {
        public int BoardSize = 5;
        public int Candidates = 12;
        public int SearchNodes = 50000;
        public int TimeBudgetMilliseconds = 5000;
        public bool RankCandidates = true;
        public int ThemeIndex = -1;
        public int Stage = 4;
        public int InitialFlowers = 10;
        public int MaximumFlowers = 22;
        public int InitialTypes = 3;
        public int MaximumTypes = 8;
        public int StagesPerNewType = 2;
        public int DiagonalStage = 2;
        public int GapStage = 2;
        public int PlacementAttempts = 240;
        public int DependencyMinimumCuts = 3;
        public int DependencyMaximumCuts = 5;
        public int ConstructionNodes = 200000;
        public int SpiderMinimumTypes = 5;
        public int SpiderMaximumTypes = 6;
        public int SpiderMaximumFlowersPerType = 8;
        public int SpiderMinimumCuts = 10;
        public int SpiderMaximumCuts = 11;
        public int SpiderMinimumDepth = 3;
        public int SpiderMaximumDepth = 7;
        public SpiderConstraint SpiderConstraint = SpiderConstraint.ExactCutOrder;
        // Prebuilt Style: common construction shape, independent of difficulty tier.
        public int PrebuiltStyleMinimumTypes = 5;
        public int PrebuiltStyleMaximumTypes = 6;
        public int PrebuiltStyleMinimumFlowersPerType = 3;
        public int PrebuiltStyleMaximumFlowersPerType = 8;
        public int PrebuiltStyleMinimumDepth = 6;
        public int PrebuiltStyleMaximumDepth = 7;
        public int PrebuiltStyleExtraGapWeightPercent = 20;

        // Push and Insert content limits and soft preferences; no difficulty tiers or uniqueness targets.
        public int PushInsertFlowers = 25;
        public bool PushInsertNoFillers;
        public int PushInsertPreferredChainDepth = 6;
        public int PushInsertMinimumTypes = 5;
        public int PushInsertMaximumTypes = 6;
        public int PushInsertMinimumFlowersPerType = 3;
        public int PushInsertMaximumFlowersPerType = 8;

        public GenerationTuning Copy() => (GenerationTuning)MemberwiseClone();

        public void Validate(GenerationMethod method)
        {
            if (!Enum.IsDefined(typeof(GenerationMethod), method)) throw new ArgumentOutOfRangeException(nameof(method));
            BoardGeometry.ValidateSize(BoardSize);
            if (method != GenerationMethod.ReverseConstruction && BoardSize != 5)
                throw new ArgumentException("This construction strategy supports 5x5 only.");
            if (Candidates < 1 || Candidates > 256 || SearchNodes < 1 || SearchNodes > 1000000 ||
                TimeBudgetMilliseconds < 1 || TimeBudgetMilliseconds > 60000 || ConstructionNodes < 1 || ConstructionNodes > 1000000)
                throw new ArgumentException("Generation budgets are outside supported limits.");
            if (InitialFlowers < 4 || MaximumFlowers < InitialFlowers || MaximumFlowers > 25 ||
                InitialTypes < 1 || MaximumTypes < InitialTypes || MaximumTypes > 8 || Stage < 0 || Stage > 100 ||
                StagesPerNewType < 1 || PlacementAttempts < 1 || PlacementAttempts > 10000 || ThemeIndex < -1 || ThemeIndex > 10)
                throw new ArgumentException("Invalid reverse-construction tuning.");
            if (method == GenerationMethod.Dependency && (DependencyMinimumCuts < 2 || DependencyMaximumCuts > 8 || DependencyMinimumCuts > DependencyMaximumCuts))
                throw new ArgumentException("Dependency cut range must be between two and eight.");
            if (method == GenerationMethod.Spider && (SpiderMinimumTypes < 2 || SpiderMaximumTypes < SpiderMinimumTypes || SpiderMaximumTypes > 12 ||
                SpiderMinimumCuts < 9 || SpiderMaximumCuts > 12 || SpiderMinimumCuts > SpiderMaximumCuts ||
                SpiderMinimumTypes > SpiderMaximumCuts || SpiderMaximumFlowersPerType < 2 || SpiderMinimumTypes * SpiderMaximumFlowersPerType < 25 ||
                SpiderMinimumDepth < 2 || SpiderMaximumDepth > 10 || SpiderMinimumDepth > SpiderMaximumDepth ||
                !Enum.IsDefined(typeof(SpiderConstraint), SpiderConstraint)))
                throw new ArgumentException("Invalid spider construction tuning.");
            if (method == GenerationMethod.PushInsert &&
                (PushInsertFlowers < 4 || PushInsertFlowers > 25 ||
                 PushInsertPreferredChainDepth < 2 || PushInsertPreferredChainDepth > 12 ||
                 PushInsertMinimumTypes < 2 || PushInsertMaximumTypes > 8 || PushInsertMinimumTypes > PushInsertMaximumTypes ||
                 PushInsertMinimumFlowersPerType < 2 || PushInsertMaximumFlowersPerType > 25 ||
                 PushInsertMinimumFlowersPerType > PushInsertMaximumFlowersPerType ||
                 PushInsertMinimumTypes * PushInsertMaximumFlowersPerType < PushInsertFlowers ||
                 PushInsertMaximumTypes * PushInsertMinimumFlowersPerType > PushInsertFlowers))
                throw new ArgumentException("Push and Insert needs feasible flower/type totals on 25 cells.");
            if (method == GenerationMethod.PrebuiltStyle &&
                (PrebuiltStyleMinimumTypes < 2 || PrebuiltStyleMaximumTypes > 8 || PrebuiltStyleMinimumTypes > PrebuiltStyleMaximumTypes ||
                 PrebuiltStyleMinimumFlowersPerType < 2 || PrebuiltStyleMaximumFlowersPerType > 25 || PrebuiltStyleMinimumFlowersPerType > PrebuiltStyleMaximumFlowersPerType ||
                 PrebuiltStyleMinimumTypes * PrebuiltStyleMaximumFlowersPerType < 25 || PrebuiltStyleMaximumTypes * PrebuiltStyleMinimumFlowersPerType > 25 ||
                 PrebuiltStyleMinimumDepth < 2 || PrebuiltStyleMaximumDepth > 9 || PrebuiltStyleMinimumDepth > PrebuiltStyleMaximumDepth ||
                 PrebuiltStyleExtraGapWeightPercent < 1 || PrebuiltStyleExtraGapWeightPercent > 100))
                throw new ArgumentException("Prebuilt Style needs feasible type totals on 25 cells and a depth range between two and nine.");
        }
    }
}
