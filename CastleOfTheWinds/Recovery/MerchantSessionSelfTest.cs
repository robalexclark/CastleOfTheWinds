using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class MerchantSessionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.Move(action);
        var state = session.Snapshot();
        if (state.Merchant?.Stock.Length != 26 || state.Wallet != 1500) throw new InvalidOperationException("Merchant opening/starting credit failed.");
        for (int i = 0; i < 3; i++) state = session.Buy(state.Merchant!.Stock[0].Handle);
        if (state.Bag.Length != 3 || state.Wallet != 240) throw new InvalidOperationException("Native first purchases differ.");
        ushort unavailable = state.Bag[0].Handle;
        bool rejected = false;
        try { session.Buy(unavailable); } catch (ArgumentException) { rejected = true; }
        if (!rejected || session.Snapshot().Wallet != 240) throw new InvalidOperationException("Duplicate purchase charged money.");
        // The fourth fixed item is unaffordable; original rejection consumes no clock or ownership change.
        uint clock = state.Clock; var insufficient = session.Buy(state.Merchant!.Stock[0].Handle);
        if (insufficient.Clock != clock || insufficient.Wallet != 240 || insufficient.Merchant!.Stock.Length != 23) throw new InvalidOperationException("Insufficient funds partially mutated trade.");
        session.CloseMerchant();
        string actual = StateHash(session);
        if (actual != "d2d0f1507520be1760f30ec7953bdfab770ba8297e6246c4c8fbc2177e5c5337") throw new InvalidOperationException($"Playable merchant session differs from native state: {actual}.");
        var blocked = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) blocked.Move(action);
        ushort first = blocked.Snapshot().Merchant!.Stock[0].Handle;
        ItemStore.Put32(blocked.ItemRecords[0x6002], 20, 0);
        var failed = blocked.Buy(first);
        if (failed.Wallet != 1500 || failed.Bag.Length != 0 || failed.Merchant!.Stock[^1].Handle != first || failed.Clock != 176)
            throw new InvalidOperationException("Failed insertion did not restore native stock order/time/funds.");
        blocked.CloseMerchant(); actual = StateHash(blocked);
        if (actual != "6e76cc664c108bfe3913f0d25a4faa4bc8e317725a34d06902b2f45cb0c597da")
            throw new InvalidOperationException($"Failed merchant insertion differs from native state: {actual}.");
        var sale = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) sale.Move(action);
        for (int i = 0; i < 3; i++) sale.Buy(sale.Snapshot().Merchant!.Stock[0].Handle);
        var sold = sale.Sell(sale.Snapshot().Bag[0].Handle);
        if (sold.Wallet != 840 || sold.Bag.Length != 2 || sold.Merchant!.Stock.Length != 24 || sold.Clock != 476)
            throw new InvalidOperationException("Sale price/credit/time differs from native execution.");
        sale.CloseMerchant(); actual = StateHash(sale);
        if (actual != "34e9cb27ec4e30002e77a219dac09e51e05c491ef9951943e1ae39ad9d9f52fb")
            throw new InvalidOperationException($"Connected sale differs from native state: {actual}.");
        var overflow = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) overflow.Move(action);
        for (int i = 0; i < 3; i++) overflow.Buy(overflow.Snapshot().Merchant!.Stock[0].Handle);
        ushort walletHandle = ItemStore.Word(overflow.ItemRecords[0x6000], 43 + 14 * 5);
        var walletRecord = overflow.ItemRecords[walletHandle];
        ItemStore.Put32(walletRecord, 20, ItemStore.Read32(walletRecord, 12));
        var loose = overflow.Sell(overflow.Snapshot().Bag[0].Handle);
        if (loose.Wallet != 240 || loose.Bag.Length != 3 || loose.Clock != 476 || loose.Bag[^1].Name != "6 pieces of Gold" ||
            loose.Bag[^1].CanEquip || loose.Bag[^1].CanSell || !loose.Message.Contains("It's too heavy for your Purse", StringComparison.Ordinal))
            throw new InvalidOperationException("Sale credit did not expose the native loose-coin fallback/name/warning without increasing wallet funds.");
        var gear = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        foreach (ushort action in new ushort[] { 6, 7, 7 }) gear.Move(action);
        for (int i = 0; i < 3; i++) gear.Buy(gear.Snapshot().Merchant!.Stock[0].Handle);
        ushort armor = gear.Snapshot().Bag[0].Handle;
        gear.Equip(armor);
        if (ItemStore.Word(gear.Data, 0x4d0e) != 6 || gear.Snapshot().Clock != 476) throw new InvalidOperationException("Armor activation differs.");
        gear.Unequip(2);
        if (ItemStore.Word(gear.Data, 0x90) != 2 || gear.Snapshot().Clock != 576) throw new InvalidOperationException("Weapon removal differs.");
        gear.Equip(0x6004);
        if (ItemStore.Word(gear.Data, 0x90) != 4 || gear.Snapshot().Clock != 676) throw new InvalidOperationException("Weapon activation differs.");
        gear.Unequip(0);
        if (ItemStore.Word(gear.Data, 0x4d0e) != 0 || gear.Snapshot().Clock != 776) throw new InvalidOperationException("Armor removal differs.");
        gear.CloseMerchant(); actual = StateHash(gear, true);
        if (actual != "a8e793650c852d365966b24a8fecf010dcd99979a6a6cdf4ce7fbf2356c99cf8") throw new InvalidOperationException($"Connected equipment differs from native state: {actual}.");
        Console.WriteLine("PASS episode-one connected merchant: walking/entry, all26 stock items, purchases/rejection/restoration, currency/time, close and return match complete native heap/state.");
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
