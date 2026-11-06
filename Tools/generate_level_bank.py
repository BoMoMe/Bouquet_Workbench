"""Offline, resumable MG bank. No Unity/server dependency; Python stdlib + .NET8.
python Tools/generate_level_bank.py --count 1000 --workers 4
python Tools/generate_level_bank.py --verify
"""
import argparse,collections,concurrent.futures,datetime,hashlib,json,math,os,subprocess,threading,time
from pathlib import Path
from bot_rules import Rules
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Data/LevelBanks/progression-v1'
HOST=ROOT/'Tools/LevelBankHost/bin/Release/net8.0/LevelBankHost.dll'
FAMILIES=[('5x5-relief-2a-6types',5,'relief',2,6),('5x5-steady-2a-5types',5,'steady',2,5),('6x6-relief-2a-8types',6,'relief',2,8),('6x6-steady-2a-6types',6,'steady',2,6),('6x6-challenge-2b-6types',6,'challenge',3,6),('6x6-challenge-2b-7types',6,'challenge',3,7),('6x6-challenge-2b-8types',6,'challenge',3,8),('7x7-steady-2a-8types',7,'steady',2,8),('7x7-challenge-2b-8types',7,'challenge',3,8)]
LOCK=threading.Lock();SEEN=set();STOP=threading.Event()
def digest(value):return hashlib.sha256(json.dumps(value,sort_keys=True,separators=(',',':')).encode()).hexdigest()
def read(path):return json.loads(path.read_text(encoding='utf-8-sig'))
def write(path,value):
 path.parent.mkdir(parents=True,exist_ok=True);tmp=path.with_suffix('.tmp');tmp.write_text(json.dumps(value,ensure_ascii=False,indent=2),encoding='utf-8');tmp.replace(path)
def canonical(cells,n):
 variants=[]
 for flip in (False,True):
  for rotations in range(4):
   transformed=[0]*len(cells)
   for i,t in enumerate(cells):
    x,y=i%n,i//n
    if flip:x=n-1-x
    for _ in range(rotations):x,y=n-1-y,x
    transformed[y*n+x]=t
   mapping={0:0};normal=[]
   for t in transformed:
    if t not in mapping:mapping[t]=len(mapping)
    normal.append(mapping[t])
   variants.append(normal)
 return digest({'size':n,'cells':min(variants)})
def source_hash():
 paths=list((ROOT/'Experiments').glob('*.cs'))+list((ROOT/'Core/Domain').glob('*.cs'))+[Path(__file__).resolve(),ROOT/'Tools/bot_rules.py',ROOT/'Tools/LevelBankHost/Program.cs',HOST]
 return digest({str(p.relative_to(ROOT)).replace('\\','/'):hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(paths)})
def request(seed,n,stage,types):return {'seed':seed,'tuning':{'boardSize':n,'constructionNodes':200000,'timeBudgetMilliseconds':60000},'manual':{'seedBias':.75,'chainOrientationBias':.75,'chainGroupCountBias':.5,'minimumGroups':4,'minimumTypes':types,'maximumTypes':types,'chainStage':stage,'islandsEnabled':True,'finalCellsEnabled':True,'pocketsEnabled':True}}
def enrich(b,family,req,source):
 name,n,role,stage,types=family;cells=b['cells'];rules=Rules(cells,n)
 if not rules.verify(b['solution']):raise ValueError('Certificate failed independent Python replay')
 fingerprint=canonical(cells,n);mask=rules.initial;hints=[];initial=rules.moves(mask);diagonal=0;cut_counts=collections.Counter()
 for index,cut in enumerate(b['solution']):
  a,z=sorted((cut['start'],cut['end']));span,kind,t=rules.lines[a,z];removed=span&mask;after=mask^removed;cut_counts[removed.bit_count()]+=1
  if a%n!=z%n and a//n!=z//n:diagonal+=1
  hints.append({'stateMaskHex':format(mask,'x'),'start':cut['start'],'end':cut['end'],'removedCells':[i for i in range(n*n) if removed>>i&1],'nextStateMaskHex':format(after,'x'),'remainingReferenceCuts':len(b['solution'])-index})
  mask=after
 assert mask==0
 counts=collections.Counter(cells);counts.pop(0,None);mean=sum(counts.values())/len(counts)
 identity='mg-'+fingerprint[:24]
 payload={'schemaVersion':1,'id':identity,'revision':1,'configuration':name,'size':n,'width':n,'height':n,'cells':cells,'localTypeCount':len(counts),'solution':b['solution'],'certificate':{'verified':True,'verifiers':['MG BoardDefinition','independent Python cut-rule replay'],'isMinimumProven':False,'referenceCutCount':len(b['solution'])},'tags':{'intendedRole':role,'roleStatus':'provisional-configuration-tag-not-human-calibrated','construction':'2A' if stage==2 else '2B','chainRepeatsEnabled':stage==3,'allFillersEnabled':True,'fillRate':1,'styleCandidates':['readable-chain' if role=='relief' else 'mixed-chain-and-fillers'],'styleStatus':'candidate-not-measured-decoy-severity'},'provenance':{'sourceHash':source,'seed':req['seed'],'node':1,'request':req,'methodRevision':b['methodRevision'],'generatorSearchLimited':b['searchLimited'],'maximumChainProven':b.get('maximumProven'),'geometryFingerprint':fingerprint,'generatedAt':datetime.datetime.now(datetime.timezone.utc).isoformat()},'metrics':{'typeCounts':{str(k):v for k,v in sorted(counts.items())},'typeCountCV':math.sqrt(sum((x-mean)**2 for x in counts.values())/len(counts))/mean,'initialLegalRemovalSets':len(initial),'initialCuttableTypes':len(set(m[3] for m in initial)),'referenceDiagonalCuts':diagonal,'referenceFlowersPerCut':dict(cut_counts),'baseChainGroups':b.get('groupCount'),'pocketSearchLimited':b.get('pocketFillers',{}).get('searchLimited')},'hintSupport':{'version':1,'scope':'Reference-path states only; use a bounded runtime solver for deviations, never generator replay','maskEncoding':'hex string; bit i is occupied row-major cell i','geometryFingerprint':fingerprint,'states':hints},'analysis':{'version':'mg-bank-v1','certificateRelativeGeometry':b.get('analysis'),'difficultyScore':None,'humanCalibration':'not-measured'}}
 rules.moves.cache_clear();rules.score.cache_clear();return payload

def generate_family(index,family,target,source):
 name,n,role,stage,types=family;folder=OUT/name;folder.mkdir(parents=True,exist_ok=True);records=list((folder/'boards').glob('*.json'));accepted=len(records)
 progress=read(folder/'progress.json') if (folder/'progress.json').exists() else {'nextSeed':100000+index*1000000,'attempts':0,'rejections':{},'accepted':accepted}
 process=subprocess.Popen(['dotnet',str(HOST)],cwd=ROOT,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,encoding='utf-8',bufsize=1,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
 started=time.perf_counter()
 try:
  while accepted<target and not STOP.is_set():
   seed=progress['nextSeed'];req=request(seed,n,stage,types);process.stdin.write(json.dumps(req)+'\n');process.stdin.flush();line=process.stdout.readline()
   if not line:raise RuntimeError('MG worker stopped: '+process.stderr.read()[:500])
   b=json.loads(line);reason=None
   if b.get('error'):raise RuntimeError(b['error'])
   if not b.get('cells'):reason=b.get('status','NoCandidate')
   elif len(b['cells'])!=n*n or not all(b['cells']):reason='PartialFill'
   elif len(set(b['cells']))!=types:reason='TypeCountMismatch'
   else:
    board=enrich(b,family,req,source);fp=board['provenance']['geometryFingerprint']
    with LOCK:
     if fp in SEEN:reason='GeometryDuplicate'
     else:
      write(folder/'boards'/(board['id']+'.json'),board);SEEN.add(fp);accepted+=1
   progress.update(nextSeed=seed+1,attempts=progress['attempts']+1,accepted=accepted)
   if reason:
    progress['rejections'][reason]=progress['rejections'].get(reason,0)+1
    with (folder/'rejected-seeds.jsonl').open('a',encoding='utf-8') as f:f.write(json.dumps({'seed':seed,'reason':reason})+'\n')
   write(folder/'progress.json',progress)
   if accepted and accepted%100==0 and not reason:print(f'{name}: {accepted}/{target}; attempted {progress["attempts"]}; {time.perf_counter()-started:.0f}s',flush=True)
   if progress['attempts']>=target*500:raise RuntimeError(f'{name}: retry ceiling reached')
 finally:
  process.stdin.close()
  try:process.wait(timeout=3)
  except subprocess.TimeoutExpired:process.terminate();process.wait(timeout=3)
 entries=[]
 for p in sorted((folder/'boards').glob('*.json')):
  b=read(p);entries.append({'id':b['id'],'file':'boards/'+p.name,'seed':b['provenance']['seed'],'fingerprint':b['provenance']['geometryFingerprint'],'referenceCuts':b['certificate']['referenceCutCount'],'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
 write(folder/'index.json',{'configuration':name,'count':len(entries),'intendedRole':role,'roleStatus':'provisional','entries':entries})
 return progress

def verify():
 seen=set();count=0
 for family in FAMILIES:
  folder=OUT/family[0];index=read(folder/'index.json');assert index['count']==len(index['entries'])
  for entry in index['entries']:
   p=folder/entry['file'];assert hashlib.sha256(p.read_bytes()).hexdigest()==entry['sha256'];b=read(p);rules=Rules(b['cells'],b['size']);assert all(b['cells']) and rules.verify(b['solution'])
   fp=canonical(b['cells'],b['size']);assert fp not in seen and fp==entry['fingerprint'];seen.add(fp)
   for hint in b['hintSupport']['states']:
    mask=int(hint['stateMaskHex'],16);m=next(m for m in rules.moves(mask) if set((m[0],m[1]))==set((hint['start'],hint['end'])))
    assert mask^m[2]==int(hint['nextStateMaskHex'],16)
   count+=1;rules.moves.cache_clear();rules.score.cache_clear()
 print(f'Verified {count} unique full boards, certificates, hint transitions and file hashes.',flush=True)
 return count

def main():
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--count',type=int,default=1000);parser.add_argument('--workers',type=int,default=4);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
 if args.verify:verify();return
 if args.count<1 or args.workers<1:raise ValueError('Positive count/workers required')
 source=source_hash();manifest_path=OUT/'manifest.json';config={'schemaVersion':1,'sourceHash':source,'targetPerConfiguration':args.count,'families':[{'folder':f[0],'size':f[1],'intendedRole':f[2],'chainStage':f[3],'types':f[4],'requestTemplate':request(0,f[1],f[3],f[4])} for f in FAMILIES],'acceptance':{'fullFill':True,'fixedTypeCount':True,'certificateVerified':True,'uniqueAcrossBank':'dihedral geometry plus palette-renaming equivalence'},'hintScope':'Reference-path states; not a complete game-state oracle','roleCalibration':'provisional configuration families; no guaranteed human difficulty','productionRuntime':'Data only; no generator dependency'}
 if manifest_path.exists():
  previous=read(manifest_path)
  if previous['configurationHash']!=digest(config):raise ValueError('Source/config changed; use a new bank directory')
 for path in OUT.glob('*/boards/*.json'):
  b=read(path)
  if b['provenance']['sourceHash']!=source:raise ValueError('Mixed sources in bank')
  SEEN.add(b['provenance']['geometryFingerprint'])
 manifest={**config,'configurationHash':digest(config),'status':'Generating','targetTotal':args.count*len(FAMILIES),'startedAt':datetime.datetime.now(datetime.timezone.utc).isoformat()};write(manifest_path,manifest)
 try:
  with concurrent.futures.ThreadPoolExecutor(max_workers=args.workers) as pool:
   futures=[pool.submit(generate_family,i,f,args.count,source) for i,f in enumerate(FAMILIES)]
   for future in concurrent.futures.as_completed(futures):future.result()
 except BaseException:
  STOP.set();raise
 total=verify();manifest.update(status='Complete',verifiedCount=total,completedAt=datetime.datetime.now(datetime.timezone.utc).isoformat());write(manifest_path,manifest);print('BANK COMPLETE',total,flush=True)
if __name__=='__main__':main()
