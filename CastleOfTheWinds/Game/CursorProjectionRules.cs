namespace CastleOfTheWinds.Game;

public static class CursorProjectionRules
{
    // Native1058:0066 uses signed client bounds, then wraps the viewport addition to16 bits.
    public static MapPosition? FromClient(short x, short y, ushort width, ushort height, ushort left, ushort top)
    {
        if (x < 0 || y < 0 || x >= unchecked((short)width) || y >= unchecked((short)height)) return null;
        return new(unchecked((short)(x / 32 + left)), unchecked((short)(y / 32 + top)));
    }
    // Native1040:0eb2 wraps the tile change before1058:01c2 clamps unsigned viewport bounds.
    public static MapPosition? Move(ushort action, MapPosition client, MapPosition player,
        ushort clientWidth, ushort clientHeight, ushort left, ushort top, ushort columns, ushort rows)
    {
        if (action is not (>= 0x0d and <= 0x14 or 0x1b)) throw new ArgumentOutOfRangeException(nameof(action));
        var current = FromClient(client.X, client.Y, clientWidth, clientHeight, left, top);
        if (current is not { } point) return null;
        (int x, int y) = action switch
        {
            0x0d => (point.X, point.Y - 1), 0x0e => (point.X + 1, point.Y - 1),
            0x0f => (point.X + 1, point.Y), 0x10 => (point.X + 1, point.Y + 1),
            0x11 => (point.X, point.Y + 1), 0x12 => (point.X - 1, point.Y + 1),
            0x13 => (point.X - 1, point.Y), 0x14 => (point.X - 1, point.Y - 1),
            _ => (player.X, player.Y)
        };
        return ToClient(new(unchecked((short)x), unchecked((short)y)), left, top, columns, rows);
    }

    // Native1058:01c2 places the pointer independently of its current position.
    public static MapPosition ToClient(MapPosition target, ushort left, ushort top, ushort columns, ushort rows)
    {
        ushort x = Math.Min(Math.Max(unchecked((ushort)target.X), left), unchecked((ushort)(left + columns)));
        ushort y = Math.Min(Math.Max(unchecked((ushort)target.Y), top), unchecked((ushort)(top + rows)));
        return new(unchecked((short)((x - left) * 32 + 16)), unchecked((short)((y - top) * 32 + 16)));
    }

}
