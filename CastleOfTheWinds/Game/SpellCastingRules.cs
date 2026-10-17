namespace CastleOfTheWinds.Game;

public readonly record struct StarterSpellMana(bool Accepted, bool Prompted, bool RefreshMana, short Mana, ushort IntelligenceDrain);

public static class SpellCastingRules
{
    // Episode I 10a8:00f3..0173; all six initial spells have learned mana cost one.
    public static StarterSpellMana DebitStarterMana(short mana, bool continueOverdraw, ref uint randomState)
    {
        bool prompted = mana < 1;
        if (prompted && !continueOverdraw) return new(false, true, false, mana, 0);
        mana = unchecked((short)(mana - 1));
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
    {
        int amount = Math.Max(8, unchecked((ushort)(maximumHealth * 20)) / 100);
        return Math.Min(unchecked((ushort)(health + amount)), maximumHealth);
    }
}
