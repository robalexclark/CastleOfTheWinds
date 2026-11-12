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
        RunFixture(games, "entity-type9-melee-episode-1.json.gz", "type9 melee");
        RunFixture(games, "entity-type14-mana-drain-episode-1.json.gz", "type14 melee");
        RunFixture(games, "entity-type35-health-drain-episode-1.json.gz", "type35 melee");
        RunFixture(games, "entity-health-routes-episode-1.json.gz", "health-based melee routes");
        RunFixture(games, "entity-messages-lethal-melee-episode-1.json.gz", "lethal melee messages");
        RunFixture(games, "entity-lethal-melee-episode-1.json.gz", "lethal melee");
        RunFixture(games, "entity-hrungnir-episode-1.json.gz", "hrungnir");
        RunHrungnirInteractionGate(games[0]);
        RunFixture(games, "entity-odd-descriptor-episode-1.json.gz", "odd descriptor");
        RunFixture(games, "entity-gruesome-troll-episode-1.json.gz", "gruesome troll");
        RunFixture(games, "entity-giant-bat-episode-1.json.gz", "giant bat");
        RunFixture(games, "entity-manticore-episode-1.json.gz", "manticore");
        RunFixture(games, "entity-glob-handler-episode-1.json.gz", "glob");
        RunFixture(games, "entity-thief-handler-episode-1.json.gz", "thief");
        RunFixture(games, "player-bump-episode-1.json.gz", "player bump");
        RunFixture(games, "player-linked-group-bump-episode-1.json.gz", "player linked-group bump");
        RunFixture(games, "entity-hrungnir-interactions-episode-1.json.gz", "hrungnir interactions");
        RunFixture(games, "player-dungeon-melee-episode-1.json.gz", "player dungeon melee");
        RunFixture(games, "player-two-handed-sword-episode-1.json.gz", "player two-handed sword");
        RunFixture(games, "player-level20-story-episode-1.json.gz", "player level20 story");
        RunFixture(games, "player-dungeon-encounter-episode-1.json.gz", "player encounter generated");
        RunFixture(games, "player-encounter-dispatch-episode-1.json.gz", "player encounter");
        RunFixture(games, "player-encounter-level-up-episode-1.json.gz", "player encounter level-up");
        RunFixture(games, "player-kill-episode-1.json.gz", "player kill");
        RunFixture(games, "player-level-up-kill-episode-1.json.gz", "player level-up kill");
        RunFixture(games, "player-floor-loot-kill-episode-1.json.gz", "player floor loot kill");
        RunFixture(games, "player-nested-loot-kill-episode-1.json.gz", "player nested floor loot kill");
        RunFixture(games, "player-floor-full-kill-episode-1.json.gz", "player full floor kill");
        RunFixture(games, "player-purse-loot-kill-episode-1.json.gz", "player purse loot kill");
        RunFixture(games, "player-effect-cleanup-kill-episode-1.json.gz", "player effect cleanup");
        RunFixture(games, "live-scheduler-episode-1.json.gz", "scheduler");
    }
    static void RunHrungnirInteractionGate(NeImage image)
    {
        var data = new byte[65536]; var entity = new byte[34]; entity[0] = 0x10; entity[1] = 74;
        int turns = 0, alerts = 0, defaultPageChecks = 0; var pages = new List<(ushort Count, ushort Page)>();
        EntityHandlerRules.RunInteraction(data, entity, 1, image, static _ => { }, () => turns++, static _ => { }, (count, page) => pages.Add((count, page)), static () => { });
        EntityHandlerRules.RunInteraction(data, entity, 4, image, static _ => { }, () => turns++, static _ => { }, (count, page) => pages.Add((count, page)), static () => { });
        if (turns != 1 || pages.Count != 0) throw new InvalidDataException("Hrungnir dispatcher mode1/4 behavior differs from native fallback.");
        int uniqueAlerts = 0; data[0x4d35] = 1;
        EntityHandlerRules.RunInteraction(data, entity, 3, image, static _ => { }, static () => { }, _ => uniqueAlerts++, (count, page) => pages.Add((count, page)), static () => throw new InvalidDataException("Unique mode3 used the default page check."));
        if (uniqueAlerts != 1 || pages.Count != 0) throw new InvalidDataException("Unique mode3 did not honor the native page7 history gate.");
        data[0x4d35] = 0;
        EntityHandlerRules.RunInteraction(data, entity, 3, image, static _ => { }, static () => { }, _ => uniqueAlerts++, (count, page) => pages.Add((count, page)), static () => throw new InvalidDataException("Unique mode3 used the default page check."));
        if (uniqueAlerts != 2 || !pages.SequenceEqual([( (ushort)2, (ushort)7 )])) throw new InvalidDataException("Unique mode3 did not alert and request page7 when history is clear.");
        pages.Clear();
        entity[0] = 0; byte[] savedData = data.ToArray(), savedEntity = entity.ToArray();
        EntityHandlerRules.RunInteraction(data, entity, 3, image, static _ => { }, () => turns++, _ => alerts++, (count, page) => pages.Add((count, page)), () => defaultPageChecks++);
        if (turns != 1 || alerts != 1 || defaultPageChecks != 1 || pages.Count != 0 || !data.SequenceEqual(savedData) || !entity.SequenceEqual(savedEntity))
            throw new InvalidDataException("Non-unique mode3 did not alert and run the native default page check without mutating state.");
        string? message = null;
        EntityHandlerRules.RunInteraction(data, entity, 2, image, text => message = text, static () => { }, static _ => { }, static (_, _) => { }, static () => { });
        if (message != PlayerAttackTextRecovery.Read(image, 0x73, entity[1]) || !data.SequenceEqual(savedData) || !entity.SequenceEqual(savedEntity))
            throw new InvalidDataException("Ordinary species interaction mode2 did not return the original formatted message without mutating state.");
        Console.WriteLine("PASS Hrungnir dispatcher: default turn, no-op, alert/page check and ordinary mode2 text use general rules.");
    }
    static void RunFixture(NeImage[] games, string filename, string label)
    {
        string fixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", filename));
        using var file = File.OpenRead(fixture);
        using Stream input = filename.EndsWith(".gz") ? new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress) : file;
        using var oracle = JsonDocument.Parse(input); int count = 0; bool level6GoblinMelee = false, level10SpawnedMelee = false, level6GoblinEncounter = false, level19SpeciesMelee = false; var species64MeleeLevels = new HashSet<int>(); var level20StoryCases = new HashSet<string>();
        if (label == "player two-handed sword" && oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256)
            throw new InvalidDataException("Two-handed sword fixture was captured from a different executable.");
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            if (label == "player dungeon melee" && trace.GetProperty("level").GetInt32() == 6 && trace.GetProperty("species").GetInt32() == 7)
                level6GoblinMelee = true;
            if (label == "player dungeon melee" && trace.GetProperty("level").GetInt32() == 10 && trace.GetProperty("species").GetInt32() == 42 &&
                trace.GetProperty("source").GetString() == "level10-scheduler-spawn")
                level10SpawnedMelee = true;
            if (label == "player dungeon melee" && trace.GetProperty("level").GetInt32() is 11 or 12 && trace.GetProperty("species").GetInt32() == 64 &&
                trace.GetProperty("source").GetString() == $"level{trace.GetProperty("level").GetInt32()}-constructor")
                species64MeleeLevels.Add(trace.GetProperty("level").GetInt32());
            if (label == "player dungeon melee" && trace.GetProperty("level").GetInt32() == 19 && trace.GetProperty("species").GetInt32() == 12 &&
                trace.GetProperty("source").GetString() == "level19-constructor")
                level19SpeciesMelee = true;
            if (label == "player encounter generated" && trace.GetProperty("level").GetInt32() == 6 && trace.GetProperty("species").GetInt32() == 7)
                level6GoblinEncounter = true;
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
            var store = new ItemStore(world, games[0], before.TryGetProperty("nextHandle", out var nextHandle) ? nextHandle.GetUInt16() : null); var presentedPages = new List<(ushort Count, ushort Page)>();
            var levels = new LevelWorld(world, store, games[0], handles, presentStory: (pageCount, page) => presentedPages.Add((pageCount, page)));
            void CheckState(JsonElement expected)
            {
                if (expected.TryGetProperty("nextHandle", out var expectedHandle) && store.NextHandle != expectedHandle.GetUInt16())
                    throw new InvalidDataException($"Live movement case{count} next handle differs from native.");
                byte[] expectedData = Convert.FromHexString(expected.GetProperty("data").GetString()!);
                if ((label is "hrungnir" or "hrungnir interactions" or "player dungeon melee" or "player two-handed sword" or "player level20 story" or "player encounter generated" or "player purse loot kill") && !data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)))
                    throw new InvalidDataException($"Generated-level player melee case{count} global data differs from native.");
                foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x4960, 512), (0x4eb2, 4), (0x3cfa, 4), (0x4c52, 7), (0x4cfc, 18), (0x4eb6, 2), (0x4d28, 1), (0x330, 2), (0x4d8e, 80), (0x63a, 432), (0x81c, 20) })
                    if (!data.AsSpan(offset, length).SequenceEqual(expectedData.AsSpan(offset, length))) throw new InvalidDataException($"Live movement case{count} data{offset:x} differs from native.");
                if (label == "player effect cleanup")
                    foreach (var (offset, length) in new (int, int)[] { (0x4154, 2), (0x4de0, 10) })
                        if (!data.AsSpan(offset, length).SequenceEqual(expectedData.AsSpan(offset, length))) throw new InvalidDataException($"Effect cleanup case{count} data{offset:x} differs from native.");
                if (label == "type9 melee")
                    foreach (var (offset, length) in new (int, int)[] { (0x4ce8, 20), (0x4d0e, 8), (0x4d18, 2), (0x4d2a, 2) })
                        if (!data.AsSpan(offset, length).SequenceEqual(expectedData.AsSpan(offset, length))) throw new InvalidDataException($"Type9 melee case{count} data{offset:x} differs from native.");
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
                if (label == "player level20 story" && count == 0)
                {
                    var detachedRecords = store.Records.ToDictionary(p => p.Key, p => p.Value.ToArray());
                    var detachedObjects = world.MapObjects.ToDictionary(p => p.Key, p => p.Value.ToArray());
                    var detachedPlayer = new RecoveredStartingPlayer(data.ToArray(), world.Player.InventoryHandle, detachedRecords, []);
                    var detachedWorld = new RecoveredOpeningGame(detachedPlayer, world.Width, world.Height, detachedObjects);
                    var detachedStore = new ItemStore(detachedWorld, games[0], store.NextHandle);
                    var detachedLevels = new LevelWorld(detachedWorld, detachedStore, games[0], handles);
                    detachedLevels.BumpEntity(target);
                    var expectedCalls = trace.GetProperty("pages").EnumerateArray().Select(page => ((ushort)2, page.GetUInt16()));
                    if (!detachedLevels.PendingStoryPages.SequenceEqual(expectedCalls))
                        throw new InvalidDataException("Level20 Hrungnir dispatch without a UI presenter did not retain the native story-page requests.");
                }
                if (label == "player level20 story") level20StoryCases.Add(trace.GetProperty("name").GetString()!);
                if (trace.TryGetProperty("preInteraction", out var preInteraction))
                    levels.RunHrungnirInteraction(trace.GetProperty("actor").GetUInt16(), preInteraction.GetUInt16());
                var texts = label.StartsWith("player encounter", StringComparison.Ordinal) ? levels.BumpAndAdvance(target) : levels.BumpEntity(target);
                if (label == "player level20 story" && !presentedPages.Select(call => call.Page).SequenceEqual(trace.GetProperty("pages").EnumerateArray().Select(page => page.GetUInt16())))
                    throw new InvalidDataException($"Level20 player melee case{count} story pages differ from native.");
                if (label == "player level20 story" && trace.TryGetProperty("pageCalls", out var storyCalls) &&
                    !presentedPages.SequenceEqual(storyCalls.EnumerateArray().Select(call => (call.GetProperty("mode").GetUInt16(), call.GetProperty("page").GetUInt16()))))
                    throw new InvalidDataException($"Level20 player melee case{count} story page order differs from native.");
                if (label == "player level20 story" && trace.GetProperty("name").GetString() == "Hrungnir defeat opens page10 and drops amulet")
                {
                    ushort floor = ItemStore.Word(world.MapObjects[target], 2);
                    if (floor == 0 || !store.Contents(floor).Any(handle => store.Record(handle) is [5, 10, ..]))
                        throw new InvalidDataException("Native Hrungnir defeat did not leave the amulet in the floor container.");
                }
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
                if (!texts.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(t => t.GetString()!))) throw new InvalidDataException($"Live movement case{count} texts differ from native.");
                if (label == "player two-handed sword")
                {
                    if (store.PlayerSlot(7) != 0) throw new InvalidDataException("Two-handed attack left the native secondary item equipped.");
                    int cell = 0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3; byte floorIndex = data[cell + 2];
                    if (floorIndex == 0 || !levels.World.MapObjects.TryGetValue(floorIndex, out var mapObject))
                        throw new InvalidDataException("Two-handed attack did not preserve the dropped item on the player tile.");
                    ushort floor = ItemStore.Word(mapObject, 2), secondary = trace.GetProperty("secondary").GetUInt16();
                    if (floor == 0 || !store.Contents(floor).Contains(secondary))
                        throw new InvalidDataException("Two-handed attack floor pile omits its displaced slot7 item.");
                    ushort existing = trace.GetProperty("existingFloorItem").GetUInt16();
                    if (existing != 0 && !store.Contents(floor).Contains(existing))
                        throw new InvalidDataException("Two-handed attack replaced the pre-existing floor item.");
                }
            }
            else if (label == "scheduler") success = levels.AdvanceTurns(trace.GetProperty("elapsed").GetUInt16(), trace.GetProperty("stop").GetBoolean()).NativeResult;
            else if (label == "hrungnir interactions")
                levels.RunHrungnirInteraction(trace.GetProperty("actor").GetUInt16(), trace.GetProperty("mode").GetUInt16());
            else activity = levels.RunEntityTurn(trace.GetProperty("actor").GetUInt16());
            if (label == "hrungnir interactions" &&
                (!presentedPages.Select(call => call.Page).SequenceEqual(trace.GetProperty("pages").EnumerateArray().Select(page => page.GetUInt16())) ||
                 !presentedPages.SequenceEqual(trace.GetProperty("pageCalls").EnumerateArray().Select(call => (call.GetProperty("mode").GetUInt16(), call.GetProperty("page").GetUInt16())))))
                throw new InvalidDataException($"Hrungnir interaction case{count} story pages differ from native.");
            if (trace.TryGetProperty("doorMessages", out var doorMessages) && !levels.Messages.SequenceEqual(doorMessages.EnumerateArray().Select(id => OriginalTextRecovery.Read(games[0], id.GetUInt16()))))
                throw new InvalidDataException($"Door movement case{count} messages differ from native.");
            if (!label.StartsWith("player", StringComparison.Ordinal) && trace.TryGetProperty("texts", out var enemyTexts) && !levels.Messages.SequenceEqual(enemyTexts.EnumerateArray().Select(t => t.GetString()!)))
                throw new InvalidDataException($"Creature message case{count} differs from native.");
            CheckState(trace.GetProperty("after"));
            if (label == "scheduler" && success != trace.GetProperty("success").GetBoolean()) throw new InvalidDataException("Scheduler activity/result differs from native.");
            if (label is not ("scheduler" or "hrungnir interactions") && !label.StartsWith("player", StringComparison.Ordinal) && activity != (trace.GetProperty("activity").GetInt32() != 0)) throw new InvalidDataException("Live movement activity differs.");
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
            if (label == "player effect cleanup" && count == 0)
            {
                ushort actor = trace.GetProperty("actor").GetUInt16(); var queue = new byte[14];
                ItemStore.Put(queue, 0, 1); ItemStore.Put(queue, 2, 1); ItemStore.Put(queue, 4, 1); ItemStore.Put(queue, 6, 0x90); ItemStore.Put(queue, 8, actor);
                ItemStore.Put(data, 0x4154, store.Allocate(queue));
                byte[] savedData = data.ToArray(); var savedRecords = store.Records.ToDictionary(p => p.Key, p => p.Value.ToArray()); bool refused = false;
                try { EntityEffectCleanup.RequireSupported(data, store, actor); }
                catch (NotSupportedException ex) when (ex.Message.Contains("0x90", StringComparison.Ordinal)) { refused = true; }
                if (!refused || !data.SequenceEqual(savedData) || savedRecords.Count != store.Records.Count || savedRecords.Any(p => !p.Value.SequenceEqual(store.Record(p.Key))))
                    throw new InvalidDataException("Native-stalling type0x90 cleanup did not refuse without mutation.");
            }
            count++;
        }
        if (label == "player dungeon melee" && (count != 61 || !level6GoblinMelee || !level10SpawnedMelee || !species64MeleeLevels.SetEquals([11, 12]) || !level19SpeciesMelee))
            throw new InvalidDataException("Player-melee fixtures must include all52 generated species cases, two native level6 Goblin cases, a level10 scheduler-spawned species42 case, native level11/12 species64 cases and a level19 species12 case.");
        if (label == "player level20 story" && (count != 6 || !level20StoryCases.SetEquals(["visible Hrungnir opens page7", "previous page7 suppresses repeat", "Hrungnir behind terrain blocks", "already-angry target skips mode3", "custom Glob mode3 forwards to story page7", "Hrungnir defeat opens page10 and drops amulet"])))
            throw new InvalidDataException("Level20 player-melee fixtures must cover story alerting and the native Hrungnir defeat/amulet drop.");
        if (label == "player encounter generated" && (count != 2 || !level6GoblinEncounter))
            throw new InvalidDataException("Generated encounter fixtures must replay the level4 Thief and the native level6 Goblin action path.");
        if (label == "player two-handed sword" && (count != 2 || !oracle.RootElement.GetProperty("traces").EnumerateArray().Select(trace => trace.GetProperty("name").GetString()).ToHashSet().SetEquals(["empty tile and miss", "existing pile and hit"])))
            throw new InvalidDataException("Two-handed sword fixtures must cover an empty player tile and an existing pile through both attack outcomes.");
        if (label == "hrungnir") Console.WriteLine($"PASS Hrungnir turn: {count} native dispatcher cases match boulder selection, damage, timing, RNG and messages.");
        else if (label == "hrungnir interactions") Console.WriteLine($"PASS Hrungnir interactions: {count} native page and linked-alert cases match.");
        else Console.WriteLine($"PASS live creature {label}: {count} actual native traces match complete map/table, heap records and ownership.");
    }
}
