using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Generation
{
    public sealed class GenerationRequest
    {
        private readonly GenerationTuning tuning;
        public string ContentId { get; }
        public int ContentRevision { get; }
        public int NodeNumber { get; }
        public int Seed { get; }
        public string ProfileId { get; }
        public int ProfileRevision { get; }
        public int CatalogRevision { get; }
        public DifficultyProfile Difficulty { get; }
        public GenerationMethod Method { get; }
        public IReadOnlyList<FlowerDescriptor> Flowers { get; }
        public GenerationTuning CopyTuning() => tuning.Copy();

        public GenerationRequest(string contentId, int contentRevision, int nodeNumber, int seed,
            string profileId, int profileRevision, DifficultyProfile difficulty, GenerationMethod method,
            GenerationTuning tuning, IReadOnlyList<FlowerDescriptor> flowers, int catalogRevision = 1)
        {
            if (string.IsNullOrWhiteSpace(contentId) || string.IsNullOrWhiteSpace(profileId)) throw new ArgumentException("Content and profile IDs required.");
            if (contentRevision < 1 || profileRevision < 1 || nodeNumber < 1 || catalogRevision < 1) throw new ArgumentOutOfRangeException(nameof(contentRevision));
            if (!Enum.IsDefined(typeof(DifficultyProfile), difficulty)) throw new ArgumentOutOfRangeException(nameof(difficulty));
            this.tuning = tuning == null ? throw new ArgumentNullException(nameof(tuning)) : tuning.Copy();
            this.tuning.Validate(method);
            if (flowers == null || flowers.Count == 0) throw new ArgumentException("A flower catalog is required.", nameof(flowers));
            var unique = new HashSet<string>(StringComparer.Ordinal); var copy = new FlowerDescriptor[flowers.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                var flower = flowers[i];
                if (flower == null || !unique.Add(flower.Id)) throw new ArgumentException("Flower definitions must be non-null and unique.", nameof(flowers));
                copy[i] = flower;
            }
            if ((method == GenerationMethod.Dependency && flowers.Count < 2) || (method == GenerationMethod.Spider && flowers.Count < this.tuning.SpiderMaximumTypes) ||
                (method == GenerationMethod.PrebuiltStyle && flowers.Count < this.tuning.PrebuiltStyleMaximumTypes) ||
                (method == GenerationMethod.PushInsert && flowers.Count < this.tuning.PushInsertMaximumTypes))
                throw new ArgumentException("Catalog does not support this strategy's flower count.", nameof(flowers));
            ContentId = contentId; ContentRevision = contentRevision; NodeNumber = nodeNumber; Seed = seed;
            ProfileId = profileId; ProfileRevision = profileRevision; CatalogRevision = catalogRevision;
            Difficulty = (method == GenerationMethod.PrebuiltStyle || method == GenerationMethod.PushInsert) ? DifficultyProfile.FreeFlow : difficulty == DifficultyProfile.Cycle ? DifficultyForNode(nodeNumber) : difficulty; Method = method; Flowers = new ReadOnlyCollection<FlowerDescriptor>(copy);
        }

        public static DifficultyProfile DifficultyForNode(int nodeNumber)
        {
            if (nodeNumber < 1) throw new ArgumentOutOfRangeException(nameof(nodeNumber));
            return (DifficultyProfile)((nodeNumber - 1) % 3);
        }
    }
}
