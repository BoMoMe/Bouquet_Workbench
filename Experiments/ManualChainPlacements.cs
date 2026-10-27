// Pure geometry for the next MG group; selection/bias and chain search are owned by MG.
internal static class ManualChainPlacements
{
    internal sealed record Placement(int[] Cells,int[] Span,int Anchor);
    internal static bool CanExpandOpening(int[] cells,int size,int[] previous,Placement opening)
    {
        var group=opening.Cells;int a=group.Min(),b=group.Max();
        int dx=Math.Sign(b%size-a%size),dy=Math.Sign(b/size-a/size);
        var parentSpan=LabGeometry.Trace(size,previous.Min(),previous.Max()).ToHashSet();
        foreach(var endpoint in new[]{(Cell:a,Sign:-1),(Cell:b,Sign:1)}){
            for(int distance=1;distance<size;distance++){
                int x=endpoint.Cell%size+endpoint.Sign*dx*distance,y=endpoint.Cell/size+endpoint.Sign*dy*distance;
                if(x<0||x>=size||y<0||y>=size)break;
                int to=y*size+x;if(cells[to]!=0||group.Contains(to))break;
                var expanded=group.Where(i=>i!=endpoint.Cell).Append(to).OrderBy(i=>i).ToArray();
                if(expanded.Count(parentSpan.Contains)!=1)continue;
                var span=LabGeometry.Trace(size,expanded[0],expanded[^1]);
                if(span.Length>expanded.Length&&span.All(i=>cells[i]==0))return true;
            }
        }
        return false;
    }
    internal static List<Placement> Find(int[] cells,int size,int[] previous,int count,bool diagonal,CancellationToken cancellation,bool opening=false)
    {
        var result=new List<Placement>();
        var parentSpan=LabGeometry.Trace(size,previous.Min(),previous.Max()).ToHashSet();
        for(int a=0;a<cells.Length;a++){
            cancellation.ThrowIfCancellationRequested();if(cells[a]!=0)continue;
            for(int b=a+1;b<cells.Length;b++){
                if(cells[b]!=0)continue;
                int dx=b%size-a%size,dy=b/size-a/size;
                if((dx!=0&&dy!=0)!=diagonal)continue;
                var span=LabGeometry.Trace(size,a,b);
                // Normal groups have a gap; the final opening is a touching run.
                // Both need a clear new line so earlier flowers cannot block them.
                if((opening?span.Length!=count:span.Length<=count) || span.Any(i=>cells[i]!=0))continue;
                if(count==2)Add(new[]{a,b},span);
                else for(int middle=1;middle<span.Length-1;middle++)Add(new[]{a,span[middle],b},span);
            }
        }
        return result;
        void Add(int[] group,int[] span){
            var anchors=group.Where(parentSpan.Contains).ToArray();
            if(anchors.Length==1)result.Add(new Placement(group,span,anchors[0]));
        }
    }
}
