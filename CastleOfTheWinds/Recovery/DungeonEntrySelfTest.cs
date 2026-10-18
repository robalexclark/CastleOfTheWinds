using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

// Public-loader integration for the procedural levels: the generated chain town -> area1 -> area2 -> area3
// must construct, place the player on the generated staircase and round-trip through the level cache.
public static class DungeonEntrySelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0];
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Procedural entry evidence is episode-one only.");

        int reads = 0;
        var start = new DateTime(1993, 8, 7, 14, 22, 9);
        var initial = OpeningGameRecovery.Create(image, new byte[] { 45, 45, 45, 45 });
        var store = new ItemStore(initial, image);
        // A clock that advances on every native read: a regenerated level would sample a different seed.
        var levels = new LevelWorld(initial, store, image, readLocalClock: () => start.AddMinutes(reads++));
        byte[] data = initial.Player.Data;
        data[0x4eb6] = 1; ItemStore.Put32(data, 0x3cfa, 12345678);

        levels.Enter(1, 0);
        levels.Enter(2, 0);
        if (!levels.CanEnter(3, 0)) throw new InvalidDataException("The generated area3 remains guarded.");
        // Only the levels carrying the complete constructor proof are admitted.
        foreach (ushort guarded in new ushort[] { 6, 7, 21 }) if (levels.CanEnter(guarded, 0))
            throw new InvalidDataException($"Unproven level {guarded} was admitted.");
        levels.Enter(3, 0);

        if (ItemStore.Word(data, 0x96) != 3) throw new InvalidDataException("Area3 transition did not select the generated level.");
        if (levels.World.Width != 48 || levels.World.Height != 48) throw new InvalidDataException("Area3 dimensions differ from the original metadata.");
        int metadata = 0x3d86 + 3 * 36;
        int entryX = data[metadata + 13], entryY = data[metadata + 12];
        if (entryX == 0 && entryY == 0) throw new InvalidDataException("Area3 entry coordinates were not generated.");
        if (data[0x4d1d] != entryX || data[0x4d1c] != entryY)
            throw new InvalidDataException("Arrival did not use the constructor-updated entry coordinates.");
        if (data[0xce2 + (entryY * 64 + entryX) * 3] != 18)
            throw new InvalidDataException("The area3 up staircase terrain does not match its connection entry.");
        for (int i = 2; i <= 3; i++)
        {
            int connection = metadata + 12 + i * 4;
            if (data[connection] == 0 && data[connection + 1] == 0) throw new InvalidDataException($"Area3 connection {i} was not placed.");
            if (data[connection + 2] != 4) throw new InvalidDataException($"Area3 connection {i} does not lead to the next generated level.");
        }
        ushort registry = ItemStore.Word(data, 0x4eba);
        if (registry == 0 || ItemStore.Word(store.Record(registry), 0) == 0)
            throw new InvalidDataException("Area3 population registered no creatures.");
        byte[] map = data.AsSpan(0xce2, 0x3000).ToArray();
        int entryHandleCount = levels.ObjectHandles.Count;

        // Leaving and revisiting must restore the cached level rather than regenerate it.
        levels.Enter(2, 2);
        if (ItemStore.Word(data, 0x96) != 2 || data[0x4d1d] != 29 || data[0x4d1c] != 3)
            throw new InvalidDataException("The return to the second area did not restore its original entry.");
        levels.Enter(3, 0);
        if (!map.AsSpan().SequenceEqual(data.AsSpan(0xce2, 0x3000)))
            throw new InvalidDataException("The revisited generated level differs from its cached construction.");
        if (levels.ObjectHandles.Count != entryHandleCount)
            throw new InvalidDataException("The revisited generated level changed its object handles.");
        if (data[0x4d1d] != entryX || data[0x4d1c] != entryY)
            throw new InvalidDataException("The revisited generated level did not restore the staircase arrival.");

        // Prove the cache comparison above is not vacuous: a later clock yields a different generation.
        int laterReads = 0;
        var later = OpeningGameRecovery.Create(image, new byte[] { 45, 45, 45, 45 });
        var laterStore = new ItemStore(later, image);
        var laterLevels = new LevelWorld(later, laterStore, image, readLocalClock: () => start.AddDays(3).AddMinutes(laterReads++));
        later.Player.Data[0x4eb6] = 1; ItemStore.Put32(later.Player.Data, 0x3cfa, 12345678);
        laterLevels.Enter(1, 0); laterLevels.Enter(2, 0); laterLevels.Enter(3, 0);
        if (map.AsSpan().SequenceEqual(later.Player.Data.AsSpan(0xce2, 0x3000)))
            throw new InvalidDataException("Distinct sampled seeds produced an identical generated level.");

        Console.WriteLine("PASS generated dungeon entry: area3 constructs through the public loader, places the player on the constructor-generated staircase, registers its population, chains the next level and round-trips the level cache without regeneration.");
    }
}
