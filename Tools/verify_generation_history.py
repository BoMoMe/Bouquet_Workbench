"""Verify accepted generation frames, transformations and saved-record enrichment."""
import json,urllib.request
BASE='http://127.0.0.1:5187/api/'
def post(path,data):
    return json.load(urllib.request.urlopen(urllib.request.Request(BASE+path,json.dumps(data).encode(),{'Content-Type':'application/json'}),timeout=65))
tuning=json.load(urllib.request.urlopen(BASE+'config'))['tuning'];tuning.update(candidates=24,timeBudgetMilliseconds=15000)
for no_fillers in (False,True):
    for seed in (0,2,3):
        board=post('generate',dict(seed=seed,node=1,method='PushInsert',tuning={**tuning,'pushInsertNoFillers':no_fillers}))
        assert board['status']=='Succeeded'
        frames=board['generationHistory']['frames']
        assert not any(frames[0]['cells']) and frames[-1]['cells']==board['cells']
        assert any(f['phase']=='push' for f in frames)
        for previous,current in zip(frames,frames[1:]):
            changed=[i for i,(a,b) in enumerate(zip(previous['cells'],current['cells'])) if a!=b]
            if current['phase']=='push':
                a,b=current['from'],current['to'];assert set(changed)=={a,b}
                assert previous['cells'][a]>0 and previous['cells'][b]==0
                assert current['cells'][a]==0 and current['cells'][b]==previous['cells'][a]
            else:
                assert set(changed)==set(current['inserted']) and len(changed) in (2,3)
                assert all(previous['cells'][i]==0 and current['cells'][i]>0 for i in changed)
            assert all((v==0)==(owner==0) for v,owner in zip(current['cells'],current['owners']))
        saved=json.load(urllib.request.urlopen(BASE+'boards/'+board['id']))
        assert saved['generationHistory']==board['generationHistory']
        print('PASS',seed,'noFillers',no_fillers,len(frames),'generation frames')
