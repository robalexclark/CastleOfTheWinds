using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class BankDepositSelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var items = new ItemStore(world, games[0]); byte[] data = world.Player.Data;
        ushort purse = items.PlayerSlot(14); ushort[] coins = items.Contents(purse);
        byte[][] coinRecords = coins.Select(items.Record).ToArray();
        uint weight = ItemStore.Read32(items.Record(purse), 12), bulk = ItemStore.Read32(items.Record(purse), 16);
        for (int index = 0; index < 4; index++) items.CreditAdmittedQuantity(index, (uint)(index + 1));
        ItemStore.Put32(data, 0x4c62, 17); ItemStore.Put(data, 0x4d18, 321);
        ushort next = items.NextHandle; int count = items.Records.Count;
        uint random = ItemStore.Read32(data, 0x4eb2), clock = ItemStore.Read32(data, 0x3cfa);
        items.DepositAllCurrency();
        Require(items.Wallet() == new CurrencyWallet(0, 0, 0, 0, 4338), "Deposit did not convert all four denominations into spendable bank credit.");
        Require(items.PlayerSlot(14) == purse && items.Contents(purse).SequenceEqual(coins) &&
            coins.Select((handle, index) => ReferenceEquals(items.Record(handle), coinRecords[index])).All(value => value),
            "Deposit replaced the purse or its persistent denomination records.");
        Require(ItemStore.Read32(items.Record(purse), 12) == weight && ItemStore.Read32(items.Record(purse), 16) == bulk,
            "Purse currency contribution was not removed from both totals.");
        Require(items.NextHandle == next && items.Records.Count == count && ItemStore.Word(data, 0x4d18) == 321 &&
            ItemStore.Read32(data, 0x4eb2) == random && ItemStore.Read32(data, 0x3cfa) == clock,
            "Native035c purse deposit allocated, advanced time/RNG or performed the caller's final load refresh.");
        Require(items.Pay(33) && items.Wallet().Bank == 4305, "Deposited funds cannot pay through the existing native bank-payment path.");
        items.DepositAllCurrency();
        Require(items.Wallet().Bank == 4305 && ItemStore.Word(data, 0x4d18) == 321, "Empty core deposit changed credit or refreshed caller state.");
        items.RefreshPlayerLoad();
        Require(ItemStore.Word(data, 0x4d18) == InventoryCapacityRules.RecalculateLoad(
            ItemStore.Read32(items.Record(items.PlayerHandle), 12), ItemStore.Read32(items.Record(items.PlayerHandle), 20), true, 321).Value,
            "Native02b4 final load refresh is unavailable to the dialog caller.");
        CheckAliasPayment(games[0]);
        CheckAliasDepositRefusal(games[0]);
        Console.WriteLine("PASS bank deposit: persistent purse records, deferred load refresh and existing bank payment integration.");
    }
    static void CheckAliasDepositRefusal(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        ushort bag = items.PlayerSlot(13), purse = items.PlayerSlot(14);
        ushort loose = items.Allocate(QuantityItemRules.Create(1, 7));
        Require(items.Append(bag, loose, false), "Cannot prepare earlier loose-coin deposit.");
        ItemStore.Put(items.Record(purse), 43, 0);
        ItemStore.Put(world.Player.Data, 0, 0xffed);
        byte[] data = world.Player.Data.ToArray();
        var records = items.Records.ToDictionary(pair => pair.Key, pair => (Original: pair.Value, Bytes: pair.Value.ToArray()));
        List<ushort> freed = []; Action<ushort> observer = freed.Add; items.FreeObserver = observer;
        ushort next = items.NextHandle; bool refused = false;
        try { items.DepositAllCurrency(); }
        catch (NotSupportedException error) { refused = error.Message.Contains("adjacent-segment", StringComparison.Ordinal); }
        Require(refused && data.SequenceEqual(world.Player.Data) && items.NextHandle == next &&
            ReferenceEquals(items.FreeObserver, observer) && freed.Count == 0 && records.Count == items.Records.Count &&
            records.All(pair => ReferenceEquals(pair.Value.Original, items.Record(pair.Key)) && pair.Value.Bytes.SequenceEqual(items.Record(pair.Key))),
            "Unrecovered deposit alias must restore earlier coin removal, bank credit, records, handles and pending free notices.");
    }
    static void CheckAliasPayment(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        byte[] purse = items.Record(items.PlayerSlot(14));
        ItemStore.Put(purse, 43 + 3 * 5, 0);
        ItemStore.Put(world.Player.Data, 0, 0);
        ItemStore.Put32(world.Player.Data, 18, 9);
        ushort load = ItemStore.Word(world.Player.Data, 0x4d18);
        Require(items.Pay(1) && items.Wallet() == new CurrencyWallet(9, 9, 9, 8, 0) &&
            ItemStore.Read32(world.Player.Data, 18) == 8 && ItemStore.Word(world.Player.Data, 0x4d18) == load,
            "Payment must borrow through the live null-slot alias without refreshing player load.");
        ItemStore.Put(world.Player.Data, 0, 0xffed);
        byte[] data = world.Player.Data.ToArray();
        var records = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { items.Pay(1); }
        catch (NotSupportedException error) { refused = error.Message.Contains("adjacent-segment", StringComparison.Ordinal); }
        Require(refused && data.SequenceEqual(world.Player.Data) &&
            records.All(pair => pair.Value.SequenceEqual(items.Record(pair.Key))),
            "An alias word crossing DS must still refuse without changing records or data.");
        uint before = ItemStore.Read32(items.Record(items.Contents(items.PlayerSlot(14))[0]), 18);
        items.CreditAdmittedQuantity(0, 1);
        Require(ItemStore.Read32(items.Record(items.Contents(items.PlayerSlot(14))[0]), 18) == unchecked(before + 1) &&
            items.Contents(items.PlayerSlot(14))[3] == 0, "Selected-denomination credit must not require an unrelated null slot.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
