"""Analyze existing human opening times against visible type balance."""
import json,collections,math,random,hashlib
from pathlib import Path
from bot_rules import Rules
from bot_study import ROOT,write
SOURCE=ROOT/'Playtests/bouquet-playtest-c471a148-9b0b-432c-a1d7-a62ad37d7a1b.json'
def ranks(v):
 return [1+sum(x<y for x in v)+(sum(x==y for x in v)-1)/2 for y in v]
def rho(a,b):
 a,b=ranks(a),ranks(b);ma=sum(a)/len(a);mb=sum(b)/len(b)
 numerator=sum((x-ma)*(y-mb) for x,y in zip(a,b));denom=math.sqrt(sum((x-ma)**2 for x in a)*sum((y-mb)**2 for y in b))
 return numerator/denom if denom else None
def main():
 data=json.loads(SOURCE.read_text(encoding='utf-8-sig'));rows=[]
 for i,t in enumerate(data['trials']):
  counts=collections.Counter(c for c in t['cells'] if c);values=list(counts.values());mean=sum(values)/len(values)
  cv=math.sqrt(sum((x-mean)**2 for x in values)/len(values))/mean
  first=next((e for e in t['events'] if e['type']=='cut'),None)
  if not first:continue
  rules=Rules(t['cells'],5);moves=rules.moves(rules.initial)
  before=t['events'][:t['events'].index(first)]
  rows.append({'trial':i+1,'id':t['boardId'],'typeCounts':dict(counts),'sortedCounts':sorted(values),'types':len(values),'flowers':sum(values),'countCV':round(cv,6),'countSpread':max(values)-min(values),'allEqual':len(set(values))==1,'openingCuts':len(moves),'openingTypes':len(set(m[3] for m in moves)),'fullTypeOpenings':sum(m[2]==rules.initial & rules.types[m[3]] for m in moves),'firstCutSeconds':first['activeMilliseconds']/1000,'preOpeningReset':any(e['type']=='reset' for e in before),'rating':t.get('rating'),'solveSeconds':t['activeMilliseconds']/1000})
 clean=[r for r in rows if not r['preOpeningReset']]
 results=[]
 for name,subset in [('all',rows),('without_preopening_reset',clean),('without_preopening_reset_or_over30sec',[r for r in clean if r['firstCutSeconds']<=30])]:
  stats={key:rho([r[key] for r in subset],[r['firstCutSeconds'] for r in subset]) for key in ('countCV','countSpread','types','openingCuts','openingTypes','fullTypeOpenings')}
  results.append({'subset':name,'n':len(subset),'spearmanWithFirstCutTime':stats})
 out={'source':SOURCE.name,'sourceSHA256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'rows':rows,'comparisons':results,'exactlyBalancedTrials':sum(r['allEqual'] for r in rows),'note':'Observational single-player 5x5 data; timings include thought, distraction and interaction. No causal claim. No scores 1 or 10. CV increases with imbalance; negative correlation supports the balance hypothesis.'}
 write(ROOT/'Playtests/Analysis/type-balance-opening-v1.json',out)
 print(json.dumps(out,indent=2))
if __name__=='__main__':main()
