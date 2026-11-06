"""Parallel executor for the frozen level-bank configuration; resumes prior output.
Uses independent MG processes and one synchronized acceptance/checkpoint owner.
"""
import concurrent.futures,hashlib,json,subprocess,threading,time
import generate_level_bank as g
from pathlib import Path
TARGET=1000;WORKERS=16;condition=threading.Condition();states=[];source=g.source_hash()
old_root=g.OUT
g.OUT=g.ROOT/'Data/LevelBanks/progression-v2'
g.FAMILIES=[f for f in g.FAMILIES if not f[0].startswith('6x6-challenge')]
g.FAMILIES.insert(4,('6x6-challenge-2b-6to8types',6,'challenge',3,0))
manifest_path=g.OUT/'manifest.json'
if manifest_path.exists():
 manifest=g.read(manifest_path);assert manifest['sourceHash']==source
else:
 manifest={'schemaVersion':1,'sourceHash':source,'targetPerConfiguration':TARGET,'targetTotal':7000,'status':'Generating','families':[{'folder':f[0],'size':f[1],'intendedRole':f[2],'chainStage':f[3],'typeRange':[6,8] if f[4]==0 else [f[4],f[4]]} for f in g.FAMILIES],'acceptance':'100% fill, exact types, verified certificate, globally unique dihedral/palette-normalized geometry','roleCalibration':'provisional configuration tags, not measured human difficulty','supersedes':'progression-v1 nine-configuration request; valid accepted boards reused','startedAt':g.datetime.datetime.now(g.datetime.timezone.utc).isoformat()}
 # Reuse verified accepted records; retain original generator/request provenance.
 import random
 existing=list(old_root.glob('*/boards/*.json'));random.Random(61723).shuffle(existing)
 for path in existing:
  b=g.read(path);assert b['provenance']['sourceHash']==source
  old=b['configuration'];name='6x6-challenge-2b-6to8types' if old.startswith('6x6-challenge') else old
  if name!=old:b['provenance']['sourceConfiguration']=old;b['configuration']=name
  g.write(g.OUT/name/'boards'/path.name,b)
for i,family in enumerate(g.FAMILIES):
 folder=g.OUT/family[0];records=list((folder/'boards').glob('*.json'));progress=g.read(folder/'progress.json') if (folder/'progress.json').exists() else {'nextSeed':20000000+i*1000000,'attempts':0,'rejections':{}}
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
   name,n,role,stage,types=state['family'];types=(6+int(g.hashlib.sha256(str(seed).encode()).hexdigest()[:8],16)%3) if types==0 else types;request=g.request(seed,n,stage,types)
   process.stdin.write(json.dumps(request)+'\n');process.stdin.flush();line=process.stdout.readline()
   if not line:raise RuntimeError('Host stopped: '+process.stderr.read()[:300])
   b=json.loads(line);reason=None;board=None
   if b.get('error'):reason='GeneratorException:'+b.get('errorType','Unknown')
   elif not b.get('cells'):reason=b.get('status','NoCandidate')
   elif len(b['cells'])!=n*n or not all(b['cells']):reason='PartialFill'
   elif len(set(b['cells']))!=types:reason='TypeCountMismatch'
   else:board=g.enrich(b,(name,n,role,stage,types),request,source)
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
  g.write(state['folder']/'index.json',{'configuration':state['family'][0],'count':len(entries),'intendedRole':state['family'][2],'roleStatus':'provisional','typeCounts':dict(g.collections.Counter(g.read(state['folder']/e['file'])['localTypeCount'] for e in entries)),'entries':entries})
 total=g.verify();manifest.update(status='Complete',verifiedCount=total,completedAt=g.datetime.datetime.now(g.datetime.timezone.utc).isoformat());g.write(g.OUT/'manifest.json',manifest);print('BANK COMPLETE',total,flush=True)
