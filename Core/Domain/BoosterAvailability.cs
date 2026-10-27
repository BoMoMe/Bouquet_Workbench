namespace Bomome.Bouquet.Domain
{
    // Cheap applicability only. Solver proof and wallet access stay with their owners.
    public static class BoosterAvailability
    {
        public static bool IsSwapTarget(BoardSnapshot state, int first, int candidate)
        {
            if (state == null || candidate < 0 || candidate >= state.Size * state.Size || state.GetCell(candidate) == 0) return false;
            if (first < 0) return true;
            return first < state.Size * state.Size && state.GetCell(first) > 0 &&
                first != candidate && state.GetCell(first) != state.GetCell(candidate);
        }
        public static bool HasDifferentSpecies(BoardSnapshot state)
        {
            if (state == null) return false;
            int first = 0;
            for (int i = 0; i < state.Size * state.Size; i++)
            { int type = state.GetCell(i); if (type == 0) continue; if (first == 0) first = type; else if (type != first) return true; }
            return false;
        }
        public static bool HasCut(BoardSnapshot state)
        {
            if (state == null || state.Remaining < 2) return false;
            // A matching visible neighbor in any straight direction yields a valid cut.
            for (int i = 0; i < state.Size * state.Size; i++)
            {
                int type = state.GetCell(i); if (type == 0) continue;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int x = i % state.Size + dx, y = i / state.Size + dy;
                    while (x >= 0 && x < state.Size && y >= 0 && y < state.Size)
                    { int other = state.GetCell(y * state.Size + x); if (other > 0) { if (other == type) return true; break; } x += dx; y += dy; }
                }
            }
            return false;
        }
    }
}
