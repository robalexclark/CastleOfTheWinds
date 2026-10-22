using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class FloorPickupSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/floor-pickup-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0;
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256)
            throw new InvalidDataException("Floor-pickup fixture source mismatch.");
        ushort playerHandle = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]).Player.InventoryHandle;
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
            var player = new RecoveredStartingPlayer(data, playerHandle, records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            ushort? nextHandle = before.TryGetProperty("nextHandle", out var next) ? next.GetUInt16() : null;
            var items = new ItemStore(world, games[0], nextHandle); var levels = new LevelWorld(world, items, games[0], handles);
            if (count == 8)
            {
                byte index = data[0xce4 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3];
                ushort root = ItemStore.Word(world.MapObjects[index], 2), armor = items.Contents(root).First(handle => items.Record(handle)[0] == 7);
                byte original = items.Record(armor)[9]; items.Record(armor)[9] |= 128;
                byte[] guarded = data.ToArray(); var owned = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                var placed = levels.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool rejected = false; try { levels.PickupFloor(); } catch (NotSupportedException) { rejected = true; }
                if (!rejected || !data.SequenceEqual(guarded) || owned.Count != items.Records.Count || owned.Any(pair => !pair.Value.SequenceEqual(items.Record(pair.Key))) || placed.Count != levels.World.MapObjects.Count || placed.Any(pair => !levels.World.MapObjects.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
                    throw new InvalidDataException("Unsupported mixed-pile pickup partially mutated state.");
                items.Record(armor)[9] = original;
            }
            var texts = levels.PickupFloor();
            if (!texts.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!))) throw new InvalidDataException($"Pickup case{count} text differs: {string.Join(" | ", texts)}.");
            if (trace.TryGetProperty("name", out var caseName) && caseName.GetString() is "purse auto-insert" or "new purse collected before existing floor coin" or "floor coin precedes new purse")
                _ = items.Wallet();
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            if (after.TryGetProperty("nextHandle", out var expectedHandle) && items.NextHandle != expectedHandle.GetUInt16())
                throw new InvalidDataException($"Pickup case{count} allocation position differs from native.");
            foreach (var (offset, length) in new (int, int)[] { (0x12, 4), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4d18, 2), (0x4c62, 4), (0x4c52, 7), (0x4cfc, 18), (0x4d1c, 4), (0x4eb2, 4), (0x4eb6, 2) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Pickup case{count} data{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            var wanted = after.GetProperty("records");
            if (actual.Count != wanted.EnumerateObject().Count()) throw new InvalidDataException($"Pickup case{count} heap ownership count differs.");
            foreach (var pair in wanted.EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Pickup case{count} record{pair.Name} differs.");
            count++;
        }
        Console.WriteLine($"PASS floor pickup: {count} complete native Get commands match messages, container insertion/nesting, admission/restore, coin credit, every heap record, cleanup and zero elapsed time.");
    }
}
