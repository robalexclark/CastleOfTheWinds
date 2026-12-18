namespace CastleOfTheWinds.Game;

public static class MagicArrowRules
{
    // Native10a8:094a..096c; five-tile shots use no RNG, with signed16-bit comparisons/wrapping.
    public static bool Hits(ushort distance, ref uint random, RandomStepProvider? next = null)
    {
        if (unchecked((short)distance) <= 5) return true;
        var roll = (next ?? OriginalRandomRules.Next)(random, 100); random = roll.State;
        return unchecked((short)((distance - 5) * 5)) <= roll.Value;
    }

    // Native1090:3108, before group hostility and damage; immunity does not suppress this reaction.
    public static void ReactToHit(Span<byte> entity, MapPosition player)
    {
        if (entity.Length < 28) throw new ArgumentException("Expected original creature record.", nameof(entity));
        if ((uint)player.X >= 64 || (uint)player.Y >= 64) throw new ArgumentOutOfRangeException(nameof(player));
        entity[10] = (byte)((entity[10] | 0x85) & 0xf7);
        entity[26] = unchecked((byte)(entity[26] - 10));
        entity[24] = (byte)player.Y; entity[25] = (byte)player.X;
    }
}
