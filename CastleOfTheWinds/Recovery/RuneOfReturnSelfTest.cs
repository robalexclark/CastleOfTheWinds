using System.IO.Compression;
using System.Buffers.Binary;
using System.Reflection;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class RuneOfReturnSelfTest
{
    static readonly TimeProvider TestClock = new FixedClock();
    static DateTime ReadLocalClock() => new(1993, 8, 7, 14, 22, 9, DateTimeKind.Unspecified);
    sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/rune-of-return-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var fixture = JsonDocument.Parse(input);
        JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Rune of Return fixture source mismatch.");
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]), spells = StartingSpellRecovery.ReadTable(games[0]);
        uint random = 0x6a09e667;
        byte[] rune = ConsumableItemFactoryRules.Create(new(64, 10, 2, 0), definitions, spells, ref random);
        if (!rune.SequenceEqual(Convert.FromHexString("020ab00400000000540211007e100000000000000000")) || random != 0x6a09e667)
            throw new InvalidDataException("Rune of Return factory record/RNG differs from native.");

        JsonElement traces = root.GetProperty("traces");
        foreach (JsonElement trace in traces.EnumerateArray())
        {
            byte[] expectedItem = rune.ToArray();
            if (trace.TryGetProperty("itemValueOverride", out var itemValueOverride) && itemValueOverride.ValueKind == JsonValueKind.Number)
                BinaryPrimitives.WriteUInt32LittleEndian(expectedItem.AsSpan(2), itemValueOverride.GetUInt32());
            if (trace.GetProperty("itemHex").GetString() != Convert.ToHexStringLower(expectedItem)) throw new InvalidDataException("Rune of Return fixture item record changed.");
            string name = trace.GetProperty("name").GetString()!;
            ushort source = trace.GetProperty("sourceLevel").GetUInt16();
            ushort expected = trace.GetProperty("afterExpiry").GetProperty("transitionArgs").GetArrayLength() == 0 ? source :
                trace.GetProperty("afterExpiry").GetProperty("transitionArgs")[0][2].GetUInt16();
            if (!trace.GetProperty("blockerAtUse").GetBoolean()) CheckNativeExpiryResult(trace, expected, games[0]);
            if (!trace.GetProperty("blockerAtUse").GetBoolean() && !trace.GetProperty("blockerAtExpiry").GetBoolean())
            {
                var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var store = new ItemStore(world, games[0]); var levels = new LevelWorld(world, store, games[0], readLocalClock: ReadLocalClock);
                if (source == 2) levels.Enter(2, 0);
                world.Player.Data[0x96] = (byte)source; ItemStore.Put(world.Player.Data, 0x96, source);
                foreach (ushort floor in trace.GetProperty("cachedFloors").EnumerateArray().Select(value => value.GetUInt16()))
                    ItemStore.Put(world.Player.Data, 0x3d8c + floor * 36, (ushort)(0x4000 + floor * 2));
                bool refused = false; ushort selected = 0;
                try { selected = levels.RuneReturnDestination(); }
                catch (NotSupportedException) { refused = true; }
                if (refused || selected != expected)
                    throw new InvalidDataException($"Rune of Return destination mismatch for native trace {name}: refused={refused}, selected={selected}, native={expected}.");
            }
        }

        CheckHeldOutExpiryReservation(traces, games[0]);
        CheckItemUse(games[0], definitions, spells, rune);
        CheckCarriedHelmUse(games[0], definitions, rune);
        CheckUnsupportedUseRefuses(games[0], rune);
        CheckUncachedFixedFloorUse(games[0], rune);
        CheckOpeningNoCacheExpiry(games[0]);
        CheckExpiryTransitions(games[0], definitions);
        CheckDeepDungeonExpiryTransitions(games[0]);
        CheckMissingDiskFallbackSave(games[0]);
        Console.WriteLine("PASS Rune of Return: native selector targets through floor20, Helm guards and live cached-floor returns through floor20.");
    }

    static void CheckMissingDiskFallbackSave(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: TestClock);
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        levels.Enter(1, 0); session.Data[0x4eb7] |= 16;
        foreach (ushort floor in new ushort[] { 7, 8, 9, 10 })
        {
            levels.Enter(floor, 0);
            while (session.Snapshot().Story is not null) session.CloseStory();
        }
        var memory = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        memory.Remove(9); ItemStore.Put(session.Data, 0x3d8c + 9 * 36, 0); ItemStore.Put(session.Data, 0x3d8e + 9 * 36, ushort.MaxValue);
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        PlayerExpiryQueue.InsertRuneOfReturn(levels.World.Player.Data, items, 1); ItemStore.Put(session.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (session.Snapshot().Area != 9 || ItemStore.Word(session.Data, 0x3d8e + 9 * 36) != ushort.MaxValue)
            throw new InvalidDataException("Missing disk-cache Rune fallback did not construct and retain its token.");
        byte[] save = session.EncodeApplicationSave();
        if (ItemStore.Word(session.Data, 0x3d8c + 9 * 36) != 0 || ItemStore.Word(session.Data, 0x3d8e + 9 * 36) != 0)
            throw new InvalidDataException("Successful fallback Save retained its live cache descriptors.");
        int metadata = ItemStore.Word(save, 28) + 23 * 4 + 9 * 36;
        if (ItemStore.Word(save, metadata + 6) == 0 || ItemStore.Word(save, metadata + 8) != ushort.MaxValue)
            throw new InvalidDataException("Fallback save did not preserve native dual cache descriptors.");
        var restored = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: TestClock);
        byte[] expected = session.Data.ToArray();
        // Native0ba6 calls0444(mode1), setting the previous paint position to the loaded hero position.
        expected[0x4d1e] = expected[0x4d1c]; expected[0x4d1f] = expected[0x4d1d];
        foreach (var (offset, length) in new (int, int)[] { (0x96,2), (0x4ce8,128), (0xce2,0x3000), (0x3cfa,4), (0x4eb2,4), (0x4eb7,1) })
            if (!expected.AsSpan(offset,length).SequenceEqual(restored.Data.Slice(offset,length)))
                throw new InvalidDataException($"Fallback save differs: {string.Join(", ", Enumerable.Range(offset,length).Where(index => expected[index] != restored.Data[index]).Select(index => $"{index:x}:{expected[index]:x2}/{restored.Data[index]:x2}"))}.");
        if (ItemStore.Word(restored.Data, 0x3d8c + 9 * 36) != 0 || ItemStore.Word(restored.Data, 0x3d8e + 9 * 36) != 0)
            throw new InvalidDataException("Application load retained its consumed active cache.");
        byte[] forcedHost = session.Data.ToArray(); ItemStore.Put(forcedHost, 0x4c6e, 1);
        var forced = NativeApplicationSaveReader.Decode(save, forcedHost);
        if (forced.MemoryCaches.Count != 0 || forced.DiskCaches.Count != forced.CachePayloads.Count ||
            forced.CachePayloads.Any(pair => ItemStore.Word(forced.Data, 0x3d8c + pair.Key * 36) != 0 ||
                !forced.DiskCaches[ItemStore.Word(forced.Data, 0x3d8e + pair.Key * 36)].SequenceEqual(pair.Value)))
            throw new InvalidDataException("Forced-disk dual cache reload lost a descriptor or payload.");
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(output))!; Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "missing-cache-fallback.sav"), save);
        }
    }

    static void CheckNativeExpiryResult(JsonElement trace, ushort expectedDestination, NeImage image)
    {
        JsonElement afterUse = trace.GetProperty("afterUse"), expired = trace.GetProperty("afterExpiry");
        bool blocked = trace.GetProperty("blockerAtExpiry").GetBoolean();
        bool remainsHere = expectedDestination == trace.GetProperty("sourceLevel").GetUInt16();
        string expectedMessage = blocked ? "The charge is absorbed by the helm!" :
            OriginalTextRecovery.Read(image, 0x2b4);
        JsonElement messages = expired.GetProperty("messages");
        if (expired.GetProperty("random").GetUInt32() != afterUse.GetProperty("random").GetUInt32() ||
            expired.GetProperty("clock").GetUInt32() != afterUse.GetProperty("clock").GetUInt32() ||
            expired.GetProperty("pendingFlag").GetUInt16() != 0 ||
            BinaryPrimitives.ReadUInt16LittleEndian(Convert.FromHexString(expired.GetProperty("current").GetString()!)) != 0 ||
            messages.GetArrayLength() != 1 || messages[0].GetProperty("text").GetString() != expectedMessage ||
            expired.GetProperty("transitionArgs").GetArrayLength() != (blocked || remainsHere ? 0 : 1) ||
            (!blocked && expired.GetProperty("level").GetUInt16() != expectedDestination) ||
            (!blocked && !remainsHere && expired.GetProperty("transitionArgs")[0][2].GetUInt16() != expectedDestination))
            throw new InvalidDataException($"Native Rune of Return expiry callback state differs for {trace.GetProperty("name").GetString()}.");
    }

    static void CheckHeldOutExpiryReservation(JsonElement traces, NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/analysis/recovery/episode-1-rune-return-expiry-held-out-reservation.json"));
        using var reservation = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = reservation.RootElement;
        if (root.GetProperty("status").GetString() != "validated" || root.GetProperty("reservedAfterCommit").GetString() != "9717130")
            throw new InvalidDataException("Rune of Return held-out expiry reservation is not validated against its pre-implementation commit.");
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            string traceName = testCase.GetProperty("nativeTrace").GetString()!;
            JsonElement trace = traces.EnumerateArray().FirstOrDefault(item => item.GetProperty("name").GetString() == traceName);
            if (trace.ValueKind == JsonValueKind.Undefined || trace.GetProperty("sourceLevel").GetUInt16() != testCase.GetProperty("sourceLevel").GetUInt16() ||
                !trace.GetProperty("cachedFloors").EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(testCase.GetProperty("cachedFloors").EnumerateArray().Select(value => value.GetUInt16())) ||
                trace.GetProperty("blockerAtExpiry").GetBoolean() != testCase.GetProperty("expectedBlocker").GetBoolean())
                throw new InvalidDataException($"Rune of Return held-out case {testCase.GetProperty("id").GetString()} differs from its reserved native input.");
            ushort destination = testCase.GetProperty("expectedDestination").ValueKind == JsonValueKind.Null ? (ushort)0 : testCase.GetProperty("expectedDestination").GetUInt16();
            CheckNativeExpiryResult(trace, destination, image);
        }
    }

    static void CheckItemUse(NeImage image, byte[] definitions, byte[] spells, byte[] rune)
    {
        const uint seed = 0x6a09e667;
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: seed, timeProvider: TestClock);
        ushort floor3 = 3; ItemStore.Put(session.Data, 0x3d8c + floor3 * 36, 0x4006);
        // A cache marker is a promise of a real native-format floor payload. Build it
        // in a separate world so this use oracle keeps its original clock and RNG.
        var cachedWorld = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var cachedItems = new ItemStore(cachedWorld, image);
        var cachedLevels = new LevelWorld(cachedWorld, cachedItems, image, readLocalClock: ReadLocalClock);
        cachedWorld.Player.Data[0x4eb6] = 1;
        cachedLevels.Enter(1, 0); cachedLevels.Enter(2, 0); cachedLevels.Enter(floor3, 0);
        cachedWorld.Player.Data.AsSpan(0x3d86 + floor3 * 36, 36).CopyTo(session.Data[(0x3d86 + floor3 * 36)..]);
        ItemStore.Put(session.Data, 0x3d8c + floor3 * 36, 0x4006);
        byte[] payload = LevelStorage.Encode(cachedWorld.Player.Data, cachedLevels.World.MapObjects,
            index => cachedLevels.ObjectHandles[index], cachedItems.Record);
        session.RestoreStepCachePayloads(new Dictionary<byte, byte[]> { [(byte)floor3] = payload },
            new Dictionary<ushort, byte[]>(), 0x4008);
        var native = FixtureTrace(image, "level-0-returns-to-cached-floor-3"); JsonElement afterUse = native.GetProperty("afterUse");
        byte[] item = rune.ToArray();
        if (native.TryGetProperty("itemValueOverride", out var itemValueOverride) && itemValueOverride.ValueKind == JsonValueKind.Number)
            BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), itemValueOverride.GetUInt32());
        ushort handle = AttachItem(session, image, item);
        if (!session.SnapshotBagComposition().Bag.Single(entry => entry.Handle == handle).CanUse) throw new InvalidDataException("Property-based Rune of Return record was not admitted by the item-use list.");
        var used = session.UseBagComposition(handle);
        if (used.Message != afterUse.GetProperty("messages")[0].GetProperty("text").GetString() ||
            ItemStore.Read32(session.Data, 0x4eb2) != afterUse.GetProperty("random").GetUInt32() ||
            ItemStore.Read32(session.Data, 0x3cfa) != afterUse.GetProperty("clock").GetUInt32() ||
            !session.Data.Slice(0x4e1e, 10).SequenceEqual(Convert.FromHexString(afterUse.GetProperty("current").GetString()!)) ||
            ItemStore.Word(session.Data, 0x508) != afterUse.GetProperty("pendingFlag").GetUInt16() ||
            ItemStore.Word(session.Data, 0x4ce6) != afterUse.GetProperty("queueHandle").GetUInt16() ||
            used.Bag.Any(item => item.Handle == handle) || session.ItemRecords.ContainsKey(handle))
            throw new InvalidDataException("Rune of Return use differs from native message, timer, RNG, clock or consumption.");
    }

    static void CheckCarriedHelmUse(NeImage image, byte[] definitions, byte[] rune)
    {
        const uint seed = 0x6a09e667;
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: seed, timeProvider: TestClock);
        ushort handle = AttachItem(session, image, rune);
        uint helmRandom = 0; byte[] helm = PlainItemFactoryRules.Create(new(1, 8, 9, 0), definitions, ref helmRandom);
        _ = AttachItem(session, image, helm);
        var used = session.UseBagComposition(handle); JsonElement trace = FixtureTrace(image, "carried-helm-blocks-use"); JsonElement afterUse = trace.GetProperty("afterUse");
        if (used.Message != afterUse.GetProperty("messages")[0].GetProperty("text").GetString() ||
            ItemStore.Read32(session.Data, 0x4eb2) != afterUse.GetProperty("random").GetUInt32() ||
            ItemStore.Word(session.Data, 0x508) != 0 || ItemStore.Word(session.Data, 0x4ce6) != 0 ||
            used.Bag.Any(item => item.Handle == handle) || session.ItemRecords.ContainsKey(handle))
            throw new InvalidDataException("Carried Helm of Absorption use guard differs from native.");
    }

    static void CheckUnsupportedUseRefuses(NeImage image, byte[] rune)
    {
        foreach (bool guardedFloor6 in new[] { false, true })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x6a09e667, timeProvider: TestClock);
            ushort handle = AttachItem(session, image, rune);
            if (guardedFloor6)
            {
                ItemStore.Put(session.Data, 0x96, 2);
                ItemStore.Put(session.Data, 0x3d8c + 3 * 36, 0x4006);
                ItemStore.Put(session.Data, 0x3d8c + 6 * 36, 0x400c);
            }
            byte[] dataBefore = session.Data.ToArray(); var recordsBefore = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            if (!guardedFloor6)
            {
                // Preserve the original no-cache area0 input as a successful use.
                // Native0d62 initializes DI=current; absent3..6 cache hits keep it.
                var used = session.UseBagComposition(handle);
                var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
                if (session.ItemRecords.ContainsKey(handle) || ItemStore.Word(session.Data,0x508) != 1 ||
                    ItemStore.Word(session.Data,0x4e20) != 127 || levels.RuneReturnDestination() != 0 ||
                    used.Message != OriginalTextRecovery.Read(image,0x2b3))
                    throw new InvalidDataException("Uncached opening Rune use did not preserve the native same-floor destination.");
                levels.AdvancePlayerExpiry(ItemStore.Word(session.Data,0x4e1e));
                if (ItemStore.Word(session.Data,0x96) != 0 || ItemStore.Word(session.Data,0x508) != 0 ||
                    !levels.Messages.Contains(OriginalTextRecovery.Read(image,0x2b4)))
                    throw new InvalidDataException("Uncached opening Rune expiry did not finish on its original floor.");
                continue;
            }
            // SAME unresolved-cache input:126 queues without inspecting its future destination.
            var queued=session.UseBagComposition(handle);
            if (session.ItemRecords.ContainsKey(handle) || ItemStore.Word(session.Data,0x508)!=1 ||
                ItemStore.Word(session.Data,0x4e20)!=127 || queued.Message!=OriginalTextRecovery.Read(image,0x2b3))
                throw new InvalidDataException("Unresolved future destination incorrectly prevented the native126 producer.");
            dataBefore=session.Data.ToArray();recordsBefore=session.ItemRecords.ToDictionary(pair=>pair.Key,pair=>pair.Value.ToArray());
            var deferredLevels=(LevelWorld)typeof(OpeningGameSession).GetField("levels",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
            bool refused = false;
            try
            {
                deferredLevels.RunAtomically(() => { deferredLevels.AdvancePlayerExpiry(ItemStore.Word(session.Data,0x4e1e));return 0; });
            }
            catch (NotSupportedException error) when(error.Message.Contains("without a resolved cache payload",StringComparison.Ordinal)) { refused = true; }
            if (!refused || !session.Data.SequenceEqual(dataBefore) || session.ItemRecords.Count != recordsBefore.Count ||
                recordsBefore.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out byte[]? record) || !record.SequenceEqual(pair.Value)))
                throw new InvalidDataException("Rune of Return unsupported expiry did not retain its atomic capability guard.");
        }
    }

    static void CheckUncachedFixedFloorUse(NeImage image, byte[] rune)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x6a09e667, timeProvider: TestClock);
        ItemStore.Put(session.Data, 0x96, 7);
        ushort handle = AttachItem(session, image, rune);
        var used = session.UseBagComposition(handle);
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        byte[] afterUse = session.Data.ToArray();
        levels.EnterRuneReturn(levels.RuneReturnDestination());
        if (used.Message != OriginalTextRecovery.Read(image, 0x2b3) || ItemStore.Word(session.Data, 0x96) != 7 ||
            ItemStore.Word(session.Data, 0x508) != 1 || session.ItemRecords.ContainsKey(handle) || !session.Data.SequenceEqual(afterUse))
            throw new InvalidDataException("Uncached level7 Rune of Return should consume and schedule normally, then expire without reloading the current floor.");
    }

    static void CheckOpeningNoCacheExpiry(NeImage image)
    {
        foreach (ushort area in new ushort[] { 0,1,2,21 })
        {
            var world = OpeningGameRecovery.Create(image,[45,45,45,45]);
            var items = new ItemStore(world,image);
            var levels = new LevelWorld(world,items,image,readLocalClock:ReadLocalClock);
            world.Player.Data[0x4eb6]=1;
            if (area >= 1) levels.Enter(1,0);
            if (area == 2) levels.Enter(2,0);
            if (area == 21)
            {
                world.Player.Data[0x4eb7] |= 24; ItemStore.Put(world.Player.Data,0x3d94+36,21);
                levels.Enter(21,2);
            }
            byte[] data=world.Player.Data;
            for (int floor=3;floor<=6;floor++)
                if (ItemStore.Word(data,0x3d8c+floor*36)!=0 || ItemStore.Word(data,0x3d8e+floor*36)!=0)
                    throw new InvalidDataException("No-cache Rune preparation unexpectedly visited a dungeon.");
            PlayerExpiryQueue.InsertRuneOfReturn(data,items,1);ItemStore.Put(data,0x508,1);
            ushort inputState=area==1?(ushort)1:area==0?(ushort)0:(ushort)2;
            bool animation=(area&1)!=0;
            ItemStore.Put(data,0x330,3);ItemStore.Put(data,0x98,inputState);
            ItemStore.Put(data,0xb6,animation?(ushort)1:(ushort)0);data[0x4d1a]|=1;
            byte[] map=data.AsSpan(0xce2,0x3000).ToArray();
            var records=items.Records.ToDictionary(pair=>pair.Key,pair=>pair.Value);
            if (levels.RuneReturnDestination()!=area) throw new InvalidDataException("No-cache Rune destination did not retain its current opening area.");
            levels.AdvancePlayerExpiry(1);
            if (ItemStore.Word(data,0x96)!=area || ItemStore.Word(data,0x508)!=0 || ItemStore.Word(data,0x330)!=0 ||
                ItemStore.Word(data,0x98)!=(inputState==1?0:inputState) || (data[0x4d1a]&1)!=(animation?0:1) ||
                !map.AsSpan().SequenceEqual(data.AsSpan(0xce2,0x3000)) || items.Records.Count!=records.Count ||
                records.Any(pair=>!items.Records.TryGetValue(pair.Key,out var record) || !ReferenceEquals(record,pair.Value)) ||
                !levels.Messages.Contains(OriginalTextRecovery.Read(image,0x2b4)))
                throw new InvalidDataException("No-cache Rune expiry reloaded or replaced its current opening world.");
        }
    }

    static void CheckExpiryTransitions(NeImage image, byte[] definitions)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image, readLocalClock: ReadLocalClock);
        world.Player.Data[0x4eb6] = 1; ItemStore.Put32(world.Player.Data, 0x3cfa, 12345678);
        levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0);
        world.Player.Data[0x4c55] = 9; world.Player.Data[0x4c56] = 11; world.Player.Data[0x4c57] = 4; world.Player.Data[0x4c58] = 9;
        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvanceTurns(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 2 || ItemStore.Word(world.Player.Data, 0x508) != 0 ||
            ItemStore.Word(world.Player.Data, 0x4ce6) != 0 || ItemStore.Word(world.Player.Data, 0x4e1e) != 0 ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x2b4)))
            throw new InvalidDataException("Rune expiry did not return from generated level3 through the live level2 cache.");

        world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); items = new ItemStore(world, image); levels = new LevelWorld(world, items, image, readLocalClock: ReadLocalClock);
        world.Player.Data[0x4eb6] = 1; ItemStore.Put32(world.Player.Data, 0x3cfa, 12345678);
        levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0); levels.Enter(4, 0); levels.Enter(5, 0); levels.Enter(2, 0);
        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 5 || ItemStore.Word(world.Player.Data, 0x508) != 0 ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x2b4)))
            throw new InvalidDataException("Rune expiry did not return from area2 to the highest cached generated level5.");

        world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); items = new ItemStore(world, image); levels = new LevelWorld(world, items, image, readLocalClock: ReadLocalClock);
        world.Player.Data[0x4eb6] = 1; ItemStore.Put32(world.Player.Data, 0x3cfa, 12345678);
        levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0);
        uint helmRandom = 0; byte[] helm = PlainItemFactoryRules.Create(new(1, 8, 9, 0), definitions, ref helmRandom);
        ushort helmHandle = items.Allocate(helm);
        if (!items.Append(items.PlayerSlot(13), helmHandle)) throw new InvalidDataException("Could not add the native Helm of Absorption blocker to the test bag.");
        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 3 || ItemStore.Word(world.Player.Data, 0x508) != 0 ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x402)))
            throw new InvalidDataException("Carried Helm of Absorption expiry guard differs from native.");

        world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); items = new ItemStore(world, image); levels = new LevelWorld(world, items, image, readLocalClock: ReadLocalClock);
        world.Player.Data[0x4eb6] = 1; ItemStore.Put32(world.Player.Data, 0x3cfa, 12345678);
        levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0); levels.Enter(4, 0); levels.Enter(5, 0);
        byte level5Down = world.Player.Data[0x3d86 + 5 * 36 + 12 + 2 * 4 + 3];
        levels.Enter(6, level5Down); byte[] cachedLevel6 = world.Player.Data.AsSpan(0xce2, 0x3000).ToArray();
        levels.Enter(2, 0);
        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 6 || ItemStore.Word(world.Player.Data, 0x508) != 0 ||
            !cachedLevel6.AsSpan().SequenceEqual(world.Player.Data.AsSpan(0xce2, 0x3000)) ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x2b4)))
            throw new InvalidDataException("Rune expiry did not return from area2 to its highest cached floor6.");
    }

    static void CheckDeepDungeonExpiryTransitions(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image, readLocalClock: ReadLocalClock);
        world.Player.Data[0x4eb6] = 1;
        levels.Enter(1, 0); world.Player.Data[0x4eb7] |= 16;
        levels.Enter(7, 0); levels.Enter(8, 0); levels.Enter(9, 0); levels.Enter(10, 0);
        byte[] floor10 = world.Player.Data.AsSpan(0xce2, 0x3000).ToArray();
        levels.Enter(9, 2); levels.Enter(8, 2);
        if (levels.RuneReturnDestination() != 10)
            throw new InvalidDataException("Rune return did not select the highest cached deep floor from fixed floor8.");
        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 10 ||
            !floor10.AsSpan().SequenceEqual(world.Player.Data.AsSpan(0xce2, 0x3000)) ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x2b4)))
            throw new InvalidDataException("Rune expiry did not restore the cached generated floor10 from fixed floor8.");

        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 9 ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x2b4)))
            throw new InvalidDataException("Rune expiry did not return from generated floor10 to cached fixed floor9.");

        levels.Enter(10, 0);
        for (ushort floor = 11; floor <= 20; floor++) levels.Enter(floor, 0);
        byte[] floor20 = world.Player.Data.AsSpan(0xce2, 0x3000).ToArray();
        for (ushort floor = 19; floor >= 10; floor--) levels.Enter(floor, 2);
        levels.Enter(9, 2); levels.Enter(8, 2);
        if (levels.RuneReturnDestination() != 20)
            throw new InvalidDataException("Rune return did not select cached generated floor20 from fixed floor8.");
        PlayerExpiryQueue.InsertRuneOfReturn(world.Player.Data, items, 1); ItemStore.Put(world.Player.Data, 0x508, 1);
        levels.AdvancePlayerExpiry(1);
        if (ItemStore.Word(world.Player.Data, 0x96) != 20 ||
            !floor20.AsSpan().SequenceEqual(world.Player.Data.AsSpan(0xce2, 0x3000)) ||
            !levels.Messages.Contains(OriginalTextRecovery.Read(image, 0x2b4)))
            throw new InvalidDataException("Rune expiry did not restore the cached generated floor20 from fixed floor8.");
    }

    static JsonElement FixtureTrace(NeImage image, string name)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/rune-of-return-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(input);
        return oracle.RootElement.GetProperty("traces").EnumerateArray().First(trace => trace.GetProperty("name").GetString() == name).Clone();
    }

    static ushort AttachItem(OpeningGameSession session, NeImage image, byte[] item)
    {
        var records = (Dictionary<ushort, byte[]>)session.ItemRecords;
        ushort player = ItemStore.Word(session.Data, 0x4dea), bagHandle = ItemStore.Word(records[player], 43 + 13 * 5);
        byte[] bag = records[bagHandle]; ushort count = ItemStore.Word(bag, 36), capacity = ItemStore.Word(bag, 38);
        if (count == capacity) { capacity = (ushort)(count + 2); Array.Resize(ref bag, 40 + capacity * 5); ItemStore.Put(bag, 38, capacity); records[bagHandle] = bag; }
        ushort handle = 0xfffe; while (records.ContainsKey(handle)) handle -= 2;
        records.Add(handle, item); ItemStore.Put(bag, 43 + count * 5, handle); ItemStore.Put(bag, 36, (ushort)(count + 1));
        var contribution = ItemContributionRules.Read(item, ItemDataRecovery.ReadContributionSegment(image));
        for (ushort container = bagHandle; container != 0; container = ItemStore.Word(records[container], 10))
        {
            ItemStore.Put32(records[container], 12, unchecked(ItemStore.Read32(records[container], 12) + contribution.Weight));
            ItemStore.Put32(records[container], 16, unchecked(ItemStore.Read32(records[container], 16) + contribution.Word10));
        }
        return handle;
    }
}
