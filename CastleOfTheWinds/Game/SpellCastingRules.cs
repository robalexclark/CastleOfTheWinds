namespace CastleOfTheWinds.Game;

public readonly record struct StarterSpellMana(bool Accepted, bool Prompted, bool RefreshMana, short Mana, ushort ConstitutionDrain);

public static class SpellCastingRules
{
    // Native00e4/0332 sign-extend the captured word before unsigned1058:10b8 arithmetic.
    internal static ushort ScaleDuration(ushort duration, ushort factor, ushort divisor)
        => ActionCostRules.ScaleRatio(unchecked((uint)(int)(short)duration), factor, divisor);

    // Episode I 10a8:00f3..0173; all six initial spells have learned mana cost one.
    public static StarterSpellMana DebitStarterMana(short mana, bool continueOverdraw, ref uint randomState)
        => DebitMana(mana, 1, continueOverdraw, ref randomState);

    // Learned cost is a signed byte in the original spell record.
    public static StarterSpellMana DebitMana(short mana, sbyte cost, bool continueOverdraw, ref uint randomState)
    {
        bool prompted = mana < cost;
        if (prompted && !continueOverdraw) return new(false, true, false, mana, 0);
        mana = unchecked((short)(mana - cost));
        ushort drain = 0;
        if (mana < 0)
        {
            var roll = OriginalRandomRules.Next(randomState, 100); randomState = roll.State;
            if (roll.Value < unchecked((short)(mana * -20)))
            {
                roll = OriginalRandomRules.Next(randomState, 6); randomState = roll.State;
                drain = (ushort)(roll.Value + 5);
            }
        }
        return new(true, prompted, true, mana, drain);
    }

    // Episode I 1080:0abe..0b2c: unsigned low-word product/addition, then unsigned maximum-health cap.
    public static ushort HealMinorWounds(ushort health, ushort maximumHealth)
        => HealWounds(health, maximumHealth, 8, 20);

    public static ushort HealMediumWounds(ushort health, ushort maximumHealth)
        => HealWounds(health, maximumHealth, 16, 40);

    public static ushort HealMajorWounds(ushort health, ushort maximumHealth)
        => HealWounds(health, maximumHealth, 24, 60);

    internal static ushort HealWounds(ushort health, ushort maximumHealth, ushort minimum, ushort percent)
    {
        int amount = Math.Max(minimum, unchecked((ushort)(maximumHealth * percent)) / 100);
        return Math.Min(unchecked((ushort)(health + amount)), maximumHealth);
    }
}
