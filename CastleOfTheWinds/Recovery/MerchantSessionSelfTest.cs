using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class MerchantSessionSelfTest
{
    public static void Run(NeImage[] games)
    {
        CheckPurchaseConfirmation(games[0]);
        CheckMerchantAliasRefusal(games[0]);
        CheckMerchantCasting(games[0]);
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.Move(action);
        var state = session.Snapshot();
        if (state.Merchant?.Stock.Length != 26 || state.Wallet != 1500) throw new InvalidOperationException("Merchant opening/starting credit failed.");
        foreach (ushort action in new ushort[] { 40, 42, 59, 80 })
        {
            string beforeBlocked = StateHash(session); bool blockedCommand = false;
            try { session.MovePlayerInput(action); }
            catch (NotSupportedException error) when (error.Message.Contains("merchant", StringComparison.OrdinalIgnoreCase)) { blockedCommand = true; }
            if (!blockedCommand || StateHash(session) != beforeBlocked)
                throw new InvalidOperationException("Active merchant command refusal changed session state.");
        }
        foreach (Action command in new Action[]
        {
            () => session.InteractDoor(11,state.X,state.Y),
            () => session.InteractDoor(22,state.X,state.Y),
            () => session.InteractDoor(24,state.X,state.Y),
            () => session.Pickup(),
            () => session.DrinkFromFountain(),
            () => session.TakeFloorItemToFreeHand()
        })
        {
            string beforeBlocked = StateHash(session); bool blockedCommand = false;
            try { command(); }
            catch (NotSupportedException error) when (error.Message.Contains("merchant", StringComparison.OrdinalIgnoreCase)) { blockedCommand = true; }
            if (!blockedCommand || StateHash(session) != beforeBlocked)
                throw new InvalidOperationException("Active merchant door/cast refusal changed session state.");
        }
        for (int i = 0; i < 3; i++)
        {
            session.Buy(state.Merchant!.Stock[0].Handle);
            state = session.ResolvePurchase(true);
        }
        if (state.Bag.Length != 3 || state.Wallet != 240) throw new InvalidOperationException("Native first purchases differ.");
        ushort unavailable = state.Bag[0].Handle;
        bool rejected = false;
        try { session.Buy(unavailable); } catch (ArgumentException) { rejected = true; }
        if (!rejected || session.Snapshot().Wallet != 240) throw new InvalidOperationException("Duplicate purchase charged money.");
        // The fourth fixed item is unaffordable; original rejection consumes no clock or ownership change.
        uint clock = state.Clock; string beforeInsufficient = StateHash(session);
        session.Buy(state.Merchant!.Stock[0].Handle);
        var insufficient = session.ResolvePurchase(true);
        if (insufficient.Clock != clock || insufficient.Wallet != 240 || insufficient.Merchant!.Stock.Length != 23 ||
            insufficient.Message != OriginalTextRecovery.Read(games[0], 599) || StateHash(session) != beforeInsufficient)
            throw new InvalidOperationException("Insufficient-funds refusal differs from native text or mutated trade state.");
        string beforeDropRefusal = StateHash(session); bool dropRefused = false;
        try { session.Drop(state.Bag[0].Handle); }
        catch (NotSupportedException error) when (error.Message.Contains("merchant", StringComparison.OrdinalIgnoreCase)) { dropRefused = true; }
        if (!dropRefused || StateHash(session) != beforeDropRefusal)
            throw new InvalidOperationException("Active merchant Drop refusal changed session state.");
        session.CloseMerchant();
        string actual = StateHash(session);
        if (actual != "d2d0f1507520be1760f30ec7953bdfab770ba8297e6246c4c8fbc2177e5c5337") throw new InvalidOperationException($"Playable merchant session differs from native state: {actual}.");
        foreach (ushort retainedShop in new ushort[] { 0, 2, 7, ushort.MaxValue })
        {
            ItemStore.Put(session.Data,0x5ae,retainedShop);
            var ordinary = session.Snapshot();
            if (ordinary.Merchant is not null || ordinary.Bag.Any(item => item.CanSell || item.CanIdentify))
                throw new InvalidOperationException("Ordinary inventory exposed capabilities from a retained merchant index.");
        }
        ItemStore.Put(session.Data,0x5ae,ushort.MaxValue);
        var blocked = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) blocked.Move(action);
        ushort first = blocked.Snapshot().Merchant!.Stock[0].Handle;
        ItemStore.Put32(blocked.ItemRecords[0x6002], 20, 0);
        blocked.Buy(first);
        var failed = blocked.ResolvePurchase(true);
        if (failed.Wallet != 1500 || failed.Bag.Length != 0 || failed.Merchant!.Stock[^1].Handle != first || failed.Clock != 176)
            throw new InvalidOperationException("Failed insertion did not restore native stock order/time/funds.");
        blocked.CloseMerchant(); actual = StateHash(blocked);
        if (actual != "6e76cc664c108bfe3913f0d25a4faa4bc8e317725a34d06902b2f45cb0c597da")
            throw new InvalidOperationException($"Failed merchant insertion differs from native state: {actual}.");
        var sale = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) sale.Move(action);
        for (int i = 0; i < 3; i++)
        {
            sale.Buy(sale.Snapshot().Merchant!.Stock[0].Handle);
            sale.ResolvePurchase(true);
        }
        var sold = CompleteSale(sale, sale.Snapshot().Bag[0].Handle);
        if (sold.Wallet != 840 || sold.Bag.Length != 2 || sold.Merchant!.Stock.Length != 24 || sold.Clock != 476)
            throw new InvalidOperationException("Sale price/credit/time differs from native execution.");
        sale.CloseMerchant(); actual = StateHash(sale);
        if (actual != "34e9cb27ec4e30002e77a219dac09e51e05c491ef9951943e1ae39ad9d9f52fb")
            throw new InvalidOperationException($"Connected sale differs from native state: {actual}.");
        var overflow = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) overflow.Move(action);
        for (int i = 0; i < 3; i++)
        {
            overflow.Buy(overflow.Snapshot().Merchant!.Stock[0].Handle);
            overflow.ResolvePurchase(true);
        }
        ushort walletHandle = ItemStore.Word(overflow.ItemRecords[0x6000], 43 + 14 * 5);
        var walletRecord = overflow.ItemRecords[walletHandle];
        ItemStore.Put32(walletRecord, 20, ItemStore.Read32(walletRecord, 12));
        var loose = CompleteSale(overflow, overflow.Snapshot().Bag[0].Handle);
        if (loose.Wallet != 240 || loose.Bag.Length != 3 || loose.Clock != 476 || loose.Bag[^1].Name != "6 pieces of Gold" ||
            !loose.Bag[^1].EquipmentSlots!.Contains((ushort)4) || loose.Bag[^1].CanSell || !loose.Message.Contains("It's too heavy for your Purse", StringComparison.Ordinal))
            throw new InvalidOperationException("Sale credit did not expose the native loose-coin fallback/name/warning without increasing wallet funds.");
        var gear = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) gear.Move(action);
        for (int i = 0; i < 3; i++)
        {
            gear.Buy(gear.Snapshot().Merchant!.Stock[0].Handle);
            gear.ResolvePurchase(true);
        }
        ushort armor = gear.Snapshot().Bag[0].Handle;
        gear.Equip(armor);
        if (ItemStore.Word(gear.Data, 0x4d0e) != 6 || gear.Snapshot().Clock != 476) throw new InvalidOperationException("Armor activation differs.");
        RemoveRecordedEquipment(gear, 2);
        if (ItemStore.Word(gear.Data, 0x90) != 2 || gear.Snapshot().Clock != 576) throw new InvalidOperationException("Weapon removal differs.");
        gear.Equip(0x6004);
        if (ItemStore.Word(gear.Data, 0x90) != 4 || gear.Snapshot().Clock != 676) throw new InvalidOperationException("Weapon activation differs.");
        RemoveRecordedEquipment(gear, 0);
        if (ItemStore.Word(gear.Data, 0x4d0e) != 0 || gear.Snapshot().Clock != 776) throw new InvalidOperationException("Armor removal differs.");
        gear.CloseMerchant(); actual = StateHash(gear, true);
        if (actual != "a8e793650c852d365966b24a8fecf010dcd99979a6a6cdf4ce7fbf2356c99cf8") throw new InvalidOperationException($"Recorded equipment helper composition differs from native state: {actual}.");
        ShopFourMatchesNative(games[0]);
        ShopPurchaseMatchesNative(games[0], 7);
        ShopPurchaseMatchesNative(games[0], 5);
        ShopPurchaseMatchesNative(games[0], 6);
        ShopPurchaseMatchesNative(games[0], 1);
        OpeningShopOneMatchesNative(games[0]);
        UnidentifiedTransferCompositionMatchesNative(games[0]);
        MerchantIdentificationMatchesNative(games[0]);
        Console.WriteLine("PASS episode-one connected merchants: shop zero transactions, shop one event4 entry and native stock purchases, shop four event15 entry, mode-two stock and transactions, shop seven/five/six purchases and sales, twelve unidentified low-level transfer compositions (not whole public sale callers), and shop two confirmation/identification fee transactions match recovered native behavior.");
    }
    static void CheckPurchaseConfirmation(NeImage image)
    {
        OpeningGameSession OpenShop()
        {
            var opened = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new PurchaseClock());
            foreach (ushort action in new ushort[] { 6, 7, 7 }) opened.Move(action);
            return opened;
        }
        void WritePrepared(string name, OpeningGameSession prepared)
        {
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is not { Length: > 0 } path) return;
            string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
            Directory.CreateDirectory(directory);
            prepared.CloseMerchant();
            File.WriteAllBytes(Path.Combine(directory, name), prepared.EncodeApplicationSave());
        }
        // Original town stock and starting credit; these temporary saves are component inputs, not campaign evidence.
        var session = OpenShop();
        WritePrepared("merchant-purchase.sav", OpenShop());
        var poor = OpenShop();
        var poorItems = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(poor)!;
        if (!poorItems.Pay(1500) || poor.Snapshot().Wallet != 0 || poor.Snapshot().Bank != 0)
            throw new InvalidDataException("Prepared purchase refusal did not exhaust the original starting credit.");
        WritePrepared("merchant-purchase-insufficient.sav", poor);

        var before = session.Snapshot();
        var item = before.Merchant!.Stock.First(entry => entry.Price > 0 && entry.Price <= before.Wallet && (session.ItemRecords[entry.Handle][9] & 8) == 0);
        string original = StateHash(session);
        var pending = session.Buy(item.Handle);
        if (pending.Purchase is not { } quote || quote.Handle != item.Handle || quote.Price != item.Price ||
            quote.Title != OriginalTextRecovery.Read(image, 0x26f) || pending.Clock != before.Clock ||
            pending.Wallet != before.Wallet || pending.Bank != before.Bank || StateHash(session) != original ||
            session.Snapshot().Purchase != quote)
            throw new InvalidDataException("Purchase quote changed ownership, funds or time, or did not survive a snapshot.");
        byte[] pendingData = session.Data.ToArray();
        var pendingRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        foreach (Action invalid in new Action[] {
            () => session.Buy(item.Handle), () => session.MovePlayerInput(5),
            () => session.CloseMerchant(), () => session.EncodeApplicationSave() })
        {
            try { invalid(); throw new InvalidDataException("Pending purchase admitted another command."); }
            catch (Exception error) when (error is ArgumentException or NotSupportedException) { }
            if (!session.Data.SequenceEqual(pendingData) || session.ItemRecords.Count != pendingRecords.Count ||
                pendingRecords.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out var record) || !record.SequenceEqual(pair.Value)) ||
                session.Snapshot().Purchase != quote)
                throw new InvalidDataException("Rejected purchase input changed the pending command or native state.");
        }
        var cancelled = session.ResolvePurchase(false);
        if (cancelled.Purchase is not null || StateHash(session) != original)
            throw new InvalidDataException("Purchase No changed ownership, funds or time.");
        session.Buy(item.Handle);
        var purchased = session.ResolvePurchase(true);
        if (purchased.Purchase is not null || purchased.Wallet != before.Wallet - item.Price || purchased.Bank != before.Bank ||
            purchased.Clock != before.Clock + 100 || purchased.Bag.All(entry => entry.Handle != item.Handle) ||
            purchased.Merchant!.Stock.Any(entry => entry.Handle == item.Handle))
            throw new InvalidDataException("Purchase Yes did not complete the quoted ownership, payment and time changes.");
    }
    static void CheckMerchantAliasRefusal(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new PurchaseClock());
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.Move(action);
        session.Data[0xce4 + (session.Data[0x4d1c] * 64 + session.Data[0x4d1d]) * 3] = 0;
        ItemStore.Put(session.Data, 0x4960, 0);
        ItemStore.Put(session.Data, 0, 0xfffd);
        byte[] before = session.Data.ToArray();
        var records = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { session.CloseMerchant(); }
        catch (NotSupportedException error) when (error.Message.Contains("adjacent-segment")) { refused = true; }
        if (!refused || !session.Data.SequenceEqual(before) || records.Count != session.ItemRecords.Count ||
            records.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out var current) || !current.SequenceEqual(pair.Value)))
            throw new InvalidDataException("Unresolved merchant alias changed data or heap before refusal.");
    }
    sealed class PurchaseClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    static void RemoveRecordedEquipment(OpeningGameSession session, ushort slot)
    {
        // check_merchant_session.py executes these helpers and explicitly charges100;
        // preserve that historical oracle, not a whole0ed0 removal (which charges50).
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", fields)!.GetValue(session)!;
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", fields)!.GetValue(session)!;
        ushort handle = items.PlayerSlot(slot);
        byte[] item = items.Record(handle);
        items.Remove(items.PlayerHandle, handle);
        if (!items.Append(items.PlayerSlot(13), handle)) throw new InvalidDataException("Recorded equipment helper insertion failed.");
        EquipmentRules.ApplyPlain(slot, item, session.Data, items.Record(items.PlayerHandle), false);
        levels.AdvanceTurns(ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)));
    }
    static OpeningSnapshot CompleteSale(OpeningGameSession session, ushort handle)
    {
        var result = session.Sell(handle);
        if (result.JunkSale is not null) result = session.ResolveJunkSale(true);
        if (result.JunkSale is { IdentificationNotice: true }) result = session.AcknowledgeJunkSale();
        return result;
    }
    static void MerchantIdentificationMatchesNative(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/merchant-pricing-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 || root.GetProperty("identificationTransactions").GetArrayLength() != 4)
            throw new InvalidDataException("Merchant identification transaction fixture does not match the original executable.");
        foreach (JsonElement test in root.GetProperty("identificationTransactions").EnumerateArray())
        {
            byte kind = test.GetProperty("kind").GetByte(); uint fee = test.GetProperty("fee").GetUInt32();
            JsonElement beforeNative = test.GetProperty("before"), afterNative = test.GetProperty("after");
            var session = new OpeningGameSession(image, [45, 45, 45, 45]); EnterIdentificationService(session);
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            ItemStore.Put32(session.Data, 0x3cfa, beforeNative.GetProperty("clock").GetUInt32());
            byte[] raw = Convert.FromHexString(beforeNative.GetProperty("itemHex").GetString()!);
            ushort handle = items.Allocate(raw);
            if (!items.Append(items.PlayerSlot(13), handle)) throw new InvalidDataException($"Native identification kind{kind} did not fit the bag.");
            ItemStore.Put32(session.Data, 0x4eb2, beforeNative.GetProperty("rng").GetUInt32());
            var initial = session.Snapshot();
            if (initial.Merchant is not { Type: 2, Stock: { Length: 0 } } || initial.Wallet != beforeNative.GetProperty("wallet").GetUInt32() ||
                initial.Clock != beforeNative.GetProperty("clock").GetUInt32() || initial.Bag.All(item => item.Handle != handle || !item.CanIdentify || item.IdentificationFee != fee))
                throw new InvalidDataException($"Native identification service kind{kind} entry, clock, wallet or target differs.");
            string hashBefore = StateHash(session); var prompt = session.Identify(handle);
            string expectedText = string.Concat(OriginalTextRecovery.Read(image, 0x26d), " ", fee, " ", OriginalTextRecovery.Read(image, 0x250));
            if (prompt.Identification is not { } view || view.Handle != handle || view.Title != OriginalTextRecovery.Read(image, 0x24f) || view.Text != expectedText ||
                StateHash(session) != hashBefore || session.Snapshot().Identification?.Text != expectedText)
                throw new InvalidDataException($"Native merchant identification prompt for kind{kind} differs or mutated state before confirmation.");
            var identified = session.ResolveIdentification(true); int knowledgeOffset = kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
            if (identified.Identification is not null || identified.Wallet != afterNative.GetProperty("wallet").GetUInt32() ||
                identified.Clock != afterNative.GetProperty("clock").GetUInt32() || ItemStore.Read32(session.Data, 0x4eb2) != afterNative.GetProperty("rng").GetUInt32() ||
                !items.Record(handle).AsSpan().SequenceEqual(Convert.FromHexString(afterNative.GetProperty("itemHex").GetString()!)) ||
                knowledgeOffset >= 0 && (session.Data[knowledgeOffset] & (1 << 3)) == 0 ||
                items.Contents(items.PlayerSlot(13)).Count(value => value == handle) != 1)
                throw new InvalidDataException($"Native merchant identification kind{kind} fee, item, knowledge, clock, RNG or ownership differs.");
        }

        var cancel = new OpeningGameSession(image, [45, 45, 45, 45]); EnterIdentificationService(cancel);
        var cancelItems = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(cancel)!;
        ushort cancelItem = cancelItems.Allocate(Convert.FromHexString(root.GetProperty("identificationTransactions")[0].GetProperty("before").GetProperty("itemHex").GetString()!));
        if (!cancelItems.Append(cancelItems.PlayerSlot(13), cancelItem)) throw new InvalidDataException("Identification cancel item did not fit the bag.");
        string cancelBefore = StateHash(cancel); _ = cancel.Identify(cancelItem); _ = cancel.Snapshot(); var canceled = cancel.ResolveIdentification(false);
        if (canceled.Identification is not null || StateHash(cancel) != cancelBefore) throw new InvalidDataException("Canceled merchant identification changed gameplay state.");

        var insufficient = new OpeningGameSession(image, [45, 45, 45, 45]); EnterIdentificationService(insufficient);
        var poorItems = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(insufficient)!;
        ushort poorItem = poorItems.Allocate(Convert.FromHexString(root.GetProperty("identificationTransactions")[0].GetProperty("before").GetProperty("itemHex").GetString()!));
        if (!poorItems.Append(poorItems.PlayerSlot(13), poorItem) || !poorItems.Pay(1500)) throw new InvalidDataException("Insufficient-funds identification precondition failed.");
        string poorBefore = StateHash(insufficient); _ = insufficient.Identify(poorItem); var denied = insufficient.ResolveIdentification(true);
        if (denied.Message != OriginalTextRecovery.Read(image, 599) || StateHash(insufficient) != poorBefore)
            throw new InvalidDataException("Insufficient identification funds changed state or used the wrong native message.");
    }
    static void CheckMerchantCasting(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        foreach (ushort action in new ushort[] {6,7,7}) session.Move(action);
        var before = session.Snapshot();
        if (before.Merchant is not {Type:0} || !before.Spells.Single(spell => spell.Index == 0).CanCast)
            throw new InvalidDataException("Native phase-two Spells menu was hidden.");
        var after = session.CastSpell(0);
        if (after.Merchant is not {Type:0} || after.Mana != before.Mana - 1 || after.Clock != before.Clock + 50 ||
            after.Wallet != before.Wallet || !after.Merchant.Stock.Select(item => item.Handle).SequenceEqual(before.Merchant.Stock.Select(item => item.Handle)))
            throw new InvalidDataException("Immediate learned casting changed merchant ownership or lost its cost.");
        var targetSession = new OpeningGameSession(image, [45,45,45,45], startingSpell: 2, timeProvider: new OpeningCastingSelfTest.CastingClock());
        foreach (ushort action in new ushort[] {6,7,7}) targetSession.Move(action);
        var origin = targetSession.Snapshot();
        var pending = targetSession.CastSpell(2);
        if (pending.Merchant is not null || pending.Casting is not { Phase: "target", SpellIndex: 2 } target ||
            target.X != origin.X || target.Y != origin.Y || pending.Cursor?.ClientX is null || pending.Cursor.ClientY is null ||
            (pending.X == origin.X && pending.Y == origin.Y))
            throw new InvalidDataException("Targeted learned casting lost native cursor preparation before shop return.");
    }
    static void EnterIdentificationService(OpeningGameSession session)
    {
        foreach (ushort action in new ushort[] { 1, 1, 1, 1, 7, 7, 7 }) session.Move(action);
        if (session.Snapshot().Merchant is not { Type: 2, Stock: { Length: 0 } }) throw new InvalidDataException("Original event1 did not enter merchant type2.");
    }
    static void ShopPurchaseMatchesNative(NeImage image, ushort shop)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", $"CastleOfTheWinds/evidence/ghidra/shop{shop}-purchase-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 || root.GetProperty("shop").GetUInt16() != shop)
            throw new InvalidDataException($"Shop-{shop} purchase fixture does not match the original executable.");
        ushort level = root.GetProperty("level").GetUInt16(); uint seed = root.GetProperty("seed").GetUInt32();
        var cases = root.GetProperty("cases");
        if (cases.GetArrayLength() == 0) throw new InvalidDataException($"Shop-{shop} purchase fixture has no cases.");
        foreach (var test in cases.EnumerateArray())
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            ItemStore.Put(session.Data, 0x96, level); ItemStore.Put32(session.Data, 0x4eb2, seed);
            byte[] factoryData = session.Data.ToArray(); var factory = new GeneratedItemFactory(items, image, factoryData);
            uint random = seed; var stockItems = new List<ushort>();
            ushort Create(ShopItemRequest request) => factory.Create(request, ref random);
            ushort stock = ShopStockRules.Create(shop, level, ShopDataRecovery.ReadCounts(image, shop), ShopDataRecovery.ReadFixedItems(image),
                ref random, items.CreateContainer, Create, handle => items.Record(handle)[9] |= 1,
                (destination, handle) => { if (!items.Append(destination, handle)) return false; stockItems.Add(handle); return true; });
            ItemStore.Put32(session.Data, 0x4eb2, random); ItemStore.Put(session.Data, 0x52e + shop * 14, stock); ItemStore.Put(session.Data, 0x5ae, shop);
            int itemIndex = test.GetProperty("itemIndex").GetInt32(); ushort item = stockItems[itemIndex]; byte[] raw = items.Record(item);
            if (raw[0] != test.GetProperty("itemKind").GetByte() || raw[1] != test.GetProperty("itemSubtype").GetByte() ||
                !raw.AsSpan().SequenceEqual(Convert.FromHexString(test.GetProperty("itemHex").GetString()!)))
                throw new InvalidDataException($"Shop-{shop} purchase stock item {itemIndex} differs from the native builder.");
            session.Buy(item);
            var purchased = session.ResolvePurchase(true);
            int knowledgeOffset = test.GetProperty("knowledgeOffset").GetInt32();
            if (purchased.Wallet != test.GetProperty("wallet").GetUInt32() || purchased.Clock != test.GetProperty("clock").GetUInt32() ||
                ItemStore.Read32(session.Data, 0x4eb2) != test.GetProperty("rng").GetUInt32() ||
                knowledgeOffset >= 0 && session.Data[knowledgeOffset] != test.GetProperty("knowledgeByte").GetByte() ||
                purchased.Bag.All(entry => entry.Handle != item) || purchased.Merchant is not null || items.Contents(stock).Length != test.GetProperty("stockCount").GetInt32() ||
                ItemStore.Word(items.Record(items.PlayerSlot(13)), 36) != test.GetProperty("bagCount").GetInt32() ||
                StateHash(session) != test.GetProperty("stateSha256").GetString())
                throw new InvalidDataException($"Shop-{shop} purchase case {itemIndex}, kind {raw[0]}/{raw[1]}, differs from native state.");
            var sale = test.GetProperty("sale");
            var sold = CompleteSale(session, item);
            if (sold.Wallet != sale.GetProperty("wallet").GetUInt32() || sold.Clock != sale.GetProperty("clock").GetUInt32() ||
                ItemStore.Read32(session.Data, 0x4eb2) != sale.GetProperty("rng").GetUInt32() ||
                sold.Merchant is not null || items.Contents(stock).Length != sale.GetProperty("stockCount").GetInt32() ||
                ItemStore.Word(items.Record(items.PlayerSlot(13)), 36) != sale.GetProperty("bagCount").GetInt32() ||
                StateHash(session) != sale.GetProperty("stateSha256").GetString())
                throw new InvalidDataException($"Shop-{shop} sale case {itemIndex}, kind {raw[0]}/{raw[1]}, differs from native state.");
        }
        if (shop == 7)
        {
            var refusal = root.GetProperty("transferRefusals").EnumerateArray().Single();
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            ItemStore.Put(session.Data, 0x96, level); ItemStore.Put32(session.Data, 0x4eb2, seed);
            byte[] factoryData = session.Data.ToArray(); var factory = new GeneratedItemFactory(items, image, factoryData);
            uint random = seed; var stockItems = new List<ushort>();
            ushort Create(ShopItemRequest request) => factory.Create(request, ref random);
            ushort stock = ShopStockRules.Create(shop, level, ShopDataRecovery.ReadCounts(image, shop), ShopDataRecovery.ReadFixedItems(image),
                ref random, items.CreateContainer, Create, handle => items.Record(handle)[9] |= 1,
                (destination, handle) => { if (!items.Append(destination, handle)) return false; stockItems.Add(handle); return true; });
            ushort item = stockItems[refusal.GetProperty("itemIndex").GetInt32()];
            if (!items.Record(item).AsSpan().SequenceEqual(Convert.FromHexString(refusal.GetProperty("itemHex").GetString()!)))
                throw new InvalidDataException("Shop-seven refused item differs from the native transfer fixture.");
            ushort bag = items.PlayerSlot(13);
            items.Remove(stock, item);
            if (items.Append(bag, item) ||
                !items.Append(stock, item, false) ||
                !items.Record(bag).AsSpan().SequenceEqual(Convert.FromHexString(refusal.GetProperty("bagHex").GetString()!)) ||
                !items.Record(stock).AsSpan().SequenceEqual(Convert.FromHexString(refusal.GetProperty("stockHex").GetString()!)))
                throw new InvalidDataException("Shop-seven native transfer refusal did not preserve the bag and restore stock.");
        }
    }
    static void OpeningShopOneMatchesNative(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        // Event4 is the native opening-map shop-one object at (16,18); approach it from the adjacent street.
        session.Data[0x4d1c] = 18; session.Data[0x4d1d] = 15;
        session.Data[0x4d1e] = 18; session.Data[0x4d1f] = 14;
        var state = session.Move(3);
        if (state.Merchant is not { Type: 1 } merchant || merchant.Stock.Length != 15 ||
            merchant.Stock.Any(item => item.Name.Length == 0 || item.Price == 0))
            throw new InvalidOperationException("Opening event4 did not enter shop one with its native stock.");
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        ushort first = merchant.Stock[0].Handle;
        session.Buy(first);
        state = session.ResolvePurchase(true);
        if (state.Wallet != 1084 || state.Bag.Length != 1 || state.Merchant?.Stock.Length != 14)
            throw new InvalidOperationException("Shop-one purchase differs from native pricing/payment/time state.");
        state = CompleteSale(session, first);
        if (state.Wallet != 1324 || state.Bag.Length != 0 || state.Merchant?.Stock.Length != 15)
            throw new InvalidOperationException("Shop-one sale acceptance/credit differs from native state.");
        session.CloseMerchant();
        if (session.Snapshot().Merchant is not null || ItemStore.Word(items.Record(items.PlayerSlot(13)), 36) != 0)
            throw new InvalidOperationException("Shop-one close did not restore the input state.");
    }
    static void UnidentifiedTransferCompositionMatchesNative(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shop7-purchase-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Unidentified sale fixture does not match the original executable.");
        ushort level = root.GetProperty("level").GetUInt16(); uint seed = root.GetProperty("seed").GetUInt32();
        var cases = root.GetProperty("unidentifiedCases");
        if (cases.GetArrayLength() != 12) throw new InvalidDataException("Unidentified sale fixture cases missing.");
        foreach (var test in cases.EnumerateArray())
        {
            ushort merchant = test.GetProperty("merchant").GetUInt16();
            byte kind = test.GetProperty("itemKind").GetByte(), subtype = test.GetProperty("itemSubtype").GetByte();
            if (test.GetProperty("acceptance").GetInt32() == 0) throw new InvalidDataException("Unidentified sale fixture admitted an unaccepted kind.");
            var session = new OpeningGameSession(image, [45, 45, 45, 45]);
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            ItemStore.Put(session.Data, 0x96, level); ItemStore.Put32(session.Data, 0x4eb2, seed);
            byte[] factoryData = session.Data.ToArray(); var factory = new GeneratedItemFactory(items, image, factoryData);
            uint random = seed;
            ushort Create(ShopItemRequest request) => factory.Create(request, ref random);
            ushort stock = ShopStockRules.Create(7, level, ShopDataRecovery.ReadCounts(image, 7), ShopDataRecovery.ReadFixedItems(image),
                ref random, items.CreateContainer, Create, handle => items.Record(handle)[9] |= 1,
                (destination, handle) => items.Append(destination, handle));
            ItemStore.Put32(session.Data, 0x4eb2, random);
            ItemStore.Put(session.Data, 0x52e + merchant * 14, stock); ItemStore.Put(session.Data, 0x5ae, merchant);
            byte[] raw = Convert.FromHexString(test.GetProperty("itemHexBefore").GetString()!);
            ushort handle = items.Allocate(raw);
            if (raw[0] != kind || raw[1] != subtype || !items.Append(items.PlayerSlot(13), handle))
                throw new InvalidDataException($"Unidentified sale item kind{kind}/{subtype} could not enter the bag.");
            ItemStore.Put32(session.Data, 0x4eb2, test.GetProperty("rngBefore").GetUInt32());
            int knowledgeOffset = test.GetProperty("knowledgeOffset").GetInt32();
            var before = session.Snapshot();
            if (before.Wallet != test.GetProperty("walletBefore").GetUInt32() || before.Clock != test.GetProperty("clockBefore").GetUInt32() ||
                ItemStore.Read32(session.Data, 0x4eb2) != test.GetProperty("rngBefore").GetUInt32() ||
                before.Bag.All(entry => entry.Handle != handle) || before.Bag.Any(entry => entry.CanSell || entry.CanIdentify) ||
                knowledgeOffset >= 0 && session.Data[knowledgeOffset] != test.GetProperty("knowledgeBefore").GetByte() ||
                items.Contents(stock).Length != test.GetProperty("stockCountBefore").GetInt32() ||
                ItemStore.Word(items.Record(items.PlayerSlot(13)), 36) != test.GetProperty("bagCountBefore").GetInt32())
                throw new InvalidDataException($"Unidentified sale kind{kind}/{subtype} failed pre-sale state.");
            uint salePrice = test.GetProperty("salePrice").GetUInt32();
            // The native fixture composes phase1 pricing helpers; it never opens the merchant view.
            if (before.Merchant is not null || MerchantPricingRules.Sell(raw, ItemDataRecovery.ReadBuilderSegment(image),
                session.Data, merchant, ItemStore.Word(session.Data, 0x4c60), ItemStore.Word(session.Data, 0xb0)) != salePrice)
                throw new InvalidDataException("Historical unidentified quote differs from native1070:2a9c.");
            // For ALL twelve rows check_shop7_purchase.py composes the helpers below;
            // it never executes the 1020:0ed0 public sale caller (including its modal,
            // identification and descriptor-counter branches). Preserve only that proven
            // composition here; whole-caller junk behavior has separate native-driver coverage.
            items.Remove(items.PlayerSlot(13), handle);
            if (!items.Append(stock, handle)) throw new InvalidDataException("Historical transfer oracle stock insertion failed.");
            foreach (var credit in CurrencyRules.PlanSaleCredit(salePrice))
                items.CreditQuantity(credit.DenominationIndex, credit.Quantity);
            typeof(OpeningGameSession).GetMethod("Advance", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(session, [ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14)), false]);
            var sold = session.Snapshot();
            if (sold.Wallet != test.GetProperty("walletAfter").GetUInt32() || sold.Wallet - before.Wallet != salePrice ||
                sold.Clock != test.GetProperty("clockAfter").GetUInt32() || ItemStore.Read32(session.Data, 0x4eb2) != test.GetProperty("rngAfter").GetUInt32() ||
                knowledgeOffset >= 0 && session.Data[knowledgeOffset] != test.GetProperty("knowledgeAfter").GetByte() ||
                sold.Bag.Any(entry => entry.Handle == handle) || sold.Merchant is not null || items.Contents(stock).Length != test.GetProperty("stockCountAfter").GetInt32() ||
                ItemStore.Word(items.Record(items.PlayerSlot(13)), 36) != test.GetProperty("bagCountAfter").GetInt32() ||
                ItemStore.Word(items.Record(stock), 36) != test.GetProperty("stockCountAfter").GetInt32() ||
                !items.Contents(stock).Contains(handle) || !items.Record(handle).AsSpan().SequenceEqual(Convert.FromHexString(test.GetProperty("itemHexAfter").GetString()!)))
                throw new InvalidDataException($"Unidentified sale kind{kind}/{subtype} at merchant{merchant} differs from the native helper transfer/credit/time composition.");
        }
    }
    static void ShopFourMatchesNative(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        int tile = 0xce2 + (18 * 64 + 10) * 3; byte index = session.Data[tile + 2];
        byte[] mapObject = levels.World.MapObjects[index];
        if (index == 0 || mapObject[5] >> 2 != 3) throw new InvalidDataException("The shop-four native event fixture target changed.");
        mapObject[5] = (byte)((mapObject[5] & 3) | 60);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.Move(action);
        var state = session.Snapshot();
        if (state.Merchant is not { Type: 4 } merchant || merchant.Stock.Length != 14 || merchant.Stock[0].Price != 2625)
            throw new InvalidOperationException("Native event15 did not enter shop four with its exact stock and price.");
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        items.CreditAdmittedQuantity(0, 1500);
        session.Buy(merchant.Stock[0].Handle);
        state = session.ResolvePurchase(true);
        if (state.Wallet != 375 || state.Bag.Length != 1 || state.Merchant?.Stock.Length != 13)
            throw new InvalidOperationException("Shop-four purchase differs from native pricing/payment/time state.");
        state = CompleteSale(session, state.Bag[0].Handle);
        if (state.Wallet != 1875 || state.Bag.Length != 0 || state.Merchant?.Stock.Length != 14)
            throw new InvalidOperationException("Shop-four sale acceptance/credit differs from native state.");
        session.CloseMerchant(); string actual = StateHash(session);
        if (actual != "ea5856fb8a0da782a5a2de0d08ac242b7da94d4b7f6d4496c376275dc5fea0b7")
            throw new InvalidOperationException($"Connected shop-four session differs from native state: {actual}.");
    }
    static string StateHash(OpeningGameSession session, bool equipment = false)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var output = new byte[4];
        foreach (var pair in session.ItemRecords.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
            hash.AppendData(output); hash.AppendData(pair.Value);
        }
        foreach (var (offset, length) in new (int, int)[] { (0x4d1c, 4), (0x3cfa, 4), (0x4c52, 7), (0x4d18, 2), (0x4c62, 4), (0x4eb2, 4), (0x522, 112), (0x5ae, 4), (0x32c, 2) })
            hash.AppendData(session.Data.Slice(offset, length));
        hash.AppendData(session.MapObject(3));
        if (equipment) { hash.AppendData(session.Data.Slice(0x90, 6)); hash.AppendData(session.Data.Slice(0x4d0e, 2)); }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
