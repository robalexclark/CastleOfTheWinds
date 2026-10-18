using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ShieldSchedulerSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shield-scheduler-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0;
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
            if (count == 0)
            {
                ushort original = ItemStore.Word(data, 0x4e20); ItemStore.Put(data, 0x4e20, 4);
                byte[] guarded = data.ToArray(); bool rejected = false;
                try { levels.AdvanceTurns(50); } catch (NotSupportedException) { rejected = true; }
                if (!rejected || !data.SequenceEqual(guarded)) throw new InvalidDataException("Unsupported active expiry partially advanced time/state.");
                ItemStore.Put(data, 0x4e20, original);
            }
            var result = levels.AdvanceTurns(trace.GetProperty("elapsed").GetUInt16(), trace.GetProperty("stop").GetBoolean());
            if (result.NativeResult != trace.GetProperty("success").GetBoolean() || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Shield scheduler case{count} result/message order differs from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eb2, 10), (0x504, 6) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Shield scheduler case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Shield scheduler heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Shield scheduler case{count} heap record{pair.Name} differs from native.");
            if (items.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Shield scheduler allocation counter differs from native.");
            count++;
        }
        if (count != 72) throw new InvalidDataException("Shield scheduler cases missing.");
        Console.WriteLine($"PASS live Shield expiry: {count} complete native scheduler/calendar/result/message/defense/heap cases, plus unsupported-effect rejection before mutation.");
    }
}
