using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonPopulationCombinedSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var image = games[0]; if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Population fixture source mismatch.");
        int cases = 0, spawned = 0, traps = 0;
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
            DungeonItemPopulationBuilder.Populate(image, data, store, objects, handles, ref random);
            DungeonCreaturePopulationBuilder.Populate(image, data, store, objects, handles, ref random);
            DungeonTrapPopulationBuilder.Populate(data, store, objects, handles, ref random);
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Combined population case {cases} data {offset:x4} differs: {data[offset]:x2}/{expectedData[offset]:x2}.");
            var all = store.Records.ToDictionary(entry => entry.Key, entry => entry.Value);
            foreach (var pair in handles) all.Add(pair.Value, objects[pair.Key]);
            int expectedCount = 0;
            foreach (var record in after.GetProperty("records").EnumerateObject())
            {
                ushort handle = ushort.Parse(record.Name); byte[] expected = Convert.FromHexString(record.Value.GetString()!);
                if (!all.TryGetValue(handle, out var actual) || !expected.SequenceEqual(actual))
                    throw new InvalidDataException($"Combined population case {cases} record {handle:x4} differs: expected {Convert.ToHexString(expected)}, actual {(actual is null ? "missing" : Convert.ToHexString(actual))}.");
                expectedCount++;
            }
            if (all.Count != expectedCount || store.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Combined population retained extra records or changed allocation order.");
            spawned += ItemStore.Word(all[ItemStore.Word(data, 0x4eba)], 0); traps += trace.GetProperty("addedTraps").GetInt32(); cases++;
        }
        if (cases != 24 || spawned != 261 || traps != 154) throw new InvalidDataException("Combined population cases missing.");
        Console.WriteLine("PASS combined dungeon population: 24 native generated maps, 261 creatures, 154 additional traps, exact globals/map/table, all retained item/creature/loot heaps, registration, allocation order and shared RNG.");
    }
}
