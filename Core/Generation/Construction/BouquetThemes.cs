using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal static class BouquetThemes
    {
        static readonly string[] Colors = { "red", "pink", "orange", "yellow", "green", "blue", "purple", "white" };
        public static string ColorOf(BouquetFlowerProfile flower)
        {
            foreach (string color in Colors) if (flower.Has(color)) return color;
            return "untagged";
        }
        // Cycle lengths grow gently: 6 boards initially, then 8 and 10 boards.
        // Cycles without Easy end with recovery; challenges are occasional peaks.
        static readonly BouquetDifficulty[] Opening = {
            BouquetDifficulty.Easy, BouquetDifficulty.Easy, BouquetDifficulty.Medium,
            BouquetDifficulty.Medium, BouquetDifficulty.Hard, BouquetDifficulty.Recovery
        };
        static readonly BouquetDifficulty[] Transition = {
            BouquetDifficulty.Easy, BouquetDifficulty.Medium, BouquetDifficulty.Medium,
            BouquetDifficulty.Medium, BouquetDifficulty.Hard, BouquetDifficulty.Recovery
        };
        static readonly BouquetDifficulty[] Established = {
            BouquetDifficulty.Easy, BouquetDifficulty.Medium, BouquetDifficulty.Medium,
            BouquetDifficulty.Medium, BouquetDifficulty.Hard, BouquetDifficulty.Recovery
        };
        static readonly BouquetDifficulty[] Advanced = {
            BouquetDifficulty.Easy, BouquetDifficulty.Medium, BouquetDifficulty.Medium, BouquetDifficulty.Hard,
            BouquetDifficulty.Medium, BouquetDifficulty.Hard, BouquetDifficulty.Hard, BouquetDifficulty.Recovery
        };
        static readonly BouquetDifficulty[] Experienced = {
            BouquetDifficulty.Easy, BouquetDifficulty.Medium, BouquetDifficulty.Medium, BouquetDifficulty.Hard,
            BouquetDifficulty.Medium, BouquetDifficulty.Hard, BouquetDifficulty.Medium, BouquetDifficulty.Hard,
            BouquetDifficulty.Hard, BouquetDifficulty.Recovery
        };
        // A stable per-level roll keeps retries, prefetch and reloads on the same tier.
        public static double ChallengeProbability(int number)
        {
            if (number < 17) return 0;
            double progress = Math.Max(0, Math.Min(1, (number - 17) / 183.0));
            return .10 + .50 * progress;
        }
        static double TierRoll(int number, BouquetGeneratorSettings settings, uint salt)
        {
            uint hash = unchecked((uint)number ^ (uint)(settings == null ? 0 : settings.seed) ^ salt);
            hash ^= hash >> 16; hash = unchecked(hash * 0x7feb352du);
            hash ^= hash >> 15; hash = unchecked(hash * 0x846ca68bu);
            hash ^= hash >> 16;
            return hash / 4294967296.0;
        }
        public static bool HasChallenge(int peakLevel, BouquetGeneratorSettings settings)
            => TierRoll(peakLevel, settings, 0x9e3779b9u) < ChallengeProbability(peakLevel);
        public static double EasyProbability(int number, BouquetGeneratorSettings settings = null)
        {
            int promotion = Math.Max(1, settings == null ? 79 : settings.largerBoardStartLevel);
            long age = number >= promotion ? (long)number - promotion + 1 : Math.Max(1, number);
            // Easy belongs to the first thirty boards of each new general board size.
            return age <= 12 ? 1 : Math.Max(0, Math.Min(1, (31 - age) / 18.0));
        }
        public static bool HasEasy(int number, BouquetGeneratorSettings settings)
            => TierRoll(number, settings, 0x85ebca6bu) < EasyProbability(number, settings);
        public static int CycleStart(int number)
        {
            number = Math.Max(1, number);
            int start = number <= 12 ? 1 : number <= 42 ? 13 : number <= 78 ? 43 : number <= 142 ? 79 : 143;
            int length = number <= 78 ? 6 : number <= 142 ? 8 : 10;
            return number - (number - start) % length;
        }
        public static bool CycleHasEasy(int number, BouquetGeneratorSettings settings)
        {
            int start = CycleStart(number);
            return start <= 12 || HasEasy(start, settings);
        }
        public static int EasyFlowerTarget(int number, int size, BouquetGeneratorSettings settings)
        {
            int promotion = Math.Max(1, settings == null ? 79 : settings.largerBoardStartLevel);
            long age = number >= promotion ? (long)number - promotion + 1 : Math.Max(1, number);
            double progress = Math.Max(0, Math.Min(1, (age - 1) / 29.0));
            return Math.Max(4, Math.Min(size * size - 1, (int)Math.Round(size * size * (.40 + .40 * progress), MidpointRounding.AwayFromZero)));
        }
        public static BouquetDifficulty Difficulty(int number, BouquetGeneratorSettings settings)
        {
            if (settings != null && settings.hardOnlyExperiment) return BouquetDifficulty.Hard;
            number = Math.Max(1, number);
            var pattern = number <= 12 ? Opening : number <= 42 ? Transition : number <= 78 ? Established : number <= 142 ? Advanced : Experienced;
            int index = number - CycleStart(number);
            if (number > 12 && index == pattern.Length - 2 && HasChallenge(number, settings)) return BouquetDifficulty.Challenge;
            if (pattern[index] == BouquetDifficulty.Easy && !CycleHasEasy(number, settings)) return BouquetDifficulty.Medium;
            if (pattern[index] == BouquetDifficulty.Recovery && CycleHasEasy(number, settings)) return BouquetDifficulty.Medium;
            return pattern[index];
        }
        public static string Hint(BouquetDifficulty difficulty)
        {
            switch (difficulty)
            {
                case BouquetDifficulty.Easy: return "Easy · Find the clear groups";
                case BouquetDifficulty.Medium: return "Medium \u00b7 Find the interlocking groups";
                case BouquetDifficulty.Hard: return "Hard \u00b7 Plan your cut order";
                case BouquetDifficulty.Challenge: return "Challenge \u00b7 Explore the larger board";
                case BouquetDifficulty.Recovery: return "Recovery · Relax and gather";
                default: return "Find matching flowers";
            }
        }

        public static int BoardSize(int number, BouquetDifficulty difficulty, BouquetGeneratorSettings settings)
        {
            int promotion = Math.Max(1, settings == null ? 79 : settings.largerBoardStartLevel);
            int baseline = Math.Max(1, number) < promotion ? 5 : 6;
            return difficulty == BouquetDifficulty.Challenge ? baseline + 1 : baseline;
        }

        public static int HardFlowerTarget(int number, int size, BouquetGeneratorSettings settings)
        {
            int hardCount = 0;
            // Count encounters, not elapsed levels; stop once the ramp is complete.
            for (int n = 1; n <= Math.Max(1, number) && hardCount < 5; n++)
                if (Difficulty(n, settings) == BouquetDifficulty.Hard) hardCount++;
            double fill = .80 + .05 * Math.Max(0, hardCount - 1);
            return (int)Math.Round(size * size * fill, MidpointRounding.AwayFromZero);
        }

        public static int ChallengeFlowerTarget(int number, int size, BouquetGeneratorSettings settings)
        {
            int capacity = size * size;
            if (size < 7) return capacity;
            // Give the new board twenty levels at about 90% before increasing its fill.
            long rampStart = Math.Max(1, settings == null ? 79 : settings.largerBoardStartLevel) + 20L;
            long fullAt = Math.Max(rampStart + 1, settings == null ? 159 : settings.challengeFullBoardLevel);
            if (number >= fullAt) return capacity;
            double progress = Math.Max(0, Math.Min(1, (number - rampStart) / (double)(fullAt - rampStart)));
            return Math.Min(capacity - 1, (int)Math.Round(capacity * (.90 + .10 * progress), MidpointRounding.AwayFromZero));
        }

        static readonly string[] Names = { "Crimson romance", "Rose garden", "Blush bouquet", "Violet evening", "Blue skies", "Ivory garden", "Golden hour", "Layered petals", "Wildflower meadow", "Sunset bouquet", "Fresh garden" };
        static readonly string[][] Tags = {
            new[] { "red", "pink", "rosette", "warm" },
            new[] { "rose", "rosette", "pink", "red" },
            new[] { "pink", "white", "rosette", "pastel" },
            new[] { "purple", "blue", "white", "cool" },
            new[] { "blue", "purple", "white", "cool" },
            new[] { "white", "pink", "yellow", "pastel" },
            new[] { "yellow", "orange", "white", "warm" },
            new[] { "rosette", "rose", "pink", "red" },
            new[] { "daisy", "star", "blue", "white" },
            new[] { "orange", "red", "yellow", "warm" },
            new[] { "green", "white", "pink", "daisy" }
        };
        public static int[] Palette(int number, BouquetFlowerProfile[] flowers, int count, int seed, out string theme, int themeIndex = -1, BouquetDifficulty difficulty = BouquetDifficulty.Regular)
        {
            int index = themeIndex >= 0 ? themeIndex % Names.Length : (Math.Max(1, number) - 1) % Names.Length;
            theme = Names[index]; count = Math.Min(count, flowers.Length);
            var random = new Random(unchecked(number * 3571 + seed));
            var ranks = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < flowers.Length; i++)
            {
                int score = random.Next(100);
                // Primary category dominates; complementary categories fill shortages.
                for (int t = 0; t < Tags[index].Length; t++)
                    if (flowers[i].Has(Tags[index][t])) score += (1 << (Tags[index].Length - t)) * 100;
                ranks.Add(new KeyValuePair<int, int>(i + 1, score));
            }
            // Keep the theme's color priorities, but rotate species within each color.
            // A fixed seeded shuffle makes every species eligible without replay history.
            var groups = new Dictionary<string, List<int>>();
            var colorScores = new Dictionary<string, int>();
            foreach (var rank in ranks)
            {
                string color = ColorOf(flowers[rank.Key - 1]);
                if (!groups.ContainsKey(color)) { groups[color] = new List<int>(); colorScores[color] = rank.Value; }
                groups[color].Add(rank.Key);
                colorScores[color] = Math.Max(colorScores[color], rank.Value);
            }
            ranks.Clear();
            var rotation = new Random(seed);
            foreach (var group in groups)
            {
                var species = group.Value;
                for (int i = species.Count - 1; i > 0; i--)
                { int j = rotation.Next(i + 1); int swap = species[i]; species[i] = species[j]; species[j] = swap; }
                int offset = (Math.Max(1, number) - 1) % species.Count;
                for (int i = 0; i < species.Count; i++)
                    ranks.Add(new KeyValuePair<int, int>(species[(offset + i) % species.Count], colorScores[group.Key] - i * 10));
            }
            ranks.Sort((a, b) => { int order = b.Value.CompareTo(a.Value); return order != 0 ? order : a.Key.CompareTo(b.Key); });
            if (difficulty == BouquetDifficulty.Pinch)
            {
                string focus = null;
                foreach (var rank in ranks)
                {
                    string color = ColorOf(flowers[rank.Key - 1]); int available = 0;
                    foreach (var flower in flowers) if (ColorOf(flower) == color) available++;
                    if (available >= Math.Min(3, count)) { focus = color; break; }
                }
                if (focus != null) ranks.Sort((a, b) =>
                {
                    int priority = (ColorOf(flowers[b.Key - 1]) == focus ? 1 : 0).CompareTo(ColorOf(flowers[a.Key - 1]) == focus ? 1 : 0);
                    if (priority != 0) return priority;
                    int order = b.Value.CompareTo(a.Value); return order != 0 ? order : a.Key.CompareTo(b.Key);
                });
            }
            var palette = new int[count];
            var colorCounts = new Dictionary<string, int>();
            var selected = new HashSet<int>(); int filled = 0;
            int limit = difficulty == BouquetDifficulty.Pinch ? count : difficulty == BouquetDifficulty.Hard ? 2 : 1;
            // Only relax the limit if a custom catalog lacks enough distinct colors.
            for (; filled < count; limit++) foreach (var rank in ranks)
            {
                if (filled == count) break;
                string color = ColorOf(flowers[rank.Key - 1]);
                colorCounts.TryGetValue(color, out int used);
                if (selected.Contains(rank.Key) || used >= limit) continue;
                palette[filled++] = rank.Key; selected.Add(rank.Key); colorCounts[color] = used + 1;
            }
            return palette;
        }
    }
}
