namespace CastleOfTheWinds.Game;

public static class ItemFactorySelectionRules
{
    // Native1068:07c2 random-category branch; explicit kinds retain subtype and consume no selection RNG.
    public static (ushort Kind, ushort Subtype) Select(ushort kind, ushort subtype, ushort level,
        ReadOnlySpan<ushort> thresholds, ref uint random)
    {
        if (kind > 20) throw new ArgumentOutOfRangeException(nameof(kind));
        if (kind != 0) return (kind, subtype);
        if (thresholds.Length != 17 || thresholds[0] != 0 || thresholds[16] != 850) throw new ArgumentException("Expected original cumulative category limits.");
        for (int i = 1; i < thresholds.Length; i++) if (thresholds[i] < thresholds[i - 1]) throw new ArgumentException("Category limits must be ordered.");
        var roll = OriginalRandomRules.Next(random, 850); random = roll.State;
        while (thresholds[kind] <= roll.Value) kind++;
        if (kind == 5 && level < 4) kind = 2;
        if (kind == 4 && level < 8) kind = 1;
        return (kind, 0);
    }
}
