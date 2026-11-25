using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ShieldCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shield-cast-episode-1.json.gz"));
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
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16()); var levels = new LevelWorld(world, items, games[0], handles);
            if (count == 0)
            {
                foreach (var (offset, value) in new (int, byte)[] { (0x67a, 0xff), (0x67a, 0xfe), (0x4eb6, 4), (0x504, 1) })
                {
                    byte original = data[offset]; data[offset] = value; byte[] guarded = data.ToArray(); bool rejected = false;
                    try { levels.BeginShieldSpell(true, _ => throw new InvalidDataException("Rejected cast animated.")); }
                    catch (Exception error) when (error is ArgumentException or NotSupportedException) { rejected = true; }
                    if (!rejected || !data.SequenceEqual(guarded)) throw new InvalidDataException("Unsupported Shield cast mutated state.");
                    data[offset] = original;
                }
                Action restore = levels.CaptureRollback();
                try
                {
                    // Native00e4 reads the live duration operand; retain this exact former51 input.
                    data[0x67c] = 51; uint clock = ItemStore.Read32(data, 0x3cfa);
                    ushort elapsed = SpellCastingRules.ScaleDuration(ItemStore.Word(data, 0x67c), ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
                    if (!levels.BeginShieldSpell(true, finish =>
                        {
                            if (ItemStore.Read32(data, 0x3cfa) != clock) throw new InvalidDataException("Short Shield cast charged before its effect.");
                            finish();
                        }) || ItemStore.Word(data, 0x67c) != 51 || data[0x4eb6] == 1 && ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed))
                        throw new InvalidDataException("Live Shield duration51 was not accepted with post-effect time.");
                }
                finally { restore(); }
            }
            int reads = 0; List<SpellAnimationPoint> drawn = [];
            bool accepted = levels.BeginShieldSpell(trace.GetProperty("proceed").GetBoolean(), finish =>
            {
                int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32(); reads++;
                uint random = ItemStore.Read32(data, 0x4eb2);
                short x = unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32));
                short y = unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32));
                do
                {
                    drawn.AddRange(SpellAnimationRules.Batch(false, x, y, ref random)); reads++;
                } while (SpellAnimationRules.Continue(start, (start + (reads - 1) * step) % 8640000));
                ItemStore.Put32(data, 0x4eb2, random); finish();
            });
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || reads != trace.GetProperty("clockReads").GetInt32() || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Shield cast case{count} acceptance/animation/message order differs from native.");
            var pixels = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 20).ToArray();
            if (pixels.Length != drawn.Count || drawn.Where((point, i) => point.X != pixels[i][2].GetInt32() || point.Y != pixels[i][1].GetInt32()).Any())
                throw new InvalidDataException($"Shield cast case{count} animation points differ from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Shield cast case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Shield cast heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Shield cast case{count} heap record{pair.Name} differs from native.");
            if (items.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Shield cast allocation counter differs from native.");
            count++;
        }
        if (count != 96) throw new InvalidDataException("Shield cast cases missing.");
        Console.WriteLine($"PASS complete Shield cast engine: {count} native cancellation/overdraw/death, animation/RNG, stack limit/bonus/expiry, scheduler/calendar and full heap cases.");
    }
}
