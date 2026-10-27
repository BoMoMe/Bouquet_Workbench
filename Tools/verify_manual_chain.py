"""20 MG boards plus focused fallback/count/budget regressions. No full-corpus analysis."""
import json,urllib.request,urllib.error,collections
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];BASE='http://127.0.0.1:5187/api/'
def post(seed,**changes):
    opts=dict(seedBias=1,chainOrientationBias=.5,chainGroupCountBias=.5,minimumGroups=4,minimumTypes=5,maximumTypes=6);opts.update(changes.pop('options',{}))
    tuning=dict(boardSize=5,constructionNodes=200000,timeBudgetMilliseconds=5000);tuning.update(changes)
    return json.load(urllib.request.urlopen(urllib.request.Request(BASE+'generate',json.dumps(dict(method='Manual',seed=seed,node=1,tuning=tuning,manual=opts)).encode(),{'Content-Type':'application/json'}),timeout=15))
def path(a,b):
    dx,dy=b%5-a%5,b//5-a//5
    if a==b or dx and dy and abs(dx)!=abs(dy):return[]
    return [a+i*((dx>0)-(dx<0)+5*((dy>0)-(dy<0))) for i in range(max(abs(dx),abs(dy))+1)]
def candidates(cells,previous,count,diagonal,opening=False):
    result=[];parent=set(path(min(previous),max(previous)))
    for a in range(25):
        for b in range(a+1,25):
            if cells[a] or cells[b] or ((a%5!=b%5 and a//5!=b//5)!=diagonal):continue
            span=path(a,b)
            if (len(span)!=count if opening else len(span)<=count) or any(cells[i] for i in span):continue
            groups=[(a,b)] if count==2 else [(a,m,b) for m in span[1:-1]]
            result.extend(g for g in groups if sum(i in parent for i in g)==1)
    return result
def opening_expandable(cells,previous,group):
    parent=set(path(min(previous),max(previous)));a,z=min(group),max(group)
    dx=(z%5>a%5)-(z%5<a%5);dy=(z//5>a//5)-(z//5<a//5)
    for old,sign in [(a,-1),(z,1)]:
        for distance in range(1,5):
            x,y=old%5+sign*dx*distance,old//5+sign*dy*distance
            if not(0<=x<5 and 0<=y<5):break
            to=y*5+x
            if cells[to] or to in group:break
            expanded=sorted((set(group)-{old})|{to});span=path(min(expanded),max(expanded))
            if len(set(expanded)&parent)==1 and len(span)>len(expanded) and not any(cells[i] for i in span):return True
    return False

def check(b):
    assert b['status']=='Succeeded',b
    all_frames=b['generationHistory']['frames'];frames=[f for f in all_frames if f['phase'] not in ('island','island-counterpart','final-pair','terminal-triple','pocket-fill')];assert [f['phase'] for f in frames[:4]]==['empty','seed','push','push']
    for index,current in enumerate(all_frames):
        if current['phase']!='terminal-triple':continue
        before=all_frames[index-1];gap=all_frames[index+1];following=all_frames[index+2]
        triple=current['inserted'];middle=sorted(triple)[1]
        assert len(triple)==3 and gap['phase']=='middle-gap'
        assert middle!=current['anchor'] and gap['cells'][middle]==0
        assert gap['inserted']==[i for i in triple if i!=middle]
        assert all(current['cells'][i]==gap['cells'][i] for i in range(25) if i!=middle)
        parent=next(f['inserted'] for f in reversed(all_frames[:index]) if f['phase'] in ('insert','middle-gap','opening')) if index>4 else [i for i,v in enumerate(all_frames[3]['cells']) if v]
        assert not opening_expandable(before['cells'],parent,triple)
        assert middle in following['inserted'] and following['phase'] in ('insert','middle-gap','terminal-triple','opening')
    groups=[[i for i,v in enumerate(frames[3]['cells']) if v]]
    assert len(groups[0])==3 and frames[3]['cells'][12]==1
    used=set();fallbacks=0
    for before,current in zip(frames[3:],frames[4:]):
        group=current['inserted'];assert len(group) in (2,3)
        span=path(min(group),max(group));opening=current['phase']=='opening'
        assert (len(span)==len(group) if opening else len(span)>len(group))
        assert not any(before['cells'][i] for i in span)
        parent=path(min(groups[-1]),max(groups[-1]));assert len(set(parent)&set(group))==1
        assert current['anchor'] in set(parent)&set(group)
        if opening:assert not opening_expandable(before['cells'],groups[-1],group)
        if current['phase']!='middle-gap' and current['preferredDiagonal']!=current['usedDiagonal']:
            fallbacks+=1
        actual=current['cells'][group[0]];assert all(current['cells'][i]==actual for i in group)
        if len(groups)<b['selectedTypeCount']:
            assert actual==len(groups)+1
        else:
            parent_type=before['cells'][groups[-1][0]]
            assert actual!=parent_type
            neighbors=set()
            for i in group:
                for dy in [-1,0,1]:
                    for dx in [-1,0,1]:
                        x,y=i%5+dx,i//5+dy
                        if (dx or dy) and 0<=x<5 and 0<=y<5:neighbors.add(y*5+x)
            scores={t:sum(before['cells'][i]==t for i in neighbors) for t in range(1,b['selectedTypeCount']+1) if t!=parent_type}
            assert scores[actual]==min(scores.values()),(actual,scores)
        used.add(actual);groups.append(group)
    assert len(groups)==b['groupCount']>=4 and b['manual']['minimumTypes']<=len(set(b['cells'])-{0})<=b['manual']['maximumTypes']
    assert all_frames[-1]['cells']==b['cells']
    assert frames[-1]['phase']=='opening'
    assert sum(f['phase']=='opening' for f in frames)==1
    assert b['openingGroupIndex']==len(groups)-1
    cells=b['cells'].copy()
    for cut in b['solution']:
        span=path(cut['start'],cut['end']);typ=cells[cut['start']];assert typ and cells[cut['end']]==typ and all(cells[i] in (0,typ) for i in span)
        for i in span:
            if cells[i]==typ:cells[i]=0
    assert not any(cells)
    return fallbacks

def main():
    fixture=[0]*25
    for i in [0,12,24]:fixture[i]=1
    assert opening_expandable(fixture,[0,12,24],[5,6,7])
    counts=[];fallbacks=0
    for seed in range(20):
        b=post(seed);fallbacks+=check(b);counts.append(b['groupCount'])
    for count_bias,count in [(0,2),(1,3)]:
        b=post(0,options=dict(chainOrientationBias=1,chainGroupCountBias=count_bias));check(b)
        assert all(len(f['inserted'])==count for f in b['generationHistory']['frames'][4:] if f['phase'] in ('insert','opening'));assert b['generationHistory']['frames'][4]['preferredDiagonal'] and not b['generationHistory']['frames'][4]['usedDiagonal']
    failed=post(0,constructionNodes=1);assert failed['status']!='Succeeded' and failed.get('cells') is None
    repeated=post(0);again=post(0);assert repeated['cells']==again['cells'] and repeated['generationHistory']==again['generationHistory']
    try:post(0,boardSize=8);raise AssertionError('8x8 accepted')
    except urllib.error.HTTPError as e:assert e.code==400
    index=json.loads((ROOT/'Data/prebuilt-index.json').read_text());pool=[r for r in index if r['width']==r['height']==5];sample=[pool[int((i+.5)*len(pool)/20)] for i in range(20)]
    types=collections.Counter()
    for row in sample:
        board=json.loads((ROOT/'Data/Boards'/f"{row['id']}.json").read_text());types[len(set(board['cells'])-{0})]+=1
    print('PASS 20 MG boards: groups',counts,'orientation fallbacks',fallbacks)
    print('PASS gapped chain plus exactly one touching opening, exact bias endpoints, backtracking, reverse certificates, ordered first pass, minimum-neighbor repeated types/range, determinism, budget failure, unsupported-size rejection')
    print('20-board reference type-count sample:',dict(types))
if __name__=='__main__':main()
