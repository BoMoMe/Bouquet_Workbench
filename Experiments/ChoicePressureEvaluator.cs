using Bomome.Bouquet.Generation.Construction;

// Board evaluation is separate from construction and from UI. All labels come from
// ordinary cuts; an exhausted exact search is unknown, never counted as a losing move.
internal sealed class ChoicePressureEvaluator
{
    internal const string Version="choice-pressure-v1";
    readonly int limit,stateLimit,policyTrials;
    readonly CancellationToken token;
    internal ChoicePressureEvaluator(int limit,int stateLimit,int policyTrials,CancellationToken token)
    {this.limit=limit;this.stateLimit=stateLimit;this.policyTrials=policyTrials;this.token=token;}
    internal sealed record StatePressure(int Step,int Remaining,int Legal,int Winning,int DelayedLosing,int ImmediateSingleton,int WholeType,int ConflictingPairs);
    internal sealed record Pressure(string Version,double Score,int DecisionStates,int DelayedLosingCuts,int ConflictingPairs,int GreedyClears,int PolicyTrials,
        double InitialPurgeFraction,double CleanupOnsetFraction,int SampledStates,StatePressure[] States,string Interpretation);

    internal Pressure Evaluate(BouquetLevel board)
    {
        var cells=board.Cells;var search=new ExperimentBoardSearch(cells,limit,token);
        var types=cells.Select((v,i)=>(v,i)).Where(p=>p.v>0).GroupBy(p=>p.v).Select(g=>g.Aggregate(0u,(m,p)=>m|(1u<<p.i))).ToArray();
        var states=new List<StatePressure>();uint state=search.Initial;int flowers=ExperimentBoardSearch.Count(state);
        double onset=1;bool foundOnset=false;
        for(int step=0;step<board.Solution.Count;step++){
            token.ThrowIfCancellationRequested();
            uint cascade=PurgeClosure(state,search,types);
            if(!foundOnset && cascade==0){onset=(double)step/board.Solution.Count;foundOnset=true;}
            // Decisions in the early/middle game, not the inevitable last cleanup.
            if(step<stateLimit && ExperimentBoardSearch.Count(state)>Math.Max(4,flowers/4)) {
                var moves=search.Moves(state);int wins=0,delayed=0,singletons=0,whole=0,conflicts=0;
                foreach(var move in moves){
                    uint child=state&~move.Mask;
                    if(types.Any(t=>(t&state)==move.Mask))whole++;
                    if(search.HasSingleton(child)){singletons++;continue;}
                    if(search.Solve(child))wins++;
                    // A wrong choice must survive an immediate singleton/dead-board check.
                    // Require at least one additional move which also avoids a singleton.
                    else if(search.Moves(child).Any(m=>!search.HasSingleton(child&~m.Mask)))delayed++;
                }
                for(int a=0;a<moves.Count;a++)for(int b=a+1;b<moves.Count;b++)
                    if((moves[a].Mask & moves[b].Mask)!=0 && !types.Any(t=>(t&state)==moves[a].Mask || (t&state)==moves[b].Mask))conflicts++;
                states.Add(new StatePressure(step,ExperimentBoardSearch.Count(state),moves.Count,wins,delayed,singletons,whole,conflicts));
            }
            var cut=board.Solution[step];uint mask=0;
            foreach(int i in BouquetDrag.Path(cut.Start,cut.End))if(cells[i]==cells[cut.Start])mask|=1u<<i;
            state&=~mask;
        }
        int greedy=GreedyTrials(search,types);
        double purge=(double)(flowers-ExperimentBoardSearch.Count(PurgeClosure(search.Initial,search,types)))/flowers;
        int decisions=states.Count(s=>s.Winning>0 && s.DelayedLosing>0),delayedTotal=states.Sum(s=>s.DelayedLosing),competing=states.Sum(s=>s.ConflictingPairs);
        // Bounded, documented research heuristic, not a human difficulty rating.
        // Repeated meaningful decisions lead; cleanup delay and greedy resistance follow.
        double score=100*decisions+15*Math.Log2(1+delayedTotal)+5*Math.Log2(1+competing)
            +60*(1-(double)greedy/policyTrials)+40*Math.Min(.75,onset)-120*purge;
        return new Pressure(Version,score,decisions,delayedTotal,competing,greedy,policyTrials,purge,onset,states.Count,states.ToArray(),
            "Measured on stored-certificate prefixes. Delayed losing = exact losing outcome with a further non-singleton move. Fixed greedy trials are diagnostic, not human difficulty or fun.");
    }
    uint PurgeClosure(uint state,ExperimentBoardSearch search,uint[] types)
    {
        for(int step=0;step<25;step++){
            var choice=search.Moves(state).Where(m=>types.Any(t=>(t&state)==m.Mask)).OrderBy(m=>ExperimentBoardSearch.Count(m.Mask)).ThenBy(m=>m.Mask).ToArray();
            if(choice.Length==0)return state;state&=~choice[0].Mask;
        }
        return state;
    }
    int GreedyTrials(ExperimentBoardSearch search,uint[] types)
    {
        int successes=0;
        for(int trial=0;trial<policyTrials;trial++){
            token.ThrowIfCancellationRequested();uint state=search.Initial;var random=new Random(trial*7919+13);
            for(int step=0;state!=0 && step<25;step++){
                var moves=search.Moves(state).Where(m=>!search.HasSingleton(state&~m.Mask)).ToArray();if(moves.Length==0)break;
                int count=moves.Min(m=>types.Where(t=>(t&m.Mask)!=0).Select(t=>ExperimentBoardSearch.Count(t&state)).Single());
                moves=moves.Where(m=>types.Any(t=>(t&m.Mask)!=0 && ExperimentBoardSearch.Count(t&state)==count)).ToArray();
                int largest=moves.Max(m=>ExperimentBoardSearch.Count(m.Mask));moves=moves.Where(m=>ExperimentBoardSearch.Count(m.Mask)==largest).ToArray();
                state&=~moves[random.Next(moves.Length)].Mask;
            }
            if(state==0)successes++;
        }
        return successes;
    }
}
