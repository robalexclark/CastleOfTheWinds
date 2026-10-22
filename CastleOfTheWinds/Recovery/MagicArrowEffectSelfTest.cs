using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class MagicArrowEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games, "magic-arrow-effect-episode-1.json.gz", 192, "Magic Arrow effect");
        RunFixture(games, "magic-arrow-population-episode-1.json.gz", 27, "Magic Arrow generated population");
    }

    static void RunFixture(NeImage[] games, string filename, int expectedCount, string label)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", filename));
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
            var target = trace.GetProperty("target");
            if (label == "Magic Arrow generated population" && count == 0)
            {
                byte[] actor = items.Record(trace.GetProperty("actor").GetUInt16()), originalActor = actor.ToArray();
                byte level = data[0x96]; byte[] definitions = EntityDataRecovery.ReadSelectionSegment(games[0]);
                byte unsupported = Enumerable.Range(0, 75).Select(value => (byte)value)
                    .First(value => value is not (6 or 7 or 51) && !EntitySpeciesSelectionRules.IsSelectableAtDepth(level, value, definitions));
                actor[1] = unsupported;
                byte[] beforeRefusal = data.ToArray();
                var recordsBeforeRefusal = items.Records.Concat(levels.ObjectHandles.Select(pair =>
                    new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool refused = false;
                try { levels.ApplyMagicArrow(new(target[0].GetInt16(), target[1].GetInt16())); }
                catch (NotSupportedException error) when (error.Message.Contains("not selected by the recovered dungeon population tables", StringComparison.Ordinal)) { refused = true; }
                var recordsAfterRefusal = items.Records.Concat(levels.ObjectHandles.Select(pair =>
                    new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                if (!refused || !data.SequenceEqual(beforeRefusal) || levels.Messages.Count != 0 ||
                    recordsBeforeRefusal.Count != recordsAfterRefusal.Count || recordsBeforeRefusal.Any(pair =>
                        !recordsAfterRefusal.TryGetValue(pair.Key, out byte[]? raw) || !raw.SequenceEqual(pair.Value)))
                    throw new InvalidDataException("Magic Arrow accepted or mutated a creature outside the recovered level population.");
                originalActor.CopyTo(actor, 0);
            }
            levels.ApplyMagicArrow(new(target[0].GetInt16(), target[1].GetInt16()));
            Check(trace.GetProperty("after"), "completed"); Texts("texts"); count++;

            void Texts(string key)
            {
                if (!levels.Messages.SequenceEqual(trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!)))
                    throw new InvalidDataException($"Magic Arrow case{count} {key} message order differs from native.");
            }
            void Check(JsonElement state, string stage)
            {
                byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0x98, 2), (0x3d84, 2), (0x4be8, 2), (0x4dde, 2), (0x3cf6, 2), (0x32a, 10), (0x830, 2), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eac, 2), (0x4eb2, 10) })
                    if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Magic Arrow case{count} {stage} state{offset:x} differs from native.");
                var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
                if (actual.Count != state.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Magic Arrow heap count differs from native.");
                foreach (var pair in state.GetProperty("records").EnumerateObject())
                    if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"Magic Arrow case{count} {stage} heap record{pair.Name} differs from native.");
            }
        }
        if (count != expectedCount) throw new InvalidDataException($"{label} native cases missing.");
        Console.WriteLine(label == "Magic Arrow generated population"
            ? $"PASS {label}: {count} native level3-5 creature targets, one linked-group hit, exact state/RNG and full heap."
            : $"PASS {label}: {count} native clipping/accuracy/hostility, damage/kill/loot/experience, exact RNG and full heap.");
    }
}
