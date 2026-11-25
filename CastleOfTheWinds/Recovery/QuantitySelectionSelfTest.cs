using System.Reflection;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class QuantitySelectionSelfTest
{
    public static void Run(NeImage[] games)
    {
        foreach (var (text, expected) in new (string, uint)[] { (" \t+12coins", 12), ("-1", uint.MaxValue), ("4294967297", 1), ("coins12", 0), ("0", 0), (new string(' ', 255) + "1", 0) })
            Require(QuantitySelectionRules.Parse(text) == expected, "Native quantity decimal-prefix/wrap parser changed.");
        Require(QuantitySelectionRules.PortionPrice(uint.MaxValue, 3, 10) == 429496729,
            "Quantity prices must multiply with unsigned32 wrap before division.");
        (OpeningGameSession Session, ItemStore Store, ushort Handle) Prepare()
        {
            var session = new OpeningGameSession(games[0], [45, 45, 45, 45], timeProvider: new Clock());
            var store = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            byte[] record = QuantityItemRules.Create(1, 10); ItemStore.Put32(record, 2, 1000);
            ushort handle = store.Allocate(record);
            Require(store.Append(store.PlayerSlot(13), handle, false), "Could not compose the ordinary quantity source.");
            return (session, store, handle);
        }
        var (session, store, original) = Prepare();
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "quantity-selection.sav"), session.EncodeApplicationSave());
        uint clock = session.Snapshot().Clock, random = ItemStore.Read32(session.Data, 0x4eb2);
        foreach (string? answer in new string?[] { null, "0", "11", "nonsense" })
        {
            var pending = session.TransferItem(original, "hand");
            Require(pending.QuantitySelection is { Maximum: 10, DefaultText: "10" }, "Quantity prompt did not expose its actual source maximum.");
            byte[] before = session.Data.ToArray(); int count = session.ItemRecords.Count;
            try { session.MovePlayerInput(1); throw new InvalidDataException("Quantity selection admitted movement."); } catch (NotSupportedException) { }
            try { session.EncodeApplicationSave(); throw new InvalidDataException("Quantity selection admitted Save As."); } catch (NotSupportedException) { }
            Require(session.Data.SequenceEqual(before), "Refusing pending quantity input changed gameplay state.");
            var cancelled = session.ResolveQuantitySelection(answer);
            Require(cancelled.QuantitySelection is null && session.ItemRecords.Count == count && ItemStore.Read32(store.Record(original), 18) == 10 &&
                cancelled.Clock == clock && ItemStore.Read32(session.Data, 0x4eb2) == random,
                "Cancel/invalid quantity split an item or advanced time/RNG.");
        }
        uint bagWeight = ItemStore.Read32(store.Record(store.PlayerSlot(13)), 12), bagVolume = ItemStore.Read32(store.Record(store.PlayerSlot(13)), 16);
        uint playerWeight = ItemStore.Read32(store.Record(store.PlayerHandle), 12), playerVolume = ItemStore.Read32(store.Record(store.PlayerHandle), 16);
        session.TransferItem(original, "hand");
        var partial = session.ResolveQuantitySelection("3coins");
        ushort split = session.LastQuantitySelection!.Value.Handle;
        Require(split != original && !session.LastQuantitySelection.Value.RemoveOriginal && store.PlayerSlot(7) == split &&
            ItemStore.Read32(store.Record(split), 18) == 3 && ItemStore.Read32(store.Record(split), 2) == 300 &&
            ItemStore.Read32(store.Record(original), 18) == 7 && ItemStore.Read32(store.Record(original), 2) == 700 && partial.Clock == clock + 100,
            "Partial transfer did not preserve native split quantities, proportional prices, ownership and time.");
        Require(ItemStore.Read32(store.Record(store.PlayerSlot(13)), 12) == bagWeight - 3 &&
            ItemStore.Read32(store.Record(store.PlayerSlot(13)), 16) == bagVolume - 3 &&
            ItemStore.Read32(store.Record(store.PlayerHandle), 12) == playerWeight && ItemStore.Read32(store.Record(store.PlayerHandle), 16) == playerVolume,
            "Moving three currency pieces to the hand changed player totals or failed to debit bag totals.");
        try { session.ResolveQuantitySelection("1"); throw new InvalidDataException("Duplicate quantity response was accepted."); } catch (ArgumentException) { }
        var (allSession, allStore, allHandle) = Prepare();
        allSession.TransferItem(allHandle, "hand"); allSession.ResolveQuantitySelection("10");
        Require(allSession.LastQuantitySelection == (allHandle, true) && allStore.PlayerSlot(7) == allHandle &&
            !allStore.Contents(allStore.PlayerSlot(13)).Contains(allHandle), "Ordinary all quantity must move the original allocation.");
        var (purseSession, purseStore, _) = Prepare();
        ushort purse = purseStore.PlayerSlot(14);
        ushort coin = purseStore.Contents(purse).First(handle => handle != 0 && ItemStore.Read32(purseStore.Record(handle), 18) != 0);
        uint available = ItemStore.Read32(purseStore.Record(coin), 18);
        int allocations = purseSession.ItemRecords.Count;
        purseStore.BeginQuantitySelection(purse, coin);
        var purseAll = purseStore.SelectQuantity(available.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Require(purseAll.Handle != coin && !purseAll.RemoveOriginal && purseSession.ItemRecords.Count == allocations + 1 &&
            ItemStore.Read32(purseStore.Record(coin), 18) == 0 && ItemStore.Read32(purseStore.Record(purseAll.Handle), 18) == available &&
            purseStore.Contents(purse).Contains(coin), "Selecting all purse currency must retain its empty denomination record and allocate a detached clone.");
        var (restoreSession, restoreStore, _) = Prepare();
        ushort restorePurse = restoreStore.PlayerSlot(14), restoreBag = restoreStore.PlayerSlot(13);
        ushort restoreCoin = restoreStore.Contents(restorePurse).First(handle => ItemStore.Read32(restoreStore.Record(handle), 18) > 0);
        uint restoreAmount = ItemStore.Read32(restoreStore.Record(restoreCoin), 18), restoreClock = restoreSession.Snapshot().Clock;
        int restoreCount = restoreSession.ItemRecords.Count;
        ItemStore.Put32(restoreStore.Record(restoreBag), 20, ItemStore.Read32(restoreStore.Record(restoreBag), 12));
        ItemStore.Put32(restoreStore.Record(restoreBag), 24, ItemStore.Read32(restoreStore.Record(restoreBag), 16));
        restoreSession.OpenContainer(restorePurse); restoreSession.TakeFromContainer(restoreCoin);
        var failedTake = restoreSession.ResolveQuantitySelection("1");
        Require(failedTake.QuantitySelection is null && failedTake.Clock == restoreClock + 100 &&
            restoreSession.ItemRecords.Count == restoreCount && ItemStore.Read32(restoreStore.Record(restoreCoin), 18) == restoreAmount &&
            !restoreSession.ItemRecords.ContainsKey(restoreSession.LastQuantitySelection!.Value.Handle),
            "Failed purse extraction did not restore through denomination stacking and free its detached split.");
        var (dropSession, dropStore, dropHandle) = Prepare();
        int dropCell = 0xce4 + (dropSession.Data[0x4d1c] * 64 + dropSession.Data[0x4d1d]) * 3;
        Require(dropSession.Data[dropCell] == 0, "Quantity Drop preparation must start without a ground owner.");
        uint dropClock = dropSession.Snapshot().Clock, dropRandom = ItemStore.Read32(dropSession.Data, 0x4eb2);
        int dropRecords = dropSession.ItemRecords.Count;
        var dropPending = dropSession.Drop(dropHandle);
        byte groundIndex = dropSession.Data[dropCell];
        ushort groundOwner = ItemStore.Word(dropSession.MapObject(groundIndex), 2);
        Require(dropPending.QuantitySelection is not null && groundOwner != 0 && dropStore.Contents(groundOwner).Length == 0 &&
            dropSession.ItemRecords.Count == dropRecords + 1 && dropPending.Clock == dropClock,
            "Drop must allocate its empty ground owner before displaying quantity selection.");
        ushort afterGround = dropStore.NextHandle;
        var dropCancel = dropSession.ResolveQuantitySelection(null);
        Require(dropSession.Data[dropCell] == groundIndex && ItemStore.Word(dropSession.MapObject(groundIndex), 2) == groundOwner &&
            dropStore.NextHandle == afterGround && dropStore.Contents(groundOwner).Length == 0 &&
            dropCancel.Clock == dropClock && ItemStore.Read32(dropSession.Data, 0x4eb2) == dropRandom,
            "Canceled Drop must retain the native empty ground owner without time or RNG.");
        dropSession.Drop(dropHandle); dropSession.ResolveQuantitySelection("3");
        ushort droppedSplit = dropSession.LastQuantitySelection!.Value.Handle;
        Require(droppedSplit == afterGround && dropStore.Contents(groundOwner).SequenceEqual(new[] { droppedSplit }) &&
            ItemStore.Read32(dropStore.Record(dropHandle), 18) == 7 && ItemStore.Read32(dropStore.Record(droppedSplit), 18) == 3,
            "Quantity Drop must reuse its prepared ground owner and allocate the split afterward.");
        Console.WriteLine("PASS quantity selection: native-prefix arithmetic, cancel/invalid atomicity, pending guards, partial/all ownership, price and ordered time.");
    }
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
