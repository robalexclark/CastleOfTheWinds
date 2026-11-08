using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class WorldEffectContinuationSelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var items = new ItemStore(world, games[0]);
        var levels = new LevelWorld(world, items, games[0]);
        byte[] data = world.Player.Data;
        StartingSpellRecovery.ReadTable(games[0]).CopyTo(data, 0x63a);
        for (int index = 0; index < 10; index++) ItemStore.Put(data, 0x81c + index * 2, 0xffff);
        ItemStore.Put(data, 0x4d04, 1); ItemStore.Put32(data, 0x4d06, 0);
        data[0x4c57] = 4; data[0x4c58] = 9;
        ItemStore.Put(data, 0x4de0, 1); ItemStore.Put(data, 0x4de2, 0x67);

        var interrupted = levels.AdvanceTurns(600);
        if (interrupted.NativeResult || !levels.HasSpellChoice || levels.PendingSpellLevel != 2 || levels.PendingSpellChoices.Count == 0 ||
            data[0x4c57] != 4 || data[0x4c56] != 0)
            throw new InvalidDataException($"World expiry did not suspend at the pending level-up choice boundary: pending {levels.HasSpellChoice}, level {levels.PendingSpellLevel}, choices {levels.PendingSpellChoices.Count}, second {data[0x4c57]}, fiveSeconds {data[0x4c56]}, worldEffect {ItemStore.Word(data, 0x4de0)}:{ItemStore.Word(data, 0x4de2)}, level {ItemStore.Word(data, 0x4d04)}, experience {ItemStore.Read32(data, 0x4d06)}.");
        levels.ChooseLevelUpSpell(levels.PendingSpellChoices[0]);
        if (levels.HasSpellChoice || ItemStore.Word(data, 0x4d04) != 2 || data[0x4c57] != 4 || data[0x4c56] != 0)
            throw new InvalidDataException("Choosing a level-up spell did not resume and finish the calendar phases.");
        Console.WriteLine("PASS world-effect progression continuation: spell choice resumes world expiry and the remaining calendar phases.");
    }
}
