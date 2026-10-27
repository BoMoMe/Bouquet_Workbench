using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bomome.Bouquet.Domain;
using Bomome.Bouquet.Generation;
using Bomome.Bouquet.Generation.Construction;

internal sealed record ChoiceWeaveOptions(int Layouts=24,int DecisionStates=10,int PolicyTrials=12)
{
    internal void Validate(){if(Layouts<1||Layouts>128||DecisionStates<1||DecisionStates>20||PolicyTrials<1||PolicyTrials>64)throw new ArgumentException("Choice Weave budgets: layouts 1–128, decision states 1–20, policy trials 1–64.");}
}
internal static class ChoiceWeaveGenerator
{
    internal const string Revision="choice-weave-v3-fixed-type-order";
    internal static JsonObject Generate(int seed,int node,GenerationTuning tuning,ChoiceWeaveOptions options,CancellationToken cancellation)
    {
        if(tuning==null)throw new ArgumentException("Generation tuning is required.");
        tuning.Validate(GenerationMethod.PushInsert);options.Validate();if(node<1)throw new ArgumentException("Node must be positive.");
        var watch=Stopwatch.StartNew();using var budget=CancellationTokenSource.CreateLinkedTokenSource(cancellation);budget.CancelAfter(tuning.TimeBudgetMilliseconds);
        var random=new Random(unchecked(seed+node*104729+943549));var constructor=new ChoiceWeaveConstructor(tuning);
        var evaluator=new ChoicePressureEvaluator(tuning.SearchNodes,options.DecisionStates,options.PolicyTrials,budget.Token);
        BouquetLevel best=null;ChoicePressureEvaluator.Pressure bestPressure=null;PushInsertOperation[] bestOperations=null;
        int evaluated=0,rejected=0,unknown=0;bool timeLimit=false;
        try{
            for(int layout=0;layout<Math.Min(options.Layouts,tuning.Candidates);layout++){
                budget.Token.ThrowIfCancellationRequested();
                var board=constructor.CreateCandidate(node,random,tuning.SearchNodes,budget.Token,12,BouquetDifficulty.Regular);
                if(board==null)continue;
                var operations=constructor.LastOperations.Select(o=>new PushInsertOperation(o.Parent,o.From,o.To,o.Inserted)).ToArray();
                if(!WithinLimits(board,tuning)||!BouquetGenerator.Verify(board)){rejected++;continue;}
                ChoicePressureEvaluator.Pressure pressure;
                try{pressure=evaluator.Evaluate(board);evaluated++;}
                catch(ExperimentSearchLimitException){unknown++;continue;}
                if(bestPressure==null||pressure.Score>bestPressure.Score){best=Clone(board);bestPressure=pressure;bestOperations=operations;}

            }
        }catch(OperationCanceledException){cancellation.ThrowIfCancellationRequested();timeLimit=true;}
        var payload=new JsonObject{["method"]="ChoiceWeave",["methodRevision"]=Revision,["profile"]="FreeFlow",["effectiveProfile"]="FreeFlow",["seed"]=seed,["node"]=node,
            ["tuning"]=JsonSerializer.SerializeToNode(tuning,BoardStore.Json),["choice"]=JsonSerializer.SerializeToNode(options,BoardStore.Json),
            ["elapsedMilliseconds"]=watch.Elapsed.TotalMilliseconds,["evaluatedLayouts"]=evaluated,["rejectedLayouts"]=rejected,["unknownLayouts"]=unknown,["selectionStoppedByBudget"]=timeLimit};
        if(best==null){payload["status"]=timeLimit?"BudgetExceeded":"NoCandidate";payload["diagnostic"]="No fully evaluated, certified Choice Weave candidate within budget. Unknown searches never count as traps.";return payload;}
        cancellation.ThrowIfCancellationRequested();
        // Capture the selected geometry branch before the shared presentation transform.
        var trace=new GenerationTrace();trace.Capture(best,bestOperations);
        var flowers=Enumerable.Range(1,12).Select(i=>new FlowerDescriptor("flower."+i)).ToArray();
        var request=new GenerationRequest("workbench",1,node,seed,"workbench",1,DifficultyProfile.FreeFlow,GenerationMethod.PushInsert,tuning,flowers);
        PresentWithFixedTypes(best,node,seed);
        var definition=new BoardDefinition("workbench",1,5,flowers.Select(f=>f.Id).ToArray(),best.Cells,best.Solution.Select(c=>new BoardCut(c.Start,c.End)).ToArray());
        if(!definition.HasValidCertificate())throw new InvalidOperationException("Choice Weave lost its certificate.");
        var generationResult=new GenerationResult(GenerationStatus.Succeeded,request,definition,watch.Elapsed.TotalMilliseconds,"Choice Weave");
        payload["status"]="Succeeded";payload["diagnostic"]="Cyclic logical type allocation per construction group; certificate-preserving choice search.";
        payload["size"]=5;payload["width"]=5;payload["height"]=5;payload["cells"]=JsonSerializer.SerializeToNode(definition.CopyCells());
        payload["solution"]=JsonSerializer.SerializeToNode(definition.Solution,BoardStore.Json);payload["certified"]=true;
        payload["choiceAnalysis"]=JsonSerializer.SerializeToNode(bestPressure,BoardStore.Json);
        payload["generationHistory"]=JsonSerializer.SerializeToNode(trace.Build(generationResult),BoardStore.Json);
        payload["generationHistory"]["scope"]="Accepted geometry branch with final chosen flower assignment. All boards use logical types 1, 2, 3, ... in the same construction-group cycle. Rejected geometry trials are not timeline steps.";
        payload["elapsedMilliseconds"]=watch.Elapsed.TotalMilliseconds;return payload;
    }
    // Preserve the existing geometric presentation, but do not randomize the palette.
    // Constructor type 1 always remains catalogue type 1 on every board.
    static void PresentWithFixedTypes(BouquetLevel board,int node,int seed)
    {
        int symmetry=new Random(unchecked(seed+node*3571)).Next(8);
        int Map(int cell){int x=cell%5,y=cell/5;if(symmetry>=4)x=4-x;for(int i=0;i<symmetry%4;i++){int old=x;x=4-y;y=old;}return y*5+x;}
        var cells=new int[25];for(int i=0;i<25;i++)cells[Map(i)]=board.Cells[i];board.Cells=cells;
        foreach(var cut in board.Solution){cut.Start=Map(cut.Start);cut.End=Map(cut.End);}
    }
    static BouquetLevel Clone(BouquetLevel b)=>new(){Number=b.Number,FreeFlow=true,Difficulty=BouquetDifficulty.Regular,Theme="Choice Weave",Cells=(int[])b.Cells.Clone(),Solution=b.Solution.Select(c=>new Cut(c.Start,c.End)).ToList()};
    static bool WithinLimits(BouquetLevel board,GenerationTuning tuning)
    {
        var counts=board.Cells.Where(v=>v>0).GroupBy(v=>v).Select(g=>g.Count()).ToArray();
        return board.FlowerCount==tuning.PushInsertFlowers&&counts.Length>=tuning.PushInsertMinimumTypes&&counts.Length<=tuning.PushInsertMaximumTypes&&counts.All(n=>n>=tuning.PushInsertMinimumFlowersPerType&&n<=tuning.PushInsertMaximumFlowersPerType);
    }
}
