using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonTrapPopulationSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-trap-population-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var image = games[0]; if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Population fixture source mismatch.");
        int cases = 0, addedTraps = 0, selectedEleven = 0, generatedCases = 0;
        var generatedDepths = new Dictionary<ushort, ushort>();
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!), expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(entry => ushort.Parse(entry.Name), entry => Convert.FromHexString(entry.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle == 0) continue;
                handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle);
            }
            var store = new ItemStore(new(new(data, 0, records, Array.Empty<byte>()), (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects), image, before.GetProperty("nextHandle").GetUInt16());
            uint random = ItemStore.Read32(data, 0x4eb2);
            DungeonTrapPopulationBuilder.Populate(data, store, objects, handles, ref random);
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Dungeon trap case {cases} data {offset:x4} differs: {data[offset]:x2}/{expectedData[offset]:x2}.");
            var all = store.Records.ToDictionary(entry => entry.Key, entry => entry.Value);
            foreach (var pair in handles) all.Add(pair.Value, objects[pair.Key]);
            int expectedCount = 0;
            foreach (var record in after.GetProperty("records").EnumerateObject())
            {
                ushort handle = ushort.Parse(record.Name); byte[] expected = Convert.FromHexString(record.Value.GetString()!);
                if (!all.TryGetValue(handle, out var actual) || !expected.SequenceEqual(actual))
                    throw new InvalidDataException($"Dungeon trap case {cases} record {handle:x4} differs: expected {Convert.ToHexString(expected)}, actual {(actual is null ? "missing" : Convert.ToHexString(actual))}.");
                expectedCount++;
            }
            if (all.Count != expectedCount || store.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Dungeon trap population retained extra records or changed allocation order.");
            int selected = trace.GetProperty("selectedEleven").GetInt32();
            if (!trace.TryGetProperty("isolatedStage", out _))
            {
                ushort level = trace.GetProperty("level").GetUInt16(), depth = ItemStore.Word(data, 0x3d88 + level * 36);
                if (level is < 3 or > 5 || data[0x50a + 11] != 4 || depth >= data[0x50a + 11] || selected != 0)
                    throw new InvalidDataException("Original generated level selected an unreachable type11 trap.");
                generatedDepths[level] = depth; generatedCases++;
            }
            addedTraps += trace.GetProperty("addedTraps").GetInt32(); selectedEleven += selected; cases++;
        }
        var selection = oracle.RootElement.GetProperty("trapdoorSelection");
        if (cases != 40 || addedTraps != 321 || selectedEleven != 8 || generatedCases != 24 ||
            !generatedDepths.OrderBy(pair => pair.Key).SequenceEqual(new[] { new KeyValuePair<ushort, ushort>(3, 1), new(4, 2), new(5, 2) }) ||
            selection.GetProperty("threshold").GetInt32() != 4 || selection.GetProperty("isolatedLevel6Selections").GetInt32() != 5 ||
            selection.GetProperty("isolatedLevel20Selections").GetInt32() != 3)
            throw new InvalidDataException("Dungeon trap cases or type11 reachability evidence changed.");
        Console.WriteLine($"PASS additional dungeon traps: {cases} native stage fixtures, {addedTraps} traps and {selectedEleven} special-level substitutions; generated depths3–5 cannot select type11.");
    }
}
