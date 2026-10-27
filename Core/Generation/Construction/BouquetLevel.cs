using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal sealed class BouquetLevel
    {
        public int Number;
        public bool FreeFlow;
        public int Size => BouquetPuzzle.GridSize(Cells);
        public string Theme;
        public BouquetDifficulty Difficulty;
        public int[] Cells;
        public List<Cut> Solution;
        public int Dependencies;
        public int DependencyChainLength;
        public int FlowerCount { get { int n = 0; foreach (int cell in Cells) if (cell > 0) n++; return n; } }
    }
}
