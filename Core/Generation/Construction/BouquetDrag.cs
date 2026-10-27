using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal static class BouquetDrag
    {
        public static int SnapEnd(int start, double x, double y, int size = 5)
        {
            if (Math.Abs(x) < .5 && Math.Abs(y) < .5) return start;
            double angle = Math.Atan2(y, x);
            int direction = (int)Math.Round(angle / (Math.PI / 4), MidpointRounding.AwayFromZero);
            int dx = (int)Math.Round(Math.Cos(direction * Math.PI / 4));
            int dy = (int)Math.Round(Math.Sin(direction * Math.PI / 4));
            int steps = Math.Max(0, (int)Math.Round((x * dx + y * dy) / (dx * dx + dy * dy), MidpointRounding.AwayFromZero));
            int end = start;
            for (int step = 1; step <= Math.Min(size-1, steps); step++)
            {
                int cx = start % size + dx * step, cy = start / size + dy * step;
                if (cx < 0 || cx >= size || cy < 0 || cy >= size) break;
                end = cy * size + cx;
            }
            return end;
        }
        public static List<int> Path(int start, int end, int size = 5)
        {
            var path = new List<int>();
            if (start < 0 || start >= size*size || end < 0 || end >= size*size) return path;
            int x = end % size - start % size, y = end / size - start / size;
            if (x != 0 && y != 0 && Math.Abs(x) != Math.Abs(y)) return path;
            int length = Math.Max(Math.Abs(x), Math.Abs(y));
            for (int i = 0; i <= length; i++) path.Add((start / size + i * Math.Sign(y)) * size + start % size + i * Math.Sign(x));
            return path;
        }
        public static List<int> Blockers(int[] cells, int start, int end)
        {
            var blockers = new List<int>();
            foreach (int index in Path(start, end, BouquetPuzzle.GridSize(cells))) if (cells[index] > 0 && cells[index] != cells[start]) blockers.Add(index);
            return blockers;
        }
        public static int CutEnd(int[] cells, int start, int end)
        {
            int last = -1;
            foreach (int index in Path(start, end, BouquetPuzzle.GridSize(cells)))
            {
                if (cells[index] > 0 && cells[index] != cells[start]) return -1;
                if (cells[index] > 0) last = index;
            }
            return last;
        }
    }
}
