using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class InventoryMergeBoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var items = new ItemStore(world, games[0]);
        ushort source = items.CreateContainer(), target = items.CreateContainer(), nested = items.CreateContainer();
        ItemStore.Put(items.Record(source), 36, 1); ItemStore.Put(items.Record(source), 43, nested); ItemStore.Put(items.Record(nested), 10, source);
        byte[] before = world.Player.Data.ToArray(); var records = items.Records.ToDictionary(p => p.Key, p => p.Value.ToArray());
        int rejected = 0;
        try { items.MergeOrdinaryInventories(source, source); } catch (ArgumentException) { rejected++; }
        try { items.MergeOrdinaryInventories(items.PlayerSlot(14), source); } catch (NotSupportedException) { rejected++; }
        try { items.MergeOrdinaryInventories(target, source); } catch (NotSupportedException) { rejected++; }
        if (rejected != 3 || !before.SequenceEqual(world.Player.Data) || records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Unsupported inventory merge mutated ownership or totals before rejection.");
        Console.WriteLine("PASS inventory merge boundaries: aliases, purse stacking and nested transfers reject before data/ownership mutation.");
    }
}
