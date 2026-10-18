using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class StairCompanionSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/stair-companion-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var image = games[0]; if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Stair companion fixture source mismatch.");
        int cases = 0, selected = 0;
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
            ushort cached = ItemStore.Word(data, 0x4960);
            if (cached != 0) records.Remove(cached);
            var world = new RecoveredOpeningGame(new(data, 0, records, Array.Empty<byte>()), 64, 64, objects);
            var store = new ItemStore(world, image, before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, store, image, handles);
            ItemStore.Put(data, 0x4960, cached);
            ushort actor = levels.DetachStairCompanion(trace.GetProperty("up").GetBoolean());
            if (actor != trace.GetProperty("selected").GetUInt16()) throw new InvalidDataException($"Stair companion case {cases} selected a different creature.");
            if (actor != 0) selected++;
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Stair companion case {cases} data {offset:x4} differs: {data[offset]:x2}/{expectedData[offset]:x2}.");
            var all = store.Records.ToDictionary(entry => entry.Key, entry => entry.Value);
            foreach (var pair in levels.ObjectHandles) all.Add(pair.Value, levels.World.MapObjects[pair.Key]);
            if (levels.FreeObjectHandle != 0) all.Add(levels.FreeObjectHandle, new byte[8]);
            int expectedCount = 0;
            foreach (var record in after.GetProperty("records").EnumerateObject())
            {
                ushort handle = ushort.Parse(record.Name); byte[] expected = Convert.FromHexString(record.Value.GetString()!);
                if (!all.TryGetValue(handle, out var actual) || !expected.SequenceEqual(actual))
                    throw new InvalidDataException($"Stair companion case {cases} record {handle:x4} differs: expected {Convert.ToHexString(expected)}, actual {(actual is null ? "missing" : Convert.ToHexString(actual))}.");
                expectedCount++;
            }
            if (all.Count != expectedCount || store.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Stair companion retained extra records or changed allocation order.");
            cases++;
        }
        if (cases != 256 || selected != 121) throw new InvalidDataException("Stair companion cases missing.");
        Console.WriteLine("PASS stair companions: 256 native cases and 121 detached creatures match direction/species/effect gates, object cleanup/cache, registry removal, every retained heap and unchanged allocation order.");
    }
}
