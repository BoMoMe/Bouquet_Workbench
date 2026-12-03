namespace Bomome.Bouquet.Domain
{
    public readonly struct BoardCut
    {
        public int Start { get; }
        public int End { get; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? Pivot { get; }
        public BoardCut(int start, int end, int? pivot = null) { Start = start; End = end; Pivot = pivot; }
    }
}
