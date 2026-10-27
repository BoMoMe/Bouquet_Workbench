"""Cheap research diagnostic on 20 stratified 5x5 references, with durable board annotations.
No generation, solver search or difficulty scoring. Existing metric caches are reused.
"""
import json,datetime,hashlib
from pathlib import Path
from collections import Counter
ROOT=Path(__file__).resolve().parents[1]
VERSION='whole-type-purge-v1'
def path(a,b,w):
    dx,dy=b%w-a%w,b//w-a//w
    if a==b or dx and dy and abs(dx)!=abs(dy):return []
    return [a+i*((dx>0)-(dx<0)+w*((dy>0)-(dy<0))) for i in range(max(abs(dx),abs(dy))+1)]
def purges(cells,w):
    groups={}
    for i,t in enumerate(cells):
        if t:groups.setdefault(t,[]).append(i)
    moves=[]
    for t,items in sorted(groups.items()):
        if len(items)<2:continue
        a,b=min(items),max(items);span=path(a,b,w)
        if span and set(items).issubset(span) and all(cells[i] in (0,t) for i in span):moves.append((t,items))
    return moves

def closure(cells,w):
    state=cells.copy();steps=[]
    while True:
        choices=purges(state,w)
        if not choices:break
        t,items=min(choices,key=lambda x:(len(x[1]),x[0]))
        for i in items:state[i]=0
        steps.append(dict(type=t,cells=items))
    return dict(removed=sum(bool(v) for v in cells)-sum(bool(v) for v in state),cleared=not any(state),steps=steps)
def analyze(board):
    rows=[];cuts=board['solution'];w=board['width']
    for fraction in [0,.25,.5,.75]:
        prefix=int(len(cuts)*fraction);state=board['cells'].copy()
        for cut in cuts[:prefix]:
            a,b=cut['start'],cut['end'];t=state[a]
            for i in path(a,b,w):
                if state[i]==t:state[i]=0
        whole=closure(state,w);remaining=sum(bool(t) for t in state)
        rows.append(dict(certificateFraction=fraction,prefixCuts=prefix,remaining=remaining,availableWholeTypeCuts=len(purges(state,w)),cascadeRemoved=whole['removed'],cascadeRemovedFraction=whole['removed']/remaining if remaining else 1,cascadeClears=whole['cleared'],cascade=whole['steps']))
    return dict(version=VERSION,computedAt=datetime.datetime.now(datetime.timezone.utc).isoformat(),sourceFingerprint=board['fingerprint'],paper='Single-Player_and_Two-Player_Buttons_Scissors_Game.pdf, Remark 2 (p3)',conditions='Original board and certificate-prefix states; complete-type legal cuts only; smallest type-count tie policy; no search.',states=rows)
def main():
    pool=[b for b in json.loads((ROOT/'Data/prebuilt-index.json').read_text()) if b['width']==b['height']==5]
    picks=[pool[int((i+.5)*len(pool)/20)] for i in range(20)];records=[]
    for row in picks:
        file=ROOT/'Data/Boards'/f"{row['id']}.json";board=json.loads(file.read_text(encoding='utf-8-sig'))
        stored=board.setdefault('researchAnalyses',{});result=stored.get(VERSION)
        if not result or result['sourceFingerprint']!=board['fingerprint']:
            result=analyze(board);stored[VERSION]=result;file.write_text(json.dumps(board,ensure_ascii=False,indent=2),encoding='utf-8')
        records.append(dict(id=board['id'],source=board['source'],result=result))
    summary=[]
    for i in range(4):
        states=[r['result']['states'][i] for r in records]
        summary.append(dict(certificateFraction=states[0]['certificateFraction'],boards=len(states),withWholeTypeCut=sum(s['availableWholeTypeCuts']>0 for s in states),cascadeClears=sum(s['cascadeClears'] for s in states),meanCascadeRemovedFraction=sum(s['cascadeRemovedFraction'] for s in states)/len(states)))
    report=dict(version=VERSION,sampling='20 midpoint-stratified entries across the 650 original 5x5 boards; no generator comparison or human difficulty inference.',summary=summary,boards=records)
    (ROOT/'Docs/research-safe-purge-sample.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print(json.dumps(summary,indent=2))
if __name__=='__main__':main()
