using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EntityHandlerRules
{
    // Native1090:07a4 dispatch. Species0,36,55,74 keep unrecovered handlers; species17 (Gruesome Troll) runs the
    // recovered1090:0c6a regeneration prefix, species54 (Giant Bat) runs the recovered1090:0b9a wrapper and every
    // other creature runs the default1090:0874 AI. The dispatcher's fourth argument is1 on the original scheduler
    // turn path, which is the only caller here.
    public static bool Run(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(action); ArgumentNullException.ThrowIfNull(redraw);
        return entity[1] switch
        {
            17 => RunGruesomeTroll(data, entity, awarenessRange, definitions, random, action, redraw),
            54 => RunGiantBat(data, entity, awarenessRange, definitions, random, action, redraw),
            _ => EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw)
        };
    }

    // Native1090:0c6a. A wounded Gruesome Troll heals one signed health point per twenty time units: a zero
    // offset30 timer is armed at the low time word plus20, a due one adds a point and advances the timer by20.
    // Each branch is independent of the32-bit entity clock, and everything then falls through to the default AI.
    static bool RunGruesomeTroll(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        short health = (short)BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(2));
        if (health < (short)BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(4)))
        {
            ushort timer = BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(30));
            ushort now = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cfa));
            if (timer == 0) BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(30), (ushort)(now + 20));
            else if (timer < now)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(2), unchecked((ushort)(health + 1)));
                BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(30), (ushort)(timer + 20));
            }
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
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
