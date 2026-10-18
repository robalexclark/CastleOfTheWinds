namespace CastleOfTheWinds.Game;

public static class SpellTargetRules
{
    // Native10a8:13fe preserves cast direction and excludes endpoints; the predicate includes actors for projectile mode.
    public static MapPosition Clip(MapPosition origin, MapPosition target, Func<MapPosition, bool> blocks)
    {
        if ((uint)origin.X >= 64 || (uint)origin.Y >= 64) throw new ArgumentOutOfRangeException(nameof(origin));
        if ((uint)target.X >= 64 || (uint)target.Y >= 64) throw new ArgumentOutOfRangeException(nameof(target));
        ArgumentNullException.ThrowIfNull(blocks);
        int x = origin.X, y = origin.Y, dx = Math.Abs(target.X - x), dy = Math.Abs(target.Y - y);
        int stepX = target.X > x ? 1 : -1, stepY = target.Y > y ? 1 : -1;
        if (dx > dy)
        {
            int error = dy * 2 - dx;
            while ((x += stepX) != target.X)
            {
                if (error >= 0) { y += stepY; error -= dx * 2; }
                error += dy * 2;
                var point = new MapPosition((short)x, (short)y); if (blocks(point)) return point;
            }
        }
        else if (dy != 0)
        {
            int error = dx * 2 - dy;
            while ((y += stepY) != target.Y)
            {
                if (error >= 0) { x += stepX; error -= dy * 2; }
                error += dx * 2;
                var point = new MapPosition((short)x, (short)y); if (blocks(point)) return point;
            }
        }
        return target;
    }
}
