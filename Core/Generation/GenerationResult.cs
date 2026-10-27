using Bomome.Bouquet.Domain;

namespace Bomome.Bouquet.Generation
{
    public enum GenerationStatus { Succeeded, BudgetExceeded, NoCandidate }

    public sealed class GenerationResult
    {
        public GenerationStatus Status { get; }
        public GenerationRequest Request { get; }
        public BoardDefinition Board { get; }
        public int StrategyRevision => Request.Method == GenerationMethod.Prebuilt ? 2 : 1;
        public double ElapsedMilliseconds { get; }
        public string Diagnostic { get; }
        internal GenerationResult(GenerationStatus status, GenerationRequest request, BoardDefinition board, double elapsed, string diagnostic)
        { Status = status; Request = request; Board = board; ElapsedMilliseconds = elapsed; Diagnostic = diagnostic; }
    }
}
