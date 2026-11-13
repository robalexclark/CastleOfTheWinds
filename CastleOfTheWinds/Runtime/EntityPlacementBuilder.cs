using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class EntityPlacementBuilder
{
    public static bool PlaceUnpositioned(byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> handles, ushort actor, MapPosition point, ReadOnlySpan<byte> directions,
        bool allowNativeCollision = false)
    {
        short width = (short)ItemStore.Word(data, 0x482), height = (short)ItemStore.Word(data, 0x480);
        if (data[0xce2 + (point.Y * 64 + point.X) * 3] == 16)
            throw new NotSupportedException("Detached creature placement on a closed door needs its separate native branch.");
        byte[] entity = items.Record(actor); entity[22] = 255;
        var indices = new byte[height * 64]; var typed = new MapObjectRecord?[256];
        for (int cell = 0; cell < indices.Length; cell++) indices[cell] = data[0xce4 + cell * 3];
        foreach (var pair in objects)
        {
            byte[] obj = pair.Value;
            typed[pair.Key] = new(ItemStore.Word(obj, 0), ItemStore.Word(obj, 2), obj[4], obj[5], ItemStore.Word(obj, 6));
        }
        var placement = EntityRelocationRules.Commit(null, point, width, height, actor, entity[21], ItemStore.Read32(entity, 14), entity[7], entity[6], indices, typed, directions, allowNativeCollision);
        if (!placement.Success) return false;
        byte slot = indices[point.Y * 64 + point.X];
        if (!objects.TryGetValue(slot, out var record))
        {
            record = new byte[8]; objects.Add(slot, record);
            ushort handle = ItemStore.Word(data, 0x4960);
            if (handle == 0) handle = items.ReserveHandle(); else ItemStore.Put(data, 0x4960, 0);
            handles.Add(slot, handle); ItemStore.Put(data, 0x4960 + slot * 2, handle);
        }
        ItemStore.Put(record, 0, actor); data[0xce4 + (point.Y * 64 + point.X) * 3] = slot;
        entity[22] = (byte)point.Y; entity[23] = (byte)point.X; entity[21] = placement.Direction; ItemStore.Put32(entity, 14, placement.Clock);
        return true;
    }
}
