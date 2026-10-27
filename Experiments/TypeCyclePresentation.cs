using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Bomome.Bouquet.Domain;

// A bijective palette change preserves every legal cut and dependency.
internal static class TypeCyclePresentation
{
    internal static void Apply(JsonObject board,bool same,int seed,int node)
    {
        board["sameTypeCycle"]=same;
        if(same)return;
        var cells=board["cells"].Deserialize<int[]>();
        var types=cells.Where(v=>v>0).Distinct().OrderBy(v=>v).ToArray();
        var shuffled=(int[])types.Clone();var random=new Random(unchecked(seed*397^node*104729^7817));
        for(int i=shuffled.Length-1;i>0;i--){int j=random.Next(i+1);(shuffled[i],shuffled[j])=(shuffled[j],shuffled[i]);}
        var map=types.Zip(shuffled).ToDictionary(p=>p.First,p=>p.Second);
        int Remap(int value)=>value==0?0:map[value];
        board["cells"]=JsonSerializer.SerializeToNode(cells.Select(Remap).ToArray());
        if(board["generationHistory"]?["frames"] is JsonArray frames)
            foreach(var frame in frames){
                if(frame["cells"] is JsonArray values)frame["cells"]=JsonSerializer.SerializeToNode(values.Select(v=>Remap(v.GetValue<int>())).ToArray());
                if(frame["label"] is JsonValue label)frame["label"]=Regex.Replace(label.GetValue<string>(),@"type (\d+)",m=>"type "+Remap(int.Parse(m.Groups[1].Value)));
            }
        if(board["islandFillers"]?["pairs"] is JsonArray pairs)foreach(var pair in pairs)pair["type"]=Remap(pair["type"].GetValue<int>());
        if(board["finalPair"]?["applied"]?.GetValue<bool>()==true)board["finalPair"]["type"]=Remap(board["finalPair"]["type"].GetValue<int>());
        if(board["pocketFillers"]?["groups"] is JsonArray pocketGroups)foreach(var group in pocketGroups)group["type"]=Remap(group["type"].GetValue<int>());
        var cuts=board["solution"].AsArray().Select(c=>new BoardCut(c["start"].GetValue<int>(),c["end"].GetValue<int>())).ToArray();
        board["analysis"]=JsonSerializer.SerializeToNode(LabGeometry.Analyze(board["cells"].Deserialize<int[]>(),board["width"].GetValue<int>(),cuts),BoardStore.Json);
    }
}
