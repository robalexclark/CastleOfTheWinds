namespace CastleOfTheWinds.Game;

public readonly record struct CreatureDamage(ushort Amount, bool Halved);

public static class CreatureDamageRules
{
    // Native1090:1c7a and2c0c; source species words are CS:00c7 and00c9 +species*18.
    public static bool IsImmune(ushort attack, ushort traits, ushort secondaryTraits)
    {
        if (attack > 36) throw new ArgumentOutOfRangeException(nameof(attack));
        if (attack is 8 or 9 or 14 or 17 or 18 or 19 or 35) return (secondaryTraits & 1) != 0;
        ushort mask = attack switch
        {
            0 or 20 or 21 or 22 or 28 or 29 or 30 or 31 or 32 or 34 => 0x10,
            1 or 23 => 1, 2 or 24 => 2, 3 or 25 => 8, 4 or 26 => 4,
            5 or 6 or 7 or 13 or 27 => 0x20, 15 => 0x100, 16 => 0x80, _ => 0
        };
        return (traits & mask) != 0;
    }

    // Native1090:1d44: halving wins over vulnerability; vulnerability wraps before division.
    public static CreatureDamage Modify(ushort attack, ushort damage, ushort traits, ushort vulnerabilityTraits)
    {
        if (attack > 36) throw new ArgumentOutOfRangeException(nameof(attack));
        ushort resistance = attack switch
        {
            0 or 20 or 21 or 22 or 28 or 29 or 30 or 31 or 32 or 34 => 0x4000,
            1 or 23 => 0x400, 2 or 24 => 0x800, 3 or 25 => 0x2000, 4 or 26 => 0x1000,
            5 or 6 or 7 or 13 or 27 => 0x8000, _ => 0
        };
        if ((traits & resistance) != 0) return new((ushort)(damage >> 1), true);
        ushort vulnerability = attack switch { 1 or 23 => 2, 2 or 24 => 4, 3 or 25 => 0x1000, _ => 0 };
        return new((vulnerabilityTraits & vulnerability) != 0 ? (ushort)(unchecked((ushort)(damage << 2)) / 3) : damage, false);
    }
}
