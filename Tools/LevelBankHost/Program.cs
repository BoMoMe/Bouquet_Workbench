using System.Text.Json;
using System.Text.Json.Nodes;
using Bomome.Bouquet.Generation;
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){IncludeFields=true};
string line;
while((line=Console.ReadLine())!=null){
 try{
  var input=JsonSerializer.Deserialize<Input>(line,json);
  var board=ManualGenerator.Generate(input.Seed,1,input.Tuning,input.Manual,CancellationToken.None);
  Console.WriteLine(board.ToJsonString(new JsonSerializerOptions{WriteIndented=false}));
 }catch(Exception e){Console.WriteLine(JsonSerializer.Serialize(new{error=e.Message,errorType=e.GetType().Name}));}
}
record Input(int Seed,GenerationTuning Tuning,ManualOptions Manual);
