namespace CastleOfTheWinds.Game;

public sealed record ProjectileAnimation(ushort Icon, MapPosition[] Pixels);

public static class ProjectileAnimationRules
{
    // Native1602(kind0)/1e02: dominant-axis tile steps, signed pixel interpolation, no endpoint frames/RNG.
    public static ProjectileAnimation MagicArrow(MapPosition origin, MapPosition target, MapPosition scroll = default)
    {
        if ((uint)origin.X >= 64 || (uint)origin.Y >= 64 || (uint)target.X >= 64 || (uint)target.Y >= 64 || (uint)scroll.X >= 64 || (uint)scroll.Y >= 64)
            throw new ArgumentOutOfRangeException(nameof(origin));
        int dx = target.X - origin.X, dy = target.Y - origin.Y, ax = Math.Abs(dx), ay = Math.Abs(dy);
        ushort icon = (ushort)(238 + (ax < ay ? dy > 0 ? 3 : 2 : dx > 0 ? 1 : 0));
        int length = Math.Max(ax, ay); var points = new MapPosition[Math.Max(0, length - 1)];
        for (int step = 1; step < length; step++)
        {
            int x = (origin.X - scroll.X) * 32, y = (origin.Y - scroll.Y) * 32;
            if (ay < ax) { x += Math.Sign(dx) * step * 32; y += step * dy * 32 / ax; }
            else { x += step * dx * 32 / ay; y += Math.Sign(dy) * step * 32; }
            points[step - 1] = new((short)x, (short)y);
        }
        return new(icon, points);
    }
}
