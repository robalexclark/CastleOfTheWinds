namespace CastleOfTheWinds.Game;

public static class VisibilityRules
{
    // Episode I 1040:11ae. This marks a clipped square; it is not a line-of-sight algorithm.
    public static void MarkNearby(Span<byte> map, int width, int height, MapPosition position, ushort radius)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || map.Length != height * 64 * 3) throw new ArgumentException("Invalid map extent.", nameof(map));
        if ((uint)position.X >= width || (uint)position.Y >= height || radius > 64) throw new ArgumentOutOfRangeException(nameof(position));
        for (int y = Math.Max(0, position.Y - radius); y < Math.Min(height, position.Y + radius + 1); y++)
        for (int x = Math.Max(0, position.X - radius); x < Math.Min(width, position.X + radius + 1); x++) map[(y * 64 + x) * 3 + 1] |= 2;
    }
    // Native10a0:14ce excludes endpoints; byte coordinates also include unpositioned actors at Y255.
    public static bool HasLineOfSight(MapPosition origin, MapPosition target, Func<MapPosition, bool> isTransparent)
    {
        if (origin.X is < 0 or > 255 || origin.Y is < 0 or > 255) throw new ArgumentOutOfRangeException(nameof(origin));
        if (target.X is < 0 or > 255 || target.Y is < 0 or > 255) throw new ArgumentOutOfRangeException(nameof(target));
        ArgumentNullException.ThrowIfNull(isTransparent);
        if (origin == target) return true;
        if (origin.X >= target.X) (origin, target) = (target, origin);
        int x = origin.X, y = origin.Y, dx = target.X - x, dy = Math.Abs(target.Y - y), stepY = target.Y > y ? 1 : -1;
        if (dy < dx)
        {
            int error = dy * 2 - dx;
            while (++x < target.X)
            {
                if (error >= 0) { y += stepY; error -= dx * 2; }
                error += dy * 2;
                if (!isTransparent(new((short)x, (short)y))) return false;
            }
        }
        else
        {
            int error = dx * 2 - dy;
            while ((y += stepY) != target.Y)
            {
                if (error >= 0) { x++; error -= dy * 2; }
                error += dx * 2;
                if (!isTransparent(new((short)x, (short)y))) return false;
            }
        }
        return true;
    }
}
