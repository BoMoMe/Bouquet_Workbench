using Bomome.Bouquet.Domain;
using Bomome.Bouquet.Generation;
using Bomome.Bouquet.Generation.Construction;

// Captures only the accepted branch, not speculative failed search/backtracking.
sealed class GenerationTrace
{
    sealed record Candidate(BouquetLevel Level, PushInsertOperation[] Operations);
    readonly List<Candidate> candidates=new();
    internal void Capture(BouquetLevel level,IReadOnlyList<PushInsertOperation> operations)
    {
        candidates.Add(new Candidate(level,operations.Select(o=>new PushInsertOperation(o.Parent,o.From,o.To,o.Inserted)).ToArray()));
    }
    public object Build(GenerationResult result)
    {
        var final=result.Board.CopyCells();
        var chosen=candidates.FirstOrDefault(c=>c.Level.Cells.SequenceEqual(final) && c.Level.Solution.Count==result.Board.Solution.Count &&
            c.Level.Solution.Select((cut,i)=>cut.Start==result.Board.Solution[i].Start && cut.End==result.Board.Solution[i].End).All(x=>x))
            ??throw new InvalidOperationException("Selected PushInsert candidate was not captured.");
        var operations=chosen.Operations;
        // Recover each group's final raw cell set, since later pushes move its endpoints.
        var finalGroups=new List<List<int>>();
        foreach(var op in operations){
            if(op.Parent>=0){if(!finalGroups[op.Parent].Remove(op.From))throw new InvalidOperationException("Trace parent endpoint missing.");finalGroups[op.Parent].Add(op.To);}
            finalGroups.Add(op.Inserted.ToList());
        }
        int symmetry=new Random(unchecked(result.Request.Seed+result.Request.NodeNumber*3571)).Next(8);
        int Map(int cell){int x=cell%5,y=cell/5;if(symmetry>=4)x=4-x;for(int n=0;n<symmetry%4;n++){int old=x;x=4-y;y=old;}return y*5+x;}
        var types=finalGroups.Select(g=>final[Map(g[0])]).ToArray();
        for(int i=0;i<types.Length;i++)if(types[i]==0 || finalGroups[i].Any(k=>final[Map(k)]!=types[i]))throw new InvalidOperationException("Trace type mapping failed.");
        var cells=new int[25];var owners=new int[25];var frames=new List<TraceFrame>();
        void Add(string phase,string label,int group,int parent=-1,int? from=null,int? to=null,int[] inserted=null){frames.Add(new TraceFrame((int[])cells.Clone(),(int[])owners.Clone(),phase,label,group,parent,from,to,inserted??Array.Empty<int>()));}
        Add("empty","Empty board",-1);
        for(int i=0;i<operations.Length;i++){
            var op=operations[i];
            if(op.Parent>=0){
                int from=Map(op.From),to=Map(op.To);
                if(cells[from]!=types[op.Parent] || cells[to]!=0)throw new InvalidOperationException("Invalid recorded push occupancy.");
                var path=LabGeometry.Trace(5,from,to);if(path.Skip(1).Any(k=>cells[k]!=0))throw new InvalidOperationException("Recorded push crosses a flower.");
                cells[from]=0;cells[to]=types[op.Parent];owners[from]=0;owners[to]=op.Parent+1;
                Add("push",$"Push group {op.Parent+1}: {from+1} → {to+1}",op.Parent,op.Parent,from,to);
            }
            var inserted=op.Inserted.Select(Map).ToArray();
            if(inserted.Any(k=>cells[k]!=0))throw new InvalidOperationException("Recorded insertion overlaps flowers.");
            foreach(int cell in inserted){cells[cell]=types[i];owners[cell]=i+1;}
            string kind=i==0?"seed":op.Parent>=0?"insert":"placement";
            Add(kind,$"{(i==0?"Seed":op.Parent>=0?"Insert":"Place seed / finishing")} group {i+1} · {inserted.Length} flowers",i,op.Parent,inserted:inserted);
        }
        if(!cells.SequenceEqual(final))throw new InvalidOperationException("Trace does not settle on the published board.");
        return new{version="push-insert-history-v1",kind="actual-accepted-construction",scope="Accepted construction branch only; failed trials/backtracking are not recorded. Types use the final assignment.",symmetry,frames};
    }
    record TraceFrame(int[] Cells,int[] Owners,string Phase,string Label,int Group,int Parent,int? From,int? To,int[] Inserted);
}
