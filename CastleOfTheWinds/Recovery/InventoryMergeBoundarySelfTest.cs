using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class InventoryMergeBoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var items = new ItemStore(world, games[0]);
        ushort source = items.CreateContainer(), target = items.CreateContainer(), nested = items.CreateContainer(), empty = items.CreateContainer(), malformedPurse = items.CreateContainer();
        items.Record(malformedPurse)[0] = 16; items.Record(malformedPurse)[1] = 13;
        ItemStore.Put(items.Record(source), 36, 1); ItemStore.Put(items.Record(source), 43, nested);
        ItemStore.Put(items.Record(nested), 36, 1); ItemStore.Put(items.Record(nested), 43, source);
        byte[] before = world.Player.Data.ToArray(); var records = items.Records.ToDictionary(p => p.Key, p => p.Value.ToArray());
        items.RequireOrdinaryMerge(items.PlayerSlot(14), empty);
        int rejected = 0;
        try { items.MergeOrdinaryInventories(source, source); } catch (ArgumentException) { rejected++; }
        try { items.MergeOrdinaryInventories(items.PlayerSlot(14), source); } catch (InvalidDataException) { rejected++; }
        try { items.MergeOrdinaryInventories(target, source); } catch (InvalidDataException) { rejected++; }
        try { items.MergeOrdinaryInventories(malformedPurse, empty); } catch (InvalidDataException) { rejected++; }
        if (rejected != 4 || !before.SequenceEqual(world.Player.Data) || records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Unsupported inventory merge mutated ownership or totals before rejection.");
        CheckPurseAlias(games[0]);
        Console.WriteLine("PASS inventory merge boundaries: aliases, cyclic ownership and malformed purses refuse; valid purses pass preflight without mutation.");
    }
    static void CheckPurseAlias(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        ushort target = items.PlayerSlot(14); byte[] purse = items.Record(target);
        byte[] raw = purse.ToArray(); ItemStore.Put(raw, 10, 0);
        for (int index = 0; index < 4; index++) ItemStore.Put(raw, 43 + index * 5, 0);
        ushort source = items.Allocate(raw);
        byte[] data = world.Player.Data; ItemStore.Put(data, 0, 0x500);
        data[0x500] = 13; data[0x501] = 1; data[0x509] = 9;
        ItemStore.Put32(data, 0x512, 7);
        uint targetWeight = ItemStore.Read32(purse, 12), targetBulk = ItemStore.Read32(purse, 16), sourceWeight = ItemStore.Read32(raw, 12);
        int count = items.Records.Count;
        if (items.Append(target, source) || items.Records.Count != count ||
            ItemStore.Read32(raw, 12) != unchecked(sourceWeight - 7) ||
            ItemStore.Read32(purse, 12) != targetWeight + 120 || ItemStore.Read32(purse, 16) != targetBulk + 200 ||
            ItemStore.Read32(items.Record(items.Contents(target)[0]), 18) != 7 || ItemStore.Read32(data, 0x512) != 0)
            throw new InvalidDataException("Native0162 must return zero after1834 transfers all four live aliases, subtracting raw quantities and adding item contributions.");
        ItemStore.Put(data, 0, 0xffed);
        byte[] before = data.ToArray(); var records = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { items.TransferPurse(target, source); }
        catch (NotSupportedException error) { refused = error.Message.Contains("adjacent-segment", StringComparison.Ordinal); }
        if (!refused || !before.SequenceEqual(data) || records.Any(pair => !pair.Value.SequenceEqual(items.Record(pair.Key))))
            throw new InvalidDataException("Unrepresented1834 alias operands must still refuse atomically.");
    }

}
