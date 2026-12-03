using Bomome.Bouquet.Domain;

// Island-only pass. Existing cuts retain their exact removal sets.
internal static class ManualIslandFillers
{
    internal sealed record Pair(int Island,int Counterpart,int Type,int CutIndex,int NeighborMatches);
    internal sealed record Result(int[] Cells,BoardCut[] Solution,List<Pair> Pairs,int[] Unfilled);
    internal static Result Fill(int[] original,BoardCut[] solution,int seed,int node,CancellationToken cancellation, IReadOnlySet<int> reserved=null)
    {
        int size=(int)Math.Sqrt(original.Length);var cells=(int[])original.Clone();var cuts=solution.ToList();var pairs=new List<Pair>();
        var random=new Random(unchecked(seed*397^node*104729^29173));
        bool Island(int i)=>reserved?.Contains(i)!=true&&cells[i]==0&&Neighbors(i,size).All(n=>cells[n]!=0);
        var attempted=new HashSet<int>();
        while(true){
            int island=Enumerable.Range(0,cells.Length).FirstOrDefault(i=>Island(i)&&!attempted.Contains(i),-1);
            if(island<0)break;attempted.Add(island);
            cancellation.ThrowIfCancellationRequested();if(cells[island]!=0)continue;
            var expected=Removals(cells,cuts);if(expected==null)throw new InvalidOperationException("Invalid chain before island fill.");
            var candidates=new List<(int Other,int Type,int Score,int Tie)>();
            var types=cells.Where(t=>t>0).Distinct().OrderBy(t=>t).ToArray();
            for(int other=0;other<cells.Length;other++)if(other!=island&&reserved?.Contains(other)!=true&&cells[other]==0&&LabGeometry.Trace(size,island,other).Length>0)
                foreach(int type in types){
                    int score=Neighbors(island,size).Concat(Neighbors(other,size)).Distinct().Count(i=>cells[i]==type);
                    candidates.Add((other,type,score,random.Next()));
                }
            bool placed=false;
            foreach(var candidate in candidates.OrderBy(c=>c.Score).ThenBy(c=>c.Tie)){
                cancellation.ThrowIfCancellationRequested();
                var trial=(int[])cells.Clone();trial[island]=trial[candidate.Other]=candidate.Type;
                for(int at=0;at<=cuts.Count;at++){
                    var proposed=cuts.ToList();proposed.Insert(at,new BoardCut(island,candidate.Other));
                    var removed=Removals(trial,proposed);if(removed==null)continue;
                    if(!removed[at].OrderBy(i=>i).SequenceEqual(new[]{island,candidate.Other}.OrderBy(i=>i)))continue;
                    if(expected.Where((set,i)=>!set.SequenceEqual(removed[i<at?i:i+1])).Any())continue;
                    cells=trial;cuts=proposed;pairs.Add(new Pair(island,candidate.Other,candidate.Type,at,candidate.Score));placed=true;break;
                }
                if(placed)break;
            }
        }
        return new Result(cells,cuts.ToArray(),pairs.Select(p=>p with{CutIndex=cuts.FindIndex(c=>c.Start==p.Island&&c.End==p.Counterpart)}).ToList(),Enumerable.Range(0,cells.Length).Where(Island).ToArray());
    }
    internal static IEnumerable<int> Neighbors(int cell,int size=5)
    {
        for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
            int x=cell%size+dx,y=cell/size+dy;
            if((dx!=0||dy!=0)&&x>=0&&x<size&&y>=0&&y<size)yield return y*size+x;
        }
    }
    internal static List<int[]> Removals(int[] cells,IReadOnlyList<BoardCut> cuts)
    {
        int size=(int)Math.Sqrt(cells.Length);var state=(int[])cells.Clone();var result=new List<int[]>();
        foreach(var cut in cuts){
            var span=LabGeometry.Trace(size,cut);int type=state[cut.Start];
            if(type==0||state[cut.End]!=type||span.Length==0||span.Any(i=>state[i]!=0&&state[i]!=type))return null;
            var removed=span.Where(i=>state[i]==type).ToArray();if(removed.Length<2)return null;
            result.Add(removed);foreach(int i in removed)state[i]=0;
        }
        return state.Any(i=>i!=0)?null:result;
    }
}
