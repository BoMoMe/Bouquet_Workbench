using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal static class BouquetGenerator
    {
        // Reverse construction: every newly planted line can be removed first.
        // Later plantings may block earlier gaps, giving a certified removal order.
        public static BouquetLevel Generate(int number, BouquetGeneratorSettings settings = null, BouquetFlowerProfile[] catalog = null, int boardSize = 0, System.Threading.CancellationToken cancellationToken = default(System.Threading.CancellationToken), BouquetDifficulty? profileDifficulty = null, bool freeFlow = false)
        {
            settings = settings ?? new BouquetGeneratorSettings();
            number = Math.Max(1, number);
            BouquetDifficulty difficulty = profileDifficulty ?? BouquetThemes.Difficulty(number, settings);
            bool relaxed = difficulty == BouquetDifficulty.Easy || difficulty == BouquetDifficulty.Recovery;
            int stage = Math.Min(Math.Max(0, settings.maximumStage), (number - 1) / Math.Max(1, settings.levelsPerStage));
            int size = Math.Max(5, Math.Min(7, boardSize == 0 ? settings.boardSize : boardSize));
            int strategyTier = settings.hardOnlyExperiment ? settings.hardExperimentTier : settings.difficultySizedBoards ?
                (difficulty == BouquetDifficulty.Medium ? 1 : difficulty == BouquetDifficulty.Hard || difficulty == BouquetDifficulty.Challenge ? 2 : 0) : 0;
            if (settings.difficultySizedBoards && !settings.hardOnlyExperiment) size = BouquetThemes.BoardSize(number, difficulty, settings);
            if (settings.hardOnlyExperiment) size = 6;
            if (settings.hardOnlyExperiment) stage = Math.Max(8, stage);
            int capacity = size * size;
            int baseTarget = Math.Max(4, Math.Min(25, Math.Min(Math.Max(4, settings.maximumFlowers), settings.initialFlowers + stage)));
            int density = difficulty == BouquetDifficulty.Recovery ? Math.Min(72, 55 + stage) : difficulty == BouquetDifficulty.Easy ? 65 : difficulty == BouquetDifficulty.Medium ? Math.Min(96, 82 + stage) : 100;
            bool fullBoard = settings.hardOnlyExperiment || difficulty == BouquetDifficulty.Hard || difficulty == BouquetDifficulty.Challenge;
            int target = fullBoard ? capacity : Math.Max(4, Math.Min(capacity-1, baseTarget * capacity * density / 2500));
            if (difficulty == BouquetDifficulty.Medium && strategyTier == 1)
                target = Math.Max(target, (int)Math.Round(capacity * (.80 + .10 * Math.Min(1, stage / 12.0)), MidpointRounding.AwayFromZero));
            if (difficulty == BouquetDifficulty.Easy) target = BouquetThemes.EasyFlowerTarget(number, size, settings);
            int variety = Math.Max(1, Math.Min(Math.Min(Math.Max(1, Math.Min(8, settings.maximumTypes)), Math.Max(1, target / 3)), settings.initialTypes + stage / Math.Max(1, settings.stagesPerNewType)));
            if (difficulty == BouquetDifficulty.Medium && strategyTier == 1) variety = Math.Max(variety, Math.Min(Math.Min(5, settings.maximumTypes), target / 3));
            if (relaxed) variety = Math.Min(variety, difficulty == BouquetDifficulty.Recovery ? Math.Min(6, 2 + stage / 4) : Math.Min(4, 3 + stage / 8));
            if (catalog != null)
            {
                variety = Math.Min(variety, catalog.Length);
                var colors = new HashSet<string>();
                foreach (var flower in catalog) colors.Add(BouquetThemes.ColorOf(flower));
                // Keep similar colors for Hard even when a skin has fewer distinct colors.
                variety = Math.Min(variety, colors.Count * (difficulty == BouquetDifficulty.Hard && !settings.hardOnlyExperiment && !settings.difficultySizedBoards ? 2 : 1));
            }
            if (variety < 1) throw new InvalidOperationException("Bouquet requires at least one flower in the catalog.");
            BouquetLevel best = null; int bestScore = int.MinValue;
            int candidateCount = settings.difficultySizedBoards && !settings.hardOnlyExperiment && strategyTier > 0 ?
                (strategyTier == 1 ? settings.mediumCandidateCount : settings.hardCandidateCount) : settings.candidateCount;
            for (int attempt = 0; attempt < Math.Max(1, candidateCount); attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var random = new Random(unchecked(number * 7919 + attempt * 104729 + settings.seed));
                var cells = new int[capacity]; var planting = new List<Cut>(); var spans = new List<List<int>>();
                int count = 0, diagonal = 0, dependencies = 0;
                for (int trial = 0; trial < Math.Max(1, settings.placementAttempts) && count < target; trial++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int start = random.Next(capacity), direction = random.Next(relaxed || (difficulty == BouquetDifficulty.Medium && strategyTier == 0 && stage < settings.diagonalStage) ? 2 : 4);
                    int dx = direction == 1 ? 0 : 1, dy = direction == 0 ? 0 : direction == 3 ? -1 : 1;
                    bool allowGaps = !relaxed && (difficulty != BouquetDifficulty.Medium || strategyTier > 0 || stage >= settings.gapStage);
                    int maximumLength = allowGaps ? size : Math.Min(size, relaxed ? 3 + stage / 6 : 4 + stage / 3);
                    int length = random.Next(100) < 15 ? 2 :
                        allowGaps && random.Next(100) < 65 ? random.Next(4, maximumLength + 1) : random.Next(3, maximumLength + 1);
                    int ex = start % size + (length - 1) * dx, ey = start / size + (length - 1) * dy;
                    if (ex < 0 || ex >= size || ey < 0 || ey >= size) continue;
                    var span = new List<int>(); bool free = true;
                    for (int k = 0; k < length; k++) { int index = (start / size + k * dy) * size + start % size + k * dx; span.Add(index); if (cells[index] > 0) free = false; }
                    if (!free) continue;
                    int type = 1 + planting.Count % variety;
                    var placed = new List<int>();
                    var gaps = new HashSet<int>();
                    if (allowGaps && length >= 4 && random.Next(100) < 75)
                    {
                        int gapCount = random.Next(1, length - 2);
                        while (gaps.Count < gapCount) gaps.Add(random.Next(1, length - 1));
                    }
                    for (int k = 0; k < span.Count; k++) if (!gaps.Contains(k)) placed.Add(span[k]);
                    if (count + placed.Count > target) continue;
                    if (count + placed.Count + 3 * Math.Max(0, variety - planting.Count - 1) > target) continue;
                    int previousDependencies = dependencies;
                    foreach (int index in placed)
                    {
                        foreach (var older in spans) if (older.Contains(index)) dependencies++;
                        cells[index] = type;
                    }
                    if (fullBoard && CompleteEmptyCells(cells, size, cancellationToken) == null)
                    {
                        foreach (int index in placed) cells[index] = 0;
                        dependencies = previousDependencies;
                        continue;
                    }
                    planting.Add(new Cut(start, ey * size + ex)); spans.Add(span); count += placed.Count;
                    if (direction >= 2) diagonal++;
                }
                if (fullBoard)
                {
                    var completion = CompleteEmptyCells(cells, size, cancellationToken);
                    if (completion == null) continue;
                    foreach (var cut in completion)
                    {
                        int type = 1 + planting.Count % variety;
                        int dx = Math.Sign(cut.End % size - cut.Start % size);
                        int dy = Math.Sign(cut.End / size - cut.Start / size);
                        int length = Math.Max(Math.Abs(cut.End % size - cut.Start % size), Math.Abs(cut.End / size - cut.Start / size)) + 1;
                        for (int k = 0; k < length; k++)
                        {
                            int index = cut.Start + k * (dy * size + dx);
                            foreach (var older in spans) if (older.Contains(index)) dependencies++;
                            cells[index] = type; count++;
                        }
                        planting.Add(cut);
                    }
                }
                if (count < (fullBoard ? capacity : size == 5 ? target-1 : Math.Max(variety*2,target*4/5)) || planting.Count < variety) continue;
                if (difficulty == BouquetDifficulty.Medium && strategyTier == 1 &&
                    (dependencies == 0 || diagonal == 0 || planting.FindAll(cut => BouquetPuzzle.Selection(cells, cut.Start, cut.End).Count == 0).Count < 2)) continue;
                planting.Reverse();
                var candidate = new BouquetLevel { Number = number, Cells = cells, Solution = planting, Dependencies = dependencies };
                if (freeFlow && Verify(candidate)) { best = candidate; break; }
                int dependencyWeight = strategyTier > 0 || difficulty == BouquetDifficulty.Hard ? 40 : difficulty == BouquetDifficulty.Medium ? 15 : -30;
                int score = count * 20 + (relaxed ? -diagonal * size : diagonal * size) + dependencies * dependencyWeight;
                if(strategyTier > 0)
                {
                    int choices,traps;OpeningMetrics(candidate.Cells,out choices,out traps);
                    int focus=(number-1)%3;
                    if(strategyTier>=2)
                    {
                        int safeChoices=choices-traps;
                        score=count*10+dependencies*60-safeChoices*200-choices*20+traps*30;
                        score+=TwoCutTrapCount(candidate.Cells)*40/Math.Max(1,safeChoices);
                    }
                    else if (difficulty == BouquetDifficulty.Medium)
                        score += dependencies * (focus == 0 ? 300 : 180) - choices * (focus == 1 ? 90 : 30) + traps * (focus == 2 ? 120 : 40);
                    else score+=dependencies*(focus==0?100:40)-choices*(focus==1?35:12)+traps*(focus==2?65:20);
                }
                // Favor substantial cuts alongside the difficulty metrics.
                score -= Math.Max(0, planting.Count * 3 - count) * 400;
                score -= planting.Count * 35;
                if (score > bestScore && Verify(candidate)) { best = candidate; bestScore = score; }
            }
            if (best == null)
            {
                var pairs = new List<Cut>(); bool transpose = number % 2 == 0;
                for (int y = 0; y < size; y++) for (int x = 0; x+1 < size; x += 2)
                    pairs.Add(transpose ? new Cut(x*size+y,(x+1)*size+y) : new Cut(y*size+x,y*size+x+1));
                if (fullBoard) pairs = CompleteEmptyCells(new int[capacity], size, cancellationToken);
                var random = new Random(unchecked(number*7919+settings.seed));
                for (int i=pairs.Count-1;i>0;i--) { int j=random.Next(i+1);var pair=pairs[i];pairs[i]=pairs[j];pairs[j]=pair; }
                var cells = new int[capacity]; var solution = new List<Cut>();
                for (int i=0;i<(fullBoard ? pairs.Count : Math.Min(pairs.Count,target/2));i++)
                {
                    var pair=pairs[i];
                    int step = Math.Sign(pair.End / size - pair.Start / size) * size + Math.Sign(pair.End % size - pair.Start % size);
                    for (int index = pair.Start; ; index += step) { cells[index] = 1+i%variety; if (index == pair.End) break; }
                    solution.Add(pair);
                }
                best = new BouquetLevel { Number=number,Cells=cells,Solution=solution };
                if (!Verify(best)) throw new InvalidOperationException("Invalid fallback board.");
            }
            if (settings.difficultySizedBoards && !settings.hardOnlyExperiment && difficulty == BouquetDifficulty.Challenge)
                TrimCertifiedBoard(best, BouquetThemes.ChallengeFlowerTarget(number, size, settings), unchecked(number * 3571 + settings.seed));
            if (settings.difficultySizedBoards && !settings.hardOnlyExperiment && difficulty == BouquetDifficulty.Hard)
                TrimCertifiedBoard(best, BouquetThemes.HardFlowerTarget(number, size, settings), unchecked(number * 3571 + settings.seed));
            best.Difficulty = difficulty;
            if (catalog != null)
            {
                int[] palette = BouquetThemes.Palette(number, catalog, variety, settings.seed, out string theme, settings.themeIndex, strategyTier > 0 ? BouquetDifficulty.Medium : best.Difficulty);
                for (int i = 0; i < best.Cells.Length; i++) if (best.Cells[i] > 0) best.Cells[i] = palette[best.Cells[i] - 1];
                best.Theme = theme;
                if(settings.hardOnlyExperiment)best.Theme += " · "+(settings.hardExperimentTier>=2?"Hard 2 · ":"")+new[]{"Interlocks","Few openings","Decoy cuts"}[(number-1)%3];
                if (!Verify(best)) throw new InvalidOperationException("Theme mapping invalidated level " + number);
            }
            return best;
        }

        // Removing flowers from certified cuts preserves their straight-line order.
        // A cut may lose some flowers or disappear, but it must never become a singleton.
        static void TrimCertifiedBoard(BouquetLevel level, int target, int seed)
        {
            int remove = level.FlowerCount - target;
            if (remove <= 0) return;
            var state = (int[])level.Cells.Clone(); var groups = new List<List<int>>();
            foreach (var cut in level.Solution)
            {
                var group = BouquetPuzzle.Selection(state, cut.Start, cut.End);
                groups.Add(group);
                foreach (int index in group) state[index] = 0;
            }
            var choices = new int[groups.Count + 1, remove + 1];
            for (int row = 0; row <= groups.Count; row++) for (int count = 0; count <= remove; count++) choices[row, count] = -1;
            choices[0, 0] = 0;
            for (int row = 0; row < groups.Count; row++) for (int count = 0; count <= remove; count++)
            {
                if (choices[row, count] < 0) continue;
                for (int take = 0; take <= Math.Min(groups[row].Count, remove - count); take++)
                    if (groups[row].Count - take != 1 && choices[row + 1, count + take] < 0) choices[row + 1, count + take] = take;
            }
            if (choices[groups.Count, remove] < 0) throw new InvalidOperationException("Cannot trim certified challenge to its target.");
            var amounts = new int[groups.Count]; int remaining = remove;
            for (int row = groups.Count; row > 0; row--) { amounts[row - 1] = choices[row, remaining]; remaining -= amounts[row - 1]; }
            var random = new Random(seed); var solution = new List<Cut>();
            for (int row = 0; row < groups.Count; row++)
            {
                var group = groups[row];
                for (int count = 0; count < amounts[row]; count++)
                {
                    int at = random.Next(2) == 0 ? 0 : group.Count - 1;
                    level.Cells[group[at]] = 0; group.RemoveAt(at);
                }
                if (group.Count >= 2) solution.Add(new Cut(group[0], group[group.Count - 1]));
            }
            level.Solution = solution;
            if (level.FlowerCount != target || !Verify(level)) throw new InvalidOperationException("Invalid trimmed board.");
        }

        // Cover every remaining hole with legal cuts, trying longer groups first. Keeping this
        // possible during reverse construction guarantees dense boards without singletons.
        static List<Cut> CompleteEmptyCells(int[] cells, int size, System.Threading.CancellationToken cancellation)
        {
            ulong remaining = 0;
            for (int i = 0; i < cells.Length; i++) if (cells[i] == 0) remaining |= 1UL << i;
            var cuts = new List<Cut>(); var masks = new List<ulong>();
            for (int start = 0; start < cells.Length; start++)
                for (int direction = 0; direction < 4; direction++)
                    for (int length = size; length >= 2; length--)
                    {
                        int dx = direction == 1 ? 0 : 1, dy = direction == 0 ? 0 : direction == 3 ? -1 : 1;
                        int x = start % size + dx * (length - 1), y = start / size + dy * (length - 1);
                        if (x < 0 || x >= size || y < 0 || y >= size) continue;
                        ulong mask = 0;
                        for (int k = 0; k < length; k++) mask |= 1UL << (start + k * (dy * size + dx));
                        if ((remaining & mask) != mask) continue;
                        cuts.Add(new Cut(start, y * size + x)); masks.Add(mask);
                    }
            var result = new List<Cut>(); var failed = new HashSet<ulong>(); int budget = 5000;
            return CoverEmpty(remaining, cuts, masks, result, failed, ref budget, cancellation) ? result : null;
        }

        static bool CoverEmpty(ulong remaining, List<Cut> cuts, List<ulong> masks, List<Cut> result, HashSet<ulong> failed, ref int budget, System.Threading.CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            if (remaining == 0) return true;
            if (--budget < 0 || failed.Contains(remaining)) return false;
            int chosen = -1, fewest = int.MaxValue;
            for (int cell = 0; cell < 49; cell++) if ((remaining & (1UL << cell)) != 0)
            {
                int options = 0;
                for (int i = 0; i < masks.Count; i++)
                    if ((masks[i] & (1UL << cell)) != 0 && (remaining & masks[i]) == masks[i]) options++;
                if (options == 0) return false;
                if (options < fewest) { fewest = options; chosen = cell; }
            }
            for (int i = 0; i < masks.Count; i++)
                if ((masks[i] & (1UL << chosen)) != 0 && (remaining & masks[i]) == masks[i])
                {
                    result.Add(cuts[i]);
                    if (CoverEmpty(remaining ^ masks[i], cuts, masks, result, failed, ref budget, cancellation)) return true;
                    result.RemoveAt(result.Count - 1);
                }
            failed.Add(remaining); return false;
        }

        // Cheap observable difficulty measures; a singleton after a cut is provably stranded.
        public static void OpeningMetrics(int[] cells,out int choices,out int traps)
        {
            choices=0;traps=0;var seen=new HashSet<string>();
            int maximum=0;foreach(int type in cells)maximum=Math.Max(maximum,type);
            var totals=new int[maximum+1];foreach(int type in cells)if(type>0)totals[type]++;
            for(int start=0;start<cells.Length;start++)if(cells[start]>0)
                for(int end=start+1;end<cells.Length;end++)if(cells[end]==cells[start])
                {
                    var cut=BouquetPuzzle.Selection(cells,start,end);if(cut.Count<2)continue;
                    cut.Sort();if(!seen.Add(string.Join(",",cut)))continue;
                    choices++;if(totals[cells[start]]-cut.Count==1)traps++;
                }
        }
        // Count safe-looking first cuts whose follow-up choices include singleton traps.
        // This is a bounded two-cut heuristic; every final board still has a verified solution.
        public static int TwoCutTrapCount(int[] cells)
        {
            int count=0;var seen=new HashSet<string>();
            for(int start=0;start<cells.Length;start++)if(cells[start]>0)
                for(int end=start+1;end<cells.Length;end++)if(cells[end]==cells[start])
                {
                    var cut=BouquetPuzzle.Selection(cells,start,end);if(cut.Count<2)continue;
                    cut.Sort();if(!seen.Add(string.Join(",",cut)))continue;
                    var next=(int[])cells.Clone();foreach(int index in cut)next[index]=0;
                    int remaining=0;foreach(int type in next)if(type==cells[start])remaining++;
                    if(remaining==1)continue;
                    int choices,traps;OpeningMetrics(next,out choices,out traps);
                    count+=traps;
                }
            return count;
        }
        public static bool Verify(BouquetLevel level)
        {
            if (level == null || level.Cells == null || level.Solution == null) return false;
            int maximum = 0;
            foreach (int type in level.Cells) maximum = Math.Max(maximum, type);
            if (maximum == 0) return false;
            var ids = new string[maximum];
            for (int i = 0; i < maximum; i++) ids[i] = "construction." + i;
            var cuts = new List<Bomome.Bouquet.Domain.BoardCut>();
            foreach (var cut in level.Solution)
            {
                if (cut == null) return false;
                cuts.Add(new Bomome.Bouquet.Domain.BoardCut(cut.Start, cut.End));
            }
            var definition = new Bomome.Bouquet.Domain.BoardDefinition("construction", 1,
                BouquetPuzzle.GridSize(level.Cells), ids, level.Cells, cuts);
            return definition.HasValidCertificate();
        }
    }
}
