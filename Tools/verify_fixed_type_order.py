"""Logical flower identities must cycle identically across board seeds and palettes."""
import json,urllib.request
BASE='http://127.0.0.1:5187/api/'
tuning=json.load(urllib.request.urlopen(BASE+'config'))['tuning'];tuning.update(candidates=24,timeBudgetMilliseconds=15000)
for count in [5,6]:
    for seed in [0,1,8]:
        data=dict(seed=seed,node=1,method='ChoiceWeave',tuning={**tuning,'pushInsertMinimumTypes':count,'pushInsertMaximumTypes':count})
        board=json.load(urllib.request.urlopen(urllib.request.Request(BASE+'generate',json.dumps(data).encode(),{'Content-Type':'application/json'}),timeout=70))
        assert board['status']=='Succeeded'
        sequence=[f['cells'][f['inserted'][0]] for f in board['generationHistory']['frames'] if f['inserted']]
        assert sequence==[i%count+1 for i in range(len(sequence))]
        assert set(board['cells'])==set(range(1,count+1))
        assert board['generationHistory']['frames'][-1]['cells']==board['cells']
        print('PASS fixed logical palette',count,'seed',seed,sequence)
