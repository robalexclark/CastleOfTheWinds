using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonItemPopulationBuilder
{
    // Episode I 1050:1b90; successful logical allocation, preserving partial placement on early return.
    public static void Populate(NeImage image, byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> objectHandles, ref uint random, Action<string>? message = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort level = ItemStore.Word(data, 0x96);
        if (level > 21) throw new NotSupportedException("Native1050:1b90 requires a represented level metadata record."); // recovery-guard: e1-level-cache-transition
        short width = (short)ItemStore.Word(data, 0x482), height = (short)ItemStore.Word(data, 0x480);
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentException("Invalid dungeon map dimensions.");
        foreach (var pair in objects)
            if (pair.Key == 0 || pair.Value.Length != 8 || !objectHandles.TryGetValue(pair.Key, out var handle) || handle == 0 || ItemStore.Word(data, 0x4960 + pair.Key * 2) != handle)
                throw new ArgumentException("Expected resolved dungeon object records and handles.");
        var factory = new GeneratedItemFactory(items, image, data, message);
        ushort depth = ItemStore.Word(data, 0x3d88 + level * 36);
        var counts = DungeonItemPopulationRules.Counts(level, depth, ItemStore.Word(data, 0x4c60));
        var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
        try
        {
            for (int pass = 0; pass < 2; pass++)
                for (int placed = 0; placed < (pass == 0 ? counts.Items : counts.Coins); placed++)
                {
                    var point = FloorPlacementRules.Find(data.AsSpan(0xce2, height * 192), width, height, player, 2,
                        index => { var obj = objects[index]; return new(ItemStore.Word(obj, 0), ItemStore.Word(obj, 2), obj[4], obj[5], ItemStore.Word(obj, 6)); }, ref random);
                    if (point is null) return;
                    int cell = 0xce2 + (point.Value.Y * 64 + point.Value.X) * 3 + 2; byte index = data[cell];
                    if (index == 0)
                    {
                        var occupied = new bool[256]; foreach (byte key in objects.Keys) occupied[key] = true;
                        index = MapObjectAllocation.FindFreeSlot(occupied); data[cell] = index;
                        if (index == 0) continue;
                        objects.Add(index, new byte[8]); ushort handle = items.ReserveHandle(); objectHandles.Add(index, handle); ItemStore.Put(data, 0x4960 + index * 2, handle);
                    }
                    var record = objects[index]; ushort container = items.CreateContainer(); ItemStore.Put(record, 2, container);
                    ushort item = factory.Create(new(pass == 0 ? (ushort)32 : (ushort)0, 0, pass == 0 ? (ushort)0 : (ushort)18, depth), ref random);
                    if (item == 0 || !items.Append(container, item, false))
                    {
                        if (item != 0) items.FreeInventory(item);
                        items.FreeInventory(container); ItemStore.Put(record, 2, 0); return;
                    }
                }
        }
        finally { ItemStore.Put32(data, 0x4eb2, random); }
    }
}
