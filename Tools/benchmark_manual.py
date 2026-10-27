"""Benchmark MG directly (no board-store cache), fingerprinting deterministic output."""
import argparse,hashlib,json,subprocess,tempfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser();parser.add_argument('--output',required=True);args=parser.parse_args()
cases=[]
for size in (5,6):
 for seed in range(6):
  cases.append(dict(seed=seed,node=1,tuning=dict(boardSize=size,constructionNodes=200000,timeBudgetMilliseconds=60000),manual=dict(seedBias=.5,chainOrientationBias=.5,chainGroupCountBias=.5,minimumGroups=4,minimumTypes=5,maximumTypes=6)))
with tempfile.TemporaryDirectory(prefix='bouquet-benchmark-') as folder:
 p=Path(folder);(p/'cases.json').write_text(json.dumps(cases),encoding='utf-8')
 dll=ROOT/'bin/Debug/net8.0/Bouquet.Workbench.dll'
 (p/'Bench.csproj').write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup><ItemGroup><Reference Include="Bouquet.Workbench"><HintPath>{dll}</HintPath></Reference></ItemGroup></Project>',encoding='utf-8')
 (p/'Program.cs').write_text(r'''using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bomome.Bouquet.Generation;
var assembly=Assembly.Load("Bouquet.Workbench");var type=assembly.GetType("ManualGenerator");
var method=type.GetMethod("Generate",BindingFlags.Static|BindingFlags.NonPublic);
var options=assembly.GetType("ManualOptions");var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){IncludeFields=true};
var cases=JsonNode.Parse(File.ReadAllText(args[0])).AsArray();int index=0;
foreach(var c in cases){
 var tuning=c["tuning"].Deserialize<GenerationTuning>(json);
 var manual=c["manual"].Deserialize(options,json);
 if(index==0){var warm=c["tuning"].Deserialize<GenerationTuning>(json);warm.ConstructionNodes=1000;method.Invoke(null,new object[]{987,1,warm,manual,CancellationToken.None});}
 GC.Collect();GC.WaitForPendingFinalizers();
 long allocated=GC.GetTotalAllocatedBytes(true);var watch=Stopwatch.StartNew();
 var result=(JsonObject)method.Invoke(null,new object[]{c["seed"].GetValue<int>(),1,tuning,manual,CancellationToken.None});watch.Stop();
 long bytes=GC.GetTotalAllocatedBytes(true)-allocated;
 File.WriteAllText(Path.Combine(args[1],$"case-{index++}.json"),result.ToJsonString());
 Console.WriteLine(JsonSerializer.Serialize(new{size=tuning.BoardSize,seed=c["seed"].GetValue<int>(),totalMilliseconds=watch.Elapsed.TotalMilliseconds,allocatedBytes=bytes}));
}
''',encoding='utf-8')
 run=subprocess.run(['dotnet','run','--project',str(p/'Bench.csproj'),'--',str(p/'cases.json'),str(p)],cwd=ROOT,capture_output=True,text=True)
 if run.returncode:raise RuntimeError(run.stdout+run.stderr)
 rows=[json.loads(line) for line in run.stdout.splitlines() if line.startswith('{')]
 assert len(rows)==len(cases),run.stdout
 for index,row in enumerate(rows):
  payload=json.loads((p/f'case-{index}.json').read_text(encoding='utf-8'))
  row.update(chainMilliseconds=payload['elapsedMilliseconds'],searchNodes=payload['searchNodes'],groups=payload.get('groupCount'),certified=payload.get('certified'),searchLimited=payload['searchLimited'])
  payload.pop('elapsedMilliseconds',None)
  if payload.get('analysis'):payload['analysis'].pop('computedAt',None)
  row['outputFingerprint']=hashlib.sha256(json.dumps(payload,sort_keys=True,separators=(',',':')).encode()).hexdigest()
 Path(args.output).write_text(json.dumps(dict(cases=rows,conditions='Debug build; one warm-up; 200000 construction nodes; 60-second chain limit; direct generator, excludes HTTP and saving.'),indent=2),encoding='utf-8')
 for size in (5,6):
  group=[r for r in rows if r['size']==size]
  print(f"{size}x{size}: mean total {sum(r['totalMilliseconds'] for r in group)/len(group):.1f} ms; mean allocated {sum(r['allocatedBytes'] for r in group)/len(group)/1024/1024:.1f} MiB")
 print('Saved',args.output)
