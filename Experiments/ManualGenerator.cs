using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bomome.Bouquet.Domain;
using Bomome.Bouquet.Generation;

internal sealed record ManualOptions(double? SeedBias,double? ChainOrientationBias=null,double? ChainGroupCountBias=null,int MinimumGroups=4,int MinimumTypes=5,int MaximumTypes=6,bool NoFillers=false,string StopAfter="All",int? ChainStage=null,bool IslandsEnabled=true,bool FinalCellsEnabled=true,bool PocketsEnabled=true,[property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool EmbeddedPivot=false,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] int EmbeddedPivotMaximum=0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool EmptyEmbeddedPivots=false);
internal static class ManualGenerator
{
    sealed record Group(int[] Cells,int[] Span,int Anchor,bool PreferredDiagonal,bool UsedDiagonal,bool IsOpening=false,int RemovedMiddle=-1,int? Pivot=null);
    internal static JsonObject Generate(int seed,int node,GenerationTuning tuning,ManualOptions options,CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if(tuning==null||tuning.BoardSize is <3 or >7)throw new ArgumentException("MG supports square boards from 3×3 to 7×7.");
        if(options==null)throw new ArgumentException("Set MG tuning values.");
        CheckBias(options.SeedBias,"Seed bias");CheckBias(options.ChainOrientationBias,"Chain orientation bias");CheckBias(options.ChainGroupCountBias,"Chain group count bias");
        if(options.MinimumGroups<2||options.MinimumGroups>12)throw new ArgumentException("Minimum groups must be 2–12, including the seed.");
        if(options.MinimumTypes<2||options.MaximumTypes>12||options.MinimumTypes>options.MaximumTypes)throw new ArgumentException("Flower type range must be ordered and between 2 and 12.");
        if(tuning.ConstructionNodes<1||tuning.TimeBudgetMilliseconds<1||tuning.TimeBudgetMilliseconds>60000)throw new ArgumentException("Invalid construction/time budget.");
        string stop=options.StopAfter??"All";
        if(!new[]{"All","Seed","UniqueChain","Chain","Islands","FinalCells"}.Contains(stop))throw new ArgumentException("Unknown MG stop stage.");
        if(options.ChainStage is <0 or >3)throw new ArgumentException("Chain stage must be 0–3.");
        if(options.EmbeddedPivot && options.ChainStage is not (2 or 3))
            throw new ArgumentException("Embedded Lateral Pivot requires chain stage 2A or 2B.");
        if(options.EmbeddedPivot && (options.ChainStage==2 || tuning.BoardSize==3) && options.MinimumTypes<3)
            throw new ArgumentException("An embedded Pivot needs at least three types on 3×3 or in stage 2A.");
        int size=tuning.BoardSize;var watch=Stopwatch.StartNew();var random=new Random(unchecked(seed+node*104729));
        bool seedDiagonal=random.NextDouble()<options.SeedBias.Value;int dx,dy;
        if(seedDiagonal){dx=1;dy=random.Next(2)==0?1:-1;}else if(random.Next(2)==0){dx=1;dy=0;}else{dx=0;dy=1;}
        bool compact=size<5;
        int inset=compact?1:2;
        int coreWidth=size-2*inset;
        int center=size==5?12:(inset+random.Next(coreWidth))*size+inset+random.Next(coreWidth);
        int[] core=Enumerable.Range(inset,coreWidth).SelectMany(y=>Enumerable.Range(inset,coreWidth).Select(x=>y*size+x)).ToArray();
        // A centered 3×3 seed gives its child a center anchor. From there,
        // all other cells are straight or diagonal, so a mandatory elbow is impossible.
        if(options.EmbeddedPivot && size==3){
            if(seedDiagonal){dx=random.Next(2);dy=1-dx;seedDiagonal=false;}
            int edge=random.Next(2)*2;
            center=dx==1?edge*size+1:size+edge;
            core=new[]{center};
        }
        int step=dy*size+dx,first=center-step,last=center+step;
        int typeCount=random.Next(options.MinimumTypes,options.MaximumTypes+1);
        int required=Math.Max(options.MinimumGroups,options.MinimumTypes);
        var sizes=new int[size*size/2+1];var preferred=new bool[size*size/2+1];var preferredAxis=new int[size*size/2+1];
        for(int i=1;i<sizes.Length;i++){sizes[i]=random.NextDouble()<options.ChainGroupCountBias.Value?3:2;preferred[i]=random.NextDouble()<options.ChainOrientationBias.Value;preferredAxis[i]=random.Next(2);}
        var cells=new int[size*size];var seedCells=compact?new[]{first,last}:new[]{center-2*step,center,center+2*step};foreach(int i in seedCells)cells[i]=1;
        var groups=new List<Group>{new(seedCells,Enumerable.Range(0,compact?3:5).Select(i=>seedCells[0]+i*step).ToArray(),-1,seedDiagonal,seedDiagonal)};
        int pivotMaximum=options.EmbeddedPivot?Math.Clamp(options.EmbeddedPivotMaximum,1,5):0;
        int pivotDepth=options.EmbeddedPivot ? new Random(unchecked(seed*397+node)).Next(2,size==3?3:6) : 0;
        List<Group> best=null;int bestBends=0,nodes=0,backtracks=0,rejectedExpandableOpenings=0;bool limited=false;
        if(options.ChainStage==0)best=new List<Group>();else if(options.ChainStage==1)best=groups.ToList();else Search();
        if(best!=null){
            if(stop=="Seed" || options.ChainStage==1)best=best.Take(1).ToList();
            else if(stop=="UniqueChain" || options.ChainStage==2)best=best.Take(typeCount).ToList();
            if(best.Count>0)typeCount=Math.Min(typeCount,best.Count);
        }
        var payload=new JsonObject{["method"]="Manual",["methodRevision"]=compact?"manual-chain-v1-compact":size==7?"manual-chain-v18-core-7x7":"manual-chain-v17-core-6x6",["profile"]="Manual",["effectiveProfile"]="Manual chain",["seed"]=seed,["node"]=node,["size"]=size,["width"]=size,["height"]=size,["core"]=JsonSerializer.SerializeToNode(core),["seedCenter"]=center,
            ["manual"]=JsonSerializer.SerializeToNode(options,BoardStore.Json),["tuning"]=JsonSerializer.SerializeToNode(tuning,BoardStore.Json),["searchNodes"]=nodes,["backtracks"]=backtracks,["rejectedExpandableOpenings"]=rejectedExpandableOpenings,["searchLimited"]=limited,["maximumProven"]=!limited,["maximumScope"]="For the sampled group sizes, orientation preferences and specified fallback policy; not all possible bias draws.",["selectedTypeCount"]=typeCount,["elapsedMilliseconds"]=watch.Elapsed.TotalMilliseconds};
        if(options.ChainStage.HasValue)payload["methodRevision"]=payload["methodRevision"]!.GetValue<string>()+"-stages-v2";
        if(best==null){payload["status"]=limited?"BudgetExceeded":"NoCandidate";payload["diagnostic"]="No chain with a touching opening met the minimum groups and selected flower-type count. Earlier placements were retried; constraints were not relaxed.";return payload;}
        if(options.EmbeddedPivot){
            payload["pivots"]=JsonSerializer.SerializeToNode(best.Where(g=>g.Pivot.HasValue).Select(g=>g.Pivot.Value).ToArray());
            payload["pivotMode"]="lateral";
            payload["methodRevision"]=payload["methodRevision"].GetValue<string>()+"-embedded-pivot-v1";
        }
        var repeatRandom=new Random(unchecked(seed+node*104729+RepeatTypeSeedSalt));
        var finalCells=new int[size*size];var owners=new int[size*size];var frames=new List<object>();
        void Frame(string phase,string label,int group,int? from=null,int? to=null,int[] inserted=null,int? anchor=null,bool? preferredDiagonal=null,bool? usedDiagonal=null){frames.Add(new{cells=(int[])finalCells.Clone(),owners=(int[])owners.Clone(),phase,label,group,parent=group-1,from,to,inserted=inserted??Array.Empty<int>(),anchor,preferredDiagonal,usedDiagonal});}
        Frame("empty","Empty board",0);
        if(best.Count>0 && compact){
            foreach(int i in seedCells){finalCells[i]=1;owners[i]=1;}
            Frame("seed","Place a gapped two-flower seed: A_A",0,inserted:seedCells);
        }else if(best.Count>0){
        foreach(int i in new[]{first,center,last}){finalCells[i]=1;owners[i]=1;}
        Frame("seed","Place centered three-flower seed",0,inserted:new[]{first,center,last});
        finalCells[first]=0;owners[first]=0;finalCells[first-step]=1;owners[first-step]=1;Frame("push","Push first end outward",0,first,first-step);
        finalCells[last]=0;owners[last]=0;finalCells[last+step]=1;owners[last+step]=1;Frame("push","Push second end outward: A_A_A",0,last,last+step);
        }
        for(int i=1;i<best.Count;i++){
            var group=best[i];int parentType=finalCells[best[i-1].Cells[0]];
            int type=i<typeCount?i+1:PickRepeatedType(finalCells,group.Cells,typeCount,parentType,repeatRandom);foreach(int cell in group.Cells){finalCells[cell]=type;owners[cell]=i+1;}
            if(group.RemovedMiddle>=0){
                finalCells[group.RemovedMiddle]=type;owners[group.RemovedMiddle]=i+1;
                Frame("terminal-triple",$"Place terminal triple · type {type}",i,inserted:group.Cells.Append(group.RemovedMiddle).OrderBy(c=>c).ToArray(),anchor:group.Anchor);
                finalCells[group.RemovedMiddle]=0;owners[group.RemovedMiddle]=0;
            }
            string direction=group.UsedDiagonal?"diagonal":"straight",fallback=group.UsedDiagonal!=group.PreferredDiagonal?" · orientation fallback":"";
            Frame(group.Pivot.HasValue?"pivot":group.IsOpening?"opening":group.RemovedMiddle>=0?"middle-gap":"insert",$"{(group.IsOpening?"Opening":"Group")} {i+1} · type {type} · {group.Cells.Length} flowers · {direction}{fallback}",i,inserted:group.Cells,anchor:group.Anchor,preferredDiagonal:group.PreferredDiagonal,usedDiagonal:group.UsedDiagonal);
        }
        var reserved=options.EmptyEmbeddedPivots
            ? best.Where(g=>g.Pivot.HasValue).Select(g=>g.Pivot.Value).ToHashSet()
            : null;
        var cuts=best.AsEnumerable().Reverse().Select(g=>new BoardCut(g.Cells.Min(),g.Cells.Max(),g.Pivot)).ToArray();
        if(stop is "Seed" or "UniqueChain" or "Chain" || options.NoFillers)return FinishStage(stop=="All"?"Chain":stop);
        var fillers=options.IslandsEnabled?ManualIslandFillers.Fill(finalCells,cuts,seed,node,cancellation,reserved):new ManualIslandFillers.Result(finalCells,cuts,new List<ManualIslandFillers.Pair>(),Enumerable.Range(0,finalCells.Length).Where(i=>finalCells[i]==0).ToArray());
        for(int i=0;i<fillers.Pairs.Count;i++){
            var pair=fillers.Pairs[i];int owner=best.Count+i+1;
            finalCells[pair.Island]=pair.Type;owners[pair.Island]=owner;
            Frame("island",$"Fill isolated cell · type {pair.Type}",owner-1,inserted:new[]{pair.Island});
            finalCells[pair.Counterpart]=pair.Type;owners[pair.Counterpart]=owner;
            Frame("island-counterpart",$"Place island counterpart · type {pair.Type}",owner-1,inserted:new[]{pair.Counterpart});
        }
        cuts=fillers.Solution;
        if(stop=="Islands")return FinishStage(stop);
        var finalPair=options.FinalCellsEnabled?ManualFinalPair.Fill(finalCells,cuts,seed,node,cancellation,options.MaximumTypes,reserved):new ManualFinalPair.Result(false,"Disabled",finalCells,cuts,0,Array.Empty<int>(),0);
        if(finalPair.Applied){
            foreach(int cell in finalPair.Pair){finalCells[cell]=finalPair.Type;owners[cell]=best.Count+fillers.Pairs.Count+1;}
            cuts=finalPair.Solution;
            Frame("final-pair",$"Fill last aligned cells · type {finalPair.Type}",best.Count+fillers.Pairs.Count,inserted:finalPair.Pair);
        }
        if(stop=="FinalCells")return FinishStage(stop);
        var pockets=options.PocketsEnabled?ManualPocketFillers.Fill(finalCells,cuts,options.MaximumTypes,seed,node,cancellation,reserved):new ManualPocketFillers.Result(finalCells,cuts,new List<ManualPocketFillers.Group>(),0,false,Enumerable.Range(0,finalCells.Length).Where(i=>finalCells[i]==0).ToArray());
        for(int i=0;i<pockets.Groups.Count;i++){
            var group=pockets.Groups[i];int owner=best.Count+fillers.Pairs.Count+(finalPair.Applied?1:0)+i+1;
            foreach(int cell in group.Cells){finalCells[cell]=group.Type;owners[cell]=owner;}
            Frame("pocket-fill",$"Fill remaining pocket · type {group.Type} · {group.Cells.Length} flowers · {group.BlockedCuts} dependencies",owner-1,inserted:group.Cells);
        }
        cuts=pockets.Solution;
        // Pocket placements can create a final singleton/aligned gap after the
        // earlier final-cell pass has already run. Retry only that enabled pass.
        if(options.ChainStage.HasValue&&options.FinalCellsEnabled){
            var cleanup=ManualFinalPair.Fill(finalCells,cuts,seed,node,cancellation,options.MaximumTypes,reserved);
            if(cleanup.Applied){
                finalCells=cleanup.Cells;cuts=cleanup.Solution;
                foreach(int cell in cleanup.Pair)owners[cell]=best.Count+fillers.Pairs.Count+pockets.Groups.Count+2;
                Frame("final-pair","Final-cell cleanup after pocket fill",best.Count+pockets.Groups.Count,inserted:cleanup.Pair);
            }
            payload["finalCellCleanup"]=JsonSerializer.SerializeToNode(new{cleanup.Applied,cleanup.Reason,cleanup.Pair},BoardStore.Json);
        }
        payload["pocketFillers"]=JsonSerializer.SerializeToNode(new{version="pockets-v1",pockets.Groups,pockets.SearchNodes,pockets.SearchLimited,pockets.Unfilled},BoardStore.Json);
        payload["finalPair"]=JsonSerializer.SerializeToNode(new{finalPair.Applied,finalPair.Reason,finalPair.Type,finalPair.Pair,finalPair.CheckedStates,finalPair.Fallback,finalPair.ShortcutSafe,finalPair.Mode},BoardStore.Json);
        payload["islandFillers"]=JsonSerializer.SerializeToNode(new{version="islands-v1",pairs=fillers.Pairs.Select(p=>p with{CutIndex=Array.FindIndex(cuts,c=>c.Start==p.Island&&c.End==p.Counterpart)}),unfilled=fillers.Unfilled,interpretation="Existing cut removal sets preserved; not a proof that alternative player cuts are absent."},BoardStore.Json);
        if(!finalCells.Any(t=>t>0)){payload["status"]="NoCandidate";payload["diagnostic"]="Selected stages produced no flowers. Island/final-cell fillers need suitable existing gaps; enable seed, chains or pocket fillers.";return payload;}
        int finalTypeCount=finalCells.Max();
        payload["finalTypeCount"]=finalCells.Where(t=>t>0).Distinct().Count();
        var definition=new BoardDefinition("manual",1,size,Enumerable.Range(1,finalTypeCount).Select(i=>"flower."+i).ToArray(),finalCells,cuts);
        if(options.EmbeddedPivot){
            if(!EmbeddedPivotValid(finalCells,cuts))return RejectPivot();
        }else if(!definition.HasValidCertificate())throw new InvalidOperationException("MG chain lost its reverse clearing certificate.");
        payload["middleGapConversions"]=best.Count(g=>g.RemovedMiddle>=0);
        payload["openingGroupIndex"]=best.Count-1;
        payload["status"]="Succeeded";payload["stage"]="chain";payload["groupCount"]=best.Count;payload["cells"]=JsonSerializer.SerializeToNode(finalCells);payload["solution"]=JsonSerializer.SerializeToNode(cuts,BoardStore.Json);payload["certified"]=true;
        payload["diagnostic"]="Longest completed chain found within the work budget. Gapped groups end with one touching opening that blocks the previous group. Island pairs preserve the existing cut removal sets.";
        payload["generationHistory"]=JsonSerializer.SerializeToNode(new{version="manual-chain-history-v2",kind="actual-manual-construction",scope="Accepted seed and chain placements. Types first use the palette in order, then use randomized minimum-neighbor repetition. Island fillers and their counterparts follow the chain. Failed branches are not timeline steps.",frames},BoardStore.Json);
        payload["analysis"]=JsonSerializer.SerializeToNode(LabGeometry.Analyze(finalCells,size,cuts),BoardStore.Json);return payload;

        JsonObject FinishStage(string stage){
            int maximum=finalCells.Max();
            var definition=new BoardDefinition("manual-staged",1,size,Enumerable.Range(1,maximum).Select(i=>"flower."+i).ToArray(),finalCells,cuts);
            if(options.EmbeddedPivot){
                if(!EmbeddedPivotValid(finalCells,cuts))return RejectPivot();
            }else if(!definition.HasValidCertificate())throw new InvalidOperationException("Staged MG certificate invalid.");
            payload["status"]="Succeeded";payload["stage"]=stage;payload["groupCount"]=best.Count;
            payload["cells"]=JsonSerializer.SerializeToNode(finalCells);payload["solution"]=JsonSerializer.SerializeToNode(cuts,BoardStore.Json);payload["certified"]=true;
            payload["finalTypeCount"]=finalCells.Where(t=>t>0).Distinct().Count();
            payload["diagnostic"]="Stopped after "+stage+"; later passes skipped. Seed and unique-chain previews need not have a terminal opening.";
            payload["generationHistory"]=JsonSerializer.SerializeToNode(new{version="manual-staged-v1",kind="actual-manual-construction",frames},BoardStore.Json);
            payload["analysis"]=JsonSerializer.SerializeToNode(LabGeometry.Analyze(finalCells,size,cuts),BoardStore.Json);return payload;
        }
        JsonObject RejectPivot(){
            payload["status"]="NoCandidate";
            payload["diagnostic"]="This seed did not keep the Pivot blocked and essential after filling. Try another seed.";
            return payload;
        }
        bool EmbeddedPivotValid(int[] board, BoardCut[] solution){
            if(ManualIslandFillers.Removals(board,solution)==null)return false;
            var bends=solution.Where(c=>c.Pivot.HasValue).ToArray();
            if(bends.Length==0)return false;
            var pivots=bends.Select(c=>c.Pivot.Value).ToArray();
            foreach(var bend in bends){
                if(options.EmptyEmbeddedPivots&&board[bend.Pivot.Value]!=0)return false;
                if(!LabGeometry.Trace(size,bend).Any(i=>board[i]!=0&&board[i]!=board[bend.Start]))return false;
                if(!ManualPivotProof.IsProvenDead(board,size,pivots.Where(p=>p!=bend.Pivot.Value).ToArray(),cancellation))return false;
            }
            return true;
        }
        void Search(bool allowBend=true){
            cancellation.ThrowIfCancellationRequested();
            int bends=options.EmbeddedPivot?groups.Count(g=>g.Pivot.HasValue):0;
            if(options.ChainStage==2&&groups.Count>=typeCount){
                if(!options.EmbeddedPivot)best=groups.ToList();
                else if(!groups[^1].Pivot.HasValue)KeepCandidate(bends);
                return;
            }
            if(++nodes>tuning.ConstructionNodes||watch.ElapsedMilliseconds>=tuning.TimeBudgetMilliseconds){limited=true;return;}
            int depth=groups.Count;
            if(depth>=sizes.Length)return;
            bool canBend=options.EmbeddedPivot&&bends<pivotMaximum&&depth>=pivotDepth&&(bends>0||depth<=5);
            if(canBend&&allowBend){
                TryBend();
                if(SearchDone())return;
            }
            // Only complete chains with a touching end group are eligible.
            var openings=Choices(true,out bool openingUsed);
            if(openings.Count>0){
                var opening=openings[0];
                groups.Add(new Group(opening.Cells,opening.Span,opening.Anchor,preferred[depth],Direction(opening.Cells,size)>=2,true));
                Keep();groups.RemoveAt(groups.Count-1);
            }
            // A compact board may need a touching pair before relocation supplies the bend's gap.
            if(compact&&options.EmbeddedPivot&&bends<pivotMaximum&&depth+1>=pivotDepth&&(bends>0||depth<5)){
                var pairs=ManualChainPlacements.Find(cells,size,groups[^1].Cells,2,false,cancellation,true);
                foreach(var pair in pairs.Where(p=>!UsesReservedPivot(p.Cells))){
                    int type=depth%typeCount+1;
                    foreach(int cell in pair.Cells)cells[cell]=type;
                    groups.Add(new Group(pair.Cells,pair.Span,pair.Anchor,preferred[depth],false));
                    TryBend();
                    groups.RemoveAt(groups.Count-1);
                    foreach(int cell in pair.Cells)cells[cell]=0;
                    if(SearchDone())return;
                }
            }
            // A blocked triple may become a gapped pair by removing its non-anchor middle.
            foreach(var opening in openings.Where(p=>p.Cells.Length==3)){
                int middle=opening.Cells.OrderBy(i=>i).ElementAt(1);
                if(middle==opening.Anchor)continue;
                var ends=opening.Cells.Where(i=>i!=middle).ToArray();int type=depth%typeCount+1;
                foreach(int cell in ends)cells[cell]=type;
                groups.Add(new Group(ends,opening.Span,opening.Anchor,preferred[depth],Direction(opening.Cells,size)>=2,false,middle));
                Search();groups.RemoveAt(groups.Count-1);foreach(int cell in ends)cells[cell]=0;backtracks++;
                if(SearchDone())return;
            }
            // Middle removal permits two-flower groups even when a triple was sampled.
            int room=cells.Count(v=>v==0),upper=depth;
            for(int i=depth;i<sizes.Length&&room>=2;i++){room-=2;upper++;}
            if(best!=null&&(!options.EmbeddedPivot||bestBends==pivotMaximum)&&upper<=best.Count)return;
            var choices=Choices(false,out bool used);
            // Choices are shuffled within each orientation tier, preferred first.
            foreach(var placement in choices){
                int type=depth%typeCount+1;foreach(int i in placement.Cells)cells[i]=type;
                groups.Add(new Group(placement.Cells,placement.Span,placement.Anchor,preferred[depth],Direction(placement.Cells,size)>=2));
                Search();groups.RemoveAt(groups.Count-1);foreach(int i in placement.Cells)cells[i]=0;backtracks++;
                if(SearchDone())return;
            }
        }
        List<ManualChainPlacements.Placement> Choices(bool opening,out bool used){
            int depth=groups.Count;used=preferred[depth];
            var candidates=FindFor(used);var alternate=FindFor(!used);
            List<ManualChainPlacements.Placement> FindFor(bool direction,int? count=null){
                var found=ManualChainPlacements.Find(cells,size,groups[^1].Cells,count??sizes[depth],direction,cancellation,opening,groups[^1].Pivot.HasValue?groups[^1].Span:null);
                if(options.EmptyEmbeddedPivots)found.RemoveAll(p=>UsesReservedPivot(p.Cells));
                if(opening&&!groups[^1].Pivot.HasValue)found.RemoveAll(p=>{bool expandable=ManualChainPlacements.CanExpandOpening(cells,size,groups[^1].Cells,p);if(expandable)rejectedExpandableOpenings++;return expandable;});
                return found;
            }
            if(compact && sizes[depth]==3 && candidates.Count==0 && alternate.Count==0){
                candidates=FindFor(used,2);
                alternate=FindFor(!used,2);
            }
            var ordered=new List<ManualChainPlacements.Placement>();
            foreach(bool direction in new[]{used,!used}){
                var source=direction==used?candidates:alternate;int wanted=(direction?2:0)+preferredAxis[depth];
                foreach(bool preferredAxisFirst in new[]{true,false}){
                    var tier=source.Where(p=>(Direction(p.Cells,size)==wanted)==preferredAxisFirst).ToList();
                    for(int i=tier.Count-1;i>0;i--){int j=random.Next(i+1);(tier[i],tier[j])=(tier[j],tier[i]);}
                    ordered.AddRange(tier);
                }
            }
            return ordered;
        }
        void TryBend(){
            var group=groups[^1];
            if(group.Cells.Length!=2||group.Anchor<0||group.UsedDiagonal||group.Pivot.HasValue)return;
            if(options.ChainStage==2&&groups.Count>=typeCount)return;
            int anchor=group.Anchor,free=group.Cells.Single(i=>i!=anchor),type=cells[free];
            if(groups.Any(g=>g.Pivot==free))return;
            bool horizontal=anchor/size==free/size;
            foreach(int direction in new[]{-1,1}){
                for(int distance=1;distance<size;distance++){
                    int x=free%size+(horizontal?0:direction*distance);
                    int y=free/size+(horizontal?direction*distance:0);
                    if(x<0||x>=size||y<0||y>=size)break;
                    int to=y*size+x;
                    if(cells[to]!=0)break;
                    if(UsesReservedPivot(new[]{to}))continue;
                    if(LabGeometry.Trace(size,anchor,to).Length>0)continue;
                    var bent=new BoardCut(anchor,to,free);
                    var span=LabGeometry.Trace(size,bent);
                    cells[free]=0;cells[to]=type;
                    groups[^1]=group with{Cells=new[]{anchor,to},Span=span,Pivot=free,RemovedMiddle=-1};
                    Search(false);
                    groups[^1]=group;cells[to]=0;cells[free]=type;
                    if(SearchDone())return;
                }
            }
        }
        bool UsesReservedPivot(int[] targets)=>options.EmptyEmbeddedPivots&&groups.Any(g=>g.Pivot.HasValue&&targets.Contains(g.Pivot.Value));
        bool SearchDone()=>limited||options.ChainStage==2&&best!=null&&(!options.EmbeddedPivot||bestBends==pivotMaximum);
        void Keep(){
            if(groups[^1].IsOpening&&groups.Count>=required)
                KeepCandidate(options.EmbeddedPivot?groups.Count(g=>g.Pivot.HasValue):0);
        }
        void KeepCandidate(int bends){
            if(options.EmbeddedPivot&&bends==0)return;
            if(best==null||bends>bestBends||(bends==bestBends&&groups.Count>best.Count)){
                best=groups.ToList();
                bestBends=bends;
            }
        }
    }
    const int RepeatTypeSeedSalt=18941;
    static int PickRepeatedType(int[] cells,int[] group,int typeCount,int parentType,Random random)
    {
        int size=(int)Math.Sqrt(cells.Length);var seen=new bool[cells.Length];var counts=new int[typeCount+1];
        foreach(int cell in group)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
            if(dx==0&&dy==0)continue;
            int x=cell%size+dx,y=cell/size+dy;if(x<0||x>=size||y<0||y>=size)continue;
            int neighbor=y*size+x;if(seen[neighbor])continue;seen[neighbor]=true;
            int type=cells[neighbor];if(type>0)counts[type]++;
        }
        // Parent type cannot block its own cut. Among other types, minimize
        // existing same-type adjacent flowers, then break ties with the seeded RNG.
        var eligible=Enumerable.Range(1,typeCount).Where(t=>t!=parentType).ToArray();
        int minimum=eligible.Min(t=>counts[t]);var tied=eligible.Where(t=>counts[t]==minimum).ToArray();
        return tied[random.Next(tied.Length)];
    }
    static int Direction(int[] group,int size){int a=group.Min(),b=group.Max(),dx=b%size-a%size,dy=b/size-a/size;return dy==0?0:dx==0?1:dx*dy>0?2:3;}
    static void CheckBias(double? value,string name){if(value==null||!double.IsFinite(value.Value)||value<0||value>1)throw new ArgumentException($"Set {name} from 0 to 1.");}
}
