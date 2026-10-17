namespace CastleOfTheWinds.Game;

public readonly record struct AttributeComponents(sbyte Base, sbyte Modifier4, sbyte Modifier2, sbyte Modifier8, byte Effective);
public readonly record struct DerivedAttributeState(short Health, short MaxHealth, short Mana, short MaxMana,
    short LevelWord, short Defense, short Word4d10, short Word4d12);
public readonly record struct AttributeChange(AttributeComponents Components, DerivedAttributeState Derived,
    byte DeathRequests, byte[] StatusRefreshes);

public static class AttributeEffectRules
{
    // Episode I 1080:118e/15a0. shortcut: inventory capacity and display text are omitted; add them when integrating inventory/UI.
    public static AttributeChange Change(int attribute, AttributeComponents components, DerivedAttributeState derived, ushort flags, short delta)
    {
        if ((uint)attribute > 3) throw new ArgumentOutOfRangeException(nameof(attribute));
        if (components.Effective > 100) throw new ArgumentOutOfRangeException(nameof(components));
        byte deaths = 0;
        var refreshes = new List<byte>(2);
        UpdateDerived(components.Effective, -1);
        sbyte Add(sbyte value) => unchecked((sbyte)(value + delta));
        if ((flags & 1) != 0) components = components with { Base = (sbyte)Math.Max(0, (int)Add(components.Base)) };
        else if ((flags & 2) != 0) components = components with { Modifier2 = Add(components.Modifier2) };
        else if ((flags & 4) != 0) components = components with { Modifier4 = Add(components.Modifier4) };
        else if ((flags & 8) != 0) components = components with { Modifier8 = Add(components.Modifier8) };
        int sum = components.Base + components.Modifier4 + components.Modifier2 + components.Modifier8;
        if (sum < 0) deaths++;
        components = components with { Effective = (byte)Math.Clamp(sum, 0, 100) };
        UpdateDerived(components.Effective, 1);
        return new(components, derived, deaths, refreshes.ToArray());

        void UpdateDerived(int value, int factor)
        {
            short AddWord(short current, int amount) => unchecked((short)(current + amount));
            int amount;
            switch (attribute)
            {
                case 0:
                    amount = value > 60 ? (value - 60) / 4 : value < 32 ? (value - 32) / 4 : 0;
                    derived = derived with { Word4d12 = AddWord(derived.Word4d12, amount * factor) };
                    break;
                case 1:
                    amount = (value > 64 ? (value - 64) / 3 : value < 32 ? -((32 - value) / 4) : 0) * factor * derived.LevelWord;
                    derived = derived with { Mana = AddWord(derived.Mana, amount), MaxMana = AddWord(derived.MaxMana, amount) };
                    refreshes.Add(1);
                    break;
                case 2:
                    amount = (value > 56 ? (value - 56) / 4 : value < 32 ? -((32 - value) / 4) : 0) * factor * derived.LevelWord;
                    derived = derived with { Health = AddWord(derived.Health, amount), MaxHealth = AddWord(derived.MaxHealth, amount) };
                    refreshes.Add(0);
                    if (factor == 1 && derived.Health <= 0) deaths++;
                    break;
                case 3:
                    int defense = value > 56 ? value - 56 : value < 32 ? value - 32 : 0;
                    int other = value > 60 ? value - 60 : value < 32 ? value - 32 : 0;
                    derived = derived with { Defense = AddWord(derived.Defense, defense * factor), Word4d10 = AddWord(derived.Word4d10, other * factor) };
                    break;
            }
        }
    }
}
