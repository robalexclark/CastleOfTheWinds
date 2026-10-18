using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EntityHandlerRules
{
    // Native1090:07a4 dispatch. Species0,17,36,55,74 keep unrecovered handlers; species54 (Giant Bat) runs the
    // recovered1090:0b9a wrapper and every other creature runs the default1090:0874 AI. The dispatcher's fourth
    // argument is1 on the original scheduler turn path, which is the only caller here.
    public static bool Run(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(action); ArgumentNullException.ThrowIfNull(redraw);
        return entity[1] == 54
            ? RunGiantBat(data, entity, awarenessRange, definitions, random, action, redraw)
            : EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }

    // Native1090:0b9a. An awake, due Giant Bat adjacent to the player draws one gameplay RNG(2); a nonzero value
    // flits instead of acting: clear byte26, run the1090:14b2 random step, redraw the original coordinates and catch
    // the clock up to the current time. Any failed condition falls through to the default AI.
    static bool RunGiantBat(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        uint Now() => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3cfa));
        MapPosition origin = new(entity[23], entity[22]);
        if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) < Now() && (entity[10] & 1) != 0 &&
            MovementRules.GetDistance(origin, new MapPosition(data[0x4d1d], data[0x4d1c])) == 1 && random(2) != 0)
        {
            entity[26] = 0;
            action(EntityActionRoutine.RandomStep);
            redraw(origin);
            if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) < Now()) BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), Now());
            return false;
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }
}
