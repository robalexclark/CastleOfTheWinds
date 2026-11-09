using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct EntityActivation(bool Visible, bool Due);

public static class EntityActivationRules
{
    // Native1090:0874 mode1 prefix, before the action loop.
    public static EntityActivation Prepare(Span<byte> entity, byte awarenessRange, ushort distance, bool lineOfSight,
        byte playerCellFlags, MapPosition player, uint currentClock, Func<ushort, ushort> random)
    {
        if (entity.Length < 38) throw new ArgumentException("Expected a complete creature record.", nameof(entity));
        if (player.X is < 0 or > 255 || player.Y is < 0 or > 255) throw new ArgumentOutOfRangeException(nameof(player));
        ArgumentNullException.ThrowIfNull(random);
        bool visible = lineOfSight && (distance < awarenessRange || (playerCellFlags & 4) != 0);
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(entity[10..]);
        if (CanAttemptWake(flags, distance, awarenessRange, visible) &&
            ((entity[10] & 128) != 0 || random(2) != 0)) entity[10] |= 1;
        if ((entity[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(entity[14..], currentClock);
            return new(visible, false);
        }
        if (visible) { entity[24] = (byte)player.Y; entity[25] = (byte)player.X; }
        return new(visible, BinaryPrimitives.ReadUInt32LittleEndian(entity[14..]) < currentClock);
    }

    public static bool CanAttemptWake(ushort flags, ushort distance, byte awarenessRange, bool visible) =>
        (flags & 0x201) == 0 && distance < awarenessRange && visible;

    // Native1090:1452: positional capability query or flag80, followed by attack descriptor flags.
    public static bool HasSpecialAttack(ReadOnlySpan<byte> entity, bool positionAllows)
    {
        if (entity.Length < 34 || entity.Length < 34 + entity[18] * 4) throw new ArgumentException("Truncated creature attacks.", nameof(entity));
        if (!positionAllows && (entity[10] & 128) == 0) return false;
        for (int i = 0; i < entity[18]; i++) if ((entity[35 + i * 4] & 1) != 0) return true;
        return false;
    }
}
