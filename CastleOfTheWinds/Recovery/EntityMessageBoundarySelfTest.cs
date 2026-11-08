using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

// The native narrative sweep covers every1048:0f08 index and1090:224c arm; the traces the runtime does not
// reproduce must keep refusing with the documented messages, and the replayed fixture must hold exactly the
// complementary traces, so what the runtime narrates cannot drift away from that evidence.
public static class EntityMessageBoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        using var refusedFile = ReadArchive(Path.Combine(folder, "entity-messages-unimplemented-episode-1.json.gz"));
        using var oracle = JsonDocument.Parse(refusedFile);
        var seen = new SortedSet<int>(); var traces = new HashSet<string>(); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            byte[] entity = Convert.FromHexString(before.GetProperty("records").GetProperty(trace.GetProperty("actor").GetUInt16().ToString()).GetString()!);
            int index = trace.GetProperty("descriptorIndex").GetInt32();
            string key = $"{trace.GetProperty("actor").GetUInt16()}:{index}:{trace.GetProperty("repeats").GetInt32()}";
            string? refusal = null;
            try { EntityMeleeActions.RequireSupported(data, entity, games[0]); }
            catch (NotSupportedException ex) { refusal = ex.Message; }
            if (refusal is not ("This creature attack needs additional message recovery." or "This creature requires special attack or immunity integration."))
                throw new InvalidDataException($"Native attack index{index} was not refused with a documented message (kind{entity[35]}, flags{entity[34]}, refusal={refusal ?? "none"}).");
            traces.Add(key); seen.Add(index); count++;
        }
        using var recoveredFile = ReadArchive(Path.Combine(folder, "entity-messages-melee-episode-1.json.gz"));
        using var recovered = JsonDocument.Parse(recoveredFile);
        foreach (var trace in recovered.RootElement.GetProperty("traces").EnumerateArray())
        {
            int index = trace.GetProperty("descriptorIndex").GetInt32();
            string key = $"{trace.GetProperty("actor").GetUInt16()}:{index}:{trace.GetProperty("repeats").GetInt32()}";
            if (!traces.Add(key)) throw new InvalidDataException($"Narrative trace{key} is checked in as both recovered and refused.");
            seen.Add(index);
        }
        if (seen.Count != 36) throw new InvalidDataException("Narrative sweep fixtures must cover all36 original descriptor indices.");
        byte[] invalidData = new byte[0x6000], invalidEntity = new byte[38]; invalidEntity[18] = 1; invalidEntity[35] = 74;
        bool refused = false;
        try { EntityMeleeActions.RequireSupported(invalidData, invalidEntity, games[0]); }
        catch (NotSupportedException ex) when (ex.Message == "This creature attack needs additional message recovery.") { refused = true; }
        if (!refused || invalidData.Any(value => value != 0) || invalidEntity[35] != 74)
            throw new InvalidDataException("An out-of-range creature descriptor did not refuse before mutation.");
        Console.WriteLine($"PASS creature narrative boundary: {count} native refusals; all36 native indices have fixtures and out-of-range indices refuse.");
    }

    static Stream ReadArchive(string path) => new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
}
