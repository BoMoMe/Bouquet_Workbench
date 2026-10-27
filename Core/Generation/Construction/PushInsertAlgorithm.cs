using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class PushInsertOperation
    {
        public readonly int Parent, From, To;
        public readonly int[] Inserted;
        public PushInsertOperation(int parent, int from, int to, int[] inserted)
        { Parent = parent; From = from; To = to; Inserted = (int[])inserted.Clone(); }
    }

    // Actual moves during construction, not pre-spaced reverse placement. The
    // public generation boundary remains IBouquetBoardAlgorithm/GenerationService.
    internal sealed class PushInsertAlgorithm : IBouquetBoardAlgorithm
    {
        const int Size = 5, CellCount = Size * Size;
        sealed class Group
        {
            public int[] Cells;
            public uint Mask, Span;
            public readonly bool Filler;
            public Group(int[] cells, bool filler = false) { Cells = (int[])cells.Clone(); Filler = filler; Refresh(); }
            public void Refresh()
            {
                Array.Sort(Cells); Mask = 0; Span = 0;
                foreach (int cell in Cells) Mask |= 1u << cell;
                foreach (int cell in BouquetDrag.Path(Cells[0], Cells[Cells.Length - 1])) Span |= 1u << cell;
            }
        }
        static readonly List<int[]> touchingRuns = BuildRuns();
        readonly GenerationTuning tuning;
        readonly List<Group> groups = new List<Group>();
        readonly List<PushInsertOperation> operations = new List<PushInsertOperation>();
        readonly List<PushInsertOperation> completedOperations = new List<PushInsertOperation>();
        Random random;
        CancellationToken cancellation;
        int budget, typeCount, guardNodes;
        BouquetLevel result;
        public IReadOnlyList<PushInsertOperation> LastOperations => completedOperations.AsReadOnly();
        public bool PreferredChainReached => result != null && result.DependencyChainLength >= tuning.PushInsertPreferredChainDepth;
        // One depth step outranks the entire [0,1] diagonal-share range.
        public double SelectionPreference => 2 * Math.Min(result.DependencyChainLength, tuning.PushInsertPreferredChainDepth) + DiagonalFillerShare;
        public double DiagonalFillerShare
        {
            get
            {
                var counts = FillerDirections();
                int total = counts[0] + counts[1] + counts[2];
                return total == 0 ? 0 : (double)counts[2] / total;
            }
        }
        public bool DiagonalFillersLead
        {
            get
            {
                var counts = FillerDirections();
                return counts[2] > 0 && counts[2] >= counts[0] + counts[1];
            }
        }
        int[] FillerDirections()
        {
            var counts = new int[3];
            for (int i = 1; i < completedOperations.Count; i++)
            {
                var op = completedOperations[i];
                if (op.Parent >= 0) continue;
                int a = op.Inserted[0], b = op.Inserted[op.Inserted.Length - 1];
                counts[a / Size == b / Size ? 0 : a % Size == b % Size ? 1 : 2]++;
            }
            return counts;
        }

        public PushInsertAlgorithm(GenerationTuning tuning) { this.tuning = tuning.Copy(); }

        static List<int[]> BuildRuns()
        {
            var result = new List<int[]>();
            for (int a = 0; a < CellCount; a++) for (int b = a + 1; b < CellCount; b++)
            {
                var path = BouquetDrag.Path(a, b);
                if (path.Count == 2 || path.Count == 3) result.Add(path.ToArray());
            }
            return result;
        }

        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit,
            CancellationToken cancellation, int availableTypes = CellCount, BouquetDifficulty? profileDifficulty = null)
        {
            tuning.Validate(GenerationMethod.PushInsert);
            if (availableTypes < tuning.PushInsertMaximumTypes) throw new ArgumentException("Push and Insert needs the configured flower types.");
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.cancellation = cancellation; budget = tuning.ConstructionNodes;
            guardNodes = searchNodeLimit;
            groups.Clear(); operations.Clear(); completedOperations.Clear(); result = null;
            typeCount = random.Next(tuning.PushInsertMinimumTypes, tuning.PushInsertMaximumTypes + 1);
            var seeds = new List<int[]>(touchingRuns);
            BouquetBoardExperiments.Shuffle(seeds, random);
            // Prefer a central starting footprint so growth has room on both
            // sides. Randomized ties retain all four line orientations.
            seeds.Sort((a, b) => CenterDistance(a).CompareTo(CenterDistance(b)));
            foreach (var seed in seeds)
            {
                if (!Spend()) break;
                groups.Add(new Group(seed)); operations.Add(new PushInsertOperation(-1, -1, -1, seed));
                if (Grow((uint)groups[0].Mask, seed.Length)) break;
                groups.Clear(); operations.Clear();
            }
            if (result != null)
            {
                result.Number = number; result.Difficulty = BouquetDifficulty.Regular;
                result.FreeFlow = true; result.Theme = "Push and Insert";
                completedOperations.AddRange(operations);
            }
            return result;
        }

        bool Spend()
        { cancellation.ThrowIfCancellationRequested(); return --budget >= 0; }

        bool Grow(uint occupied, int flowers)
        {
            if (!Spend()) return false;
            int remaining = tuning.PushInsertFlowers - flowers;
            if (remaining == 0) return Finish();
            if (remaining < 2) return false;
            // Try growing the newest group before revisiting older gaps. No depth
            // target, prescribed chain length or difficulty-dependent acceptance.
            bool needsFirstBlocker = tuning.PushInsertNoFillers && !BlocksEarlier(groups[groups.Count - 1].Cells, groups.Count - 1);
            // Randomize branch-family order instead of exhaustively growing one spine
            // before ever trying another chain. This is independent of difficulty.
            bool triedAnotherChain = tuning.PushInsertNoFillers && !needsFirstBlocker && remaining >= 4 && random.Next(2) == 0;
            if (triedAnotherChain && Fill(occupied, flowers)) return true;
            int oldestParent = needsFirstBlocker ? groups.Count - 1 : 0;
            for (int parent = groups.Count - 1; parent >= oldestParent; parent--)
            {
                var group = groups[parent];
                int last = group.Cells.Length - 1;
                int dx = Math.Sign(group.Cells[last] % Size - group.Cells[0] % Size);
                int dy = Math.Sign(group.Cells[last] / Size - group.Cells[0] / Size);
                var pushes = new List<int[]>();
                for (int side = 0; side < 2; side++)
                {
                    int index = side == 0 ? 0 : last, sign = side == 0 ? -1 : 1;
                    int from = group.Cells[index];
                    for (int distance = 1; distance < Size; distance++)
                    {
                        int x = from % Size + sign * dx * distance, y = from / Size + sign * dy * distance;
                        if (x < 0 || x >= Size || y < 0 || y >= Size) break;
                        int to = y * Size + x;
                        if ((occupied & (1u << to)) != 0) break; // No jumping over flowers.
                        pushes.Add(new[] { index, from, to });
                    }
                }
                BouquetBoardExperiments.Shuffle(pushes, random);
                foreach (var push in pushes)
                {
                    if (!Spend()) return false;
                    var edges = Edges();
                    group.Cells[push[0]] = push[2]; group.Refresh();
                    uint moved = (occupied & ~(1u << push[1])) | (1u << push[2]);
                    if (GeometryValid() && Retains(edges))
                    {
                        var inserts = Runs(moved, remaining, push[1]);
                        BouquetBoardExperiments.Shuffle(inserts, random);
                        // Prefer space for the next insertion, without a chain-
                        // length target or rejecting a geometrically valid end.
                        var room = new Dictionary<int[], int>();
                        foreach (var run in inserts) room[run] = GrowthRoom(run, moved);
                        inserts.Sort((a, b) => room[b].CompareTo(room[a]));
                        foreach (var run in inserts)
                        {
                            var inserted = new Group(run);
                            groups.Add(inserted);
                            operations.Add(new PushInsertOperation(parent, push[1], push[2], run));
                            if (Grow(moved | inserted.Mask, flowers + run.Length)) return true;
                            operations.RemoveAt(operations.Count - 1); groups.RemoveAt(groups.Count - 1);
                            if (budget <= 0) break;
                        }
                    }
                    // Endpoint order cannot change during an outward push.
                    group.Cells[push[0]] = push[1]; group.Refresh();
                    if (budget <= 0) return false;
                }
            }
            // All feasible growth choices were exhausted. Finish holes with
            // touching groups; this remains certified construction, not random fill.
            if (needsFirstBlocker) return false; // A fresh chain seed must acquire its first blocker before another seed is introduced.
            return !triedAnotherChain && Fill(occupied, flowers);
        }

        static int CenterDistance(int[] cells)
        {
            int x = cells[0] % Size + cells[cells.Length - 1] % Size - (Size - 1);
            int y = cells[0] / Size + cells[cells.Length - 1] / Size - (Size - 1);
            return x * x + y * y;
        }

        int GrowthRoom(int[] cells, uint occupied)
        {
            var group = new Group(cells);
            int last = group.Cells.Length - 1, room = 0;
            int dx = Math.Sign(group.Cells[last] % Size - group.Cells[0] % Size);
            int dy = Math.Sign(group.Cells[last] / Size - group.Cells[0] / Size);
            for (int side = 0; side < 2; side++)
            {
                int endpoint = group.Cells[side == 0 ? 0 : last], sign = side == 0 ? -1 : 1;
                bool anchored = false;
                foreach (var older in groups)
                    if ((older.Span & group.Mask) == (1u << endpoint)) { anchored = true; break; }
                if (anchored) continue;
                for (int distance = 1; distance < Size; distance++)
                {
                    int x = endpoint % Size + sign * dx * distance, y = endpoint / Size + sign * dy * distance;
                    if (x < 0 || x >= Size || y < 0 || y >= Size || (occupied & (1u << (y * Size + x))) != 0) break;
                    room++;
                }
            }
            return room;
        }

        List<int[]> Runs(uint occupied, int remaining, int required = -1)
        {
            var result = new List<int[]>();
            foreach (var run in touchingRuns)
            {
                if (run.Length > remaining || remaining - run.Length == 1) continue;
                bool valid = required < 0;
                foreach (int cell in run) if (cell == required) valid = true;
                if (!valid) continue;
                foreach (int cell in run) if ((occupied & (1u << cell)) != 0) { valid = false; break; }
                if (valid) result.Add(run);
            }
            return result;
        }

        bool Fill(uint occupied, int flowers)
        {
            if (!Spend()) return false;
            int remaining = tuning.PushInsertFlowers - flowers;
            if (remaining == 0) return Finish();
            var options = Runs(occupied, remaining);
            if (tuning.PushInsertNoFillers)
                options.RemoveAll(run => !BlocksEarlier(run) &&
                    (remaining - run.Length < 2 || GrowthRoom(run, occupied) == 0));
            // For full boards cover the most constrained hole first. Partial
            // flower budgets deliberately leave some cells empty.
            if (tuning.PushInsertFlowers == CellCount)
            {
                List<int[]> best = null;
                for (int cell = 0; cell < CellCount; cell++) if ((occupied & (1u << cell)) == 0)
                {
                    var choices = options.FindAll(run => Array.IndexOf(run, cell) >= 0);
                    if (choices.Count == 0) return false;
                    if (best == null || choices.Count < best.Count) best = choices;
                }
                options = best ?? options;
            }
            options = DiagonalFirstFillOrder(options, random);
            foreach (var run in options)
            {
                var inserted = new Group(run, !tuning.PushInsertNoFillers); groups.Add(inserted);
                operations.Add(new PushInsertOperation(-1, -1, -1, run));
                if (tuning.PushInsertNoFillers ? Grow(occupied | inserted.Mask, flowers + run.Length)
                    : Fill(occupied | inserted.Mask, flowers + run.Length)) return true;
                operations.RemoveAt(operations.Count - 1); groups.RemoveAt(groups.Count - 1);
                if (budget <= 0) break;
            }
            return false;
        }

        static List<int[]> DiagonalFirstFillOrder(List<int[]> options, Random random)
        {
            // Prefer a feasible diagonal before trying horizontal/vertical
            // alternatives. Backtracking can still use every placement; a missing
            // or impossible diagonal never makes a valid fill fail a quota.
            var buckets = new[] { new List<int[]>(), new List<int[]>(), new List<int[]>() };
            foreach (var run in options)
            {
                int a = run[0], b = run[run.Length - 1];
                int direction = a / Size == b / Size ? 0 : a % Size == b % Size ? 1 : 2;
                buckets[direction].Add(run);
            }
            foreach (var bucket in buckets) BouquetBoardExperiments.Shuffle(bucket, random);
            var indices = new int[buckets.Length];
            var result = new List<int[]>(options.Count);
            while (result.Count < options.Count)
            {
                var directions = new List<int>();
                for (int d = 0; d < 2; d++) if (indices[d] < buckets[d].Count) directions.Add(d);
                BouquetBoardExperiments.Shuffle(directions, random);
                if (indices[2] < buckets[2].Count) result.Add(buckets[2][indices[2]++]);
                foreach (int d in directions) result.Add(buckets[d][indices[d]++]);
            }
            return result;
        }

        bool[,] Edges()
        {
            var result = new bool[groups.Count, groups.Count];
            for (int a = 0; a < groups.Count; a++) for (int b = a + 1; b < groups.Count; b++)
                result[a, b] = (groups[a].Span & groups[b].Mask) != 0;
            return result;
        }
        bool Retains(bool[,] edges)
        {
            for (int a = 0; a < groups.Count; a++) for (int b = a + 1; b < groups.Count; b++)
                if (edges[a, b] && (groups[a].Span & groups[b].Mask) == 0) return false;
            return true;
        }
        bool GeometryValid()
        {
            for (int a = 0; a < groups.Count; a++) for (int b = a + 1; b < groups.Count; b++)
                if ((groups[b].Span & groups[a].Mask) != 0) return false;
            return true;
        }

        bool BlocksEarlier(int[] run, int count = -1)
        {
            uint mask = 0; foreach (int cell in run) mask |= 1u << cell;
            if (count < 0) count = groups.Count;
            for (int i = 0; i < count; i++) if ((groups[i].Span & mask) != 0) return true;
            return false;
        }
        bool AllGroupsParticipate()
        {
            for (int i = 0; i < groups.Count; i++)
            {
                bool blocksEarlier = false, hasLaterBlocker = false;
                for (int j = 0; j < i; j++) if ((groups[j].Span & groups[i].Mask) != 0) { blocksEarlier = true; break; }
                for (int j = i + 1; j < groups.Count; j++) if ((groups[i].Span & groups[j].Mask) != 0) { hasLaterBlocker = true; break; }
                // Each disconnected chain can have a seed; its seed must itself be blocked.
                if (!blocksEarlier && !hasLaterBlocker) return false;
            }
            return true;
        }
        bool Finish()
        {
            if (tuning.PushInsertNoFillers && !AllGroupsParticipate()) return false;
            if (!operations.Exists(op => op.Parent >= 0)) return false;
            var colors = new int[groups.Count]; var totals = new int[typeCount + 1];
            var conflicts = Edges();
            // A finishing group must not merge into an immediate same-type
            // match with the chain or another filler, including diagonally.
            // Geometry may touch; only the shared type is forbidden here.
            for (int a = 0; a < groups.Count; a++) for (int b = a + 1; b < groups.Count; b++)
                if ((groups[a].Filler || groups[b].Filler) && Touching(groups[a], groups[b])) conflicts[a, b] = true;
            if (!Color(0, colors, totals, conflicts)) return false;
            return true;
        }

        bool Certify(int[] colors)
        {
            var cells = new int[CellCount]; var cuts = new List<Cut>();
            for (int g = groups.Count - 1; g >= 0; g--)
            {
                foreach (int cell in groups[g].Cells) cells[cell] = colors[g];
                cuts.Add(new Cut(groups[g].Cells[0], groups[g].Cells[groups[g].Cells.Length - 1]));
            }
            var candidate = new BouquetLevel { Cells = cells, Solution = cuts };
            if (!BouquetGenerator.Verify(candidate)) throw new InvalidOperationException("Push and Insert produced an invalid clearing certificate.");
            var protectedFlowers = new List<uint>(); var blockers = new List<uint>();
            if (tuning.PushInsertNoFillers)
            {
                // Protect every dependency, including groups inserted into an existing gap.
                for (int parent = 0; parent < groups.Count; parent++)
                    for (int child = parent + 1; child < groups.Count; child++)
                    {
                        uint blocking = groups[parent].Span & groups[child].Mask;
                        if (blocking == 0) continue;
                        protectedFlowers.Add(groups[parent].Mask); blockers.Add(blocking);
                    }
            }
            else
            {
                for (int child = 0; child < operations.Count; child++)
                {
                    int parent = operations[child].Parent;
                    if (parent < 0) continue;
                    uint blocking = groups[parent].Span & groups[child].Mask;
                    if (blocking == 0 || colors[parent] == colors[child])
                        throw new InvalidOperationException("A push-created dependency was lost during construction.");
                    protectedFlowers.Add(groups[parent].Mask); blockers.Add(blocking);
                }
            }
            var proof = PushInsertDependencyGuard.Check(cells, protectedFlowers.ToArray(), blockers.ToArray(), guardNodes, cancellation);
            if (proof.Status == DependencyGuardStatus.Unknown) { budget = 0; return false; }
            if (proof.Status == DependencyGuardStatus.Bypass) return false; // Recolor before changing geometry.
            var depths = new int[groups.Count];
            int longest = 0, blocked = 0;
            for (int child = 0; child < groups.Count; child++)
            {
                depths[child] = 1;
                for (int parent = 0; parent < child; parent++)
                    if ((groups[parent].Span & groups[child].Mask) != 0) depths[child] = Math.Max(depths[child], depths[parent] + 1);
                longest = Math.Max(longest, depths[child]);
                bool hasBlocker = false;
                for (int later = child + 1; later < groups.Count; later++)
                    if ((groups[child].Span & groups[later].Mask) != 0) { hasBlocker = true; break; }
                if (hasBlocker) blocked++;
            }
            candidate.DependencyChainLength = longest; candidate.Dependencies = blocked;
            result = candidate;
            return true;
        }

        static bool Touching(Group a, Group b)
        {
            foreach (int x in a.Cells) foreach (int y in b.Cells)
                if (Math.Abs(x % Size - y % Size) <= 1 && Math.Abs(x / Size - y / Size) <= 1) return true;
            return false;
        }

        bool Color(int index, int[] colors, int[] totals, bool[,] conflicts)
        {
            if (!Spend()) return false;
            int missing = 0, remaining = 0;
            for (int t = 1; t < totals.Length; t++) missing += Math.Max(0, tuning.PushInsertMinimumFlowersPerType - totals[t]);
            for (int g = index; g < groups.Count; g++) remaining += groups[g].Cells.Length;
            if (missing > remaining) return false;
            if (index == groups.Count) return missing == 0 && Certify(colors);
            var choices = new List<int>();
            if (index < typeCount) choices.Add(index + 1);
            else for (int t = 1; t <= typeCount; t++) choices.Add(t);
            BouquetBoardExperiments.Shuffle(choices, random);
            foreach (int type in choices)
            {
                int count = groups[index].Cells.Length;
                if (totals[type] + count > tuning.PushInsertMaximumFlowersPerType) continue;
                bool valid = true;
                for (int prior = 0; prior < index; prior++)
                    if (conflicts[prior, index] && colors[prior] == type) { valid = false; break; }
                if (!valid) continue;
                colors[index] = type; totals[type] += count;
                if (Color(index + 1, colors, totals, conflicts)) return true;
                totals[type] -= count; colors[index] = 0;
                if (budget <= 0) break;
            }
            return false;
        }
    }
}
