using System.Reflection;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class RetailSaleSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], timeProvider: new Clock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        ushort handle = items.PlayerSlot(2); session.Unequip(2);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.Move(action);
        byte[] item = items.Record(handle);
        item[9] = (byte)((item[9] & ~7) | 4); // Unknown curse may be offered, then discovered and discarded.
        ItemStore.Put(session.Data, 0x52a, 0xabc3);
        byte[] before = session.Data.ToArray();
        var records = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var offer = session.Sell(handle);
        Require(offer.JunkSale is { IdentificationNotice: false }, "Ordinary retail did not ask for confirmation.");
        session.ResolveJunkSale(false);
        Require(session.Data.SequenceEqual(before) && SameRecords(items, records), "Declining retail changed gameplay state.");
        session.Sell(handle);
        var notice = session.ResolveJunkSale(true);
        Require(notice.JunkSale is { IdentificationNotice: true } && notice.Wallet == offer.Wallet && notice.Clock == offer.Clock &&
            items.Contents(items.PlayerSlot(13)).Contains(handle), "Retail identification did not pause before transfer/time/payment.");
        uint quote = notice.JunkSale!.Price;
        var sold = session.AcknowledgeJunkSale();
        Require(sold.JunkSale is null && !items.Records.ContainsKey(handle) && sold.Wallet == offer.Wallet + quote && sold.Clock > offer.Clock &&
            ItemStore.Word(session.Data, 0x52a) == 0xabc4, "Discovered curse was not credited/discarded with preserved descriptor bits.");
        // The next genuinely unknown record is refused at counter4 without mutation.
        ushort next = items.Allocate(records[handle].ToArray()); items.Record(next)[9] &= 254;
        Require(items.Append(items.PlayerSlot(13), next), "Test item did not enter the bag.");
        before = session.Data.ToArray(); records = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var refused = session.Sell(next);
        Require(refused.JunkSale is null && refused.Message == OriginalTextRecovery.Read(games[0], 0x3f2) &&
            session.Data.SequenceEqual(before) && SameRecords(items, records), "Counter4 refusal changed state or used the wrong text.");
        Console.WriteLine("PASS ordinary retail sale: immutable quote, No atomicity, identification staging, discovered-curse disposal/counter and counter-limit refusal.");
    }
    static bool SameRecords(ItemStore items, Dictionary<ushort, byte[]> saved) => items.Records.Count == saved.Count && saved.All(pair => items.Record(pair.Key).SequenceEqual(pair.Value));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
