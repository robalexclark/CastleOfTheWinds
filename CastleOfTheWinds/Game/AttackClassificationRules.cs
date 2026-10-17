namespace CastleOfTheWinds.Game;

public enum AttackDamageRoute : byte { Ordinary, Special, Immune }
public readonly record struct AttackClassification(AttackDamageRoute Route, short? Resistance, ushort? Message);

public static class AttackClassificationRules
{
    // Episode I 1090:2764. Values outside the native switch use its default branch.
    public static bool UsesOrdinaryDamage(ushort type) => type is not
        (>= 5 and <= 12 or >= 14 and <= 19 or 33 or 35);

    // Episode I 1090:2710. Positive resistance blocks only these attack types.
    public static bool IsImmune(ushort type, short? mappedResistance) =>
        (type is >= 5 and <= 7 or >= 15 and <= 18) && mappedResistance is > 0;

    // Episode I 1090:224c prefix. Immunity precedes the attack-byte flag check.
    public static AttackClassification Classify(byte flags0, byte kindByte, ReadOnlySpan<short> mapping, ReadOnlySpan<short> resistances)
    {
        int type = kindByte >> 1;
        if (mapping.Length != 37 || resistances.Length != 11)
            throw new ArgumentException("Expected 37 attack mappings and 11 resistance words.");
        if (type >= mapping.Length) throw new ArgumentOutOfRangeException(nameof(kindByte));
        short index = mapping[type];
        if (index < -1 || index >= resistances.Length) throw new ArgumentException("Invalid resistance mapping.", nameof(mapping));
        short? resistance = index == -1 ? null : resistances[index];
        if (IsImmune((ushort)type, resistance)) return new(AttackDamageRoute.Immune, resistance, 0x159);
        var route = (flags0 & 1) == 0 && UsesOrdinaryDamage((ushort)type) ? AttackDamageRoute.Ordinary : AttackDamageRoute.Special;
        return new(route, resistance, null);
    }
}
