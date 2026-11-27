using System.Security.Cryptography;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningSessionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        var pages = new OpeningGameSession(games[0], [45, 45, 45, 45]); pages.PresentStoryPage(7); pages.PresentStoryPage(10);
        if (pages.Snapshot().Story?.Id != 7 || pages.CloseStory().Story?.Id != 10 || pages.CloseStory().Story is not null)
            throw new InvalidDataException("Queued native story pages were lost or reordered.");
        CheckStartingShortcut(games[0]);
        CheckPartOneEnding(games[0]);
        CheckCleanStartClockDeterminism(games[0]);
        CheckLiveOpeningShopScene(games[0]);
        CheckPublicRetailEventDispatch(games[0]);
        CheckObjectFreeListSurvivesWorldConstruction(games[0]);
        CheckCleanStartDungeonRoundTrip(games[0]);
        CheckQueuedStairDispatch(games[0]);
        CheckAlternateMovementInputs(games[0]);
        CheckKnownWaterPotion(games[0]);
        EndingRefusalRestoresState(games[0]);
        RuneRefusalRestoresPlayerInput(games[0]);
        RefusedInputRestoresStoryQueue(games[0]);
        RuneRefusalRestoresInventoryCommands(games[0]);
        RuneRefusalRestoresCastingCommands(games[0]);
        RuneRefusalRestoresAnimationContinuation(games[0]);
        RuneRefusalRestoresSpellChoice(games[0]);
        uint seed = 0x12345678; int steps = 0, filtered = 0;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        while (steps < 4096)
        {
            seed = unchecked(1664525 * seed + 1013904223); ushort action = (ushort)(1 + (seed >> 8) % 8);
            var position = session.Snapshot();
            var target = MovementRules.GetBoundedDestination(action, new(position.X, position.Y), 27, 28, 0)!.Value.Position;
            if ((session.Data[0xce2 + (target.Y * 64 + target.X) * 3 + 1] & 1) != 0) { filtered++; continue; }
            session.Move(action);
            hash.AppendData(session.Data.Slice(0x4d1c, 4)); hash.AppendData(session.Data.Slice(0x3cfa, 4));
            hash.AppendData(session.Data.Slice(0x4c52, 7)); hash.AppendData(session.Data.Slice(0x4cfc, 8));
            hash.AppendData(session.Data.Slice(0xce2, 28 * 64 * 3)); steps++;
        }
        Require(filtered == 69 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "bb2e038250d8b4f6d0df70a20230fb71cf8d230ddddd82529ec15e9590ea95d8", "Opening session differs from full native initialization/world/movement/scheduler replay.");
        var originalObjects = OpeningSceneRecovery.Read(games[0]).Objects.ToDictionary(obj => obj.Index, obj => obj.State);
        var signs = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        seed = 0x12345678; steps = 0; filtered = 0; int displayed = 0;
        Span<byte> length = stackalloc byte[2];
        while (steps < 4096)
        {
            seed = unchecked(1664525 * seed + 1013904223); ushort action = (ushort)(1 + (seed >> 8) % 8);
            var snapshot = signs.Snapshot();
            var destination = MovementRules.GetBoundedDestination(action, new(snapshot.X, snapshot.Y), 27, 28, 0)!.Value.Position;
            int cell = 0xce2 + (destination.Y * 64 + destination.X) * 3;
            if ((signs.Data[cell + 1] & 1) != 0 && originalObjects[signs.Data[cell + 2]][5] >> 2 != 8) { filtered++; continue; }
            var state = signs.Move(action);
            hash.AppendData(signs.Data.Slice(0x4d1c, 4)); hash.AppendData(signs.Data.Slice(0x3cfa, 4));
            hash.AppendData(signs.Data.Slice(0x4c52, 7)); hash.AppendData(signs.Data.Slice(0x4cfc, 8));
            hash.AppendData(signs.Data.Slice(0xce2, 28 * 64 * 3));
            bool message = state.Message == "The door to the farm is locked.";
            BinaryPrimitives.WriteUInt16LittleEndian(length, message ? (ushort)1 : (ushort)0); hash.AppendData(length);
            if (message)
            {
                byte[] text = Encoding.Latin1.GetBytes(state.Message); displayed++;
                BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)text.Length); hash.AppendData(length); hash.AppendData(text);
            }
            steps++;
        }
        Require(filtered == 53 && displayed > 0 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "cb9b95f92ef8ad021223867eac0fc5e1d913a44b1f2932d18de83af58ee00412",
            "Opening persistent-message replay differs from original instructions.");
        Require(OpeningMessageRecovery.Read(games[0])[0x36c] == "The door to the farm is locked.", "Original opening text changed.");
        var guarded = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        var before = guarded.Data.ToArray(); int rejected = 0;
        foreach (ushort action in new ushort[] { 0, 11 }) { try { guarded.Move(action); } catch (ArgumentOutOfRangeException) { rejected++; } }
        Require(rejected == 2 && guarded.Data.SequenceEqual(before), "Unsupported command changed session.");
        SpentHighwayEventIsRepeatable(games[0]);
        UnsupportedGroundItemRefusesBeforeMovement(games[0]);
        OpeningTempleOffersRecoveredHealingServices(games[0]);
        TempleExitRefusalRestoresModalState(games[0]);
        OccupiedGeneratedStairUsesEncounterPath(games[0]);
        CheckAmuletWeightEquipment(games[0]);
        CheckGeneralEquipmentSlots(games[0]);
        CheckImmediateEquipmentCallbacks(games[0]);
        CheckEquipmentResistanceCallbacks(games[0]);
        CheckScheduledEquipmentExpiry(games[0]);
        Console.WriteLine("PASS episode-one opening session: 4,096 sequential commands match complete original initialization/world/movement/time execution; three clean-start seeds reach the first dungeon, return to town, reach a merchandise shop, buy an item and survive a fresh-process save/reload; queued action10 matches direct down-stair movement, native story pages queue in callback order, Part One Save As success/failure/retry/continue paths match the traced ending, spent highway markers are passable, unsupported ground items refuse before movement, and occupied generated stairs run the encounter in place.");
    }

    static void CheckPublicRetailEventDispatch(NeImage image)
    {
        foreach (byte kind in new byte[] { 16, 17, 18, 12, 6 })
        foreach (bool blocked in new[] { false, true })
        {
            var session = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040,
                timeProvider: CleanStartClock());
            session.MovePlayerInput(6); session.MovePlayerInput(7);
            var origin = session.Snapshot();
            int cell = 0xce2 + (origin.Y * 64 + origin.X - 1) * 3;
            byte index = session.Data[cell + 2];
            Require(index != 0, "Retail event test lost its original merchant tile.");
            session.MapObject(index)[5] = (byte)(kind << 2);
            ItemStore.Put(session.Data, 0x508, blocked ? (ushort)1 : (ushort)0);
            byte[] descriptors = session.Data.Slice(0x522, 112).ToArray();
            Require(session.Supports(7), "Recovered retail/default event was not advertised.");
            var opened = session.MovePlayerInput(7);
            if (kind == 12 || blocked)
            {
                Require(opened.Merchant is null && session.Data.Slice(0x522, 112).SequenceEqual(descriptors),
                    "Native default/blocked event created merchant stock or a title.");
                if (kind != 12)
                    Require(opened.Message == "The charge around you prevents entry!" && opened.X == origin.X && opened.Y == origin.Y,
                        "Blocked retail entry lost its notice or native return step.");
                continue;
            }
            ushort shop = kind == 6 ? (ushort)3 : (ushort)(kind - 11);
            Require(opened.Merchant?.Type == shop && opened.Merchant.Stock.Length == (shop == 3 ? 0 : shop == 5 ? 12 : shop == 6 ? 18 : 15),
                "Town retail event selected the wrong stock operation.");
            Require(session.Data[0x4eb6] == 2, "Retail entry did not enter inventory phase.");
            var closed = session.CloseMerchant();
            Require(closed.Merchant is null && closed.X == origin.X && closed.Y == origin.Y,
                "Retail closure did not restore the entry position.");
        }
    }

    static void CheckLiveOpeningShopScene(NeImage image)
    {
        var session = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040,
            timeProvider: CleanStartClock());
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.MovePlayerInput(action);
        Require(session.Snapshot().Merchant is not null, "The opening-scene shop route did not open its merchant.");
        session.CloseMerchant();
        var scene = session.Scene();
        Require(scene.Scene.Width == 27 && scene.Scene.Height == 28 && scene.Operations.Count > 0 &&
            scene.Operations.Any(draw => draw.Kind == 2),
            "The live fixed-area merchant scene did not compose its map and actor/item overlays.");
        Console.WriteLine($"PASS live opening merchant scene: {scene.Operations.Count} semantic draws with actor/item overlays.");
    }

    static void OpeningTempleOffersRecoveredHealingServices(NeImage image)
    {
        var templeAnimationClock = new MutableClock(DateTimeOffset.UnixEpoch);
        var session = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040,
            timeProvider: CleanStartClock(), animationTimeProvider: templeAnimationClock);
        ItemStore.Put(session.Data, 0x4cfc, unchecked((ushort)(ItemStore.Word(session.Data, 0x4cfe) - 10)));
        for (int i = 0; i < 4; i++) session.MovePlayerInput(5);
        Require(session.Snapshot() is { Area: 0, X: 13, Y: 21 }, "The opening cabin event test did not reach the native event approach.");
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } endingPath)
        {
            string path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(endingPath))!, "temple-healing.sav");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, session.EncodeApplicationSave());
        }
        uint beforeEntryClock = session.Snapshot().Clock;
        var opened = session.MovePlayerInput(5);
        Require(opened.Clock == beforeEntryClock && ItemStore.Word(session.Data, 0xcc2) == 0xcc,
            "Temple entry advanced time or omitted the original dialog selection before Exit.");
        Require(opened.Church is { Name: "Temple of Odin", Services.Length: 12 } && opened.Church.Services[0] == new ChurchServiceView(0xcc, "Heal Minor Wounds", 500) &&
                opened.Church.Services.Single(service => service.Id == 0xd0) is { Enabled: true, Price: 2500 } &&
                opened.Church.Services.Single(service => service.Id == 0xd1) is { Enabled: false, Price: 1800 } &&
                opened.Church.Services.Single(service => service.Id == 0xd2) is { Enabled: true, Price: 1000 },
            "The native temple dialog did not expose its recovered healing choices.");
        byte[] beforeModalSave = session.Data.ToArray();
        try { session.EncodeApplicationSave(); throw new InvalidDataException("A native modal temple dialog was saved as if it were closed."); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Close the temple", StringComparison.Ordinal)) { }
        Require(session.Data.SequenceEqual(beforeModalSave) && session.Snapshot().Church is not null,
            "Refusing a save during the temple modal changed the session or closed the dialog.");
        ushort beforeHealth = unchecked((ushort)opened.Health); uint beforeWallet = opened.Wallet;
        var healed = session.UseChurchService(0xcc);
        var pendingHealing = healed.Casting ?? throw new InvalidDataException("Temple healing omitted its native2470 animation.");
        byte[] pendingHealingData = session.Data.ToArray();
        try { session.CloseChurch(); throw new InvalidDataException("The temple closed during a pending healing callback."); }
        catch (ArgumentException) { }
        try { session.UseChurchService(0xcc); throw new InvalidDataException("A pending healing callback charged twice."); }
        catch (ArgumentException) { }
        Require(session.Data.SequenceEqual(pendingHealingData) && session.Snapshot().Casting?.Id == pendingHealing.Id,
            "An unrelated temple command changed the pending healing state.");
        templeAnimationClock.Advance(TimeSpan.FromSeconds(1));
        healed = session.AdvanceCast(pendingHealing.Id, pendingHealing.Sequence);
        byte[] completedHealingData = session.Data.ToArray();
        session.AdvanceCast(pendingHealing.Id, pendingHealing.Sequence);
        Require(session.Data.SequenceEqual(completedHealingData), "A retried healing frame charged or applied its callback twice.");
        Require(healed.Church is not null && healed.Health > beforeHealth && healed.Wallet == beforeWallet - 500,
            "The temple's minor-wounds service did not charge and heal while keeping the native dialog open.");
        uint walletWithoutPoison = healed.Wallet;
        try { session.UseChurchService(0xd1); throw new InvalidDataException("The disabled poison service accepted an unpoisoned character."); }
        catch (ArgumentException) { }
        Require(session.Snapshot().Wallet == walletWithoutPoison,
            "A disabled poison service changed the player's funds.");
        Require(session.CloseChurch().Church is null, "The temple dialog did not close through its native exit action.");

        foreach (ushort drain in new ushort[] { 1, 3, 0x7fff, 0x8000, 0x8001, 0xffff })
        {
            var drained = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
            ItemStore.Put32(drained.Data, 0x4c62, 5000);
            for (int i = 0; i < 4; i++) drained.MovePlayerInput(5);
            ItemStore.Put(drained.Data, 0x4cfc, 0x7ff0); ItemStore.Put(drained.Data, 0x4cfe, 0x8000);
            ItemStore.Put(drained.Data, 0x4d2a, drain);
            drained.MovePlayerInput(5);
            var drainedDialog = drained.Snapshot();
            Require(drainedDialog.Church?.Services.Length == 12 &&
                    drainedDialog.Church.Services.Single(service => service.Id == 0xd7) is { Enabled: true, Price: 3000 },
                $"The temple did not enable drained-hit-point restoration for DS:4d2a={drain:x4}.");
            ushort delta = unchecked((ushort)-drain);
            ushort expectedHealth = unchecked((ushort)(0x7ff0 + delta)), expectedMaximum = unchecked((ushort)(0x8000 + delta));
            uint drainedClock = drainedDialog.Clock, drainedRandom = ItemStore.Read32(drained.Data, 0x4eb2);
            var restoredHealth = drained.UseChurchService(0xd7);
            Require(restoredHealth.Health == unchecked((short)expectedHealth) && restoredHealth.MaximumHealth == unchecked((short)expectedMaximum) &&
                    ItemStore.Word(drained.Data, 0x4d2a) == 0 &&
                    restoredHealth.Wallet + restoredHealth.Bank == drainedDialog.Wallet + drainedDialog.Bank - 3000 && restoredHealth.Clock == drainedClock &&
                    ItemStore.Read32(drained.Data, 0x4eb2) == drainedRandom && restoredHealth.Message == "" &&
                    restoredHealth.Church?.Services.Single(service => service.Id == 0xd7).Enabled == false,
                $"The temple's type10 restoration differed at DS:4d2a={drain:x4}: hp={restoredHealth.Health}/{restoredHealth.MaximumHealth}, expected={unchecked((short)expectedHealth)}/{unchecked((short)expectedMaximum)}.");
            try { drained.UseChurchService(0xd7); throw new InvalidDataException("The temple charged for hit-point restoration when no drain remained."); }
            catch (ArgumentException) { }
            Require(drained.Snapshot().Wallet + drained.Snapshot().Bank == restoredHealth.Wallet + restoredHealth.Bank,
                "Unavailable drained-hit-point restoration changed the player's funds.");
            Require(drained.CloseChurch().Church is null, "The drained-hit-point service did not leave the temple open for exit.");
        }

        var unaffordable = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
        for (int i = 0; i < 4; i++) unaffordable.MovePlayerInput(5);
        ItemStore.Put(unaffordable.Data, 0x4d2a, unchecked((ushort)-3));
        unaffordable.MovePlayerInput(5);
        var unaffordableDialog = unaffordable.Snapshot();
        byte[] unaffordableBefore = unaffordable.Data.ToArray();
        ItemStore.Put(unaffordableBefore, 0xcc2, 0xd7); // Native radio selection precedes the funds check.
        var refusedRestoration = unaffordable.UseChurchService(0xd7);
        Require(refusedRestoration.Message == OriginalTextRecovery.Read(image, 599) &&
                unaffordable.Data.SequenceEqual(unaffordableBefore) &&
                refusedRestoration.Wallet + refusedRestoration.Bank == unaffordableDialog.Wallet + unaffordableDialog.Bank,
            "Insufficient funds partially applied drained-hit-point restoration.");
        unaffordable.CloseChurch();

        var poisonAnimationClock = new MutableClock(DateTimeOffset.UnixEpoch);
        var poison = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock(),
            animationTimeProvider: poisonAnimationClock);
        var poisonItems = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(poison)!;
        byte[] poisonData = poison.Data.ToArray();
        TimedDamageQueue.Insert(poisonData, poisonItems, TimedDamageQueue.SlowPointer, new(8, TimedDamageQueue.Damage32, 1, 2, 3));
        TimedDamageQueue.Insert(poisonData, poisonItems, TimedDamageQueue.SlowPointer, new(5, 0x90, 0, 0, 0));
        TimedDamageQueue.Insert(poisonData, poisonItems, TimedDamageQueue.FastPointer, new(3, TimedDamageQueue.Damage32, 4, 5, 6));
        poisonData.CopyTo(poison.Data);
        ItemStore.Put32(poison.Data, 0x4c62, 5000);
        for (int i = 0; i < 4; i++) poison.MovePlayerInput(5);
        var poisonDialog = poison.MovePlayerInput(5);
        Require(poisonDialog.Church?.Services.Single(service => service.Id == 0xd1).Enabled == true,
            "Native poison-list records did not enable Neutralize Poison.");
        ushort slowHandle = ItemStore.Word(poison.Data, TimedDamageQueue.SlowPointer);
        var poisonResult = poison.UseChurchService(0xd1);
        var poisonAnimation = poisonResult.Casting ?? throw new InvalidDataException("Temple poison cure omitted native2470.");
        Require(TimedDamageQueue.ContainsType(poison.Data, poisonItems, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32),
            "Temple poison cure applied before its animation returned.");
        poisonAnimationClock.Advance(TimeSpan.FromSeconds(1));
        poisonResult = poison.AdvanceCast(poisonAnimation.Id, poisonAnimation.Sequence);
        Require(poisonResult.Message == OriginalTextRecovery.Read(image, 900) && poisonResult.Wallet + poisonResult.Bank == 4700 &&
                TimedDamageQueue.ContainsType(poison.Data, poisonItems, TimedDamageQueue.SlowPointer, 0x90) &&
                !TimedDamageQueue.ContainsType(poison.Data, poisonItems, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32) &&
                ItemStore.Word(poison.Data, TimedDamageQueue.SlowPointer) == slowHandle &&
                ItemStore.Word(poison.Data, TimedDamageQueue.FastPointer) == 0 && poisonResult.Church?.Services.Single(service => service.Id == 0xd1).Enabled == true,
            "Neutralize Poison did not preserve the original initialized control availability while clearing poison.");

        var rune = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
        for (int i = 0; i < 4; i++) rune.MovePlayerInput(5);
        var runeDialog = rune.MovePlayerInput(5);
        uint randomBeforeRune = ItemStore.Read32(rune.Data, 0x4eb2);
        var expectedRuneRoll = OriginalRandomRules.Next(randomBeforeRune, 2);
        var runeResult = rune.UseChurchService(0xd2);
        var runeEffect = new TimedEffect(ItemStore.Word(rune.Data, 0x4e1e), ItemStore.Word(rune.Data, 0x4e20),
            ItemStore.Word(rune.Data, 0x4e22), ItemStore.Word(rune.Data, 0x4e24), ItemStore.Word(rune.Data, 0x4e26));
        Require(runeDialog.Church?.Services.Single(service => service.Id == 0xd2).Enabled == true &&
                runeResult.Message == OriginalTextRecovery.Read(image, 0x2b3) && runeResult.Wallet == 500 &&
                ItemStore.Read32(rune.Data, 0x4eb2) == expectedRuneRoll.State && ItemStore.Word(rune.Data, 0x508) == 1 &&
                runeEffect == new TimedEffect((ushort)(expectedRuneRoll.Value + 1), 127, 0, 0, 0),
            "Rune of Return service did not charge, consume the native RNG roll, set its flag and insert the native effect.");

        var restoration = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
        byte[] damaged = restoration.Data.ToArray();
        PlayerAttributeEffects.Apply(damaged, image, 1, -4, flags: 4);
        PlayerAttributeEffects.Apply(damaged, image, 1, -3, flags: 2);
        damaged.CopyTo(restoration.Data);
        ItemStore.Put32(restoration.Data, 0x4c62, 5000);
        for (int i = 0; i < 4; i++) restoration.MovePlayerInput(5);
        var restorationDialog = restoration.MovePlayerInput(5);
        Require(restorationDialog.Church?.Services.Single(service => service.Id == 0xd4) is { Enabled: true, Price: 3000 } &&
                restorationDialog.Church.Services.Single(service => service.Id == 0xd3).Enabled == false,
            "Temple attribute-restoration availability did not follow the native modifier gates.");
        var restored = restoration.UseChurchService(0xd4);
        Require(unchecked((sbyte)restoration.Data[0x4cf1]) == 0 && unchecked((sbyte)restoration.Data[0x4cf5]) == 0 &&
                restoration.Data[0x4ced] == 45 && restored.Wallet + restored.Bank == 3500 && restored.Church is not null,
            "The temple's restore-intelligence service did not clear both modifiers, charge 3000 and keep the dialog open.");
        Require(restoration.CloseChurch().Church is null, "The attribute-restoration temple dialog did not close.");

        var temporary = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
        byte[] temporaryData = temporary.Data.ToArray();
        PlayerAttributeEffects.Apply(temporaryData, image, 1, -3, flags: 2);
        temporaryData.CopyTo(temporary.Data);
        ItemStore.Put32(temporary.Data, 0x4c62, 5000);
        for (int i = 0; i < 4; i++) temporary.MovePlayerInput(5);
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } confirmationPath)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(confirmationPath))!, "temple-confirmation.sav"), temporary.EncodeApplicationSave());
        temporary.MovePlayerInput(5);
        byte[] beforeQuestion = temporary.Data.ToArray();
        ItemStore.Put(beforeQuestion, 0xcc2, 0xd4);
        var question = temporary.UseChurchService(0xd4);
        Require(question.Church?.Confirmation?.Text == OriginalTextRecovery.Read(image, 0x3ff) && temporary.Data.SequenceEqual(beforeQuestion),
            "Temporary restoration must ask before payment, attribute changes or elapsed time.");
        try { temporary.CloseChurch(); throw new InvalidDataException("Temple closed during confirmation."); }
        catch (ArgumentException) { }
        try { temporary.EncodeApplicationSave(); throw new InvalidDataException("Temple saved during confirmation."); }
        catch (NotSupportedException) { }
        var declined = temporary.ResolveChurchServiceConfirmation(false);
        Require(declined.Church?.Confirmation is null && temporary.Data.SequenceEqual(beforeQuestion) &&
            declined.Church!.Services.Single(service => service.Id == 0xd4).Enabled, "Declining restoration changed payment, attributes or availability.");
        temporary.UseChurchService(0xd4);
        var accepted = temporary.ResolveChurchServiceConfirmation(true);
        Require(temporary.Data[0x4cf5] == 0 && accepted.Wallet + accepted.Bank == declined.Wallet + declined.Bank - 3000 &&
            !accepted.Church!.Services.Single(service => service.Id == 0xd4).Enabled, "Confirmed restoration did not charge once and disable its service.");
        try { temporary.ResolveChurchServiceConfirmation(true); throw new InvalidDataException("Temple charged a duplicate confirmation."); }
        catch (ArgumentException) { }
        temporary.CloseChurch();

        string removeCursePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/remove-curse-spell-cast-episode-1.json.gz"));
        using var removeCurseFile = File.OpenRead(removeCursePath); using var removeCurseZip = new GZipStream(removeCurseFile, CompressionMode.Decompress);
        using var removeCurseOracle = JsonDocument.Parse(removeCurseZip);
        JsonElement removeCurseTrace = removeCurseOracle.RootElement.GetProperty("traces")[0];
        ushort nativeTarget = removeCurseTrace.GetProperty("setup").GetProperty("selectedHandle").GetUInt16();
        byte[] cursedRecord = Convert.FromHexString(removeCurseTrace.GetProperty("before").GetProperty("records").GetProperty(nativeTarget.ToString()).GetString()!);
        (OpeningGameSession Session, ItemStore Items, ushort Cursed, ushort Plain, OpeningSnapshot Dialog) PrepareCurseService(bool funds, bool addPlain)
        {
            var targetSession = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
            ItemStore.Put32(targetSession.Data, 0x4c62, funds ? 6000u : 0u);
            var targetItems = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(targetSession)!;
            ushort cursed = targetItems.Allocate(cursedRecord.ToArray());
            ushort originalWeapon = targetItems.PlayerSlot(2), pack = targetItems.PlayerSlot(13);
            targetItems.Remove(targetItems.PlayerHandle, originalWeapon);
            Require(targetItems.Append(pack, originalWeapon) && targetItems.InsertPlayer(2, cursed),
                "Remove Curse preparation failed to equip its native cursed weapon.");
            ushort plain = 0;
            if (addPlain)
            {
                byte[] ordinary = cursedRecord.ToArray(); ordinary[9] = 1;
                plain = targetItems.Allocate(ordinary);
                Require(targetItems.Append(pack, plain), "Remove Curse preparation failed to pack its ordinary weapon.");
            }
            for (int i = 0; i < 4; i++) targetSession.MovePlayerInput(5);
            if (funds && addPlain && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } cursePath)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(cursePath))!, "temple-remove-curse.sav"), targetSession.EncodeApplicationSave());
            var dialog = targetSession.MovePlayerInput(5);
            return (targetSession, targetItems, cursed, plain, dialog);
        }
        var (curseCancel, cancelItems, cancelCursed, plainTarget, cancelDialog) = PrepareCurseService(true, true);
        uint curseRandom = ItemStore.Read32(curseCancel.Data, 0x4eb2); uint curseClock = cancelDialog.Clock;
        var paidSelection = curseCancel.UseChurchService(0xd0);
        ItemView[] selectedTargets = paidSelection.Church?.RemoveCurseTargets ?? [];
        Require(paidSelection.Church is { SelectingRemoveCurseTarget: true } &&
                selectedTargets.Any(item => item.Handle == cancelCursed && item.Name.StartsWith("Weapon: ", StringComparison.Ordinal)) &&
                !selectedTargets.Select(item => item.Handle).Contains(plainTarget) &&
                paidSelection.Wallet + paidSelection.Bank == 5000 && ItemStore.Word(curseCancel.Data, 0x3d66) == 25,
            $"Remove Curse did not charge before opening the native item selector over carried inventory: church={paidSelection.Church?.SelectingRemoveCurseTarget}, targets=[{string.Join(',', selectedTargets.Select(item => $"{item.Handle:x4}:{item.Name}"))}], expected=[{cancelCursed:x4}], wallet={paidSelection.Wallet}+{paidSelection.Bank}.");
        byte[] beforeSelectorSave = curseCancel.Data.ToArray();
        try { curseCancel.EncodeApplicationSave(); throw new InvalidDataException("A pending native Remove Curse selector was saved."); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Close the temple", StringComparison.Ordinal)) { }
        Require(curseCancel.Data.SequenceEqual(beforeSelectorSave) && curseCancel.Snapshot().Church?.SelectingRemoveCurseTarget == true,
            "Refusing a save during Remove Curse selection changed its payment or modal state.");
        try { curseCancel.ResolveChurchRemoveCurseTarget(0xffff); throw new InvalidDataException("The temple accepted an item outside carried inventory."); }
        catch (ArgumentException) { }
        Require(curseCancel.Snapshot().Church?.SelectingRemoveCurseTarget == true && curseCancel.Snapshot().Wallet + curseCancel.Snapshot().Bank == 5000,
            "A refused target cleared the selector or rolled back the native service payment.");
        try { curseCancel.ResolveChurchRemoveCurseTarget(plainTarget); throw new InvalidDataException("The temple accepted an ordinary item excluded by mode25."); }
        catch (ArgumentException) { }
        Require(curseCancel.Data.SequenceEqual(beforeSelectorSave) && cancelItems.Record(plainTarget)[9] == 1,
            "Rejecting an ordinary item changed the paid selector state.");
        try { curseCancel.CloseChurch(); throw new InvalidDataException("The temple closed during its nested selector."); }
        catch (ArgumentException) { }
        var cancelled = curseCancel.ResolveChurchRemoveCurseTarget(null);
        Require(!cancelled.Church!.SelectingRemoveCurseTarget && cancelled.Wallet + cancelled.Bank == 5000 &&
                cancelled.Clock == curseClock && ItemStore.Read32(curseCancel.Data, 0x4eb2) == curseRandom &&
                ItemStore.Word(curseCancel.Data, 0x3d66) == 0,
            "Cancelling Remove Curse refunded its fee, changed time/RNG or retained selector mode25.");
        var repeated = curseCancel.UseChurchService(0xd0);
        Require(repeated.Church!.SelectingRemoveCurseTarget && repeated.Wallet + repeated.Bank == 2500 &&
                ItemStore.Word(curseCancel.Data, 0x3d66) == 25,
            "Repeating Remove Curse did not charge again and reopen mode25.");
        curseCancel.ResolveChurchRemoveCurseTarget(cancelCursed);
        curseCancel.CloseChurch();
        Require(curseCancel.EncodeApplicationSave().Length > 0, "Resolved Remove Curse did not permit the Temple's normal close/save flow.");

        var (curseApply, applyItems, applyTarget, _, applyDialog) = PrepareCurseService(true, false);
        var applyPaid = curseApply.UseChurchService(0xd0);
        curseApply.ResolveChurchRemoveCurseTarget(null, submit: true);
        var keepSelecting = curseApply.ResolveChurchRemoveCurseTarget(null, proceed: false);
        Require(keepSelecting.SelectionConfirmation is null && keepSelecting.Church?.SelectingRemoveCurseTarget == true &&
            keepSelecting.Wallet + keepSelecting.Bank == applyPaid.Wallet + applyPaid.Bank && keepSelecting.Clock == applyPaid.Clock,
            "Declining Temple selector exit changed the paid service or ended selection.");
        var appliedCurse = curseApply.ResolveChurchRemoveCurseTarget(applyTarget);
        Require(applyPaid.Church?.SelectingRemoveCurseTarget == true && applyItems.Record(applyTarget)[9] == 7 &&
                appliedCurse.Wallet + appliedCurse.Bank == 5000 && appliedCurse.Clock == applyDialog.Clock &&
                ItemStore.Read32(curseApply.Data, 0x4eb2) == curseRandom && ItemStore.Word(curseApply.Data, 0x3d66) == 0,
            "The native Remove Curse item selection did not apply its flag mask without time or RNG cost.");

        foreach (bool empty in new[] { false, true })
        {
            var (exitSession, exitItems, exitTarget, _, _) = PrepareCurseService(true, false);
            if (empty) exitItems.Record(exitTarget)[9] |= 2;
            byte originalFlags = exitItems.Record(exitTarget)[9];
            var paid = exitSession.UseChurchService(0xd0);
            Require(paid.Church!.RemoveCurseTargets!.Length == (empty ? 0 : 1), "Temple exit-question target preparation differs.");
            string Gameplay() => JsonSerializer.Serialize(TurnStepDriver.ExportState(exitSession));
            string unchanged = Gameplay();
            var exitQuestion = exitSession.ResolveChurchRemoveCurseTarget(null, submit: true);
            Require(exitQuestion.SelectionConfirmation is { Title: "Castle", Text: "Really exit with no object selected?" } &&
                exitQuestion.SelectionConfirmation.Text == OriginalTextRecovery.Read(image, 0x37b) &&
                exitQuestion.Church?.SelectingRemoveCurseTarget == true && Gameplay() == unchanged,
                "Temple unselected OK did not retain the paid selector and open its original question.");
            string questionState = JsonSerializer.Serialize(exitSession.Snapshot());
            void Refuse(Action action)
            {
                bool rejected = false;
                try { action(); } catch (ArgumentException) { rejected = true; } catch (NotSupportedException) { rejected = true; }
                Require(rejected && Gameplay() == unchanged && JsonSerializer.Serialize(exitSession.Snapshot()) == questionState,
                    "Input bypassed a Temple selector question or changed its pending state.");
            }
            Refuse(() => exitSession.ResolveChurchRemoveCurseTarget(exitTarget));
            Refuse(() => exitSession.ResolveChurchRemoveCurseTarget(null));
            Refuse(() => exitSession.ResolveChurchRemoveCurseTarget(null, submit: true));
            Refuse(() => exitSession.ResolveChurchRemoveCurseTarget(exitTarget, proceed: true));
            Refuse(() => exitSession.UseChurchService(0xd0));
            Refuse(() => exitSession.CloseChurch());
            Refuse(() => exitSession.Move(1));
            Refuse(() => exitSession.EncodeApplicationSave());
            var no = exitSession.ResolveChurchRemoveCurseTarget(null, proceed: false);
            Require(no.SelectionConfirmation is null && no.Church?.SelectingRemoveCurseTarget == true && Gameplay() == unchanged &&
                ItemStore.Word(exitSession.Data, 0x3d66) == 25, "Temple selector No resumed its caller or changed selector mode/payment.");
            exitSession.ResolveChurchRemoveCurseTarget(null, submit: true);
            var yes = exitSession.ResolveChurchRemoveCurseTarget(null, proceed: true);
            Require(yes.SelectionConfirmation is null && yes.Church?.SelectingRemoveCurseTarget == false &&
                yes.Wallet + yes.Bank == paid.Wallet + paid.Bank && yes.Clock == paid.Clock && yes.Mana == paid.Mana &&
                exitItems.Record(exitTarget)[9] == originalFlags && ItemStore.Word(exitSession.Data, 0x3d66) == 0,
                "Temple selector Yes refunded/repeated payment, changed the item or retained selector mode.");
            unchanged = Gameplay(); questionState = JsonSerializer.Serialize(exitSession.Snapshot());
            Refuse(() => exitSession.ResolveChurchRemoveCurseTarget(null, proceed: true));
            exitSession.CloseChurch();
            Require(exitSession.EncodeApplicationSave().Length > 0, "Confirmed selector exit did not permit Temple close/save.");
        }

        var (insufficientCurse, _, _, _, insufficientDialog) = PrepareCurseService(false, false);
        var insufficientResult = insufficientCurse.UseChurchService(0xd0);
        Require(insufficientResult.Message == OriginalTextRecovery.Read(image, 599) && !insufficientResult.Church!.SelectingRemoveCurseTarget &&
                insufficientResult.Wallet + insufficientResult.Bank == insufficientDialog.Wallet + insufficientDialog.Bank,
            "Insufficient funds opened Remove Curse selection or changed the wallet.");

        var blocked = new OpeningGameSession(image, [72, 45, 72, 41], randomSeed: 0x10203040, timeProvider: CleanStartClock());
        for (int i = 0; i < 4; i++) blocked.MovePlayerInput(5);
        ItemStore.Put(blocked.Data, 0x508, 1);
        Require(ItemStore.Word(blocked.Data, 0x508) == 1, "The charged-entry test did not install the native charge flag.");
        var refused = blocked.MovePlayerInput(5);
        Require(refused is { Church: null, Message: "The charge around you prevents entry!" },
            $"The native temple entry refusal under the charge effect did not match its original message: '{refused.Message}' at ({refused.X},{refused.Y}), flag={ItemStore.Word(blocked.Data, 0x508)}.");
    }

    static void CheckQueuedStairDispatch(NeImage image)
    {
        OpeningGameSession CreateAtDownStair()
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678,
                timeProvider: new FixedClock(new DateTimeOffset(1993, 8, 7, 14, 22, 9, TimeSpan.Zero)));
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0);
            int link = 0x3d86 + 3 * 36 + 12 + 2 * 4;
            session.Data[0x4d1c] = session.Data[0x4d1e] = session.Data[link];
            session.Data[0x4d1d] = session.Data[0x4d1f] = session.Data[link + 1];
            session.Data[0x4eb6] = 1;
            return session;
        }

        var direct = CreateAtDownStair(); var queued = CreateAtDownStair();
        ushort viewWidth = ItemStore.Word(direct.Data, 0x495e), viewHeight = ItemStore.Word(direct.Data, 0x4d68);
        OpeningSnapshot expected = direct.Move(10), actual = queued.RunQueuedMovement(10);
        Require(expected.Area == 4 && actual.Area == expected.Area && actual.X == expected.X && actual.Y == expected.Y &&
                actual.Clock == expected.Clock && actual.Message == expected.Message && direct.Data.SequenceEqual(queued.Data) &&
                ItemStore.Word(direct.Data, 0x495e) == viewWidth && ItemStore.Word(direct.Data, 0x4d68) == viewHeight,
            "Queued action10 did not use the shared down-stair transition.");
        Require(direct.ItemRecords.Count == queued.ItemRecords.Count && direct.ItemRecords.All(pair =>
                queued.ItemRecords.TryGetValue(pair.Key, out var record) && pair.Value.SequenceEqual(record)) &&
                direct.ObjectHandles.Count == queued.ObjectHandles.Count && direct.ObjectHandles.All(pair =>
                    queued.ObjectHandles.TryGetValue(pair.Key, out ushort handle) && handle == pair.Value &&
                    direct.MapObject(pair.Key).SequenceEqual(queued.MapObject(pair.Key))),
            "Queued action10 stair transition changed the logical heap differently from direct movement.");
    }

    static void CheckObjectFreeListSurvivesWorldConstruction(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        ushort freeHandle = session.NextHandle;
        ItemStore.Put(session.Data, 0x4960, freeHandle);
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var currentLevels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var levels = new LevelWorld(currentLevels.World, items, image, session.ObjectHandles);
        Require(levels.FreeObjectHandle == freeHandle && session.ObjectHandles.All(pair =>
                ItemStore.Word(session.Data, 0x4960 + pair.Key * 2) == pair.Value),
            "World construction discarded the native map-object free-list head.");
    }

    static void CheckCleanStartDungeonRoundTrip(NeImage image)
    {
        foreach (uint seed in new uint[] { 0x10203040, 0x87654321, 0xdeadbeef })
        {
            byte[] attributes = seed == 0x10203040 ? [72, 45, 72, 41] : [45, 45, 45, 45];
            var session = new OpeningGameSession(image, attributes, randomSeed: seed, timeProvider: CleanStartClock());
            OpeningSnapshot Move(ushort action) => session.MovePlayerInput(action);
            for (int step = 0; step < 17; step++) Move(1);
            Require(session.Snapshot() is { Area: 1, X: 10, Y: 39 }, "A clean character did not reach town through the cabin connection.");

            // Cardinal action codes 1, 3, 5, 7 walk from town spawn to the original level-two connector.
            foreach (ushort action in Enumerable.Repeat((ushort)1, 32)
                         .Concat(new ushort[] { 3, 3, 1 })
                         .Concat(Enumerable.Repeat((ushort)3, 6))
                         .Concat(new ushort[] { 1 })
                         .Concat(Enumerable.Repeat((ushort)3, 4))
                         .Concat(new ushort[] { 1, 3, 3 })
                         .Concat(Enumerable.Repeat((ushort)1, 4)))
                Move(action);

            OpeningSnapshot entered = session.Snapshot();
            Require(entered is { Area: 2, X: 24, Y: 39 }, "Normal town movement did not enter the first dungeon floor.");
            byte[] save = session.EncodeApplicationSave();
            var restored = OpeningGameSession.RestoreApplicationSave(image, save, seed ^ 0xa5a5a5a5, CleanStartClock());
            OpeningSnapshot resumed = restored.Snapshot();
            Require(resumed is { Area: 2, X: 24, Y: 39 } && resumed.Clock == entered.Clock &&
                    resumed.Health == entered.Health && resumed.Mana == entered.Mana &&
                    resumed.Bag.Select(item => item.Name).SequenceEqual(entered.Bag.Select(item => item.Name)),
                "A fresh-process save round trip did not preserve the clean-start dungeon state.");
            if (seed == 0x10203040)
            {
                restored = OpeningGameSession.RestoreApplicationSave(image, save, seed ^ 0xa5a5a5a5, CleanStartClock());
            }
            restored.MovePlayerInput(1);
            OpeningSnapshot returned = restored.MovePlayerInput(5);
            Require(returned is { Area: 1, X: 24, Y: 0 }, "Normal movement did not return from the first dungeon to town after reload.");

            foreach (ushort action in FindConnectionRoute(image, restored)) returned = restored.MovePlayerInput(action);
            Require(returned.Area == 0, "Normal movement did not follow the town connection back to the opening area.");
            foreach (ushort action in FindMerchantRoute(image, restored)) returned = restored.MovePlayerInput(action);
            MerchantView merchant = returned.Merchant ?? throw new InvalidDataException("The town connection route did not reach the working shop.");
            ItemView purchase = merchant.Stock.FirstOrDefault(item => item.Price > 0 && item.Price <= returned.Wallet)
                ?? throw new InvalidDataException($"The post-dungeon shop has no affordable listed item (type {merchant.Type}, wallet {returned.Wallet}, stock prices {string.Join(',', merchant.Stock.Select(item => item.Price))}).");
            uint walletBeforePurchase = returned.Wallet;
            int stockBeforePurchase = merchant.Stock.Length;
            restored.Buy(purchase.Handle);
            returned = restored.ResolvePurchase(true);
            Require(returned.Bag.Any(item => item.Handle == purchase.Handle) && returned.Wallet == walletBeforePurchase - purchase.Price &&
                    returned.Merchant?.Stock.Length == stockBeforePurchase - 1,
                "The post-dungeon shop purchase did not update inventory, wallet and stock.");
            if (seed == 0x10203040)
            {
                ItemView nextPurchase = returned.Merchant!.Stock.FirstOrDefault(item => item.Price > 0 && item.Price <= returned.Wallet)
                    ?? throw new InvalidDataException("The merchant target-callback case has no second affordable item.");
                byte previousY = restored.Data[0x4d1e], previousX = restored.Data[0x4d1f];
                ItemStore.Put(restored.Data, 0x4de0, 1); ItemStore.Put(restored.Data, 0x4de2, 0x69);
                ItemStore.Put(restored.Data, 0x4de4, 3); ItemStore.Put(restored.Data, 0x4de6, 0); ItemStore.Put(restored.Data, 0x4de8, 0);
                restored.Data[0x4c56] = 11; restored.Data[0x4c57] = 4; restored.Data[0x4c58] = 0;
                restored.Buy(nextPurchase.Handle);
                returned = restored.ResolvePurchase(true);
                Require(returned.Merchant is null && returned.Casting is { Phase: "target", SpellIndex: 3 } &&
                        returned.X == previousX && returned.Y == previousY && restored.Data[0x4eb6] == 1 &&
                        ItemStore.Word(restored.Data, 0x32c) == 0 && returned.Bag.Any(item => item.Handle == nextPurchase.Handle) &&
                        returned.Wallet == walletBeforePurchase - purchase.Price - nextPurchase.Price,
                    $"The phase-two target callback differs: merchant={returned.Merchant?.Type.ToString() ?? "closed"}, casting={returned.Casting?.Phase ?? "none"}/{returned.Casting?.SpellIndex}, position={returned.X},{returned.Y} expected={previousX},{previousY}, phase={restored.Data[0x4eb6]}, queued={ItemStore.Word(restored.Data, 0x32c)}, effect={ItemStore.Word(restored.Data, 0x4de0)}/{ItemStore.Word(restored.Data, 0x4de2)}/{ItemStore.Word(restored.Data, 0x4de4)}, clock={returned.Clock}, bag={returned.Bag.Any(item => item.Handle == nextPurchase.Handle)}, wallet={returned.Wallet} expected={walletBeforePurchase - purchase.Price - nextPurchase.Price}.");
                continue;
            }
            else restored.CloseMerchant();
            var afterShop = OpeningGameSession.RestoreApplicationSave(image, restored.EncodeApplicationSave(), seed ^ 0x5a5a5a5a, CleanStartClock());
            OpeningSnapshot reloaded = afterShop.Snapshot();
            Require(reloaded.Area == 0 && reloaded.Bag.Select(item => item.Name).SequenceEqual(returned.Bag.Select(item => item.Name)) &&
                    reloaded.Wallet == returned.Wallet && reloaded.Clock == restored.Snapshot().Clock,
                "A fresh-process save round trip did not preserve the post-shop state.");
        }
    }

    static void CheckAlternateMovementInputs(NeImage image)
    {
        var clock = new FixedClock(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));
        for (ushort direction = 1; direction <= 8; direction++)
        {
            var ordinary = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678, timeProvider: clock);
            var alternate = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678, timeProvider: clock);
            OpeningSnapshot expected = ordinary.MovePlayerInput(direction);
            OpeningSnapshot actual = alternate.MovePlayerInput((ushort)(direction + 42));
            Require(ordinary.Data.SequenceEqual(alternate.Data) &&
                    (expected.X, expected.Y, expected.Clock, expected.Health, expected.Mana, expected.Area, expected.Message) ==
                    (actual.X, actual.Y, actual.Clock, actual.Health, actual.Mana, actual.Area, actual.Message),
                $"Native alternate movement input {direction + 42} diverged from direction {direction}.");
        }
    }

    internal static OpeningGameSession CreateCleanStartFloorSession(NeImage image, uint seed,
        byte[] attributes, ushort difficulty, ushort floor)
    {
        if (floor is < 3 or > 5 || difficulty > 3) throw new ArgumentOutOfRangeException(nameof(floor));
        var session = new OpeningGameSession(image, attributes, randomSeed: seed, timeProvider: CleanStartClock());
        ItemStore.Put(session.Data, 0x4c60, difficulty);
        void Move(ushort action)
        {
            OpeningSnapshot state = session.MovePlayerInput(action);
            while (state.SpellChoice is { } choice) state = session.ChooseSpell(choice.Choices[0].Index);
        }
        for (int step = 0; step < 17; step++) Move(1);
        foreach (ushort action in Enumerable.Repeat((ushort)1, 32)
                     .Concat(new ushort[] { 3, 3, 1 })
                     .Concat(Enumerable.Repeat((ushort)3, 6))
                     .Concat(new ushort[] { 1 })
                     .Concat(Enumerable.Repeat((ushort)3, 4))
                     .Concat(new ushort[] { 1, 3, 3 })
                     .Concat(Enumerable.Repeat((ushort)1, 4)))
            Move(action);
        Require(session.Snapshot().Area == 2, "Clean-start native-comparison route missed the first dungeon floor.");
        DriveCleanStartToFloor(image, session, floor);
        return session;
    }

    static void TempleExitRefusalRestoresModalState(NeImage image)
    {
        var session = new OpeningGameSession(image, [72, 45, 72, 41], timeProvider: CleanStartClock());
        for (int i = 0; i < 5; i++) session.MovePlayerInput(5);
        Require(session.Snapshot().Church is not null, "Temple rollback test did not enter the original dialog.");
        session.Data[0x4c56] = 11; session.Data[0x4c57] = 4; session.Data[0x4c58] = 9;
        ItemStore.Put32(session.Data, 0x3cfa, ItemStore.Read32(session.Data, 0x3cfa) / 600 * 600 + 590);
        for (int i = 0; i < 5; i++) ItemStore.Put(session.Data, 0x4e1e + i * 2, i switch { 0 => 1, 1 => 127, _ => 0 });
        DeclareIncompleteRuneCache(session.Data);
        byte[] before = session.Data.ToArray();
        var records = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort next = session.NextHandle;
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        object? cost = typeof(OpeningGameSession).GetField("churchEntryBaseCost", fields)!.GetValue(session);
        object? enabled = typeof(OpeningGameSession).GetField("churchEnabledServices", fields)!.GetValue(session);
        NotSupportedException? refusal = null;
        try { session.CloseChurch(); } catch (NotSupportedException error) { refusal = error; }
        Require(refusal?.Message.Contains("Rune of Return selected a floor without a resolved cache payload") == true &&
            session.Data.SequenceEqual(before) && next == session.NextHandle &&
            records.Count == session.ItemRecords.Count && records.All(pair => session.ItemRecords[pair.Key].SequenceEqual(pair.Value)) &&
            session.Snapshot().Church is not null &&
            Equals(cost, typeof(OpeningGameSession).GetField("churchEntryBaseCost", fields)!.GetValue(session)) &&
            Equals(enabled, typeof(OpeningGameSession).GetField("churchEnabledServices", fields)!.GetValue(session)),
            "Refused Temple Exit lost its modal, deferred cost, controls, heap or scheduler state.");
        ItemStore.Put(session.Data, 0x3d8c + 3 * 36, 0);
        ItemStore.Put(session.Data, 0x4e1e, 0);
        Require(session.CloseChurch().Church is null && session.EncodeApplicationSave().Length != 0,
            "Temple Exit retry did not retain its deferred continuation and save flow.");
    }

    static void CheckStartingShortcut(NeImage image)
    {
        for (int choice = 0; choice < 6; choice++)
        {
            var session = new OpeningGameSession(image, [45,45,45,45], startingSpell: choice, timeProvider: CleanStartClock());
            Require(ItemStore.Word(session.Data, 0x81a) == 1 && ItemStore.Word(session.Data, 0x81c) == choice,
                "Native10a8:0000/1e5c starting spell must publish its first shortcut and count together.");
            ushort name = StartingSpellRecovery.ReadChoices(image)[choice].NameId;
            Require(session.Snapshot().Message == ProgressionTextRecovery.Read(image, new(ExperienceCall.LearnMessage, name)),
                "Original starting spell choice must retain its learned-spell notice.");
            for (int slot = 1; slot < 10; slot++)
                Require(ItemStore.Word(session.Data, 0x81c + slot * 2) == ushort.MaxValue, "Starting shortcut left an extra menu entry.");
            string notice = session.Snapshot().Message;
            try { session.OpenContainer(ushort.MaxValue); throw new InvalidDataException("Invalid first container command was accepted."); }
            catch (ArgumentException) { }
            Require(session.Snapshot().Message == notice, "Rejected first command lost the pending starting notice.");
            Require(session.OpenSpellMenu().Message.Length == 0, "First successful command retained the startup notice.");
            session.CloseSpellMenu();
            var loaded = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider: CleanStartClock());
            Require(ItemStore.Word(loaded.Data, 0x81a) == 1 && ItemStore.Word(loaded.Data, 0x81c) == choice, "Native load must rebuild the saved shortcut count.");
        }
    }

    static TimeProvider CleanStartClock() => new FixedClock(new DateTimeOffset(1993, 8, 7, 14, 22, 9, TimeSpan.Zero));

    static void CheckCleanStartClockDeterminism(NeImage image)
    {
        var firstClock = new FixedClock(new DateTimeOffset(1993, 8, 7, 14, 22, 9, TimeSpan.Zero));
        var secondClock = new FixedClock(new DateTimeOffset(2026, 11, 9, 23, 58, 41, TimeSpan.Zero));
        OpeningGameSession Create(TimeProvider wallClock)
        {
            DateTimeOffset wallNow = wallClock.GetUtcNow();
            var cleanStartClock = CleanStartClock();
            var session = new OpeningGameSession(image, [62, 55, 60, 53], randomSeed: 0x13579bdf, timeProvider: cleanStartClock);
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0);
            Require(wallNow == wallClock.GetUtcNow() && cleanStartClock is FixedClock pinned && pinned.Reads > 0,
                "The clean-start builder did not pin generation to its fixed clock instead of the caller's wall clock.");
            return session;
        }
        var first = Create(firstClock); var second = Create(secondClock);
        Require(firstClock.Reads > 0 && secondClock.Reads > 0 && first.Data.SequenceEqual(second.Data) &&
                first.ItemRecords.Count == second.ItemRecords.Count &&
                first.ItemRecords.All(pair => second.ItemRecords.TryGetValue(pair.Key, out var record) && pair.Value.SequenceEqual(record)) &&
                first.ObjectHandles.Count == second.ObjectHandles.Count && first.ObjectHandles.All(pair =>
                    second.ObjectHandles.TryGetValue(pair.Key, out ushort handle) && handle == pair.Value &&
                    first.MapObject(pair.Key).SequenceEqual(second.MapObject(pair.Key))),
            "Same-seed clean-start generation changed or stopped using its injected fixed wall-clock providers.");
    }

    static void DriveCleanStartToFloor(NeImage image, OpeningGameSession session, ushort floor)
    {
        int encounters = 0, steps = 0;
        while (session.Snapshot().Area < floor)
        {
            Require(++steps <= 4096, $"Clean-start route exceeded its action budget before floor{floor}.");
            var (route, stairAction) = FindDownStairRoute(image, session);
            bool fought = false;
            foreach (ushort action in route)
            {
                OpeningSnapshot beforeStep = session.Snapshot();
                MapPosition target = MovementRules.GetBoundedDestination(action,
                    new(beforeStep.X, beforeStep.Y), (short)ItemStore.Word(session.Data, 0x482),
                    (short)ItemStore.Word(session.Data, 0x480), 0)!.Value.Position;
                int targetCell = 0xce2 + (target.Y * 64 + target.X) * 3;
                if (session.Data[targetCell] == 0x10)
                {
                    OpeningSnapshot opened = session.InteractDoor(11, target.X, target.Y);
                    while (opened.SpellChoice is { } choice)
                        opened = session.ChooseSpell(choice.Choices[0].Index);
                }
                OpeningSnapshot afterStep = session.MovePlayerInput(action);
                while (afterStep.SpellChoice is { } choice)
                    afterStep = session.ChooseSpell(choice.Choices[0].Index);
                if (afterStep.X == beforeStep.X && afterStep.Y == beforeStep.Y && afterStep.Clock != beforeStep.Clock)
                {
                    fought = true;
                    Require(++encounters <= 128, $"Clean-start route exceeded encounter budget on floor{session.Snapshot().Area}.");
                    break;
                }
            }
            if (fought) continue;
            OpeningSnapshot beforeStair = session.Snapshot();
            OpeningSnapshot entered = session.MovePlayerInput(stairAction);
            while (entered.SpellChoice is { } choice)
                entered = session.ChooseSpell(choice.Choices[0].Index);
            if (entered.Area == beforeStair.Area && entered.Clock != beforeStair.Clock)
            {
                Require(++encounters <= 128, $"Clean-start route exceeded encounter budget on floor{beforeStair.Area}.");
                continue;
            }
            Require(entered.Area == beforeStair.Area + 1 && entered.Area <= floor,
                $"Clean-start stair route entered floor{entered.Area} from floor{beforeStair.Area}, expected floor{beforeStair.Area + 1}.");
        }
        Require(session.Snapshot().Area == floor, $"Clean-start route passed target floor{floor}.");
    }

    static (ushort[] Route, ushort StairAction) FindDownStairRoute(NeImage image, OpeningGameSession session)
    {
        ushort area = session.Snapshot().Area;
        int metadata = 0x3d86 + area * 36 + 12;
        var destinations = new Dictionary<MapPosition, ushort>();
        for (int index = 0; index < 6; index++)
        {
            int offset = metadata + index * 4;
            ushort level = session.Data[offset + 2];
            if (level <= area) continue;
            byte x = session.Data[offset + 1], y = session.Data[offset];
            int cell = 0xce2 + (y * 64 + x) * 3;
            ushort action = session.Data[cell] == 18 ? (ushort)9 : session.Data[cell] == 19 ? (ushort)10 : (ushort)0;
            if (action != 0) destinations[new MapPosition(x, y)] = action;
        }
        if (destinations.Count == 0) throw new InvalidDataException($"Clean-start area{area} has no encoded down-stair connection.");

        byte[] graphics = image.Data(image.Segments[20]);
        byte[] definitions = new byte[256], categories = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            definitions[i] = graphics[0x10e + i * 4]; categories[i] = graphics[0x10f + i * 4];
        }
        short width = (short)ItemStore.Word(session.Data, 0x482), height = (short)ItemStore.Word(session.Data, 0x480);
        MapPosition start = new(session.Snapshot().X, session.Snapshot().Y);
        var queue = new Queue<MapPosition>(); queue.Enqueue(start);
        var previous = new Dictionary<MapPosition, (MapPosition Parent, ushort Action)> { [start] = (start, 0) };
        MapPosition? found = null;
        while (queue.TryDequeue(out MapPosition current) && found is null)
        {
        for (ushort action = 1; action <= 8; action++)
        {
            MapPosition next = MovementRules.GetBoundedDestination(action, current, width, height, 0)!.Value.Position;
            if (next == current || previous.ContainsKey(next)) continue;
            int offset = 0xce2 + (next.Y * 64 + next.X) * 3;
            byte index = session.Data[offset + 2]; byte[]? mapObject = index == 0 ? null : session.MapObject(index).ToArray();
            ushort? first = mapObject is null ? null : ItemStore.Word(mapObject, 0);
            ushort? second = mapObject is null ? null : ItemStore.Word(mapObject, 2);
            PlayerStep step = PlayerStepRules.Evaluate(action, current, width, height, session.Data[offset],
                session.Data[offset + 1], index, first, second,
                session.Data[0xce2 + (current.Y * 64 + current.X) * 3 + 1], 0,
                ItemStore.Word(session.Data, 0x332), ItemStore.Word(session.Data, 0xb2), definitions, categories,
                session.Data.Slice(0x4037, 256));
            bool openableDoor = session.Data[offset] == 0x10 && first.GetValueOrDefault() == 0;
            if (!destinations.ContainsKey(next) && step.Route is not (PlayerStepRoute.Commit or PlayerStepRoute.Encounter) && !openableDoor) continue;
            previous[next] = (current, action);
            if (destinations.ContainsKey(next)) { found = next; break; }
            queue.Enqueue(next);
        }
        }
        if (found is not MapPosition target) throw new InvalidDataException($"No public movement route reaches a down stair from clean-start area{area}.");
        List<ushort> route = [];
        while (target != start)
        {
            var link = previous[target]; route.Add(link.Action); target = link.Parent;
        }
        route.Reverse();
        return (route.ToArray(), destinations[found.Value]);
    }

    static ushort[] FindConnectionRoute(NeImage image, OpeningGameSession session)
        => FindWorldRoute(image, session, merchant: false);

    static ushort[] FindMerchantRoute(NeImage image, OpeningGameSession session)
        => FindWorldRoute(image, session, merchant: true);

    static ushort[] FindWorldRoute(NeImage image, OpeningGameSession session, bool merchant)
    {
        var graphics = image.Data(image.Segments[20]);
        byte[] definitions = new byte[256], categories = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            definitions[i] = graphics[0x10e + i * 4];
            categories[i] = graphics[0x10f + i * 4];
        }
        short width = (short)ItemStore.Word(session.Data, 0x482), height = (short)ItemStore.Word(session.Data, 0x480);
        ReadOnlySpan<byte> dynamicAppearances = session.Data.Slice(0x4037, 256);
        var start = new MapPosition(session.Snapshot().X, session.Snapshot().Y);
        var queue = new Queue<MapPosition>();
        var previous = new Dictionary<MapPosition, (MapPosition Parent, ushort Action)> { [start] = (start, 0) };
        queue.Enqueue(start);
        MapPosition? destination = null;
        while (queue.TryDequeue(out var current) && destination is null)
        for (ushort action = 1; action <= 8; action++)
        {
            var next = MovementRules.GetBoundedDestination(action, current, width, height, 0)!.Value.Position;
            if (next == current || previous.ContainsKey(next)) continue;
            int offset = 0xce2 + (next.Y * 64 + next.X) * 3;
            byte terrain = session.Data[offset], flags = session.Data[offset + 1], index = session.Data[offset + 2];
            byte[]? mapObject = index == 0 ? null : session.MapObject(index).ToArray();
            bool target = mapObject is not null && (merchant
                ? ((mapObject[5] >> 2) is 3 or 4 or 15) || categories[terrain] == 11 && (mapObject[4] & 0x7f) == 12
                : mapObject[5] >> 2 == 7);
            if (mapObject is not null && !target) continue;
            ushort? first = mapObject is null ? null : ItemStore.Word(mapObject, 0);
            ushort? second = mapObject is null ? null : ItemStore.Word(mapObject, 2);
            var step = PlayerStepRules.Evaluate(action, current, width, height, terrain, flags, index, first, second,
                session.Data[(0xce2 + (current.Y * 64 + current.X) * 3) + 1], 0,
                ItemStore.Word(session.Data, 0x332), ItemStore.Word(session.Data, 0xb2), definitions, categories, dynamicAppearances);
            if (step.Route != PlayerStepRoute.Commit) continue;
            previous[next] = (current, action);
            if (target) { destination = next; break; }
            queue.Enqueue(next);
        }
        if (destination is not MapPosition found) throw new InvalidDataException($"No reachable {(merchant ? "merchant" : "area connection")} is present in the current town state.");
        List<ushort> route = [];
        while (found != start)
        {
            var link = previous[found]; route.Add(link.Action); found = link.Parent;
        }
        route.Reverse();
        return route.ToArray();
    }

    static void CheckAmuletWeightEquipment(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        uint random = 0;
        byte[] amulet = EffectItemFactoryRules.Create(new(64, 1, 5, 3), ItemDataRecovery.ReadBuilderSegment(image), ref random);
        Require(amulet[0] == 5 && amulet[1] == 1 && (ItemStore.Word(amulet, 12) & 0x3ff) == 57,
            "Original kind-five subtype-one amulet does not carry the type57 effect.");
        string oraclePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/merchant-session-amulet-oracle-episode-1.json"));
        using JsonDocument oracle = JsonDocument.Parse(File.ReadAllText(oraclePath));
        JsonElement states = oracle.RootElement.GetProperty("amuletStates");
        Require(Convert.ToHexStringLower(amulet) == states[0].GetProperty("item").GetString() &&
                states[0].GetProperty("weight").GetUInt32() - states[1].GetProperty("weight").GetUInt32() == 20_000 &&
                states[1].GetProperty("bagContains").GetBoolean(),
            "Managed factory record or equip/remove weight delta differs from the native end-to-end route.");
        ushort handle = items.Allocate(amulet);
        Require(items.Append(items.PlayerSlot(13), handle), "Could not prepare the amulet equipment test.");
        uint originalWeight = ItemStore.Read32(items.Record(items.PlayerHandle), 12);
        OpeningSnapshot equipped = session.Equip(handle);
        Require(equipped.Equipment.Single(slot => slot.Slot == 10) is { Label: "Amulet", Handle: var amuletHandle, CanRemove: false } &&
                amuletHandle == handle && ItemStore.Read32(items.Record(items.PlayerHandle), 12) == unchecked(originalWeight + 20_000) &&
                equipped.Message.Contains("You feel burdened", StringComparison.Ordinal),
            "Factory-produced cursed amulet did not equip and apply its native weight effect.");
        items.Record(handle)[9] = (byte)((items.Record(handle)[9] & ~4) | 2);
        OpeningSnapshot removed = session.Unequip(10);
        Require(removed.Equipment.Single(slot => slot.Slot == 10).Handle == 0 &&
                ItemStore.Read32(items.Record(items.PlayerHandle), 12) == originalWeight &&
                removed.Bag.Any(item => item.Handle == handle) && removed.Message.Contains("You feel lighter", StringComparison.Ordinal),
            "Amulet removal did not reverse its native weight effect.");
    }
    static void CheckScheduledEquipmentExpiry(NeImage image)
    {
        ushort[] scheduledTypes = [.. Enumerable.Range(1, 7).Select(value => (ushort)value), 10, 11, 12, 13, 14, 25, 26,
            .. Enumerable.Range(35, 5).Select(value => (ushort)value), 56, 57, 58, 60, 61, 62, 63, 64,
            70, 71, 72, 73, 92, 93, 95, 102, 127];
        foreach (ushort effectType in scheduledTypes)
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
            uint random = 0;
            byte[] weapon = EffectItemFactoryRules.Create(new(64, 1, 5, 3), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            weapon[8] = 3; weapon[9] &= 0xf9; weapon[10] = 1;
            ItemStore.Put(weapon, 12, (ushort)(0x8c00 | effectType)); ItemStore.Put(weapon, 14, 150 * 4);
            ItemStore.Put(weapon, 16, effectType == 3 ? (ushort)0xfffa : effectType == 127 ? (ushort)0 : effectType == 102 ? (ushort)0xffff : (ushort)0x9876);
            ItemStore.Put(weapon, 18, effectType is 102 or 127 ? (ushort)0 : (ushort)0x1234);
            ItemStore.Put(weapon, 20, effectType is 102 or 127 ? (ushort)0 : (ushort)0xabcd);
            ushort handle = items.Allocate(weapon);
            Require(items.Append(items.PlayerSlot(13), handle), "Could not prepare scheduled equipment test.");
            session.Equip(handle);
            Require(ItemStore.Word(session.Data, 0x4e1e) != 0 && ItemStore.Word(session.Data, 0x4e20) == effectType &&
                ItemStore.Word(session.Data, 0x4d26) == 0, "Equipping scheduled combat equipment did not enqueue its native expiry record.");
            session.Unequip(10);
            ushort queue = ItemStore.Word(session.Data, 0x4ce6);
            Require(queue != 0, "Removing scheduled combat equipment did not retain pending native expiry storage.");
            byte[] pending = items.Record(queue);
            Require(ItemStore.Word(pending, 0) == 1 && ItemStore.Word(pending, 6) == effectType &&
                ItemStore.Word(session.Data, 0x4d26) == 0,
                "Equipping and removing scheduled combat equipment did not preserve the second native expiry record.");
        }
    }
    static void CheckImmediateEquipmentCallbacks(NeImage image)
    {
        foreach (ushort effectType in new ushort[] { 1, 2, 3, 4, 5, 6, 7, 13, 14, 25, 26, 56 })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
            uint random = 0;
            byte[] accessory = EffectItemFactoryRules.Create(new(64, 1, 5, 3), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            accessory[8] = 3; accessory[9] &= 0xf9; accessory[10] = 1;
            ItemStore.Put(accessory, 12, (ushort)(0xc00 | effectType));
            ItemStore.Put(accessory, 16, effectType is >= 1 and <= 7 ? (ushort)2 : effectType == 14 ? (ushort)0x48 : effectType == 56 ? (ushort)0x22 : (ushort)0x3210);
            ItemStore.Put(accessory, 18, effectType is >= 1 and <= 7 ? (ushort)4 : (ushort)0x1234); ItemStore.Put(accessory, 20, 0xabcd);
            if (effectType == 56) ItemStore.Put(session.Data, 0x4d0e, 0x1357);
            int immediateOffset = effectType switch { 1 => 0x4d10, 2 => 0x4d12, 3 => 0x4d0e, >= 4 and <= 7 => 0x4cf0 + (effectType - 4), _ => 0 };
            ushort priorImmediate = immediateOffset == 0 ? (ushort)0 : ItemStore.Word(session.Data, immediateOffset);
            ushort handle = items.Allocate(accessory);
            Require(items.Append(items.PlayerSlot(13), handle), "Could not prepare immediate equipment test.");
            session.Equip(handle);
            if (effectType is >= 1 and <= 7)
                Require(ItemStore.Word(session.Data, immediateOffset) == unchecked((ushort)(priorImmediate + 2)), $"Immediate player effect {effectType} equip differs from native.");
            else if (effectType == 13)
                Require(ItemStore.Word(session.Data, 0x90) == 0xabcd && ItemStore.Word(session.Data, 0x92) == 0x1234 && ItemStore.Word(session.Data, 0x94) == 0x3210,
                    "Immediate attack descriptor equip differs from native.");
            else if (effectType == 14)
                Require(ItemStore.Word(session.Data, 0x4d26) == 1 && ItemStore.Word(session.Data, 0x4d70) == 0x48,
                    "Immediate conditional combat row equip differs from native.");
            else if (effectType == 25) Require(ItemStore.Word(session.Data, 0x4d26) == 3, "Immediate combat preset equip differs from native.");
            else if (effectType == 26) Require(ItemStore.Word(session.Data, 0x4d26) == 1, "Immediate combat callback equip differs from native.");
            else Require(ItemStore.Word(session.Data, 0x4d0e) == 0x1379, "Immediate defense delta equip differs from native.");
            session.Unequip(10);
            if (effectType is >= 1 and <= 7)
                Require(ItemStore.Word(session.Data, immediateOffset) == priorImmediate, $"Immediate player effect {effectType} removal differs from native.");
            else if (effectType == 13)
                Require(ItemStore.Word(session.Data, 0x90) == 2 && ItemStore.Word(session.Data, 0x92) == 1 && ItemStore.Word(session.Data, 0x94) == 0,
                    "Immediate attack descriptor removal differs from native.");
            else if (effectType is 14 or 25 or 26) Require(ItemStore.Word(session.Data, 0x4d26) == 0, "Immediate combat bonus removal differs from native.");
            else Require(ItemStore.Word(session.Data, 0x4d0e) == 0x1357, "Immediate defense delta removal differs from native.");
        }
    }
    static void CheckEquipmentResistanceCallbacks(NeImage image)
    {
        var indexes = new Dictionary<ushort, int>(Enumerable.Range(35, 11).ToDictionary(type => (ushort)type, type => type - 35))
        { [61] = 16, [63] = 19, [70] = 15, [71] = 18, [72] = 17, [73] = 20, [93] = 21 };
        ushort[] messages = CombatDataRecovery.ReadResistanceMessages(image);
        foreach (var (effectType, index) in indexes)
        {
            // 1080:146c emits notices for indexes 0..6 and 21 in this matrix;
            // the remaining cases update the resistance word silently.
            string Notice(bool activating) => index <= 6
                ? PlayerExpiryQueue.FormatNotice(image, new(1, messages[4 + index], 0x354,
                    activating ? (ushort)0x35f : (ushort)0x35e, 0, 0))
                : index == 21 ? OriginalTextRecovery.Read(image, messages[activating ? 3 : 14]) : "";
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
            for (int slot = 0; slot < 22; slot++) ItemStore.Put(session.Data, 0x4918 + slot * 2, 0);
            uint random = 0;
            byte[] accessory = EffectItemFactoryRules.Create(new(64, 1, 5, 3), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            accessory[8] = 3; accessory[9] &= 0xf9; accessory[10] = 1;
            ItemStore.Put(accessory, 12, (ushort)(0xc00 | effectType)); ItemStore.Put(accessory, 16, 1);
            ushort handle = items.Allocate(accessory);
            Require(items.Append(items.PlayerSlot(13), handle), "Could not prepare resistance equipment test.");
            OpeningSnapshot equipped = session.Equip(handle);
            Require(ItemStore.Word(session.Data, 0x4918 + index * 2) == 1 && equipped.Message == Notice(true),
                $"Equipment resistance callback {effectType} did not apply its native delta and notice.");
            OpeningSnapshot removed = session.Unequip(10);
            Require(ItemStore.Word(session.Data, 0x4918 + index * 2) == 0 && removed.Message == Notice(false),
                $"Equipment resistance callback {effectType} did not reverse its native delta and notice.");
        }
    }
    static void CheckGeneralEquipmentSlots(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        uint random = 0x12345678;
        byte[] NewItem(byte kind, byte subtype)
        {
            if (kind == 15) return ContainerFactoryRules.CreateEmpty(new(32, subtype, kind, 3), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            if (kind is 13 or 14) return EffectItemFactoryRules.Create(new(2, subtype, kind, 3), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            byte[] item = new byte[22]; item[0] = kind; item[1] = subtype; item[8] = 3; item[9] = 1; return item;
        }
        ushort Add(byte kind, byte subtype)
        {
            ushort handle = items.Allocate(NewItem(kind, subtype));
            Require(items.Append(items.PlayerSlot(13), handle), "Could not prepare general equipment slot test.");
            return handle;
        }
        ushort ring1 = Add(13, 0), ring2 = Add(13, 1), boots = Add(14, 0), belt = Add(15, 1);
        Require(session.Snapshot().Bag.Where(item => item.Handle == ring1 || item.Handle == ring2 || item.Handle == boots || item.Handle == belt)
                    .All(item => item.CanEquip), "Recovered rings, boots and belt were not exposed as equipable bag items.");
        session.Equip(ring1); session.Equip(ring2); session.Equip(boots); session.Equip(belt);
        var equipped = session.Snapshot().Equipment;
        Require(equipped.Single(slot => slot.Slot == 3).Handle == ring1 && equipped.Single(slot => slot.Slot == 8).Handle == ring2 &&
                equipped.Single(slot => slot.Slot == 9).Handle == boots && equipped.Single(slot => slot.Slot == 4) is { Label: "Belt", Handle: var beltHandle } && beltHandle == belt,
            "Recovered equipment kind-to-slot routing differs from the native item transfer table.");
        session.Unequip(3); session.Unequip(8); session.Unequip(9); session.Unequip(4);
        Require(session.Snapshot().Equipment.Where(slot => slot.Slot is 3 or 4 or 8 or 9).All(slot => slot.Handle == 0) &&
                session.Snapshot().Bag.Select(item => item.Handle).ToHashSet().IsSupersetOf([ring1, ring2, boots, belt]),
            "Recovered ring, boot or belt could not be removed and returned to the bag.");
    }
    static void CheckKnownWaterPotion(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        uint random = 0;
        byte[] water = ConsumableItemFactoryRules.Create(new(64, 0, 1, 0), ItemDataRecovery.ReadBuilderSegment(image), StartingSpellRecovery.ReadTable(image), ref random);
        water[9] = 2;
        ushort handle = items.Allocate(water);
        Require(items.Append(items.PlayerSlot(13), handle) && session.SupportsBagComposition(handle),
            "A factory-produced known Water potion is not admitted for use.");
        uint clock = ItemStore.Read32(session.Data, 0x3cfa), rng = ItemStore.Read32(session.Data, 0x4eb2);
        OpeningSnapshot used = session.UseBagComposition(handle);
        Require(used.Message == OriginalTextRecovery.Read(image, 0x13c) && !used.Bag.Any(item => item.Handle == handle) &&
                ItemStore.Read32(session.Data, 0x3cfa) == unchecked(clock + 100) && ItemStore.Read32(session.Data, 0x4eb2) == rng &&
                (session.Data[0x3d6c] & 1) != 0,
            "Using a factory-produced known Water potion differs from the native dispatch result.");
    }
    static void CheckPartOneEnding(NeImage image)
    {
        var saved = new OpeningGameSession(image, [45, 45, 45, 45]); saved.PresentStoryPage(15);
        var savePending = saved.CloseStory();
        if (savePending.Story is not null || savePending.Ending?.Phase != "save" || saved.Data[0x4eb6] != 1 ||
            (saved.Data[0x4eb7] & 1) == 0 || (saved.Data[0x4d1a] & 2) == 0)
            throw new InvalidDataException("Part One page15 close did not prepare the native Save As state.");
        byte[] nativeSave = saved.EncodeApplicationSave();
        var restored = OpeningGameSession.RestoreApplicationSave(image, nativeSave, 0x12345678);
        if ((restored.Data[0x4d1a] & 2) == 0) throw new InvalidDataException("Part One ending flag was not retained in the native save stream.");
        var complete = saved.ResolvePartOneEnding(1);
        string winner = OriginalTextRecovery.Read(image, 0x2a1);
        if (complete.Ending is not null || complete.DeathReason != winner || saved.Data[0x4eb6] != 4 ||
            System.Text.Encoding.Latin1.GetString(saved.Data.Slice(0x4d8e, 80)).Split('\0')[0] != winner)
            throw new InvalidDataException("Successful Part One Save As did not apply the native completion text and phase.");

        var retry = new OpeningGameSession(image, [45, 45, 45, 45]); retry.PresentStoryPage(15); retry.CloseStory();
        var prompt = retry.ResolvePartOneEnding(0);
        if (prompt.Ending is not { Phase: "confirm" } dialog || dialog.Title != OriginalTextRecovery.Read(image, 0x157) ||
            dialog.Text != OriginalTextRecovery.Read(image, 0x34a) || retry.Data[0x4eb6] != 1)
            throw new InvalidDataException("Failed Part One Save As did not present the native last-chance prompt.");
        if (retry.ResolvePartOneEnding(7).Ending?.Phase != "save" || retry.ResolvePartOneEnding(0).Ending?.Phase != "confirm")
            throw new InvalidDataException("Part One No did not retry Save As and repeat the failed-save prompt.");
        var continueAnyway = retry.ResolvePartOneEnding(6);
        if (continueAnyway.Ending is not null || continueAnyway.DeathReason != winner || retry.Data[0x4eb6] != 4)
            throw new InvalidDataException("Part One Yes did not complete after the failed-save prompt.");

        var repeated = new OpeningGameSession(image, [45, 45, 45, 45]); repeated.Data[0x4eb7] |= 1; repeated.PresentStoryPage(15);
        if (repeated.CloseStory().Ending is not null) throw new InvalidDataException("A completed Part One page repeated Save As.");
    }
    static void SpentHighwayEventIsRepeatable(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
        levels.Enter(1, 0);
        Span<byte> data = session.Data;
        byte objectIndex = 0; int tileOffset = 0;
        for (int y = 0; y < levels.World.Height && objectIndex == 0; y++)
        for (int x = 0; x < levels.World.Width; x++)
        {
            int offset = 0xce2 + (y * 64 + x) * 3; byte index = data[offset + 2];
            if (index != 0 && levels.World.MapObjects[index][5] >> 2 == 13)
            { objectIndex = index; tileOffset = offset; break; }
        }
        Require(objectIndex != 0, "The original first-area event 13 is missing.");
        byte[] mapObject = levels.World.MapObjects[objectIndex];
        MapMessageRules.Visit(mapObject);
        Require(mapObject[5] >> 2 == 14 && (data[tileOffset + 1] & 1) != 0, "The original spent highway event was not prepared for repeat entry.");
        int targetY = (tileOffset - 0xce2) / 3 / 64, targetX = (tileOffset - 0xce2) / 3 % 64;
        int originX = targetX + 1 < levels.World.Width ? targetX + 1 : targetX - 1;
        var origin = new MapPosition((short)originX, (short)targetY);
        ushort action = (ushort)Enumerable.Range(1, 8).First(candidate =>
            MovementRules.GetBoundedDestination((ushort)candidate, origin, levels.World.Width, levels.World.Height, 0)?.Position == new MapPosition((short)targetX, (short)targetY));
        data[0x4d1c] = (byte)origin.Y; data[0x4d1d] = (byte)origin.X;
        data[0x4d1e] = (byte)origin.Y; data[0x4d1f] = (byte)origin.X;
        Require(session.Supports(action), "The spent highway marker blocked a native repeat walk.");
        var state = session.Move(action);
        Require(state.Y == targetY && state.X == targetX && state.Merchant is null && state.Message.Length == 0 && mapObject[5] >> 2 == 14,
            "The spent highway marker did not remain an inert, passable event.");
    }
    static void OccupiedGeneratedStairUsesEncounterPath(NeImage image)
    {
        var clock = new FixedClock(new DateTimeOffset(1993, 8, 7, 14, 22, 9, TimeSpan.Zero));
        var session = new OpeningGameSession(image, [45, 45, 45, 45], randomSeed: 0x12345678, timeProvider: clock);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        levels.Enter(1, 0); levels.Enter(2, 0); levels.Enter(3, 0);
        Span<byte> data = session.Data;
        int metadata = 0x3d86 + 3 * 36, y = data[metadata + 12], x = data[metadata + 13];
        int destination = 0xce2 + (y * 64 + x) * 3;
        if (data[destination] != 18 || data[destination + 2] != 0) throw new InvalidDataException("Generated up staircase is not an empty terrain18 cell.");
        byte index = 0; int source = 0; byte[]? actor = null;
        for (int cell = 0xce2; cell < 0xce2 + ItemStore.Word(data, 0x480) * 192; cell += 3)
        {
            byte candidate = data[cell + 2];
            if (candidate == 0 || !levels.World.MapObjects.TryGetValue(candidate, out var mapObject) || ItemStore.Word(mapObject, 0) == 0 || ItemStore.Word(mapObject, 2) != 0) continue;
            byte[] record = items.Record(ItemStore.Word(mapObject, 0));
            try { levels.RequireEntityMeleeSupported(record); }
            catch (NotSupportedException) { continue; }
            index = candidate; source = cell; actor = record; break;
        }
        if (actor is null) throw new InvalidDataException("No supported generated creature is available for the staircase encounter.");
        data[source + 2] = 0; data[destination + 2] = index;
        actor[22] = (byte)y; actor[23] = (byte)x; ItemStore.Put(actor, 2, 30000); ItemStore.Put(actor, 4, 30000);
        data[0x4d1c] = data[0x4d1e] = (byte)y; data[0x4d1d] = data[0x4d1f] = (byte)x;
        data[0x4eb6] = 1; ItemStore.Put(data, 0x330, 0); ItemStore.Put(data, 0x4cfc, 30000); ItemStore.Put(data, 0x4cfe, 30000);
        ItemStore.Put(data, 0x330, 1); byte[] repeated = data.ToArray();
        var cancelled = session.Move(9); repeated[0x330] = repeated[0x331] = 0;
        Require(cancelled.Message.Length == 0 && session.Data.SequenceEqual(repeated), "A repeated occupied stair failed to clear the repeat flag without another turn.");
        uint before = ItemStore.Read32(data, 0x3cfa);
        Require(session.Supports(9), "An occupied generated up stair is not admitted for its supported encounter.");
        var result = session.Move(9);
        Require(result.Area == 3 && result.X == x && result.Y == y && result.Clock > before && result.Health > 0 && result.DeathReason is null,
            "Occupied generated stair did not run the encounter turn in place.");
    }
    static void UnsupportedGroundItemRefusesBeforeMovement(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        var objects = (Dictionary<byte, byte[]>)levels.World.MapObjects;
        byte[] data = levels.World.Player.Data; ushort action = 0; int targetCell = 0;
        byte[] graphics = image.Data(image.Segments[20]); var origin = new MapPosition(data[0x4d1d], data[0x4d1c]);
        for (ushort candidate = 1; candidate <= 8; candidate++)
        {
            var target = MovementRules.GetBoundedDestination(candidate, origin, levels.World.Width, levels.World.Height, 0);
            if (target is null) continue;
            int cell = 0xce2 + (target.Value.Position.Y * 64 + target.Value.Position.X) * 3;
            if ((data[cell + 1] & 1) != 0 || data[cell + 2] != 0 || (graphics[0x10e + data[cell] * 4] & 128) == 0 || !session.Supports(candidate)) continue;
            action = candidate; targetCell = cell; break;
        }
        Require(action != 0, "Could not find a plain adjacent floor for the unsupported-name movement case.");

        ushort floor = items.CreateContainer(); byte[] unknown = new byte[12]; unknown[0] = 21;
        ushort item = items.Allocate(unknown); byte[] list = items.Record(floor);
        ItemStore.Put(list, 36, 1); ItemStore.Put(list, 43, item);
        byte index = Enumerable.Range(1, 255).Select(value => (byte)value).First(value => !objects.ContainsKey(value));
        byte[] mapObject = new byte[8]; ItemStore.Put(mapObject, 2, floor); objects.Add(index, mapObject); data[targetCell + 2] = index;
        byte[] beforeData = data.ToArray(); var beforeItems = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var beforeObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        NotSupportedException? refusal = null;
        try { session.Move(action); } catch (NotSupportedException error) { refusal = error; }
        Require(refusal?.Message == "Item naming is not recovered for kind 21.", "Unsupported floor item did not refuse with its explicit message.");
        Require(data.SequenceEqual(beforeData) && beforeItems.Count == items.Records.Count && beforeItems.All(pair => items.Records.TryGetValue(pair.Key, out var record) && record.SequenceEqual(pair.Value)) &&
            beforeObjects.Count == objects.Count && beforeObjects.All(pair => objects.TryGetValue(pair.Key, out var record) && record.SequenceEqual(pair.Value)),
            "Unsupported floor item changed movement, time, map objects or retained records.");
    }
    static void EndingRefusalRestoresState(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        session.PresentStoryPage(15); session.CloseStory();
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        ushort bagHandle = items.PlayerSlot(13); byte[] bag = items.Record(bagHandle);
        ushort count = ItemStore.Word(bag, 36), capacity = ItemStore.Word(bag, 38);
        if (count == capacity)
        {
            items.Resize(bagHandle, 40 + (capacity + 1) * 5); bag = items.Record(bagHandle);
            ItemStore.Put(bag, 38, (ushort)(capacity + 1));
        }
        byte[] unknown = new byte[12]; unknown[0] = 21;
        ushort handle = items.Allocate(unknown);
        ItemStore.Put(bag, 43 + count * 5, handle); ItemStore.Put(bag, 36, (ushort)(count + 1));
        byte[] beforeData = session.Data.ToArray();
        var beforeItems = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        NotSupportedException? refusal = null;
        try { session.ResolvePartOneEnding(1); } catch (NotSupportedException error) { refusal = error; }
        string? phase = (string?)typeof(OpeningGameSession).GetField("partOneEndingPhase", privateInstance)!.GetValue(session);
        Require(refusal?.Message == "Item naming is not recovered for kind 21." && phase == "save" &&
                session.Data.SequenceEqual(beforeData) && beforeItems.Count == items.Records.Count &&
                beforeItems.All(pair => items.Records.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)),
            "Refused ending snapshot changed the completion phase, game or heap state.");
    }

    // Deliberately incomplete test state: the native cache descriptor exists, but its
    // payload has not been restored. Exercise the existing cache validation, not a
    // refusal of an ordinary Rune expiry without a cached dungeon destination.
    static void DeclareIncompleteRuneCache(Span<byte> data) => ItemStore.Put(data, 0x3d8c + 3 * 36, 1);

    static void RuneRefusalRestoresSpellChoice(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
        levels.AwardExperienceToNextLevel(() => { levels.AdvanceTurns(100); });
        var choice = session.Snapshot().SpellChoice ?? throw new InvalidDataException("Level-up did not offer a spell choice.");
        int selected = choice.Choices[0].Index;
        session.Data[0x4c56] = 11; session.Data[0x4c57] = 4; session.Data[0x4c58] = 9;
        for (int i = 0; i < 5; i++) ItemStore.Put(session.Data, 0x4e1e + i * 2, i switch { 0 => 1, 1 => 127, _ => 0 });
        DeclareIncompleteRuneCache(session.Data);
        byte[] beforeData = session.Data.ToArray();
        var beforeItems = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        NotSupportedException? refusal = null;
        try { session.ChooseSpell(selected); } catch (NotSupportedException error) { refusal = error; }
        var pending = session.Snapshot().SpellChoice;
        Require(refusal?.Message.Contains("Rune of Return selected a floor without a resolved cache payload") == true &&
                session.Data.SequenceEqual(beforeData) && beforeItems.Count == session.ItemRecords.Count &&
                beforeItems.All(pair => session.ItemRecords.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                pending is not null && pending.Choices.Select(value => value.Index).SequenceEqual(choice.Choices.Select(value => value.Index)),
            "Refused spell choice changed game, heap or pending choices.");
        ItemStore.Put(session.Data, 0x3d8c + 3 * 36, 0);
        ItemStore.Put(session.Data, 0x4e1e, 0);
        Require(session.ChooseSpell(selected).SpellChoice is null,
            "Spell choice continuation was not restored after refusal.");
    }

    static void RuneRefusalRestoresAnimationContinuation(NeImage image)
    {
        var clock = new MutableClock(new DateTimeOffset(2020, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: clock);
        ItemStore.Put(session.Data, 0xb6, 1);
        var casting = session.CastSpell(0).Casting ?? throw new InvalidDataException("Healing animation did not start.");
        session.Data[0x4c56] = 11; session.Data[0x4c57] = 4; session.Data[0x4c58] = 9;
        for (int i = 0; i < 5; i++) ItemStore.Put(session.Data, 0x4e1e + i * 2, i switch { 0 => 1, 1 => 127, _ => 0 });
        DeclareIncompleteRuneCache(session.Data);
        byte[] beforeData = session.Data.ToArray();
        var beforeItems = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        clock.Advance(TimeSpan.FromSeconds(2));
        NotSupportedException? refusal = null;
        try { session.AdvanceCast(casting.Id, casting.Sequence); } catch (NotSupportedException error) { refusal = error; }
        var pending = session.Snapshot().Casting;
        Require(refusal?.Message.Contains("Rune of Return selected a floor without a resolved cache payload") == true &&
                session.Data.SequenceEqual(beforeData) && beforeItems.Count == session.ItemRecords.Count &&
                beforeItems.All(pair => session.ItemRecords.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                pending?.Id == casting.Id && pending.Sequence == casting.Sequence,
            "Refused animation completion changed casting, game or heap state.");
        ItemStore.Put(session.Data, 0x3d8c + 3 * 36, 0);
        ItemStore.Put(session.Data, 0x4e1e, 0);
        Require(session.AdvanceCast(casting.Id, casting.Sequence).Casting is null,
            "Animation continuation was not restored after refusal.");
    }

    static void RuneRefusalRestoresCastingCommands(NeImage image)
    {
        foreach (bool targetSpell in new[] { false, true })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: targetSpell ? 2 : 0);
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
            byte[] data = levels.World.Player.Data;
            ItemStore.Put(data, 0x4d00, 100); ItemStore.Put(data, 0x4d02, 100);
            Guid targetId = default;
            if (targetSpell)
                targetId = session.CastSpell(2).Casting?.Id ?? throw new InvalidDataException("Light did not request a target.");
            else data[0x63e + 11 * 12] = 1;
            data[0x4c56] = 11; data[0x4c57] = 4; data[0x4c58] = 9;
            for (int i = 0; i < 5; i++) ItemStore.Put(data, 0x4e1e + i * 2, i switch { 0 => 1, 1 => 127, _ => 0 });
            DeclareIncompleteRuneCache(data);
            byte[] beforeData = data.ToArray(); ushort beforeNext = items.NextHandle;
            var beforeItems = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var beforeObjects = levels.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var beforeCasting = session.Snapshot().Casting;
            NotSupportedException? refusal = null;
            try
            {
                if (targetSpell) session.TargetSpell(targetId, data[0x4d1d], data[0x4d1c]);
                else session.CastSpell(11);
            }
            catch (NotSupportedException error) { refusal = error; }
            Require(refusal?.Message.Contains("Rune of Return selected a floor without a resolved cache payload") == true,
                "Casting did not reach the incomplete described Rune cache validation.");
            var afterCasting = session.Snapshot().Casting;
            Require(session.Data.SequenceEqual(beforeData) && items.NextHandle == beforeNext &&
                    beforeItems.Count == items.Records.Count && beforeItems.All(pair => items.Records.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                    beforeObjects.Count == levels.World.MapObjects.Count && beforeObjects.All(pair => levels.World.MapObjects.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                    (beforeCasting is null ? afterCasting is null : afterCasting?.Id == beforeCasting.Id && afterCasting.Phase == beforeCasting.Phase),
                "Refused casting changed game, heap, map or casting state.");
        }
    }

    static void RuneRefusalRestoresInventoryCommands(NeImage image)
    {
        foreach (string command in new[] { "drop", "equip", "use" })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
            uint random = 0;
            byte[] item = command == "use"
                ? ConsumableItemFactoryRules.Create(new(64, 0, 1, 0), ItemDataRecovery.ReadBuilderSegment(image), StartingSpellRecovery.ReadTable(image), ref random)
                : PlainItemFactoryRules.Create(new(1, 0, 9, 0), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            ushort handle = items.Allocate(item);
            Require(items.Append(items.PlayerSlot(13), handle), "Could not prepare the inventory refusal test.");
            byte[] data = levels.World.Player.Data;
            data[0x4c56] = 11; data[0x4c57] = 4; data[0x4c58] = 9;
            for (int i = 0; i < 5; i++) ItemStore.Put(data, 0x4e1e + i * 2, i switch { 0 => 1, 1 => 127, _ => 0 });
            DeclareIncompleteRuneCache(data);
            byte[] beforeData = data.ToArray();
            ushort beforeNext = items.NextHandle;
            var beforeItems = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var beforeObjects = levels.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            NotSupportedException? refusal = null;
            try
            {
                if (command == "drop") session.Drop(handle);
                else if (command == "equip") session.Equip(handle);
                else session.UseBagComposition(handle);
            }
            catch (NotSupportedException error) { refusal = error; }
            Require(refusal?.Message.Contains("Rune of Return selected a floor without a resolved cache payload") == true,
                $"{command} did not reach the incomplete described Rune cache validation.");
            Require(session.Data.SequenceEqual(beforeData) && items.NextHandle == beforeNext &&
                    beforeItems.Count == items.Records.Count && beforeItems.All(pair => items.Records.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                    beforeObjects.Count == levels.World.MapObjects.Count && beforeObjects.All(pair => levels.World.MapObjects.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                    session.Snapshot().Casting is null && session.Snapshot().Story is null,
                $"Refused {command} changed game, heap, map or presentation state.");
        }
    }

    static void RefusedInputRestoresStoryQueue(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        session.PresentStoryPage(7); session.PresentStoryPage(10);
        var atomicInput = typeof(OpeningGameSession).GetMethod("AtomicCommand", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Func<OpeningSnapshot> operation = () =>
        {
            session.PresentStoryPage(11);
            throw new NotSupportedException("Test refusal after presentation.");
        };
        try { atomicInput.Invoke(session, [operation, false, false]); throw new InvalidDataException("Expected input refusal."); }
        catch (TargetInvocationException error) when (error.InnerException is NotSupportedException) { }
        Require(session.Snapshot().Story?.Id == 7 && session.CloseStory().Story?.Id == 10 && session.CloseStory().Story is null,
            "Refused input changed the existing story queue.");
    }

    static void RuneRefusalRestoresPlayerInput(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", privateInstance)!.GetValue(session)!;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", privateInstance)!.GetValue(session)!;
        byte[] data = levels.World.Player.Data;
        byte[] graphics = image.Data(image.Segments[20]);
        var origin = new MapPosition(data[0x4d1d], data[0x4d1c]);
        ushort action = 0;
        for (ushort candidate = 1; candidate <= 8; candidate++)
        {
            var target = MovementRules.GetBoundedDestination(candidate, origin, levels.World.Width, levels.World.Height, 0);
            if (target is null) continue;
            int cell = 0xce2 + (target.Value.Position.Y * 64 + target.Value.Position.X) * 3;
            if ((data[cell + 1] & 1) == 0 && data[cell + 2] == 0 &&
                (graphics[0x10e + data[cell] * 4] & 128) != 0 && session.Supports(candidate))
            { action = candidate; break; }
        }
        Require(action != 0, "No plain movement tile for the Rune refusal test.");
        data[0x4c56] = 11; data[0x4c57] = 4; data[0x4c58] = 9;
        for (int i = 0; i < 5; i++) ItemStore.Put(data, 0x4e1e + i * 2, i switch { 0 => 1, 1 => 127, _ => 0 });
        DeclareIncompleteRuneCache(data);
        byte[] beforeData = data.ToArray();
        var beforeItems = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var beforeObjects = levels.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        NotSupportedException? refusal = null;
        try { session.MovePlayerInput(action); } catch (NotSupportedException error) { refusal = error; }
        Require(refusal?.Message.Contains("Rune of Return selected a floor without a resolved cache payload") == true,
            "Movement did not reach the incomplete described Rune cache validation.");
        Require(session.Data.SequenceEqual(beforeData) && beforeItems.Count == items.Records.Count &&
                beforeItems.All(pair => items.Records.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                beforeObjects.Count == levels.World.MapObjects.Count &&
                beforeObjects.All(pair => levels.World.MapObjects.TryGetValue(pair.Key, out var value) && value.SequenceEqual(pair.Value)) &&
                session.Snapshot().Story is null, "Refused player input changed state, records, map objects or story.");
    }

    sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public int Reads { get; private set; }
        public override DateTimeOffset GetUtcNow() { Reads++; return now; }
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        DateTimeOffset current = now;
        public override DateTimeOffset GetUtcNow() => current;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public void Advance(TimeSpan elapsed) => current += elapsed;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
