namespace CastleOfTheWinds.Game;

public static class RoomLightingRules
{
    // Native10a0:19ea. Managed spans avoid the original fixed20-entry pending stack overflow.
    public static void Illuminate(Span<byte> map, int width, int height, MapPosition seed, ReadOnlySpan<byte> markers)
    {
        if (width is < 3 or > 64 || height is < 3 or > 64 || map.Length != height * 192 || markers.Length < 256)
            throw new ArgumentException("Expected a bounded original map and terrain markers.");
        if (seed.X <= 0 || seed.X >= width - 1 || seed.Y <= 0 || seed.Y >= height - 1) throw new ArgumentOutOfRangeException(nameof(seed));
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if ((x == 0 || x == width - 1 || y == 0 || y == height - 1) && Dark(map, x, y))
                throw new ArgumentException("Room lighting requires a closed outer border.", nameof(map));
        int row = seed.Y, right = seed.X;
        while (Dark(map, right + 1, row)) right++;
        var pending = new Stack<MapPosition>();
        while (true)
        {
            int left = right;
            while (Dark(map, left, row))
            {
                int cell = (row * 64 + left) * 3; byte tile = map[cell]; map[cell + 1] |= 12;
                map[cell] = tile == 1 ? (byte)2 : tile == 10 ? (byte)11 : (markers[tile] & 128) != 0 ? unchecked((byte)(tile + 27)) : tile;
                left--;
            }
            QueueRow(map, row - 1, right, left, pending); QueueRow(map, row + 1, right, left, pending);
            if (pending.Count == 0) return;
            var next = pending.Pop(); row = next.Y; right = next.X;
        }
    }
    static bool Dark(ReadOnlySpan<byte> map, int x, int y) => (map[(y * 64 + x) * 3 + 1] & 36) == 32;
    static void QueueRow(Span<byte> map, int row, int right, int left, Stack<MapPosition> pending)
    {
        int x = right;
        while (Dark(map, x, row)) x++;
        while (left < x && !Dark(map, x, row)) x--;
        while (left < x)
        {
            pending.Push(new((short)x, (short)row));
            while (Dark(map, x, row)) x--;
            while (left < x && !Dark(map, x, row)) x--;
        }
    }
}
