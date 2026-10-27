"""Compare cached MG geometry with the committed pre-optimization implementation."""
from pathlib import Path
import subprocess,tempfile
ROOT=Path(__file__).resolve().parents[1]
reference=subprocess.check_output(['git','show','eb74ec3:Experiments/ManualChainPlacements.cs'],cwd=ROOT,text=True).replace('ManualChainPlacements','ReferenceManualChainPlacements')
with tempfile.TemporaryDirectory(prefix='bouquet-geometry-check-') as folder:
 p=Path(folder)
 (p/'Check.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>',encoding='utf-8')
 (p/'Reference.cs').write_text(reference,encoding='utf-8')
 (p/'Optimized.cs').write_text((ROOT/'Experiments/ManualChainPlacements.cs').read_text(encoding='utf-8-sig'),encoding='utf-8')
 (p/'Program.cs').write_text(r'''var random=new Random(65183);int lists=0,expansions=0;
foreach(int size in new[]{5,6,7})for(int trial=0;trial<500;trial++){
 var cells=Enumerable.Range(0,size*size).Select(_=>random.NextDouble()<.55?random.Next(1,7):0).ToArray();
 int[] previous;do{int a=random.Next(cells.Length),b=random.Next(cells.Length);previous=LabGeometry.Trace(size,a,b);}while(previous.Length<2);
 foreach(int count in new[]{2,3})foreach(bool diagonal in new[]{false,true})foreach(bool opening in new[]{false,true}){
  var old=ReferenceManualChainPlacements.Find(cells,size,previous,count,diagonal,CancellationToken.None,opening);
  var current=ManualChainPlacements.Find(cells,size,previous,count,diagonal,CancellationToken.None,opening);
  if(old.Count!=current.Count)throw new Exception("Candidate count changed");lists++;
  for(int i=0;i<old.Count;i++){
   if(!old[i].Cells.SequenceEqual(current[i].Cells)||!old[i].Span.SequenceEqual(current[i].Span)||old[i].Anchor!=current[i].Anchor)throw new Exception("Candidate order or geometry changed");
   bool before=ReferenceManualChainPlacements.CanExpandOpening(cells,size,previous,old[i]);
   bool after=ManualChainPlacements.CanExpandOpening(cells,size,previous,current[i]);
   if(before!=after)throw new Exception("Endpoint expansion changed");expansions++;
  }
 }
}
using(var cancelled=new CancellationTokenSource()){
 cancelled.Cancel();try{ManualChainPlacements.Find(new int[36],6,new[]{0,7,14},2,true,cancelled.Token);throw new Exception("Cancellation ignored");}catch(OperationCanceledException){}
}
Console.WriteLine($"PASS {lists} ordered candidate lists and {expansions} endpoint expansion checks across 5x5/6x6/7x7; cancellation preserved.");
internal static class LabGeometry{
 internal static int[] Trace(int width,int start,int end){int dx=end%width-start%width,dy=end/width-start/width;if(start==end||(dx!=0&&dy!=0&&Math.Abs(dx)!=Math.Abs(dy)))return Array.Empty<int>();return Enumerable.Range(0,Math.Max(Math.Abs(dx),Math.Abs(dy))+1).Select(i=>start+i*(Math.Sign(dx)+width*Math.Sign(dy))).ToArray();}
}
''',encoding='utf-8')
 r=subprocess.run(['dotnet','run','--project',str(p/'Check.csproj')],cwd=ROOT,capture_output=True,text=True)
 print(r.stdout)
 if r.returncode:raise RuntimeError(r.stderr)
