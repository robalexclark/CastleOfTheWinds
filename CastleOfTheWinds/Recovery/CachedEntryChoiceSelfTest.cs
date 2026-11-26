using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class CachedEntryChoiceSelfTest
{
    public static void Run(NeImage[] games)
    {
        CheckRuneCachedChoice(games[0]);
        CheckTrapdoorCachedChoice(games[0]);
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/analysis/recovery/episode-1-global-cache-arena-regression.json.gz"));
        using var file = File.OpenRead(evidence); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var json = JsonDocument.Parse(gzip); var source = json.RootElement.GetProperty("state");
        byte[] data = Convert.FromHexString(source.GetProperty("data").GetString()!);
        var records = source.GetProperty("records").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle);
        }
        ushort free = ItemStore.Word(data, 0x4960); byte[] freeRecord = free == 0 ? new byte[8] : records[free];
        if (free != 0) records.Remove(free);
        var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
        var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
        var session = new OpeningGameSession(games[0], world, false, new Clock(), null, handles, source.GetProperty("nextHandle").GetUInt16());
        session.RestoreFreeObjectRecord(freeRecord);
        var caches = source.GetProperty("levelCaches");
        session.RestoreStepCachePayloads(caches.GetProperty("memory").EnumerateObject().ToDictionary(p => byte.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!)),
            caches.GetProperty("disk").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!)),
            caches.GetProperty("nextCacheHandle").GetUInt16(), caches.GetProperty("nextDiskCacheToken").GetUInt16());
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        levels.Enter(10, 0); levels.Enter(9, 2);
        while (session.Snapshot().Story is not null) session.CloseStory();
        ItemStore.Put(data, 0x4d04, 1); ItemStore.Put32(data, 0x4d06, 0); ItemStore.Put32(data, 0x4d0a, 0);
        var memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] old = memory[10]; Require(ItemStore.Word(old, 14) == 0, "Cached-entry preparation expected an empty pending queue.");
        byte[] cached = new byte[old.Length + 14]; old.AsSpan(0, 16).CopyTo(cached); old.AsSpan(16).CopyTo(cached.AsSpan(30));
        uint now = ItemStore.Read32(data, 0x3cfa); ItemStore.Put32(cached, 0, now - 6000);
        ItemStore.Put(cached, 4, 1); ItemStore.Put(cached, 6, 0x67);
        for (int offset = 8; offset <= 12; offset += 2) ItemStore.Put(cached, offset, 0);
        ItemStore.Put(cached, 14, 1); ItemStore.Put(cached, 16, 1); ItemStore.Put(cached, 18, 1); memory[10] = cached;
        byte[] save = session.EncodeApplicationSave();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "cached-entry-choice.sav"), save);
        session = OpeningGameSession.RestoreApplicationSave(games[0], save, timeProvider: new Clock());
        now = session.Snapshot().Clock;
        ushort stairTime = ActionCostRules.ScaleRatio(ActionCostRules.ScalePercent(50, ItemStore.Word(session.Data, 0x4d18)), ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        var pending = session.MovePlayerInput(10);
        Require(pending.Area == 10 && pending.SpellChoice is not null && pending.Clock == now &&
            ItemStore.Word(session.Data, 0x484) == 1 && (session.Data[0x4eb7] & 128) != 0 && ItemStore.Word(session.Data, 0x4154) != 0 &&
            ItemStore.Word(session.Data, 0x4de2) == 0x67, "Public stair input did not suspend cached expiry before its entry/caller tail.");
        try { session.EncodeApplicationSave(); throw new InvalidDataException("Pending cached entry allowed Save As."); } catch (NotSupportedException) { }
        var completed = session.ChooseSpell(pending.SpellChoice!.Choices[0].Index);
        Require(completed.SpellChoice is null && completed.Clock == now + stairTime && ItemStore.Word(session.Data, 0x4154) == 0 &&
            ItemStore.Word(session.Data, 0x484) == 0 && (session.Data[0x4eb7] & 128) == 0,
            "Completing cached entry duplicated time or retained queue/entry state.");
        var restored = OpeningGameSession.RestoreApplicationSave(games[0], session.EncodeApplicationSave(), timeProvider: new Clock()).Snapshot();
        Require(restored.Area == completed.Area && restored.Clock == completed.Clock && restored.Level == completed.Level,
            "Completed cached entry did not survive application save/reload.");
        session = OpeningGameSession.RestoreApplicationSave(games[0], save, timeProvider: new Clock());
        levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] zeroClock = old.ToArray(); zeroClock.AsSpan(0, 14).Clear(); memory[10] = zeroClock;
        byte[] zeroSave = session.EncodeApplicationSave();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } zeroPath)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(zeroPath))!, "zero-clock-cache.sav"), zeroSave);
        session = OpeningGameSession.RestoreApplicationSave(games[0], zeroSave, timeProvider: new Clock());
        var reconstructed = session.MovePlayerInput(10);
        Require(reconstructed.Area == 10 && reconstructed.SpellChoice is null, "Zero-clock cached public stair did not complete reconstruction.");
        byte[] reconstructedMap = session.Data.Slice(0xce2, 0x3000).ToArray();
        var reconstructedLoad = OpeningGameSession.RestoreApplicationSave(games[0], session.EncodeApplicationSave(), timeProvider: new Clock());
        Require(reconstructedLoad.Snapshot().Area == reconstructed.Area && reconstructedLoad.Snapshot().Clock == reconstructed.Clock &&
            reconstructedMap.AsSpan().SequenceEqual(reconstructedLoad.Data.Slice(0xce2, 0x3000)),
            "Zero-clock reconstructed map did not survive application save/reload.");
        session = OpeningGameSession.RestoreApplicationSave(games[0], save, timeProvider: new Clock());
        levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        levels.Enter(8, 2); levels.Enter(7, 2);
        while (session.Snapshot().Story is not null) session.CloseStory();
        int exit = 0x3d92 + 7 * 36 + 2 * 4;
        Require(session.Data[exit + 2] == 8 && session.Data[exit + 3] == 0 && session.Data[exit] == 0,
            "Fixed-cache preparation lost the native north connection to area8.");
        session.Data[0x4d1c] = 1; session.Data[0x4d1d] = session.Data[exit + 1];
        CheckHighwayCachedChoice(games[0], session.EncodeApplicationSave());
        memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] fixedCache = memory[8].ToArray(); ItemStore.Put32(fixedCache, 0, 0); memory[8] = fixedCache;
        ushort validationHandle = 0x8000;
        int inheritedFixedObjects = LevelStorage.Decode(fixedCache, _ => validationHandle += 2, _ => { }, out _).Objects.Count;
        byte[] fixedSave = session.EncodeApplicationSave();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } fixedPath)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fixedPath))!, "fixed-zero-clock-cache.sav"), fixedSave);
        session = OpeningGameSession.RestoreApplicationSave(games[0], fixedSave, timeProvider: new Clock());
        var fixedEntry = session.MovePlayerInput(1);
        levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        Require(fixedEntry.Area == 8 && inheritedFixedObjects > 0 && levels.World.MapObjects.Count == inheritedFixedObjects + 5,
            $"Ordinary north input did not reconstruct area8 with retained objects: area={fixedEntry.Area}, inherited={inheritedFixedObjects}, objects={levels.World.MapObjects.Count}, message={fixedEntry.Message}.");
        byte[] fixedMap = session.Data.Slice(0xce2, 0x3000).ToArray();
        var fixedObjects = levels.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var fixedLoaded = OpeningGameSession.RestoreApplicationSave(games[0], session.EncodeApplicationSave(), timeProvider: new Clock());
        var fixedLoadedLevels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(fixedLoaded)!;
        Require(fixedLoaded.Snapshot().Area == 8 && fixedLoaded.Snapshot().Clock == fixedEntry.Clock &&
            fixedMap.AsSpan().SequenceEqual(fixedLoaded.Data.Slice(0xce2, 0x3000)) &&
            fixedObjects.Count == fixedLoadedLevels.World.MapObjects.Count && fixedObjects.All(pair =>
                fixedLoadedLevels.World.MapObjects.TryGetValue(pair.Key, out var record) && pair.Value.AsSpan().SequenceEqual(record)),
            "Fixed zero-clock reconstruction lost map objects, map bytes or clock across save/reload.");
        session = OpeningGameSession.RestoreApplicationSave(games[0], save, timeProvider: new Clock());
        levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        levels.Enter(6, 0); levels.Enter(2, 0); levels.Enter(1, 1);
        while (session.Snapshot().Story is not null) session.CloseStory();
        exit = 0x3d92 + 36 + 4;
        Require(session.Data[exit] == 0 && session.Data[exit + 2] == 2 && session.Data[exit + 3] == 0,
            "Opening fixed-cache preparation lost the native town north connection.");
        session.Data[0x4d1c] = 1; session.Data[0x4d1d] = session.Data[exit + 1];
        memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] encounterCache = memory[2].ToArray(); ItemStore.Put32(encounterCache, 0, 0); memory[2] = encounterCache;
        validationHandle = 0x8000;
        var encounter = LevelStorage.Decode(encounterCache, _ => validationHandle += 2, _ => { }, out _);
        int inheritedActors = encounter.Objects.Values.Count(record => ItemStore.Word(record, 0) != 0);
        int flagCell = Enumerable.Range(0, 40 * 64).First(cell => encounter.Map[cell * 3 + 1] != 0 && encounter.Map[cell * 3 + 2] == 0);
        byte[] encounterSave = session.EncodeApplicationSave();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } encounterPath)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(encounterPath))!, "opening-fixed-zero-clock-cache.sav"), encounterSave);
        session = OpeningGameSession.RestoreApplicationSave(games[0], encounterSave, timeProvider: new Clock());
        var encounterEntry = session.MovePlayerInput(1);
        levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        ushort registry = ItemStore.Word(session.Data, 0x4eba);
        Require(encounterEntry.Area == 2 && inheritedActors > 0 && registry != 0 &&
            ItemStore.Word(session.ItemRecords[registry], 0) >= inheritedActors + 4 &&
            levels.World.MapObjects.Count >= encounter.Objects.Count + 2 &&
            (session.Data[0xce2 + flagCell * 3 + 1] & encounter.Map[flagCell * 3 + 1]) == encounter.Map[flagCell * 3 + 1],
            $"Area2 zero-clock entry lost inherited actors, objects or flags: area={encounterEntry.Area}, message={encounterEntry.Message}.");
        byte[] encounterMap = session.Data.Slice(0xce2, 0x3000).ToArray();
        int activeObjects = levels.World.MapObjects.Count;
        var encounterLoaded = OpeningGameSession.RestoreApplicationSave(games[0], session.EncodeApplicationSave(), timeProvider: new Clock());
        var encounterLoadedLevels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(encounterLoaded)!;
        Require(encounterLoaded.Snapshot().Area == 2 && encounterLoaded.Snapshot().Clock == encounterEntry.Clock &&
            encounterMap.AsSpan().SequenceEqual(encounterLoaded.Data.Slice(0xce2, 0x3000)) && encounterLoadedLevels.World.MapObjects.Count == activeObjects,
            "Opening fixed zero-clock reconstruction lost its map, object ownership or clock across save/reload.");
        foreach (bool disk in new[] { false, true })
        {
            foreach (bool select in new[] { false, true })
                CheckTownCachedSelectorOrder(games[0], disk, elapsed: true, select);
            CheckTownCachedSelectorOrder(games[0], disk, elapsed: false);
        }
        Console.WriteLine("PASS prepared cached-entry stair: pending expiry ownership, spell selection, one caller time charge, zero-clock reconstruction and save/reload.");
    }
    static void CheckTownCachedSelectorOrder(NeImage image, bool disk, bool elapsed, bool select = false)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        ItemStore.Put32(session.Data, 0x3cfa, 36000); session.Data[0x4eb7] |= 8;
        levels.Enter(1, 0); levels.Enter(8, 0);
        ushort parchment = items.Allocate(Kind20ItemFactoryRules.Create(1));
        Require(items.Append(items.PlayerSlot(13), parchment), "Cached town selector setup could not append original parchment.");
        session.Data[0x4eb7] &= 0xf7;
        var memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        var disks = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("diskCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] cached = memory[1].ToArray();
        Require(ItemStore.Word(cached, 14) == 0, "Cached town selector setup expected no pending queue.");
        ItemStore.Put32(cached, 0, ItemStore.Read32(session.Data, 0x3cfa) - (elapsed ? 600u : 0u));
        ItemStore.Put(cached, 4, 1); ItemStore.Put(cached, 6, 105); ItemStore.Put(cached, 8, 10);
        ItemStore.Put(cached, 10, 0); ItemStore.Put(cached, 12, 0);
        // Native10b0:2e8c clears the low parameter bit for every restored
        // non144 effect. Spell10 is a real01e0->1308 callback and remains10;
        // the first attempted17 case correctly restored as supported16.
        ushort validationHandle = 0x8000;
        var decoded = LevelStorage.Decode(cached, _ => validationHandle += 2, _ => { }, out _);
        Require(ItemStore.Word(decoded.LocalState, 0) == 1 && ItemStore.Word(decoded.LocalState, 2) == 105 &&
            ItemStore.Word(decoded.LocalState, 4) == 10 && decoded.SavedClock == ItemStore.Read32(cached, 0),
            "Cached town selector setup did not preserve its actual restored callback and saved clock.");
        if (disk)
        {
            ushort token = 1; while (disks.ContainsKey(token)) token++;
            memory.Remove(1); disks.Add(token, cached);
            ItemStore.Put(session.Data, 0x3d8c + 36, 0); ItemStore.Put(session.Data, 0x3d8e + 36, token);
        }
        else memory[1] = cached;
        int connection = 0x3d92 + 8 * 36;
        session.Data[connection + 2] = 1; session.Data[connection + 3] = 0;
        session.Data[0x4d1d] = session.Data[connection + 1]; session.Data[0x4d1c] = (byte)(session.Data[connection] - 1);
        if (select)
        {
            ushort inventory = ItemStore.Word(session.Data, 0x4dea);
            ushort weapon = ItemStore.Word(session.ItemRecords[inventory], 53);
            session.ItemRecords[weapon][9] &= 254;
        }
        var before = session.Snapshot();
        Require(before.Story is null && before.StoryWindows is [], "Cached town selector setup already published story UI.");
        int drawCount = 0; var previousTrace = OriginalRandomRules.Trace;
        OriginalRandomRules.Trace = (_, _, _) => drawCount++;
        try
        {
            if (!elapsed)
            {
                levels.Enter(1, 0);
                Require(session.Snapshot().Story is { Id: 0x36a }, "Zero elapsed cached callback incorrectly refused the original parchment prompt.");
                var zeroCompleted = session.CloseStory();
                Require(zeroCompleted.Area == 1 && zeroCompleted.StoryWindows is [{ Page: 2 }] &&
                    ItemStore.Word(session.Data, 0x4de2) == 105 && ItemStore.Word(session.Data, 0x4de4) == 10 &&
                    ItemStore.Read32(session.Data, 0x3cfa) == before.Clock,
                    "Unexecuted cached callback was rejected, consumed or advanced time.");
                return;
            }
            byte[] prepared = session.EncodeApplicationSave();
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, $"cached-town-selector-{(disk ? "disk" : "memory")}.sav"), prepared);
            var acknowledgement = session.MovePlayerInput(5);
            Require(acknowledgement.Area == 1 && acknowledgement.Story is { Id: 0x36a } && acknowledgement.Casting is null &&
                acknowledgement.StoryWindows is [], "Cached town selector ran before native parchment acknowledgement.");
            var pending = session.CloseStory();
            Require(pending.Casting is { Phase: "item-selection", SpellIndex: 10 } && pending.StoryWindows is [{ Page: 2 }] &&
                pending.Clock == before.Clock && ItemStore.Word(session.Data, 0x484) == 1 && (session.Data[0x4eb7] & 128) != 0,
                "Cached town selector did not retain entry ownership after page2 creation.");
            try { session.EncodeApplicationSave(); throw new InvalidDataException("Pending cached selector allowed Save As."); }
            catch (NotSupportedException) { }
            var completed = session.SelectIdentifyItem(pending.Casting!.Id, select ? pending.IdentifyTargets![0].Handle : null);
            Require(completed.Casting is null && completed.Clock > before.Clock && completed.StoryWindows is [{ Page: 2 }] &&
                ItemStore.Word(session.Data, 0x484) == 0 && (session.Data[0x4eb7] & 128) == 0,
                "Cached selector did not finish actors, transition and movement caller exactly once.");
            while (session.Snapshot().StoryWindows is { Length: > 0 }) session.CloseStory();
            var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider: new Clock()).Snapshot();
            Require(restored.Area == completed.Area && restored.Clock == completed.Clock,
                "Completed cached selector failed save/reload.");
            Require(drawCount == 0, "Cached town selector unexpectedly consumed gameplay RNG.");
            if (select)
            {
                var retry = OpeningGameSession.RestoreApplicationSave(image, prepared, timeProvider: new Clock());
                string original = JsonSerializer.Serialize(TurnStepDriver.ExportState(retry));
                var retryLevels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(retry)!;
                retry.MovePlayerInput(5);
                var selector = retry.CloseStory();
                // Inject an unowned outer caller refusal after the native entry body returns.
                retryLevels.AfterEntry(() => throw new NotSupportedException("Unowned cached-entry test caller."));
                bool refused = false;
                try { retry.SelectIdentifyItem(selector.Casting!.Id, null); }
                catch (NotSupportedException error) { refused = error.Message == "Unowned cached-entry test caller."; }
                Require(refused && JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) == original &&
                    retry.Snapshot().Story is null && retry.Snapshot().StoryWindows is [],
                     $"Late cached-entry caller refusal did not restore source floor, heap, caches and story before acknowledgement: refused={refused}, state={JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) == original}, story={retry.Snapshot().Story?.Id}, windows={retry.Snapshot().StoryWindows?.Length}.");
            }
        }
        finally { OriginalRandomRules.Trace = previousTrace; }
    }
    static void CheckHighwayCachedChoice(NeImage image, byte[] save)
    {
        var session = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: new Clock());
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] old = memory[8]; Require(ItemStore.Word(old, 14) == 0, "Highway choice setup expected an empty pending queue.");
        byte[] cached = new byte[old.Length + 14]; old.AsSpan(0, 16).CopyTo(cached); old.AsSpan(16).CopyTo(cached.AsSpan(30));
        uint now = ItemStore.Read32(session.Data, 0x3cfa); ItemStore.Put32(cached, 0, now - 6000);
        ItemStore.Put(cached, 4, 1); ItemStore.Put(cached, 6, 0x67);
        for (int offset = 8; offset <= 12; offset += 2) ItemStore.Put(cached, offset, 0);
        ItemStore.Put(cached, 14, 1); ItemStore.Put(cached, 16, 1); ItemStore.Put(cached, 18, 1); memory[8] = cached;
        int exit = 0x3d92 + 7 * 36 + 2 * 4;
        int cell = 0xce2 + (session.Data[exit] * 64 + session.Data[exit + 1]) * 3;
        byte[] record = levels.World.MapObjects[session.Data[cell + 2]];
        record[5] = (byte)((19 << 2) | (record[5] & 3)); ItemStore.Put(record, 6, 0x36b);
        ushort elapsed = ActionCostRules.ScaleRatio(ActionCostRules.ScalePercent(50, ItemStore.Word(session.Data, 0x4d18)),
            ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        var modal = session.MovePlayerInput(1);
        uint recovered = unchecked(now + 0xd2f00);
        Require(modal.Area == 7 && modal.Story is { Id: 0x36b } && modal.Clock == recovered && modal.SpellChoice is null,
            "Highway acknowledgement must precede cached-floor expiry and spell choice.");
        var pending = session.CloseStory();
        Require(pending.Area == 8 && pending.Story is null && pending.SpellChoice is not null && pending.Clock == recovered,
            "Highway close did not suspend at the destination's spell choice before movement time.");
        var completed = session.ChooseSpell(pending.SpellChoice!.Choices[0].Index);
        Require(completed.Area == 8 && completed.Story is null && completed.SpellChoice is null && completed.Clock == recovered + elapsed,
            "Highway cached entry lost or duplicated its post-choice movement charge.");
    }
    static void CheckRuneCachedChoice(NeImage image)
    {
        // Prepared cached effect; the Rune itself is produced and used through the ordinary item path.
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        levels.AdvanceTurns(6000);
        levels.Enter(3,0); levels.Enter(0,0);
        uint random = ItemStore.Read32(session.Data,0x4eb2);
        byte[] rune = ConsumableItemFactoryRules.Create(new(64,10,2,0), ItemDataRecovery.ReadBuilderSegment(image),
            StartingSpellRecovery.ReadTable(image), ref random);
        ItemStore.Put32(session.Data,0x4eb2,random);
        ushort handle = items.Allocate(rune);
        Require(items.Append(items.PlayerSlot(13),handle,false), "Prepared Rune could not enter the starting bag.");
        session.TransferItem(handle,"hand");
        var memory = (Dictionary<ushort,byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] cached = memory[3];
        Require(ItemStore.Word(cached,14)==0, "Prepared Rune destination unexpectedly owns a pending world queue.");
        ItemStore.Put32(cached,0,ItemStore.Read32(session.Data,0x3cfa)-6000);
        ItemStore.Put(cached,4,1); ItemStore.Put(cached,6,103);
        for (int offset=8;offset<=12;offset+=2) ItemStore.Put(cached,offset,0);
        byte[] save = session.EncodeApplicationSave();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is {Length:>0} path)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,"rune-cached-entry-choice.sav"),save);
        session = OpeningGameSession.RestoreApplicationSave(image,save,timeProvider:new Clock());
        var state = session.Snapshot();
        ushort held = state.Equipment.Single(item=>item.Slot==7).Handle;
        state = session.UseSelection(state.UseMenu!.Single(item=>item.Handle==held).SelectionIndex);
        for (int waits=0;waits<30 && state.SpellChoice is null;waits++) state=session.MovePlayerInput(40);
        Require(state.Area==3 && state.SpellChoice is not null && ItemStore.Word(session.Data,0x508)==1 &&
            ItemStore.Word(session.Data,0x4e1e)==0 && ItemStore.Word(session.Data,0x4e20)==127,
            "Ordinary Rune expiry did not retain its outer callback while cached experience requested a spell.");
        var completed = session.ChooseSpell(state.SpellChoice!.Choices[0].Index);
        Require(completed.Area==3 && completed.SpellChoice is null && completed.Level==2 && ItemStore.Word(session.Data,0x508)==0,
            "Completing cached Rune experience did not release its outer expiry/caller.");
        var restored = OpeningGameSession.RestoreApplicationSave(image,session.EncodeApplicationSave(),timeProvider:new Clock()).Snapshot();
        Require(restored.Area==completed.Area && restored.Clock==completed.Clock && restored.Level==completed.Level &&
            restored.Health==completed.Health && restored.Mana==completed.Mana,
            "Completed Rune cached experience did not survive save/reload.");
    }

    static void CheckTrapdoorCachedChoice(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        levels.AdvanceTurns(6000);
        foreach (ushort floor in new ushort[] { 4,5,6,3 }) levels.Enter(floor,0);
        var memory = (Dictionary<ushort,byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        int trapCell = Enumerable.Range(0,levels.World.Height*64).Select(i=>0xce2+i*3).First(offset=>
            session.Data[offset]==34 && session.Data[offset+2]!=0 &&
            (levels.World.MapObjects[session.Data[offset+2]][4]&0x7f) is >=1 and <=10);
        int tile=(trapCell-0xce2)/3;
        var target=new MapPosition((short)(tile%64),(short)(tile/64));
        ushort action=0;
        for (ushort candidate=1;candidate<=8;candidate++)
        {
            var delta=MovementRules.GetDestination(candidate,new(0,0))!.Value;
            int x=target.X-delta.X,y=target.Y-delta.Y;
            if (x<0 || y<0 || x>=levels.World.Width || y>=levels.World.Height) continue;
            int cell=0xce2+(y*64+x)*3;
            if (session.Data[cell] is not (1 or 2) || session.Data[cell+2]!=0) continue;
            session.Data[0x4d1d]=(byte)x;session.Data[0x4d1c]=(byte)y;action=candidate;break;
        }
        Require(action!=0,"Prepared trapdoor has no ordinary adjacent approach.");
        byte[] trap=levels.World.MapObjects[session.Data[trapCell+2]];trap[4]=11;
        uint random=ItemStore.Read32(session.Data,0x4eb2);
        Require(LevelWorld.TryTrapdoorDestination(3,ref random,out ushort destination),"Prepared trapdoor has no destination.");
        byte[] cached=memory[destination];
        Require(ItemStore.Word(cached,14)==0,"Prepared trapdoor destination has an unexpected pending queue.");
        ItemStore.Put32(cached,0,ItemStore.Read32(session.Data,0x3cfa)-6000);
        ItemStore.Put(cached,4,1);ItemStore.Put(cached,6,103);
        for(int offset=8;offset<=12;offset+=2)ItemStore.Put(cached,offset,0);
        byte[] save=session.EncodeApplicationSave();
        if(Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is {Length:>0} path)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,"trapdoor-cached-entry-choice.sav"),save);
        session=OpeningGameSession.RestoreApplicationSave(image,save,timeProvider:new Clock());
        uint now=session.Snapshot().Clock;
        var pending=session.MovePlayerInput(action);
        Require(pending.Area==destination && pending.SpellChoice is not null && pending.Clock==now &&
            !pending.Message.Contains(OriginalTextRecovery.Read(image,0x233),StringComparison.Ordinal),
            "Trapdoor must wait for cached experience before its notice and movement charge.");
        var completed=session.ChooseSpell(pending.SpellChoice!.Choices[0].Index);
        Require(completed.Area==destination && completed.SpellChoice is null && completed.Clock>now &&
            completed.Message.Contains(OriginalTextRecovery.Read(image,0x233),StringComparison.Ordinal),
            "Trapdoor did not finish its notice and movement scheduler after the choice.");
        var restored=OpeningGameSession.RestoreApplicationSave(image,session.EncodeApplicationSave(),timeProvider:new Clock()).Snapshot();
        Require(restored.Area==completed.Area && restored.Clock==completed.Clock && restored.Level==completed.Level &&
            restored.Health==completed.Health && restored.Mana==completed.Mana,"Completed trapdoor choice did not survive save/reload.");
    }

    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
