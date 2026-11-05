"""Audit solving-bot certificates and sound pruning on recorded solution prefixes."""
from bot_study import STUDY,load
from solving_bots import SearchBot,POLICIES

def main():
    data=load(STUDY/'dataset.json');solves=cuts=prefixes=0
    for b in data['boards']:
        record=load(STUDY/'solving-bots-v1/results'/(b['id']+'.json'))
        assert record['snapshotHash']==b['snapshotHash']
        bot=SearchBot(b['cells'],b['size']);rules=bot.rules
        # Any state on a known clearing path must survive necessary-condition pruning.
        state=rules.initial
        assert bot.feasible(state)
        for m in b['solution']:
            a,z=sorted((m['start'],m['end']));span,kind,_=rules.lines[a,z]
            state^=span & kind & state
            assert bot.feasible(state);prefixes+=1
        for p in POLICIES:
            result=record['policies'][p]
            assert result['status']=='Solved' and rules.verify(result['trace'])
            state=rules.initial
            for m in result['trace']:
                moves=rules.moves(state)
                chosen=next(x for x in moves if x[0]==m['start'] and x[1]==m['end'])
                assert m['choices']==len(moves) and chosen[2].bit_count()==m['removed']
                state^=chosen[2];cuts+=1
            assert not state and result['cuts']==len(result['trace']);solves+=1
        rules.moves.cache_clear();bot.cover.cache_clear()
    # Type-only feasibility must preserve order, not demand a fixed flower first.
    regression=next(b for b in data['boards'] if b['size']==6 and b['seed']==10000)
    bot=SearchBot(regression['cells'],6)
    for p in POLICIES:
        first=bot.solve(p);second=bot.solve(p)
        assert first['status']=='Solved' and first['trace']==second['trace']
    limited=SearchBot(regression['cells'],6).solve('largest_first_dfs',node_limit=0)
    assert limited['status']=='BudgetExceeded' and not limited['cleared'] and limited['cuts'] is None
    print(f'Passed {solves} solved replays ({cuts} legal cuts), {prefixes} pruning-prefix checks, determinism and budget-status regressions.')

if __name__=='__main__':main()
