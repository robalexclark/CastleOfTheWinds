using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonResumeWorldSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-resume-world-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var image = games[0]; if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Dungeon resume fixture source mismatch.");
        int cases = 0, spawned = 0, effectCases = 0; int[] deepLevelCases = new int[11];
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!), expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(entry => ushort.Parse(entry.Name), entry => Convert.FromHexString(entry.Value.GetString()!));
            ushort level = trace.GetProperty("level").GetUInt16();
            if (level is >= 10 and <= 20) deepLevelCases[level - 10]++;
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle == 0) continue;
                handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle);
            }
            var store = new ItemStore(new(new(data, 0, records, Array.Empty<byte>()), (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects), image, before.GetProperty("nextHandle").GetUInt16());
            int previousCount = ItemStore.Word(store.Record(ItemStore.Word(data, 0x4eba)), 0);
            List<string> messages = [];
            string RevealMap(bool wholeLevel)
            {
                int width = ItemStore.Word(data, 0x482), height = ItemStore.Word(data, 0x480);
                MapMappingRules.Reveal(data.AsSpan(0xce2, height * 64 * 3), width, height,
                    new(data[0x4d1d], data[0x4d1c]), image.Data(image.Segments[20]), wholeLevel);
                string template = OriginalTextRecovery.Read(image, 0x69);
                if (template != "You feel %i!") throw new InvalidDataException("Unsupported original map reveal template.");
                return template.Replace("%i", OriginalTextRecovery.Read(image, 0x385), StringComparison.Ordinal);
            }
            DungeonLevelResumeBuilder.Resume(image, data, store, objects, handles, trace.GetProperty("saved").GetUInt32(), messages, revealMap: RevealMap);
            if (trace.TryGetProperty("branchId", out var branchId) && branchId.GetString() is { } branch && branch.StartsWith("world-resume-map-reveal-", StringComparison.Ordinal))
            {
                string expectedMessage = "You feel " + OriginalTextRecovery.Read(image, 0x385) + "!";
                if (!messages.Contains(expectedMessage)) throw new InvalidDataException($"Dungeon resume branch {branch} omitted the native map reveal message.");
            }
            if (trace.TryGetProperty("effectCase", out _)) effectCases++;
            spawned += ItemStore.Word(store.Record(ItemStore.Word(data, 0x4eba)), 0) - previousCount;
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Dungeon resume case {cases} data {offset:x4} differs: {data[offset]:x2}/{expectedData[offset]:x2}.");
            var all = store.Records.ToDictionary(entry => entry.Key, entry => entry.Value);
            foreach (var pair in handles) all.Add(pair.Value, objects[pair.Key]);
            int expectedCount = 0;
            foreach (var record in after.GetProperty("records").EnumerateObject())
            {
                ushort handle = ushort.Parse(record.Name); byte[] expected = Convert.FromHexString(record.Value.GetString()!);
                if (!all.TryGetValue(handle, out var actual) || !expected.SequenceEqual(actual))
                    throw new InvalidDataException($"Dungeon resume case {cases} record {handle:x4} differs: expected {Convert.ToHexString(expected)}, actual {(actual is null ? "missing" : Convert.ToHexString(actual))}.");
                expectedCount++;
            }
            if (all.Count != expectedCount || store.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Dungeon resume retained extra records or changed allocation order.");
            cases++;
        }
        JsonElement guardedState = oracle.RootElement.GetProperty("traces")[0].GetProperty("before");
        byte[] guardedData = Convert.FromHexString(guardedState.GetProperty("data").GetString()!);
        var guardedRecords = guardedState.GetProperty("records").EnumerateObject()
            .ToDictionary(entry => ushort.Parse(entry.Name), entry => Convert.FromHexString(entry.Value.GetString()!));
        var guardedObjects = new Dictionary<byte, byte[]>(); var guardedHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(guardedData, 0x4960 + index * 2);
            if (handle == 0) continue;
            guardedObjects.Add((byte)index, guardedRecords[handle]); guardedHandles.Add((byte)index, handle); guardedRecords.Remove(handle);
        }
        var guardedStore = new ItemStore(new(new(guardedData, 0, guardedRecords, Array.Empty<byte>()),
            (short)ItemStore.Word(guardedData, 0x482), (short)ItemStore.Word(guardedData, 0x480), guardedObjects), image,
            guardedState.GetProperty("nextHandle").GetUInt16());
        ItemStore.Put32(guardedData, 0x3cfa, 6001);
        ItemStore.Put(guardedData, 0x4de0, 5); ItemStore.Put(guardedData, 0x4de2, 0x7f);
        ItemStore.Put(guardedData, 0x4de4, ItemStore.Word(guardedData, 0x4eba));
        byte[] guardedBefore = guardedData.ToArray();
        var guardedRecordsBefore = guardedStore.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { DungeonLevelResumeBuilder.Resume(image, guardedData, guardedStore, guardedObjects, guardedHandles, 1, []); }
        catch (NotSupportedException error) when (error.Message.Contains("world-effect callback", StringComparison.Ordinal)) { refused = true; }
        if (!refused || !guardedData.SequenceEqual(guardedBefore) || guardedRecordsBefore.Count != guardedStore.Records.Count ||
            guardedRecordsBefore.Any(pair => !pair.Value.AsSpan().SequenceEqual(guardedStore.Record(pair.Key))))
            throw new InvalidDataException("Unsupported dungeon-return callback mutated state before refusing.");
        ItemStore.Put(guardedData, 0x4de2, 105); ItemStore.Put(guardedData, 0x4de4, 25);
        guardedBefore = guardedData.ToArray(); refused = false;
        try { DungeonLevelResumeBuilder.Resume(image, guardedData, guardedStore, guardedObjects, guardedHandles, 1, []); }
        catch (NotSupportedException error) when (error.Message.Contains("Teleport requires an active level handler", StringComparison.Ordinal)) { refused = true; }
        if (!refused || !guardedData.SequenceEqual(guardedBefore) || guardedRecordsBefore.Count != guardedStore.Records.Count ||
            guardedRecordsBefore.Any(pair => !pair.Value.AsSpan().SequenceEqual(guardedStore.Record(pair.Key))))
            throw new InvalidDataException("Unowned dungeon-return Teleport mutated state before refusing.");
        ItemStore.Put(guardedData, 0x4de4, 32); guardedBefore = guardedData.ToArray(); refused = false;
        try { DungeonLevelResumeBuilder.Resume(image, guardedData, guardedStore, guardedObjects, guardedHandles, 1, []); }
        catch (NotSupportedException error) when (error.Message.Contains("Create Traps requires an active level handler", StringComparison.Ordinal)) { refused = true; }
        if (!refused || !guardedData.SequenceEqual(guardedBefore) || guardedRecordsBefore.Count != guardedStore.Records.Count ||
            guardedRecordsBefore.Any(pair => !pair.Value.AsSpan().SequenceEqual(guardedStore.Record(pair.Key))))
            throw new InvalidDataException("Unowned dungeon-return Create Traps mutated state before refusing.");
        if (cases != 564 || effectCases != 4 || spawned != 712 || deepLevelCases.Any(count => count != 40)) throw new InvalidDataException("Dungeon resume cases missing.");
        Console.WriteLine($"PASS complete dungeon resume: {cases} native generated-world returns, including active local-effect expiry/countdown and quadrant/whole-map reveal, 40 cases each for levels10–20, and {spawned} replenished creatures match actor healing/clocks, flags, exact globals/map, every retained heap and RNG/allocation order.");
    }
}
