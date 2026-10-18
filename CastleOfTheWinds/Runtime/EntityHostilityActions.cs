using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EntityHostilityActions
{
    public static void Alert(RecoveredOpeningGame world, ItemStore items, NeImage image, byte[] entity)
    {
        byte[] data = world.Player.Data;
        if ((entity[27] & 2) != 0) throw new NotSupportedException("Linked-group hostility still requires recovery.");
        bool all = entity[0] == 16 || (entity[27] & 1) != 0;
        var origin = new MapPosition(entity[23], entity[22]); var graphics = image.Data(image.Segments[20]);
        ushort listHandle = ItemStore.Word(data, 0x4eba); if (listHandle == 0) return;
        byte[] list = items.Record(listHandle);
        for (int i = 0; i < ItemStore.Word(list, 0); i++)
        {
            byte[] other = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (!all && (other[0] != entity[0] || other[1] != entity[1])) continue;
            bool visible = VisibilityRules.HasLineOfSight(new(other[23], other[22]), origin, p => (graphics[0x10e + data[0xce2 + (p.Y * 64 + p.X) * 3] * 4] & 64) == 0);
            if (visible) { other[10] |= 5; other[24] = data[0x4d1c]; other[25] = data[0x4d1d]; }
        }
    }
}
