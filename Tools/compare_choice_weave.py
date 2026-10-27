"""Matched 20-seed diagnostic against PushInsert and 20 original 5x5 references.
Stores board IDs, request settings and cached analysis. Not a human difficulty study.
"""
import json,time,statistics,urllib.request
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];BASE='http://127.0.0.1:5187/api/'
def get(path):return json.load(urllib.request.urlopen(BASE+path))
def post(path,data):return json.load(urllib.request.urlopen(urllib.request.Request(BASE+path,json.dumps(data).encode(),{'Content-Type':'application/json'}),timeout=70))
def canonical(cells):
    forms=[]
    for mirror in range(2):
        for turns in range(4):
            out=[0]*25
            for i,c in enumerate(cells):
                x,y=i%5,i//5
                if mirror:x=4-x
                for _ in range(turns):x,y=4-y,x
                out[y*5+x]=c
            ids={0:0};forms.append(tuple(ids.setdefault(c,len(ids)) for c in out))
    return min(forms)
def main():
    tuning=get('config')['tuning'];tuning.update(candidates=24,timeBudgetMilliseconds=15000)
    entries=[]
    for method in ['PushInsert','ChoiceWeave']:
        for seed in range(20):
            b=post('generate',dict(seed=seed,node=1,method=method,profile='FreeFlow',tuning=tuning))
            assert b['status']=='Succeeded',(method,seed,b['status'])
            entries.append(dict(cohort=method,id=b['id'],seed=seed,ms=b['elapsedMilliseconds'],canonical=canonical(b['cells'])))
        print('Generated',method,flush=True)
    pool=[b for b in get('prebuilt') if b['width']==b['height']==5]
    entries.extend(dict(cohort='Prebuilt',id=pool[int((i+.5)*len(pool)/20)]['id']) for i in range(20))
    for e in entries:
        result=post('boards/'+e['id']+'/choice-analysis',dict(decisionStates=10,policyTrials=12,searchNodes=50000))
        e['analysis']=result['analysis']
    summary={}
    for cohort in ['PushInsert','ChoiceWeave','Prebuilt']:
        rows=[e for e in entries if e['cohort']==cohort];complete=[e for e in rows if e['analysis']['status']=='Complete'];metrics=[e['analysis']['pressure'] for e in complete]
        summary[cohort]=dict(boards=len(rows),complete=len(complete),unknown=len(rows)-len(complete),greedyClears=sum(m['greedyClears'] for m in metrics),policyTrials=sum(m['policyTrials'] for m in metrics),meanDecisionStates=statistics.mean(m['decisionStates'] for m in metrics),meanDelayedLosingCuts=statistics.mean(m['delayedLosingCuts'] for m in metrics),meanInitialPurgeFraction=statistics.mean(m['initialPurgeFraction'] for m in metrics),meanCleanupOnsetFraction=statistics.mean(m['cleanupOnsetFraction'] for m in metrics),meanSampledStates=statistics.mean(m['sampledStates'] for m in metrics))
        if cohort!='Prebuilt':summary[cohort].update(canonicalLayouts=len(set(tuple(e['canonical']) for e in rows)),medianGenerationMs=statistics.median(e['ms'] for e in rows),maxGenerationMs=max(e['ms'] for e in rows))
    revision=json.loads((ROOT/'Data/Boards'/f"{next(e['id'] for e in entries if e['cohort']=='ChoiceWeave')}.json").read_text())['methodRevision']
    report=dict(version=revision+'-comparison',conditions=dict(seeds='0–19',node=1,tuning=tuning,choice=get('config')['choiceDefaults'],reference='20 midpoint-stratified 5x5 corpus entries',analysis='choice-pressure-v1, 10 states, 12 greedy trials, 50000 search nodes'),limitations='Generation selects on these same diagnostic metrics. Results are in-sample and not independent human difficulty validation. State metrics follow each stored certificate, whose cut counts can differ.',summary=summary,boards=entries)
    (ROOT/'Docs'/(revision+'-comparison.json')).write_text(json.dumps(report,indent=2),encoding='utf-8');print(json.dumps(summary,indent=2),flush=True)
if __name__=='__main__':main()
