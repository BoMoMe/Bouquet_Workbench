using Bomome.Bouquet.Domain;

internal static class ManualFinalPair
{
    internal sealed record Result(bool Applied,string Reason,int[] Cells,BoardCut[] Solution,int Type,int[] Pair,int CheckedStates,bool Fallback=false,bool ShortcutSafe=true,string Mode="final-fill");
    internal static Result Fill(int[] cells,BoardCut[] cuts,int seed,int node,CancellationToken cancellation,int maximumTypes=12,IReadOnlySet<int> reserved=null)
    {
        int size=(int)Math.Sqrt(cells.Length);var empty=Enumerable.Range(0,cells.Length).Where(i=>cells[i]==0&&reserved?.Contains(i)!=true).ToArray();int checkedStates=0;
        Result Skip(string reason)=>new(false,reason,cells,cuts,0,empty,checkedStates);
        if(empty.Length==1)return ExtendPair(cells,cuts,empty[0],seed,node,cancellation);
        if(empty.Length is not (2 or 3))return Skip("Requires exactly two or three vacant cells.");
        int a=empty[0],b=empty[^1];var span=LabGeometry.Trace(size,a,b);
        if(span.Length==0||empty.Any(i=>!span.Contains(i)))return Skip("Last vacant cells do not share a cut line.");
        var expected=ManualIslandFillers.Removals(cells,cuts);
        if(expected==null)throw new InvalidOperationException("Invalid solution before final fill.");
        var random=new Random(unchecked(seed*397^node*104729^61231));
        // Random type trials; no new difficulty weighting. Respect the configured type limit.
        var neighbors=empty.SelectMany(i=>ManualIslandFillers.Neighbors(i,size)).Except(empty).Distinct().ToArray();
        var types=Enumerable.Range(1,maximumTypes).Select(t=>new{Type=t,Matches=neighbors.Count(i=>cells[i]==t),Tie=random.Next()}).OrderBy(t=>t.Matches).ThenBy(t=>t.Tie).Select(t=>t.Type).ToArray();
        foreach(int type in types){
            cancellation.ThrowIfCancellationRequested();
            var trial=(int[])cells.Clone();foreach(int cell in empty)trial[cell]=type;
            for(int at=0;at<=cuts.Length;at++){
                var proposed=cuts.ToList();proposed.Insert(at,new BoardCut(a,b));
                var removed=ManualIslandFillers.Removals(trial,proposed);
                if(removed==null||!removed[at].SequenceEqual(empty))continue;
                if(expected.Where((set,i)=>!set.SequenceEqual(removed[i<at?i:i+1])).Any())continue;
                bool safe=NoMixedCuts(trial,empty,cancellation,out int visited);checkedStates+=visited;
                return new(true,"Random type fill with a verified clearing sequence.",trial,proposed.ToArray(),type,empty,checkedStates,!safe,safe);
            }
        }
        return Skip("No type could fill the last cells while preserving the saved clearing sequence.");
    }
    static Result ExtendPair(int[] cells,BoardCut[] cuts,int island,int seed,int node,CancellationToken cancellation)
    {
        int size=(int)Math.Sqrt(cells.Length);var expected=ManualIslandFillers.Removals(cells,cuts);
        if(expected==null)throw new InvalidOperationException("Invalid certificate before island extension.");
        var random=new Random(unchecked(seed*397^node*104729^41971));
        foreach(int at in Enumerable.Range(0,cuts.Length).OrderBy(_=>random.Next())){
            cancellation.ThrowIfCancellationRequested();if(cuts[at].Pivot.HasValue)continue;var group=expected[at];
            if(group.Length!=2||!ManualIslandFillers.Neighbors(group[0],size).Contains(group[1]))continue;
            var triple=group.Append(island).OrderBy(i=>i).ToArray();var line=LabGeometry.Trace(size,triple[0],triple[^1]);
            if(line.Length==0||triple.Any(i=>!line.Contains(i)))continue;
            int type=cells[group[0]];var trial=(int[])cells.Clone();trial[island]=type;
            var proposed=(BoardCut[])cuts.Clone();proposed[at]=new BoardCut(triple[0],triple[^1]);
            var removed=ManualIslandFillers.Removals(trial,proposed);
            if(removed==null||!removed[at].SequenceEqual(triple))continue;
            if(expected.Where((set,i)=>i!=at&&!set.SequenceEqual(removed[i])).Any())continue;
            return new(true,"Last island extends an adjacent two-flower group into a verified three-flower cut.",trial,proposed,type,new[]{island},0,false,false,"island-pair-extension");
        }
        return new(false,"No adjacent two-flower group aligns with the island and preserves a clearing sequence.",cells,cuts,0,new[]{island},0,false,true,"island-pair-extension");
    }
    // Every reachable legal cut must remove either original flowers only or this exact pair.
    // Reject unknown/budget-limited candidates rather than silently accepting them.
    static bool NoMixedCuts(int[] cells,int[] group,CancellationToken cancellation,out int visited)
    {
        int size=(int)Math.Sqrt(cells.Length);
        // Occupancy changes cannot create a new geometric alignment.
        if(!Enumerable.Range(0,cells.Length).Any(i=>!group.Contains(i)&&cells[i]==cells[group[0]]&&group.Any(g=>LabGeometry.Trace(size,g,i).Length>0))){visited=0;return true;}
        const int limit=50000;ulong pair=0,initial=0;foreach(int cell in group)pair|=1UL<<cell;
        for(int i=0;i<cells.Length;i++)if(cells[i]!=0)initial|=1UL<<i;
        var seen=new HashSet<ulong>();var pending=new Stack<ulong>();pending.Push(initial);
        while(pending.Count>0){
            cancellation.ThrowIfCancellationRequested();ulong state=pending.Pop();if(!seen.Add(state))continue;
            if(seen.Count>limit){visited=seen.Count;return false;}
            for(int from=0;from<cells.Length;from++)if((state&(1UL<<from))!=0)
                for(int to=from+1;to<cells.Length;to++)if((state&(1UL<<to))!=0&&cells[from]==cells[to]){
                    var line=LabGeometry.Trace(size,from,to);if(line.Length==0)continue;
                    ulong removed=0;bool blocked=false;
                    foreach(int i in line)if((state&(1UL<<i))!=0){if(cells[i]!=cells[from]){blocked=true;break;}removed|=1UL<<i;}
                    if(blocked)continue;
                    if((removed&pair)!=0&&removed!=pair){visited=seen.Count;return false;}
                    pending.Push(state&~removed);
                }
        }
        visited=seen.Count;return true;
    }
}
