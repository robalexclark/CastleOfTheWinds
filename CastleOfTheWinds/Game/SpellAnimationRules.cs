namespace CastleOfTheWinds.Game;

public readonly record struct SpellAnimationPoint(short X, short Y, byte PaletteIndex);

public static class SpellAnimationRules
{
    // Native10a8:2470/228a: 100 points per clock check; healing also draws one color per point.
    public static SpellAnimationPoint[] Batch(bool healing, short x, short y, ref uint randomState)
    {
        var points = new SpellAnimationPoint[100];
        for (int i = 0; i < points.Length; i++)
        {
            var horizontal = OriginalRandomRules.Next(randomState, 32);
            var vertical = OriginalRandomRules.Next(horizontal.State, 32); randomState = vertical.State;
            byte color = 0;
            if (healing)
            {
                var draw = OriginalRandomRules.Next(randomState, 8); randomState = draw.State; color = (byte)draw.Value;
            }
            points[i] = new(unchecked((short)(x + horizontal.Value)), unchecked((short)(y + vertical.Value)), color);
        }
        return points;
    }

    public static bool Continue(int startCentiseconds, int currentCentiseconds)
    {
        if ((uint)startCentiseconds >= 8640000) throw new ArgumentOutOfRangeException(nameof(startCentiseconds));
        if ((uint)currentCentiseconds >= 8640000) throw new ArgumentOutOfRangeException(nameof(currentCentiseconds));
        if (currentCentiseconds / 360000 < startCentiseconds / 360000) currentCentiseconds += 8640000;
        return currentCentiseconds < startCentiseconds + 100;
    }
}
