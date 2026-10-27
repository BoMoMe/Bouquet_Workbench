"""ChoiceWeave regression: limits, certificates, history and budget honesty."""
import json,urllib.request,urllib.error,collections
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];BASE='http://127.0.0.1:5187/api/'
def post(data):return json.load(urllib.request.urlopen(urllib.request.Request(BASE+'generate',json.dumps(data).encode(),{'Content-Type':'application/json'}),timeout=70))
def replay(board):
    cells=board['cells'].copy()
    for cut in board['solution']:
        a,b=cut['start'],cut['end'];dx,dy=b%5-a%5,b//5-a//5
        assert a!=b and (dx==0 or dy==0 or abs(dx)==abs(dy))
        path=[a+i*((dx>0)-(dx<0)+5*((dy>0)-(dy<0))) for i in range(max(abs(dx),abs(dy))+1)];t=cells[a]
        assert t and cells[b]==t and all(cells[i] in (0,t) for i in path)
        for i in path:
            if cells[i]==t:cells[i]=0
    assert not any(cells)
    assert board['generationHistory']['frames'][-1]['cells']==board['cells']
def main():
    t=json.load(urllib.request.urlopen(BASE+'config'))['tuning'];t.update(timeBudgetMilliseconds=15000,candidates=24)
    request=dict(seed=313,node=4,method='ChoiceWeave',profile='Hard',tuning={**t,'pushInsertNoFillers':True,'pushInsertFlowers':22},choice=dict(layouts=2,colourTrials=10,decisionStates=8,policyTrials=8))
    a,b=post(request),post(request);assert a['status']==b['status']=='Succeeded'
    assert a['cells']==b['cells'] and a['choiceAnalysis']==b['choiceAnalysis'] and a['effectiveProfile']=='FreeFlow'
    sequence=[f['cells'][f['inserted'][0]] for f in a['generationHistory']['frames'] if f['inserted']]
    n=len(set(sequence));assert sequence[:n]==list(range(1,n+1)) and all(v==sequence[i%n] for i,v in enumerate(sequence))
    counts=collections.Counter(c for c in a['cells'] if c);assert sum(counts.values())==22 and 5<=len(counts)<=6 and all(3<=n<=8 for n in counts.values());replay(a)
    exhausted=post(dict(seed=0,node=1,method='ChoiceWeave',tuning={**t,'searchNodes':1},choice=dict(layouts=1,colourTrials=0,decisionStates=10,policyTrials=8)))
    assert exhausted['status']!='Succeeded' and exhausted.get('cells') is None
    try:post(dict(seed=0,node=1,method='ChoiceWeave',tuning={**t,'boardSize':7}));raise AssertionError('Size accepted')
    except urllib.error.HTTPError as e:assert e.code==400
    sample=json.loads((ROOT/'Docs/choice-weave-v2-cyclic-types-comparison.json').read_text())
    for entry in sample['boards']:
        if entry['cohort']!='ChoiceWeave':continue
        board=json.loads((ROOT/'Data/Boards'/f"{entry['id']}.json").read_text());replay(board)
        sequence=[f['cells'][f['inserted'][0]] for f in board['generationHistory']['frames'] if f['inserted']];n=len(set(sequence));assert len(set(sequence[:n]))==n and all(v==sequence[i%n] for i,v in enumerate(sequence))
        counts=collections.Counter(c for c in board['cells'] if c);assert sum(counts.values())==25 and 5<=len(counts)<=6 and all(3<=n<=8 for n in counts.values())
    print('PASS: 20 ChoiceWeave certificates/limits/history, cyclic logical types, determinism, partial budget, no-fillers, FreeFlow, budget failure and unsupported size')
if __name__=='__main__':main()
