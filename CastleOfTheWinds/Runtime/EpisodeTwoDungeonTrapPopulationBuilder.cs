using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonTrapPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 5 ||
            ItemStore.Word(data, 0x0388) != 24 + level * 8 || ItemStore.Word(data, 0x038a) != 24 + level * 8)
            throw new NotSupportedException("C2 additional dungeon traps are recovered only for captured levels three through five.");
        if (random != ItemStore.Read32(data, 0x4fca))
            throw new ArgumentException("C2 trap population RNG differs from DS:4fca.", nameof(random));

        ushort depth = ItemStore.Word(data, 0x3d98 + level * 36);
        RandomStep draw = EpisodeTwoRandomRules.Next(random, depth);
        random = draw.State;
        short attempts = unchecked((short)(draw.Value + ItemStore.Word(data, 0x00a2) * ItemStore.Word(data, 0x4d66)));
        try
        {
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                MapPosition? point = EpisodeTwoDungeonFloorPlacementRules.Find(data, 1, index =>
                {
                    if (!objects.TryGetValue(index, out byte[]? record) || record.Length != 8)
                        throw new InvalidDataException("C2 trap selector references an unrecovered map object.");
                    return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                        ItemStore.Word(record, 6));
                }, ref random);
                if (point is null) return;

                ushort kind = EpisodeTwoLevelSelectionRules.Select(0, data.AsSpan(0x0412, 24), depth, ref random);
                if (kind == 11 && ItemStore.Word(data, 0x0096) == 0x1b) kind = 3;
                int cell = 0x0cf2 + (point.Value.X * 64 + point.Value.Y) * 3;
                byte index = data[cell + 2];
                if (index == 0)
                {
                    bool[] occupied = new bool[256];
                    foreach (byte existing in objects.Keys) occupied[existing] = true;
                    index = MapObjectAllocation.FindFreeSlot(occupied);
                    data[cell + 2] = index;
                    if (index == 0) continue;
                    byte[] record = new byte[8];
                    ushort handle = items.ReserveHandle();
                    objects.Add(index, record);
                    objectHandles.Add(index, handle);
                    ItemStore.Put(data, 0x4a66 + index * 2, handle);
                }
                if (!objects.TryGetValue(index, out byte[]? mapObject) || mapObject.Length != 8)
                    throw new InvalidDataException("C2 trap allocation returned an unresolved map object.");
                data[cell] = 0x22;
                data[cell + 1] |= 0x11;
                mapObject[4] = (byte)((mapObject[4] & 0x80) | kind);
            }
        }
        finally { ItemStore.Put32(data, 0x4fca, random); }
    }
}
