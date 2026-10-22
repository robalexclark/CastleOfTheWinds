using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ShieldQueueSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shield-queue-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16());
            string[] texts = [];
            if (trace.GetProperty("kind").GetString() == "insert") PlayerExpiryQueue.Insert(data, items, trace.GetProperty("elapsed").GetUInt16());
            else if (trace.GetProperty("kind").GetString() == "insertDetectMonsters") PlayerExpiryQueue.InsertDetectMonsters(data, items, 30);
            else if (trace.GetProperty("kind").GetString() == "insertLevitation") PlayerExpiryQueue.InsertLevitation(data, items, 30);
            else texts = PlayerExpiryQueue.Advance(data, items, games[0], trace.GetProperty("elapsed").GetUInt16());
            if (!texts.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!))) throw new InvalidDataException($"Shield queue case{count} messages differ from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x504, 6), (0x3cfa, 4), (0x492e, 2), (0x4942, 2), (0x4c52, 7), (0x4ce6, 2), (0x4ce8, 0xf6), (0x4e1e, 10), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Shield queue case{count} state{offset:x} differs from native.");
            var actual = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in objects) actual.Add(ItemStore.Word(data, 0x4960 + pair.Key * 2), pair.Value);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Shield queue heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"Shield queue case{count} heap record{pair.Name} differs from native.");
            if (items.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Shield queue allocation counter differs from native.");
            count++;
        }
        if (count != 259) throw new InvalidDataException("Player expiry queue cases missing.");
        Console.WriteLine($"PASS player expiry storage: {count} native inserts/advances, relative/tied order, capacity/spare bytes, release, Shield defense, Levitation/Detect Monsters counters and messages.");
    }
}
