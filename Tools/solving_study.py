"""Solve the unchanged baseline with stronger, certificate-blind search bots."""
import hashlib,json,statistics,time
from pathlib import Path
from bot_study import STUDY,WEB,load,write,digest,ROOT
from solving_bots import SearchBot,POLICIES,VERSION
OUT=STUDY/'solving-bots-v1'

def run():
    dataset=load(STUDY/'dataset.json')
    source_hash=digest({str(p.name):hashlib.sha256(p.read_bytes()).hexdigest() for p in [ROOT/'Tools/solving_bots.py',ROOT/'Tools/bot_rules.py']})
    entries=[]
    for index,b in enumerate(dataset['boards']):
        target=OUT/'results'/(b['id']+'.json')
        if target.exists():
            record=load(target)
            assert record['sourceHash']==source_hash and record['snapshotHash']==b['snapshotHash']
        else:
            results={}
            for policy in POLICIES:
                bot=SearchBot(b['cells'],b['size'])
                results[policy]=bot.solve(policy)
                bot.rules.moves.cache_clear();bot.cover.cache_clear()
            record={'id':b['id'],'seed':b['seed'],'size':b['size'],'cells':b['cells'],
                    'snapshotHash':b['snapshotHash'],'sourceHash':source_hash,'policies':results}
            write(target,record)
        write(WEB/'solving'/ 'boards'/(b['id']+'.json'),record)
        entries.append(record)
        print(f'{index+1}/150 {b["size"]} seed {b["seed"]}: '+', '.join(f'{p} {r["status"]} ({r["expanded"]} states)' for p,r in record['policies'].items()),flush=True)
    summary=[]
    for n in (5,6,7):
        for p in POLICIES:
            rows=[b['policies'][p] for b in entries if b['size']==n]
            solved=[r for r in rows if r['status']=='Solved']
            summary.append({'size':n,'policy':p,'solved':len(solved),'total':len(rows),
                 'budgetExceeded':sum(r['status']=='BudgetExceeded' for r in rows),
                 'medianExpanded':statistics.median(r['expanded'] for r in solved) if solved else None,
                 'maxExpanded':max((r['expanded'] for r in solved),default=None),
                 'medianBacktracks':statistics.median(r['backtracks'] for r in solved) if solved else None,
                 'medianMilliseconds':statistics.median(r['elapsedMilliseconds'] for r in solved) if solved else None})
    data={'version':VERSION,'datasetHash':dataset['datasetHash'],'sourceHash':source_hash,
          'boosters':False,'certificateAccess':False,'complete':len(entries)==150,'summary':summary,
          'boards':[{k:b[k] for k in ('id','seed','size','policies')} for b in entries]}
    write(OUT/'summary.json',data);write(WEB/'solving/summary.json',data)
    (OUT/'solving_bots.py').write_bytes((ROOT/'Tools/solving_bots.py').read_bytes())
    print(json.dumps(summary,indent=2))

if __name__=='__main__':run()
