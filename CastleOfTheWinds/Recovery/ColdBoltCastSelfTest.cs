using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ColdBoltCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games, "cold-bolt-cast-episode-1.json.gz", 7, 230, "Cold Bolt");
        RunFixture(games, "spell13-cast-episode-1.json.gz", 13, 230, "Cold Ball");
        RunFixture(games, "fire-bolt-cast-episode-1.json.gz", 15, 226, "Fire Bolt");
        RunFixture(games, "spell16-cast-episode-1.json.gz", 16, 234, "Lightning Bolt");
    }

    static void RunFixture(NeImage[] games, string fixture, int spellIndex, int iconBase, string spellName)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixture));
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
            bool accepted = spellIndex switch
            {
                7 => levels.BeginColdBoltSpell(trace.GetProperty("proceed").GetBoolean()),
                13 => levels.BeginColdBallSpell(trace.GetProperty("proceed").GetBoolean()),
                15 => levels.BeginFireBoltSpell(trace.GetProperty("proceed").GetBoolean()),
                16 => levels.BeginLightningBoltSpell(trace.GetProperty("proceed").GetBoolean()),
                _ => throw new ArgumentOutOfRangeException(nameof(spellIndex))
            };
            if (accepted != (trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean())) throw new InvalidDataException($"{spellName} acceptance differs from native.");
            Check(trace.GetProperty("pending"), "pending");
            Texts("entryTexts");
            bool hasTarget = spellIndex switch { 7 => levels.HasColdBoltTarget, 13 => levels.HasColdBallTarget, 15 => levels.HasFireBoltTarget, 16 => levels.HasLightningBoltTarget, _ => false };
            if (hasTarget)
            {
                int index = 0;
                foreach (var target in new[] { new MapPosition(-1, 0), new MapPosition(48, 0), new MapPosition(0, -1), new MapPosition(0, 40) })
                {
                    bool rejected = false;
                    try
                    {
                        if (spellIndex == 7) levels.CompleteColdBoltTarget(target, (_, finish) => finish());
                        else if (spellIndex == 13) levels.CompleteColdBallTarget(target, (_, finish) => finish());
                        else if (spellIndex == 15) levels.CompleteFireBoltTarget(target, (_, finish) => finish());
                        else levels.CompleteLightningBoltTarget(target, (_, finish) => finish());
                    }
                    catch (ArgumentOutOfRangeException) { rejected = true; }
                    var attempt = trace.GetProperty("invalid")[index++];
                    if (!rejected || attempt.GetProperty("beeps").GetInt32() != 1 || attempt.GetProperty("captures").GetArrayLength() != 0 ||
                        !(spellIndex == 7 ? levels.HasColdBoltTarget : spellIndex == 13 ? levels.HasColdBallTarget : spellIndex == 15 ? levels.HasFireBoltTarget : levels.HasLightningBoltTarget))
                        throw new InvalidDataException($"Invalid {spellName} click did not preserve capture/target state.");
                    Check(attempt.GetProperty("after"), "invalid target"); invalid++;
                }
                if (trace.GetProperty("canceled").GetBoolean()) { if (spellIndex == 7) levels.CancelColdBoltTarget(); else if (spellIndex == 13) levels.CancelColdBallTarget(); else if (spellIndex == 15) levels.CancelFireBoltTarget(); else levels.CancelLightningBoltTarget(); cancellations++; }
                else
                {
                    var target = trace.GetProperty("target");
                    byte[] pendingData = data.ToArray();
                    var pendingRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                        .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                    Action? complete = null;
                    Action<ProjectileAnimation, Action> animate = (animation, finish) =>
                    {
                        if (animation.Pixels.Length == 0 || animation.Icon < iconBase || animation.Icon > iconBase + 3 || complete is not null) throw new InvalidDataException($"{spellName} animation callback differs.");
                        foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x3cfa, 4), (0x4ce6, 0xf8), (0x4eb2, 10) })
                            if (!data.AsSpan(offset, length).SequenceEqual(pendingData.AsSpan(offset, length))) throw new InvalidDataException($"{spellName} applied damage/time/RNG before projectile completion.");
                        foreach (var pair in items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))))
                            if (!pendingRecords[pair.Key].SequenceEqual(pair.Value)) throw new InvalidDataException($"{spellName} changed an owned record before animation finished.");
                        complete = finish; animations++;
                    };
                    var point = new MapPosition(target[0].GetInt16(), target[1].GetInt16());
                    if (spellIndex == 7) levels.CompleteColdBoltTarget(point, animate); else if (spellIndex == 13) levels.CompleteColdBallTarget(point, animate); else if (spellIndex == 15) levels.CompleteFireBoltTarget(point, animate); else levels.CompleteLightningBoltTarget(point, animate);
                    complete?.Invoke(); targets++;
                }
            }
            foreach (var pause in trace.GetProperty("pauses").EnumerateArray())
            {
                if (!levels.HasSpellChoice) throw new InvalidDataException($"{spellName} did not pause for spell learning.");
                Check(pause.GetProperty("state"), "learning pause");
                if (!levels.Messages.SequenceEqual(pause.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!))) throw new InvalidDataException($"{spellName} learning-pause message order differs.");
                levels.ChooseLevelUpSpell(pause.GetProperty("choice").GetInt32());
            }
            if (levels.HasSpellChoice) throw new InvalidDataException($"{spellName} learning continuation did not finish.");
            Check(trace.GetProperty("after"), "completed"); Texts("texts"); count++;

            void Texts(string key)
            {
                if (!levels.Messages.SequenceEqual(trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!)))
                    throw new InvalidDataException($"{spellName} case{count} {key} message order differs from native: [{string.Join(" | ", levels.Messages)}] / [{string.Join(" | ", trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!))}].");
            }
            void Check(JsonElement state, string stage)
            {
                byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0x98, 2), (0x32a, 10), (0x830, 2), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eac, 2), (0x4eb2, 10) })
                    if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"{spellName} case{count} {stage} state{offset:x} differs from native.");
                var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
                if (actual.Count != state.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException($"{spellName} heap count differs from native.");
                foreach (var pair in state.GetProperty("records").EnumerateObject())
                    if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"{spellName} case{count} {stage} heap record{pair.Name} differs from native.");
            }
        }
        if (count != 96) throw new InvalidDataException($"{spellName} cast cases missing.");
        Console.WriteLine($"PASS {spellName} cast engine: {count} native entry/overdraw/phase/cursor states, {invalid} invalid clicks, {targets} complete targets and {cancellations} Escape cancellations, kill/learning continuations, {animations} deferred projectile callbacks, time/RNG/messages and full heap.");
    }
}
