using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

// The native narrative sweep covers every1048:0f08 index; the indices outside the recovered set must keep
// refusing with the documented messages, so what the runtime narrates cannot drift away from that evidence.
public static class EntityMessageBoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        string fixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/entity-messages-unimplemented-episode-1.json.gz"));
        using var file = File.OpenRead(fixture);
        using Stream input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input);
        var seen = new SortedSet<int>(); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            byte[] entity = Convert.FromHexString(before.GetProperty("records").GetProperty(trace.GetProperty("actor").GetUInt16().ToString()).GetString()!);
            int index = trace.GetProperty("descriptorIndex").GetInt32();
            string? refusal = null;
            try { EntityMeleeActions.RequireSupported(data, entity, games[0]); }
            catch (NotSupportedException ex) { refusal = ex.Message; }
            if (refusal is not ("This creature attack needs additional message recovery." or "This creature requires special attack or immunity integration."))
                throw new InvalidDataException($"Native attack index{index} was not refused with a documented message.");
            seen.Add(index); count++;
        }
        if (count == 0) throw new InvalidDataException("Narrative boundary fixture has no cases.");
        foreach (int recovered in new[] { 0, 1, 2, 4, 20, 21, 22, 28, 29, 30, 31, 32, 34 })
            if (seen.Contains(recovered)) throw new InvalidDataException($"Recovered attack index{recovered} is checked in as refused.");
        Console.WriteLine($"PASS creature narrative boundary: all{count} native cases over{seen.Count} unrecovered indices refused with the documented messages.");
    }
}
