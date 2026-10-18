namespace CastleOfTheWinds.Game;

public static class PhaseDoorAnimationRules
{
    // Native10a8:37cc copies64 pixels, then waits1cs;16 batches visit every pixel once without RNG.
    public static MapPosition[] Batch(int sequence, short x, short y)
    {
        if ((uint)sequence >= 16) throw new ArgumentOutOfRangeException(nameof(sequence));
        var points = new MapPosition[64]; int pixel = sequence * 64 * 229 & 1023;
        for (int i = 0; i < points.Length; i++, pixel = (pixel + 229) & 1023)
            points[i] = new(unchecked((short)(x + pixel % 32)), unchecked((short)(y + pixel / 32)));
        return points;
    }
}
