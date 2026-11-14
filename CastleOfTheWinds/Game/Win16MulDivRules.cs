namespace CastleOfTheWinds.Game;

// Supplied Windows3.1 GDI ordinal128, segment1:41b0..420c.
public static class Win16MulDivRules
{
    public static (ushort Value, bool Success) Evaluate(short number, short numerator, short denominator)
    {
        bool negative = ((number ^ numerator ^ denominator) & 0x8000) != 0;
        int divisor = Math.Abs((int)denominator);
        // The native SAR retains the sign of abs(-32768), which remains 0x8000.
        int rounding = divisor == 32768 ? 49152 : divisor / 2;
        long product = (long)Math.Abs((int)number) * Math.Abs((int)numerator) + rounding;
        if (divisor == 0 || product / divisor >= 32768)
            return (negative ? (ushort)0x8000 : (ushort)0x7fff, false);
        int magnitude = (int)(product / divisor);
        return (unchecked((ushort)(negative ? -magnitude : magnitude)), true);
    }
}
