using System;

namespace Bomome.Bouquet.Domain
{
    public static class BoardGeometry
    {
        public const int MinimumSize = 3;
        public const int MaximumSize = 7;

        public static void ValidateSize(int size)
        {
            if (size < MinimumSize || size > MaximumSize)
                throw new ArgumentOutOfRangeException(nameof(size), "Board size must be between three and seven.");
        }

        public static int[] Trace(int size, int start, int end)
        {
            ValidateSize(size);
            if (start < 0 || start >= size * size || end < 0 || end >= size * size)
                return Array.Empty<int>();
            int x = end % size - start % size;
            int y = end / size - start / size;
            if (x != 0 && y != 0 && Math.Abs(x) != Math.Abs(y)) return Array.Empty<int>();
            int steps = Math.Max(Math.Abs(x), Math.Abs(y));
            var path = new int[steps + 1];
            for (int i = 0; i <= steps; i++)
                path[i] = (start / size + i * Math.Sign(y)) * size + start % size + i * Math.Sign(x);
            return path;
        }

        // Pointer displacement is expressed in cells; the endpoint remains on the board.
        public static int SnapEndpoint(int size, int start, double x, double y)
        {
            ValidateSize(size);
            if (start < 0 || start >= size * size) throw new ArgumentOutOfRangeException(nameof(start));
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y))
                throw new ArgumentException("Pointer displacement must be finite.");
            if (Math.Abs(x) < .5 && Math.Abs(y) < .5) return start;
            double direction = Math.Round(Math.Atan2(y, x) / (Math.PI / 4), MidpointRounding.AwayFromZero);
            int dx = (int)Math.Round(Math.Cos(direction * Math.PI / 4));
            int dy = (int)Math.Round(Math.Sin(direction * Math.PI / 4));
            double projected = (x * dx + y * dy) / (dx * dx + dy * dy);
            int steps = (int)Math.Min(size - 1, Math.Max(0, Math.Round(projected, MidpointRounding.AwayFromZero)));
            int end = start;
            for (int i = 1; i <= steps; i++)
            {
                int cx = start % size + dx * i, cy = start / size + dy * i;
                if (cx < 0 || cx >= size || cy < 0 || cy >= size) break;
                end = cy * size + cx;
            }
            return end;
        }
    }
}
