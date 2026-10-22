using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EntityHostilityActions
{
    public static void Alert(RecoveredOpeningGame world, ItemStore items, NeImage image, byte[] entity, Action? afterAlert = null)
    {
        byte[] data = world.Player.Data;
        bool linked = entity[0] != 16 && (entity[27] & 2) != 0;
        bool all = entity[0] == 16 || (entity[27] & 1) != 0;
        var origin = new MapPosition(entity[23], entity[22]); var graphics = image.Data(image.Segments[20]);
        ushort listHandle = ItemStore.Word(data, 0x4eba);
        if (listHandle == 0) { afterAlert?.Invoke(); return; }
        byte[] list = items.Record(listHandle);
        for (int i = 0; i < ItemStore.Word(list, 0); i++)
        {
            byte[] other = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (linked ? (other[27] & 2) == 0 : !all && (other[0] != entity[0] || other[1] != entity[1])) continue;
            if (!linked && !VisibilityRules.HasLineOfSight(new(other[23], other[22]), origin,
                p => (graphics[0x10e + data[0xce2 + (p.Y * 64 + p.X) * 3] * 4] & 64) == 0)) continue;
            other[10] |= 5; other[24] = data[0x4d1c]; other[25] = data[0x4d1d];
        }
        afterAlert?.Invoke();
    }
}
