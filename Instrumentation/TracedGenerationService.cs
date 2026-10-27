using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Bomome.Bouquet.Domain;
using Bomome.Bouquet.Generation.Construction;

namespace Bomome.Bouquet.Generation
{
    public sealed class GenerationService
    {
        // Bound directional layout selection separately from construction retries.
        private const int DirectionPreferenceCandidates = 3;
        // Workbench-only observation: no RNG, decisions or retries are changed.
        internal Action<BouquetLevel, IReadOnlyList<PushInsertOperation>> CandidateConstructed;
        public GenerationResult Generate(GenerationRequest request, CancellationToken cancellation = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            cancellation.ThrowIfCancellationRequested();
            var tuning = request.CopyTuning();
            var watch = Stopwatch.StartNew();
            using (var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                budget.CancelAfter(tuning.TimeBudgetMilliseconds);
                try
                {
                    var catalog = new BouquetFlowerProfile[request.Flowers.Count];
                    var ids = new string[catalog.Length];
                    for (int i = 0; i < catalog.Length; i++)
                    {
                        var flower = request.Flowers[i];
                        var tags = new string[flower.Tags.Count];
                        for (int j = 0; j < tags.Length; j++) tags[j] = flower.Tags[j];
                        catalog[i] = new BouquetFlowerProfile { name = flower.Id, tags = tags }; ids[i] = flower.Id;
                    }
                    var candidate = Construct(request, tuning, catalog, budget.Token);
                    budget.Token.ThrowIfCancellationRequested();
                    if (candidate == null)
                        return new GenerationResult(GenerationStatus.NoCandidate, request, null, watch.Elapsed.TotalMilliseconds,
                            "No board satisfied the configured construction/search constraints. No uncertified fallback was returned.");
                    var cuts = new List<BoardCut>();
                    foreach (var cut in candidate.Solution) cuts.Add(new BoardCut(cut.Start, cut.End));
                    var board = new BoardDefinition(request.ContentId, request.ContentRevision,
                        tuning.BoardSize, ids, candidate.Cells, cuts);
                    if (!board.HasValidCertificate()) throw new InvalidOperationException("Construction returned an invalid solution certificate.");
                    budget.Token.ThrowIfCancellationRequested();
                    return new GenerationResult(GenerationStatus.Succeeded, request, board, watch.Elapsed.TotalMilliseconds, candidate.Theme);
                }
                catch (OperationCanceledException)
                {
                    cancellation.ThrowIfCancellationRequested();
                    return new GenerationResult(GenerationStatus.BudgetExceeded, request, null, watch.Elapsed.TotalMilliseconds,
                        "Generation reached its time budget. No board was published.");
                }
            }
        }

        private static BouquetDifficulty Difficulty(DifficultyProfile profile)
        {
            switch (profile)
            {
                case DifficultyProfile.Easy: return BouquetDifficulty.Easy;
                case DifficultyProfile.Medium: return BouquetDifficulty.Medium;
                case DifficultyProfile.Hard: return BouquetDifficulty.Hard;
                case DifficultyProfile.FreeFlow: return BouquetDifficulty.Regular;
                default: throw new ArgumentOutOfRangeException(nameof(profile));
            }
        }

        private BouquetLevel Construct(GenerationRequest request, GenerationTuning tuning,
            BouquetFlowerProfile[] catalog, CancellationToken cancellation)
        {
            var difficulty = Difficulty(request.Difficulty);
            bool prebuiltStyle = request.Method == GenerationMethod.PrebuiltStyle;
            bool pushInsert = request.Method == GenerationMethod.PushInsert;
            bool freeFlow = prebuiltStyle || pushInsert || request.Difficulty == DifficultyProfile.FreeFlow;
            if (prebuiltStyle) difficulty = BouquetDifficulty.Regular;
            if (request.Method == GenerationMethod.ReverseConstruction)
            {
                var settings = new BouquetGeneratorSettings
                {
                    boardSize = tuning.BoardSize, maximumStage = tuning.Stage, levelsPerStage = 1,
                    initialFlowers = tuning.InitialFlowers, maximumFlowers = tuning.MaximumFlowers,
                    initialTypes = tuning.InitialTypes, maximumTypes = tuning.MaximumTypes,
                    stagesPerNewType = tuning.StagesPerNewType, diagonalStage = tuning.DiagonalStage,
                    gapStage = tuning.GapStage, candidateCount = tuning.Candidates,
                    placementAttempts = tuning.PlacementAttempts, seed = request.Seed, themeIndex = tuning.ThemeIndex
                };
                return BouquetGenerator.Generate(request.NodeNumber, settings, catalog, tuning.BoardSize, cancellation, difficulty, freeFlow);
            }
            if (request.Method == GenerationMethod.Prebuilt)
            {
                var source = new ScreenshotBoardsAlgorithm();
                for (int offset = 0; offset < ScreenshotBoardsAlgorithm.LevelCount; offset++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    int number = (request.NodeNumber - 1) % ScreenshotBoardsAlgorithm.LevelCount + 1 + offset;
                    var board = source.CreateCandidate(number, null, tuning.SearchNodes, cancellation, catalog.Length, difficulty);
                    if (board == null) continue;
                    source.ApplyFlowers(board, catalog); return board;
                }
                return null;
            }
            IBouquetBoardAlgorithm algorithm;
            switch (request.Method)
            {
                case GenerationMethod.PushInsert: algorithm = new PushInsertAlgorithm(tuning); break;
                case GenerationMethod.PrebuiltStyle: algorithm = new PrebuiltStyleAlgorithm(tuning, freeFlow); break;
                case GenerationMethod.InterlockWeave: algorithm = new InterlockWeaveAlgorithm(); break;
                case GenerationMethod.SolvableShuffle: algorithm = new SolvableShuffleAlgorithm(); break;
                case GenerationMethod.Dependency:
                    algorithm = new DependencyBoardAlgorithm(new DependencyChainSettings
                    {
                        easyMinimum = tuning.DependencyMinimumCuts, easyMaximum = tuning.DependencyMaximumCuts,
                        mediumMinimum = tuning.DependencyMinimumCuts, mediumMaximum = tuning.DependencyMaximumCuts,
                        hardMinimum = tuning.DependencyMinimumCuts, hardMaximum = tuning.DependencyMaximumCuts,
                        constructionNodeLimit = tuning.ConstructionNodes
                    }, freeFlow); break;
                case GenerationMethod.Spider:
                    algorithm = new SpiderBoardAlgorithm(new SpiderSettings
                    {
                        solutionMode = freeFlow ? SpiderSolutionMode.LegacyMultipleSolutions : (SpiderSolutionMode)tuning.SpiderConstraint,
                        minimumTypes = tuning.SpiderMinimumTypes, maximumTypes = tuning.SpiderMaximumTypes,
                        maximumFlowersPerType = tuning.SpiderMaximumFlowersPerType,
                        minimumCuts = freeFlow ? 9 : tuning.SpiderMinimumCuts, maximumCuts = freeFlow ? 12 : tuning.SpiderMaximumCuts,
                        easyMinimumDepth = tuning.SpiderMinimumDepth, easyMaximumDepth = tuning.SpiderMaximumDepth,
                        mediumMinimumDepth = tuning.SpiderMinimumDepth, mediumMaximumDepth = tuning.SpiderMaximumDepth,
                        hardMinimumDepth = tuning.SpiderMinimumDepth, hardMaximumDepth = tuning.SpiderMaximumDepth,
                        constructionNodeLimit = tuning.ConstructionNodes
                    }, freeFlow); break;
                default: throw new ArgumentOutOfRangeException(nameof(request.Method));
            }
            var random = new Random(unchecked(request.Seed + request.NodeNumber * 104729 + (int)request.Method * 7919));
            var pool = new List<KeyValuePair<BouquetLevel, double>>();
            for (int attempt = 0; attempt < tuning.Candidates; attempt++)
            {
                cancellation.ThrowIfCancellationRequested();
                var board = algorithm.CreateCandidate(request.NodeNumber, random, tuning.SearchNodes, cancellation, catalog.Length, difficulty);
                if (board == null) continue;
                if (!BouquetGenerator.Verify(board)) throw new InvalidOperationException("Strategy produced an invalid certificate.");
                board.Difficulty = difficulty;
                if (pushInsert)
                {
                    var constructor = (PushInsertAlgorithm)algorithm;
                    CandidateConstructed?.Invoke(board, constructor.LastOperations);
                    double preference = constructor.SelectionPreference;
                    // Prefer the requested chain depth, then diagonal fillers.
                    // Both remain soft layout preferences, independent of difficulty.
                    if (constructor.PreferredChainReached && (tuning.PushInsertNoFillers || constructor.DiagonalFillersLead)) return BouquetBoardExperiments.Present(board, request.NodeNumber, request.Seed, catalog, tuning.PushInsertFlowers);
                    pool.Add(new KeyValuePair<BouquetLevel, double>(board, preference));
                    if (pool.Count >= DirectionPreferenceCandidates) break;
                    continue;
                }
                if (prebuiltStyle)
                {
                    double quality = PrebuiltDecisionQuality.Evaluate(board, tuning.SearchNodes, cancellation);
                    if (quality >= 0) pool.Add(new KeyValuePair<BouquetLevel, double>(board, quality));
                    continue;
                }
                if (freeFlow || !tuning.RankCandidates) return BouquetBoardExperiments.Present(board, request.NodeNumber, request.Seed, catalog,
                    request.Method == GenerationMethod.PushInsert ? tuning.PushInsertFlowers : 25);
                var metrics = BouquetBoardExperiments.Analyze(board, tuning.SearchNodes, cancellation);
                if (metrics != null) pool.Add(new KeyValuePair<BouquetLevel, double>(board, metrics.Pressure));
            }
            if (pool.Count == 0) return null;
            if (pushInsert)
            {
                // Keep the first equally preferred candidate, preserving seeded
                // variety rather than favoring a lexicographic board pattern.
                var best = pool[0];
                foreach (var candidate in pool) if (candidate.Value > best.Value) best = candidate;
                return BouquetBoardExperiments.Present(best.Key, request.NodeNumber, request.Seed, catalog, tuning.PushInsertFlowers);
            }
            pool.Sort((a, b) =>
            {
                int pressure = a.Value.CompareTo(b.Value);
                return pressure != 0 ? pressure : string.CompareOrdinal(string.Join(",", a.Key.Cells), string.Join(",", b.Key.Cells));
            });
            int index = prebuiltStyle || pushInsert ? pool.Count - 1 : request.Difficulty == DifficultyProfile.Easy ? 0 : request.Difficulty == DifficultyProfile.Medium ? pool.Count / 2 : pool.Count - 1;
            return BouquetBoardExperiments.Present(pool[index].Key, request.NodeNumber, request.Seed, catalog, pushInsert ? tuning.PushInsertFlowers : 25);
        }
    }
}
