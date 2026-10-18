using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class HealingCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/healing-cast-episode-1.json.gz"));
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
            var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0], handles);
            if (count == 0)
            {
                foreach (var (offset, value) in new (int, byte)[] { (0x63e, 0xff), (0x63e, 0xfe), (0x4eb6, 4), (0x640, 51), (0x504, 1) })
                {
                    byte original = data[offset]; data[offset] = value; byte[] guarded = data.ToArray(); bool rejected = false;
                    try { levels.CastHealingSpell(true, () => throw new InvalidDataException("Rejected cast animated.")); }
                    catch (Exception error) when (error is ArgumentException or NotSupportedException) { rejected = true; }
                    if (!rejected || !data.SequenceEqual(guarded)) throw new InvalidDataException("Unsupported healing cast mutated state.");
                    data[offset] = original;
                }
            }
            int reads = 0; List<SpellAnimationPoint> drawn = [];
            bool accepted = levels.CastHealingSpell(trace.GetProperty("proceed").GetBoolean(), () =>
            {
                int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32(); reads++;
                uint random = ItemStore.Read32(data, 0x4eb2);
                short x = unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32));
                short y = unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32));
                do
                {
                    drawn.AddRange(SpellAnimationRules.Batch(true, x, y, ref random)); reads++;
                } while (SpellAnimationRules.Continue(start, (start + (reads - 1) * step) % 8640000));
                ItemStore.Put32(data, 0x4eb2, random);
            });
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || reads != trace.GetProperty("clockReads").GetInt32() || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Healing cast case{count} acceptance/animation/message order differs from native.");
            var pixels = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 31).ToArray();
            if (pixels.Length != drawn.Count || drawn.Where((point, i) => point.X != pixels[i][4].GetInt32() || point.Y != pixels[i][3].GetInt32()).Any())
                throw new InvalidDataException($"Healing cast case{count} animation points differ from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce8, 0xf6), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Healing cast case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Healing cast heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Healing cast case{count} heap record{pair.Name} differs from native.");
            count++;
        }
        if (count != 72) throw new InvalidDataException("Healing cast cases missing.");
        Console.WriteLine($"PASS complete healing cast engine: {count} native cancellation/overdraw/death, animation/RNG, healing, scheduler/calendar and full heap cases.");
    }
}
