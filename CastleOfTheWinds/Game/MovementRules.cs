namespace CastleOfTheWinds.Game;

public readonly record struct MapPosition(short X, short Y);

public readonly record struct MovementTarget(MapPosition Position, ushort Repeat);

public static class MovementRules
{
    // Episode I 1058:1178: wrapped 16-bit absolute differences, signed maximum.
    public static short GetDistance(MapPosition first, MapPosition second)
    {
        short dx = unchecked((short)(first.X - second.X)), dy = unchecked((short)(first.Y - second.Y));
        short ax = unchecked((short)Math.Abs((int)dx)), ay = unchecked((short)Math.Abs((int)dy));
        return Math.Max(ax, ay);
    }

    // Original caller clamps each axis independently and stops running at a map edge.
    public static MovementTarget? GetBoundedDestination(ushort action, MapPosition origin, short width, short height, ushort repeat)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (origin.X < 0 || origin.X >= width || origin.Y < 0 || origin.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(origin));
        MapPosition? destination = GetDestination(action, origin);
        if (destination is not MapPosition point) return null;
        var bounded = new MapPosition((short)Math.Clamp((int)point.X, 0, width - 1), (short)Math.Clamp((int)point.Y, 0, height - 1));
        return new(bounded, bounded == point ? repeat : (ushort)0);
    }

    // Original adjacent-coordinate helper; collision and action timing are handled by its caller.
    public static MapPosition? GetDestination(ushort action, MapPosition origin)
    {
        int direction = action is >= 43 and <= 50 ? action - 42 : action;
        if (direction is < 1 or > 8) return null;
        int dx = direction is 2 or 3 or 4 ? 1 : direction is 6 or 7 or 8 ? -1 : 0;
        int dy = direction is 1 or 2 or 8 ? -1 : direction is 4 or 5 or 6 ? 1 : 0;
        return new(unchecked((short)(origin.X + dx)), unchecked((short)(origin.Y + dy)));
    }
}
