namespace CastleOfTheWinds.Game;

public static class ActionCostRules
{
    // Episode I 1058:1140 discards the product's high word before division.
    public static ushort ScaleEntity(ushort rawCost, byte factor, byte divisor)
    {
        if (divisor == 0) throw new ArgumentOutOfRangeException(nameof(divisor));
        int quotient = unchecked((ushort)(rawCost * factor)) / divisor;
        return (ushort)Math.Max(1, quotient);
    }

    // Episode I 1058:10b8 and 10fc return AX after unsigned 32-bit arithmetic.
    public static ushort ScaleRatio(uint rawCost, ushort factor, ushort divisor)
    {
        if (divisor == 0) throw new ArgumentOutOfRangeException(nameof(divisor));
        uint quotient = unchecked(rawCost * factor) / divisor;
        return quotient == 0 ? (ushort)1 : unchecked((ushort)quotient);
    }

    public static ushort ScalePercent(uint rawCost, ushort factor) => ScaleRatio(rawCost, factor, 100);
}
