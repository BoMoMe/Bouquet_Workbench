using Bomome.Bouquet.Domain;

internal static class ManualPocketFillers
{
    internal sealed record Group(int[] Cells,int Type,int BlockedCuts,int NeighborMatches);
    internal sealed record Result(int[] Cells,BoardCut[] Solution,List<Group> Groups,int SearchNodes,bool SearchLimited,int[] Unfilled);
    internal static Result Fill(int[] original,BoardCut[] solution,int maximumTypes,int seed,int node,CancellationToken cancellation,IReadOnlySet<int> reserved=null)
    {
        int size=(int)Math.Sqrt(original.Length);const int budget=10000;int visited=0,bestCount=0,bestLinks=-1,bestNeighbors=int.MaxValue;bool limited=false,done=false;
        var random=new Random(unchecked(seed*397^node*104729^82637));
        var bestCells=(int[])original.Clone();var bestCuts=solution;var bestGroups=new List<Group>();
        var components=new Dictionary<int,int>();int component=0;
        foreach(int cell in Enumerable.Range(0,original.Length).Where(i=>original[i]==0))if(!components.ContainsKey(cell)){
            var queue=new Queue<int>();queue.Enqueue(cell);components[cell]=component;
            while(queue.Count>0)foreach(int next in ManualIslandFillers.Neighbors(queue.Dequeue(),size))if(original[next]==0&&!components.ContainsKey(next)){components[next]=component;queue.Enqueue(next);}
            component++;
        }
        Search((int[])original.Clone(),solution,new List<Group>(),0,0);
        return new(bestCells,bestCuts,bestGroups,visited,limited,Enumerable.Range(0,original.Length).Where(i=>bestCells[i]==0).ToArray());
        void Search(int[] cells,BoardCut[] cuts,List<Group> groups,int links,int neighborMatches){
            cancellation.ThrowIfCancellationRequested();if(done)return;
            if(++visited>budget){limited=true;return;}
            int filled=groups.Sum(g=>g.Cells.Length);
            if(filled>bestCount||filled==bestCount&&(neighborMatches<bestNeighbors||neighborMatches==bestNeighbors&&links>bestLinks)){bestCount=filled;bestLinks=links;bestNeighbors=neighborMatches;bestCells=(int[])cells.Clone();bestCuts=cuts;bestGroups=groups.ToList();}
            var empty=Enumerable.Range(0,original.Length).Where(i=>cells[i]==0&&reserved?.Contains(i)!=true).ToArray();
            if(empty.Length==0&&links>0&&neighborMatches==0){done=true;return;}
            if(empty.Length<2||limited)return;
            var expected=ManualIslandFillers.Removals(cells,cuts);
            var shapes=new List<(int[] Cells,int Blocked,int Chain,int Tie)>();
            for(int a=0;a<empty.Length;a++)for(int b=a+1;b<empty.Length;b++){
                int first=empty[a],last=empty[b];if(components[first]!=components[last])continue;
                var line=LabGeometry.Trace(size,first,last);if(line.Length==0)continue;
                Add(new[]{first,last});
                foreach(int middle in empty.Where(i=>i>first&&i<last&&line.Contains(i)&&components[i]==components[first]))Add(new[]{first,middle,last});
            }
            void Add(int[] shape){
                int blocked=cuts.Count(c=>LabGeometry.Trace(size,c).Intersect(shape).Any());
                int chain=groups.Count(g=>LabGeometry.Trace(size,g.Cells.Min(),g.Cells.Max()).Intersect(shape).Any());
                shapes.Add((shape,blocked,chain,random.Next()));
            }
            foreach(var shape in shapes.OrderByDescending(s=>s.Chain).ThenByDescending(s=>s.Blocked).ThenBy(s=>s.Tie)){
                // Re-evaluate against this branch's current board, including earlier fills.
                var neighbors=shape.Cells.SelectMany(i=>ManualIslandFillers.Neighbors(i,size)).Except(shape.Cells).Distinct().ToArray();
                var types=Enumerable.Range(1,maximumTypes).Select(t=>new{Type=t,Matches=neighbors.Count(i=>cells[i]==t),Tie=random.Next()}).OrderBy(t=>t.Matches).ThenBy(t=>t.Tie).ToArray();
                foreach(var candidate in types){
                    int type=candidate.Type;
                    if(limited||done)return;cancellation.ThrowIfCancellationRequested();
                    if(++visited>budget){limited=true;return;}
                    var trial=(int[])cells.Clone();foreach(int cell in shape.Cells)trial[cell]=type;
                    for(int at=0;at<=cuts.Length;at++){
                        var proposed=cuts.ToList();proposed.Insert(at,new BoardCut(shape.Cells.Min(),shape.Cells.Max()));
                        var removed=ManualIslandFillers.Removals(trial,proposed);
                        if(removed==null||!removed[at].SequenceEqual(shape.Cells))continue;
                        if(expected.Where((set,i)=>!set.SequenceEqual(removed[i<at?i:i+1])).Any())continue;
                        groups.Add(new Group(shape.Cells,type,shape.Blocked,candidate.Matches));Search(trial,proposed.ToArray(),groups,links+shape.Blocked,neighborMatches+candidate.Matches);groups.RemoveAt(groups.Count-1);
                        break;
                    }
                }
            }
        }
    }
}
