"""Export a completed recorded grid to the dedicated six-by-six human player."""
from pathlib import Path
from bot_study import ROOT,load,write
from bot_rules import Rules
root=ROOT/'Data/Studies/mg-6x6-parameter-grid';m=load(root/'manifest.json')
assert m['complete'] and m['totalBoards']==640
samples=[];refs={};unique=set()
for s in m['samples']:
 boards=[]
 for e in s['boards']:
  b=load(root/s['name']/(e['id']+'.json'))
  assert len(b['cells'])==36 and Rules(b['cells'],6).verify(b['solution'])
  assert len(set(b['cells'])-{0})==s['flowerTypes']
  refs[b['id']]=b['solution'];unique.add(tuple(b['cells']));boards.append({'id':b['id'],'seed':b['seed'],'cells':b['cells']})
 samples.append({**{k:v for k,v in s.items() if k not in ('boards','failures')},'effectiveMinimumGroups':max(s['minimumGroups'],s['flowerTypes']),'boards':boards})
web=ROOT/'wwwroot/playtest/6x6';write(web/'samples.json',{'size':6,'samples':samples});write(web/'references.json',refs)
parent=web.parent
for name in ('app.js','style.css','metrics.js'):(web/name).write_bytes((parent/name).read_bytes())
t=(parent/'index.html').read_text(encoding='utf-8-sig').replace('Blind playtest','6×6 blind playtest').replace('recorded 5×5 puzzles','recorded 6×6 puzzles').replace('app.js?v=flower-palette5','app.js?v=six6').replace('app.js?v=timeline4','app.js?v=six6')
t=t.replace('<button id="export">','<a href="/playtest/">5×5 playtest</a><button id="export">')
(web/'index.html').write_text(t,encoding='utf-8',newline='\n')
p=parent/'index.html';t=p.read_text(encoding='utf-8-sig');t=t.replace('<button id="export">','<a href="/playtest/6x6/">6×6 playtest</a><button id="export">');p.write_text(t,encoding='utf-8',newline='\n')
print(f'Exported 640 certified six-by-six records; {len(unique)} distinct exact layouts.')
