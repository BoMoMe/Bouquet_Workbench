"""Search bots that solve from visible cells, without stored solution access."""
import heapq, time
from functools import lru_cache
from bot_rules import Rules

VERSION='solving-bots-v1'
POLICIES=('largest_first_dfs','constraint_first_dfs','best_first')

class SearchBot:
    def __init__(self,cells,size):
        self.rules=Rules(cells,size)
        self.type_lines={t:[(span & kind,a,b) for (a,b),(span,kind,kind_type) in self.rules.lines.items() if kind_type==t] for t in self.rules.types}
        self.cover=lru_cache(maxsize=100000)(self._cover)

    def _cover(self,mask,t):
        # Necessary condition: this type alone must be partitionable into legal
        # straight cuts even after ignoring every other type's blockers.
        if not mask:return True
        if mask.bit_count()==1:return False
        options=set()
        for span,a,b in self.type_lines[t]:
            if mask>>a&1 and mask>>b&1:options.add(span&mask)
        # Preserve cut order: an earlier same-type cut may remove a flower
        # lying inside a later span. Do not force any particular flower first.
        return any(self.cover(mask^removed,t) for removed in sorted(options,key=int.bit_count,reverse=True))

    def feasible(self,state):
        return all(self.cover(state & mask,t) for t,mask in self.rules.types.items())

    def solve(self,policy,node_limit=1000000,seconds=30):
        start=time.perf_counter();deadline=start+seconds
        rules=self.rules;expanded=backtracks=pruned=0;peak=0
        dead=set();parents={rules.initial:None};solution=None
        def ordered(state):
            nonlocal pruned
            moves=rules.moves(state)
            # Removing every remaining flower of a type is provably safe under
            # static remove-only rules. Take it now rather than branch its order.
            purges=[m for m in moves if m[2]==state & rules.types[m[3]]]
            if purges:return [max(purges,key=lambda m:m[2].bit_count())]
            valid=[]
            for m in moves:
                after=state^m[2]
                if self.feasible(after):valid.append(m)
                else:pruned+=1
            if policy=='constraint_first_dfs':
                valid.sort(key=lambda m:((state & rules.types[m[3]]).bit_count(),-len(rules.moves(state^m[2])),-m[2].bit_count(),m[0],m[1]))
            else:valid.sort(key=lambda m:(-m[2].bit_count(),-len(rules.moves(state^m[2])),m[0],m[1]))
            return valid
        def check():
            if expanded>=node_limit:raise Limit('NodeBudget')
            if time.perf_counter()>deadline:raise Limit('TimeBudget')
        def dfs(state,path):
            nonlocal expanded,backtracks,peak,solution
            if not state:solution=list(path);return True
            if state in dead:return False
            check();expanded+=1;peak=max(peak,len(dead)+len(path))
            for m in ordered(state):
                if dfs(state^m[2],path+[m]):return True
                backtracks+=1
            dead.add(state);return False
        status='Exhausted';reason=None
        try:
            if policy!='best_first':
                if dfs(rules.initial,[]):status='Solved'
            else:
                queue=[(rules.initial.bit_count(),0,rules.initial)];serial=0
                while queue:
                    peak=max(peak,len(queue)+len(parents));_,_,state=heapq.heappop(queue)
                    if not state:
                        solution=[];cursor=state
                        while parents[cursor] is not None:
                            cursor,m=parents[cursor];solution.append(m)
                        solution.reverse();status='Solved';break
                    check();expanded+=1
                    for m in ordered(state):
                        child=state^m[2]
                        if child in parents:continue
                        parents[child]=(state,m);serial+=1
                        heapq.heappush(queue,(child.bit_count(),serial,child))
        except Limit as ex:status='BudgetExceeded';reason=str(ex)
        trace=[];state=rules.initial
        for m in solution or []:
            trace.append({'start':m[0],'end':m[1],'removed':m[2].bit_count(),'choices':len(rules.moves(state))});state^=m[2]
        if status=='Solved' and (state or not rules.verify(trace)):raise AssertionError('Invalid solved trace')
        return {'status':status,'reason':reason,'cleared':status=='Solved','expanded':expanded,
                'backtracks':backtracks,'prunedMoves':pruned,'peakTrackedStates':peak,
                'elapsedMilliseconds':round((time.perf_counter()-start)*1000,3),
                'cuts':len(trace) if solution is not None else None,'trace':trace,
                'nodeLimit':node_limit,'timeLimitSeconds':seconds}

class Limit(Exception):pass
