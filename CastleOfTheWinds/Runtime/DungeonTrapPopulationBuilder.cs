using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonTrapPopulationBuilder
{
    // Episode I 1050:1e02; additional traps may share an existing floor-item object.
    public static void Populate(byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort level = ItemStore.Word(data, 0x96);
        if (level > 21) throw new NotSupportedException("Native1050:1e02 requires a represented level metadata record."); // recovery-guard: e1-level-cache-transition
        short width = (short)ItemStore.Word(data, 0x482), height = (short)ItemStore.Word(data, 0x480);
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentException("Invalid dungeon map dimensions.");
        ushort depth = ItemStore.Word(data, 0x3d88 + level * 36);
        var first = OriginalRandomRules.Next(random, depth); random = first.State;
        short count = unchecked((short)(first.Value + (uint)ItemStore.Word(data, 0xa2) * ItemStore.Word(data, 0x4c60)));
        var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
        try
        {
            for (int placed = 0; placed < count; placed++)
            {
                var point = FloorPlacementRules.Find(data.AsSpan(0xce2, height * 192), width, height, player, 1,
                    index => { var obj = objects[index]; return new(ItemStore.Word(obj, 0), ItemStore.Word(obj, 2), obj[4], obj[5], ItemStore.Word(obj, 6)); }, ref random);
                if (point is null) return;
                ushort kind = LevelSelectionRules.Select(0, depth, data.AsSpan(0x50a, 24), ref random);
                if (kind == 11 && level is 6 or 20) kind = 3;
                int cell = 0xce2 + (point.Value.Y * 64 + point.Value.X) * 3; byte index = data[cell + 2];
                if (index == 0)
                {
                    var occupied = new bool[256]; foreach (byte key in objects.Keys) occupied[key] = true;
                    index = MapObjectAllocation.FindFreeSlot(occupied); data[cell + 2] = index;
                    if (index == 0) continue;
                    objects.Add(index, new byte[8]); ushort handle = items.ReserveHandle(); objectHandles.Add(index, handle); ItemStore.Put(data, 0x4960 + index * 2, handle);
                }
                data[cell] = 34; data[cell + 1] |= 0x11; objects[index][4] = (byte)((objects[index][4] & 128) | kind);
            }
        }
        finally { ItemStore.Put32(data, 0x4eb2, random); }
    }
}
