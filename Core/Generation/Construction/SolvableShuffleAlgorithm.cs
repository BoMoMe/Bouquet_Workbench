using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class SolvableShuffleAlgorithm : IBouquetBoardAlgorithm
    {
        internal static BouquetLevel RowGroups(Random random, int availableTypes)
        {
            var board = new BouquetLevel { Cells = new int[25], Solution = new List<Cut>() };
            for (int row = 0; row < 5; row++)
            {
                // All partitions of a five-cell row into legal cuts: 5, 2+3, or 3+2.
                int partition = random.Next(3);
                int firstLength = partition == 0 ? 5 : partition + 1;
                for (int col = 0; col < 5;)
                {
                    int length = col == 0 ? firstLength : 5 - col;
                    int type = BouquetBoardExperiments.ChooseType(random, availableTypes);
                    for (int i = col; i < col + length; i++) board.Cells[row * 5 + i] = type;
                    board.Solution.Add(new Cut(row * 5 + col, row * 5 + col + length - 1));
                    col += length;
                }
            }
            return board;
        }
        public BouquetLevel CreateCandidate(int number, Random random, int searchNodeLimit, CancellationToken cancellation, int availableTypes = 25, BouquetDifficulty? profileDifficulty = null)
        {
            var board = RowGroups(random, availableTypes);
            int iterations = random.Next(3, 26);
            for (int i = 0; i < iterations; i++)
            {
                cancellation.ThrowIfCancellationRequested();
                int a = random.Next(25), b = random.Next(25);
                if (board.Cells[a] == board.Cells[b]) continue;
                int type = board.Cells[a]; board.Cells[a] = board.Cells[b]; board.Cells[b] = type;
                List<Cut> solution = null;
                try { solution = new ExperimentBoardSearch(board.Cells, Math.Min(searchNodeLimit, 10000), cancellation).Solution(); }
                catch (ExperimentSearchLimitException) { }
                if (solution != null) board.Solution = solution;
                else { type = board.Cells[a]; board.Cells[a] = board.Cells[b]; board.Cells[b] = type; }
            }
            return board;
        }
    }
}
