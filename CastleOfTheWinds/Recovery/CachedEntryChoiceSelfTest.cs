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
        Console.WriteLine("PASS prepared cached-entry stair: pending expiry ownership, spell selection, one caller time charge, zero-clock reconstruction and save/reload.");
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
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
