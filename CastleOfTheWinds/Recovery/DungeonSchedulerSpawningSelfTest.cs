using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonSchedulerSpawningSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, spawned = 0, singles = 0, doubles = 0;
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Dungeon scheduler fixture source mismatch.");
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, games[0], handles);
            var result = levels.AdvanceTurns(trace.GetProperty("elapsed").GetUInt16(), trace.GetProperty("stop").GetBoolean());
            if (result.NativeResult != trace.GetProperty("success").GetBoolean())
                throw new InvalidDataException($"Dungeon scheduler case{count} result/message order differs from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expected[offset]) throw new InvalidDataException($"Dungeon scheduler case{count} state{offset:x4} differs: {data[offset]:x2}/{expected[offset]:x2}.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Dungeon scheduler heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Dungeon scheduler case{count} heap record{pair.Name} differs from native.");
            if (items.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Dungeon scheduler allocation counter differs from native.");
            ushort registry = ItemStore.Word(data, 0x4eba);
            int creatures = registry == 0 ? 0 : ItemStore.Word(items.Record(registry), 0);
            spawned += creatures; if (creatures == 1) singles++; if (creatures == 2) doubles++;
            count++;
        }
        if (count != 96 || spawned != 68 || singles != 28 || doubles != 20) throw new InvalidDataException("Dungeon scheduler cases missing.");
        Console.WriteLine($"PASS live dungeon spawning: {count} native scheduler/calendar/hour/day rollover cases match real creature creation/loot/placement/registry, shared RNG, all globals/map/heaps and allocation order.");
    }
}
