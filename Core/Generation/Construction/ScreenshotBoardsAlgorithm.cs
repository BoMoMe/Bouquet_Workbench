using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class ScreenshotBoardsAlgorithm : IBouquetBoardAlgorithm
    {
        public const int LevelCount = BnsPrebuiltBoardsData.LevelCount;
        const string Symbols = ".BGYRPOW";
        // The current catalog has no green flower; purple is its distinct, stable substitute.
        static readonly string[] Colors = { "", "blue", "purple", "yellow", "red", "pink", "orange", "white" };
        // Read-only generated board/certificate corpus; source hashes and pack boundaries sit beside it.
        static readonly string[] Boards = BnsPrebuiltBoardsData.Boards;
        static readonly int[][] RecordedEndpoints = BnsPrebuiltBoardsData.RecordedEndpoints;
        public static string SourceId(int number)
        {
            int index = SourceLevel(number) - 1;
            for (int pack = BnsPrebuiltBoardsData.PackStarts.Length - 1; pack >= 0; pack--)
                if (index >= BnsPrebuiltBoardsData.PackStarts[pack])
                    return BnsPrebuiltBoardsData.PackNames[pack] + ":" + (index - BnsPrebuiltBoardsData.PackStarts[pack] + 1);
            throw new InvalidOperationException("Prebuilt pack boundaries are invalid.");
        }
        public static List<Cut> RecordedSolution(int number) {
            var endpoints=RecordedEndpoints[SourceLevel(number)-1];var result=new List<Cut>();
            for(int i=0;i<endpoints.Length;i+=2)result.Add(new Cut(endpoints[i],endpoints[i+1]));
            return result;
        }
        public static int SourceLevel(int number) => (Math.Max(1, number) - 1) % LevelCount + 1;
        public static string Rows(int number) => Boards[SourceLevel(number) - 1];
        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit, CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null)
        {
            cancellation.ThrowIfCancellationRequested();
            var cells = new int[25];
            string flat = Rows(number).Replace("/", "");
            for (int i = 0; i < cells.Length; i++) cells[i] = Symbols.IndexOf(flat[i]);
            var usedTypes = new HashSet<int>(cells); usedTypes.Remove(0);
            if (usedTypes.Count > availableTypes) return null;
            var solution = RecordedSolution(number);
            if (solution == null) throw new InvalidOperationException("Screenshot level " + SourceLevel(number) + " is not clearable.");
            var level=new BouquetLevel { Number = SourceLevel(number), Cells = cells, Solution = solution,
                Difficulty = BouquetDifficulty.Regular, Theme = "Prebuilt " + SourceId(number) };
            if(!BouquetGenerator.Verify(level))throw new InvalidOperationException("Recorded dump solution does not match prebuilt level "+SourceLevel(number));
            return level;
        }
        public void ApplyFlowers(BouquetLevel board, BouquetFlowerProfile[] catalog)
        {
            if (catalog == null) return;
            var palette = new int[Colors.Length];
            var assigned = new bool[catalog.Length];
            for (int type = 1; type < Colors.Length; type++)
            {
                if (Array.IndexOf(board.Cells, type) < 0) continue;
                for (int i = 0; i < catalog.Length; i++)
                    if (!assigned[i] && BouquetThemes.ColorOf(catalog[i]) == Colors[type]) { palette[type] = i + 1; assigned[i] = true; break; }

            }
            // Prefer source colors, then substitute unused identities without merging types.
            for (int type = 1; type < Colors.Length; type++)
            {
                if (Array.IndexOf(board.Cells, type) < 0 || palette[type] != 0) continue;
                for (int i = 0; i < catalog.Length; i++) if (!assigned[i])
                { palette[type] = i + 1; assigned[i] = true; break; }
                if (palette[type] == 0) throw new InvalidOperationException("Prebuilt board needs more distinct flowers than this catalog provides.");
            }
            for (int i = 0; i < board.Cells.Length; i++) board.Cells[i] = palette[board.Cells[i]];
        }
    }
}
