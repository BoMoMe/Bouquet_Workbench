"""MG step 1 checks: one centered triple expanded to A_A_A; explicit 0–1 bias."""
import json,urllib.request,urllib.error
BASE='http://127.0.0.1:5187/api/'
def generate(seed,bias,size=5):
    data=dict(seed=seed,node=1,method='Manual',tuning=dict(boardSize=size),manual=dict(seedBias=bias,chainOrientationBias=.5,chainGroupCountBias=.5))
    return json.load(urllib.request.urlopen(urllib.request.Request(BASE+'generate',json.dumps(data).encode(),{'Content-Type':'application/json'}),timeout=10))
for bias in [0,.5,1]:
    directions=set()
    for seed in range(8):
        b=generate(seed,bias);cells=b['generationHistory']['frames'][3]['cells'];occupied=[i for i,v in enumerate(cells) if v];assert len(occupied)==3 and cells[12]==1 and set(cells)=={0,1}
        f=b['generationHistory']['frames'];assert [x['phase'] for x in f[:4]]==['empty','seed','push','push'];assert f[3]['cells']==cells
        assert sum(bool(v) for v in f[1]['cells'])==3
        a,z=occupied[0],occupied[-1];dx,dy=z%5-a%5,z//5-a//5;diag=dx!=0 and dy!=0;assert dx==0 or dy==0 or abs(dx)==abs(dy)
        assert max(abs(dx),abs(dy))==4 and occupied[1]==12
        step=(1 if dx>0 else -1 if dx<0 else 0)+5*(1 if dy>0 else -1 if dy<0 else 0)
        assert [cells[a+i*step] for i in range(5)]==[1,0,1,0,1]
        if bias==0:assert not diag
        if bias==1:assert diag
        directions.add((0 if dx==0 else 1,0 if dy==0 else 1 if dx*dy>0 else -1))
        assert b['certified'] is True
    print('PASS bias',bias,'directions',sorted(directions))
for bad in [-.1,1.1,None]:
    try:generate(0,bad);raise AssertionError('Invalid bias accepted')
    except urllib.error.HTTPError as e:assert e.code==400
print('PASS centered A_A_A seed, endpoint push history, 0–1 bias validation; seed prefix retained within the chain')
