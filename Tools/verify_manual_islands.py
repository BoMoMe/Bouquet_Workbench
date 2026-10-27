"""Check island geometry and exact chain removal preservation on 20 MG boards."""
from verify_manual_chain import post,path

def neighbors(i):
    return {y*5+x for y in range(max(0,i//5-1),min(5,i//5+2)) for x in range(max(0,i%5-1),min(5,i%5+2)) if y*5+x!=i}
def replay(cells,cuts):
    state=cells.copy();removed=[]
    for cut in cuts:
        a,b=cut['start'],cut['end'];line=path(a,b);typ=state[a]
        assert typ and state[b]==typ and line and all(state[i] in (0,typ) for i in line)
        group=[i for i in line if state[i]==typ];assert len(group)>=2
        removed.append(group)
        for i in group:state[i]=0
    assert not any(state)
    return removed

total=unfilled=0
for seed in range(20):
    b=post(seed);frames=b['generationHistory']['frames'];opening=next(f for f in frames if f['phase']=='opening')
    chain=[f for f in frames if f['phase'] in ('insert','opening','middle-gap')]
    seed_group=[i for i,v in enumerate(frames[3]['cells']) if v]
    groups=[seed_group]+[f['inserted'] for f in chain]
    original_cuts=[dict(start=min(g),end=max(g)) for g in reversed(groups)]
    original_removals=replay(opening['cells'],original_cuts)
    pairs=b['islandFillers']['pairs'];total+=len(pairs);unfilled+=len(b['islandFillers']['unfilled'])
    state=opening['cells'].copy()
    for pair in pairs:
        a,z,t=pair['island'],pair['counterpart'],pair['type']
        assert state[a]==state[z]==0 and all(state[n] for n in neighbors(a))
        assert path(a,z) and t in state
        score=sum(state[i]==t for i in neighbors(a)|neighbors(z));assert score==pair['neighborMatches']
        state[a]=state[z]=t
    final_pair=b.get('finalPair',{})
    if final_pair.get('applied'):
        for i in final_pair['pair']:state[i]=final_pair['type']
    pocket_groups=b.get('pocketFillers',{}).get('groups',[])
    for group in pocket_groups:
        for i in group['cells']:assert state[i]==0;state[i]=group['type']
    assert state==b['cells']
    removed=replay(b['cells'],b['solution']);pair_steps={i for i,r in enumerate(removed) if any(set(r)=={p['island'],p['counterpart']} for p in pairs) or final_pair.get('applied') and set(r)==set(final_pair['pair'])}
    comparable=[r for i,r in enumerate(removed) if i not in pair_steps and not any(set(r)==set(g['cells']) for g in pocket_groups)]
    if final_pair.get('applied') and final_pair.get('mode')=='island-pair-extension':
        comparable=[[i for i in r if i not in final_pair['pair']] for r in comparable]
    assert comparable==original_removals
    for p in pairs:assert any(set(r)=={p['island'],p['counterpart']} for r in removed)
    assert frames[-1]['cells']==b['cells']
assert total>0
print(f'PASS 20 boards: {total} island pairs; {unfilled} islands safely left empty. Exact chain removals and clearing certificates preserved.')
