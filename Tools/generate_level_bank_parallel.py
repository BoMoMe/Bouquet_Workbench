"""Parallel executor for the frozen level-bank configuration; resumes prior output.
Uses independent MG processes and one synchronized acceptance/checkpoint owner.
"""
import concurrent.futures,hashlib,json,subprocess,threading,time
import generate_level_bank as g
from pathlib import Path
TARGET=1000;WORKERS=16;condition=threading.Condition();states=[];source=g.source_hash();manifest=g.read(g.OUT/'manifest.json')
assert manifest['sourceHash']==source and manifest['targetPerConfiguration']==TARGET
for i,family in enumerate(g.FAMILIES):
 folder=g.OUT/family[0];records=list((folder/'boards').glob('*.json'));progress=g.read(folder/'progress.json') if (folder/'progress.json').exists() else {'nextSeed':100000+i*1000000,'attempts':0,'rejections':{}}
 for p in records:
  b=g.read(p);assert b['provenance']['sourceHash']==source;g.SEEN.add(b['provenance']['geometryFingerprint'])
 progress['accepted']=len(records);states.append({'family':family,'folder':folder,'progress':progress,'inflight':0})
manifest['executor']={'file':Path(__file__).name,'sha256':hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),'workers':WORKERS};g.write(g.OUT/'manifest.json',manifest)

def worker():
 process=subprocess.Popen(['dotnet',str(g.HOST)],cwd=g.ROOT,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,encoding='utf-8',bufsize=1,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
 try:
  while True:
   with condition:
    while True:
     if g.STOP.is_set():return
     candidates=[s for s in states if s['progress']['accepted']+s['inflight']<TARGET]
     if candidates:break
     if all(s['progress']['accepted']==TARGET for s in states):return
     condition.wait(timeout=1)
    state=min(candidates,key=lambda s:(s['progress']['accepted']+s['inflight'])/TARGET);p=state['progress'];seed=p['nextSeed'];p['nextSeed']+=1;state['inflight']+=1;g.write(state['folder']/'progress.json',p)
   name,n,role,stage,types=state['family'];request=g.request(seed,n,stage,types)
   process.stdin.write(json.dumps(request)+'\n');process.stdin.flush();line=process.stdout.readline()
   if not line:raise RuntimeError('Host stopped: '+process.stderr.read()[:300])
   b=json.loads(line);reason=None;board=None
   if b.get('error'):raise RuntimeError(b['error'])
   if not b.get('cells'):reason=b.get('status','NoCandidate')
   elif len(b['cells'])!=n*n or not all(b['cells']):reason='PartialFill'
   elif len(set(b['cells']))!=types:reason='TypeCountMismatch'
   else:board=g.enrich(b,state['family'],request,source)
   with condition:
    if board:
     fp=board['provenance']['geometryFingerprint']
     if fp in g.SEEN:reason='GeometryDuplicate'
     else:g.write(state['folder']/'boards'/(board['id']+'.json'),board);g.SEEN.add(fp);p['accepted']+=1
    p['attempts']+=1;state['inflight']-=1
    if reason:
     p['rejections'][reason]=p['rejections'].get(reason,0)+1
     with (state['folder']/'rejected-seeds.jsonl').open('a',encoding='utf-8') as f:f.write(json.dumps({'seed':seed,'reason':reason})+'\n')
    g.write(state['folder']/'progress.json',p)
    if board and not reason and p['accepted']%100==0:print(f'{name}: {p["accepted"]}/{TARGET}; attempts {p["attempts"]}',flush=True)
    condition.notify_all()
 except BaseException:
  with condition:g.STOP.set();condition.notify_all()
  raise
 finally:
  process.stdin.close()
  try:process.wait(timeout=3)
  except subprocess.TimeoutExpired:process.terminate();process.wait(timeout=3)

if __name__=='__main__':
 with concurrent.futures.ThreadPoolExecutor(max_workers=WORKERS) as pool:
  futures=[pool.submit(worker) for _ in range(WORKERS)]
  for future in concurrent.futures.as_completed(futures):future.result()
 for state in states:
  entries=[]
  for p in sorted((state['folder']/'boards').glob('*.json')):
   b=g.read(p);entries.append({'id':b['id'],'file':'boards/'+p.name,'seed':b['provenance']['seed'],'fingerprint':b['provenance']['geometryFingerprint'],'referenceCuts':b['certificate']['referenceCutCount'],'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
  g.write(state['folder']/'index.json',{'configuration':state['family'][0],'count':len(entries),'intendedRole':state['family'][2],'roleStatus':'provisional','entries':entries})
 total=g.verify();manifest.update(status='Complete',verifiedCount=total,completedAt=g.datetime.datetime.now(g.datetime.timezone.utc).isoformat());g.write(g.OUT/'manifest.json',manifest);print('BANK COMPLETE',total,flush=True)
