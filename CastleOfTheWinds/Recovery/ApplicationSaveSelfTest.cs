using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ApplicationSaveSelfTest
{
    public static void Run(NeImage[] games)
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        VerifyFixture(games[0], Path.Combine(root, "application-save-stream-episode-1.bin"), Path.Combine(root, "application-save-oracle-episode-1.json"), "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419", "opening");
        VerifyFixture(games[0], Path.Combine(root, "application-save-generated-level-episode-1.bin"), Path.Combine(root, "application-save-generated-level-episode-1.json"), "561169d1689b347e6dbfd48b6f7e9ac40fc557a97b3648638de1618493f44ddc", "generated level3");
        VerifyFixture(games[0], Path.Combine(root, "application-save-generated-level4-episode-1.bin"), Path.Combine(root, "application-save-generated-level4-episode-1.json"), "f6b8dccfab13f46c02513ca1e769af6063335b46068882bce076c8ef1567a5e8", "generated level4");
        VerifyFixture(games[0], Path.Combine(root, "application-save-generated-level5-episode-1.bin"), Path.Combine(root, "application-save-generated-level5-episode-1.json"), "98bd4400f22292605fea4a3313649b9b1f7a14a7b5766d8ec6af34d5ab669468", "generated level5");
        VerifyFixture(games[0], Path.Combine(root, "application-save-generated-level6-episode-1.bin"), Path.Combine(root, "application-save-generated-level6-episode-1.json"), "4ec3a8df205fb90868259a5ca190b0d0838527ac7685c3215a4212cca24b04cf", "generated level6");
        VerifyFixture(games[0], Path.Combine(root, "application-save-generated-level10-episode-1.bin"), Path.Combine(root, "application-save-generated-level10-episode-1.json"), "cfaac4b3989e7df5b09d38581e9241ab05cf477a840da24eccfcb09028066970", "generated level10");
        VerifyFixture(games[0], Path.Combine(root, "application-save-generated-level11-episode-1.bin"), Path.Combine(root, "application-save-generated-level11-episode-1.json"), "272d81ece57c08a59ba2e542b0c2925d3b3253740eb4e61c23e2df7532fd0c62", "generated level11");
        string[] deepLevelHashes = [
            "01bcde23de255152d8dea706b1134c728e218aed43f35ef2aa0b97b4da772864",
            "a5fe4b93f5e26cf0bc225e44add837ea484c86de761fec9d30cae608ada775be",
            "059a63301be68a4600def1c6ee4243e131b5054d2e3685d3905c760a64b6b586",
            "54ad510979d507ef4c1be589f5af30e58cff5f1a5eb2cda3dc960e8bb3f41326",
            "b378e0e2f3aec6fcf8e3be6c64fd0923137487ffd5fa1ca0c40505258c8b99f3",
            "52473517de6c2c3853ea1d7f7a01b15a5cc0455bf2ec5d93df2e0e653a21477f",
            "03e6aadd0f6690e75a6fa9eda5f099dce02f3f9135444a68414f7baef49b0027",
            "f24fccd7f0e624f8d5fb4a655e370d7f3c5a157a5dcf117cabf54c2c01ff29aa",
            "4158f2f6645b28aad4b61fddeaa01b7c313b7dbf0c8bd0c32af7d1e81d23cf12"
        ];
        for (int level = 12; level <= 20; level++)
            VerifyFixture(games[0], Path.Combine(root, $"application-save-generated-level{level}-episode-1.bin"), Path.Combine(root, $"application-save-generated-level{level}-episode-1.json"), deepLevelHashes[level - 12], $"generated level{level}");
        VerifyFixture(games[0], Path.Combine(root, "application-save-cache-roundtrip-episode-1.bin"), Path.Combine(root, "application-save-cache-roundtrip-episode-1.json"), "1ae96b96227dea418888d131299ed100ae18d435fae2cda638220163b89bd3bb", "occupied level2 cache");
        VerifyFixture(games[0], Path.Combine(root, "application-save-effect-lists-episode-1.bin"), Path.Combine(root, "application-save-effect-lists-episode-1.json"), "38d3f72665d102dfa3ebc1088a0d26a1d5bcd5bb020f9ad97a731eeeae34003c", "timed effect lists");
        VerifyFixture(games[0], Path.Combine(root, "application-save-merchant-tail-episode-1.bin"), Path.Combine(root, "application-save-merchant-tail-episode-1.json"), "4825e767ab5c45809a520fc54e9b6356c12bdc39bc9da5585476158f91abc26a", "merchant title and stock");
        VerifyGlobalMemoryEvidence(Path.Combine(root, "application-save-generated-level-episode-1.json"));
        VerifyGlobalMemoryEvidence(Path.Combine(root, "application-save-generated-level4-episode-1.json"));
        VerifyGlobalMemoryEvidence(Path.Combine(root, "application-save-generated-level5-episode-1.json"));
        VerifyGlobalMemoryEvidence(Path.Combine(root, "application-save-generated-level6-episode-1.json"));
        foreach (int level in Enumerable.Range(10, 11))
            VerifyGlobalMemoryEvidence(Path.Combine(root, $"application-save-generated-level{level}-episode-1.json"));
        VerifyGeneratedActiveCache(Path.Combine(root, "dungeon-population-combined-episode-1.json.gz"), Path.Combine(root, "application-save-generated-level-episode-1.bin"), 3);
        VerifyGeneratedActiveCache(Path.Combine(root, "dungeon-population-combined-episode-1.json.gz"), Path.Combine(root, "application-save-generated-level4-episode-1.bin"), 4);
        VerifyGeneratedActiveCache(Path.Combine(root, "dungeon-population-combined-episode-1.json.gz"), Path.Combine(root, "application-save-generated-level5-episode-1.bin"), 5);
        VerifyGeneratedLevel6ActiveCache(Path.Combine(root, "player-dungeon-encounter-episode-1.json.gz"), Path.Combine(root, "application-save-generated-level6-episode-1.bin"));
        VerifyGeneratedActiveCache(Path.Combine(root, "dungeon-constructor-episode-1.json.gz"), Path.Combine(root, "application-save-generated-level10-episode-1.bin"), 10, 0xee803e6f);
        VerifyGeneratedActiveCache(Path.Combine(root, "dungeon-constructor-episode-1.json.gz"), Path.Combine(root, "application-save-generated-level11-episode-1.bin"), 11, 0xee803e6f);
        foreach (int level in Enumerable.Range(12, 9))
            VerifyGeneratedActiveCache(Path.Combine(root, "dungeon-constructor-episode-1.json.gz"), Path.Combine(root, $"application-save-generated-level{level}-episode-1.bin"), level, level <= 13 ? 0xee803e6f : 0x12345678);
        VerifyEpisodeTwoSaveRefusal(games[0], games[1], root);
        VerifyEpisodeTwoActiveFloorSave(games[1], root);
        VerifyEpisodeTwoActiveFloorLoad(games[1], root);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 6);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 7);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 8);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 9);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 10);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 11);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 12);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 13);
        VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, 14);
        foreach (int level in Enumerable.Range(15, 6))
            VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(games[1], root, level);
        VerifyLiveSession(games[0]);
        VerifyLargeCacheLayout(games, root);
        VerifyBinaryNameRoundTrip(games[0]);
        VerifyPendingPointTargets(games[0]);
        VerifyInventoryWindows(games[0]);
        VerifyOutOfRangeLevelSave(games[0], Path.Combine(root, "application-save-generated-level-episode-1.bin"));
        VerifyManagedLoad(games[0], root);
        VerifyIgnoredRuneArguments(games[0]);
    }

    static void VerifyBinaryNameRoundTrip(NeImage image)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: clock);
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        byte[] bytes = [0x80, 0xfe, 0x81, 0xff, 0];
        ushort coin = items.Contents(items.PlayerSlot(14))[0];
        ItemStore.Put(items.Record(coin), 6, items.Allocate(bytes.ToArray()));
        var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider: clock);
        var loaded = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(restored)!;
        ushort restoredCoin = loaded.Contents(loaded.PlayerSlot(14))[0];
        ushort name = ItemStore.Word(loaded.Record(restoredCoin), 6);
        if (name == 0 || !loaded.Record(name).AsSpan().SequenceEqual(bytes))
            throw new InvalidDataException("Application save changed non-ASCII item-name bytes.");
        var reloaded = OpeningGameSession.RestoreApplicationSave(image, restored.EncodeApplicationSave(), timeProvider: clock);
        var again = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(reloaded)!;
        ushort reloadedCoin = again.Contents(again.PlayerSlot(14))[0];
        if (!again.Record(ItemStore.Word(again.Record(reloadedCoin), 6)).AsSpan().SequenceEqual(bytes))
            throw new InvalidDataException("Application re-save changed non-ASCII item-name bytes.");
    }

    static void VerifyIgnoredRuneArguments(NeImage image)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: clock);
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = 0;
        byte[] helm = EffectItemFactoryRules.Create(new(64,8,9,0), ItemDataRecovery.ReadBuilderSegment(image), ref random);
        if (!items.Append(items.PlayerSlot(13),items.Allocate(helm),false)) throw new InvalidDataException("Rune blocker preparation failed.");
        foreach (var (offset,value) in new (int,ushort)[] { (0x4e1e,1),(0x4e20,127),(0x4e22,65535),(0x4e24,0x1234),(0x4e26,0xabcd),(0x508,1) })
            ItemStore.Put(session.Data,offset,value);
        byte[] save = session.EncodeApplicationSave();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is {Length:>0} output)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!,"rune-expiry-ignored-args.sav"),save);
        var restored = OpeningGameSession.RestoreApplicationSave(image,save,timeProvider:clock);
        OpeningSnapshot state = restored.Snapshot();
        for (int waits=0;waits<30 && ItemStore.Word(restored.Data,0x4e1e)!=0;waits++) state=restored.MovePlayerInput(40);
        if (ItemStore.Word(restored.Data,0x4e1e)!=0 || ItemStore.Word(restored.Data,0x508)!=0 || state.Area!=0 ||
            !state.Message.Contains(OriginalTextRecovery.Read(image,0x402),StringComparison.Ordinal))
            throw new InvalidDataException("Saved Rune arguments changed the carried-Helm expiry callback.");
        bool unchangedEpisodeTwo = false;
        try { PlayerExpiryQueue.RequireSupportedEpisodeTwoEffect(new(1,127,1,2,3)); }
        catch (NotSupportedException) { unchangedEpisodeTwo = true; }
        if (!unchangedEpisodeTwo) throw new InvalidDataException("Episode I Rune recovery broadened the unverified Episode II contract.");
    }

    static void VerifyPendingPointTargets(NeImage image)
    {
        foreach (ushort action in new ushort[] { 0x0b, 0x16, 0x1a, 0x35 })
        {
            var clock = new OpeningCastingSelfTest.CastingClock();
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: clock);
            var pending = action switch
            {
                0x0b => session.MovePlayerInput(12),
                0x16 => session.MovePlayerInput(23),
                0x1a => session.BeginExamine(),
                _ => session.BeginDisarm()
            };
            byte[] save = session.EncodeApplicationSave();
            int state = Word(save, 12);
            if (Word(save, state + 19) != action || Word(session.Data, 0x32a) != action)
                throw new InvalidDataException("Point-target Save As lost its native command.");
            var restored = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: clock);
            var loaded = restored.Snapshot();
            if (Word(restored.Data, 0x32a) != action || loaded.Clock != pending.Clock || loaded.Mana != pending.Mana ||
                (action == 0x35 ? loaded.Disarm is null : action == 0x1a ? loaded.Examine is null : loaded.Door?.Action != action))
                throw new InvalidDataException("Fresh point-target load lost ownership or changed mana/time.");
            var canceled = action switch
            {
                0x35 => restored.CancelDisarm(),
                0x1a => restored.CancelExamine(),
                _ => restored.MoveTargetCursor(21, -1, -1)
            };
            if (canceled.Disarm is not null || canceled.Examine is not null || canceled.Door is not null ||
                Word(restored.Data, 0x32a) != 0 || canceled.Clock != pending.Clock || canceled.Mana != pending.Mana)
                throw new InvalidDataException("Saved point-target cancellation changed gameplay ownership/time.");
        }
    }

    static void VerifyLiveSession(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678);
        byte[] data = session.Data.ToArray();
        ushort level = Word(data, 0x96);
        var objects = new Dictionary<byte, byte[]>();
        for (int index = 1; index < 256; index++)
            if (Word(data, 0x4960 + index * 2) != 0) objects.Add((byte)index, session.MapObject((byte)index).ToArray());
        byte[] expectedCache = LevelStorage.Encode(data, objects, index => Word(data, 0x4960 + index * 2),
            handle => session.ItemRecords.TryGetValue(handle, out byte[]? record) ? record : throw new InvalidDataException($"Live save handle {handle:x4} is unresolved."));

        byte[] save = session.EncodeApplicationSave();
        int table = Word(save, 28);
        uint start = BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(table + level * 4));
        int next = level + 1;
        while (next < 23 && BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(table + next * 4)) == 0) next++;
        uint end = next < 23 ? BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(table + next * 4)) : 0;
        if (Word(save, 0) != 0x7776 || Word(session.Data, 0x3d8c + level * 36) != 0 || Word(session.Data, 0x3d8e + level * 36) != 0 || Word(save, table + 23 * 4 + level * 36 + 6) == 0 || start == 0 || end < start || end > save.Length ||
            !expectedCache.AsSpan().SequenceEqual(save.AsSpan(checked((int)start), checked((int)(end - start)))))
            throw new InvalidDataException("Live session save did not embed the current level cache and native header.");

        var refused = new OpeningGameSession(image, [45, 45, 45, 45]);
        ItemStore.Put(refused.Data, 0x4cbc, 1);
        byte[] beforeRefusal = refused.Data.ToArray();
        try { refused.EncodeApplicationSave(); throw new InvalidDataException("Unrecovered window-list state was silently saved."); }
        catch (InvalidDataException ex) when (ex.Message.Contains("window lists", StringComparison.Ordinal)) { }
        if (!beforeRefusal.AsSpan().SequenceEqual(refused.Data))
            throw new InvalidDataException("Refused live application save changed session state.");

        foreach (ushort page in new ushort[] { 7, 10, 12 })
        {
            var story = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
            story.PresentStoryPage(page);
            string beforeStoryRefusal = JsonSerializer.Serialize(TurnStepDriver.ExportState(story));
            try { story.EncodeApplicationSave(); throw new InvalidDataException("Disabled story host accepted Save."); }
            catch (NotSupportedException ex) when (ex.Message == "Close the story page before saving.") { }
            if (beforeStoryRefusal != JsonSerializer.Serialize(TurnStepDriver.ExportState(story)) || story.Snapshot().Story?.Id != page)
                throw new InvalidDataException("Refused story-window save changed gameplay or closed its page.");
            story.CloseStory();
            if (Word(story.EncodeApplicationSave(), 0) != 0x7776)
                throw new InvalidDataException("Closing the story did not restore Save input.");
        }

        var wrongPhase = new OpeningGameSession(image, [45, 45, 45, 45]); wrongPhase.Data[0x4eb6] = 4;
        byte[] beforePhaseRefusal = wrongPhase.Data.ToArray();
        try { wrongPhase.EncodeApplicationSave(); throw new InvalidDataException("Native save accepted a non-playing game phase."); }
        catch (NotSupportedException ex) when (ex.Message.Contains("game phase 1", StringComparison.Ordinal)) { }
        if (!beforePhaseRefusal.AsSpan().SequenceEqual(wrongPhase.Data))
            throw new InvalidDataException("Refused non-playing-phase save changed session state.");
        Console.WriteLine($"PASS live session application save embeds level{level}'s current cache and refuses unbound window rows, story-page, spell-interaction and non-playing-phase states without mutation.");
    }

    static void VerifyInventoryWindows(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678);
        ushort player = Word(session.Data, 0x4dea);
        var records = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort bag = Word(records[player], 43 + 13 * 5);
        byte[] Record(ushort handle) => records.TryGetValue(handle, out byte[]? raw) ? raw : throw new InvalidDataException("Unresolved test window owner.");
        var windows = new NativeInventoryWindows(640, 480,
            [new(-4, 12, 240, 160, 0, true), new(250, 12, 320, 240, bag, false)]);
        byte[] block = NativeInventoryWindowStorage.Encode(windows, player, Record);
        if (block.Length != 198 || Word(block, 0) != 2 || Word(block, 2) != 640 || Word(block, 4) != 480 ||
            Word(block, 14) != 0xffff || Word(block, 38) != 13 || Word(block, 40) != 0xffff)
            throw new InvalidDataException("Native window header, rectangles or original carried-bag path changed.");
        var restored = NativeInventoryWindowStorage.Decode(block, player, Record);
        if (restored.Width != 640 || restored.Height != 480 || !restored.Views.SequenceEqual(windows.Views))
            throw new InvalidDataException("Native matching-size window descriptors did not round-trip.");
        var fallback = NativeInventoryWindowStorage.Decode(block, player, Record, 800, 600);
        if (fallback.Width != 800 || fallback.Height != 600 || fallback.Views.Count != 2 ||
            !fallback.Views[0].Ground || fallback.Views[1].Owner != bag || fallback.Views[1].Ground)
            throw new InvalidDataException("Native different-size restore did not select ground and carried bag.");

        // Original factory/insertion creates siblings and a nested owner. Move
        // the first sibling through real inventory operations before resaving.
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var store = new ItemStore(world, image); var factory = new GeneratedItemFactory(store, image, world.Player.Data);
        uint random = 0x12345678;
        ushort first = factory.Create(new(0, 1, 16, 1), ref random);
        ushort second = factory.Create(new(0, 1, 16, 1), ref random);
        ushort nested = factory.Create(new(0, 1, 16, 1), ref random);
        ushort carriedBag = store.PlayerSlot(13);
        if (!store.Append(carriedBag, first) || !store.Append(carriedBag, second) || !store.Append(first, nested))
            throw new InvalidDataException("Original containers did not fit the native window ownership setup.");
        var liveViews = new NativeInventoryWindows(640, 480, [new(1, 2, 200, 100, first, false),
            new(4, 5, 200, 100, second, false), new(7, 8, 200, 100, nested, false), new(10, 11, 200, 100, first, false)]);
        byte[] liveBlock = NativeInventoryWindowStorage.Encode(liveViews, store.PlayerHandle, store.Record);
        var liveRestored = NativeInventoryWindowStorage.Decode(liveBlock, store.PlayerHandle, store.Record);
        if (!liveRestored.Views.SequenceEqual(liveViews.Views) || !NativeInventoryWindowStorage.Path(nested, store.PlayerHandle, store.Record).SequenceEqual(new ushort[] { 13, 0, 0 }))
            throw new InvalidDataException("Sibling, duplicate or nested native window owners were merged or misbound.");
        store.Remove(carriedBag, first);
        if (!store.Append(carriedBag, first)) throw new InvalidDataException("Native window owner reorder failed.");
        byte[] moved = NativeInventoryWindowStorage.Encode(liveViews, store.PlayerHandle, store.Record);
        if (Word(moved, 16) != 1 || Word(moved, 40) != 0 || Word(moved, 64) != 1 || Word(moved, 66) != 0 ||
            Word(store.Record(second), 36) != 0)
            throw new InvalidDataException("Native window save retained stale sibling/nested slots or altered an empty bag.");

        byte[] save = session.EncodeApplicationSave();
        var original = NativeApplicationSaveReader.Decode(save, session.Data);
        byte[] saveData = original.Data.ToArray();
        ItemStore.Put(saveData, 0x4128, 640); ItemStore.Put(saveData, 0x412a, 480);
        byte[] sizedEmpty = NativeApplicationSavePrefix.Encode(saveData, handle => original.Items[handle], original.CachePayloads);
        int windowOffset = Word(sizedEmpty, 24);
        if (Word(sizedEmpty, windowOffset) != 0 || Word(sizedEmpty, windowOffset + 2) != 640 || Word(sizedEmpty, windowOffset + 4) != 480)
            throw new InvalidDataException("Native zero-window save lost valid nonzero host dimensions.");
        ushort originalPlayer = Word(original.Data, 0x4dea), originalBag = Word(original.Items[originalPlayer], 43 + 13 * 5);
        var saveWindows = new NativeInventoryWindows(640, 480,
            [windows.Views[0], windows.Views[1] with { Owner = originalBag }]);
        byte[] withWindows = NativeApplicationSavePrefix.Encode(saveData, handle => original.Items[handle], original.CachePayloads, saveWindows);
        var roundTrip = NativeApplicationSaveReader.Decode(withWindows, session.Data);
        ushort decodedPlayer = Word(roundTrip.Data, 0x4dea), decodedBag = Word(roundTrip.Items[decodedPlayer], 43 + 13 * 5);
        if (roundTrip.Windows.Views.Count != 2 || !roundTrip.Windows.Views[0].Ground || roundTrip.Windows.Views[1].Owner != decodedBag ||
            Word(roundTrip.Data, 0x4128) != 640 || Word(roundTrip.Data, 0x412a) != 480)
            throw new InvalidDataException("Application-save window owners did not rebind to fresh inventory handles.");

        void Reject(byte[] invalid, string reason)
        {
            try { _ = NativeInventoryWindowStorage.Decode(invalid, player, Record); }
            catch (InvalidDataException) { return; }
            throw new InvalidDataException($"Native window decoder accepted {reason}.");
        }
        byte[] malformed = block.ToArray(); ItemStore.Put(malformed, 0, 9); Reject(malformed, "more than eight rows");
        malformed = block.ToArray(); malformed.AsSpan(38, 16).Clear(); Reject(malformed, "an unterminated path");
        malformed = block.ToArray(); ItemStore.Put(malformed, 38, 15); Reject(malformed, "a path beyond the player slots");
        ItemStore.Put(records[bag], 10, bag);
        try { _ = NativeInventoryWindowStorage.Encode(windows, player, Record); throw new InvalidOperationException("Cyclic window ancestry was saved."); }
        catch (InvalidDataException) { }
        Console.WriteLine("PASS native198-byte inventory-window format preserves original ownership, live paths and host dimensions; mismatched-size defaults and malformed paths are explicit.");
    }

    static void VerifyImportedMarket(NeImage[] games, byte[] fixture, bool phaseDoor)
    {
        var imported = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], fixture);
        var game = new EpisodeTwoStartSession(games[1], imported, importedPartOne: true, showPartOneStory: true);
        game.AdvanceStory();
        void Walk(string steps)
        {
            foreach (char step in steps)
                if (!game.Move((ushort)(step - '0')).Moved) throw new InvalidDataException($"Imported market walk stopped at {game.Snapshot().X},{game.Snapshot().Y}.");
        }
        void Restart(int level, int x, int y)
        {
            var before = game.Snapshot();
            var saved = game.EncodeApplicationSave();
            var loaded = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], saved);
            var next = new EpisodeTwoStartSession(games[1], loaded, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, coldStartConnector: true,
                readLocalClock: () => new DateTime(1993, 8, 7, 14, 22, 9), startupTimeZone: StartupClockRules.CompiledDefault);
            var after = next.Snapshot();
            if (after.Level != level || after.X != x || after.Y != y || after.Clock != before.Clock ||
                after.Health != before.Health || after.Mana != before.Mana ||
                !after.Attributes.SequenceEqual(before.Attributes) || !after.Map.SequenceEqual(before.Map) ||
                ItemStore.Read32(loaded.Player.Data, 0x4fca) != ItemStore.Read32(game.World.Player.Data, 0x4fca) ||
                loaded.Player.Data[0x4fce] != 1 || loaded.ObjectHandles.Values.Distinct().Count() != loaded.MapObjects.Count)
                throw new InvalidDataException($"Imported market restart changed level {level}.");
            const int stock = 0x436 + 4 * 14;
            if (InventoryGraphDifference(Word(loaded.Player.Data, stock), Word(game.World.Player.Data, stock),
                h => loaded.Player.Items.GetValueOrDefault(h), h => game.World.Player.Items[h]) is string difference)
                throw new InvalidDataException($"Imported shop inventory changed. {difference}");
            game = next;
        }
        Walk("3333311");
        Restart(0, 33, 21);
        if (game.Snapshot().Merchant?.Type != 4) throw new InvalidDataException("Imported shop lost on reload.");
        Walk("55777771111111877888881111111111");
        Restart(1, 51, 39);
        Walk(new string('8', 15) + "7" + new string('8', 23) + "1");
        Restart(2, 12, 24);
        Walk("1111111111111111111777777777");
        if (game.Snapshot().Story?.Page != 3) throw new InvalidDataException("Imported market walk missed Shade.");
        game.AdvanceStory();
        Walk("33333333355555555557771");
        game.Move(10);
        Restart(3, 26, 41);
        Walk("555567");
        game.Move(10);
        Restart(4, 36, 42);
        // Merchant detour adds 350 ticks to the prepared import route.
        for (int i = 0; i < 39; i++) game.Move(9);
        game.ChooseLevelUpSpell(phaseDoor ? 4 : 0);
        void Descend(string route, int level, int x, int y)
        {
            foreach (char step in route)
            {
                if (step == 'H') game.CastSpell(0);
                else game.Move(step == 'S' ? (ushort)42 : (ushort)(step - '0'));
            }
            game.Move(10);
            Restart(level, x, y);
        }
        Descend("8" + new string('7', 29) + "8888", 5, 45, 24);
        var landing = game;
        game = new EpisodeTwoStartSession(games[1], EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], landing.EncodeApplicationSave()),
            importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
        game.Move(9);
        Restart(4, 2, 37);
        game.Move(10);
        Restart(5, 45, 24);
        game = landing;
        Descend("1111877677777777777777776687777777788888SS77777781111111", 6, 53, 3);
        Descend("3", 7, 45, 24);
        foreach (char step in "111111111887S444SS")
            game.Move(step == 'S' ? (ushort)42 : (ushort)(step - '0'));
        var door = game.Snapshot();
        if (door.Clock != 10875 || door.Health != 15 || ItemStore.Read32(game.World.Player.Data, 0x4fca) != 0x194196bd ||
            Convert.ToHexStringLower(SHA256.HashData(door.Map)) != "91fc65bdcd6c16c9bae3cc3433dafbb5aea34184d4c89dbae92a1615b9d4b657")
            throw new InvalidDataException("Imported Goblin encounter differs from CASTLE2.");
        Descend("7777777777777777787777766777777", 8, 4, 47);
        Descend("12333333333333332S332233321233333333333211222S21888777778111182222222222228777777777666S77787777777888S766668", 9, 45, 24);
        Descend("566677777777777765555555555666687777777788888S777777811111555554332111111111111111111111112345", 10, 60, 41);
        Descend("5466678776678877776445", 11, 45, 24);
        Descend("566677777777777765555555555666687777777788888SS777777811111", 12, 29, 29);
        Descend("555555555555555777777777777777777767765555555443344", 13, 45, 24);
        Descend("566677777777777765555555555666687777777788888SS7771111111111111111111111112345", 14, 6, 1);
        Descend("3", 15, 45, 24);
        Descend("11111111878S87777777777777777877777887776665", 16, 20, 4);
        Descend("333333434443333333333333333346666666666666666668", 17, 44, 52);
        Descend(phaseDoor ? "1187887767777777777777778222287777777788888S777777811111" : "HH1187887767777777777777778222287777777788888S7777777111111", 18, 51, 45);
        Descend("4566", 19, 23, 54);
        Descend("2234433333211112333321877777777777777777777777777787777777", 20, 51, 45);
        Descend(phaseDoor ? "SSSSSS4566" : "4566", 21, 45, 57);
        Descend("288811", 22, 56, 44);
        if (phaseDoor)
        {
            var arrival = game;
            Restart(22, 56, 44);
            game.CastSpell(4);
            game.CastSpell(4);
            Walk("111");
            var wake = game.Snapshot();
            if (wake.Clock != 35100 || wake.Health != 1 || ItemStore.Read32(game.World.Player.Data, 0x4fca) != 0x9f9c4752 ||
                Convert.ToHexStringLower(SHA256.HashData(wake.Map)) != "8eb89b4d03af927f013722a8177b7d7c88e9e9b50ee186b7e06720f7ce59f366")
                throw new InvalidDataException("Imported Horned Devil wake differs from CASTLE2.");
            Walk("11");
            var attack = game.Snapshot();
            if (attack.Clock != 35150 || attack.Health != -21 || game.World.Player.Data[0x4fce] != 4 ||
                ItemStore.Read32(game.World.Player.Data, 0x4fca) != 0x6dc96e17 ||
                Convert.ToHexStringLower(SHA256.HashData(attack.Map)) != "7d0f698c7e388e3f9d813ef313c0b290ab563dd1540d6c945336eb531088bd57")
                throw new InvalidDataException("Imported Horned Devil attack differs from CASTLE2.");

            game = arrival;
            Restart(22, 56, 44);
            game.CastSpell(4);
            game.CastSpell(4);
            Descend("151515151515151511111", 23, 22, 3);
            Descend("3", 24, 56, 44);
            void CheckImportedTurn(uint tick, uint rng, string mapHash, int health = 2)
            {
                var state = game.Snapshot();
                if (state.Clock != tick || state.Health != health || ItemStore.Read32(game.World.Player.Data, 0x4fca) != rng ||
                    Convert.ToHexStringLower(SHA256.HashData(state.Map)) != mapHash)
                    throw new InvalidDataException($"Imported Level {state.Level} differs from CASTLE2 at {tick}.");
            }
            CheckImportedTurn(35625, 0x84eae0ac, "e13fef7c66ae4a6629dc1fc03e68ab6f76ae9b3e449642714996192ede7c703d");
            var level24 = game;
            Restart(24, 56, 44);
            Walk("4");
            CheckImportedTurn(35650, 0x973e06de, "71fa66103e9db67dc3fa171c585764bfb15e861542f3fa5d3ff7f0ae3d244e72");

            game = level24;
            for (int i = 0; i < 3; i++) game.CastSpell(4);
            Descend("111", 25, 44, 52);
            CheckImportedTurn(35875, 0xb434dad6, "ff8fcb672ddcb1ac4ca13a7af5ce6ae122eaf316399ab62ac6c1d416c80ddc78");
            Walk("1");
            CheckImportedTurn(35900, 0xc0813a05, "54dc4d72f1af5997b87de95ad3410650312e5fdf48b550e1ce8de73957e723a7");
            Walk("1");
            CheckImportedTurn(36525, 0x5b75e85b, "143a5eb97e2f074d2984a02a1d3cc492e805e794f13bb05e93ab17ee04dc5c2a", health: 3);
            if (game.Snapshot().Mana != 1 || Word(game.World.Player.Data, 0x23a) != 0 || Word(game.World.Player.Data, 0x23c) != 0 ||
                !game.World.Player.Data.AsSpan(0x4d59, 6).SequenceEqual(new byte[] { 1, 0, 0, 10, 2, 5 }))
                throw new InvalidDataException("Imported sleep wait failed to finish the year rollover.");
            Walk("8788");
            var beforePool = game;
            Restart(25, 40, 47);
            game.CastSpell(4);
            Walk("77776");
            CheckImportedTurn(36800, 0x1b9078ae, "27462a173df9afc88d4529c4f22a5b2fb8ef08de35588bfbc634e5576743d1a3", health: 4);
            Walk("677777777777777776777777777788888");
            game.Move(42);
            game.Move(42);
            CheckImportedTurn(38825, 0x859495ac, "14fbd355b4de33a3767c8ed8959b777dc5e57ef717b3e78db739ce9c68e54d26", health: 7);
            Walk("777");
            for (int i = 0; i < 56; i++) game.Move(42);
            CheckImportedTurn(72525, 0x5f9c18a9, "3a09261c65c471a0c717a92b06f142d72d7d171e46898aa9f6b767cf265d4ea6", health: 17);
            Walk(new string('1', 15));
            game.CastSpell(4);
            Descend("1112345", 26, 60, 41);
            CheckImportedTurn(73150, 0xb0951638, "bb6517115bb2b9c36ed65f1e5cb6a75183f6db99b51b11ffe187efeb1c4c1f0f", health: 17);
            Walk("5");
            CheckImportedTurn(73175, 0x527cbd84, "aa96443c376d4b5c95f76bcbc1e40e35672cd8da23da5923671b6b77114a38b6", health: 17);
            Walk("655678777777777776445");
            CheckImportedTurn(73725, 0x1c6234d7, "4c8ea8fdb05345066ee4a79f2d1125f388afbba87f6afac824d99c1c13df65f7", health: 17);
            game.Move(10);
            Restart(27, 17, 32);
            CheckImportedTurn(73750, 0xa89a7d5e, "5ecd9f9051e6a9568596123af1635781f928eda8ad1be2692164e4307cb602f6", health: 17);
            var level27 = game;
            Restart(27, 17, 32);
            Walk("1");
            CheckImportedTurn(73775, 0xa246c3b4, "7732ccf2baa2d3c3ef999bf6976972e58a7247bcd300848c2fdd9d22b04c9b38", health: 17);
            game = level27;
            Restart(27, 17, 32);
            Walk("55533333333");
            CheckImportedTurn(74025, 0xa776d5d2, "ab01e7857dcc0fbdb6174b336f32b1fd0a5f59b90405644e290203724a2f9952", health: 17);
            Walk("33333433333");
            CheckImportedTurn(74325, 0x97bd5a02, "989af8ef151cae831c7e1b8ad3a6efc1b099d51c45bfcbf51a61b3ee2824026e", health: 17);
            if (game.Scene().Operations.Count == 0) throw new InvalidDataException("Missing Level 27 room scene.");
            game = level27;
            Walk("55555");
            CheckImportedTurn(73875, 0x63b2683a, "e8415060c03fba06f8a6c48dd9b4f3172ad4953354b59246059cbbc0018d6c0c", health: 12);
            Walk("5555" + new string('3', 29));
            CheckImportedTurn(74700, 0x37a38166, "89ec427a22cb1fccbf426c2400766476c36b4336160d4cf8037b65c2b63d898b", health: 13);
            var blade = game;
            void SearchFromBlade(int searches)
            {
                game = blade;
                Restart(27, 46, 41);
                for (int i = 0; i < searches; i++) game.Move(42);
            }
            SearchFromBlade(56);
            CheckImportedTurn(108300, 0xd8225226, "8d53f6476042521bf9969685e872c54d7b8eb1d6fb3fa95e311933f75f2f7c4c", health: 17);
            if (game.Snapshot().Mana != 1) throw new InvalidDataException("Level 27 year did not restore mana.");
            Restart(27, 46, 41);
            SearchFromBlade(55);
            Walk("33221111188888");
            CheckImportedTurn(108075, 0x4aac5b8a, "aba926f9d710a62e10f7f02f0b95d0dfef160f679e806bdc2950f685343bbd58", health: 17);
            void Teleport(int searches)
            {
                SearchFromBlade(searches);
                Walk("33");
                if (searches == 5)
                    CheckImportedTurn(77775, 0x46e8a974, "aae31bd7291a9d5ca0aa2ff4b31d2367bf0fa7fd956c8586530485dcabd20354", health: 17);
                Walk("22111118888817777777");
            }
            Teleport(5);
            CheckImportedTurn(78275, 0x7ba0e5e0, "b3b970ebb07f4c5788b05772a4bb58816b4dc46183e8de9dd96aa41bd0b511c1", health: 17);
            Teleport(21);
            CheckImportedTurn(87875, 0x0377df9f, "43b10b88f8f16c8878dca9bf7c0c5737df720731b2a934bd348af450a39668ab", health: 17);
            if (game.Scene().Operations.Count == 0) throw new InvalidDataException("Missing Level 27 throne scene.");
            game.Move(5);
            CheckImportedTurn(87925, 0xebb1412e, "0dcfd676157a6d34d8506d84bac5d6a11aa05e1cfd916dd6dde2a40f922af89f", health: -3);
            Teleport(7);
            Walk("11111111");
            CheckImportedTurn(79700, 0xcaf56454, "7ac9c83778023cb62689a5595e98dff12eca2124324917dee87d1e35b2794a40", health: 17);
            if (game.Scene().Operations.Count == 0) throw new InvalidDataException("Missing Level 27 chamber scene.");
            Walk("1");
            CheckImportedTurn(79725, 0xef7cb772, "8913b42223ce8f8d3c3d734898deb3e33979095fdbbcf494fe002f4449708a86", health: -14);

            game = beforePool;
            Walk("7");
            if (game.Scene().Operations.Count == 0) throw new InvalidDataException("Missing Level 25 corridor scene.");
            Walk("7");
            CheckImportedTurn(36675, 0x2292afe0, "8cbe5ea489dc862f1b420bce9b56927dcca55c49e9bca8f3ee47928b4f4c54e4", health: 4);
            if (game.Snapshot().Mana != 0) throw new InvalidDataException("Level 25 glyph did not drain mana.");
            Walk("67777777777777778");
            Restart(27, 9, 43);
            CheckImportedTurn(37100, 0x59722a47, "bfe69acf7adc750ca046cf3ea3416f0f05ff3207ef85a925a46d7e64c6303f10", health: 4);
            if (Word(game.World.Player.Data, 0x3d9c + 26 * 36) != 0)
                throw new InvalidDataException("The trapdoor created a cache for unvisited Level 26.");
            Walk("1");
            CheckImportedTurn(37125, 0x4e4edb25, "61a562f9169ac78a46b9cc6a87e20ad241852481a5cdf8f48efb20fd2157e23a", health: 4);

            game = arrival;
            Walk("46548566678777777768888888");
            var death = game.Snapshot();
            var player = game.World.Player;
            byte[] roster = player.Items[Word(player.Data, 0x4fd2)];
            byte[] first = player.Items[Word(roster, 4)];
            if (first[1] != 134 || ItemStore.Read32(first, 14) != death.Clock ||
                death.Clock != 35600 || death.Health != -6 || game.World.Player.Data[0x4fce] != 4 ||
                ItemStore.Read32(game.World.Player.Data, 0x4fca) != 0xe43b18aa ||
                Convert.ToHexStringLower(SHA256.HashData(death.Map)) != "da90e5ddaa311c1bc16d5c0fc1a1268a249826bcbab1f5a010777df2856061be")
                throw new InvalidDataException("Imported lethal lightning glyph differs from CASTLE2.");
            return;
        }
        Descend("4654856667877777776888888888888H81111111111111112222222287777777766777777777", 23, 27, 55);
        if (game.Snapshot() is not { Clock: 36750, Health: 15 })
            throw new InvalidDataException("Unexpected imported market arrival on Level 23.");
    }

    static void VerifyLargeCacheLayout(NeImage[] games, string evidenceRoot)
    {
        byte[] winner = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-page15-winner-episode-1.bin"));
        VerifyImportedMarket(games, winner, phaseDoor: false);
        VerifyImportedMarket(games, winner, phaseDoor: true);
        byte[] effects = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-effect-lists-episode-1.bin"));
        winner = [.. winner.AsSpan(0, BinaryPrimitives.ReadInt32LittleEndian(winner.AsSpan(32))),
                  .. effects.AsSpan(BinaryPrimitives.ReadInt32LittleEndian(effects.AsSpan(32)))];
        byte[] sourceData = OpeningGameRecovery.Create(games[0], winner.AsSpan(132, 4)).Player.Data;
        var decoded = NativeApplicationSaveReader.Decode(winner, sourceData);
        byte[] native = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-generated-level20-episode-1.bin"));
        int nativeTable = Word(native, 28);
        uint nativeStart = BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(nativeTable + 20 * 4));
        uint nativeEnd = BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(nativeTable + 22 * 4));
        byte[] largeCache = native.AsSpan(checked((int)nativeStart), checked((int)(nativeEnd - nativeStart))).ToArray();
        for (byte level = 0; level < 18; level++)
        {
            if (!decoded.CachePayloads.TryAdd(level, largeCache)) continue;
            ItemStore.Put(decoded.Data, 0x3d8c + level * 36, (ushort)(0x6000 + level * 2));
        }
        var caches = decoded.CachePayloads;
        byte[] save = NativeApplicationSavePrefix.Encode(decoded.Data, handle => decoded.Items[handle], caches, decoded.Windows);
        int table = Word(save, 28);
        uint[] offsets = Enumerable.Range(0, 23).Select(index => BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(table + index * 4))).ToArray();
        uint effectsOffset = BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(32));
        var restored = NativeApplicationSaveReader.Decode(save, sourceData);
        if (effectsOffset <= ushort.MaxValue || effectsOffset != offsets[22] || offsets[0] != table + 23 * 4 + 22 * 40 ||
            restored.CachePayloads.Count != caches.Count || caches.Any(pair =>
                !restored.CachePayloads.TryGetValue(pair.Key, out byte[]? payload) || !payload.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("Large multi-floor save did not keep the timed-effect block addressable and round-trip all floor caches.");
        // Reconstruct the old effects-first stream to cover upgrades without changing a user's file.
        int first = (int)offsets[0], length = restored.EffectsLength;
        byte[] legacy = save.ToArray();
        save.AsSpan((int)effectsOffset).CopyTo(legacy.AsSpan(first));
        save.AsSpan(first, (int)effectsOffset - first).CopyTo(legacy.AsSpan(first + length));
        ItemStore.Put32(legacy, 32, (uint)first);
        for (int i = 0; i < offsets.Length; i++)
            if (offsets[i] != 0) ItemStore.Put32(legacy, table + i * 4, offsets[i] + (uint)length);
        using var sceneStream = new GZipStream(File.OpenRead(Path.Combine(evidenceRoot, "episode-2-level1-scene-oracle.json.gz")), CompressionMode.Decompress);
        using var sceneEvidence = JsonDocument.Parse(sceneStream);
        var frame = sceneEvidence.RootElement.GetProperty("importedLevelOne");
        if (frame.GetProperty("transitionResultSha256").GetString() != "9f1dff9ac21f1e9e4059e2f5b17a56f722f9fdddb8e69e9873da5727020a2f57" ||
            frame.GetProperty("simpleOperationSha256").GetString() != "0f2e806259e65ade28b5c0480e05c4a8facd5bab9e1c7ed81f01942424da32bb")
            throw new InvalidDataException("Native imported Level 1 scene evidence changed.");
        var expected = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], winner);
        foreach (var stream in new[] { save, legacy })
        {
            var imported = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], stream);
            if (!expected.Player.Data.AsSpan().SequenceEqual(imported.Player.Data))
                throw new InvalidDataException("Large winner import changed Episode II player state.");
            var session = new EpisodeTwoStartSession(games[1], imported, importedPartOne: true, showPartOneStory: true);
            session.AdvanceStory();
            // This Level 1 effect trace starts at the native cold-load exit rather than the saved town tile.
            byte[] legacyTown = session.EncodeApplicationSave();
            legacyTown.AsSpan(Word(legacyTown, 12) + 56, 8).Clear();
            var reload = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], legacyTown);
            var resumed = new EpisodeTwoStartSession(games[1], reload, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, coldStartConnector: true);
            foreach (int pointer in new[] { 0x40c, 0x40e })
            {
                byte[] queue = expected.Player.Items[Word(expected.Player.Data, pointer)];
                if (!queue.AsSpan().SequenceEqual(reload.Player.Items[Word(reload.Player.Data, pointer)]))
                    throw new InvalidDataException("Episode II reload changed imported timed effects.");
            }
            if (!resumed.Move(1).Moved) throw new InvalidDataException("Imported player could not move after reloading.");
            var before = resumed.World.Player;
            byte[] fast = before.Items[Word(before.Data, 0x40e)];
            byte[] snapshot = before.Data.ToArray();
            ItemStore.Put(fast, 6, 0xffff);
            try { _ = resumed.Move(1); throw new InvalidDataException("Unsupported imported effect was silently skipped."); }
            catch (NotSupportedException ex) when (ex.Message == "This timed effect needs additional effect integration.") { }
            if (!snapshot.AsSpan().SequenceEqual(resumed.World.Player.Data) || Word(fast, 4) != 30)
                throw new InvalidDataException("Rejected imported effect consumed a turn.");
            ItemStore.Put(fast, 6, 62);
            ushort flight = Word(before.Data, 0x4a34);
            if (!resumed.Move(1).Moved) throw new InvalidDataException("Imported player could not move on Level 1.");
            var after = resumed.World.Player;
            if (Word(after.Items[Word(after.Data, 0x40e)], 4) != 29 ||
                Word(after.Data, 0x4a34) != unchecked((ushort)(flight - 1)) ||
                Word(after.Items[Word(after.Data, 0x40c)], 4) != 5)
                throw new InvalidDataException("Level 1 movement did not dispatch the imported fast effect exactly once.");
            var saved = resumed.EncodeApplicationSave();
            byte[] invalid = saved.ToArray();
            invalid[128 + 0x4e23 - 0x4dee] = 64;
            try { _ = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], invalid); throw new InvalidDataException("Accepted an out-of-map Level 1 player."); }
            catch (InvalidDataException ex) when (ex.Message == "Invalid Episode Two level-one corridor cache.") { }
            var restoredFloor = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], saved);
            var restarted = new EpisodeTwoStartSession(games[1], restoredFloor, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, coldStartConnector: true);
            var scene = restarted.Scene();
            var nativeDraws = frame.GetProperty("operations").EnumerateArray().Select(EpisodeTwoSceneGraphicsRecovery.ReadOperation).ToArray();
            if (nativeDraws.Length != 635 || !scene.Operations.Take(634).SequenceEqual(nativeDraws.Take(634)) ||
                scene.Operations[^1] != (nativeDraws[^1] with { Y = 38 * 32 }) ||
                scene.Operations.Count != 635 || !scene.Operations.SequenceEqual(resumed.Scene().Operations))
                throw new InvalidDataException("Level 1 reload lost the imported corridor or player overlay.");
            if (!restarted.Move(1).Moved || !resumed.Move(1).Moved ||
                !restarted.EncodeApplicationSave().AsSpan().SequenceEqual(resumed.EncodeApplicationSave()))
                throw new InvalidDataException("Level 1 restart diverged from uninterrupted movement.");
        }
        Console.WriteLine($"PASS large multi-floor save ({save.Length} bytes): {caches.Count} caches round-trip with 32-bit timed-effect offset after all cache payloads.");
    }

    static void VerifyManagedLoad(NeImage image, string evidenceRoot)
    {
        var source = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678);
        ItemStore.Put32(source.Data, 0x4eb2, 0x89abcdef);
        source.Data[0x4eb7] = 0x18;
        OpeningSnapshot expected = source.Snapshot(); byte[] expectedMap = source.Data.Slice(0xce2, 0x3000).ToArray();
        byte[] save = source.EncodeApplicationSave();
        var restored = OpeningGameSession.RestoreApplicationSave(image, save, 0xdeadbeef);
        OpeningSnapshot actual = restored.Snapshot();
        if (expected.X != actual.X || expected.Y != actual.Y || expected.Health != actual.Health || expected.MaximumHealth != actual.MaximumHealth ||
            expected.Mana != actual.Mana || expected.MaximumMana != actual.MaximumMana || expected.Level != actual.Level || expected.Clock != actual.Clock ||
            expected.Female != actual.Female || expected.Wallet != actual.Wallet || expected.Bank != actual.Bank || expected.Area != actual.Area ||
            !expected.Calendar.AsSpan().SequenceEqual(actual.Calendar) || !expected.Attributes.AsSpan().SequenceEqual(actual.Attributes) ||
            !expected.Bag.Select(item => (item.Name, item.Price, item.CanEquip, item.CanSell, item.CanUse)).SequenceEqual(actual.Bag.Select(item => (item.Name, item.Price, item.CanEquip, item.CanSell, item.CanUse))) ||
            !expected.Equipment.Select(item => (item.Label, item.Name, item.CanRemove)).SequenceEqual(actual.Equipment.Select(item => (item.Label, item.Name, item.CanRemove))) ||
            !expected.Spells.SequenceEqual(actual.Spells) || !expectedMap.AsSpan().SequenceEqual(restored.Data.Slice(0xce2, 0x3000)) ||
            ItemStore.Read32(restored.Data, 0x4eb2) != 0x89abcdef || restored.Data[0x4eb7] != 0x18)
            throw new InvalidDataException("Managed native application-save load changed the opening player or map state.");

        source.Data[0x4cef] = 1;
        byte[] weakenedAttributeSave = source.EncodeApplicationSave();
        var weakenedAttributeLoad = OpeningGameSession.RestoreApplicationSave(image, weakenedAttributeSave, 0xdeadbeef);
        if (weakenedAttributeLoad.Data[0x4cef] != 1 ||
            OpeningGameSession.RestoreApplicationSave(image, weakenedAttributeLoad.EncodeApplicationSave(), 0xdeadbeef).Data[0x4cef] != 1)
            throw new InvalidDataException("Native application-save round trip rejected or changed a permanently reduced player attribute.");

        byte[] nativeOpening = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-stream-episode-1.bin"));
        var nativeRestored = OpeningGameSession.RestoreApplicationSave(image, nativeOpening, 0x12345678);
        _ = nativeRestored.Snapshot();

        byte[] nativeUiSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "..", "runtime", "wine-11", "episode-1-ui-save-codexprobe.cwg"));
        if (!LevelStorage.HasValidNativePadding(new byte[5], 0) ||
            !LevelStorage.HasValidNativePadding([0, 1, 255], 0) ||
            !LevelStorage.HasValidNativePadding([0, 1, 255], 3) ||
            LevelStorage.HasValidNativePadding([0, 1], -1) || LevelStorage.HasValidNativePadding([0, 1], 3))
            throw new InvalidDataException("Native cache parsing must ignore unused suffix bytes while retaining consumed-body bounds.");
        var uiRestored = OpeningGameSession.RestoreApplicationSave(image, nativeUiSave, 0x12345678);
        OpeningSnapshot uiState = uiRestored.Snapshot();
        var uiScene = uiRestored.Scene().Scene;
        var uiRoundTrip = OpeningGameSession.RestoreApplicationSave(image, uiRestored.EncodeApplicationSave(), 0x12345678);
        OpeningSnapshot uiRoundTripState = uiRoundTrip.Snapshot();
        int uiMapDifference = uiRestored.Data.Slice(0xce2, 0x3000).IndexOfAnyExcept(uiRoundTrip.Data.Slice(0xce2, 0x3000));
        if (uiState.Area != 0 || uiScene.Width != 27 || uiScene.Height != 28 ||
            uiRoundTripState.Area != uiState.Area || uiRoundTripState.Clock != uiState.Clock || uiMapDifference >= 0)
            throw new InvalidDataException($"Managed application-save load/round trip changed the original UI save: area {uiState.Area}/{uiRoundTripState.Area}, clock {uiState.Clock}/{uiRoundTripState.Clock}, scene {uiScene.Width}x{uiScene.Height}, map difference {uiMapDifference}.");

        var suffixSource = NativeApplicationSaveReader.Decode(nativeUiSave, uiRestored.Data);
        var suffixedCaches = suffixSource.CachePayloads.ToDictionary(pair => pair.Key,
            pair => pair.Value.Concat(Enumerable.Range(0,257).Select(index => (byte)index)).ToArray());
        byte[] suffixedSave = NativeApplicationSavePrefix.Encode(suffixSource.Data, handle => suffixSource.Items[handle], suffixedCaches, suffixSource.Windows);
        var suffixRestored = OpeningGameSession.RestoreApplicationSave(image, suffixedSave, 0x12345678);
        var suffixState = suffixRestored.Snapshot();
        if (suffixState.Area != uiState.Area || suffixState.Clock != uiState.Clock || suffixState.Health != uiState.Health ||
            !suffixRestored.Data.Slice(0xce2,0x3000).SequenceEqual(uiRestored.Data.Slice(0xce2,0x3000)))
            throw new InvalidDataException("Unused nonzero native-cache suffix changed original-save restoration.");

        byte[] nativeDungeon = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-generated-level-episode-1.bin"));
        var dungeonRestored = OpeningGameSession.RestoreApplicationSave(image, nativeDungeon, 0x12345678);
        OpeningSnapshot dungeonState = dungeonRestored.Snapshot();
        if (dungeonState.Area != 3 || dungeonState.Clock != 12_345_678 || dungeonRestored.Data[0x480] != 48 || dungeonRestored.Data[0x482] != 48)
            throw new InvalidDataException("Managed application-save load did not restore the native generated-level3 player state.");

        foreach (var (level, size) in new[] { (4, 56), (5, 64), (6, 64), (10, 64), (11, 64), (12, 64), (13, 64), (14, 64), (15, 64), (16, 64), (17, 64), (18, 64), (19, 64), (20, 64) })
        {
            byte[] nativeGenerated = File.ReadAllBytes(Path.Combine(evidenceRoot, $"application-save-generated-level{level}-episode-1.bin"));
            var generatedRestored = OpeningGameSession.RestoreApplicationSave(image, nativeGenerated, 0x12345678);
            OpeningSnapshot generatedState = generatedRestored.Snapshot();
            var generatedScene = generatedRestored.Scene().Scene;
            byte[] generatedMap = generatedRestored.Data.Slice(0xce2, 0x3000).ToArray();
            var generatedRoundTrip = OpeningGameSession.RestoreApplicationSave(image, generatedRestored.EncodeApplicationSave(), 0x12345678);
            if (generatedState.Area != level || Word(generatedRestored.Data, 0x480) != size || Word(generatedRestored.Data, 0x482) != size ||
                generatedScene.Width != size || generatedScene.Height != size || generatedRoundTrip.Snapshot().Area != level ||
                !generatedMap.AsSpan().SequenceEqual(generatedRoundTrip.Data.Slice(0xce2, 0x3000)))
                throw new InvalidDataException($"Managed native application-save load/round trip changed generated level{level}.");
        }

        byte[] nativeDiskCache = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-cache-roundtrip-episode-1.bin"));
        using JsonDocument diskCacheEvidence = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot, "application-save-cache-roundtrip-episode-1.json")));
        int diskCacheLevel = diskCacheEvidence.RootElement.GetProperty("levelCacheSlot").GetInt32();
        int diskCacheBytes = diskCacheEvidence.RootElement.GetProperty("cacheBytes").GetInt32();
        int diskCacheOffset = diskCacheEvidence.RootElement.GetProperty("cacheStreamOffset").GetInt32();
        string diskCacheHash = diskCacheEvidence.RootElement.GetProperty("cacheSha256").GetString()!;
        var diskCacheRestored = OpeningGameSession.RestoreApplicationSave(image, nativeDiskCache, 0x12345678);
        byte[] diskCacheSave = diskCacheRestored.EncodeApplicationSave();
        var diskCacheRoundTrip = OpeningGameSession.RestoreApplicationSave(image, diskCacheSave, 0x12345678);
        int diskCacheTable = Word(diskCacheSave, 28);
        uint diskCacheStart = BinaryPrimitives.ReadUInt32LittleEndian(diskCacheSave.AsSpan(diskCacheTable + diskCacheLevel * 4));
        uint diskCacheEnd = 0;
        for (int next = diskCacheLevel + 1; next <= 22; next++)
        {
            uint candidate = BinaryPrimitives.ReadUInt32LittleEndian(diskCacheSave.AsSpan(diskCacheTable + next * 4));
            if (candidate != 0) { diskCacheEnd = candidate; break; }
        }
        if (diskCacheStart == 0 || diskCacheEnd <= diskCacheStart || diskCacheEnd - diskCacheStart != diskCacheBytes ||
            Word(diskCacheRestored.Data, 0x3d8c + diskCacheLevel * 36) != 0 ||
            Word(diskCacheRestored.Data, 0x3d8e + diskCacheLevel * 36) == 0 ||
            !SHA256.HashData(diskCacheSave.AsSpan((int)diskCacheStart, diskCacheBytes)).AsSpan().SequenceEqual(
                Convert.FromHexString(diskCacheHash)) ||
            !diskCacheSave.AsSpan((int)diskCacheStart, diskCacheBytes).SequenceEqual(nativeDiskCache.AsSpan(diskCacheOffset, diskCacheBytes)) ||
            diskCacheRoundTrip.Snapshot().Area != 0 ||
            !diskCacheRestored.Data.Slice(0xce2, 0x3000).SequenceEqual(diskCacheRoundTrip.Data.Slice(0xce2, 0x3000)))
            throw new InvalidDataException("Managed disk-cache application-save round trip changed the level2 payload or active opening map.");

        byte[] nativeEffects = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-effect-lists-episode-1.bin"));
        using JsonDocument effectEvidence = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot, "application-save-effect-lists-episode-1.json")));
        var effectRestored = OpeningGameSession.RestoreApplicationSave(image, nativeEffects, 0x12345678);
        var effectRoundTrip = OpeningGameSession.RestoreApplicationSave(image, effectRestored.EncodeApplicationSave(), 0x12345678);
        OpeningSnapshot effectState = effectRestored.Snapshot(), effectAgainState = effectRoundTrip.Snapshot();
        byte[] effectMap = effectRestored.Data.Slice(0xce2, 0x3000).ToArray();
        if (effectState.Area != effectAgainState.Area || effectState.Clock != effectAgainState.Clock ||
            effectState.Health != effectAgainState.Health || effectState.Mana != effectAgainState.Mana ||
            !effectMap.AsSpan().SequenceEqual(effectRoundTrip.Data.Slice(0xce2, 0x3000)))
            throw new InvalidDataException("Managed timed-effect application-save round trip changed player or map state.");
        foreach (JsonElement expectedList in effectEvidence.RootElement.GetProperty("restoredEffectLists").EnumerateArray())
        {
            int pointer = Convert.ToInt32(expectedList.GetProperty("dataPointer").GetString()!.Replace("0x", ""), 16);
            int count = expectedList.GetProperty("count").GetInt32(), capacity = expectedList.GetProperty("capacity").GetInt32();
            byte[] expectedRecord = Convert.FromHexString(expectedList.GetProperty("record").GetString()!);
            ushort firstHandle = Word(effectRestored.Data, pointer), secondHandle = Word(effectRoundTrip.Data, pointer);
            byte[]? firstRecord = null, secondRecord = null;
            bool foundFirst = effectRestored.ItemRecords.TryGetValue(firstHandle, out firstRecord);
            bool foundSecond = effectRoundTrip.ItemRecords.TryGetValue(secondHandle, out secondRecord);
            if (firstHandle == 0 || secondHandle == 0 || !foundFirst || !foundSecond ||
                !firstRecord.AsSpan().SequenceEqual(expectedRecord) || !secondRecord.AsSpan().SequenceEqual(expectedRecord) ||
                Word(firstRecord, 0) != count || Word(firstRecord, 2) != capacity)
                throw new InvalidDataException($"Managed timed-effect list at {expectedList.GetProperty("dataPointer").GetString()} did not survive save/load (first={firstHandle:x4}/{(firstRecord is null ? "null" : Convert.ToHexStringLower(firstRecord))}, second={secondHandle:x4}/{(secondRecord is null ? "null" : Convert.ToHexStringLower(secondRecord))}, expected={Convert.ToHexStringLower(expectedRecord)}, count/capacity={count}/{capacity}).");
        }

        for (int spell = 0; spell < 6; spell++)
        {
            byte[] spellSave = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: spell).EncodeApplicationSave();
            var ordinary = OpeningGameSession.RestoreApplicationSave(image, spellSave, 0x12345678);
            int savedState = Word(spellSave, 12);
            BinaryPrimitives.WriteUInt16LittleEndian(spellSave.AsSpan(savedState + 17), 0x29);
            BinaryPrimitives.WriteUInt16LittleEndian(spellSave.AsSpan(savedState + 21), (ushort)spell);
            var loaded = OpeningGameSession.RestoreApplicationSave(image, spellSave, 0x12345678);
            byte[] expectedTargetData = ordinary.Data.ToArray();
            ItemStore.Put(expectedTargetData, 0x830, (ushort)spell);
            if (!loaded.Data.SequenceEqual(expectedTargetData) || loaded.Snapshot().Casting is not null)
                throw new InvalidDataException($"Outside-pointer queued target command recast spell{spell} or changed gameplay.");
        }
        Console.WriteLine("PASS prepared Episode I application-save command0x29: outside file-load pointer drains the queue without recasting or spending mana/time; current action and spell operand are preserved.");
        foreach (int spell in new[] {2, 3})
        {
            var targetSession = new OpeningGameSession(image, [45,45,45,45], startingSpell: spell, timeProvider: new OpeningCastingSelfTest.CastingClock());
            var pending = targetSession.CastSpell(spell);
            Guid targetId = pending.Casting!.Id;
            ushort deferred = Word(targetSession.Data, 0x32e);
            byte[] targetSave = targetSession.EncodeApplicationSave();
            var saved = targetSession.Snapshot();
            int savedState = Word(targetSave, 12);
            if (saved.Casting?.Id != targetId || saved.Mana != pending.Mana || saved.Clock != pending.Clock ||
                Word(targetSession.Data, 0x32e) != deferred || Word(targetSave, savedState + 19) != 0x29 || Word(targetSave, savedState + 21) != spell)
                throw new InvalidDataException("Save As changed its active target or omitted native target words.");
            var restoredTarget = OpeningGameSession.RestoreApplicationSave(image, targetSave, timeProvider: new OpeningCastingSelfTest.CastingClock());
            var resumed = restoredTarget.Snapshot();
            if (resumed.Casting is not { Phase: "target" } target || target.SpellIndex != spell ||
                resumed.Mana != pending.Mana || resumed.Clock != pending.Clock || Word(restoredTarget.Data, 0x32e) != 0)
                throw new InvalidDataException("Fresh target load recast or invented serialization of native032e.");
            var canceled = restoredTarget.CancelTarget(resumed.Casting.Id);
            if (canceled.Casting is not null || canceled.Mana != resumed.Mana || canceled.Clock != resumed.Clock)
                throw new InvalidDataException("Saved target cancellation changed mana or time.");
        }
        Console.WriteLine("PASS public-session target Save As preserves ownership and native header words; fresh-session load retains the paid target without serializing unsaved032e or casting again.");
    }

    static void VerifyOutlyingShops(NeImage image)
    {
        var game = new EpisodeTwoStartSession(image, new byte[] { 60, 60, 60, 50 });
        uint random = ItemStore.Read32(game.World.Player.Data, 0x4fca);
        foreach (var (route, shop, title) in new[] {
            ("111111117777777711177", 5, "Geirmund the Sage"),
            ("3311111111117", 11, "Olaf's Junk Store") })
        {
            foreach (char step in route) game.Move((ushort)(step - '0'));
            game = new(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
            var snapshot = game.Snapshot();
            if (snapshot.Merchant is not { Stock.Length: 0 } merchant || merchant.Type != shop || merchant.Name != title ||
                ItemStore.Word(game.World.Player.Data, 0x436 + shop * 14) != 0 ||
                ItemStore.Read32(game.World.Player.Data, 0x4fca) != random)
                throw new InvalidDataException($"Unexpected outlying shop {shop} at {snapshot.X},{snapshot.Y}.");
            var amulet = snapshot.Equipment!.Single(g => g.Slot == 10);
            if (amulet.CanSell != (shop == 11)) throw new InvalidDataException("Outlying shop sale eligibility differs.");
            if (shop == 5) continue;
            if (amulet.Price != 25) throw new InvalidDataException("Missing junk store price cap.");
            game.Sell(amulet.Handle);
            game = new(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
            if (game.Snapshot().Merchant is not { Carried: 25, Stock.Length: 0 } ||
                game.Snapshot().Equipment!.Any(g => g.Handle != 0) || ItemStore.Word(game.World.Player.Data, 0x4a28) != 0)
                throw new InvalidDataException("Junk sale did not persist.");
        }
    }

    static void VerifyMarketOffers(NeImage image)
    {
        var game = new EpisodeTwoStartSession(image, new byte[] { 60, 60, 60, 50 });
        foreach (char step in "3333311555511" + string.Concat(Enumerable.Repeat("33311555511", 4)))
        {
            game.Move((ushort)(step - '0'));
            if (game.Snapshot().Merchant != null)
                game = new(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
        }
        var items = new ItemStore(game.World, image);
        byte[] data = game.World.Player.Data, definitions = image.Data(image.Segments[11]);
        using var prices = new MemoryStream();
        using var writer = new BinaryWriter(prices);
        for (ushort shop = 0; shop <= 10; shop++)
        {
            ushort stock = ItemStore.Word(data, 0x436 + shop * 14);
            if (stock == 0) continue;
            foreach (ushort handle in items.Contents(stock))
                writer.Write(MerchantPricingRules.Sell(items.Record(handle), definitions, data, shop,
                    ItemStore.Word(data, 0x4d66), ItemStore.Word(data, 0xb0), episodeTwo: true));
        }
        // CASTLE2 11:2a6e on the ten-shop save, independent of acceptance checks.
        if (prices.Length != 142 * 4 || Convert.ToHexStringLower(SHA256.HashData(prices.ToArray())) !=
            "1ae32ea6b8943efa6795f197a578742bedab4f4a7c6d8ba5de9004d47e5850e4")
            throw new InvalidDataException("Episode II sale valuations differ from CASTLE2.");
    }

    static void VerifyEquippedSale(NeImage image)
    {
        var game = new EpisodeTwoStartSession(image, new byte[] { 60, 60, 60, 50 });
        foreach (char step in "3333311") game.Move((ushort)(step - '0'));
        var amulet = game.Snapshot().Equipment!.Single(g => g.Slot == 10);
        if (!amulet.CanSell || amulet.Price != 12000 || ItemStore.Word(game.World.Player.Data, 0x4a28) != 1)
            throw new InvalidDataException("Missing equipped amulet offer.");
        var sale = game.Sell(amulet.Handle).State;
        if (sale.Clock != 276 || sale.Merchant is not { Carried: 12000, Bank: 0, Stock.Length: 16 } ||
            sale.Equipment!.Any(g => g.Handle != 0) || ItemStore.Word(game.World.Player.Data, 0x4a28) != 0)
            throw new InvalidDataException("Equipped sale did not remove resistance or pay the quoted price.");
        var cold = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
        var shop = cold.Snapshot().Merchant!;
        var potion = cold.Buy(shop.Stock[0].Handle).State;
        if (potion.Merchant?.Carried != 11560 || potion.Bag.Single().Name != "Potion of Levitation")
            throw new InvalidDataException("Could not spend sale proceeds after reload.");

        // Only the buyback branch needs extra funds to cover the merchant spread.
        var buyback = shop.Stock.Single(i => i.Name == amulet.Name);
        ItemStore.Put32(game.World.Player.Data, 0x4d68, buyback.Price - 12000);
        game.Buy(amulet.Handle);
        game.Equip(amulet.Handle);
        if (ItemStore.Word(game.World.Player.Data, 0x4a28) != 1 || game.Snapshot().Bag.Length != 0)
            throw new InvalidDataException("Town equip failed to restore resistance.");
        game.Unequip(10);
        if (ItemStore.Word(game.World.Player.Data, 0x4a28) != 0 || !game.Snapshot().Bag.Single().CanSell)
            throw new InvalidDataException("Town unequip failed to remove resistance.");
    }

    static void VerifyMarketResale(NeImage image)
    {
        // Independent synthetic low-charge cases, using the same stock and bank balance.
        foreach (uint seed in new uint[] { 1, 2 })
        {
            var game = new EpisodeTwoStartSession(image, new byte[] { 60, 60, 60, 50 });
            foreach (char step in "3333311") game.Move((ushort)(step - '0'));
            var offer = game.Snapshot().Merchant!.Stock[2];
            ItemStore.Put32(game.World.Player.Data, 0x4d68, offer.Price);
            game.Buy(offer.Handle);
            byte[] item = game.World.Player.Items[offer.Handle];
            if (item[0] != 3 || item[1] != 17) throw new InvalidDataException("Changed charged stock fixture.");
            ItemStore.Put(item, 14, 13);
            ItemStore.Put32(game.World.Player.Data, 0x4fca, seed);
            var quote = game.Snapshot().Bag.Single();
            if (!quote.CanSell || quote.Price != 4140) throw new InvalidDataException("Missing low-charge sale offer.");
            var sale = game.Sell(offer.Handle);
            bool broken = seed == 1;
            if (sale.State.Merchant?.Carried != 4140 || sale.State.Bag.Length != 0 || sale.Messages.Length != (broken ? 2 : 1))
                throw new InvalidDataException("Reconditioning changed the pre-sale payment or notice.");
            var cold = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
            var stock = cold.Snapshot().Merchant!.Stock;
            if (stock.Length != (broken ? 14 : 15) || ItemStore.Read32(cold.World.Player.Data, 0x4fca) != (broken ? 0x1c5983f7u : 0x38b1fa20u))
                throw new InvalidDataException("Reconditioning stock or random state lost on reload.");
            if (!broken)
            {
                var restored = cold.World.Player.Items[stock[^1].Handle];
                if (ItemStore.Word(restored, 14) != 21 || ItemStore.Read32(restored, 2) != 7300)
                    throw new InvalidDataException("Recharged value or packed charges differ from CASTLE2.");
            }
        }

        var market = new EpisodeTwoStartSession(image, new byte[] { 60, 60, 60, 50 });
        foreach (char step in "3333333355") market.Move((ushort)(step - '0'));
        var container = market.Snapshot().Merchant!.Stock.First(i => market.World.Player.Items[i.Handle][0] == 16);
        ItemStore.Put32(market.World.Player.Data, 0x4d68, container.Price);
        var bought = market.Buy(container.Handle).State;
        if (!bought.Bag.Single().CanSell) throw new InvalidDataException("Missing empty pack offer.");
        var nested = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, market.EncodeApplicationSave()));
        var store = new ItemStore(nested.World, image);
        ushort pack = nested.Snapshot().Bag.Single().Handle;
        ushort potion = nested.Snapshot().Merchant!.Stock[0].Handle;
        store.Remove(ItemStore.Word(nested.World.Player.Data, 0x436 + 8 * 14), potion);
        if (!store.Append(pack, potion)) throw new InvalidDataException("Could not prepare a nonempty pack.");
        // Appending the first item can resize the pack in the staged heap.
        var player = nested.World.Player;
        nested = new(image, nested.World with { Player = player with
        {
            Items = player.Items.Keys.ToDictionary(h => h, store.Record)
        } });
        if (nested.Snapshot().Bag.Single().CanSell)
            throw new InvalidDataException("Nonempty pack offered for sale.");
        byte[] before = nested.EncodeApplicationSave();
        try { nested.Sell(pack); throw new InvalidDataException("Sold a nonempty pack."); }
        catch (ArgumentException) { }
        if (!before.AsSpan().SequenceEqual(nested.EncodeApplicationSave()))
            throw new InvalidDataException("Refusing pack sale mutated contents.");
        if (market.Sell(container.Handle).State.Bag.Length != 0)
            throw new InvalidDataException("Empty container resale failed.");
    }

    static void VerifySaleOverflow(NeImage image, byte[] purchase)
    {
        // Force both credits into the bag, split them, or fail the second credit.
        foreach (int capacity in new[] { 0, 4, -1 })
        {
            var game = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, purchase));
            var items = new ItemStore(game.World, image);
            byte[] purse = items.Record(items.PlayerSlot(14)), bag = items.Record(items.PlayerSlot(13));
            ItemStore.Put32(purse, 20, capacity == 4 ? ItemStore.Read32(purse, 12) + 4 : 0);
            if (capacity < 0) ItemStore.Put32(bag, 20, 1004);
            byte[] before = game.EncodeApplicationSave();
            var sale = game.Sell(game.Snapshot().Bag.Single().Handle);
            if (capacity < 0)
            {
                if (!before.AsSpan().SequenceEqual(game.EncodeApplicationSave()))
                    throw new InvalidDataException("Partial payment changed the original save.");
                continue;
            }
            var cold = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
            var state = cold.Snapshot();
            string[] coins = capacity == 4 ? ["2 pieces of Gold"] : ["4 pieces of Silver", "2 pieces of Gold"];
            if (!state.Bag.Select(i => i.Name).SequenceEqual(coins) || state.Bag.Any(i => i.CanSell) ||
                state.Merchant is not { Bank: 60, Stock.Length: 15 } || state.Merchant.Carried != (capacity == 4 ? 40 : 0) ||
                sale.Messages.Length < 2)
                throw new InvalidDataException("Sale overflow changed coins, stock, or bank.");
            if (capacity == 0 && (!game.World.Player.Items[sale.State.Bag[0].Handle].AsSpan().SequenceEqual(
                    Convert.FromHexString("12020000000000000009100000000000000004000000")) ||
                !game.World.Player.Items[sale.State.Bag[1].Handle].AsSpan().SequenceEqual(
                    Convert.FromHexString("12030000000000000009100000000000000002000000"))))
                throw new InvalidDataException("Fallback coin records differ from CASTLE2.");
        }
    }

    static void VerifyMarketPurchase(NeImage image)
    {
        var game = new EpisodeTwoStartSession(image, new byte[] { 60, 60, 60, 50 });
        foreach (char step in "3333311") game.Move((ushort)(step - '0'));
        var offer = game.Snapshot().Merchant!.Stock[0];
        byte[] before = game.EncodeApplicationSave();
        game.Buy(offer.Handle);
        if (!game.EncodeApplicationSave().AsSpan().SequenceEqual(before))
            throw new InvalidDataException("Unaffordable purchase changed the town save.");

        // Isolated CASTLE2 component replay with 500 copper in the bank.
        ItemStore.Put32(game.World.Player.Data, 0x4d68, 500);
        var result = game.Buy(offer.Handle).State;
        if (offer.Price != 440 || result.Clock != 276 || result.Merchant is not { Bank: 60, Stock.Length: 14 } ||
            !result.Bag.Any(item => item.Handle == offer.Handle) || !EpisodeTwoItemKnowledgeRules.IsKnown(game.World.Player.Data, 1, 1))
            throw new InvalidDataException("House of Magic purchase differs from native payment, transfer or time.");
        VerifySaleOverflow(image, game.EncodeApplicationSave());
        var sage = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
        ushort potion = sage.Snapshot().Bag.Single().Handle;
        sage.World.Player.Items[potion][9] &= 0xfe;
        sage.World.Player.Data[0x3d7c] &= 0xfd;
        foreach (char step in "5577777111111117777777711177") sage.Move((ushort)(step - '0'));
        var visit = sage.Snapshot();
        if (visit.Merchant?.Appraisals.Single(i => i.Handle == potion).Price != 100)
            throw new InvalidDataException("Missing sage fee for unidentified potion.");
        byte[] poor = sage.EncodeApplicationSave();
        sage.IdentifyAtSage(potion);
        if (!poor.AsSpan().SequenceEqual(sage.EncodeApplicationSave())) throw new InvalidDataException("Unpaid identification changed save.");
        ItemStore.Put32(sage.World.Player.Data, 0x4d68, 100);
        sage.IdentifyAtSage(potion);
        var identified = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, sage.EncodeApplicationSave())).Snapshot();
        if (identified.Clock != visit.Clock || identified.Merchant is not { Bank: 0, Appraisals.Length: 0 } ||
            identified.Bag.Single().Name != "Potion of Levitation")
            throw new InvalidDataException("Sage payment or knowledge lost after restart.");
        var resale = result.Bag.Single(i => i.Handle == offer.Handle);
        if (!resale.CanSell || resale.Price != 240) throw new InvalidDataException("CASTLE2 potion resale offer differs.");
        // Synthetic unidentified and cursed variations of the purchased potion.
        foreach (bool cursed in new[] { false, true })
        {
            var branch = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
            ushort handle = branch.Snapshot().Bag.Single().Handle;
            byte[] data = branch.World.Player.Data, item = branch.World.Player.Items[handle];
            item[9] = cursed ? (byte)4 : (byte)0;
            data[0x3d7c] &= 0xfd;
            const int counter = 0x432 + 4 * 14;
            data[counter] = 0xa4;
            byte[] refused = branch.EncodeApplicationSave();
            try { branch.Sell(handle); throw new InvalidDataException("Merchant accepted a fifth unknown risk."); }
            catch (ArgumentException) { }
            if (!refused.AsSpan().SequenceEqual(branch.EncodeApplicationSave()))
                throw new InvalidDataException("Refusing unknown goods changed the save.");
            data[counter] = 0xa3;
            var quote = branch.Snapshot().Bag.Single();
            if (!quote.CanSell || quote.Price != 200 || quote.Name != "A Potion")
                throw new InvalidDataException("Unknown potion must be valued before identification.");
            var sale = branch.Sell(handle);
            if (!sale.Messages.Any(m => m.Contains("Potion of Levitation")) || sale.State.Merchant?.Carried != 200)
                throw new InvalidDataException("Unknown sale did not reveal the potion or pay the quote.");
            var cold = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, branch.EncodeApplicationSave()));
            if (cold.World.Player.Data[counter] != (cursed ? 0xa4 : 0xa3) ||
                cold.Snapshot().Merchant?.Stock.Length != (cursed ? 14 : 15) ||
                !EpisodeTwoItemKnowledgeRules.IsKnown(cold.World.Player.Data, 1, 1))
                throw new InvalidDataException("Sale lost merchant risk, stock or learned identity.");
        }
        try { game.Buy(offer.Handle); throw new InvalidDataException("A sold item was purchased twice."); }
        catch (ArgumentException) { }
        var loaded = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
        if (loaded.Snapshot().Merchant is not { Bank: 60, Stock.Length: 14 } || !loaded.Snapshot().Bag.Any(i => i.Name == offer.Name))
            throw new InvalidDataException("House of Magic purchase lost after restart.");
        foreach (char step in "55777771111111877888881111111111") loaded.Move((ushort)(step - '0'));
        if (loaded.Snapshot().Level != 1) throw new InvalidDataException("Bought item blocked north gate.");
        var sold = game.Sell(resale.Handle).State;
        if (new ItemStore(game.World, image).Wallet() != new CurrencyWallet(0, 4, 2, 0, 60) || sold.Clock != 376 || sold.Bag.Length != 0 || sold.Merchant is not { Carried: 240, Bank: 60, Stock.Length: 15 })
            throw new InvalidDataException("Sale did not restore stock and credit the purse.");
        try { game.Sell(resale.Handle); throw new InvalidDataException("Sold the same item twice."); }
        catch (ArgumentException) { }
        var restart = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, game.EncodeApplicationSave()));
        if (restart.Snapshot().Merchant is not { Carried: 240, Bank: 60, Stock.Length: 15 })
            throw new InvalidDataException("Sale lost after reload.");
    }

    static void VerifyMerchant(NeImage episodeTwo, int shop, uint random, string expected)
    {
        var market = EpisodeTwoStartWorldRecovery.Create(episodeTwo, new byte[] { 60, 60, 60, 50 });
        var store = new ItemStore(market, episodeTwo);
        if (shop == 4)
        {
            VerifyMarketPurchase(episodeTwo);
            VerifyMarketResale(episodeTwo);
            VerifyEquippedSale(episodeTwo);
            // Synthetic bank-only payment. Keep the campaign fixture untouched.
            var balances = market.Player.Data.ToArray();
            ItemStore.Put32(balances, 0x4d68, 440);
            var payer = new ItemStore(market with { Player = market.Player with { Data = balances } }, episodeTwo);
            if (payer.Wallet().Bank != 440 || payer.Pay(441) || payer.Wallet().Bank != 440 ||
                !payer.Pay(440) || payer.Wallet().Bank != 0 ||
                ItemStore.Read32(balances, 0x4c62) != ItemStore.Read32(market.Player.Data, 0x4c62))
                throw new InvalidDataException("Episode II bank-only payment changed the wrong balance.");
        }
        ushort first = store.NextHandle;
        EpisodeTwoDungeonContainerPopulationBuilder.OpenMerchant(episodeTwo, market.Player.Data, store, shop);
        EpisodeTwoDungeonContainerPopulationBuilder.OpenMerchant(episodeTwo, market.Player.Data, store, shop);
        var stockRecords = store.Records.Where(p => p.Key >= first).OrderBy(p => p.Key);
        string digest = Convert.ToHexStringLower(SHA256.HashData(stockRecords.SelectMany(p => p.Value).ToArray()));
        if (digest != expected || ItemStore.Read32(market.Player.Data, 0x4fca) != random)
            throw new InvalidDataException($"Merchant {shop} changed {first:x} {digest} {ItemStore.Read32(market.Player.Data, 0x4fca):x}.");
        var marketItems = market.Player.Items.Concat(stockRecords).ToDictionary();
        market = market with { Player = market.Player with { Items = marketItems } };
        byte[] marketSave = EpisodeTwoApplicationSavePrefix.Encode(market);
        var reopened = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, marketSave);
        int descriptor = 0x42a + shop * 14;
        ushort title = Word(market.Player.Data, descriptor + 10);
        void VerifyStock(RecoveredEpisodeTwoStartWorld saved, int level, uint expectedRandom)
        {
            var player = saved.Player;
            if (Word(player.Data, 0x96) != level || ItemStore.Read32(player.Data, 0x4fca) != expectedRandom ||
                !player.Items[Word(player.Data, descriptor + 10)].AsSpan().SequenceEqual(store.Record(title)))
                throw new InvalidDataException($"Merchant {shop} title, level or random state changed on Level {level}.");
            if (InventoryGraphDifference(Word(player.Data, descriptor + 12), Word(market.Player.Data, descriptor + 12),
                h => player.Items.GetValueOrDefault(h), store.Record) is string difference)
                throw new InvalidDataException($"Merchant {shop} stock changed on Level {level}. {difference}");
        }

        VerifyStock(reopened, 0, random);
        byte[] corrupt = reopened.Player.Data.ToArray();
        ItemStore.Put(corrupt, descriptor + 12, reopened.Player.PlayerHandle);
        try
        {
            EpisodeTwoLevelTransitionRecovery.RequireFreshConnectorSource(episodeTwo,
                reopened with { Player = reopened.Player with { Data = corrupt } });
            throw new InvalidOperationException("Merchant could own the player inventory.");
        }
        catch (InvalidDataException) { }

        var session = new EpisodeTwoStartSession(episodeTwo, reopened);
        foreach (char step in "11111118778888811111111172") session.Move((ushort)(step - '0'));
        var corridor = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, session.EncodeApplicationSave());
        VerifyStock(corridor, 1, random);
        // Alternate live and reloaded exits to exercise both merchant allocation orders.
        var returning = shop % 2 == 0 ? session : new EpisodeTwoStartSession(episodeTwo,
            EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, session.EncodeApplicationSave()));
        returning.Move(1);
        returning.Move(5);
        var town = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, returning.EncodeApplicationSave());
        VerifyStock(town, 0, random);
        var reentering = new EpisodeTwoStartSession(episodeTwo, town);
        const string toMarket = "5555555555444443345555555333331";
        foreach (char step in toMarket)
            if (!reentering.Move((ushort)(step - '0')).Moved) throw new InvalidDataException("Return to market blocked.");
        var sign = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, reentering.EncodeApplicationSave());
        VerifyStock(sign, 0, random);
        if (sign.Player.Data[0x4e23] != 33 || sign.Player.Data[0x4e22] != 22)
            throw new InvalidDataException("Market reload moved the player.");
        byte[] insideShop = sign.Player.Data.ToArray();
        insideShop[0x4e22] = 21;
        insideShop[0x4e23] = shop == 4 ? (byte)36 : (byte)33;
        try
        {
            EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelZeroSource(episodeTwo,
                sign with { Player = sign.Player with { Data = insideShop } });
            throw new InvalidOperationException("Unresolved shop entry was accepted as ordinary town terrain.");
        }
        catch (InvalidDataException) { }
        reentering = new EpisodeTwoStartSession(episodeTwo, sign);
        foreach (char step in "5777771111111877888881111111111")
            if (!reentering.Move((ushort)(step - '0')).Moved) throw new InvalidDataException("Market to gate blocked.");
        VerifyStock(EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, reentering.EncodeApplicationSave()), 1, random);
        var stairs = new EpisodeTwoStartSession(episodeTwo, corridor);
        ushort[] approach = [.. Enumerable.Repeat((ushort)8, 15), 7, .. Enumerable.Repeat((ushort)8, 23), 1];
        foreach (ushort step in approach)
            if (!stairs.Move(step).Moved) throw new InvalidDataException("Market route stopped in the corridor.");
        var dungeon = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, stairs.EncodeApplicationSave());
        VerifyStock(dungeon, 2, ItemStore.Read32(stairs.World.Player.Data, 0x4fca));
        var shade = new EpisodeTwoStartSession(episodeTwo, dungeon, false, false, true,
            readLocalClock: () => new DateTime(2026, 10, 25, 10, 20, 30, 400), startupTimeZone: StartupClockRules.CompiledDefault);
        foreach (char step in "1111111111111111111777777777") shade.Move((ushort)(step - '0'));
        shade.AdvanceStory();
        foreach (char step in "33333333355555555557771") shade.Move((ushort)(step - '0'));
        if (shop == 4)
        {
            var invalid = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, shade.EncodeApplicationSave());
            invalid.Player.Data[0x4e37] = 0;
            var blocked = new EpisodeTwoStartSession(episodeTwo, invalid);
            try
            {
                blocked.Move(10);
                throw new InvalidDataException("Shop stock bypassed the Shade story.");
            }
            catch (NotSupportedException ex) when (ex.Message.StartsWith("C2 level-two descent requires", StringComparison.Ordinal)) { }
        }
        var arrival = shade.Move(10);
        // CASTLE2 from the House of Magic stair save with the Shade fixture clock.
        if (shop == 4 && (arrival.State is not { Level: 3, X: 28, Y: 23 } ||
            ItemStore.Read32(shade.World.Player.Data, 0x4fca) != 0x18f08bc4 ||
            Convert.ToHexStringLower(SHA256.HashData(shade.World.Player.Data.AsSpan(0xcf2, 0x3000))) !=
                "16855732ca0d767817825057a4526c1b2219777dad69aafce2643fafcf9bd723"))
            throw new InvalidDataException("Market descent differs from the native Level 3 map, arrival or random state.");
        VerifyStock(EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, shade.EncodeApplicationSave()), 3,
            ItemStore.Read32(shade.World.Player.Data, 0x4fca));
        marketSave[Word(marketSave, 20) + 12 * 14] = 255;
        try { EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, marketSave); }
        catch (InvalidDataException) { return; }
        throw new InvalidDataException("Invalid Episode Two merchant title length was accepted.");
    }

    static void VerifyEpisodeTwoSaveRefusal(NeImage episodeOne, NeImage episodeTwo, string evidenceRoot)
    {
        foreach (byte variant in new byte[] { 0, 1 })
        {
            byte[] save = new byte[136];
            BinaryPrimitives.WriteUInt16LittleEndian(save, 0x7777);
            save[2] = 1; save[3] = variant;
            try
            {
                OpeningGameSession.RestoreApplicationSave(episodeOne, save);
                throw new InvalidDataException("Episode Two save was treated as an Episode One application save.");
            }
            catch (NotSupportedException ex) when (ex.Message == "Episode Two application-save restoration is not connected.") { }
        }
        byte[] nativeSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-page15.bin"));
        if (nativeSave.Length != 5319 || Convert.ToHexStringLower(SHA256.HashData(nativeSave)) != "55e52fd9e8888f91bce5b7bbe3d7cddd60b36d82649e3facc8539c77cdb4e7e5" ||
            BinaryPrimitives.ReadUInt16LittleEndian(nativeSave) != 0x7777 || nativeSave[2] != 1 || nativeSave[3] != 1)
            throw new InvalidDataException("Native Episode Two save fixture header changed.");
        var fresh = new EpisodeTwoStartSession(episodeTwo, new byte[] { 40, 40, 40, 40 });
        byte[] freshData = fresh.World.Player.Data.ToArray();
        byte[] townSave = fresh.EncodeApplicationSave();
        var restoredTown = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, townSave);
        if (!freshData.AsSpan().SequenceEqual(fresh.World.Player.Data) ||
            !freshData.AsSpan(0x4dee, 60).SequenceEqual(restoredTown.Player.Data.AsSpan(0x4dee, 60)) ||
            !freshData.AsSpan(0x0cf2, 0x3000).SequenceEqual(restoredTown.Player.Data.AsSpan(0x0cf2, 0x3000)))
            throw new InvalidDataException("Fresh Episode Two town save changed the player or map.");
        // CASTLE2 fresh 60/60/60/50, east along row 23 then two steps to each market door.
        VerifyMarketOffers(episodeTwo);
        VerifyOutlyingShops(episodeTwo);
        VerifyMerchant(episodeTwo, 0, 0x05d771b4, "fc7b4c52bb7d29cee510f144ca200e24a1d6f4817a395dbd7c6dca776989b95d");
        VerifyMerchant(episodeTwo, 1, 0x14393a0f, "d5d5aca368b8d9382fb68f0a9feee380776d35f1ef3de64a9f3ce780223ae270");
        VerifyMerchant(episodeTwo, 2, 0x12b55ad7, "f1c9ebac013d3874addd25a9a0689747b06139ebe3ea06111c43816775999ae4");
        VerifyMerchant(episodeTwo, 3, 0x82804f72, "889f0ee6eec4ea897ff098d205a248dbe49738a222918e29ffa84071ce728ccb");
        VerifyMerchant(episodeTwo, 4, 0x4bcb4e1d, "73f28054323e39689a1fd5935921cec817001166db2f780e776d7ac27d2ed09d");
        VerifyMerchant(episodeTwo, 6, 0x05d771b4, "db6d421f63cc96250aebaed294c263ea056e12fd1020cfa3788e7a8a0731165d");
        VerifyMerchant(episodeTwo, 7, 0x14393a0f, "929125945bfc5c649bd45846fafb7f261d6a0bae6fd1c26bdbddc6e388e26b41");
        VerifyMerchant(episodeTwo, 8, 0x25113be1, "9d460824554af1b3b3951c09d956caab8be63c85ac76de7daacd3d63de64a0ae");
        VerifyMerchant(episodeTwo, 9, 0x773653d1, "23e8ed80b0aa5a675aaac4e5cc3d4b815a68480b0092365ff2d447ce484c4e6e");
        VerifyMerchant(episodeTwo, 10, 0xcc72e28e, "6c2163b487499760fd3b7625e9afed287051ef8fc4849f8d45c26706819c4618");
        VerifyEpisodeTwoNativeReloadFixture(episodeOne, episodeTwo, evidenceRoot);
        VerifyEpisodeTwoMultiCacheSave(episodeOne, episodeTwo, evidenceRoot);
        try
        {
            OpeningGameSession.RestoreApplicationSave(episodeOne, nativeSave);
            throw new InvalidDataException("A native Episode Two save was treated as an Episode One application save.");
        }
        catch (NotSupportedException ex) when (ex.Message == "Episode Two application-save restoration is not connected.") { }
        Console.WriteLine("PASS Episode I load refuses Episode Two saves; C2 zero-window and four-cache saves round-trip against native state, with only process-local and WNDPROC-unused stack bytes normalized.");
    }

    static void VerifyEpisodeTwoActiveFloorSave(NeImage image, string evidenceRoot)
    {
        string oraclePath = Path.Combine(evidenceRoot, "episode-2-application-save-active-floor-oracle.json");
        byte[] nativeSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-active-floor.bin"));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(oraclePath));
        JsonElement oracle = document.RootElement;
        if (image.Sha256 != oracle.GetProperty("episodeTwoExecutableSha256").GetString() ||
            oracle.GetProperty("activeLevel").GetInt32() != 5 || nativeSave.Length != 15704 ||
            Convert.ToHexStringLower(SHA256.HashData(nativeSave)) != "faa0ec86e9903209682aeef6e0480bf235ee0eb3c5745753aa543b6f4aa064cd")
            throw new InvalidDataException($"Native C2 active level-five save fixture changed (image={image.Sha256}, fixture={oracle.GetProperty("episodeTwoExecutableSha256").GetString()}, level={oracle.GetProperty("activeLevel").GetInt32()}, bytes={nativeSave.Length}, sha={Convert.ToHexStringLower(SHA256.HashData(nativeSave))}).");

        string movementPath = Path.Combine(evidenceRoot, "episode-2-generated-level-movement-oracle.json.gz");
        using var movementFile = File.OpenRead(movementPath);
        using var movementGzip = new GZipStream(movementFile, CompressionMode.Decompress);
        using JsonDocument movementDocument = JsonDocument.Parse(movementGzip);
        JsonElement movement = movementDocument.RootElement;
        if (movement.GetProperty("resultSha256").GetString() != oracle.GetProperty("movementOracleResultSha256").GetString())
            throw new InvalidDataException("C2 active-floor save source movement fixture changed.");
        byte[] data = Convert.FromHexString(movement.GetProperty("initial").GetProperty("dataSegment").GetString()!);
        if (data.Length != 0x10000 || Convert.ToHexStringLower(SHA256.HashData(data)) != oracle.GetProperty("sourceDataSha256").GetString() ||
            Word(data, 0x0096) != 5)
            throw new InvalidDataException("Native C2 active level-five source segment changed.");
        var records = new Dictionary<ushort, byte[]>();
        foreach (JsonElement allocation in oracle.GetProperty("sourceHeap").EnumerateArray())
        {
            ushort handle = allocation.GetProperty("handle").GetUInt16();
            byte[] record = Convert.FromHexString(allocation.GetProperty("record").GetString()!);
            if (record.Length != allocation.GetProperty("length").GetInt32() || !records.TryAdd(handle, record))
                throw new InvalidDataException($"Native C2 active-floor heap record {handle:x4} is invalid or repeated.");
        }
        var caches = new Dictionary<ushort, byte[]>();
        foreach (JsonElement block in oracle.GetProperty("sourceGlobalBlocks").EnumerateArray())
            if (!caches.TryAdd(block.GetProperty("handle").GetUInt16(), Convert.FromHexString(block.GetProperty("bytes").GetString()!)))
                throw new InvalidDataException("Native C2 active-floor cache handle is repeated.");
        var objects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"Native C2 active-floor object {index} has no eight-byte record.");
            objects.Add((byte)index, record);
            objectHandles.Add((byte)index, handle);
        }
        var descriptorCaches = new Dictionary<ushort, byte[]>();
        for (int level = 0; level < 28; level++)
        {
            if (level == 5) continue;
            ushort handle = Word(data, 0x3d96 + level * 36 + 6);
            if (handle == 0) continue;
            if (!caches.TryGetValue(handle, out byte[]? cache))
                throw new InvalidDataException($"Native C2 level{level} cache {handle:x4} is absent from the source global blocks.");
            descriptorCaches.Add(handle, cache);
        }
        ushort playerHandle = Word(data, 0x4ef0);
        if (descriptorCaches.Count != caches.Count || !records.ContainsKey(playerHandle))
            throw new InvalidDataException("Native C2 active-floor cache or player inventory roots changed.");

        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)Word(data, 0x038a), (short)Word(data, 0x0388),
            new MapPosition(data[0x4e23], data[0x4e22]), objects, objectHandles, descriptorCaches);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: true, showPartOneStory: false);
        byte[] beforeData = data.ToArray();
        var beforeRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        byte[] managedSave = session.EncodeApplicationSave();
        if (!beforeData.AsSpan().SequenceEqual(data) || beforeRecords.Any(pair =>
                !records.TryGetValue(pair.Key, out byte[]? actual) || !pair.Value.AsSpan().SequenceEqual(actual)))
            throw new InvalidDataException("C2 active-floor save encoding mutated the live source state.");

        int table = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(28)));
        int descriptorOffset = table + 29 * 4;
        if (BinaryPrimitives.ReadUInt16LittleEndian(managedSave.AsSpan(descriptorOffset + 5 * 36 + 6)) != 0xa006)
            throw new InvalidDataException("C2 active-floor save did not assign the next captured cache handle to level five.");
        byte[] comparableNativeSave = nativeSave.ToArray();
        comparableNativeSave.AsSpan(188, 2).Clear();
        comparableNativeSave.AsSpan(1431, 256).Clear();
        comparableNativeSave.AsSpan(1861, 192).Clear();
        ExpectTurnOrder(comparableNativeSave, world);
        int extension = Word(nativeSave, 12) + 56;
        "C2R1"u8.CopyTo(comparableNativeSave.AsSpan(extension));
        beforeData.AsSpan(0x4fca, 4).CopyTo(comparableNativeSave.AsSpan(extension + 4));
        if (!managedSave.AsSpan().SequenceEqual(comparableNativeSave))
        {
            int difference = Enumerable.Range(0, Math.Min(managedSave.Length, comparableNativeSave.Length))
                .FirstOrDefault(index => managedSave[index] != comparableNativeSave[index], -1);
            int nativeTableOffset = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(28)));
            int managedTableOffset = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(managedSave.AsSpan(28)));
            string managedCacheHandles = string.Join(",", Enumerable.Range(0, 6).Select(level =>
                $"{level}:{Word(managedSave, managedTableOffset + 29 * 4 + level * 36 + 6):x4}"));
            throw new InvalidDataException(difference < 0
                ? $"Managed C2 active-floor save length differs from native ({managedSave.Length} vs {comparableNativeSave.Length})."
                : $"Managed C2 active-floor save differs from native at {difference} ({managedSave[difference]:x2} vs {comparableNativeSave[difference]:x2}); table offsets native/managed={nativeTableOffset}/{managedTableOffset}, handles={managedCacheHandles}, table={Convert.ToHexStringLower(managedSave.AsSpan(managedTableOffset, 16))}, bytes={nativeSave.Length}/{managedSave.Length}.");
        }
        byte[] unsupportedData = data.ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(unsupportedData.AsSpan(0x0096), 28);
        byte[] unsupportedBefore = unsupportedData.ToArray();
        var unsupportedPlayer = player with { Data = unsupportedData };
        var unsupportedWorld = world with { Player = unsupportedPlayer };
        var unsupportedSession = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: true, showPartOneStory: false);
        try
        {
            _ = unsupportedSession.EncodeApplicationSave();
            throw new InvalidDataException("An unverified active Episode Two floor save was emitted.");
        }
        catch (NotSupportedException ex) when (ex.Message == "Episode Two save writing is recovered only for levels zero through twenty-seven.") { }
        if (!unsupportedBefore.AsSpan().SequenceEqual(unsupportedSession.World.Player.Data))
            throw new InvalidDataException("Refusing an unverified active-floor save mutated the C2 source state.");
        Console.WriteLine("PASS C2 active level-five application save: current occupied cache, side caches, descriptors and native file stream match; encoding leaves the live world unchanged.");
    }

    static void ExpectTurnOrder(byte[] expected, RecoveredEpisodeTwoStartWorld world)
    {
        ushort handle = Word(world.Player.Data, 0x4fd2);
        if (handle == 0) return;
        byte[] roster = world.Player.Items[handle];
        byte[] order = Enumerable.Range(0, Word(roster, 0)).Select(i =>
            world.MapObjects.Single(pair => (Word(pair.Value, 0) & 0xfffe) == Word(roster, 4 + 2 * i)).Key).ToArray();
        if (order.SequenceEqual(order.Order())) return;
        "C2O1"u8.CopyTo(expected.AsSpan(Word(expected, 12) + 52));
        int start = Word(expected, 20) - 256;
        expected[start] = checked((byte)order.Length);
        order.CopyTo(expected, start + 1);
    }

    static void VerifyEpisodeTwoActiveGeneratedLevelSaveLoad(NeImage image, string evidenceRoot, int floorLevel)
    {
        string saveName = $"episode-2-application-save-active-level-{(floorLevel == 6 ? "six" : floorLevel)}";
        using JsonDocument oracleDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot, saveName + "-oracle.json")));
        JsonElement oracle = oracleDocument.RootElement;
        byte[] nativeSave = File.ReadAllBytes(Path.Combine(evidenceRoot, saveName + ".bin"));
        if (image.Sha256 != oracle.GetProperty("episodeTwoExecutableSha256").GetString() ||
            oracle.GetProperty("activeLevel").GetInt32() != floorLevel ||
            nativeSave.Length != (floorLevel == 6 ? 19882 : floorLevel == 8 ? 27204 : floorLevel == 9 ? 31230 : floorLevel == 10 ? 34849 : floorLevel == 11 ? 39293 : floorLevel == 12 ? 44376 : floorLevel == 13 ? 48867 : floorLevel == 14 ? 54610 : floorLevel == 15 ? 59754 : floorLevel == 16 ? 64097 : floorLevel == 17 ? 69018 : floorLevel == 18 ? 74618 : floorLevel == 19 ? 79840 : floorLevel == 20 ? 86391 : 23135) ||
            Convert.ToHexStringLower(SHA256.HashData(nativeSave)) != (floorLevel == 6
                ? "2ee9c4a308d86a8d65b0e245bd14fc57502e48798ce7df6e33d4d7fb76187282"
                : floorLevel == 8 ? "91472377af86d9208d640930ec85dc0f3aa9cf58e2d2e7666f125195e27249e1"
                : floorLevel == 9 ? "eee73701acb288fb6d7ab713f51d511cfdd26c2d30d8d549a9ed5e7d2eab3499"
                : floorLevel == 10 ? "4476767e7b01b1a6905f6fb54ef4d04741c415708a121a54f13c3ba0b5a4cb73"
                : floorLevel == 11 ? "72bb5e95a9b054d118d330e6657e9468f4a63c17cdde666c0f637f221f8228c6"
                : floorLevel == 12 ? "9c86530d7c07884f0f90bd7a73a5e72330a6195667884688b4bb484043a11c60"
                : floorLevel == 13 ? "0ebfa046fac114b9afdd02cd6715c8bf9d0019de6abcf2acda054adf2b91d5f9"
                : floorLevel == 14 ? "42f94355604dfa6d6fbdc6299ef28b6d6a76351943dfe3dbb883596148a44dbd"
                : floorLevel == 15 ? "115bd83ab3129c69f77b14ac4b530071cc744a0717809595a81e598f20e7ccb8"
                : floorLevel == 16 ? "3bb633c377922d46f45baddb3cf2e5d43f63e18850dcc5ed71b09741f1a876b6"
                : floorLevel == 17 ? "cb4a04be07a548b578065cba0a3cbed832b5b2b7c156bbb6569a657e07162d97"
                : floorLevel == 18 ? "5b718859d26c86837b6601b8f008df003a12ac88b47fddbdb291ad1e72247c46"
                : floorLevel == 19 ? "56d893c23776b35fcb8d21509bca7ab239953232a697f5420900c3dd7dba02fe"
                : floorLevel == 20 ? "bc7374248147dcad7abb387b8e52f7a517c36be9dc0a9a656dab3e99bf1b3d45"
                : "a72b241d12c978ea80add03db065cf8712fc5f11b26028a82891c583a668183b"))
            throw new InvalidDataException($"Native C2 active level-{floorLevel} save fixture changed.");

        string transitionPath = Path.Combine(evidenceRoot, floorLevel switch
        {
            6 => "episode-2-level-six-transition-episode-2.json.gz",
            11 => "episode-2-level-eleven-transition-oracle.json.gz",
            12 => "episode-2-level-twelve-transition-oracle.json.gz",
            13 => "episode-2-level-twelve-to-thirteen-oracle.json.gz",
            14 => "episode-2-level-thirteen-to-fourteen-oracle.json.gz",
            15 => "episode-2-level-fourteen-to-fifteen-oracle.json.gz",
            16 => "episode-2-level-fifteen-to-sixteen-oracle.json.gz",
            17 => "episode-2-level-sixteen-to-seventeen-oracle.json.gz",
            18 => "episode-2-level-seventeen-to-eighteen-oracle.json.gz",
            19 => "episode-2-level-eighteen-to-nineteen-oracle.json.gz",
            20 => "episode-2-level-nineteen-to-twenty-oracle.json.gz",
            _ => "episode-2-level-seven-transition-episode-2.json.gz",
        });
        using var transitionFile = File.OpenRead(transitionPath);
        using var transitionGzip = new GZipStream(transitionFile, CompressionMode.Decompress);
        using JsonDocument transitionDocument = JsonDocument.Parse(transitionGzip);
        JsonElement transition = transitionDocument.RootElement;
        JsonElement source = floorLevel switch
        {
            6 => transition.GetProperty("level6"),
            7 => transition.GetProperty("level7").GetProperty("state"),
            8 => transition.GetProperty("level8Descent").GetProperty("state"),
            9 => transition.GetProperty("level9Descent").GetProperty("state"),
            10 => transition.GetProperty("level10Descent").GetProperty("state"),
            11 => transition.GetProperty("state"),
            12 => transition.GetProperty("state"),
            13 => transition.GetProperty("stair").GetProperty("state"),
            14 => transition.GetProperty("state"),
            15 => transition.GetProperty("state"),
            16 => transition.GetProperty("state"),
            17 => transition.GetProperty("state"),
            18 => transition.GetProperty("state"),
            19 => transition.GetProperty("state"),
            20 => transition.GetProperty("result"),
            _ => throw new ArgumentOutOfRangeException(nameof(floorLevel)),
        };
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        if (data.Length != 0x10000 || Convert.ToHexStringLower(SHA256.HashData(data)) != oracle.GetProperty("sourceDataSha256").GetString() ||
            Word(data, 0x0096) != floorLevel)
            throw new InvalidDataException($"Native C2 active level-{floorLevel} source segment changed.");

        var records = new Dictionary<ushort, byte[]>();
        foreach (JsonElement allocation in oracle.GetProperty("sourceHeap").EnumerateArray())
        {
            ushort handle = allocation.GetProperty("handle").GetUInt16();
            byte[] record = Convert.FromHexString(allocation.GetProperty("record").GetString()!);
            if (record.Length != allocation.GetProperty("length").GetInt32() || !records.TryAdd(handle, record))
                throw new InvalidDataException($"Native C2 level-{floorLevel} heap record {handle:x4} is invalid or repeated.");
        }
        var caches = new Dictionary<ushort, byte[]>();
        foreach (JsonElement block in oracle.GetProperty("sourceGlobalBlocks").EnumerateArray())
            if (!caches.TryAdd(block.GetProperty("handle").GetUInt16(), Convert.FromHexString(block.GetProperty("bytes").GetString()!)))
                throw new InvalidDataException($"Native C2 level-{floorLevel} cache handle is repeated.");
        var objects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"Native C2 level-{floorLevel} object {index} has no eight-byte record.");
            objects.Add((byte)index, record);
            objectHandles.Add((byte)index, handle);
        }
        var descriptorCaches = new Dictionary<ushort, byte[]>();
        for (int level = 0; level < 28; level++)
        {
            if (level == floorLevel) continue;
            ushort handle = Word(data, 0x3d96 + level * 36 + 6);
            if (handle == 0) continue;
            if (!caches.TryGetValue(handle, out byte[]? cache))
                throw new InvalidDataException($"Native C2 level{level} cache {handle:x4} is absent from the level-{floorLevel} source blocks.");
            descriptorCaches.Add(handle, cache);
        }
        ushort playerHandle = Word(data, 0x4ef0);
        if (descriptorCaches.Count != caches.Count || !records.ContainsKey(playerHandle))
            throw new InvalidDataException($"Native C2 level-{floorLevel} cache or player inventory roots changed.");
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)Word(data, 0x038a), (short)Word(data, 0x0388),
            new MapPosition(data[0x4e23], data[0x4e22]), objects, objectHandles, descriptorCaches);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: true, showPartOneStory: false);
        byte[] beforeData = data.ToArray();
        var beforeRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        byte[] managedSave = session.EncodeApplicationSave();
        if (!beforeData.AsSpan().SequenceEqual(data) || beforeRecords.Any(pair =>
                !records.TryGetValue(pair.Key, out byte[]? actual) || !pair.Value.AsSpan().SequenceEqual(actual)))
            throw new InvalidDataException($"C2 level-{floorLevel} save encoding mutated the native source state.");
        byte[] comparableNativeSave = nativeSave.ToArray();
        comparableNativeSave.AsSpan(188, 2).Clear();
        comparableNativeSave.AsSpan(1431, 256).Clear();
        comparableNativeSave.AsSpan(1861, 192).Clear();
        // The original loader ignores this extension. C# preserves the next random draw across restarts.
        ExpectTurnOrder(comparableNativeSave, world);
        int extension = Word(nativeSave, 12) + 56;
        "C2R1"u8.CopyTo(comparableNativeSave.AsSpan(extension));
        beforeData.AsSpan(0x4fca, 4).CopyTo(comparableNativeSave.AsSpan(extension + 4));
        if (!managedSave.AsSpan().SequenceEqual(comparableNativeSave))
        {
            int difference = Enumerable.Range(0, Math.Min(managedSave.Length, comparableNativeSave.Length))
                .FirstOrDefault(index => managedSave[index] != comparableNativeSave[index], -1);
            throw new InvalidDataException(difference < 0
                ? $"Managed C2 level-{floorLevel} save length differs from native ({managedSave.Length} vs {comparableNativeSave.Length})."
                : $"Managed C2 level-{floorLevel} save differs from native at {difference} ({managedSave[difference]:x2} vs {comparableNativeSave[difference]:x2}); bytes={nativeSave.Length}/{managedSave.Length}.");
        }

        JsonElement loader = oracle.GetProperty("loader");
        var loaderRoutes = new List<(JsonElement State, string Route)> { (loader, "preloaded") };
        if (oracle.TryGetProperty("coldLoader", out JsonElement coldLoader)) loaderRoutes.Add((coldLoader, "cold"));
        foreach ((JsonElement state, string route) in loaderRoutes)
        {
            byte[] loadedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            if (state.GetProperty("level").GetInt32() != floorLevel ||
                state.GetProperty("readCalls").GetInt32() != (floorLevel == 6 ? 101 : floorLevel == 8 ? route == "cold" ? 130 : 131 : floorLevel == 9 ? route == "cold" ? 146 : 147 : floorLevel == 10 ? route == "cold" ? 161 : 162 : floorLevel == 11 ? route == "cold" ? 179 : 180 : floorLevel == 12 ? route == "cold" ? 199 : 200 : floorLevel == 13 ? route == "cold" ? 218 : 219 : floorLevel == 14 ? route == "cold" ? 241 : 242 : floorLevel == 15 ? route == "cold" ? 262 : 263 : floorLevel == 16 ? route == "cold" ? 279 : 280 : floorLevel == 17 ? route == "cold" ? 299 : 300 : floorLevel == 18 ? route == "cold" ? 321 : 322 : floorLevel == 19 ? route == "cold" ? 342 : 343 : floorLevel == 20 ? route == "cold" ? 368 : 369 : route == "cold" ? 114 : 115) ||
                state.GetProperty("statusCalls").GetArrayLength() != 0 || loadedData.Length != 0x10000 ||
                (route == "cold" && (!state.GetProperty("completed").GetBoolean() || state.GetProperty("returnHookCalls").GetInt32() != 1)))
                throw new InvalidDataException($"Native C2 active level-{floorLevel} {route} load fixture changed.");
            int expectedObjects = Enumerable.Range(1, 255).Count(index => Word(loadedData, 0x4a66 + index * 2) != 0);
            int expectedCaches = Enumerable.Range(0, 28).Count(level => Word(loadedData, 0x3d96 + level * 36 + 6) != 0);
            var managed = route == "cold" ? EpisodeTwoApplicationSaveRecovery.CreateCold(image, nativeSave) :
                EpisodeTwoApplicationSaveRecovery.Create(image, nativeSave);
            CompareActiveFloorLoad(managed, state, route, floorLevel, expectedObjects, expectedCaches);
        }
        if (floorLevel is >= 6 and <= 20)
        {
            // Original cold loader, then all directions from arrival and each walkable neighbour.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            ushort[] prefixes = floorLevel switch
            {
                8 or 19 => [0, 1, 3, 5],
                10 => [0, 1, 2, 3, 6, 7, 8],
                11 or 13 or 15 or 17 or 18 => [0, 1, 2, 3, 4, 5, 6, 7, 8],
                14 or 20 => [0, 1, 5],
                16 => [0, 1, 2, 3, 4, 5, 8],
                12 => [0, 1, 2, 5],
                _ => [0, 3, 4, 5]
            };
            foreach (ushort first in prefixes)
            for (ushort action = 1; action <= 8; action++)
            {
                var resumed = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, nativeSave),
                    importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true,
                    readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30));
                if (first != 0) resumed.Move(first);
                var result = resumed.Move(action);
                var after = resumed.World;
                byte[] segment = after.Player.Data;
                if (floorLevel == 20 && first == 5 && action is 5 or 6)
                {
                    // CASTLE2 reloads the roster in map object order after these Stone Giant encounters.
                    byte[] untagged = resumed.EncodeApplicationSave();
                    untagged.AsSpan(Word(untagged, 12) + 52, 12).Clear();
                    untagged.AsSpan(Word(untagged, 20) - 256, 256).Clear();
                    var loaded = EpisodeTwoApplicationSaveRecovery.CreateCold(image, untagged).Player;
                    byte[] roster = loaded.Items[Word(loaded.Data, 0x4fd2)];
                    byte[] positions = Enumerable.Range(0, Word(roster, 0))
                        .SelectMany(i => loaded.Items[Word(roster, 4 + 2 * i)].AsSpan(22, 2).ToArray()).ToArray();
                    if (Word(loaded.Data, 0x4e02) != 36 || !positions.AsSpan().SequenceEqual(Convert.FromHexString(
                        "370b390e370c3b0c3b12210c0324131135271d0c2f0c03251a0c2d25072b3d261f0c3b26350c390c3c0c")))
                        throw new InvalidDataException("Level 20 health or creature order differs from the original loader.");
                }
                if (floorLevel == 18 && (first, action) is (6, 7) or (7, 6) &&
                    result.Message != "You trigger a hidden glyph!")
                    throw new InvalidDataException($"Level 18 glyph differs from native: {result.Message}.");
                if (floorLevel == 18 && first == 0 && action == 8 && result.Message != "You fell into a pool of water!")
                    throw new InvalidDataException($"Level 18 water trap differs from native: {result.Message}.");
                if (floorLevel == 17 && first != 0 && Math.Abs(first - action) == 4 &&
                    result.Message != "You miss the Magma Elemental by a league!")
                    throw new InvalidDataException($"Level 17 Magma Elemental miss differs from native: {result.Message}.");
                if (floorLevel == 16 && first != 0 && Math.Abs(first - action) == 4)
                {
                    var giant = after.Player.Items.Values.Single(record => record.Length == 42 && record[1] == 22 &&
                        record[22] == 51 && record[23] == 44);
                    if (result.Message != "You hit the Frost Giant in the arm!" || Word(giant, 2) != 81 || Word(giant, 10) != 0x87)
                        throw new InvalidDataException($"Level 16 Frost Giant hit differs from native: {result.Message}.");
                }
                if (floorLevel == 8 && first == 1 && action == 1)
                {
                    if (result.Message != "You trigger a hidden glyph!\nYou feel slower" || Word(segment, 0x4e1c) != 150 ||
                        !segment.AsSpan(0x4f1e, 10).SequenceEqual(Convert.FromHexString("1e004000ceff00000000")))
                        throw new InvalidDataException($"Level 8 slowing glyph differs from native: {result.Message}.");
                    var restored = EpisodeTwoApplicationSaveRecovery.CreateCold(image, resumed.EncodeApplicationSave());
                    if (Word(restored.Player.Data, 0x4e1c) != 150 ||
                        !restored.Player.Data.AsSpan(0x4f1e, 10).SequenceEqual(segment.AsSpan(0x4f1e, 10)))
                        throw new InvalidDataException("Level 8 slowing glyph did not survive reload.");
                }
                AppendMovement(hash, after);
            }
            string expected = floorLevel switch
            {
                6 => "a8dc142c9e3e33968fc8262f539b53aecb6786ce2f78d21f25b301996ec10f52",
                7 => "7986f793c715ab8e1a44bbfbcd628283c504f49c5264d2f054c1ac536ec0c0fc",
                8 => "e5929d4bc63501c4a4e97d7bc842a7b10ec4af9381ccd288f62230e0b14a2305",
                9 => "cc476608cbac6e7e03c9290ec87fb965fcb3aa6221cbd04f95c7100bdc5d4f23",
                10 => "d9a9d31a1760f2b27c81885e2196ec97ff4198617b3668549d33aafaade888a9",
                11 => "913a3f7ac48c000d6d3d083e90df0185960ac7fe616e983009c47f25fd1dee1e",
                12 => "7ec04272c73ee60d120d85462c639f3ed67230d902ed904178db6efab55da141",
                13 => "fd6bd32a9d871b6fca6f911d9c1a128211a879414cdfa5c7057b97f6f7650727",
                14 => "e16876045cc2ea4bb203e19a43c54dfa5dc5af6fedcca753afdbce27380217f7",
                15 => "ba992e7486a7989861e422ed049d62518504c7af2d72f939e4709be92c7aebc7",
                16 => "eb988d2ddafa685e2ced25891d951fe4c014de68caa4e05a1548f9d3c5d12c9f",
                17 => "0ef0ac30c05985135c52922573f8c3b5f8fd8f0b7081b96e7b7bc5179e8474a7",
                18 => "3694e135679c2a491eb8767b8a715e7186363d3857b0790a5a4d18fbfb993aef",
                19 => "655974f4ba0fe3d75f5a393a22b47aa2b38ab8cc7938ecfb7c50c11e77a312bb",
                20 => "7b28b7dce6f27adcad59501fff6b1d1cfef136e86fe269e350f20aa5c7a8589e",
                _ => throw new InvalidDataException()
            };
            string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
            if (actual != expected) throw new InvalidDataException($"Level {floorLevel} cold movement differs from native: {actual}.");
        }
        if (floorLevel is >= 6 and <= 20)
        {
            var searching = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, nativeSave),
                importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
            var search = searching.Move(42);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            AppendMovement(hash, searching.World);
            string expectedSearch = floorLevel switch
            {
                6 => "c286dee973c5adb1054d8964727c0f5704dbc9534d25354c8e665f946a67da29",
                7 => "37c47af5747908cce60a48ef2de2451e655dc94e95bbd0047ef1f82eaa1bc389",
                8 => "3df57b2865e30785fa21b27dbf144665a74ab5cfa90d511bbd0073453cd9f21a",
                9 => "5694da4697e1de95012149e78275e40466a3add9b840c1570adf450bd45311fa",
                10 => "5f4b40a3b31daaaf196dc1aa6ab444f3a11e87139d17bf4ca4050cdc44df2726",
                11 => "f496c52174db4258f85dca22a63951993eee1af68a4fd985dc88e2abadedaadb",
                12 => "028803d86d9d64d78149aff348b4b6ba39653e102fcdb90266395b8f12e66069",
                13 => "c05cd0407975f4aaca11118f5af39f8f1b852bfe5a845d4d67ff6e57627d9245",
                14 => "cc94165b12dd202f09e88e52c25d4d7d2d0a7f2033017b9649de5583d9c67caf",
                15 => "d9943c48d346c36cb0e2e99cec90af43c7520665593eecfb7dcba6db0db1810a",
                16 => "4a7149c4a6bae1d0b146641b7eb63c33b478f23c6d601de56ef32c31215253a5",
                17 => "123c7b9df600e4c2991c56ffbfdcc8f3f3a461a25e06c0554ed23a5b889352f1",
                18 => "c373b74e40ef03df97e79948f3736b905f7f0c42e837d08f9a5253246daa65af",
                19 => "a9e75b6f5cd9ca3d0bff2fc17723e4c99686d4faf775a53ea2ed9371b66641b1",
                20 => "6b65ca357f3f3a3e29044c06b2c0a3e204985077c0a87674346a85b6818c82e9",
                _ => throw new InvalidDataException()
            };
            if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expectedSearch)
                throw new InvalidDataException($"Level {floorLevel} Search differs from native: {search.Message}.");
            if (floorLevel == 18)
            {
                var restored = EpisodeTwoApplicationSaveRecovery.CreateCold(image, searching.EncodeApplicationSave());
                if (search.Message != "You find a trap!" || restored.Player.Data[10824] != 0x23)
                    throw new InvalidDataException("Level 18 Search did not preserve the revealed trap.");
            }
            if (floorLevel != 9)
            {
                byte[] checkpoint = searching.EncodeApplicationSave();
                if (floorLevel == 8)
                {
                    byte[] duplicate = checkpoint.ToArray();
                    int order = Word(duplicate, 20) - 256;
                    duplicate[order + 2] = duplicate[order + 1];
                    try
                    {
                        EpisodeTwoApplicationSaveRecovery.CreateCold(image, duplicate);
                        throw new InvalidOperationException("A duplicate creature in the saved order was accepted.");
                    }
                    catch (InvalidDataException ex) when (ex.Message == "Invalid saved creature order.") { }
                }
                var resumedSearch = new EpisodeTwoStartSession(image,
                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, checkpoint),
                    importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                string expectedRepeat = floorLevel switch
                {
                    6 => "7d46ab97e8439f9e339490316d13a33e5dbb6a2f191720af7a87f7dfe78d9448",
                    7 => "b451ef80d8691797c3ad721621fb3e3d1eff1a18ecc0468f2e8c4930c8e9ae02",
                    8 => "9829e6a86e9fc8be20f099ac6986a41b7521709719d21837f288132cc81cb894",
                    10 => "3e3f03379903292694e858853d7c74118e3c54b84b2497a5dba6d97409761518",
                    11 => "7ce3c46a21e9b28a120d4e2ca658fe51166bc745ede0b266dfe62fe40b03d9a3",
                    12 => "199c3c8c7da3bee47680ed268792f78c942509b102f6f16313dd5ed5f3d56ef3",
                    13 => "8b575f611e76af1cd6cad43ebb7637053f64b6322928f5d52f4cd7e387e6e0f4",
                    14 => "638bc8f684011dc00ded2ece00c21038bd5b2bfb421ee6f1d3baa6a07a7cd539",
                    15 => "0c69e2a2e5148030f0ddd964f04174ced39e1aad904f5fd93a864465ac3fcb23",
                    16 => "839416ef6dfeaf6cbdb440c3e07cd7a9a00707c6ba43d8cf7380f3c7f0231d0e",
                    17 => "22dd9729ee8338e6e6292355bcc3b5ff9c28a3b91a6ae29e4b90c99d8b9da9f2",
                    18 => "e73c4140b202eee05e6686ffd765f4126f659e91748190be1beb53de219fabfa",
                    19 => "cdb28571a3a168ee17322efc3fc0985134afd153662c128f0efa7adc619f0e80",
                    20 => "acf36c3216ac2e35d84d3edbe56d2c8ba1c64cf3da32a03417605903bcc13108",
                    _ => throw new InvalidDataException()
                };
                foreach (var searchSession in new[] { searching, resumedSearch })
                {
                    var run = searchSession;
                    var repeat = run.Move(42);
                    AppendMovement(hash, run.World);
                    if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expectedRepeat)
                        throw new InvalidDataException($"Level {floorLevel} repeated Search differs after reload={run == resumedSearch}: {repeat.Message}.");
                    if (floorLevel == 18)
                    {
                        // Search twice, revisit Level 17 twice, then Search until the Ice Devil kills the player.
                        string[] visitTurns =
                        [
                            "f18f55000f08f5995194133567ed1103c25fb5552403ce43fe0d7bb18bef6313",
                            "332521e578a2339d4898cf438c42b00345b51e9014972649a0f5d01960643ba3",
                            "7c5e54f809f170e60713f900087916df4e96a75ac6f53b1f08d77a9c4cd800f4",
                            "237f9392ed73533ee31823e2bb566febecdcbfcfb4c29b12c0d7772e7964daa9",
                            "c09d2623b9f49f0979accc93b5cdebdb3b7c3963cf22382d9dd1104a482e5c7b",
                            "7b5eccdd409f08d9962e51e8067e3c2e774be0c62a9a3914bdfa6af04f987c21",
                            "47a7473b9e550034bc7108913fddf8dff186ea02d976155c20891c054ac1ca36",
                            "36fa48ac0e161daadbce5a236088c402a7e94bd29c76da8f7c983bf177d3c00a",
                        ];
                        for (int step = 0; step < visitTurns.Length; step++)
                        {
                            var actionResult = run.Move((ushort)(step < 4 ? 9 + step % 2 : 42));
                            AppendMovement(hash, run.World);
                            if (Convert.ToHexStringLower(hash.GetHashAndReset()) != visitTurns[step])
                                throw new InvalidDataException($"Level 18 revisit step {step} differs from native after reload={searchSession == resumedSearch}. {actionResult.Message}");
                            _ = run.Scene();
                            if (step == 3) VerifyAdjacent(true);
                            if (step is 3 or 5) VerifyAdjacent(false);

                            void VerifyAdjacent(bool attack)
                            {
                                // Step north off the stair, then attack south or Search next to the Ice Devil.
                                var adjacent = new EpisodeTwoStartSession(image,
                                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, run.EncodeApplicationSave()),
                                    importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                                string[] adjacentTurns = attack ?
                                [
                                    "d935962cc58f37e745cea3aa80189521562ef738b69b292738ec9b9d12015fa0",
                                    "972f050df5786da4d70ee2b93620aaf98d876b6ffe3710357f9b4544300ff108",
                                    "57019dc130a0146ec3c5be4f738c798ce42ccc47dc055dc27c6182a6ec3afa76",
                                    "e7e10a1500a242c13c1f3d3b7d36ed0faba7c34220e6bbdbf46d94a0c00fad27",
                                ] : step == 5 ?
                                [
                                    "a599e11f40bfaa0f5a491966caf4689d17ff2c42851c365c6d05d523a1917c0d",
                                    "cc39f1c7104c6f25cc1a79c5a0fb75c2ed8f9f3f6c85b8abf7a102baa973c5bb",
                                ] :
                                [
                                    "d935962cc58f37e745cea3aa80189521562ef738b69b292738ec9b9d12015fa0",
                                    "061165bb9da118942fbdb37ddc8e24079d345ce9829989ac3e73eb4a3cab0007",
                                    "728ddc012ac2ad2719d14319ca07ef49cface5d972529dccd2afac079d1e73c3",
                                    "b9724e2b6a2ea29e691be9df2846890c2e94322d1a4970c056b470f0989646b8",
                                    "9159c1dafb2e7c9824e511499e7ee05f83d405e001b8d35642dc2e4a0a02f95e",
                                ];
                                for (int turn = 0; turn < adjacentTurns.Length; turn++)
                                {
                                    var result = adjacent.Move((ushort)(turn == 0 ? 1 : attack ? 5 : 42));
                                    AppendMovement(hash, adjacent.World);
                                    if (Convert.ToHexStringLower(hash.GetHashAndReset()) != adjacentTurns[turn])
                                        throw new InvalidDataException($"Ice Devil turn {turn} after step {step}, attack={attack}, differs from native. {result.Message}");
                                    _ = adjacent.Scene();
                                    if (attack && turn == 1 && searchSession == searching)
                                        VerifyIceDevilGate(adjacent.EncodeApplicationSave(), hash);
                                    if (searchSession == resumedSearch && turn + 1 < adjacentTurns.Length)
                                        adjacent = new EpisodeTwoStartSession(image,
                                            EpisodeTwoApplicationSaveRecovery.CreateCold(image, adjacent.EncodeApplicationSave()),
                                            importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                                }
                            }
                            if (searchSession == resumedSearch && step + 1 < visitTurns.Length)
                                run = new EpisodeTwoStartSession(image,
                                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, run.EncodeApplicationSave()),
                                    importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                        }
                    }
                }
            }
        }
        string? upstairs = floorLevel switch
        {
            6 => "82eb593ba017e3b5497887e5f4f50f497c76bef08a5a9a7ae68d25f7495e8138",
            7 => "9e3dd3aca622303c0bf9f52ac2128308f7c27495cebf4e356dc343daaa1fe4bb",
            8 => "41eb64828a585f7032361fd7d55bf434e9538609d69dd20eecef51716af048db",
            10 => "0abe4fe2346a64859094e461939b3d3a514cefc25b65ffb0ef7a4726c6c3fd26",
            11 => "e61dfed74f43f763c2d4fddde657d755ce1d3f579d88883c05809ba7c2348e66",
            12 => "35187193a86b63bd684b85a5c05607b5add320ef82d64a81e2dca6033af7c086",
            13 => "ee24ff263de04be530cc94f1b2e8b7e33fa2071f41bc56f41bb5aa092a034dbc",
            14 => "73996545f3276cf55147176324c355ae560de6f386712c9d6931ed6491ad2530",
            15 => "bfe4d5cc0a8b2648a7aabb3acde821f561f84e82894a682bbc086546dfffef8a",
            18 => "300ccccd102377fe96dd655be3daa6d34f97ec00b47b6665274ce460171fc698",
            19 => "221fd882c0f2532d7e40b550d9b16faa37dc2f2a81ae97be6a123ad754904007",
            9 => "7fc01dd15e9a66306f0a8a207b2df7655af3e625dd4d2269dbaef0618e6af45b",
            16 => "2ec963d602da6d474023575fb47387cc8feca61a4c0a3a49301a8204d25cf261",
            17 => "0d6cae4eb3a41f9d48c753cdd2f997fe38550a2b98e088c47e1e8181969ee65b",
            20 => "79c24fc67cf90eee64778f012fdeaaf19c8b8c944484e8d53a20e573319e53c0",
            _ => null
        };
        if (upstairs != null)
        {
            var stairSession = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, nativeSave),
                importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var climb = stairSession.Move(9);
            if (floorLevel == 16 && climb.Message != "You hit the Frost Giant!\nThe Frost Giant throws an iceball at you and hits!")
                throw new InvalidDataException($"Level 16 stair encounter text differs from native: {climb.Message}.");
            AppendMovement(hash, stairSession.World);
            if (Convert.ToHexStringLower(hash.GetHashAndReset()) != upstairs)
                throw new InvalidDataException($"Level {floorLevel} upstairs differs from native.");
            if (floorLevel is 9 or 16 or 17 or 20)
            {
                if (Word(stairSession.World.Player.Data, 0x0096) != floorLevel)
                    throw new InvalidDataException("Occupied stair should trigger combat.");
            }
            else VerifyReturn();

            void VerifyReturn()
            {
                string downstairs = floorLevel switch
                {
                    6 => "09b484346769db794fe643537d74cb6989f7cfb75bba080bb60de91b895fd5a8",
                    7 => "a1736af96011a12a3859c2095b7af8503da1bca6dead14d19abc65db873252f0",
                    8 => "fddbf87b838a82961f6d304527947510b87d5378acd1432a6a257b0290b28c8a",
                    10 => "c2899e36fffc36be720d0dbb0044063d2b2ea06b731da84a7d67c2009e9ba2d7",
                    11 => "2f4ef9560a7916d57d151e7ae3c33ef389172c8954d21f07c492f234017de4e0",
                    12 => "c62c52a9550e775cb7cc83ddc7005c6c65df950c4c260f2cfd7c42326848a9c6",
                    13 => "ca5b9a9e66a7f255a807a061fcbc2903ae1bdb931ec95a70ae6840b5eeee9880",
                    14 => "fcb5d70a832ae61adcec96b2be676772516574d9a3839fc97ebf7a0ba0de06b8",
                    15 => "7547c865b5b6eb7c4815a1ad18da4fc455667a7cc347e8f5da1a7abeaf36aee0",
                    18 => "31468e955774fd845e95f1611824bc5ab52538949c787fa1b0cb88562e8f77df",
                    19 => "35348e9234d8d8d938584c7809016785fbfe6289425ec9d2da151616cd486530",
                    _ => throw new InvalidDataException()
                };
                var reloaded = new EpisodeTwoStartSession(image,
                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, stairSession.EncodeApplicationSave()),
                    importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                foreach (var returning in new[] { stairSession, reloaded })
                {
                    returning.Move(10);
                    AppendMovement(hash, returning.World);
                    if (Convert.ToHexStringLower(hash.GetHashAndReset()) != downstairs)
                        throw new InvalidDataException($"Level {floorLevel} return differs from native after reload={returning == reloaded}.");
                }
            }
        }
        if (floorLevel == 9)
        {
            // Native Level 10 generation at each sampled second, including active and inactive arrivals.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            for (int second = 0; second < 60; second++)
            {
                var arrival = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, nativeSave),
                    importedPartOne: false, showPartOneStory: false, movementAllowed: true, coldStartConnector: true,
                    readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, second));
                arrival.Move(4);
                arrival.Move(2);
                AppendMovement(hash, arrival.World);
            }
            if (Convert.ToHexStringLower(hash.GetHashAndReset()) !=
                "6e46b5b5adba1711739cdc558f52f7453bcb870c22d4618030d79d24d892e1ef")
                throw new InvalidDataException("Level 10 trapdoor arrivals differ from native.");
        }

        void VerifyIceDevilGate(byte[] beforeGate, IncrementalHash hash)
        {
            // Original Search dispatcher, adjacent alerted Ice Devil. Gate rolls 59 and 60.
            foreach (var (random, expected, summoned) in new[]
            {
                (34567876u, "73f18d61770e97dab4194bd518b50066f5596377f9b23ea5f981a1fb295bb1c0", true),
                (2469134u, "98a0d6e6295cd965e3863a54bb4acca492468585ba183f4444a28fd1541201bc", false)
            })
            {
                var loaded = EpisodeTwoApplicationSaveRecovery.CreateCold(image, beforeGate);
                BinaryPrimitives.WriteUInt32LittleEndian(loaded.Player.Data.AsSpan(0x4fca), random);
                var gate = new EpisodeTwoStartSession(image, loaded, importedPartOne: false,
                    showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                var response = gate.Move(42);
                AppendMovement(hash, gate.World);
                if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expected ||
                    response.Message != (summoned ? "The Ice Devil opens a gate!\n" : "") + "You are interrupted!")
                    throw new InvalidDataException($"Ice Devil gate {random} differs. {response.Message}");
                _ = gate.Scene();
                var restoredGate = EpisodeTwoApplicationSaveRecovery.CreateCold(image, gate.EncodeApplicationSave());
                AppendMovement(hash, restoredGate);
                if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expected)
                    throw new InvalidDataException("Ice Devil gate changed after reload.");
                var resumedGate = new EpisodeTwoStartSession(image, restoredGate, importedPartOne: false,
                    showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
                string nextTurn = summoned
                    ? "18252f34547631f43cfab966adf4467f98667cd2f47b3f2c23dc383bebf51897"
                    : "a6c462d5afc8c1523f479ee4309f6dbc1a1389a9d016b95f2c02af2a45dda8e2";
                foreach (var followup in new[] { gate, resumedGate })
                {
                    var afterGate = followup.Move(42);
                    AppendMovement(hash, followup.World);
                    if (Convert.ToHexStringLower(hash.GetHashAndReset()) != nextTurn ||
                        afterGate.Message?.Split("The Ice Devil bites you!").Length != (summoned ? 3 : 1) ||
                        !summoned && afterGate.Message != "The Ice Devil freezes you!\nYou are interrupted!")
                        throw new InvalidDataException($"Turn after Ice Devil gate {random} differs. {afterGate.Message}");
                }
            }
        }

        static void AppendMovement(IncrementalHash hash, RecoveredEpisodeTwoStartWorld after)
        {
            byte[] segment = after.Player.Data;
            hash.AppendData(segment, 0x0cf2, 0x3000);
            hash.AppendData(segment, 0x3d0a, 4);
            hash.AppendData(segment, 0x4e22, 2);
            hash.AppendData(segment, 0x4fca, 4);
            foreach (var entry in after.MapObjects.OrderBy(pair => pair.Key))
            {
                ushort actor = (ushort)(Word(entry.Value, 0) & 0xfffe);
                if (actor != 0) hash.AppendData(after.Player.Items[actor], 14, 4);
            }
            hash.AppendData(segment, 0x0096, 2);
            hash.AppendData(segment, 0x4e02, 2);
            hash.AppendData(segment, 0x4fce, 1);
        }

        if (floorLevel == 8)
        {
            JsonElement[] relocations = loader.GetProperty("loaderHeapRelocations").EnumerateArray().ToArray();
            var targetRanges = new List<(int Start, int End)>();
            foreach (JsonElement relocation in relocations)
            {
                int sourcePointer = relocation.GetProperty("from").GetInt32();
                int targetPointer = relocation.GetProperty("to").GetInt32();
                int length = relocation.GetProperty("length").GetInt32();
                byte[] record = Convert.FromHexString(relocation.GetProperty("record").GetString()!);
                if (sourcePointer >= 0x10000 || sourcePointer + length <= 0xf000 ||
                    targetPointer < 0x8000 || targetPointer + length > 0xe400 || record.Length != length ||
                    targetRanges.Any(range => targetPointer < range.End && range.Start < targetPointer + length))
                    throw new InvalidDataException("Native C2 level-eight movable-heap relocation fixture changed or overlaps.");
                targetRanges.Add((targetPointer, targetPointer + length));
            }
            if (relocations.Length != 17)
                throw new InvalidDataException("Native C2 level-eight loader did not relocate the 17 stack-overlapping movable blocks.");
        }
        Console.WriteLine(floorLevel == 9 && !oracle.TryGetProperty("coldLoader", out _)
            ? "PASS C2 active level-9 application save: native stream and preloaded loader match; managed cold decode preserves captured state, inventory and caches."
            : $"PASS C2 active level-{floorLevel} application save: native stream and preloaded/cold loader states match the managed path.");
    }

    static void VerifyEpisodeTwoActiveFloorLoad(NeImage image, string evidenceRoot)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot,
            "episode-2-application-save-active-floor-oracle.json")));
        JsonElement loader = document.RootElement.GetProperty("loader");
        byte[] nativeData = Convert.FromHexString(loader.GetProperty("dataSegment").GetString()!);
        byte[] nativeSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-active-floor.bin"));
        if (loader.GetProperty("level").GetInt32() != 5 || loader.GetProperty("readCalls").GetInt32() != 84 ||
            loader.GetProperty("statusCalls").GetArrayLength() != 0 || nativeData.Length != 0x10000)
            throw new InvalidDataException("Native C2 active level-five load fixture changed.");

        RecoveredEpisodeTwoStartWorld managed = EpisodeTwoApplicationSaveRecovery.Create(image, nativeSave);
        CompareActiveFloorLoad(managed, loader, "preloaded");
        JsonElement coldLoader = document.RootElement.GetProperty("coldLoader");
        byte[] coldData = Convert.FromHexString(coldLoader.GetProperty("dataSegment").GetString()!);
        if (coldLoader.GetProperty("level").GetInt32() != 5 || coldLoader.GetProperty("readCalls").GetInt32() != 84 ||
            coldLoader.GetProperty("statusCalls").GetArrayLength() != 0 || coldData.Length != 0x10000 ||
            !coldLoader.GetProperty("completed").GetBoolean() || coldLoader.GetProperty("returnHookCalls").GetInt32() != 1)
            throw new InvalidDataException("Native C2 cold active level-five load fixture changed.");
        var coldAllocations = coldLoader.GetProperty("allocations").EnumerateArray().ToDictionary(
            allocation => allocation.GetProperty("handle").GetUInt16(),
            allocation => Convert.FromHexString(allocation.GetProperty("record").GetString()!));
        var coldPointers = coldLoader.GetProperty("allocations").EnumerateArray().ToDictionary(
            allocation => allocation.GetProperty("handle").GetUInt16(),
            allocation => allocation.GetProperty("pointer").GetUInt16());
        if (coldAllocations.Count != 80 || Word(coldData, 0x4a66 + 23 * 2) != 0x609c ||
            Word(coldData, 0x4a66 + 24 * 2) != 0x609e || !coldAllocations.ContainsKey(0x609c) || !coldAllocations.ContainsKey(0x609e) ||
            !coldAllocations[0x609c].AsSpan().SequenceEqual(Convert.FromHexString("000000000b000000")) ||
            !coldAllocations[0x609e].AsSpan().SequenceEqual(Convert.FromHexString("000000000f000000")) ||
            Word(coldData, 0x609c) != coldPointers[0x609c] || Word(coldData, 0x609e) != coldPointers[0x609e] ||
            !coldData.AsSpan(coldPointers[0x609c], 8).SequenceEqual(coldAllocations[0x609c]) ||
            !coldData.AsSpan(coldPointers[0x609e], 8).SequenceEqual(coldAllocations[0x609e]))
            throw new InvalidDataException("Native C2 cold level-five loader did not restore and remap the two map-object records.");
        RecoveredEpisodeTwoStartWorld coldManaged = EpisodeTwoApplicationSaveRecovery.CreateCold(image, nativeSave);
        CompareActiveFloorLoad(coldManaged, coldLoader, "cold", expectedCacheCount: 3);
        Console.WriteLine("PASS C2 active level-five application load: preloaded and cold routes match native actor, inventory, map and cache graphs.");
    }

    static void CompareActiveFloorLoad(RecoveredEpisodeTwoStartWorld managed, JsonElement loader, string route,
        int level = 5, int expectedObjectCount = 24, int expectedCacheCount = 4)
    {
        byte[] managedData = managed.Player.Data;
        byte[] nativeData = Convert.FromHexString(loader.GetProperty("dataSegment").GetString()!);
        if (Word(managedData, 0x0096) != level || managed.Width != 64 || managed.Height != 64 ||
            managedData[0x4e23] != nativeData[0x4e23] || managedData[0x4e22] != nativeData[0x4e22] ||
            !managedData.AsSpan(0x0cf2, 0x3000).SequenceEqual(nativeData.AsSpan(0x0cf2, 0x3000)) ||
            !managedData.AsSpan(0x4ee6, 10).SequenceEqual(nativeData.AsSpan(0x4ee6, 10)) ||
            !managedData.AsSpan(0x3d0a, 4).SequenceEqual(nativeData.AsSpan(0x3d0a, 4)) ||
            managed.MapObjects.Count != expectedObjectCount || managed.ObjectHandles.Count != expectedObjectCount ||
            managed.SavedLevelCaches?.Count != expectedCacheCount)
            throw new InvalidDataException($"Managed C2 {route} active level{level} load differs: level={Word(managedData, 0x0096)}, position={managedData[0x4e23]},{managedData[0x4e22]} vs {nativeData[0x4e23]},{nativeData[0x4e22]}, map={managedData.AsSpan(0x0cf2, 0x3000).SequenceEqual(nativeData.AsSpan(0x0cf2, 0x3000))}, local={managedData.AsSpan(0x4ee6, 10).SequenceEqual(nativeData.AsSpan(0x4ee6, 10))}, clock={managedData.AsSpan(0x3d0a, 4).SequenceEqual(nativeData.AsSpan(0x3d0a, 4))}, objects={managed.MapObjects.Count}/{expectedObjectCount}, caches={managed.SavedLevelCaches?.Count}/{expectedCacheCount}.");

        var nativeRecords = loader.GetProperty("allocations").EnumerateArray().ToDictionary(
            allocation => allocation.GetProperty("handle").GetUInt16(),
            allocation => Convert.FromHexString(allocation.GetProperty("record").GetString()!));
        string? inventoryDifference = InventoryGraphDifference(Word(managedData, 0x4ef0), Word(nativeData, 0x4ef0),
            handle => managed.Player.Items.TryGetValue(handle, out byte[]? record) ? record : null,
            handle => nativeRecords.TryGetValue(handle, out byte[]? record) ? record : null);
        if (inventoryDifference is not null)
            throw new InvalidDataException($"Managed C2 {route} active level{level} player inventory graph differs: {inventoryDifference}.");
        foreach (var pair in managed.MapObjects)
        {
            if (!managed.ObjectHandles.TryGetValue(pair.Key, out ushort handle) ||
                !managed.Player.Items.TryGetValue(handle, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
                throw new InvalidDataException($"Managed C2 {route} active level{level} object {pair.Key} has an invalid handle link.");
            ushort nativeHandle = Word(nativeData, 0x4a66 + pair.Key * 2);
            nativeRecords.TryGetValue(nativeHandle, out byte[]? nativeRecord);
            if (nativeHandle == 0 || nativeRecord is null || nativeRecord.Length != 8 ||
                !nativeRecord.AsSpan(4, 4).SequenceEqual(pair.Value.AsSpan(4, 4)))
                throw new InvalidDataException($"Managed C2 {route} active level{level} object {pair.Key} differs from its native-restored payload.");
            ushort actor = (ushort)(Word(pair.Value, 0) & 0xfffe), contents = Word(pair.Value, 2);
            if ((actor != 0 && !managed.Player.Items.ContainsKey(actor)) ||
                (contents != 0 && !managed.Player.Items.ContainsKey(contents)))
                throw new InvalidDataException($"Managed C2 {route} active level{level} object {pair.Key} has an unresolved actor or contents handle.");
            ushort nativeActor = (ushort)(Word(nativeRecord, 0) & 0xfffe), nativeContents = Word(nativeRecord, 2);
            if ((nativeActor != 0 && !nativeRecords.TryGetValue(nativeActor, out _)) ||
                (nativeContents != 0 && !nativeRecords.TryGetValue(nativeContents, out _)))
                throw new InvalidDataException($"Native C2 {route} active level{level} object {pair.Key} has an unresolved actor or contents handle.");
            if ((actor == 0) != (nativeActor == 0) || (contents == 0) != (nativeContents == 0))
                throw new InvalidDataException($"Managed C2 {route} active level{level} object {pair.Key} has different actor or contents occupancy.");
            if (contents != 0)
            {
                string? contentsDifference = InventoryGraphDifference(contents, nativeContents,
                    handle => managed.Player.Items.TryGetValue(handle, out byte[]? record) ? record : null,
                    handle => nativeRecords.TryGetValue(handle, out byte[]? record) ? record : null);
                if (contentsDifference is not null)
                    throw new InvalidDataException($"Managed C2 {route} active level{level} object {pair.Key} contents graph differs: {contentsDifference}.");
            }
            if (actor != 0)
            {
                byte[] managedActor = managed.Player.Items[actor], originalActor = nativeRecords[nativeActor];
                if (managedActor.Length != originalActor.Length || managedActor.Length < 30)
                    throw new InvalidDataException($"Managed C2 {route} active level{level} actor at object {pair.Key} has a different record length.");
                byte[] normalizedManagedActor = managedActor.ToArray(), normalizedNativeActor = originalActor.ToArray();
                ushort managedLoot = Word(managedActor, 8), nativeLoot = Word(originalActor, 8);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedManagedActor.AsSpan(8), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedNativeActor.AsSpan(8), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedManagedActor.AsSpan(28), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedNativeActor.AsSpan(28), 0);
                if (!normalizedManagedActor.AsSpan().SequenceEqual(normalizedNativeActor))
                {
                    int mismatch = Enumerable.Range(0, normalizedManagedActor.Length)
                        .FirstOrDefault(index => normalizedManagedActor[index] != normalizedNativeActor[index], -1);
                    throw new InvalidDataException($"Managed C2 {route} active level{level} actor at object {pair.Key} differs at " +
                        $"+{mismatch:x} after inventory and self handles are normalized.");
                }
                if ((managedLoot == 0) != (nativeLoot == 0))
                    throw new InvalidDataException($"Managed C2 {route} active level{level} actor at object {pair.Key} has different carried-inventory occupancy.");
                if (managedLoot != 0)
                {
                    string? lootDifference = InventoryGraphDifference(managedLoot, nativeLoot,
                        handle => managed.Player.Items.TryGetValue(handle, out byte[]? record) ? record : null,
                        handle => nativeRecords.TryGetValue(handle, out byte[]? record) ? record : null);
                    if (lootDifference is not null)
                        throw new InvalidDataException($"Managed C2 {route} active level{level} actor at object {pair.Key} carried inventory differs: {lootDifference}.");
                }
            }
        }
    }

    static string? InventoryGraphDifference(ushort managedRoot, ushort nativeRoot,
        Func<ushort, byte[]?> managedRecord, Func<ushort, byte[]?> nativeRecord)
    {
        var managedSeen = new HashSet<ushort>();
        var nativeSeen = new HashSet<ushort>();
        return Compare(managedRoot, nativeRoot, "root");

        string? Compare(ushort managedHandle, ushort nativeHandle, string path)
        {
            if (managedHandle == 0 || nativeHandle == 0)
                return managedHandle == nativeHandle ? null : $"{path} null-handle mismatch.";
            if (!managedSeen.Add(managedHandle) || !nativeSeen.Add(nativeHandle))
                return $"{path} repeats an owned inventory handle.";
            byte[]? left = managedRecord(managedHandle), right = nativeRecord(nativeHandle);
            if (left is null || right is null) return $"{path} has an unresolved handle.";
            if (left.Length < 22 || right.Length < 22) return $"{path} record is truncated.";
            bool leftContainer = (left[9] & 0x80) != 0, rightContainer = (right[9] & 0x80) != 0;
            if (leftContainer != rightContainer) return $"{path} container kind differs.";
            int leftCount = leftContainer ? Word(left, 36) : left[10] & 15;
            int rightCount = rightContainer ? Word(right, 36) : right[10] & 15;
            if (leftCount != rightCount) return $"{path} item count differs.";
            int leftSize = leftContainer ? leftCount > 1 ? (leftCount + 8) * 5 : 45 : leftCount > 1 ? leftCount * 10 + 12 : 22;
            int rightSize = rightContainer ? rightCount > 1 ? (rightCount + 8) * 5 : 45 : rightCount > 1 ? rightCount * 10 + 12 : 22;
            if (leftSize != rightSize || left.Length < Math.Min(leftSize, 40) || right.Length < Math.Min(rightSize, 40))
                return $"{path} logical record size differs or is truncated.";
            byte[] normalizedLeft = new byte[leftSize], normalizedRight = new byte[rightSize];
            left.AsSpan(0, Math.Min(left.Length, leftSize)).CopyTo(normalizedLeft);
            right.AsSpan(0, Math.Min(right.Length, rightSize)).CopyTo(normalizedRight);
            ushort leftName = Word(left, 6), rightName = Word(right, 6);
            BinaryPrimitives.WriteUInt16LittleEndian(normalizedLeft.AsSpan(6), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(normalizedRight.AsSpan(6), 0);
            if (leftContainer)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedLeft.AsSpan(10), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedRight.AsSpan(10), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedLeft.AsSpan(38), 0);
                BinaryPrimitives.WriteUInt16LittleEndian(normalizedRight.AsSpan(38), 0);
                for (int slot = 0; slot < leftCount; slot++)
                {
                    int offset = 43 + slot * 5;
                    if (offset + 2 > left.Length || offset + 2 > right.Length)
                        return $"{path} child slot {slot} is truncated.";
                    BinaryPrimitives.WriteUInt16LittleEndian(normalizedLeft.AsSpan(offset), 0);
                    BinaryPrimitives.WriteUInt16LittleEndian(normalizedRight.AsSpan(offset), 0);
                }
            }
            else
            {
                normalizedLeft[10] &= 0x0f;
                normalizedRight[10] &= 0x0f;
            }
            if (!normalizedLeft.AsSpan().SequenceEqual(normalizedRight))
            {
                int offset = Enumerable.Range(0, normalizedLeft.Length)
                    .FirstOrDefault(index => normalizedLeft[index] != normalizedRight[index], -1);
                return $"{path} payload differs at +{offset:x} after handle fields are normalized " +
                    $"({normalizedLeft[offset]:x2}/{normalizedRight[offset]:x2}).";
            }
            if ((leftName == 0) != (rightName == 0)) return $"{path} custom-name presence differs.";
            if (leftName != 0)
            {
                byte[]? leftText = managedRecord(leftName), rightText = nativeRecord(rightName);
                if (leftText is null || rightText is null) return $"{path} custom name is unresolved.";
                int leftEnd = leftText.AsSpan().IndexOf((byte)0), rightEnd = rightText.AsSpan().IndexOf((byte)0);
                if (leftEnd < 0 || rightEnd < 0 || !leftText.AsSpan(0, leftEnd + 1).SequenceEqual(rightText.AsSpan(0, rightEnd + 1)))
                    return $"{path} custom-name bytes differ.";
            }
            if (leftContainer)
            {
                for (int slot = 0; slot < leftCount; slot++)
                {
                    int offset = 43 + slot * 5;
                    string? difference = Compare(Word(left, offset), Word(right, offset), $"{path}/slot{slot}");
                    if (difference is not null) return difference;
                }
            }
            return null;
        }
    }

    static void VerifyEpisodeTwoMultiCacheSave(NeImage episodeOne, NeImage episodeTwo, string evidenceRoot)
    {
        byte[] nativeSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-multicache.bin"));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot, "episode-2-application-save-multicache-oracle.json")));
        JsonElement trace = document.RootElement;
        if (nativeSave.Length != 15704 || Convert.ToHexStringLower(SHA256.HashData(nativeSave)) != "a55647e1ce44ff475abb247ac41039105123c7bdcb85375855404ca6bd45461d" ||
            trace.GetProperty("nativeSave").GetProperty("bytes").GetInt32() != nativeSave.Length ||
            trace.GetProperty("nativeSave").GetProperty("sha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(nativeSave)) ||
            trace.GetProperty("loader").GetProperty("readCalls").GetInt32() != 84 ||
            trace.GetProperty("coldLoad").GetProperty("readCalls").GetInt32() != 84)
            throw new InvalidDataException("Native C2 four-cache save fixture changed.");

        int table = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(28)));
        var offsets = Enumerable.Range(0, 29)
            .Select(level => BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(table + level * 4))).ToArray();
        foreach (JsonElement item in trace.GetProperty("multiCacheInput").EnumerateArray())
        {
            int level = item.GetProperty("level").GetInt32();
            int next = Array.FindIndex(offsets, level + 1, value => value != 0);
            ushort handle = item.GetProperty("handle").GetUInt16();
            if (next < 0 || BinaryPrimitives.ReadUInt16LittleEndian(nativeSave.AsSpan(table + 29 * 4 + level * 36 + 6)) != handle ||
                Convert.ToHexStringLower(SHA256.HashData(nativeSave.AsSpan(checked((int)offsets[level]), checked((int)(offsets[next] - offsets[level]))))) != item.GetProperty("sha256").GetString())
                throw new InvalidDataException($"Native C2 saved cache for level{level} differs from its original payload.");
        }

        RecoveredEpisodeTwoStartWorld loadedWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, nativeSave);
        if (loadedWorld.SavedLevelCaches is null || loadedWorld.SavedLevelCaches.Count != 3)
            throw new InvalidDataException("C2 load did not preserve its three inactive floor caches.");
        foreach (JsonElement item in trace.GetProperty("multiCacheInput").EnumerateArray())
        {
            int level = item.GetProperty("level").GetInt32(); ushort handle = item.GetProperty("handle").GetUInt16();
            int next = Array.FindIndex(offsets, level + 1, value => value != 0);
            byte[] expected = nativeSave.AsSpan(checked((int)offsets[level]), checked((int)(offsets[next] - offsets[level]))).ToArray();
            if (!loadedWorld.SavedLevelCaches.TryGetValue(handle, out byte[]? actual) || !actual.AsSpan().SequenceEqual(expected))
                throw new InvalidDataException($"C2 load did not retain the native level{level} cache bytes.");
        }

        byte[] partOneSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-page15-winner-episode-1.bin"));
        RecoveredEpisodeTwoStartWorld importedWorld = EpisodeTwoPartOneImportRecovery.Create(episodeOne, episodeTwo, partOneSave);
        byte[] sourceData = importedWorld.Player.Data.ToArray();
        int descriptorOffset = table + 29 * 4;
        nativeSave.AsSpan(descriptorOffset, 28 * 36).CopyTo(sourceData.AsSpan(0x3d96));
        nativeSave.AsSpan(descriptorOffset + 28 * 36, 28 * 4).CopyTo(sourceData.AsSpan(0x4f48));
        RecoveredEpisodeTwoStartWorld sourceWorld = importedWorld with
        {
            Player = importedWorld.Player with { Data = sourceData },
            SavedLevelCaches = loadedWorld.SavedLevelCaches
        };
        var session = new EpisodeTwoStartSession(episodeTwo, sourceWorld, showPartOneStory: true);
        _ = session.AdvanceStory();
        byte[] sourceBeforeSave = sourceData.ToArray();
        byte[] managedSave = session.EncodeApplicationSave();
        if (!sourceData.AsSpan().SequenceEqual(sourceBeforeSave))
            throw new InvalidDataException("C2 multi-cache save mutated the imported player data.");
        byte[] comparableNativeSave = nativeSave.ToArray();
        comparableNativeSave.AsSpan(188, 2).Clear();
        comparableNativeSave.AsSpan(1431, 256).Clear();
        comparableNativeSave.AsSpan(1861, 192).Clear();
        int extension = Word(nativeSave, 12) + 56;
        "C2R1"u8.CopyTo(comparableNativeSave.AsSpan(extension));
        sourceBeforeSave.AsSpan(0x4fca, 4).CopyTo(comparableNativeSave.AsSpan(extension + 4));
        if (!managedSave.AsSpan().SequenceEqual(comparableNativeSave))
        {
            int difference = Enumerable.Range(0, Math.Min(managedSave.Length, comparableNativeSave.Length))
                .FirstOrDefault(index => managedSave[index] != comparableNativeSave[index], -1);
            throw new InvalidDataException($"Managed C2 four-cache save differs from native after normalization: lengths {managedSave.Length}/{comparableNativeSave.Length}, first byte {difference} ({(difference < 0 ? "none" : $"{managedSave[difference]:x2}/{comparableNativeSave[difference]:x2}")}).");
        }

        RecoveredEpisodeTwoStartWorld roundTrip = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, managedSave);
        if (roundTrip.SavedLevelCaches is null || roundTrip.SavedLevelCaches.Count != loadedWorld.SavedLevelCaches.Count ||
            loadedWorld.SavedLevelCaches.Any(pair => !roundTrip.SavedLevelCaches.TryGetValue(pair.Key, out byte[]? bytes) || !pair.Value.AsSpan().SequenceEqual(bytes)))
            throw new InvalidDataException("Managed C2 four-cache save/load did not preserve all inactive floor caches.");
        Console.WriteLine("PASS Episode Two native four-cache save/load: original imported state matches writer bytes; levels3,4,5 side caches survive cold load and managed re-save.");
    }

    static void VerifyEpisodeTwoNativeReloadFixture(NeImage episodeOne, NeImage episodeTwo, string evidenceRoot)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot, "episode-2-application-save-page15-oracle.json")));
        JsonElement trace = document.RootElement, loader = trace.GetProperty("loader");
        VerifyStartAreaRebuildTrace(loader, 28, 27, expectLoopReturn: false);
        byte[] nativeSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-page15.bin"));
        byte[] loadedData = Convert.FromHexString(trace.GetProperty("loadedData").GetString()!);
        string loadedDataHash = Convert.ToHexStringLower(SHA256.HashData(loadedData));
        if (loadedData.Length != 0x10000 || loadedDataHash != "bbdd353f3376552c9101ef928be6fb6708cbe0fcb2d4c0ef78ff740d3a9693fb" ||
            loadedDataHash != loader.GetProperty("loadedDataSha256").GetString() ||
            loader.GetProperty("readCalls").GetInt32() != 42 || loader.GetProperty("seekCalls").GetInt32() != 9 ||
            loader.GetProperty("floorObjectRecordsBefore").GetInt32() != 33 || loader.GetProperty("objectRecordsAfterLoad").GetInt32() != 60 ||
            loader.GetProperty("unchangedOriginalObjectRecords").GetInt32() != 33 || Word(loadedData, 0x4ef0) != 0x6052 ||
            Word(loadedData, 0x4a66 + 2) != 0x6062)
            throw new InvalidDataException("Native Episode Two application-save reload fixture changed.");

        (int Offset, int Destination, int Unit, int Count)[] fixedReads = [
            (128, 0x4dee, 128, 1), (256, 0x41a0, 1, 80), (336, 0x4a1e, 2, 32), (400, 0x90, 6, 1),
            (406, 0x4e76, 6, 4), (430, 0x558, 12, 40), (910, 0x73a, 2, 10), (930, 0x4294, 1, 80),
        ];
        JsonElement[] reads = loader.GetProperty("readRanges").EnumerateArray().ToArray();
        JsonElement[] seeks = loader.GetProperty("seekTrace").EnumerateArray().ToArray();
        if (reads.Length != 42 || seeks.Length != 9) throw new InvalidDataException("Native Episode Two save read/seek trace changed.");
        for (int i = 0; i < fixedReads.Length; i++)
        {
            JsonElement read = reads[i];
            var expected = fixedReads[i];
            if (read.GetProperty("offset").GetInt32() != expected.Offset || read.GetProperty("destination").GetInt32() != expected.Destination ||
                read.GetProperty("unit").GetInt32() != expected.Unit || read.GetProperty("count").GetInt32() != expected.Count)
                throw new InvalidDataException($"Native Episode Two fixed save read {i} changed.");
        }
        foreach (JsonElement read in reads)
        {
            int offset = read.GetProperty("offset").GetInt32(), destination = read.GetProperty("destination").GetInt32();
            long length = (long)read.GetProperty("unit").GetInt32() * read.GetProperty("count").GetInt32();
            if (length <= 0 || offset < 0 || offset > nativeSave.Length - length || destination < 0 || destination > 0x10000 - length)
                throw new InvalidDataException("Native Episode Two save read range is outside its stream or segment.");
            if (offset < 1687 && offset + length > 1431)
                throw new InvalidDataException("Native Episode Two loader began reading its 256-byte skipped window block.");
        }
        JsonElement layoutRead = reads[28];
        if (layoutRead.GetProperty("offset").GetInt32() != 1855 || layoutRead.GetProperty("destination").GetInt32() != 62522 ||
            layoutRead.GetProperty("unit").GetInt32() != 198 || layoutRead.GetProperty("count").GetInt32() != 1 ||
            Word(nativeSave, 1855) != 0 || Word(nativeSave, 1857) != Word(loadedData, 0x422e) ||
            Word(nativeSave, 1859) != Word(loadedData, 0x4230))
            throw new InvalidDataException("Native Episode Two zero-window descriptor header changed.");
        foreach (JsonElement seek in seeks)
            if (seek.GetProperty("offset").GetInt32() < 0 || seek.GetProperty("offset").GetInt32() > nativeSave.Length ||
                seek.GetProperty("mode").GetInt32() is < 0 or > 2)
                throw new InvalidDataException("Native Episode Two save seek is outside its stream.");

        int listsOffset = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(32)));
        if (listsOffset != nativeSave.Length - 4 || reads[40].GetProperty("offset").GetInt32() != listsOffset ||
            reads[40].GetProperty("destination").GetInt32() != 0x40c || reads[40].GetProperty("unit").GetInt32() != 2 ||
            reads[41].GetProperty("offset").GetInt32() != listsOffset + 2 || reads[41].GetProperty("destination").GetInt32() != 0x40e ||
            reads[41].GetProperty("unit").GetInt32() != 2 || Word(nativeSave, listsOffset) != 0 || Word(nativeSave, listsOffset + 2) != 0 ||
            Word(loadedData, 0x40c) != 0 || Word(loadedData, 0x40e) != 0)
            throw new InvalidDataException("Native C2 cache restore did not converge on the common empty list block.");

        byte[] importedSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "application-save-page15-winner-episode-1.bin"));
        RecoveredEpisodeTwoStartWorld importedWorld = EpisodeTwoPartOneImportRecovery.Create(episodeOne, episodeTwo, importedSave);
        var customIconWorld = EpisodeTwoPartOneImportRecovery.Create(episodeOne, episodeTwo, importedSave);
        var customIconSession = new EpisodeTwoStartSession(episodeTwo, customIconWorld, showPartOneStory: true);
        _ = customIconSession.AdvanceStory();
        customIconSession.World.Player.Data[0x4e29] = 1;
        try { _ = customIconSession.EncodeApplicationSave(); throw new InvalidDataException("An unrecovered custom-icon C2 save was emitted."); }
        catch (NotSupportedException ex) when (ex.Message == "Episode Two custom player-icon saves are not recovered.") { }
        byte[] listData = importedWorld.Player.Data.ToArray();
        int listBytes = EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(listData, new ItemStore(importedWorld, episodeTwo), nativeSave.AsSpan(listsOffset));
        if (listBytes != 4 || Word(listData, 0x40c) != Word(loadedData, 0x40c) || Word(listData, 0x40e) != Word(loadedData, 0x40e))
            throw new InvalidDataException("Managed common list reader differs from the native C2 empty-list load.");
        JsonElement[] floorObjectsBefore = loader.GetProperty("floorObjectsBefore").EnumerateArray().ToArray();
        if (floorObjectsBefore.Length != importedWorld.MapObjects.Count)
            throw new InvalidDataException("Native Episode Two pre-load floor-object table changed.");
        foreach (JsonElement item in floorObjectsBefore)
        {
            byte index = item.GetProperty("index").GetByte();
            if (!importedWorld.MapObjects.TryGetValue(index, out byte[]? expected) ||
                !expected.AsSpan().SequenceEqual(Convert.FromHexString(item.GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Native Episode Two pre-load floor-object record {index} differs from its managed import state.");
        }
        byte[] managedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(importedWorld);
        int cacheTable = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(28)));
        int cacheStart = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(cacheTable)));
        int cacheEnd = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(nativeSave.AsSpan(cacheTable + 28 * 4)));
        if (cacheStart < 0 || cacheEnd < cacheStart || cacheEnd > nativeSave.Length ||
            managedCache.Length != cacheEnd - cacheStart || !managedCache.AsSpan().SequenceEqual(nativeSave.AsSpan(cacheStart, cacheEnd - cacheStart)))
            throw new InvalidDataException("Native C2 application save cache differs from the imported C2 level-zero cache.");
        byte[] nativeCache = nativeSave.AsSpan(cacheStart, cacheEnd - cacheStart).ToArray();
        var cacheStore = new ItemStore(importedWorld, episodeTwo);
        RestoredLevel restoredCache = LevelStorage.DecodeUnoccupied(nativeCache, cacheStore.Allocate, out int cacheBytes);
        if (cacheBytes != nativeCache.Length || restoredCache.SavedClock != BinaryPrimitives.ReadUInt32LittleEndian(importedWorld.Player.Data.AsSpan(0x3d0a)) ||
            !restoredCache.LocalState.AsSpan().SequenceEqual(importedWorld.Player.Data.AsSpan(0x4ee6, 10)) ||
            !restoredCache.Map.AsSpan().SequenceEqual(importedWorld.Player.Data.AsSpan(0x0cf2, 0x3000)) ||
            restoredCache.Objects.Count != importedWorld.MapObjects.Count)
            throw new InvalidDataException("Native C2 application-save cache did not decode to its imported level-zero state.");
        if (!restoredCache.Map.AsSpan().SequenceEqual(EpisodeTwoStartAreaRecovery.Read(episodeTwo, 0).Map))
            throw new InvalidDataException("Captured C2 cache map differs from the native fixed-area constructor before reload rebinding.");
        foreach (var (index, expected) in importedWorld.MapObjects)
            if (!restoredCache.Objects.TryGetValue(index, out byte[]? actual) || !expected.AsSpan().SequenceEqual(actual) ||
                !cacheStore.Record(restoredCache.ObjectHandles[index]).AsSpan().SequenceEqual(expected))
                throw new InvalidDataException($"Native C2 application-save cache object {index} differs from its imported record.");

        var saveSession = new EpisodeTwoStartSession(episodeTwo, importedWorld, showPartOneStory: true);
        _ = saveSession.AdvanceStory();
        byte[] beforeSave = saveSession.World.Player.Data.ToArray();
        byte[] managedSave = saveSession.EncodeApplicationSave();
        if (!beforeSave.AsSpan().SequenceEqual(saveSession.World.Player.Data))
            throw new InvalidDataException("Episode Two save writing mutated the live player data.");
        byte[] comparableNativeSave = nativeSave.ToArray();
        if (BinaryPrimitives.ReadUInt16LittleEndian(comparableNativeSave.AsSpan(188)) != 0x1234)
            throw new InvalidDataException("The native Episode Two save fixture no longer contains the bounded LOADICON handle at DS:4e2a.");
        comparableNativeSave.AsSpan(188, 2).Clear();
        comparableNativeSave.AsSpan(1431, 256).Clear();
        comparableNativeSave.AsSpan(1861, 192).Clear();
        int extension = Word(nativeSave, 12) + 56;
        "C2R1"u8.CopyTo(comparableNativeSave.AsSpan(extension));
        beforeSave.AsSpan(0x4fca, 4).CopyTo(comparableNativeSave.AsSpan(extension + 4));
        if (!managedSave.AsSpan().SequenceEqual(comparableNativeSave))
        {
            if (managedSave.Length != comparableNativeSave.Length)
                throw new InvalidDataException($"Managed Episode Two save length differs from the native writer ({managedSave.Length} vs {comparableNativeSave.Length}).");
            int difference = Enumerable.Range(0, Math.Min(managedSave.Length, nativeSave.Length))
                .FirstOrDefault(index => managedSave[index] != comparableNativeSave[index], -1);
            if (difference >= 0)
                throw new InvalidDataException($"Managed Episode Two save differs from the native writer at {difference} ({managedSave[difference]:x2} vs {comparableNativeSave[difference]:x2}).");
        }
        var movedSaveSession = new EpisodeTwoStartSession(episodeTwo, importedWorld, showPartOneStory: true);
        _ = movedSaveSession.AdvanceStory();
        EpisodeTwoMoveResult savedMove = movedSaveSession.Move(1);
        if (!savedMove.Moved) throw new InvalidDataException("The captured Episode Two north move could not prepare the save round-trip state.");
        var coldSaveReload = EpisodeTwoApplicationSaveRecovery.CreateCold(episodeTwo, movedSaveSession.EncodeApplicationSave());
        var coldSaveSession = new EpisodeTwoStartSession(episodeTwo, coldSaveReload, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, coldStartConnector: true);
        EpisodeTwoSessionSnapshot savedState = movedSaveSession.Snapshot(), loadedState = coldSaveSession.Snapshot();
        byte[] EncodeInventory(RecoveredEpisodeTwoStartWorld source) => InventoryStorage.Encode(Word(source.Player.Data, 0x4ef0),
            handle => source.Player.Items.TryGetValue(handle, out byte[]? record) ? record : throw new InvalidDataException("Missing round-trip inventory record."));
        if (savedState.X != loadedState.X || savedState.Y != loadedState.Y ||
            savedState.Health != loadedState.Health || savedState.MaximumHealth != loadedState.MaximumHealth ||
            savedState.Mana != loadedState.Mana || savedState.MaximumMana != loadedState.MaximumMana ||
            savedState.Clock != loadedState.Clock || !savedState.Attributes.AsSpan().SequenceEqual(loadedState.Attributes) ||
            !EncodeInventory(movedSaveSession.World).AsSpan().SequenceEqual(EncodeInventory(coldSaveReload)))
            throw new InvalidDataException("Episode Two save writing did not preserve the moved character's position, stats, clock, attributes or item records through cold reload.");

        RecoveredEpisodeTwoStartWorld managedReload = EpisodeTwoApplicationSaveRecovery.Create(episodeTwo, nativeSave);
        if (managedReload.Player.Data.Length != loadedData.Length ||
            !managedReload.Player.Data.AsSpan(0x0cf2, 0x3000).SequenceEqual(loadedData.AsSpan(0x0cf2, 0x3000)) ||
            managedReload.MapObjects.Count != 60 || managedReload.ObjectHandles.Count != 60 ||
            managedReload.ObjectHandles.Any(pair => Word(managedReload.Player.Data, 0x4a66 + pair.Key * 2) != pair.Value ||
                !managedReload.Player.Items.TryGetValue(pair.Value, out byte[]? record) || !managedReload.MapObjects[pair.Key].AsSpan().SequenceEqual(record)) ||
            Word(managedReload.Player.Data, 0x4ef0) != managedReload.Player.PlayerHandle ||
            managedReload.Player.Items.Keys.Any(handle => handle == 0))
            throw new InvalidDataException("Managed Episode Two application-save recovery differs from its native level-zero re-entry map, object table or player heap.");
        // Replay native placement separately from the managed position-preserving extension.
        byte[] nativeLayout = managedSave.ToArray();
        nativeSave.AsSpan(extension, 8).CopyTo(nativeLayout.AsSpan(extension));
        RecoveredEpisodeTwoStartWorld encodedReload = EpisodeTwoApplicationSaveRecovery.Create(episodeTwo, nativeLayout);
        byte[] expectedReloadData = managedReload.Player.Data.ToArray();
        expectedReloadData.AsSpan(0x4e2a, 2).Clear();
        if (!encodedReload.Player.Data.AsSpan().SequenceEqual(expectedReloadData) ||
            encodedReload.MapObjects.Count != managedReload.MapObjects.Count ||
            encodedReload.MapObjects.Any(pair => !managedReload.MapObjects.TryGetValue(pair.Key, out byte[]? record) ||
                !pair.Value.AsSpan().SequenceEqual(record)))
            throw new InvalidDataException("Managed Episode Two save does not reload to the native imported level-zero state.");
        foreach (JsonElement item in trace.GetProperty("loadedObjects").EnumerateArray())
        {
            byte index = item.GetProperty("index").GetByte(); byte[] nativeRecord = Convert.FromHexString(item.GetProperty("record").GetString()!);
            if (!managedReload.MapObjects.TryGetValue(index, out byte[]? managedRecord) || !managedRecord.AsSpan().SequenceEqual(nativeRecord))
                throw new InvalidDataException($"Managed Episode Two re-entry object {index} differs from the native allocation.");
        }
        var loadedSession = new EpisodeTwoStartSession(episodeTwo, managedReload, importedPartOne: true, showPartOneStory: false);
        EpisodeTwoSessionSnapshot snapshot = loadedSession.Snapshot();
        if (snapshot.Level != Word(loadedData, 0x0096) || snapshot.X != loadedData[0x4e23] || snapshot.Y != loadedData[0x4e22] ||
            snapshot.Health != unchecked((short)Word(loadedData, 0x4e02)) || snapshot.MaximumHealth != unchecked((short)Word(loadedData, 0x4e04)) ||
            snapshot.Mana != unchecked((short)Word(loadedData, 0x4e06)) || snapshot.MaximumMana != unchecked((short)Word(loadedData, 0x4e08)) ||
            snapshot.Clock != BinaryPrimitives.ReadUInt32LittleEndian(loadedData.AsSpan(0x3d0a)) ||
            snapshot.Width != Word(loadedData, 0x038a) || snapshot.Height != Word(loadedData, 0x0388) || snapshot.Story is not null ||
            !snapshot.Attributes.AsSpan().SequenceEqual(loadedData.AsSpan(0x4dee, 8)) ||
            !snapshot.Map.AsSpan().SequenceEqual(loadedData.AsSpan(0x0cf2, 0x3000)) || snapshot.Objects.Length != 60)
            throw new InvalidDataException("Episode Two application-save session snapshot differs from the native reloaded player and world.");
        RecoveredSceneGraphics loadedScene = loadedSession.Scene();
        if (loadedScene.Scene.Width != 48 || loadedScene.Scene.Height != 48 || loadedScene.Operations.Count != 1340 ||
            loadedScene.Assets.Count == 0 || !loadedScene.Scene.Limitations.Any(item => item.Contains("application-save-reload", StringComparison.Ordinal)))
            throw new InvalidDataException("Episode Two reloaded level-zero scene differs from its captured native painter fixture.");
        using (var movementFile = File.OpenRead(Path.Combine(evidenceRoot, "episode-2-application-save-movement-oracle.json.gz")))
        using (var movementGzip = new GZipStream(movementFile, CompressionMode.Decompress))
        using (JsonDocument movementDocument = JsonDocument.Parse(movementGzip))
        {
            JsonElement movement = movementDocument.RootElement;
            EpisodeTwoMoveResult moved = loadedSession.Move(movement.GetProperty("action").GetUInt16());
            if (movement.GetProperty("sourceSha256").GetString() != episodeTwo.Sha256 ||
                movement.GetProperty("loadedDataSha256").GetString() != loadedDataHash ||
                movement.GetProperty("nativeReturn").GetInt32() != 1 || movement.GetProperty("resultSha256").GetString() != "73563cf3e29668d672d15e0b0fab82ef4a720f11a969e91d35c4bfc581090e48" ||
                movement.GetProperty("instructionSha256").GetString() != "5d9765011db63f4293f2c03a923a4b048b1f2c72ce30a21561a9f7e64b2879ac" ||
                !moved.Moved || moved.State.X != 28 || moved.State.Y != 22 ||
                moved.State.Clock != BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(movement.GetProperty("state").GetProperty("clock").GetString()!)) ||
                !moved.State.Map.AsSpan().SequenceEqual(Convert.FromHexString(movement.GetProperty("map").GetString()!)))
                throw new InvalidDataException("Episode Two post-load floor movement differs from the original native dispatcher.");
            foreach (JsonProperty range in movement.GetProperty("stateRanges").EnumerateObject())
            {
                if (range.Name == "objectHandles") continue;
                int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
                if (!managedReload.Player.Data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(movement.GetProperty("state").GetProperty(range.Name).GetString()!)))
                    throw new InvalidDataException($"Episode Two post-load movement field {range.Name} differs from native execution.");
            }
            foreach (JsonProperty range in movement.GetProperty("calendarRanges").EnumerateObject())
            {
                int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
                if (!managedReload.Player.Data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(movement.GetProperty("calendarEffects").GetProperty(range.Name).GetString()!)))
                    throw new InvalidDataException($"Episode Two post-load calendar field {range.Name} differs from native execution.");
            }
            RecoveredSceneGraphics movedScene = loadedSession.Scene();
            if (movedScene.Operations.Count != 1340 || movedScene.Scene.Start != new MapPosition(28, 22))
                throw new InvalidDataException("Episode Two post-load scene did not follow the native player position after movement.");
        }
        bool truncatedC2Rejected = false;
        try { EpisodeTwoApplicationSaveRecovery.Create(episodeTwo, nativeSave.AsSpan(0, nativeSave.Length - 1)); }
        catch (InvalidDataException) { truncatedC2Rejected = true; }
        if (!truncatedC2Rejected) throw new InvalidDataException("Episode Two application-save recovery accepted a truncated collection footer.");

        JsonElement map = loader.GetProperty("map");
        byte[] loadedMap = loadedData.AsSpan(0x0cf2, 0x3000).ToArray();
        if (map.GetProperty("changedBytes").GetInt32() != 33 ||
            Convert.ToHexStringLower(SHA256.HashData(loadedMap)) != map.GetProperty("afterSha256").GetString())
            throw new InvalidDataException("Native Episode Two application-save map fixture changed.");
        foreach (JsonElement change in map.GetProperty("changes").EnumerateArray())
            if (loadedData[change[0].GetInt32()] != change[2].GetByte())
                throw new InvalidDataException("Native Episode Two application-save map changes disagree with the loaded data segment.");
        var mapWriteSites = new Dictionary<(int SegmentIndex, int Instruction, string Bytes), int>();
        foreach (JsonElement write in map.GetProperty("instructionWrites").EnumerateArray())
        {
            var site = (write.GetProperty("segmentIndex").GetInt32(), write.GetProperty("instruction").GetInt32(),
                write.GetProperty("instructionBytes").GetString()!);
            mapWriteSites[site] = mapWriteSites.GetValueOrDefault(site) + 1;
        }
        if (map.GetProperty("instructionWrites").GetArrayLength() != 33 ||
            mapWriteSites.Count != 4 ||
            mapWriteSites.GetValueOrDefault((21, 0x25, "3e8805473ec60506")) != 1 ||
            mapWriteSites.GetValueOrDefault((21, 0x29, "3ec6050683c70246")) != 4 ||
            mapWriteSites.GetValueOrDefault((21, 0x7a, "884702b80800508b")) != 27 ||
            mapWriteSites.GetValueOrDefault((2, 0xcb8, "f3a491e3180bf675")) != 1)
            throw new InvalidDataException("Native Episode Two map write instruction sites changed.");

        var allocations = new Dictionary<ushort, byte[]>();
        foreach (JsonElement allocation in trace.GetProperty("loadedAllocations").EnumerateArray())
        {
            byte[] record = Convert.FromHexString(allocation.GetProperty("record").GetString()!);
            int pointer = allocation.GetProperty("pointer").GetInt32(), length = allocation.GetProperty("length").GetInt32();
            if (length != record.Length || pointer < 0 || pointer > loadedData.Length - length ||
                !loadedData.AsSpan(pointer, length).SequenceEqual(record) ||
                !allocations.TryAdd(allocation.GetProperty("handle").GetUInt16(), record))
                throw new InvalidDataException("Native Episode Two application-save allocation disagrees with the loaded data or repeats a heap handle.");
        }
        JsonElement[] objects = trace.GetProperty("loadedObjects").EnumerateArray().ToArray();
        if (allocations.Count != 110 || objects.Length != 60)
            throw new InvalidDataException("Native Episode Two application-save allocation fixture changed.");
        var loadedObjectsByIndex = objects.ToDictionary(item => item.GetProperty("index").GetInt32());
        foreach (JsonElement item in floorObjectsBefore)
        {
            int index = item.GetProperty("index").GetInt32();
            if (!loadedObjectsByIndex.TryGetValue(index, out JsonElement loadedObject) ||
                !Convert.FromHexString(item.GetProperty("record").GetString()!).AsSpan()
                    .SequenceEqual(Convert.FromHexString(loadedObject.GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Native Episode Two floor-object record {index} changed during application-save load.");
        }
        using JsonDocument startArea = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidenceRoot, "episode-2-start-area-oracle.json")));
        JsonElement[] startObjects = startArea.RootElement.GetProperty("objects").EnumerateArray().ToArray();
        for (int index = 1; index <= 27; index++)
        {
            JsonElement sourceObject = startObjects[index - 1];
            byte[] sourceRecord = Convert.FromHexString(sourceObject.GetProperty("state").GetString()!);
            if (!loadedObjectsByIndex.TryGetValue(index, out JsonElement originalObject) ||
                !sourceRecord.AsSpan().SequenceEqual(Convert.FromHexString(originalObject.GetProperty("record").GetString()!)) ||
                !loadedObjectsByIndex.TryGetValue(index + 33, out JsonElement rebuiltObject) ||
                !sourceRecord.AsSpan().SequenceEqual(Convert.FromHexString(rebuiltObject.GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Native Episode Two map rebuild object {index} was not copied to record {index + 33}.");
            int mapOffset = 0x0cf2 + ((sourceObject.GetProperty("y").GetInt32() * 64 + sourceObject.GetProperty("x").GetInt32()) * 3) + 2;
            if (loadedData[mapOffset] != index + 33)
                throw new InvalidDataException($"Native Episode Two map rebuild did not bind start object {index} to record {index + 33}.");
        }
        for (int i = 0; i < objects.Length; i++)
        {
            JsonElement item = objects[i];
            int index = i + 1;
            ushort handle = Word(loadedData, 0x4a66 + index * 2);
            if (item.GetProperty("index").GetInt32() != index || handle == 0 ||
                item.GetProperty("handle").GetUInt16() != handle ||
                !allocations.TryGetValue(handle, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(Convert.FromHexString(item.GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Native Episode Two application-save object {index} does not match its loaded allocation.");
        }
        VerifyEpisodeTwoColdReloadFixture(episodeTwo, trace, evidenceRoot);
    }

    static void VerifyEpisodeTwoColdReloadFixture(NeImage image, JsonElement trace, string evidenceRoot)
    {
        JsonElement cold = trace.GetProperty("coldLoad");
        VerifyStartAreaRebuildTrace(cold, 33, 33, expectLoopReturn: true);
        byte[] initial = image.Relocated(image.Segments[27]);
        byte[] baseline = new byte[0x10000];
        initial.CopyTo(baseline, 0);
        byte[] data = Convert.FromHexString(cold.GetProperty("loadedData").GetString()!);
        string dataHash = Convert.ToHexStringLower(SHA256.HashData(data));
        if (initial.Length != 0x4fd6 || Convert.ToHexStringLower(SHA256.HashData(initial)) != "7656bb5d1a032df8e7bdc5d7f0a7ff6277ef7ac969a0a88c86d0c80e53db9570" ||
            cold.GetProperty("baselineDataSha256").GetString() != "7656bb5d1a032df8e7bdc5d7f0a7ff6277ef7ac969a0a88c86d0c80e53db9570" ||
            data.Length != 0x10000 || dataHash != "984eff7520071c30e525340775d84a25499207a5edc672ac6510d1302a3a7f67" ||
            dataHash != cold.GetProperty("loadedDataSha256").GetString() || cold.GetProperty("readCalls").GetInt32() != 42 ||
            cold.GetProperty("seekCalls").GetInt32() != 9 || cold.GetProperty("bytesConsumed").GetInt32() != 5319 ||
            cold.GetProperty("objectRecordsAfterLoad").GetInt32() != 66 || cold.GetProperty("statusCalls").GetArrayLength() != 0)
            throw new InvalidDataException("Native Episode Two initial-data application-save reload fixture changed.");

        JsonElement rngCalls = cold.GetProperty("generationRandomCalls");
        JsonElement rngWrites = cold.GetProperty("generationRngWrites");
        (int Offset, string State)[] expectedRngCalls = [(0x741, "00000000"), (0x74b, "01000000")];
        if (cold.GetProperty("generationRng").GetString() != "ce0d0100" || rngCalls.GetArrayLength() != expectedRngCalls.Length ||
            rngCalls.EnumerateArray().Where((call, i) => call.GetProperty("callerSegmentIndex").GetInt32() != 8 ||
                call.GetProperty("callerOffset").GetInt32() != expectedRngCalls[i].Offset ||
                call.GetProperty("bound").GetInt32() != 48 || call.GetProperty("state").GetString() != expectedRngCalls[i].State).Any() ||
            rngWrites.GetArrayLength() != 4)
            throw new InvalidDataException("Native Episode Two cold-load position-search RNG trace changed.");
        (int Offset, int DataOffset, string Before, string After)[] expectedRngWrites =
        [
            (0x349, 0x4fca, "0000", "0100"), (0x34c, 0x4fcc, "0000", "0000"),
            (0x349, 0x4fca, "0100", "ce0d"), (0x34c, 0x4fcc, "0000", "0100"),
        ];
        if (rngWrites.EnumerateArray().Where((write, i) => write.GetProperty("segmentIndex").GetInt32() != 8 ||
                write.GetProperty("offset").GetInt32() != expectedRngWrites[i].Offset ||
                write.GetProperty("addressOffset").GetInt32() != expectedRngWrites[i].DataOffset ||
                write.GetProperty("before").GetString() != expectedRngWrites[i].Before ||
                write.GetProperty("after").GetString() != expectedRngWrites[i].After).Any())
            throw new InvalidDataException("Native Episode Two cold-load RNG state writes changed.");

        JsonElement map = cold.GetProperty("map");
        byte[] mapBytes = data.AsSpan(0x0cf2, 0x3000).ToArray();
        JsonElement[] changes = map.GetProperty("changes").EnumerateArray().ToArray();
        JsonElement[] writes = map.GetProperty("instructionWrites").EnumerateArray().ToArray();
        if (map.GetProperty("changedBytes").GetInt32() != 5409 || changes.Length != 5409 || writes.Length != 5409 ||
            Convert.ToHexStringLower(SHA256.HashData(baseline.AsSpan(0x0cf2, 0x3000))) != map.GetProperty("beforeSha256").GetString() ||
            Convert.ToHexStringLower(SHA256.HashData(mapBytes)) != "e1ab12123e614abee4e4959755e692b40c12d6c93b4c2b19db4900582216487d" ||
            Convert.ToHexStringLower(SHA256.HashData(mapBytes)) != map.GetProperty("afterSha256").GetString())
            throw new InvalidDataException("Native Episode Two initial-data map rebuild fixture changed.");
        foreach (JsonElement change in changes)
        {
            int offset = change[0].GetInt32(); byte before = change[1].GetByte(), after = change[2].GetByte();
            if (baseline[offset] != before || data[offset] != after)
                throw new InvalidDataException("Native Episode Two initial-data map changes disagree with the captured segment.");
        }
        var sites = new Dictionary<(int SegmentIndex, int Instruction, string Bytes), int>();
        foreach (JsonElement write in writes)
        {
            var site = (write.GetProperty("segmentIndex").GetInt32(), write.GetProperty("instruction").GetInt32(),
                write.GetProperty("instructionBytes").GetString()!);
            sites[site] = sites.GetValueOrDefault(site) + 1;
        }
        if (sites.Count != 3 || sites.GetValueOrDefault((19, 0x20fa, "8844fdebee908b56")) != 5343 ||
            sites.GetValueOrDefault((2, 0xcb4, "f3a513c9f3a491e3")) != 33 ||
            sites.GetValueOrDefault((21, 0x7a, "884702b80800508b")) != 33)
            throw new InvalidDataException("Native Episode Two initial-data map write instruction sites changed.");

        var allocations = new Dictionary<ushort, byte[]>();
        foreach (JsonElement allocation in cold.GetProperty("loadedAllocations").EnumerateArray())
        {
            ushort handle = allocation.GetProperty("handle").GetUInt16();
            int pointer = allocation.GetProperty("pointer").GetInt32(), length = allocation.GetProperty("length").GetInt32();
            byte[] record = Convert.FromHexString(allocation.GetProperty("record").GetString()!);
            if (length != record.Length || pointer < 0 || pointer > data.Length - length ||
                !data.AsSpan(pointer, length).SequenceEqual(record) || !allocations.TryAdd(handle, record))
                throw new InvalidDataException("Native Episode Two initial-data allocation disagrees with the loaded segment.");
        }
        JsonElement[] objects = cold.GetProperty("loadedObjects").EnumerateArray().ToArray();
        if (allocations.Count != 74 || objects.Length != 66)
            throw new InvalidDataException("Native Episode Two initial-data allocation or object count changed.");
        for (int i = 0; i < objects.Length; i++)
        {
            JsonElement item = objects[i]; int index = i + 1;
            ushort handle = Word(data, 0x4a66 + index * 2);
            if (item.GetProperty("index").GetInt32() != index || handle == 0 ||
                item.GetProperty("handle").GetUInt16() != handle || !allocations.TryGetValue(handle, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(Convert.FromHexString(item.GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Native Episode Two initial-data object {index} does not match its loaded allocation.");
        }
        var mapIndexes = Enumerable.Range(0, 4096).Select(cell => mapBytes[cell * 3 + 2]).Where(index => index != 0).Distinct().Order().ToArray();
        if (!mapIndexes.AsSpan().SequenceEqual(Enumerable.Range(34, 33).Select(index => (byte)index).ToArray()))
            throw new InvalidDataException("Native Episode Two initial-data map does not reference records34–66.");

        byte[] save = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-page15.bin"));
        RecoveredEpisodeTwoStartWorld managed = EpisodeTwoApplicationSaveRecovery.CreateCold(image, save);
        if (!managed.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(mapBytes) ||
            !managed.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(data.AsSpan(0x4FCA, 4)) ||
            managed.Player.Data[0x4E22] != data[0x4E22] || managed.Player.Data[0x4E23] != data[0x4E23] ||
            managed.MapObjects.Count != 66 || managed.ObjectHandles.Count != 66)
            throw new InvalidDataException("Managed cold Episode Two save recovery differs from the native map, start position, RNG state or object-table shape.");
        foreach (JsonElement item in objects)
        {
            byte index = item.GetProperty("index").GetByte();
            byte[] expected = Convert.FromHexString(item.GetProperty("record").GetString()!);
            if (!managed.MapObjects.TryGetValue(index, out byte[]? record) || !record.AsSpan().SequenceEqual(expected) ||
                !managed.Player.Items.TryGetValue(managed.ObjectHandles[index], out byte[]? allocation) ||
                !allocation.AsSpan().SequenceEqual(expected) || Word(managed.Player.Data, 0x4A66 + index * 2) != managed.ObjectHandles[index])
                throw new InvalidDataException($"Managed cold Episode Two object {index} differs from the native cache or rebuilt allocation.");
        }
        var coldSession = new EpisodeTwoStartSession(image, managed, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, coldStartConnector: true);
        RecoveredSceneGraphics coldScene = coldSession.Scene();
        if (coldScene.Scene.Width != 48 || coldScene.Scene.Height != 48 || coldScene.Operations.Count != 1341 ||
            coldScene.Scene.Start != new MapPosition(data[0x4E23], data[0x4E22]))
            throw new InvalidDataException($"Managed cold Episode Two scene differs from its native painter frame ({coldScene.Scene.Width}x{coldScene.Scene.Height}/{coldScene.Operations.Count} at {coldScene.Scene.Start}, data={managed.Player.Data[0x4E23]},{managed.Player.Data[0x4E22]}).");
        using var movementStream = new GZipStream(File.OpenRead(Path.Combine(evidenceRoot, "episode-2-application-save-movement-oracle.json.gz")), CompressionMode.Decompress);
        using JsonDocument movementDocument = JsonDocument.Parse(movementStream);
        JsonElement movement = movementDocument.RootElement.GetProperty("coldStart");
        byte[] nativeTransitionMap = Convert.FromHexString(movement.GetProperty("map").GetString()!);
        if (movement.GetProperty("sourceSha256").GetString() != trace.GetProperty("episodeTwoExecutableSha256").GetString() ||
            movement.GetProperty("loadedDataSha256").GetString() != cold.GetProperty("loadedDataSha256").GetString() ||
            movement.GetProperty("resultSha256").GetString() != "3cf14443722eb03218af639944bf38250d0b9e701b810d0b8160d97a08b45d19" ||
            movement.GetProperty("alternateConnectorRoutesSha256").GetString() != "c234cabb6a877d131d02e362b64d74d3710eaadadba34615d1fd18d94c78992e" ||
            movement.GetProperty("generationRng").GetString() != "ce0d0100" ||
            movement.GetProperty("generationRandomCalls").GetArrayLength() != 0 ||
            movement.GetProperty("generationRngWrites").GetArrayLength() != 0 ||
            movement.GetProperty("nativeReturn").GetInt32() != 1 || movement.GetProperty("state").GetProperty("level").GetString() != "0100" ||
            movement.GetProperty("state").GetProperty("focusAndHistory").GetString() != "27330014" ||
            Convert.ToHexStringLower(SHA256.HashData(nativeTransitionMap)) != movement.GetProperty("mapSha256").GetString() ||
            movement.GetProperty("globalBlocks").GetArrayLength() != 1 || movement.GetProperty("globalBlocks")[0].GetProperty("length").GetInt32() != 2290)
            throw new InvalidDataException("Native cold Episode Two connector movement fixture changed.");
        byte[] nativeCache = Convert.FromHexString(movement.GetProperty("globalBlocks")[0].GetProperty("bytes").GetString()!);
        byte[] managedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(managed);
        if (!managedCache.AsSpan().SequenceEqual(nativeCache))
        {
            int mismatch = Enumerable.Range(0, Math.Min(managedCache.Length, nativeCache.Length)).FirstOrDefault(i => managedCache[i] != nativeCache[i], -1);
            throw new InvalidDataException($"Cold Episode Two level-zero cache differs from native GlobalAlloc contents ({managedCache.Length}/{nativeCache.Length}, mismatch {mismatch}).");
        }
        JsonElement southFloorPath = movement.GetProperty("southFloorPath");
        if (southFloorPath.GetProperty("steps").GetArrayLength() != 16 ||
            southFloorPath.GetProperty("resultSha256").GetString() != "2dc4c296c65a16d9db8e4bca95ded0e054f7405faf6304f5e6cad048dc34afe9")
            throw new InvalidDataException("Native cold Episode Two south-floor movement fixture changed.");
        var floorWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, save);
        var floorSession = new EpisodeTwoStartSession(image, floorWorld, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, coldStartConnector: true);
        foreach (JsonElement expectedStep in southFloorPath.GetProperty("steps").EnumerateArray())
        {
            EpisodeTwoMoveResult step = floorSession.Move(expectedStep.GetProperty("action").GetUInt16());
            CompareColdWalkedConnectorState(floorSession.World.Player.Data, step, expectedStep, movement);
        }
        byte[] floorData = floorSession.World.Player.Data.ToArray();
        try
        {
            _ = floorSession.Move(4);
            throw new InvalidDataException("Uncaptured cold Episode Two floor movement was accepted.");
        }
        catch (NotSupportedException ex) when (ex.Message == "Cold-start Episode Two supports only captured floor and level-one stair routes.") { }
        if (!floorSession.World.Player.Data.AsSpan().SequenceEqual(floorData))
            throw new InvalidDataException("Refused cold Episode Two floor movement changed player data.");
        var floorAllocations = floorSession.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement[] floorExpectedAllocations = southFloorPath.GetProperty("allocations").EnumerateArray().ToArray();
        if (floorAllocations.Length != floorExpectedAllocations.Length || floorAllocations.Where((item, i) =>
                item.Handle != floorExpectedAllocations[i].GetProperty("handle").GetUInt16() ||
                !item.Record.AsSpan().SequenceEqual(Convert.FromHexString(floorExpectedAllocations[i].GetProperty("record").GetString()!))).Any())
        {
            int mismatch = Enumerable.Range(0, Math.Min(floorAllocations.Length, floorExpectedAllocations.Length))
                .FirstOrDefault(i => floorAllocations[i].Handle != floorExpectedAllocations[i].GetProperty("handle").GetUInt16() ||
                    !floorAllocations[i].Record.AsSpan().SequenceEqual(Convert.FromHexString(floorExpectedAllocations[i].GetProperty("record").GetString()!)), -1);
            throw new InvalidDataException($"Cold Episode Two south-floor heap differs from native ({floorAllocations.Length}/{floorExpectedAllocations.Length}, first mismatch {mismatch}).");
        }
        EpisodeTwoMoveResult nativeConnector = coldSession.Move(1);
        byte[] movedData = coldSession.World.Player.Data;
        if (!nativeConnector.Moved || nativeConnector.State.Level != 1 || nativeConnector.State.X != 51 || nativeConnector.State.Y != 39 ||
            !movedData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeTransitionMap))
            throw new InvalidDataException("Cold Episode Two connector transition differs from native level-one map or position.");
        foreach (JsonProperty range in movement.GetProperty("stateRanges").EnumerateObject())
        {
            int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
            if (!movedData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(movement.GetProperty("state").GetProperty(range.Name).GetString()!)))
                throw new InvalidDataException($"Cold Episode Two connector state {range.Name} differs from native movement.");
        }
        var actualAllocations = coldSession.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(coldSession.World.ObjectHandles.Select(item => (Handle: item.Value, Record: coldSession.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement[] expectedAllocations = movement.GetProperty("allocations").EnumerateArray().ToArray();
        if (actualAllocations.Length != expectedAllocations.Length)
            throw new InvalidDataException($"Cold Episode Two connector heap allocation count differs from native movement ({actualAllocations.Length}/{expectedAllocations.Length}; managed {string.Join(',', actualAllocations.Select(item => item.Handle.ToString("x4")))}).");
        for (int i = 0; i < expectedAllocations.Length; i++)
            if (actualAllocations[i].Handle != expectedAllocations[i].GetProperty("handle").GetUInt16() ||
                !actualAllocations[i].Record.AsSpan().SequenceEqual(Convert.FromHexString(expectedAllocations[i].GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Cold Episode Two connector allocation {actualAllocations[i].Handle:x4} differs from native movement.");
        if (coldSession.LevelZeroCache is null || !coldSession.LevelZeroCache.AsSpan().SequenceEqual(nativeCache))
            throw new InvalidDataException("Cold Episode Two connector did not retain the native level-zero cache.");
        JsonElement levelOneSteps = movement.GetProperty("levelOneSteps");
        foreach (JsonElement expectedStep in levelOneSteps.EnumerateArray())
        {
            EpisodeTwoMoveResult step = coldSession.Move(expectedStep.GetProperty("action").GetUInt16());
            if (step.Moved != (expectedStep.GetProperty("nativeReturn").GetInt32() != 0))
                throw new InvalidDataException("Cold Episode Two level-one movement result differs from native execution.");
            byte[] stepData = coldSession.World.Player.Data;
            foreach (JsonProperty state in expectedStep.GetProperty("state").EnumerateObject())
            {
                JsonElement range = movement.GetProperty("stateRanges").GetProperty(state.Name);
                int offset = range[0].GetInt32(), length = range[1].GetInt32();
                if (!stepData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(state.Value.GetString()!)))
                    throw new InvalidDataException($"Cold Episode Two level-one movement {state.Name} differs from native execution.");
            }
            if (Convert.ToHexStringLower(SHA256.HashData(stepData.AsSpan(0x0CF2, 0x3000))) != expectedStep.GetProperty("mapSha256").GetString())
                throw new InvalidDataException("Cold Episode Two level-one movement changed the native map.");
        }
        byte[] coldSave = File.ReadAllBytes(Path.Combine(evidenceRoot, "episode-2-application-save-page15.bin"));
        foreach (JsonElement expectedProbe in movement.GetProperty("wallProbes").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld probeWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, coldSave);
            var probeSession = new EpisodeTwoStartSession(image, probeWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, coldStartConnector: true);
            _ = probeSession.Move(1);
            foreach (JsonElement levelOneStep in levelOneSteps.EnumerateArray()) _ = probeSession.Move(levelOneStep.GetProperty("action").GetUInt16());
            EpisodeTwoMoveResult probe = probeSession.Move(expectedProbe.GetProperty("action").GetUInt16());
            if (probe.Moved != (expectedProbe.GetProperty("nativeReturn").GetInt32() != 0))
                throw new InvalidDataException($"Cold Episode Two action {expectedProbe.GetProperty("action").GetUInt16()} result differs from native execution.");
            byte[] probeData = probeSession.World.Player.Data;
            foreach (JsonProperty state in expectedProbe.GetProperty("state").EnumerateObject())
            {
                JsonElement range = movement.GetProperty("stateRanges").GetProperty(state.Name);
                int offset = range[0].GetInt32(), length = range[1].GetInt32();
                if (!probeData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(state.Value.GetString()!)))
                    throw new InvalidDataException($"Cold Episode Two action {expectedProbe.GetProperty("action").GetUInt16()} state {state.Name} differs from native execution.");
            }
            if (Convert.ToHexStringLower(SHA256.HashData(probeData.AsSpan(0x0CF2, 0x3000))) != expectedProbe.GetProperty("mapSha256").GetString())
                throw new InvalidDataException("Cold Episode Two wall probe changed the native map.");
        }
        var approachWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, coldSave);
        var approachSession = new EpisodeTwoStartSession(image, approachWorld, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, coldStartConnector: true);
        _ = approachSession.Move(1);
        JsonElement[] levelTwoApproach = movement.GetProperty("levelTwoApproach").EnumerateArray().ToArray();
        if (levelTwoApproach.Length != 39) throw new InvalidDataException("Native cold Episode Two level-two approach length changed.");
        foreach (JsonElement expectedStep in levelTwoApproach)
        {
            EpisodeTwoMoveResult step = approachSession.Move(expectedStep.GetProperty("action").GetUInt16());
            if (step.Moved != (expectedStep.GetProperty("nativeReturn").GetInt32() != 0))
                throw new InvalidDataException("Cold Episode Two level-two approach movement result differs from native execution.");
            byte[] stepData = approachSession.World.Player.Data;
            foreach (JsonProperty state in expectedStep.GetProperty("state").EnumerateObject())
            {
                JsonElement range = movement.GetProperty("stateRanges").GetProperty(state.Name);
                int offset = range[0].GetInt32(), length = range[1].GetInt32();
                if (!stepData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(state.Value.GetString()!)))
                    throw new InvalidDataException($"Cold Episode Two level-two approach {state.Name} differs from native execution.");
            }
            if (Convert.ToHexStringLower(SHA256.HashData(stepData.AsSpan(0x0CF2, 0x3000))) != expectedStep.GetProperty("mapSha256").GetString())
                throw new InvalidDataException("Cold Episode Two level-two approach changed the native map.");
        }
        if (approachSession.World.Player.Data[0x4E23] != 12 || approachSession.World.Player.Data[0x4E22] != 1)
            throw new InvalidDataException("Cold Episode Two level-two approach did not reach the captured connector.");
        JsonElement approachEnd = movement.GetProperty("levelTwoApproachEnd");
        byte[] approachEndData = approachSession.World.Player.Data;
        (int Segment, int Offset)[] expectedRandomCallers =
        [
            (11, 0x21dd), (11, 0x21e8), (11, 0x21f3), (11, 0x21fe),
            (16, 0x1972), (16, 0x1972), (16, 0x1972), (16, 0x1998),
            (11, 0x202e), (16, 0x1972), (16, 0x1972), (16, 0x1998),
            (16, 0x1972), (16, 0x1972),
        ];
        JsonElement[] randomCalls = movement.GetProperty("levelTwoConnector").GetProperty("generationRandomCalls").EnumerateArray().ToArray();
        if (randomCalls.Length != expectedRandomCallers.Length || randomCalls.Where((call, i) =>
                call.GetProperty("callerSegmentIndex").GetInt32() != expectedRandomCallers[i].Segment ||
                call.GetProperty("callerOffset").GetInt32() != expectedRandomCallers[i].Offset).Any())
            throw new InvalidDataException("Native cold Episode Two level-two RNG callers changed; revisit the explicit stair refusal.");
        byte[] nativeGenerationRng = Convert.FromHexString(approachEnd.GetProperty("generationRng").GetString()!);
        if (!data.AsSpan(0x4FCA, 4).SequenceEqual(new byte[] { 0xCE, 0x0D, 0x01, 0x00 }) ||
            !approachEndData.AsSpan(0x4FCA, 4).SequenceEqual(data.AsSpan(0x4FCA, 4)) ||
            !nativeGenerationRng.AsSpan().SequenceEqual(new byte[] { 0xCE, 0x0D, 0x01, 0x00 }))
            throw new InvalidDataException("Native cold Episode Two loader and movement RNG fixture changed; revisit the explicit level-two stair refusal.");
        EpisodeTwoMoveResult levelTwoEntry = approachSession.Move(movement.GetProperty("levelTwoConnectorAction").GetUInt16());
        JsonElement nativeLevelTwo = movement.GetProperty("levelTwoConnector");
        byte[] levelTwoData = approachSession.World.Player.Data;
        byte[] nativeLevelTwoMap = Convert.FromHexString(nativeLevelTwo.GetProperty("map").GetString()!);
        byte[] nativeLevelTwoTable = Convert.FromHexString(nativeLevelTwo.GetProperty("levelTable").GetString()!);
        int[] levelTableMismatches = Enumerable.Range(0, nativeLevelTwoTable.Length)
            .Where(i => levelTwoData[0x3D96 + i] != nativeLevelTwoTable[i]).Take(16).ToArray();
        if (!levelTwoEntry.Moved || nativeLevelTwo.GetProperty("nativeReturn").GetInt32() != 1 ||
            Word(levelTwoData, 0x0096) != 2 ||
            !levelTwoData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeLevelTwoMap) ||
            !levelTwoData.AsSpan(0x3D96, 0x3F0).SequenceEqual(nativeLevelTwoTable))
            throw new InvalidDataException($"Cold Episode Two level-two constructor differs from native (moved={levelTwoEntry.Moved}, level={Word(levelTwoData, 0x0096)}, cache={Word(levelTwoData, 0x3DC0):x4}, map={Convert.ToHexStringLower(SHA256.HashData(levelTwoData.AsSpan(0x0CF2, 0x3000)))}/{nativeLevelTwo.GetProperty("mapSha256").GetString()}, tableMismatches={string.Join(',', levelTableMismatches.Select(i => $"{i:x}:{levelTwoData[0x3D96 + i]:x2}/{nativeLevelTwoTable[i]:x2}"))}).");
        foreach (JsonProperty state in nativeLevelTwo.GetProperty("state").EnumerateObject())
        {
            JsonElement range = movement.GetProperty("stateRanges").GetProperty(state.Name);
            if (!levelTwoData.AsSpan(range[0].GetInt32(), range[1].GetInt32()).SequenceEqual(Convert.FromHexString(state.Value.GetString()!)))
                throw new InvalidDataException($"Cold Episode Two level-two constructor state {state.Name} differs from native.");
        }
        if (Convert.ToHexStringLower(SHA256.HashData(levelTwoData.AsSpan(0x0CF2, 0x3000))) != nativeLevelTwo.GetProperty("mapSha256").GetString())
            throw new InvalidDataException("Cold Episode Two level-two map digest differs from native.");
        var levelTwoAllocations = approachSession.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(approachSession.World.ObjectHandles.Select(item => (Handle: item.Value, Record: approachSession.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement[] nativeLevelTwoAllocations = nativeLevelTwo.GetProperty("allocations").EnumerateArray().ToArray();
        if (levelTwoAllocations.Length != nativeLevelTwoAllocations.Length)
            throw new InvalidDataException($"Cold Episode Two level-two allocation count differs from native ({levelTwoAllocations.Length}/{nativeLevelTwoAllocations.Length}).");
        for (int i = 0; i < nativeLevelTwoAllocations.Length; i++)
            if (levelTwoAllocations[i].Handle != nativeLevelTwoAllocations[i].GetProperty("handle").GetUInt16() ||
                !levelTwoAllocations[i].Record.AsSpan().SequenceEqual(Convert.FromHexString(nativeLevelTwoAllocations[i].GetProperty("record").GetString()!)))
                throw new InvalidDataException($"Cold Episode Two level-two allocation {levelTwoAllocations[i].Handle:x4} differs from native.");
        JsonElement[] nativeCaches = nativeLevelTwo.GetProperty("globalBlocks").EnumerateArray().ToArray();
        if (nativeCaches.Length != 2 || approachSession.LevelZeroCache is null || approachSession.LevelOneCache is null ||
            !approachSession.LevelZeroCache.AsSpan().SequenceEqual(Convert.FromHexString(nativeCaches[0].GetProperty("bytes").GetString()!)) ||
            !approachSession.LevelOneCache.AsSpan().SequenceEqual(Convert.FromHexString(nativeCaches[1].GetProperty("bytes").GetString()!)))
            throw new InvalidDataException("Cold Episode Two level-two entry caches differ from native GlobalAlloc payloads.");
        JsonElement walkedConnector = movement.GetProperty("walkedConnector");
        var walkedWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, save);
        var walkedSession = new EpisodeTwoStartSession(image, walkedWorld, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, coldStartConnector: true);
        EpisodeTwoMoveResult walkedStep = walkedSession.Move(walkedConnector.GetProperty("step").GetProperty("action").GetUInt16());
        CompareColdWalkedConnectorState(walkedSession.World.Player.Data, walkedStep, walkedConnector.GetProperty("step"), movement);
        EpisodeTwoMoveResult walkedEntry = walkedSession.Move(walkedConnector.GetProperty("transition").GetProperty("action").GetUInt16());
        JsonElement walkedNative = walkedConnector.GetProperty("transition");
        CompareColdConnectorTransition(walkedSession, walkedEntry, walkedNative, movement);
        foreach (JsonElement route in movement.GetProperty("alternateConnectorRoutes").EnumerateArray())
        {
            var routeWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, save);
            var routeSession = new EpisodeTwoStartSession(image, routeWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, coldStartConnector: true);
            ushort firstAction = route.GetProperty("firstAction").GetUInt16();
            JsonElement firstProbe = movement.GetProperty("startActionProbes").EnumerateArray()
                .Single(probe => probe.GetProperty("action").GetUInt16() == firstAction);
            EpisodeTwoMoveResult firstStep = routeSession.Move(firstAction);
            CompareColdWalkedConnectorState(routeSession.World.Player.Data, firstStep, firstProbe, movement);
            JsonElement transition = route.GetProperty("transition");
            EpisodeTwoMoveResult entry = routeSession.Move(transition.GetProperty("action").GetUInt16());
            CompareColdConnectorTransition(routeSession, entry, transition, movement);
        }
        JsonElement[] startActionProbes = movement.GetProperty("startActionProbes").EnumerateArray().ToArray();
        if (startActionProbes.Length != 7 || startActionProbes.Where((probe, i) =>
                probe.GetProperty("action").GetUInt16() != i + 2 || !probe.TryGetProperty("position", out _)).Any())
            throw new InvalidDataException("Native cold Episode Two first-direction probes or positions are incomplete.");
        foreach (JsonElement probe in startActionProbes)
        {
            var probeWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, save);
            var probeSession = new EpisodeTwoStartSession(image, probeWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, coldStartConnector: true);
            EpisodeTwoMoveResult probeResult = probeSession.Move(probe.GetProperty("action").GetUInt16());
            CompareColdWalkedConnectorState(probeSession.World.Player.Data, probeResult, probe, movement);
        }
        Console.WriteLine("PASS Episode Two cold application-save recovery: native start-position RNG, scene/cache/connector, 15 south-floor steps and blocked step16, ten corridor steps, eight junction probes, 39 level-two approach steps and the complete level-two constructor heap/map.");
    }

    static void CompareColdWalkedConnectorState(byte[] data, EpisodeTwoMoveResult result, JsonElement expected, JsonElement fixture)
    {
        if (result.Moved != (expected.GetProperty("nativeReturn").GetInt32() != 0) ||
            expected.TryGetProperty("position", out JsonElement position) &&
                (result.State.X != position.GetProperty("x").GetInt32() || result.State.Y != position.GetProperty("y").GetInt32()) ||
            !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(Convert.FromHexString(expected.GetProperty("map").GetString()!)))
            throw new InvalidDataException($"Cold Episode Two action {expected.GetProperty("action").GetUInt16()} position, movement or map differs from native execution.");
        foreach (JsonProperty state in expected.GetProperty("state").EnumerateObject())
        {
            JsonElement range = fixture.GetProperty("stateRanges").GetProperty(state.Name);
            if (!data.AsSpan(range[0].GetInt32(), range[1].GetInt32()).SequenceEqual(Convert.FromHexString(state.Value.GetString()!)))
                throw new InvalidDataException($"Cold Episode Two action {expected.GetProperty("action").GetUInt16()} state {state.Name} differs from native execution.");
        }
    }

    static void CompareColdConnectorTransition(EpisodeTwoStartSession session, EpisodeTwoMoveResult result,
        JsonElement expected, JsonElement fixture)
    {
        byte[] data = session.World.Player.Data;
        CompareColdWalkedConnectorState(data, result, expected, fixture);
        if (!data.AsSpan(0x0096, 2).SequenceEqual(Convert.FromHexString(expected.GetProperty("level").GetString()!)) ||
            !data.AsSpan(0x0388, 4).SequenceEqual(Convert.FromHexString(expected.GetProperty("levelDimensions").GetString()!)) ||
            !data.AsSpan(0x3D96, 0x3F0).SequenceEqual(Convert.FromHexString(expected.GetProperty("levelTable").GetString()!)))
            throw new InvalidDataException("Cold Episode Two connector level state differs from native execution.");
        byte[] nativeCache = Convert.FromHexString(expected.GetProperty("globalBlocks")[0].GetProperty("bytes").GetString()!);
        if (session.LevelZeroCache is null || !session.LevelZeroCache.AsSpan().SequenceEqual(nativeCache))
            throw new InvalidDataException("Cold Episode Two connector cache differs from native GlobalAlloc contents.");
        var allocations = session.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(session.World.ObjectHandles.Select(item => (Handle: item.Value, Record: session.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement[] expectedAllocations = expected.GetProperty("allocations").EnumerateArray().ToArray();
        if (allocations.Length != expectedAllocations.Length || allocations.Where((item, i) =>
                item.Handle != expectedAllocations[i].GetProperty("handle").GetUInt16() ||
                !item.Record.AsSpan().SequenceEqual(Convert.FromHexString(expectedAllocations[i].GetProperty("record").GetString()!))).Any())
            throw new InvalidDataException("Cold Episode Two connector allocations differ from native execution.");
    }

    static void VerifyStartAreaRebuildTrace(JsonElement load, int iterationCount, int allocationCount, bool expectLoopReturn)
    {
        JsonElement[] calls = load.GetProperty("startAreaRebuilds").EnumerateArray().ToArray();
        if (calls.Length != 1) throw new InvalidDataException("Native Episode Two save load did not execute exactly one level-zero start-area rebuild.");
        JsonElement call = calls[0];
        JsonElement[] iterations = call.GetProperty("iterations").EnumerateArray().ToArray();
        JsonElement[] allocations = call.GetProperty("allocations").EnumerateArray().ToArray();
        if (iterations.Length != iterationCount || allocations.Length != allocationCount ||
            (expectLoopReturn && call.GetProperty("loopCounter").GetInt32() != iterationCount) ||
            (!expectLoopReturn && call.TryGetProperty("loopCounter", out _)))
            throw new InvalidDataException("Native Episode Two start-area rebuild iteration or allocation boundary changed.");
        for (int i = 0; i < iterations.Length; i++)
            if (iterations[i].GetProperty("number").GetInt32() != i || Convert.FromHexString(iterations[i].GetProperty("row").GetString()!).Length != 13)
                throw new InvalidDataException("Native Episode Two start-area source row trace changed.");
        for (int i = 0; i < allocations.Length; i++)
        {
            JsonElement allocation = allocations[i]; byte[] row = Convert.FromHexString(iterations[i].GetProperty("row").GetString()!);
            int y = row[0], x = row[1];
            if (allocation.GetProperty("iteration").GetInt32() != i || allocation.GetProperty("slot").GetInt32() != 34 + i ||
                allocation.GetProperty("handle").GetUInt16() == 0 || allocation.GetProperty("mapCell").GetInt32() != 0x0cf2 + (y * 64 + x) * 3 ||
                allocation.GetProperty("record").GetString() != Convert.ToHexStringLower(row.AsSpan(5, 8)))
                throw new InvalidDataException($"Native Episode Two start-area allocation at iteration{i} changed.");
        }
    }

    static void VerifyOutOfRangeLevelSave(NeImage image, string nativeLevel3Path)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        session.Data[0x96] = 22;
        byte[] before = session.Data.ToArray();
        try { session.EncodeApplicationSave(); throw new InvalidDataException("Level22 application save bypassed the recovered range."); }
        catch (NotSupportedException ex) when (ex.Message == "Application save does not cover this level index.") { }
        if (!before.AsSpan().SequenceEqual(session.Data)) throw new InvalidDataException("Refused level22 application save changed session state.");

        byte[] outOfRange = File.ReadAllBytes(nativeLevel3Path);
        int state = Word(outOfRange, 12);
        BinaryPrimitives.WriteUInt16LittleEndian(outOfRange.AsSpan(state + 15), 22);
        try { OpeningGameSession.RestoreApplicationSave(image, outOfRange, 0x12345678); throw new InvalidDataException("Level22 native save bypassed the recovered range."); }
        catch (NotSupportedException ex) when (ex.Message == "Native application save has no recovered active-level cache.") { }
        Console.WriteLine("PASS application saves refuse out-of-range level22 before encoding or publishing a loaded session.");
    }

    internal static void VerifyGeneratedLevelWorld(LevelWorld levels, ItemStore store)
    {
        byte[] data = levels.World.Player.Data;
        ushort level = Word(data, 0x96);
        byte[] expected = LevelStorage.Encode(data, levels.World.MapObjects, index => levels.ObjectHandles[index], store.Record);
        byte[] save = levels.EncodeApplicationSave();
        int table = Word(save, 28), count = 0;
        var offsets = new uint[23];
        for (int i = 0; i < offsets.Length; i++) offsets[i] = BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(table + i * 4));
        if (Word(data, 0x3d8c + level * 36) != 0 || Word(data, 0x3d8e + level * 36) != 0)
            throw new InvalidDataException("Successful Save retained its temporary current cache.");
        for (int i = 0; i < 22; i++)
        {
            int descriptor = table + 23 * 4 + i * 36 + 6;
            bool described = Word(save, descriptor) != 0 || Word(save, descriptor + 2) != 0;
            if (i != level && (Word(data, 0x3d8c + i * 36) != Word(save, descriptor) || Word(data, 0x3d8e + i * 36) != Word(save, descriptor + 2)))
                throw new InvalidDataException($"Save changed inactive cache descriptors for level{i}.");
            if (described != (offsets[i] != 0)) throw new InvalidDataException($"Live generated save cache descriptor for level{i} differs from its offset.");
            if (!described) continue;
            int next = i + 1;
            while (next < offsets.Length && offsets[next] == 0) next++;
            if (next == offsets.Length || offsets[next] < offsets[i] || offsets[next] > save.Length)
                throw new InvalidDataException($"Live generated save cache range for level{i} is invalid.");
            count++;
        }
        int following = level + 1;
        while (following < offsets.Length && offsets[following] == 0) following++;
        if (Word(save, 0) != 0x7776 || count != 4 || level != 3 || following == offsets.Length ||
            !expected.AsSpan().SequenceEqual(save.AsSpan(checked((int)offsets[level]), checked((int)(offsets[following] - offsets[level])))))
            throw new InvalidDataException("Live generated level3 save did not embed its current cache and three visited-level caches.");
        Console.WriteLine("PASS live generated level3 save embeds its native-format cache with all three visited-level caches.");
    }

    static void VerifyGeneratedActiveCache(string populationPath, string savePath, int level, uint seed = 0x12345678)
    {
        using var file = File.OpenRead(populationPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument population = JsonDocument.Parse(gzip);
        JsonElement state = population.RootElement.GetProperty("traces").EnumerateArray()
            .Single(trace => trace.GetProperty("level").GetInt32() == level && trace.GetProperty("seed").GetUInt32() == seed)
            .GetProperty("after");
        byte[] data = Convert.FromHexString(state.GetProperty("data").GetString()!);
        var records = state.GetProperty("records").EnumerateObject().ToDictionary(
            entry => ushort.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture),
            entry => Convert.FromHexString(entry.Value.GetString()!));
        VerifyActiveCache(data, records, savePath, level);
    }

    static void VerifyGeneratedLevel6ActiveCache(string encounterPath, string savePath)
    {
        using var file = File.OpenRead(encounterPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument encounters = JsonDocument.Parse(gzip);
        JsonElement state = encounters.RootElement.GetProperty("traces").EnumerateArray()
            .Single(trace => trace.GetProperty("level").GetInt32() == 6).GetProperty("after");
        byte[] data = Convert.FromHexString(state.GetProperty("data").GetString()!);
        var records = state.GetProperty("records").EnumerateObject().ToDictionary(
            entry => ushort.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture),
            entry => Convert.FromHexString(entry.Value.GetString()!));
        VerifyActiveCache(data, records, savePath, 6);
    }

    static void VerifyActiveCache(byte[] data, Dictionary<ushort, byte[]> records, string savePath, int level)
    {
        var objects = new Dictionary<byte, byte[]>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = Word(data, 0x4960 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? obj) || obj.Length != 8)
                throw new InvalidDataException($"Generated level{level} object handle {handle:x4} is unresolved.");
            objects.Add((byte)index, obj);
        }
        byte[] managed = LevelStorage.Encode(data, objects, index => Word(data, 0x4960 + index * 2),
            handle => records.TryGetValue(handle, out byte[]? record) ? record : throw new InvalidDataException($"Generated level{level} handle {handle:x4} is unresolved."));
        byte[] nativeCache = NativeActiveCache(File.ReadAllBytes(savePath), level);
        if (!managed.AsSpan().SequenceEqual(nativeCache))
            throw new InvalidDataException($"Managed active level{level} cache differs from native application-save payload ({managed.Length} vs {nativeCache.Length} bytes).");
        Console.WriteLine($"PASS managed LevelStorage.Encode matches native application-save level{level} payload ({nativeCache.Length} bytes).");
    }

    static byte[] NativeActiveCache(byte[] save, int level)
    {
        int table = Word(save, 28);
        var offsets = new uint[23];
        for (int i = 0; i < offsets.Length; i++) offsets[i] = BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(table + i * 4));
        uint start = offsets[level]; int next = level + 1;
        while (next < offsets.Length && offsets[next] == 0) next++;
        if (start == 0 || next == offsets.Length || offsets[next] < start || offsets[next] > save.Length)
            throw new InvalidDataException($"Native generated level{level} cache range is invalid.");
        return save.AsSpan(checked((int)start), checked((int)(offsets[next] - start))).ToArray();
    }

    static void VerifyGlobalMemoryEvidence(string path)
    {
        using JsonDocument result = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement global = result.RootElement.GetProperty("globalMemory");
        if (global.GetProperty("backing").GetString() != "synthetic selector 0xe000 with a bounded 64 KB arena")
            throw new InvalidDataException("Generated-level Global* fixture backing changed.");
        JsonElement blocks = global.GetProperty("sourceBlocks");
        (string Handle, int HandleValue, int Bytes, string Sha256)[] expected =
        [
            ("0x4008", 0x4008, 1873, "83e0627249da43b8ecedc9f98d1386dbd174a9d901b2e7ca96d6feb0e36eae5d"),
            ("0x400a", 0x400a, 1272, "b074657b80aef9146c713db6450dbb9014ab1518dd60f14ae32efc640934b9b6")
        ];
        if (blocks.GetArrayLength() != expected.Length)
            throw new InvalidDataException("Generated-level Global* source cache count changed.");
        JsonElement calls = global.GetProperty("calls");
        for (int i = 0; i < expected.Length; i++)
        {
            JsonElement block = blocks[i];
            var item = expected[i];
            if (block.GetProperty("handle").GetString() != item.Handle || block.GetProperty("bytes").GetInt32() != item.Bytes ||
                block.GetProperty("sha256").GetString() != item.Sha256)
                throw new InvalidDataException($"Generated-level Global* source cache {i} changed.");
            foreach (string operation in new[] { "GlobalLock", "GlobalSize", "GlobalUnlock" })
                if (!calls.EnumerateArray().Any(call => call[0].GetString() == operation && call[1].GetInt32() == item.HandleValue))
                    throw new InvalidDataException($"Generated-level cache {item.Handle} did not use {operation}.");
        }
        foreach (string operation in new[] { "GlobalAlloc", "GlobalReAlloc", "GlobalFree" })
            if (!calls.EnumerateArray().Any(call => call[0].GetString() == operation))
                throw new InvalidDataException($"Generated-level Global* fixture did not use {operation}.");
    }

    static void VerifyFixture(NeImage image, string path, string resultPath, string expectedHash, string label)
    {
        byte[] native = File.ReadAllBytes(path); var data = new byte[65536]; int cursor = 128;
        if (Convert.ToHexStringLower(SHA256.HashData(native)) != expectedHash)
            throw new InvalidDataException($"Native {label} application-save fixture changed.");
        var initial = OpeningGameRecovery.Create(image, native.AsSpan(132, 4));
        var decodedSave = NativeApplicationSaveReader.Decode(native, initial.Player.Data);
        foreach (var (offset, length) in new (int, int)[]
        {
            (0x4ce8, 128), (0x40ae, 80), (0x4918, 64), (0x0090, 6), (0x4d70, 24),
            (0x063a, 480), (0x081c, 20), (0x418e, 80)
        }) Copy(offset, length);

        int inventoryStart = cursor;
        int stateOffset = Word(native, 12);
        int inventoryEnd = stateOffset - 15;
        var records = new Dictionary<ushort, byte[]>(); ushort nextHandle = 0x6000;
        ushort Allocate(byte[] record)
        {
            ushort handle = nextHandle; nextHandle = checked((ushort)(nextHandle + 2)); records.Add(handle, record); return handle;
        }
        ushort inventory = InventoryStorage.Decode(native.AsSpan(cursor, inventoryEnd - cursor), Allocate, out int consumed);
        if (consumed != inventoryEnd - cursor) throw new InvalidDataException("Native player inventory boundary changed.");
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4dea), inventory); cursor = inventoryEnd;
        foreach (var (offset, length) in new (int, int)[] { (0x4100, 3), (0x3d7c, 5), (0x3d81, 1), (0x3d6c, 6) }) Copy(offset, length);
        if (cursor != stateOffset) throw new InvalidDataException("Native application-save state offset changed.");
        ReadOnlySpan<byte> state = native.AsSpan(cursor, 64);
        foreach (var (target, source) in new (int, int)[]
        {
            (0x4eb6, 0), (0x4c52, 4), (0x4c54, 6), (0x4c56, 8), (0x0096, 15),
            (0x032c, 17), (0x032a, 19),
            (0x0830, 21), (0x00b2, 23), (0x4c62, 25), (0x4c64, 27), (0x0480, 29), (0x0482, 31), (0x4c60, 33)
        }) state.Slice(source, 2).CopyTo(data.AsSpan(target));
        data[0x4c58] = state[10]; state.Slice(11, 4).CopyTo(data.AsSpan(0x3cfa)); cursor += 64;
        Copy(0x4e1e, 10); Copy(0x4ce6, 2);

        int windowStart = cursor, shopsOffset = Word(native, 20), shopsEnd = Word(native, 24), cacheTableOffset = Word(native, 28);
        if (shopsOffset != windowStart + 256 || shopsEnd < shopsOffset + 140 || cacheTableOffset != shopsEnd + 0xc6 || cacheTableOffset > native.Length)
            throw new InvalidDataException("Native application-save window/shop boundaries changed.");
        if (Word(native, shopsEnd) != 0 || Word(native, shopsEnd + 2) != 0 || Word(native, shopsEnd + 4) != 0)
            throw new InvalidDataException("Native application-save fixture has nonempty window-list state.");
        native.AsSpan(shopsEnd, 2).CopyTo(data.AsSpan(0x4cbc));
        native.AsSpan(shopsEnd + 2, 2).CopyTo(data.AsSpan(0x4128));
        native.AsSpan(shopsEnd + 4, 2).CopyTo(data.AsSpan(0x412a));
        using (JsonDocument result = JsonDocument.Parse(File.ReadAllText(resultPath)))
        {
            int[] zeroed = result.RootElement.GetProperty("windowStateZeroedBeforeLoad").GetProperty("range")
                .EnumerateArray().Select(value => value.GetInt32()).ToArray();
            if (!zeroed.SequenceEqual([windowStart, shopsOffset]))
                throw new InvalidDataException("Native application loader did not prove that the window-state block is skipped.");
            if (result.RootElement.TryGetProperty("loadSkippedRanges", out JsonElement skippedRanges) &&
                !skippedRanges.EnumerateArray().Select(range => range.EnumerateArray().Select(value => value.GetInt32()).ToArray()).Single().SequenceEqual(zeroed))
                throw new InvalidDataException("Native application loader skipped a different window-state range.");
            JsonElement zeroedWindowList = result.RootElement.GetProperty("windowListZeroedBeforeLoad");
            int[] windowRange = zeroedWindowList.GetProperty("range").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            string originalWindowHash = Convert.ToHexStringLower(SHA256.HashData(native.AsSpan(shopsEnd, 0xc6)));
            if (!windowRange.SequenceEqual([shopsEnd, cacheTableOffset]) ||
                zeroedWindowList.GetProperty("originalSha256").GetString() != originalWindowHash)
                throw new InvalidDataException("Native application loader did not prove the serialized window-list block was zeroed.");
        }
        cursor = shopsOffset; Copy(0x522, 140);
        if (cursor != shopsOffset + 140) throw new InvalidDataException("Native application-save shop table boundary changed.");
        var inventoryRanges = new List<(int Start, int End)> { (inventoryStart, inventoryEnd) };
        var shopPointerRanges = new List<(int Start, int End)>();
        for (int shop = 0; shop < 10; shop++)
        {
            int offset = 0x522 + shop * 14;
            shopPointerRanges.Add((shopsOffset + shop * 14 + 10, shopsOffset + shop * 14 + 14));
            ushort name = Word(data, offset + 10);
            if (name != 0)
            {
                if (cursor >= shopsEnd) throw new InvalidDataException("Truncated shop save name.");
                int length = native[cursor++];
                if (shopsEnd - cursor < length) throw new InvalidDataException("Truncated shop save name bytes.");
                var raw = new byte[length + 1]; native.AsSpan(cursor, length).CopyTo(raw); cursor += length;
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset + 10), Allocate(raw));
            }
            ushort stock = Word(data, offset + 12);
            if (stock != 0)
            {
                int start = cursor;
                ushort restored = InventoryStorage.Decode(native.AsSpan(cursor, shopsEnd - cursor), Allocate, out int stockBytes);
                inventoryRanges.Add((start, start + stockBytes)); cursor += stockBytes;
                if (InventoryStorage.Encode(restored, handle => records[handle]).Length != stockBytes)
                    throw new InvalidDataException("Native merchant inventory serialization length changed.");
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset + 12), restored);
            }
        }
        if (cursor != shopsEnd) throw new InvalidDataException("Native application-save merchant tail boundary changed.");

        int metadataOffset = cacheTableOffset + 23 * 4;
        int timestampOffset = metadataOffset + 22 * 36;
        int payloadOffset = timestampOffset + 22 * 4;
        int effectsOffset = Word(native, 32);
        if (effectsOffset < payloadOffset || effectsOffset + 4 > native.Length)
            throw new InvalidDataException("Native application-save cache/effect boundaries changed.");
        var cacheOffsets = new uint[23];
        for (int i = 0; i < cacheOffsets.Length; i++)
            cacheOffsets[i] = BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(cacheTableOffset + i * 4));
        if (cacheOffsets[22] != effectsOffset) throw new InvalidDataException("Native application-save cache sentinel changed.");
        native.AsSpan(metadataOffset, 22 * 36).CopyTo(data.AsSpan(0x3d86));
        native.AsSpan(timestampOffset, 22 * 4).CopyTo(data.AsSpan(0x4e48));
        var cachePayloads = new Dictionary<byte, byte[]>();
        for (int level = 0; level < 22; level++)
        {
            bool described = Word(data, 0x3d8c + level * 36) != 0 || Word(data, 0x3d8e + level * 36) != 0;
            if ((cacheOffsets[level] != 0) != described)
                throw new InvalidDataException($"Native level{level} cache descriptor and offset do not match.");
            if (cacheOffsets[level] == 0) continue;
            int next = level + 1;
            while (next < cacheOffsets.Length && cacheOffsets[next] == 0) next++;
            if (next == cacheOffsets.Length) throw new InvalidDataException("Native application-save cache sentinel is missing.");
            uint start = cacheOffsets[level], end = cacheOffsets[next];
            if (start < payloadOffset || end < start || end > effectsOffset)
                throw new InvalidDataException("Native application-save cache payload range is invalid.");
            cachePayloads.Add((byte)level, native.AsSpan(checked((int)start), checked((int)(end - start))).ToArray());
        }
        if (decodedSave.CachePayloads.Count != cachePayloads.Count ||
            cachePayloads.Any(pair => !decodedSave.CachePayloads.TryGetValue(pair.Key, out byte[]? payload) || !payload.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"Managed application-save decoder changed the native {label} level caches.");

        var effectLists = new List<(int Pointer, ushort SourceHandle, int Start, int Length, int Count, int Capacity)>();
        var effectPointerRanges = new List<(int Start, int End)>();
        int effectCursor = effectsOffset;
        for (int index = 0; index < 2; index++)
        {
            int pointer = 0x504 + index * 2;
            int pointerStart = effectCursor;
            ushort sourceHandle = Word(native, effectCursor);
            effectCursor += 2;
            effectPointerRanges.Add((pointerStart, effectCursor));
            if (sourceHandle == 0) { data.AsSpan(pointer, 2).Clear(); continue; }
            if (native.Length - effectCursor < 4) throw new InvalidDataException("Truncated native timed effect-list header.");
            int count = Word(native, effectCursor), capacity = Word(native, effectCursor + 2);
            if (count > capacity) throw new InvalidDataException("Native timed effect count exceeds its capacity.");
            int length = checked(Math.Max(1, count) * 10 + 4);
            if (native.Length - effectCursor < length) throw new InvalidDataException("Truncated native timed effect-list entries.");
            ushort handle = Allocate(native.AsSpan(effectCursor, length).ToArray());
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(pointer), handle);
            effectLists.Add((pointer, sourceHandle, effectCursor, length, count, capacity));
            effectCursor += length;
        }
        if (effectCursor != native.Length) throw new InvalidDataException("Native application-save timed effect-list boundary changed.");
        if (effectLists.Count > 0) VerifyEffectListEvidence(resultPath, native, effectLists);

        byte[] encoded = NativeApplicationSavePrefix.Encode(data, handle =>
            records.TryGetValue(handle, out var record) ? record : throw new InvalidDataException("Unresolved native-save inventory handle."), cachePayloads);
        int expectedLength = native.Length;
        if (encoded.Length != expectedLength) throw new InvalidDataException("Managed application-save prefix length changed.");
        int inventoryLength = InventoryStorage.Encode(inventory, handle => records[handle]).Length;
        if (inventoryStart + inventoryLength != inventoryEnd) throw new InvalidDataException("Native inventory serialization length changed.");
        bool Skip(int index) => index >= 30 && index < 32 || index >= 34 && index < 128 || index >= windowStart && index < shopsOffset || index >= shopsEnd && index < cacheTableOffset ||
            effectPointerRanges.Any(range => index >= range.Start && index < range.End) ||
            inventoryRanges.Any(range => index >= range.Start && index < range.End) ||
            shopPointerRanges.Any(range => index >= range.Start && index < range.End);
        int difference = Enumerable.Range(0, expectedLength).FirstOrDefault(index => !Skip(index) && encoded[index] != native[index], -1);
        if (difference >= 0)
            throw new InvalidDataException($"Managed application-save prefix differs from native offset {difference}: {encoded[difference]:x2} != {native[difference]:x2}.");
        byte[] pendingData = data.ToArray(); const ushort pendingHandle = 0xff00;
        BinaryPrimitives.WriteUInt16LittleEndian(pendingData.AsSpan(0x4ce6), pendingHandle);
        byte[] pendingRecord = new byte[44]; pendingRecord[0] = 1; pendingRecord[2] = 4;
        new byte[] { 30, 0, 0x3e, 0, 0xff, 0xff }.CopyTo(pendingRecord, 4);
        var pendingRecords = new Dictionary<ushort, byte[]>(records) { [pendingHandle] = pendingRecord };
        byte[] pendingSave = NativeApplicationSavePrefix.Encode(pendingData, handle => pendingRecords[handle], cachePayloads);
        var restoredPending = NativeApplicationSaveReader.Decode(pendingSave, pendingData);
        ushort restoredPendingHandle = Word(restoredPending.Data, 0x4ce6);
        if (!restoredPending.Items.TryGetValue(restoredPendingHandle, out byte[]? restoredPendingRecord) ||
            restoredPendingRecord.Length != 14 || Word(restoredPendingRecord, 0) != 1 || Word(restoredPendingRecord, 2) != 1 ||
            !restoredPendingRecord.AsSpan(4).SequenceEqual(pendingRecord.AsSpan(4, 10)))
            throw new InvalidDataException("Application-save player expiry record did not survive a managed save/load round trip.");
        byte[] emptyPendingRecord = new byte[44]; emptyPendingRecord[2] = 4;
        // Native01fe writes14 bytes at count0;0ba6 restores capacity0 in a14-byte allocation.
        for (int offset = 4; offset < 14; offset++) emptyPendingRecord[offset] = (byte)(offset * 7);
        var emptyPendingRecords = new Dictionary<ushort, byte[]>(records) { [pendingHandle] = emptyPendingRecord };
        byte[] emptyPendingSave = NativeApplicationSavePrefix.Encode(pendingData, handle => emptyPendingRecords[handle], cachePayloads);
        var restoredEmptyPending = NativeApplicationSaveReader.Decode(emptyPendingSave, pendingData);
        ushort emptyPendingHandle = Word(restoredEmptyPending.Data, 0x4ce6);
        byte[] emptyPending = restoredEmptyPending.Items[emptyPendingHandle];
        if (emptyPending.Length != 14 || Word(emptyPending, 0) != 0 || Word(emptyPending, 2) != 0 ||
            !emptyPending.AsSpan(4).SequenceEqual(emptyPendingRecord.AsSpan(4, 10)))
            throw new InvalidDataException("Empty native expiry-list storage changed on load.");
        byte[] emptyPendingAgain = NativeApplicationSavePrefix.Encode(restoredEmptyPending.Data,
            handle => restoredEmptyPending.Items[handle], restoredEmptyPending.CachePayloads, restoredEmptyPending.Windows);
        var secondEmptyPending = NativeApplicationSaveReader.Decode(emptyPendingAgain, pendingData);
        if (!secondEmptyPending.Items[Word(secondEmptyPending.Data, 0x4ce6)].AsSpan().SequenceEqual(emptyPending))
            throw new InvalidDataException("An allocated empty expiry list did not survive repeated save/load.");
        if (label == "opening" && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } outputPath)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outputPath))!, "empty-player-expiry.sav"), emptyPendingAgain);
        byte[] missingInventory = data.ToArray(); missingInventory.AsSpan(0x4dea, 2).Clear();
        try { _ = NativeApplicationSavePrefix.Encode(missingInventory, handle => records[handle], cachePayloads); throw new InvalidDataException("Missing application-save player inventory was emitted."); }
        catch (InvalidDataException ex) when (ex.Message.Contains("no player inventory", StringComparison.Ordinal)) { }
        byte[] unresolvedMerchant = data.ToArray(); BinaryPrimitives.WriteUInt16LittleEndian(unresolvedMerchant.AsSpan(0x52c), 0xfffe);
        try { _ = NativeApplicationSavePrefix.Encode(unresolvedMerchant, handle => records.TryGetValue(handle, out var record) ? record : throw new InvalidDataException("Unresolved application-save handle."), cachePayloads); throw new InvalidDataException("Unresolved merchant name handle was emitted."); }
        catch (InvalidDataException ex) when (ex.Message.Contains("Unresolved application-save handle", StringComparison.Ordinal)) { }
        if (label == "merchant title and stock")
        {
            ushort decodedTitle = Word(decodedSave.Data, 0x52c);
            if (!decodedSave.NameHandles.Contains(decodedTitle))
                throw new InvalidDataException("Restored merchant title is not tracked as text ownership.");
            ushort title = Word(data, 0x52c); byte[] savedTitle = records[title];
            records[title] = Enumerable.Repeat((byte)'x', 256).ToArray();
            try { _ = NativeApplicationSavePrefix.Encode(data, handle => records[handle], cachePayloads); throw new InvalidDataException("Unterminated merchant title was emitted."); }
            catch (InvalidDataException ex) when (ex.Message.Contains("not null-terminated", StringComparison.Ordinal)) { }
            records[title] = Enumerable.Repeat((byte)'x', 256).Append((byte)0).ToArray();
            try { _ = NativeApplicationSavePrefix.Encode(data, handle => records[handle], cachePayloads); throw new InvalidDataException("Overlong merchant title was emitted."); }
            catch (NotSupportedException ex) when (ex.Message.Contains("one-byte length", StringComparison.Ordinal)) { }
            records[title] = savedTitle;
        }
        byte[] nonemptyWindows = data.ToArray(); BinaryPrimitives.WriteUInt16LittleEndian(nonemptyWindows.AsSpan(0x4cbc), 1);
        try { _ = NativeApplicationSavePrefix.Encode(nonemptyWindows, handle => records[handle], cachePayloads); throw new InvalidDataException("Uncovered application-save window-list state was emitted."); }
        catch (InvalidDataException ex) when (ex.Message.Contains("window lists", StringComparison.Ordinal)) { }
        var missingCache = new Dictionary<byte, byte[]>(cachePayloads); missingCache.Remove(cachePayloads.Keys.First());
        try { _ = NativeApplicationSavePrefix.Encode(data, handle => records[handle], missingCache); throw new InvalidDataException("Uncovered application-save cache payloads were emitted."); }
        catch (NotSupportedException ex) when (ex.Message.Contains("cache descriptors and payloads", StringComparison.Ordinal)) { }
        if (effectLists.Count > 0)
        {
            ushort effectHandle = Word(data, effectLists[0].Pointer);
            byte[] invalidEffects = [2, 0, 1, 0, 5, 0, 32, 0, 1, 0, 0, 0, 0, 0, 9, 0, 32, 0, 2, 0, 0, 0, 0, 0];
            try
            {
                _ = NativeApplicationSavePrefix.Encode(data, handle => handle == effectHandle ? invalidEffects : records[handle], cachePayloads);
                throw new InvalidDataException("Timed effect-list count beyond capacity was emitted.");
            }
            catch (InvalidDataException ex) when (ex.Message.Contains("count exceeds its capacity", StringComparison.Ordinal)) { }

            byte[] missingEffects = data.ToArray();
            BinaryPrimitives.WriteUInt16LittleEndian(missingEffects.AsSpan(effectLists[0].Pointer), 0x7ffe);
            try
            {
                _ = NativeApplicationSavePrefix.Encode(missingEffects, handle => records.TryGetValue(handle, out var record) ? record : throw new InvalidDataException("Unresolved timed effect-list handle."), cachePayloads);
                throw new InvalidDataException("Unresolved timed effect-list handle was emitted.");
            }
            catch (InvalidDataException ex) when (ex.Message.Contains("Unresolved timed effect-list handle", StringComparison.Ordinal)) { }
        }
        Console.WriteLine($"PASS managed native application-save stream ({label}): fixed blocks, recursive inventory, {cachePayloads.Count} level-cache payload(s), {effectLists.Count} timed effect list(s), offsets and metadata match across {expectedLength} bytes; native restore succeeds with zeroed window bytes; unresolved merchant handles and nonempty window lists refuse.");

        void Copy(int offset, int length)
        {
            if (cursor > native.Length - length) throw new InvalidDataException("Truncated native application-save prefix.");
            native.AsSpan(cursor, length).CopyTo(data.AsSpan(offset)); cursor += length;
        }
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    static void VerifyEffectListEvidence(string resultPath, byte[] native, List<(int Pointer, ushort SourceHandle, int Start, int Length, int Count, int Capacity)> lists)
    {
        using JsonDocument result = JsonDocument.Parse(File.ReadAllText(resultPath));
        JsonElement root = result.RootElement;
        if (root.GetProperty("status").GetString() != "native-slow-and-fast-effect-lists-saved-and-restored" ||
            root.GetProperty("applicationSaveBytes").GetInt32() != native.Length || root.GetProperty("loadReturnValue").GetInt32() != 1)
            throw new InvalidDataException("Native timed effect-list save/load result changed.");
        JsonElement saved = root.GetProperty("effectLists"), restored = root.GetProperty("restoredEffectLists");
        if (saved.GetArrayLength() != lists.Count || restored.GetArrayLength() != lists.Count)
            throw new InvalidDataException("Native timed effect-list result count changed.");
        for (int i = 0; i < lists.Count; i++)
        {
            var list = lists[i];
            JsonElement source = saved[i], loaded = restored[i];
            string pointer = $"0x{list.Pointer:x}";
            string expected = Convert.ToHexStringLower(native.AsSpan(list.Start, list.Length));
            if (source.GetProperty("dataPointer").GetString() != pointer || source.GetProperty("sourceHandle").GetString() != $"0x{list.SourceHandle:x}" ||
                source.GetProperty("count").GetInt32() != list.Count || source.GetProperty("capacity").GetInt32() != list.Capacity ||
                source.GetProperty("serializedBytes").GetInt32() != list.Length || source.GetProperty("record").GetString() != expected)
                throw new InvalidDataException($"Native {pointer} timed effect-list save evidence changed.");
            byte[] restoredRecord = Convert.FromHexString(loaded.GetProperty("record").GetString()!);
            if (loaded.GetProperty("dataPointer").GetString() != pointer || loaded.GetProperty("count").GetInt32() != list.Count ||
                loaded.GetProperty("capacity").GetInt32() < list.Count || restoredRecord.Length != list.Length ||
                BinaryPrimitives.ReadUInt16LittleEndian(restoredRecord) != list.Count ||
                !restoredRecord.AsSpan(4).SequenceEqual(native.AsSpan(list.Start + 4, list.Length - 4)))
                throw new InvalidDataException($"Native {pointer} timed effect-list restore evidence changed.");
        }
    }
}
