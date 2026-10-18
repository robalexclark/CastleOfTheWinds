using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class WorldSchedulerBoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0]);
        byte[] data = world.Player.Data; data[0x4d28] = 17; byte[] initial = data.ToArray();
        var records = items.Records.ToDictionary(p => p.Key, p => p.Value.ToArray()); int checks = 0;
        foreach (int offset in new[] { 0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e, 0x3d88, 0x4cf4, 0x4c53 })
        {
            initial.CopyTo(data, 0);
            if (offset is 0x4cf4 or 0x4c53) data[offset] = 255; else ItemStore.Put(data, offset, 1);
            byte[] before = data.ToArray(); bool rejected = false;
            try { levels.AdvanceTurns(25); } catch (NotSupportedException) { rejected = true; } catch (ArgumentOutOfRangeException) { rejected = true; } catch (InvalidDataException) when (offset == 0x4ce6) { rejected = true; }
            if (!rejected || !data.SequenceEqual(before) || records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
                throw new InvalidDataException("Rejected scheduler state mutated clock, penalty, data or ownership.");
            checks++;
        }
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4154, 1); byte[] zeroBefore = data.ToArray();
        if (!levels.AdvanceTurns(0).NativeResult || !data.SequenceEqual(zeroBefore)) throw new InvalidDataException("Zero-time scheduler call changed state.");
        Console.WriteLine($"PASS world scheduler boundaries: {checks} unsupported effect/invalid expiry storage/spawn/debuff/calendar rejections preserve data/ownership; zero time is a no-op.");
    }
}
