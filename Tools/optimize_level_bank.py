"""Lossless runtime export: filename identity, folder metadata, byte-packed levels.
python Tools/optimize_level_bank.py
Outputs loose Unity-friendly .bytes files and an alternative packed ZIP. Ship one.
"""
import hashlib,io,json,struct,zipfile
from pathlib import Path
from bot_rules import Rules
ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'Data/LevelBanks/progression-v2'
DEST=ROOT/'Data/RuntimeLevelBanks/progression-v1'
ARCHIVE=DEST.parent/'progression-v1.packed.zip'

def compact(value):return json.dumps(value,separators=(',',':'),ensure_ascii=False).encode('utf-8')
def put(path,data):
 path.parent.mkdir(parents=True,exist_ok=True)
 if path.exists():
  if path.read_bytes()!=data:raise ValueError('Refusing to overwrite different content: '+str(path))
  return
 tmp=path.with_suffix(path.suffix+'.tmp');tmp.write_bytes(data);tmp.replace(path)
def decode(payload,width,cell_count):
 if not 1<=width<=255 or cell_count%width or len(payload)<cell_count+2:raise ValueError('Invalid dimensions or payload')
 cells=list(payload[:cell_count]);flat=list(payload[cell_count:])
 if len(flat)%2:raise ValueError('Odd cut endpoint count')
 cuts=[{'start':a,'end':b} for a,b in zip(flat[::2],flat[1::2])]
 if any(c['start']>=cell_count or c['end']>=cell_count for c in cuts):raise ValueError('Cut outside board')
 return cells,cuts

def export():
 manifest=json.loads((SOURCE/'manifest.json').read_text(encoding='utf-8-sig'))
 if manifest['status']!='Complete' or manifest['verifiedCount']!=7000:raise ValueError('Requires completed verified source bank')
 families=[];packed_entries={};seen=set();count=source_level_bytes=payload_bytes=hint_bytes=0
 for family in manifest['families']:
  name=family['folder'];source_folder=SOURCE/name;inventory=json.loads((source_folder/'index.json').read_text(encoding='utf-8-sig'))
  if len(inventory['entries'])!=1000:raise ValueError('Unexpected family count')
  stems=[];blob=io.BytesIO();integrity=hashlib.sha256();cell_count=None
  for entry in inventory['entries']:
   path=source_folder/entry['file'];raw=path.read_bytes();source_level_bytes+=len(raw)
   if hashlib.sha256(raw).hexdigest()!=entry['sha256']:raise ValueError('Source hash changed: '+str(path))
   b=json.loads(raw);width=b['width'];cells=b['cells'];solution=b['solution']
   if width!=family['size'] or len(cells)%width or b['height']!=len(cells)//width:raise ValueError('Dimension mismatch')
   if cell_count is None:cell_count=len(cells)
   if cell_count!=len(cells):raise ValueError('Mixed cell counts in one folder')
   flat=[v for cut in solution for v in (cut['start'],cut['end'])]
   if max(cells+flat)>255 or min(cells+flat)<0 or cell_count>256:raise ValueError('Byte encoding not supported for this board')
   payload=bytes(cells+flat);stem=f'{b["id"]}_{b["revision"]}'
   if stem in seen:raise ValueError('Duplicate filename identity')
   seen.add(stem);decoded,decoded_cuts=decode(payload,width,cell_count)
   if decoded!=cells or decoded_cuts!=solution:raise ValueError('Round-trip mismatch')
   rules=Rules(decoded,width)
   if not rules.verify(decoded_cuts):raise ValueError('Decoded certificate invalid')
   rules.moves.cache_clear();rules.score.cache_clear()
   put(DEST/name/(stem+'.bytes'),payload)
   stems.append(stem);integrity.update(stem.encode()+b'\0'+payload)
   blob.write(struct.pack('<H',len(payload)));blob.write(payload)
   count+=1;payload_bytes+=len(payload);hint_bytes+=len(compact(b.get('hintSupport',{})))
  index={'width':family['size'],'cellCount':cell_count,'role':family['intendedRole'],'chainStage':'2A' if family['chainStage']==2 else '2B','typeRange':family['typeRange'],'fillers':'all','sha256':integrity.hexdigest(),'levels':stems}
  encoded=compact(index);put(DEST/name/'index.json',encoded);packed_entries[name+'/index.json']=encoded;packed_entries[name+'/levels.pack']=blob.getvalue()
  families.append(name)
 root={'schemaVersion':1,'encoding':'u8-cells-then-flat-cut-pairs','identity':'filename: id_revision','levelExtension':'.bytes','packedFile':'levels.pack','packedRecordLength':'uint16 little-endian; index levels order','rolesAreProvisional':True,'folders':families}
 root_data=compact(root);put(DEST/'index.json',root_data);packed_entries['index.json']=root_data
 buffer=io.BytesIO()
 with zipfile.ZipFile(buffer,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as z:
  for name,data in sorted(packed_entries.items()):
   info=zipfile.ZipInfo(name,date_time=(2026,1,1,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED;z.writestr(info,data,compresslevel=9)
 put(ARCHIVE,buffer.getvalue())
 # Independently read the archive, boundaries, identities and every source again.
 verified=0
 with zipfile.ZipFile(ARCHIVE) as z:
  for family in families:
   index=json.loads(z.read(family+'/index.json'));stream=io.BytesIO(z.read(family+'/levels.pack'));integrity=hashlib.sha256()
   for stem in index['levels']:
    identity,revision=stem.rsplit('_',1);assert int(revision)>0
    length=stream.read(2)
    if len(length)!=2:raise ValueError('Truncated packed header')
    payload=stream.read(struct.unpack('<H',length)[0]);loose=(DEST/family/(stem+'.bytes')).read_bytes()
    if payload!=loose:raise ValueError('Packed/loose mismatch')
    original=json.loads((SOURCE/family/'boards'/(identity+'.json')).read_text(encoding='utf-8-sig'))
    cells,cuts=decode(payload,index['width'],index['cellCount'])
    if original['revision']!=int(revision) or cells!=original['cells'] or cuts!=original['solution']:raise ValueError('Archive/source mismatch')
    integrity.update(stem.encode()+b'\0'+payload);verified+=1
   if stream.read(1) or integrity.hexdigest()!=index['sha256']:raise ValueError('Packed boundaries or folder integrity mismatch')
 if verified!=7000:raise ValueError('Incorrect exported total')
 loose_bytes=sum(p.stat().st_size for p in DEST.rglob('*') if p.is_file());source_all=sum(p.stat().st_size for p in SOURCE.rglob('*') if p.is_file())
 report={'schemaVersion':1,'sourceBank':str(SOURCE.relative_to(ROOT)),'sourceManifestSHA256':hashlib.sha256((SOURCE/'manifest.json').read_bytes()).hexdigest(),'levels':verified,'folders':len(families),'sourceLevelJSONBytes':source_level_bytes,'sourceBankTotalBytes':source_all,'runtimePayloadBytes':payload_bytes,'looseRuntimeTotalBytes':loose_bytes,'packedArchiveBytes':ARCHIVE.stat().st_size,'discardedCachedHintJSONBytes':hint_bytes,'looseReductionPercent':round(100*(1-loose_bytes/source_level_bytes),3),'packedReductionPercent':round(100*(1-ARCHIVE.stat().st_size/source_level_bytes),3),'verification':['source SHA256','7000 decoded clearing certificates','7000 exact cells/ordered cuts round-trips','filename identity/revision','packed/loose/source equivalence','folder inventory hashes'],'sourcePreserved':True,'archiveAndLooseAreAlternatives':True}
 put(DEST.parent/'progression-v1.export-report.json',compact(report))
 print(json.dumps(report,indent=2))
if __name__=='__main__':export()
