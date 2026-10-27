"""Extract every BNS pack, validate certificates, and retain cached metrics on each board.
Usage: python Tools/extract_prebuilt.py DUMP_ROOT
No bounded/exhaustive solution search is performed by this extraction.
"""
import hashlib,json,sys,datetime
from pathlib import Path
from collections import Counter
ROOT=Path(__file__).resolve().parents[1]
class Bits:
    def __init__(self,data,start,end):self.data,self.position,self.end=data,start,end
    def read(self,n):
        if self.position+n>self.end:raise ValueError('Truncated record')
        v=sum(((self.data[(self.position+i)//8]>>((self.position+i)%8))&1)<<i for i in range(n));self.position+=n;return v

def path(a,b,w):
    dx,dy=b%w-a%w,b//w-a//w
    if a==b or dx and dy and abs(dx)!=abs(dy):return []
    return [a+i*((dx>0)-(dx<0)+w*((dy>0)-(dy<0))) for i in range(max(abs(dx),abs(dy))+1)]
def analyze(cells,cuts,w):
    state=cells.copy();steps=[]
    for cut in cuts:
        a,b=cut['start'],cut['end'];span=path(a,b,w);t=state[a]
        assert span and t and state[b]==t and all(not state[i] or state[i]==t for i in span)
        removed=[i for i in span if state[i]==t];assert len(removed)>=2
        steps.append(dict(cut=cut,path=span,removed=removed,type=t))
        for i in removed:state[i]=0
    assert not any(state)
    construction=list(reversed(steps));depth=[];edges=[]
    for i,g in enumerate(construction):
        parents=[j for j,p in enumerate(construction[:i]) if set(p['path'])&set(g['removed'])]
        depth.append(1+max([depth[j] for j in parents],default=0));edges.extend([[j,i] for j in parents])
    openings=set()
    for a,t in enumerate(cells):
        if not t:continue
        for b in range(a+1,len(cells)):
            if cells[b]!=t:continue
            span=path(a,b,w)
            if span and all(not cells[i] or cells[i]==t for i in span):openings.add(tuple(i for i in span if cells[i]))
    directions=Counter('vertical' if c['start']%w==c['end']%w else 'horizontal' if c['start']//w==c['end']//w else 'diagonal' for c in cuts)
    return dict(version='geometry-v1',computedAt=datetime.datetime.now(datetime.timezone.utc).isoformat(),groups=len(cuts),construction=construction,depth=max(depth,default=0),edges=edges,diagonal=directions['diagonal'],directions=dict(directions),openings=len(openings),flowers=sum(bool(t) for t in cells),typeCounts=dict(Counter(t for t in cells if t)),gapCuts=sum(len(s['path'])>len(s['removed']) for s in steps),branchingGroups=sum(sum(e[1]==i for e in edges)>1 for i in range(len(cuts))),interpretation='Certificate-relative geometric dependencies; not forced player order or a difficulty score.')
def main():
    source=Path(sys.argv[1])/'Extracted/base/assets';output=ROOT/'Data/Boards';output.mkdir(parents=True,exist_ok=True);index=[];packs=[]
    for file in sorted(source.glob('pck_*.dat')):
        data=file.read_bytes();count=int.from_bytes(data[:3],'little');offsets=[int.from_bytes(data[3+3*i:6+3*i],'little') for i in range(count)]
        assert 0<count<=100 and offsets==sorted(set(offsets)) and offsets[0]>=(3+count*3)*8
        packhash=hashlib.sha256(data).hexdigest();packs.append(dict(file=file.name,sha256=packhash,count=count))
        for i,start in enumerate(offsets):
            end=offsets[i+1] if i+1<count else len(data)*8;r=Bits(data,start,end);types,w,h=r.read(5),r.read(5),r.read(5);raw=[r.read(3) for _ in range(w*h)]
            assert all(t==7 or t<types for t in raw)
            cells=[0 if t==7 else t+1 for t in raw];moves=[[r.read(5) for _ in range(4)] for _ in range(r.read(10))];assert 0<=end-r.position<8
            cuts=[]
            for x,y,bx,by in reversed(moves):
                assert 0<=x<w and 0<=bx<w and 0<=y<h and 0<=by<h
                cuts.append(dict(start=y*w+x,end=by*w+bx))
            key=f'bns-{file.stem}-{i+1:03}';dest=output/(key+'.json')
            fingerprint=hashlib.sha256(json.dumps([w,h,cells,cuts],separators=(',',':')).encode()).hexdigest()
            if dest.exists():
                record=json.loads(dest.read_text(encoding='utf-8-sig'));assert record['fingerprint']==fingerprint
            else:
                record=dict(id=key,fingerprint=fingerprint,source=dict(pack=file.name,level=i+1,sha256=packhash),method='Prebuilt',profile='Recorded',width=w,height=h,size=w if w==h else None,cells=cells,solution=cuts,certified=True,status='Succeeded',analysis=analyze(cells,cuts,w),findings=[],solverResults=[])
                dest.write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf-8')
            index.append(dict(id=key,pack=file.name,level=i+1,width=w,height=h,flowers=record['analysis']['flowers'],depth=record['analysis']['depth'],openings=record['analysis']['openings']))
    (ROOT/'Data/prebuilt-index.json').write_text(json.dumps(index,indent=2),encoding='utf-8')
    (ROOT/'Data/prebuilt-manifest.json').write_text(json.dumps(dict(packs=packs,boards=len(index),sizes=dict(Counter(f"{r['width']}x{r['height']}" for r in index)),certificateValidation='Every recorded cut replayed; every board cleared.',analysisVersion='geometry-v1'),indent=2),encoding='utf-8')
    print(json.dumps(dict(boards=len(index),sizes=dict(Counter(f"{r['width']}x{r['height']}" for r in index)))))
if __name__=='__main__':main()
