using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using Bomome.Bouquet.Generation;

public static partial class Program
{
    private sealed record Request(int Seed, int Node, GenerationTuning Tuning, ManualOptions Manual);

    public static void Main() {}

    [JSExport]
    public static string Generate(string json)
    {
        try
        {
            var request = JsonSerializer.Deserialize<Request>(json, BoardStore.Json);
            var result = ManualGenerator.Generate(request.Seed, request.Node, request.Tuning, request.Manual, CancellationToken.None);
            return new System.Text.Json.Nodes.JsonObject
            {
                ["cells"] = result["cells"]?.DeepClone(),
                ["pivots"] = result["pivots"]?.DeepClone(),
                ["pivotMode"] = result["pivotMode"]?.DeepClone(),
                ["solution"] = result["solution"]?.DeepClone(),
                ["certified"] = result["certified"]?.DeepClone(),
                ["diagnostic"] = result["diagnostic"]?.DeepClone(),
                ["id"] = $"mg-{request.Tuning.BoardSize}-{request.Seed}-{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(json)))[..16]}"
            }.ToJsonString();
        }
        catch (ArgumentException error)
        {
            return JsonSerializer.Serialize(new { error = error.Message });
        }
    }
}
