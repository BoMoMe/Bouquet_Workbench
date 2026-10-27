"""Held-out blind rollouts: independent Python, unseen random seeds, no solver oracle."""
import json,random,statistics,urllib.request,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def path(a,b):
    dx,dy=b%5-a%5,b//5-a//5
    if a==b or dx and dy and abs(dx)!=abs(dy):return []
    return [a+i*((dx>0)-(dx<0)+5*((dy>0)-(dy<0))) for i in range(max(abs(dx),abs(dy))+1)]
def moves(cells):
    found={}
    for a in range(25):
        if not cells[a]:continue
        for b in range(a+1,25):
            if cells[a]!=cells[b]:continue
            p=path(a,b)
            if p and all(cells[i] in (0,cells[a]) for i in p):
                cut=tuple(i for i in p if cells[i]);found[cut]=cut
    return list(found.values())
def viable(cells,peers):
    totals={}
    for i,t in enumerate(cells):
        if t:totals[t]=totals.get(t,0)+1
    return not any(n==1 for n in totals.values()) and all(not t or any(cells[j]==t for j in peers[i]) for i,t in enumerate(cells))
def run(cells,policy,trial):
    initial=cells.copy();peers={i:[j for j in range(25) if j!=i and initial[j]==initial[i] and path(i,j)] for i in range(25)}
    rng=random.Random(100003+trial*4999)
    for step in range(25):
        if not any(cells):return True
        choices=[]
        for cut in moves(cells):
            after=cells.copy()
            for i in cut:after[i]=0
            if viable(after,peers):choices.append(cut)
        if not choices:return False
        if policy=='smallest-type':
            counts={t:cells.count(t) for t in set(cells) if t};minimum=min(counts[cells[c[0]]] for c in choices);choices=[c for c in choices if counts[cells[c[0]]]==minimum]
            largest=max(map(len,choices));choices=[c for c in choices if len(c)==largest]
        choice=rng.choice(choices)
        for i in choice:cells[i]=0
    return not any(cells)
def main():
    source=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'Docs/choice-weave-comparison.json'
    report=json.loads(source.read_text());rows=[]
    for entry in report['boards']:
        b=json.loads((ROOT/'Data/Boards'/f"{entry['id']}.json").read_text());key='held-out-policies-v1';cached=b.setdefault('researchAnalyses',{}).get(key)
        if not cached:
            cached=dict(version=key,conditions='32 trials/policy; Python RNG seeds 100003+i*4999; reject singleton or a surviving flower without any aligned same-type partner; no solver oracle.',results={p:dict(clears=sum(run(b['cells'].copy(),p,i) for i in range(32)),trials=32) for p in ['random-viable','smallest-type']})
            b['researchAnalyses'][key]=cached;(ROOT/'Data/Boards'/f"{entry['id']}.json").write_text(json.dumps(b,indent=2),encoding='utf-8')
        rows.append(dict(cohort=entry['cohort'],id=entry['id'],**cached))
    summary={}
    for cohort in ['PushInsert','ChoiceWeave','Prebuilt']:
        chosen=[r for r in rows if r['cohort']==cohort];summary[cohort]={p:dict(clears=sum(r['results'][p]['clears'] for r in chosen),trials=sum(r['results'][p]['trials'] for r in chosen)) for p in ['random-viable','smallest-type']}
    (source.with_name(source.stem.replace('-comparison','')+'-held-out.json')).write_text(json.dumps(dict(summary=summary,boards=rows,limitations='Independent diagnostic policies, not human playtests; same 20-board cohorts, no new generation.'),indent=2),encoding='utf-8');print(json.dumps(summary,indent=2))
if __name__=='__main__':main()
