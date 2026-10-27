namespace Bomome.Bouquet.Domain
{
    public readonly struct BoardCut
    {
        public int Start { get; }
        public int End { get; }
        public BoardCut(int start, int end) { Start = start; End = end; }
    }
}
