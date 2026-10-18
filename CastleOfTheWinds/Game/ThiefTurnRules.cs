using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ThiefTurnRules
{
    // Native1090:1140 mode1; item and relocation ownership stays with LevelWorld.
    public static bool Run(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw,
        ThiefTurnActions nativeActions)
    {
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3cfa));
        MapPosition origin = new(entity[23], entity[22]), player = new(data[0x4d1d], data[0x4d1c]);
        ushort distance = (ushort)MovementRules.GetDistance(origin, player);
        bool sight = VisibilityRules.HasLineOfSight(origin, player, p => (definitions[data[0xce2 + (p.Y * 64 + p.X) * 3]] & 64) == 0);
        if ((BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(10)) & 0x201) == 0 && distance < awarenessRange && sight && random(2) != 0)
            entity[10] |= 1;
        if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) >= now || (entity[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), now);
            return false;
        }

        entity[26] = 0;
        if ((entity[30] & 1) == 0 && distance == 1 && random(2) != 0)
        {
            ushort stolen = nativeActions.Steal();
            if (stolen != 0)
            {
                if (stolen != 1) nativeActions.KeepItem(stolen);
                entity[30] |= 1;
            }
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), now);
            return true;
        }
        if ((entity[30] & 3) == 1 && distance == 1 && random(3) == 0)
        {
            nativeActions.Message(0x2d1);
            nativeActions.Escape();
            entity[30] |= 2;
            BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(32), 0x2d0);
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), now);
            return true;
        }
        if ((entity[30] & 2) != 0)
        {
            ushort remaining = unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(32)) - 1));
            BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(32), remaining);
            if (remaining == 0)
            {
                nativeActions.ExpireContents();
                BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(30), 0);
            }
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }
}
