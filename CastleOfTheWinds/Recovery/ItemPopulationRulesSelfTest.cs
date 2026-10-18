using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ItemPopulationRulesSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/item-population-rules-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        ushort[] thresholds = ItemDataRecovery.ReadCategoryThresholds(games[0]); int selections = 0, counts = 0;
        if (!thresholds.SequenceEqual(oracle.RootElement.GetProperty("thresholds").EnumerateArray().Select(value => value.GetUInt16()))) throw new InvalidDataException("Item category limits differ from native.");
        foreach (var trace in oracle.RootElement.GetProperty("selections").EnumerateArray())
        {
            uint random = trace[3].GetUInt32(); var selected = ItemFactorySelectionRules.Select(trace[1].GetUInt16(), trace[2].GetUInt16(), trace[0].GetUInt16(), thresholds, ref random);
            if (selected != (trace[4].GetUInt16(), trace[5].GetUInt16()) || random != trace[6].GetUInt32()) throw new InvalidDataException($"Item category/subtype/RNG case{selections} differs from native.");
            selections++;
        }
        foreach (var trace in oracle.RootElement.GetProperty("counts").EnumerateArray())
        {
            var result = DungeonItemPopulationRules.Counts(trace[0].GetUInt16(), trace[1].GetUInt16(), trace[2].GetUInt16());
            if (result != (trace[3].GetInt32(), trace[4].GetInt32())) throw new InvalidDataException($"Dungeon item population count{counts} differs from native.");
            counts++;
        }
        if (selections != 8192 || counts != 8192) throw new InvalidDataException("Item population rule cases missing.");
        Console.WriteLine($"PASS item population rules: {selections} native category/subtype/RNG choices and {counts} regular/coin count cases, level substitutions and16-bit clamp boundaries.");
    }
}
