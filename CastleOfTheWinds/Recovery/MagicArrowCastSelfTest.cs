using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class MagicArrowCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/magic-arrow-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, targets = 0, cancellations = 0, invalid = 0, animations = 0;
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
            bool accepted = levels.BeginMagicArrowSpell(trace.GetProperty("proceed").GetBoolean());
            if (accepted != (trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean())) throw new InvalidDataException("Magic Arrow acceptance differs from native.");
            Check(trace.GetProperty("pending"), "pending");
            Texts("entryTexts");
            if (levels.HasMagicArrowTarget)
            {
                int index = 0;
                foreach (var target in new[] { new MapPosition(-1, 0), new MapPosition(48, 0), new MapPosition(0, -1), new MapPosition(0, 40) })
                {
                    bool rejected = false; try { levels.CompleteMagicArrowTarget(target, (_, finish) => finish()); } catch (ArgumentOutOfRangeException) { rejected = true; }
                    var attempt = trace.GetProperty("invalid")[index++];
                    if (!rejected || attempt.GetProperty("beeps").GetInt32() != 1 || attempt.GetProperty("captures").GetArrayLength() != 0 || !levels.HasMagicArrowTarget)
                        throw new InvalidDataException("Invalid Magic Arrow click did not preserve capture/target state.");
                    Check(attempt.GetProperty("after"), "invalid target"); invalid++;
                }
                if (trace.GetProperty("canceled").GetBoolean()) { levels.CancelMagicArrowTarget(); cancellations++; }
                else
                {
                    var target = trace.GetProperty("target");
                    byte[] pendingData = data.ToArray();
                    var pendingRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                        .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                    Action? complete = null;
                    levels.CompleteMagicArrowTarget(new(target[0].GetInt16(), target[1].GetInt16()), (animation, finish) =>
                    {
                        if (animation.Pixels.Length == 0 || animation.Icon is < 238 or > 241 || complete is not null) throw new InvalidDataException("Magic Arrow animation callback differs.");
                        foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x3cfa, 4), (0x4ce6, 0xf8), (0x4eb2, 10) })
                            if (!data.AsSpan(offset, length).SequenceEqual(pendingData.AsSpan(offset, length))) throw new InvalidDataException("Magic Arrow applied damage/time/RNG before projectile completion.");
                        foreach (var pair in items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))))
                            if (!pendingRecords[pair.Key].SequenceEqual(pair.Value)) throw new InvalidDataException("Magic Arrow changed an owned record before animation finished.");
                        complete = finish; animations++;
                    });
                    complete?.Invoke(); targets++;
                }
            }
            foreach (var pause in trace.GetProperty("pauses").EnumerateArray())
            {
                if (!levels.HasSpellChoice) throw new InvalidDataException("Magic Arrow did not pause for spell learning.");
                Check(pause.GetProperty("state"), "learning pause");
                if (!levels.Messages.SequenceEqual(pause.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!))) throw new InvalidDataException("Magic Arrow learning-pause message order differs.");
                levels.ChooseLevelUpSpell(pause.GetProperty("choice").GetInt32());
            }
            if (levels.HasSpellChoice) throw new InvalidDataException("Magic Arrow learning continuation did not finish.");
            Check(trace.GetProperty("after"), "completed"); Texts("texts"); count++;

            void Texts(string key)
            {
                if (!levels.Messages.SequenceEqual(trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!)))
                    throw new InvalidDataException($"Magic Arrow case{count} {key} message order differs from native.");
            }
            void Check(JsonElement state, string stage)
            {
                byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0x98, 2), (0x32a, 10), (0x830, 2), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eac, 2), (0x4eb2, 10) })
                    if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Magic Arrow case{count} {stage} state{offset:x} differs from native.");
                var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
                if (actual.Count != state.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Magic Arrow heap count differs from native.");
                foreach (var pair in state.GetProperty("records").EnumerateObject())
                    if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"Magic Arrow case{count} {stage} heap record{pair.Name} differs from native.");
            }
        }
        if (count != 96) throw new InvalidDataException("Magic Arrow cast cases missing.");
        Console.WriteLine($"PASS Magic Arrow cast engine: {count} native entry/overdraw/phase/cursor states, {invalid} invalid clicks, {targets} complete targets and {cancellations} Escape cancellations, kill/learning continuations, {animations} deferred projectile callbacks, time/RNG/messages and full heap.");
    }
}
