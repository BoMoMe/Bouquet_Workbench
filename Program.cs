using Microsoft.Extensions.FileProviders;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Bomome.Bouquet.Domain;
using Bomome.Bouquet.Generation;
var builder=WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5187");
builder.Services.ConfigureHttpJsonOptions(o=>{o.SerializerOptions.IncludeFields=true;o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());});
var app=builder.Build();var store=new BoardStore();var gate=new SemaphoreSlim(2);
Directory.CreateDirectory("Themes");
app.UseDefaultFiles();app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions{FileProvider=new PhysicalFileProvider(Path.GetFullPath("Themes")),RequestPath="/themes"});
app.MapGet("/api/config",()=>new{methods=Enum.GetNames<GenerationMethod>().Concat(new[]{"ChoiceWeave","Manual"}),choiceDefaults=new ChoiceWeaveOptions(),manualDefaults=new{minimumGroups=4,minimumTypes=5,maximumTypes=6},profiles=Enum.GetNames<DifficultyProfile>(),tuning=new GenerationTuning(),snapshot=File.ReadAllText("Core/provenance.json")});
app.MapGet("/api/themes",()=>Directory.GetDirectories("Themes").Where(d=>(File.GetAttributes(d)&FileAttributes.ReparsePoint)==0).Select(d=>new{name=Path.GetFileName(d),images=Directory.GetFiles(d).Where(f=>new[]{".png",".jpg",".jpeg",".webp",".gif"}.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f=>Path.GetFileName(f),StringComparer.OrdinalIgnoreCase).Select(f=>"/themes/"+Uri.EscapeDataString(Path.GetFileName(d))+"/"+Uri.EscapeDataString(Path.GetFileName(f))).ToArray()}).Where(t=>t.images.Length>0));
app.MapGet("/api/prebuilt",()=>Results.File(Path.GetFullPath("Data/prebuilt-index.json"),"application/json"));
app.MapGet("/api/boards/{id}",(string id)=>{try{var b=store.Read(id);return b==null?Results.NotFound():Results.Ok(b);}catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}});
app.MapPost("/api/boards/{id}/findings",(string id,FindingInput input)=>{try{return Results.Ok(store.AddFinding(id,input.Text));}catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}});
app.MapPost("/api/generate",async(GenerateInput input,HttpContext context)=>{
    await gate.WaitAsync(context.RequestAborted);
    try{
        if(input.Node<1)throw new ArgumentException("Node must be positive.");
        if(input.Method=="Manual"){
            if(input.Tuning==null)throw new ArgumentException("Board size is required.");
            var staged=await Task.Run(()=>ManualGenerator.Generate(input.Seed,input.Node,input.Tuning,input.Manual,context.RequestAborted));
            if(staged["cells"]==null)return Results.Ok(staged);
            TypeCyclePresentation.Apply(staged,input.SameTypeCycle,input.Seed,input.Node);
            return Results.Ok(store.SaveGenerated(staged,()=>null));
        }
        if(input.Method=="ChoiceWeave"){
            var experimental=await Task.Run(()=>ChoiceWeaveGenerator.Generate(input.Seed,input.Node,input.Tuning,input.Choice??new ChoiceWeaveOptions(),context.RequestAborted));
            if(experimental["cells"]==null)return Results.Ok(experimental);
            TypeCyclePresentation.Apply(experimental,input.SameTypeCycle,input.Seed,input.Node);
            var array=experimental["cells"].Deserialize<int[]>();var cuts=experimental["solution"].AsArray().Select(n=>new BoardCut(n["start"].GetValue<int>(),n["end"].GetValue<int>())).ToArray();
            return Results.Ok(store.SaveGenerated(experimental,()=>LabGeometry.Analyze(array,5,cuts)));
        }
        if(!Enum.TryParse<GenerationMethod>(input.Method,out var method)||!Enum.IsDefined(method))throw new ArgumentException("Unknown generation method.");
        var flowers=Enumerable.Range(1,12).Select(i=>new FlowerDescriptor("flower."+i)).ToArray();
        var request=new GenerationRequest("workbench",1,input.Node,input.Seed,"workbench",1,input.Profile,method,input.Tuning,flowers);
        var trace=new GenerationTrace();
        var generator=new GenerationService();generator.CandidateConstructed=trace.Capture;
        var result=await Task.Run(()=>generator.Generate(request,context.RequestAborted));
        var board=result.Board;var payload=JsonSerializer.SerializeToNode(new{status=result.Status.ToString(),result.Diagnostic,result.ElapsedMilliseconds,input.Seed,input.Node,method=method.ToString(),profile=input.Profile.ToString(),effectiveProfile=request.Difficulty.ToString(),tuning=input.Tuning,size=board?.Size,width=board?.Size,height=board?.Size,cells=board?.CopyCells(),solution=board?.Solution,certified=board?.HasValidCertificate()},BoardStore.Json)!.AsObject();
        if(board!=null && method==GenerationMethod.PushInsert)payload["generationHistory"]=JsonSerializer.SerializeToNode(trace.Build(result),BoardStore.Json);
        if(board!=null)TypeCyclePresentation.Apply(payload,input.SameTypeCycle,input.Seed,input.Node);
        return Results.Ok(board==null?payload:store.SaveGenerated(payload,()=>LabGeometry.Analyze(payload["cells"].Deserialize<int[]>(),board.Size,board.Solution)));
    }catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}finally{gate.Release();}
});
app.MapPost("/api/boards/{id}/choice-analysis",async(string id,ChoiceAnalysisInput input,HttpContext context)=>{
    if(input.DecisionStates<1||input.DecisionStates>20||input.PolicyTrials<1||input.PolicyTrials>64||input.SearchNodes<1||input.SearchNodes>1000000)return Results.BadRequest(new{error="Invalid choice-analysis budgets."});
    await gate.WaitAsync(context.RequestAborted);
    try{
        var b=store.Read(id);if(b==null)return Results.NotFound();
        if(b["width"]?.GetValue<int>()!=5||b["height"]?.GetValue<int>()!=5)return Results.BadRequest(new{error="Choice analysis currently supports 5×5 only."});
        string key=$"choice-pressure-v1-{input.DecisionStates}-{input.PolicyTrials}-{input.SearchNodes}";
        var existing=b["researchAnalyses"]?[key];if(existing!=null)return Results.Ok(new{cached=true,analysis=existing});
        var cells=b["cells"].Deserialize<int[]>();var solution=b["solution"].AsArray().Select(n=>new Bomome.Bouquet.Generation.Construction.Cut(n["start"].GetValue<int>(),n["end"].GetValue<int>())).ToList();
        var board=new Bomome.Bouquet.Generation.Construction.BouquetLevel{Cells=cells,Solution=solution};
        if(!Bomome.Bouquet.Generation.Construction.BouquetGenerator.Verify(board))return Results.BadRequest(new{error="Analysis requires a valid clearing certificate."});
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);deadline.CancelAfter(5000);
        JsonNode result;
        try{
            var pressure=await Task.Run(()=>new ChoicePressureEvaluator(input.SearchNodes,input.DecisionStates,input.PolicyTrials,deadline.Token).Evaluate(board));
            result=JsonSerializer.SerializeToNode(new{status="Complete",pressure,conditions=input,sourceFingerprint=b["fingerprint"]?.GetValue<string>(),computedAt=DateTimeOffset.UtcNow},BoardStore.Json);
        }catch(Bomome.Bouquet.Generation.Construction.ExperimentSearchLimitException){result=new JsonObject{["status"]="Unknown",["reason"]="Exact search node budget reached."};}
        catch(OperationCanceledException){context.RequestAborted.ThrowIfCancellationRequested();result=new JsonObject{["status"]="Unknown",["reason"]="Five-second analysis deadline reached."};}
        store.SaveResearch(id,key,result);return Results.Ok(new{cached=false,analysis=result});
    }catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}finally{gate.Release();}
});
app.MapPost("/api/preview",(PreviewInput input)=>{try{return Results.Ok(LabGeometry.Preview(input.Cells,input.Width??input.Size,input.Height??input.Size,input.Start,input.End));}catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}});
app.MapPost("/api/solve",async(SolveInput input,HttpContext context)=>{
    await gate.WaitAsync(context.RequestAborted);
    try{
        int width=input.Width??input.Size,height=input.Height??input.Size;LabGeometry.Validate(input.Cells,width,height);
        string state=string.Join(",",input.Cells);var cached=input.Id==null?null:store.SolverResult(input.Id,state);
        if(cached!=null)return Results.Ok(new{cached=true,result=cached["result"]});
        object result;
        if(input.Cells.All(v=>v==0))result=new{status="Found",solution=Array.Empty<BoardCut>(),isMinimum=true,visitedNodes=0};
        else if(width!=height||width<5||width>7)result=new{status="Unsupported",solution=Array.Empty<BoardCut>(),isMinimum=false,visitedNodes=0};
        else{
            var definition=new BoardDefinition("analysis",1,width,Enumerable.Range(1,12).Select(i=>"flower."+i).ToArray(),input.Cells,null);
            var search=await Task.Run(()=>BoardSolver.Find(new BoardState(definition).Snapshot,100000,2000,true,context.RequestAborted));
            result=new{status=search.Status.ToString(),search.Solution,search.IsMinimum,search.VisitedNodes};
        }
        var node=JsonSerializer.SerializeToNode(result,BoardStore.Json);if(input.Id!=null)store.SaveSolver(input.Id,state,node);
        return Results.Ok(new{cached=false,result=node});
    }catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}finally{gate.Release();}
});
app.Run();
record GenerateInput(int Seed,int Node,string Method,GenerationTuning Tuning,DifficultyProfile Profile=DifficultyProfile.FreeFlow,ChoiceWeaveOptions Choice=null,ManualOptions Manual=null,bool SameTypeCycle=true);
record PreviewInput(int[] Cells,int Size,int Start,int End,int? Width=null,int? Height=null);
record SolveInput(int[] Cells,int Size,int? Width=null,int? Height=null,string Id=null);
record FindingInput(string Text);

record ChoiceAnalysisInput(int DecisionStates=10,int PolicyTrials=12,int SearchNodes=50000);
