using System.Text.Json;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityLiveMovementSelfTest
{
    public static void Run(NeImage[] games)
    {
        string deathFixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/death-text-oracle-episode-1.json"));
        using (var deathOracle = JsonDocument.Parse(File.ReadAllText(deathFixture)))
        {
            var rows = deathOracle.RootElement.GetProperty("rows");
            if (rows.GetArrayLength() != 51) throw new InvalidDataException("Death-text fixture must cover all51 original templates.");
            foreach (var row in rows.EnumerateArray())
                if (DeathTextRecovery.ReadCreatureReason(games[0], row.GetProperty("species").GetByte()) != row.GetProperty("reason").GetString())
                    throw new InvalidDataException($"Original creature death text differs for species{row.GetProperty("species")}.");
            foreach (var row in deathOracle.RootElement.GetProperty("subjects").EnumerateArray())
                if (DeathTextRecovery.ReadReason(games[0], (ushort)row.GetProperty("subject").GetInt32()) != row.GetProperty("reason").GetString())
                    throw new InvalidDataException($"Original effect death text differs for subject{row.GetProperty("subject")}.");
        }
        Console.WriteLine("PASS creature death text: all51 native creature names, effect subject texts, determiners and reasons match.");
        RunFixture(games, "entity-live-movement-episode-1.json", "movement");
        RunFixture(games, "entity-direction-movement-episode-1.json", "direction movement");
        RunFixture(games, "entity-door-movement-episode-1.json", "door movement");
        RunFixture(games, "entity-melee-episode-1.json.gz", "melee");
        RunFixture(games, "entity-messages-melee-episode-1.json.gz", "melee messages");
        RunFixture(games, "entity-life-drain-melee-episode-1.json.gz", "life drain melee");
        RunFixture(games, "entity-messages-lethal-melee-episode-1.json.gz", "lethal melee messages");
        RunFixture(games, "entity-lethal-melee-episode-1.json.gz", "lethal melee");
        RunFixture(games, "entity-hrungnir-episode-1.json.gz", "hrungnir");
        RunFixture(games, "entity-odd-descriptor-episode-1.json.gz", "odd descriptor");
        RunFixture(games, "entity-gruesome-troll-episode-1.json.gz", "gruesome troll");
        RunFixture(games, "entity-giant-bat-episode-1.json.gz", "giant bat");
        RunFixture(games, "entity-manticore-episode-1.json.gz", "manticore");
        RunFixture(games, "entity-glob-handler-episode-1.json.gz", "glob");
        RunFixture(games, "entity-thief-handler-episode-1.json.gz", "thief");
        RunFixture(games, "player-bump-episode-1.json.gz", "player bump");
        RunFixture(games, "player-encounter-dispatch-episode-1.json.gz", "player encounter");
        RunFixture(games, "player-encounter-level-up-episode-1.json.gz", "player encounter level-up");
        RunFixture(games, "player-kill-episode-1.json.gz", "player kill");
        RunFixture(games, "player-level-up-kill-episode-1.json.gz", "player level-up kill");
        RunFixture(games, "player-floor-loot-kill-episode-1.json.gz", "player floor loot kill");
        RunFixture(games, "player-floor-full-kill-episode-1.json.gz", "player full floor kill");
        RunFixture(games, "live-scheduler-episode-1.json.gz", "scheduler");
    }
    static void RunFixture(NeImage[] games, string filename, string label)
    {
        string fixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", filename));
        using var file = File.OpenRead(fixture);
        using Stream input = filename.EndsWith(".gz") ? new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress) : file;
        using var oracle = JsonDocument.Parse(input); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]).Player.InventoryHandle, records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var store = new ItemStore(world, games[0], before.TryGetProperty("nextHandle", out var nextHandle) ? nextHandle.GetUInt16() : null); var levels = new LevelWorld(world, store, games[0], handles);
            void CheckState(JsonElement expected)
            {
                if (expected.TryGetProperty("nextHandle", out var expectedHandle) && store.NextHandle != expectedHandle.GetUInt16())
                    throw new InvalidDataException($"Live movement case{count} next handle differs from native.");
                byte[] expectedData = Convert.FromHexString(expected.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x4960, 512), (0x4eb2, 4), (0x3cfa, 4), (0x4c52, 7), (0x4cfc, 18), (0x4eb6, 2), (0x4d28, 1), (0x330, 2), (0x4d8e, 80), (0x63a, 432), (0x81c, 20) })
                    if (!data.AsSpan(offset, length).SequenceEqual(expectedData.AsSpan(offset, length))) throw new InvalidDataException($"Live movement case{count} data{offset:x} differs from native.");
                if (label == "glob")
                    foreach (var (offset, length) in new (int, int)[] { (0x32c, 4), (0x4944, 2) })
                        if (!data.AsSpan(offset, length).SequenceEqual(expectedData.AsSpan(offset, length))) throw new InvalidDataException($"Glob turn case{count} data{offset:x} differs from native.");
                if (label == "thief" && !data.AsSpan(0x4d18, 2).SequenceEqual(expectedData.AsSpan(0x4d18, 2)))
                    throw new InvalidDataException($"Thief turn case{count} carried load differs from native.");
                var actualRecords = store.Records.Concat(levels.ObjectHandles.Select(p => new KeyValuePair<ushort, byte[]>(p.Value, levels.World.MapObjects[p.Key]))).ToDictionary(p => p.Key, p => p.Value);
                if (levels.FreeObjectHandle != 0) actualRecords.Add(levels.FreeObjectHandle, new byte[8]);
                var expectedRecords = expected.GetProperty("records");
                if (actualRecords.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException("Live movement changed heap ownership count.");
                foreach (var pair in expectedRecords.EnumerateObject())
                    if (!actualRecords.TryGetValue(ushort.Parse(pair.Name), out byte[]? raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                        throw new InvalidDataException($"Live movement case{count} record{pair.Name} differs from native.");
            }
            bool activity = false, success = false;
            if (label.StartsWith("player", StringComparison.Ordinal))
            {
                byte target = handles.First(p => p.Value == trace.GetProperty("objectHandle").GetUInt16()).Key;
                var texts = label.StartsWith("player encounter", StringComparison.Ordinal) ? levels.BumpAndAdvance(target) : levels.BumpEntity(target);
                if (trace.TryGetProperty("pauses", out var pauses))
                {
                    foreach (var pause in pauses.EnumerateArray())
                    {
                        if (!levels.HasSpellChoice) throw new InvalidDataException("Kill did not pause at the native spell dialog.");
                        CheckState(pause.GetProperty("state"));
                        if (!texts.SequenceEqual(pause.GetProperty("texts").EnumerateArray().Select(t => t.GetString()!))) throw new InvalidDataException("Paused kill messages differ from native.");
                        byte[] savedData = data.ToArray(); var savedRecords = store.Records.ToDictionary(p => p.Key, p => p.Value.ToArray());
                        bool rejected = false; try { levels.ChooseLevelUpSpell(36); } catch (ArgumentOutOfRangeException) { rejected = true; }
                        if (!rejected) throw new InvalidDataException("Invalid pending spell was accepted.");
                        rejected = false; try { levels.RunEntityTurn(trace.GetProperty("actor").GetUInt16()); } catch (NotSupportedException) { rejected = true; }
                        if (!rejected || !data.SequenceEqual(savedData) || savedRecords.Count != store.Records.Count || savedRecords.Any(p => !p.Value.SequenceEqual(store.Record(p.Key)))) throw new InvalidDataException("Pending choice/action mutated kill state.");
                        texts = levels.ChooseLevelUpSpell(pause.GetProperty("choice").GetInt32());
                    }
                    if (levels.HasSpellChoice) throw new InvalidDataException("Kill did not resume after all native spell choices.");
                }
                if (!texts.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(t => t.GetString()!))) throw new InvalidDataException($"Player bump case{count} narrative text differs.");
            }
            else if (label == "scheduler") success = levels.AdvanceTurns(trace.GetProperty("elapsed").GetUInt16(), trace.GetProperty("stop").GetBoolean()).NativeResult;
            else activity = levels.RunEntityTurn(trace.GetProperty("actor").GetUInt16());
            if (trace.TryGetProperty("doorMessages", out var doorMessages) && !levels.Messages.SequenceEqual(doorMessages.EnumerateArray().Select(id => OriginalTextRecovery.Read(games[0], id.GetUInt16()))))
                throw new InvalidDataException($"Door movement case{count} messages differ from native.");
            if (!label.StartsWith("player", StringComparison.Ordinal) && trace.TryGetProperty("texts", out var enemyTexts) && !levels.Messages.SequenceEqual(enemyTexts.EnumerateArray().Select(t => t.GetString()!)))
                throw new InvalidDataException($"Creature message case{count} differs from native.");
            CheckState(trace.GetProperty("after"));
            if (label == "scheduler" && success != trace.GetProperty("success").GetBoolean()) throw new InvalidDataException("Scheduler activity/result differs from native.");
            if (label != "scheduler" && !label.StartsWith("player", StringComparison.Ordinal) && activity != (trace.GetProperty("activity").GetInt32() != 0)) throw new InvalidDataException("Live movement activity differs.");
            if ((label == "player bump" || label == "player encounter") && count == 0)
            {
                byte target = handles.First(p => p.Value == trace.GetProperty("objectHandle").GetUInt16()).Key;
                ushort actor = trace.GetProperty("actor").GetUInt16(); ItemStore.Put(store.Record(actor), 2, 1);
                ItemStore.Put(data, 0x4d10, 1000); ItemStore.Put(data, 0x92, 0); ItemStore.Put(data, 0x94, 5); ItemStore.Put(data, 0x4d12, 0); data[0x4d26] = 0;
                ItemStore.Put(data, 0x4154, 0x1111);
                byte[] savedData = data.ToArray(); var savedRecords = store.Records.ToDictionary(p => p.Key, p => p.Value.ToArray()); bool rejected = false;
                try { if (label == "player encounter") levels.BumpAndAdvance(target); else levels.BumpEntity(target); } catch (NotSupportedException) { rejected = true; }
                if (!rejected || !data.SequenceEqual(savedData) || savedRecords.Count != store.Records.Count || savedRecords.Any(p => !p.Value.SequenceEqual(store.Record(p.Key))))
                    throw new InvalidDataException("Unsupported effect cleanup mutated RNG, hostility, health or owned records before rejection.");
            }
            count++;
        }
        Console.WriteLine($"PASS live creature {label}: {count} actual native turns match complete map/table, all heap records, clocks, RNG and ownership.");
    }
}
