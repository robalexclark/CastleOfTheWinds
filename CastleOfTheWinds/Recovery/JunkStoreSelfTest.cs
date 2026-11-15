using System.Reflection;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class JunkStoreSelfTest
{
    public static void Run(NeImage[] games)
    {
        var (session, store, item) = Prepare(games[0]);
        store.Record(item)[9] &= 254;
        byte[] before = session.Data.ToArray();
        var records = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        try { session.Buy(item); throw new InvalidDataException("No-stock merchant accepted a purchase."); } catch (ArgumentException) { }
        Require(session.Data.SequenceEqual(before) && records.Count == store.Records.Count && records.All(pair => store.Record(pair.Key).SequenceEqual(pair.Value)),
            "Rejected no-stock purchase changed gameplay or ownership.");
        var offer = session.Sell(item);
        Require(offer.JunkSale is { Price: 25, IdentificationNotice: false } && offer.Clock == ItemStore.Read32(before, 0x3cfa), "Junk offer did not preserve the unknown-item quote without time.");
        Refuses(() => session.MovePlayerInput(1));
        Refuses(() => session.CloseMerchant());
        Refuses(() => session.EncodeApplicationSave());
        session.ResolveJunkSale(false);
        Require(session.Data.SequenceEqual(before) && records.Count == store.Records.Count && records.All(pair => store.Record(pair.Key).SequenceEqual(pair.Value)), "Declining changed knowledge, ownership, records or time.");
        try { session.ResolveJunkSale(true); throw new InvalidDataException("Duplicate sale decision was accepted."); } catch (ArgumentException) { }

        // Junk accepts a cursed, zero-price item; identification cannot replace the original quote.
        byte[] raw = store.Record(item); raw[9] = (byte)((raw[9] & ~7) | 4); ItemStore.Put32(raw, 2, 0);
        uint wallet = session.Snapshot().Wallet, clock = session.Snapshot().Clock;
        session.Sell(item);
        var notice = session.ResolveJunkSale(true);
        Require(notice.JunkSale is { Price: 25, IdentificationNotice: true } && (raw[9] & 1) != 0 &&
            store.Contents(store.PlayerSlot(13)).Contains(item) && notice.Wallet == wallet && notice.Clock == clock,
            "Identification receipt changed the quote, transferred the item or consumed time.");
        try { session.ResolveJunkSale(false); throw new InvalidDataException("Receipt accepted a second decision."); } catch (ArgumentException) { }

        // Force a late existing allocator refusal during credit fallback, then retry the same receipt.
        ushort purse = store.PlayerSlot(14);
        ItemStore.Put32(store.Record(purse), 20, ItemStore.Read32(store.Record(purse), 12));
        ItemStore.Put32(store.Record(purse), 24, ItemStore.Read32(store.Record(purse), 16));
        var nextField = typeof(ItemStore).GetField("next", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ushort available = store.NextHandle; nextField.SetValue(store, (ushort)0xfffe);
        before = session.Data.ToArray(); records = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Refuses(() => session.AcknowledgeJunkSale());
        Require(session.Data.SequenceEqual(before) && records.Count == store.Records.Count && records.All(pair => store.Record(pair.Key).SequenceEqual(pair.Value)) &&
            store.NextHandle == 0xfffe && session.Snapshot().JunkSale == notice.JunkSale,
            "Late credit refusal did not restore records, allocator or the immutable receipt.");
        nextField.SetValue(store, available);
        var sold = session.AcknowledgeJunkSale();
        Require(sold.JunkSale is null && !store.Records.ContainsKey(item) && sold.Clock == clock + 100 && sold.Wallet == wallet,
            "Receipt retry did not complete exactly one sale with purse-full fallback.");
        uint loose = 0;
        foreach (ushort handle in store.Contents(store.PlayerSlot(13)))
        {
            byte[] coin = store.Record(handle);
            if (coin[0] != 18) continue;
            uint value = ItemStore.Read32(coin, 18);
            for (int denomination = coin[1]; denomination > 1; denomination--) value = unchecked(value * 10);
            loose = unchecked(loose + value);
        }
        Require(loose == 25, "Retry duplicated or lost sale-credit fallback coins.");
        try { session.AcknowledgeJunkSale(); throw new InvalidDataException("Receipt was completed twice."); } catch (ArgumentException) { }
        Console.WriteLine("PASS junk store: original quote, No/Yes/receipt ordering, modal isolation and late-refusal retry.");
    }
    static (OpeningGameSession Session, ItemStore Store, ushort Item) Prepare(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        var store = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        ushort item = store.PlayerSlot(2); session.Unequip(2);
        session.MovePlayerInput(6); session.MovePlayerInput(7);
        // Source-composed component state exercises the original event6 dispatch on an existing town object.
        byte index = session.Data[0xce4 + (18 * 64 + 10) * 3];
        var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        byte[] obj = levels.World.MapObjects[index]; obj[5] = (byte)((obj[5] & 3) | (6 << 2));
        var entered = session.MovePlayerInput(7);
        Require(entered.Merchant is { Type: 3, Stock.Length: 0 } && entered.Merchant.Name == OriginalTextRecovery.Read(image, 0x2c7), "Event6 did not open the native no-stock junk store.");
        return (session, store, item);
    }
    static void Refuses(Action action) { try { action(); throw new InvalidDataException("Pending/unrecovered operation was admitted."); } catch (NotSupportedException) { } }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
