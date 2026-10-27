import json,sys,hashlib
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from smoke_test import post,generate
from extract_prebuilt import analyze
ROOT=Path(__file__).resolve().parents[1]
index=json.loads((ROOT/'Data/prebuilt-index.json').read_text());assert len(index)==2600
for row in index:
    board=json.loads((ROOT/'Data/Boards'/f"{row['id']}.json").read_text(encoding='utf-8-sig'))
    # Verify cached construction without search; no analysis file is overwritten.
    fresh=analyze(board['cells'],board['solution'],board['width'])
    for k in ['groups','construction','depth','edges','diagonal','openings','flowers','gapCuts','branchingGroups']:
        assert fresh[k]==board['analysis'][k],(row['id'],k)
rect=next(r for r in index if r['width']==6 and r['height']==5)
b=json.loads((ROOT/'Data/Boards'/f"{rect['id']}.json").read_text());cells=b['cells'].copy()
for cut in b['solution']:
    p=post('preview',dict(cells=cells,size=6,width=6,height=5,**cut));assert p['isValid']
    for k in p['flowers']:cells[k]=0
assert not any(cells)
a=generate();first=post('solve',dict(cells=a['cells'],size=5,id=a['id']));second=post('solve',dict(cells=a['cells'],size=5,id=a['id']));assert second['cached'] and first['result']==second['result']
# Domain profile handling is visible in the returned request; no expensive new generator experiments.
for node,expected in [(1,'Easy'),(2,'Medium'),(3,'Hard')]:
    from smoke_test import t
    r=post('generate',dict(seed=0,node=node,method='ReverseConstruction',profile='Cycle',tuning=t))
    assert r['effectiveProfile']==expected
r=post('generate',dict(seed=0,node=1,method='PushInsert',profile='Hard',tuning=t));assert r['effectiveProfile']=='FreeFlow'
for entry in json.loads((ROOT/'Core/provenance.json').read_text(encoding='utf-8-sig'))['files']:
    assert hashlib.sha256((ROOT/'Core'/entry['path'].replace('\\','/')).read_bytes()).hexdigest().upper()==entry['sha256']
print('PASS: 2600 cached analyses/certificates, rectangular replay, persistent solver cache, Cycle/forced Free Flow profiles, unchanged C# snapshot')
