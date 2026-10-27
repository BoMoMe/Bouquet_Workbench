"""Integration smoke checks against Start.cmd / dotnet run (no third-party packages)."""
import json, urllib.request, urllib.error
BASE='http://127.0.0.1:5187/api/'
def post(path, data):
    req=urllib.request.Request(BASE+path,json.dumps(data).encode(),{'Content-Type':'application/json'})
    with urllib.request.urlopen(req,timeout=65) as r:return json.load(r)
config=json.load(urllib.request.urlopen(BASE+'config'))
t={**config['tuning'],'candidates':24,'timeBudgetMilliseconds':15000}
def generate(seed=0, **changes):
    return post('generate',dict(seed=seed,node=1,method='PushInsert',tuning={**t,**changes}))
a=generate(); b=generate()
assert a['status']=='Succeeded' and a['certified'] and a['cells']==b['cells'] and a['solution']==b['solution']
cells=a['cells'].copy()
for cut in a['solution']:
    p=post('preview',dict(cells=cells,size=5,**cut));assert p['isValid']
    for i in p['flowers']:cells[i]=0
assert not any(cells)
assert not post('preview',dict(cells=a['cells'],size=5,start=0,end=0))['isValid']
n=generate(pushInsertNoFillers=True)
assert n['status']=='Succeeded' and n['certified']
f=generate(constructionNodes=1,candidates=1,pushInsertNoFillers=True)
assert f['status']!='Succeeded' and f['cells'] is None
try:
    generate(boardSize=9)
    raise AssertionError('Invalid size was accepted')
except urllib.error.HTTPError as e: assert e.code==400
s=post('solve',dict(cells=a['cells'],size=5))
assert s['result']['status'] in ('Found','BudgetExceeded')
solved=post('solve',dict(cells=[0]*25,size=5))
assert solved['result']['status']=='Found' and solved['result']['solution']==[]
print('PASS: determinism, certificate replay, invalid cut, no-fillers, constrained failure, request validation, solver, solved position')
