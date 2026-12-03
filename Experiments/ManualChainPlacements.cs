using System.Collections.Concurrent;
using System.Numerics;

// Immutable geometry caches only. Candidate enumeration order matches the original
// a -> b -> middle loops so selection, RNG consumption and node limits stay intact.
internal static class ManualChainPlacements
{
    internal sealed record Placement(int[] Cells,int[] Span,int Anchor);
    sealed record Template(int[] Cells,int[] Span,ulong CellsMask,ulong SpanMask);
    sealed class Geometry
    {
        internal readonly int[][] Lines;
        internal readonly ulong[] Masks;
        readonly int size,length;
        readonly ConcurrentDictionary<(int Count,bool Diagonal,bool Opening),Template[]> templates=new();
        internal Geometry(int size){
            this.size=size;length=size*size;Lines=new int[length*length][];Masks=new ulong[Lines.Length];
            for(int a=0;a<length;a++)for(int b=0;b<length;b++){
                var line=LabGeometry.Trace(size,a,b);Lines[a*length+b]=line;Masks[a*length+b]=Mask(line);
            }
        }
        internal int[] Line(int a,int b)=>Lines[a*length+b];
        internal ulong LineMask(int a,int b)=>Masks[a*length+b];
        internal Template[] Templates(int count,bool diagonal,bool opening)=>templates.GetOrAdd((count,diagonal,opening),key=>{
            var result=new List<Template>();
            for(int a=0;a<length;a++)for(int b=a+1;b<length;b++){
                int dx=b%size-a%size,dy=b/size-a/size;
                if((dx!=0&&dy!=0)!=key.Diagonal)continue;
                var span=Line(a,b);
                if(key.Opening?span.Length!=key.Count:span.Length<=key.Count)continue;
                if(key.Count==2)Add(new[]{a,b});
                else for(int middle=1;middle<span.Length-1;middle++)Add(new[]{a,span[middle],b});
                void Add(int[] cells)=>result.Add(new Template(cells,span,Mask(cells),LineMask(a,b)));
            }
            return result.ToArray();
        });
    }
    static readonly ConcurrentDictionary<int,Geometry> geometry=new();
    static Geometry For(int size)=>geometry.GetOrAdd(size,s=>new Geometry(s));
    static ulong Mask(int[] cells){ulong mask=0;foreach(int cell in cells)mask|=1UL<<cell;return mask;}
    static ulong Occupied(int[] cells){ulong mask=0;for(int i=0;i<cells.Length;i++)if(cells[i]!=0)mask|=1UL<<i;return mask;}

    internal static bool CanExpandOpening(int[] cells,int size,int[] previous,Placement opening)
    {
        var cache=For(size);var group=opening.Cells;int a=group[0],b=group[^1];
        int dx=Math.Sign(b%size-a%size),dy=Math.Sign(b/size-a/size);
        ulong parentSpan=cache.LineMask(previous.Min(),previous.Max()),occupied=Occupied(cells),groupMask=Mask(group);
        foreach(var endpoint in new[]{(Cell:a,Sign:-1),(Cell:b,Sign:1)}){
            for(int distance=1;distance<size;distance++){
                int x=endpoint.Cell%size+endpoint.Sign*dx*distance,y=endpoint.Cell/size+endpoint.Sign*dy*distance;
                if(x<0||x>=size||y<0||y>=size)break;
                int to=y*size+x;ulong bit=1UL<<to;if(((occupied|groupMask)&bit)!=0)break;
                ulong expanded=(groupMask&~(1UL<<endpoint.Cell))|bit;
                if(BitOperations.PopCount(expanded&parentSpan)!=1)continue;
                int first=BitOperations.TrailingZeroCount(expanded),last=63-BitOperations.LeadingZeroCount(expanded);
                if(cache.Line(first,last).Length>group.Length&&(cache.LineMask(first,last)&occupied)==0)return true;
            }
        }
        return false;
    }
    internal static List<Placement> Find(int[] cells,int size,int[] previous,int count,bool diagonal,CancellationToken cancellation,bool opening=false,int[] parentPath=null)
    {
        var result=new List<Placement>();var cache=For(size);
        ulong parentSpan=parentPath==null?cache.LineMask(previous.Min(),previous.Max()):Mask(parentPath),occupied=Occupied(cells);
        foreach(var candidate in cache.Templates(count,diagonal,opening)){
            cancellation.ThrowIfCancellationRequested();
            if((candidate.SpanMask&occupied)!=0)continue;
            ulong anchors=candidate.CellsMask&parentSpan;
            if(BitOperations.PopCount(anchors)==1)result.Add(new Placement(candidate.Cells,candidate.Span,BitOperations.TrailingZeroCount(anchors)));
        }
        return result;
    }
}
