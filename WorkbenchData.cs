using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;
using Bomome.Bouquet.Domain;

// Web-workbench only geometry adapter. MVP snapshot remains unchanged.
static class LabGeometry
{
    public static int[] Trace(int width, int start, int end)
    {
        int dx=end%width-start%width, dy=end/width-start/width;
        if(start==end || (dx!=0 && dy!=0 && Math.Abs(dx)!=Math.Abs(dy))) return Array.Empty<int>();
        return Enumerable.Range(0,Math.Max(Math.Abs(dx),Math.Abs(dy))+1).Select(i=>start+i*(Math.Sign(dx)+width*Math.Sign(dy))).ToArray();
    }
    public static int[] Trace(int width, BoardCut cut) => cut.Pivot is int pivot
        ? Trace(width, cut.Start, pivot).Concat(Trace(width, pivot, cut.End).Skip(1)).ToArray()
        : Trace(width, cut.Start, cut.End);

    public static void Validate(int[] cells,int width,int height)
    {
        if(width<2 || width>16 || height<2 || height>16 || cells==null || cells.Length!=width*height || cells.Any(v=>v<0 || v>12))
            throw new ArgumentException("Expected a 2–16 cell width/height and row-major cells with values 0–12.");
    }
    public static object Preview(int[] cells,int width,int height,int start,int end)
    {
        Validate(cells,width,height);
        if(width==height && width>=5 && width<=7) return BoardRules.Preview(cells,width,start,end);
        string status; int[] path=Array.Empty<int>(),flowers=Array.Empty<int>(),blockers=Array.Empty<int>();
        if(start<0 || end<0 || start>=cells.Length || end>=cells.Length) status="OutsideBoard";
        else if(cells[start]==0) status="EmptyStart";
        else {
            path=Trace(width,start,end); flowers=path.Where(i=>cells[i]==cells[start]).ToArray();blockers=path.Where(i=>cells[i]>0 && cells[i]!=cells[start]).ToArray();
            status=path.Length==0?"NotStraight":blockers.Length>0?"Blocked":flowers.Length<2?"TooFewFlowers":"Valid";
        }
        return new {status,isValid=status=="Valid",path,flowers,blockers};
    }
    public static object Analyze(int[] cells,int width,IReadOnlyList<BoardCut> solution)
    {
        var state=(int[])cells.Clone(); var groups=new List<LabGroup>();
        foreach(var cut in solution) {
            var path=Trace(width,cut);int type=state[cut.Start];
            var removed=path.Where(i=>state[i]==type).ToArray();
            groups.Add(new LabGroup(cut,path,removed,type));foreach(int i in removed)state[i]=0;
        }
        groups.Reverse();var depths=new List<int>();var edges=new List<int[]>();
        for(int i=0;i<groups.Count;i++) {
            var parents=Enumerable.Range(0,i).Where(j=>groups[j].Path.Intersect(groups[i].Removed).Any()).ToArray();
            depths.Add(1+parents.Select(j=>depths[j]).DefaultIfEmpty(0).Max());edges.AddRange(parents.Select(j=>new[]{j,i}));
        }
        var openings=new HashSet<string>();
        for(int a=0;a<cells.Length;a++)if(cells[a]>0)for(int b=a+1;b<cells.Length;b++)if(cells[a]==cells[b]) {
            var path=Trace(width,a,b);if(path.Length>0 && path.All(i=>cells[i]==0 || cells[i]==cells[a]))openings.Add(string.Join(",",path.Where(i=>cells[i]>0)));
        }
        return new {version="geometry-v1",computedAt=DateTimeOffset.UtcNow,groups=groups.Count,construction=groups,depth=depths.DefaultIfEmpty(0).Max(),edges,
            diagonal=solution.Count(c=>c.Start%width!=c.End%width && c.Start/width!=c.End/width),openings=openings.Count,
            flowers=cells.Count(v=>v>0),typeCounts=cells.Where(v=>v>0).GroupBy(v=>v).ToDictionary(g=>g.Key,g=>g.Count()),gapCuts=groups.Count(g=>g.Path.Length>g.Removed.Length),
            branchingGroups=edges.GroupBy(e=>e[1]).Count(g=>g.Count()>1),interpretation="Certificate-relative geometric dependencies; not forced player order or a difficulty score."};
    }
    public record LabGroup(BoardCut Cut,int[] Path,int[] Removed,int Type);
}

sealed class BoardStore
{
    readonly string directory=Path.GetFullPath("Data/Boards");
    readonly object sync=new();
    public static readonly System.Text.Json.JsonSerializerOptions Json=new(System.Text.Json.JsonSerializerDefaults.Web){WriteIndented=true,IncludeFields=true};
    public BoardStore(){Directory.CreateDirectory(directory);}
    string FilePath(string id) {
        if(string.IsNullOrEmpty(id)||id.Length>140||id.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='-'&&c!='_'))throw new ArgumentException("Invalid board ID.");
        return Path.Combine(directory,id+".json");
    }
    public JsonObject Read(string id){lock(sync){var path=FilePath(id);return File.Exists(path)?JsonNode.Parse(File.ReadAllText(path))!.AsObject():null;}}
    void Write(string id,JsonObject board){var path=FilePath(id);var temp=path+".tmp";File.WriteAllText(temp,board.ToJsonString(Json));File.Move(temp,path,true);}
    public JsonObject SaveGenerated(JsonObject board,Func<object> analyze) {
        string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(board.ToJsonString()))).ToLowerInvariant();
        // Identity excludes timings/analysis. Store the request independently of UI state.
        string identity=board["method"]+":"+board["profile"]+":"+board["seed"]+":"+board["node"]+":"+board["tuning"]?.ToJsonString()+":"+board["cells"]?.ToJsonString();
        if(board["method"]?.GetValue<string>()=="ChoiceWeave")identity=board["methodRevision"]+":"+board["choice"]?.ToJsonString()+":"+identity;
        if(board["method"]?.GetValue<string>()=="Manual")identity=board["methodRevision"]+":"+board["manual"]?.ToJsonString()+":"+identity;
        string id="generated-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).ToLowerInvariant()[..24];
        lock(sync){var previous=Read(id);if(previous!=null){if(board["generationHistory"]!=null && previous["generationHistory"]==null){previous["generationHistory"]=board["generationHistory"].DeepClone();Write(id,previous);}return previous;}if(board["analysis"]==null)board["analysis"]=System.Text.Json.JsonSerializer.SerializeToNode(analyze(),Json);board["id"]=id;board["fingerprint"]=hash;board["findings"]=new JsonArray();board["solverResults"]=new JsonArray();Write(id,board);return board;}
    }
    public JsonObject SaveResearch(string id,string key,JsonNode result){lock(sync){var b=Read(id)??throw new ArgumentException("Board not found.");var research=(b["researchAnalyses"]??=new JsonObject()).AsObject();research[key]=result.DeepClone();Write(id,b);return b;}}
    public JsonObject AddFinding(string id,string text){if(string.IsNullOrWhiteSpace(text)||text.Length>10000)throw new ArgumentException("Write a note of 1–10,000 characters.");lock(sync){var b=Read(id)??throw new ArgumentException("Board not found.");(b["findings"]??=new JsonArray()).AsArray().Add(new JsonObject{["at"]=DateTimeOffset.UtcNow.ToString("O"),["text"]=text});Write(id,b);return b;}}
    public JsonNode SolverResult(string id,string state){lock(sync){return Read(id)?["solverResults"]?.AsArray().FirstOrDefault(n=>n?["state"]?.GetValue<string>()==state && n?["version"]?.GetValue<string>()=="mvp-solver-v1-100k-2s")?.DeepClone();}}
    public void SaveSolver(string id,string state,JsonNode result){lock(sync){var b=Read(id);if(b==null)return;var list=(b["solverResults"]??=new JsonArray()).AsArray();if(list.Any(n=>n?["state"]?.GetValue<string>()==state))return;list.Add(new JsonObject{["state"]=state,["version"]="mvp-solver-v1-100k-2s",["at"]=DateTimeOffset.UtcNow.ToString("O"),["result"]=result.DeepClone()});Write(id,b);}}
}
