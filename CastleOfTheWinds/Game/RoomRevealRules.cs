namespace CastleOfTheWinds.Game;

public static class RoomRevealRules
{
    // Episode I 10a0:1776. Raw three-byte cells at stride 64; reveal is distinct from full lighting/line of sight.
    public static int Reveal(Span<byte> map, int width, int height, MapPosition seed, ReadOnlySpan<byte> markers, ReadOnlySpan<byte> definitions)
    {
        if (width is < 3 or > 64 || height is < 3 or > 64 || map.Length != height * 64 * 3)
            throw new ArgumentException("Expected a bounded map with the original cell stride.", nameof(map));
        if ((uint)seed.X >= width || (uint)seed.Y >= height) throw new ArgumentOutOfRangeException(nameof(seed));
        if (markers.Length < 132 || definitions.Length < 132) throw new ArgumentException("Expected original tile definition tables.");
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int cell = (y * 64 + x) * 3; byte tile = map[cell];
            if (tile >= markers.Length || tile >= definitions.Length) throw new ArgumentException("Unknown original tile type.", nameof(map));
            if ((map[cell + 1] & 8) == 0) continue;
            if (x == 0 || y == 0 || x == width - 1 || y == height - 1)
                throw new ArgumentException("Reveal regions require an unmarked outer border.", nameof(map));
            if (tile is not (1 or 10) && (markers[tile] & 0x80) != 0 && (tile + 27 > byte.MaxValue || tile + 27 >= markers.Length || tile + 27 >= definitions.Length))
                throw new ArgumentException("Transformed tile exceeds recovered definitions.", nameof(map));
        }
        int row = seed.Y, right = seed.X, revealed = 0;
        if ((map[(row * 64 + right) * 3 + 1] & 8) == 0) return 0;
        while ((map[(row * 64 + right + 1) * 3 + 1] & 8) != 0) right++;
        // Managed storage avoids the native fixed 20-span stack overflow; equivalence is checked only within that limit.
        var pending = new Stack<MapPosition>();
        while (true)
        {
            int left = right; bool firstOpen = true;
            while ((map[(row * 64 + left) * 3 + 1] & 8) != 0)
            {
                int cell = (row * 64 + left) * 3;
                map[cell + 1] &= 0xf7;
                byte tile = map[cell];
                map[cell] = tile == 1 ? (byte)2 : tile == 10 ? (byte)11 : (markers[tile] & 0x80) != 0 ? (byte)(tile + 27) : tile;
                map[cell + 1] |= 2; revealed++;
                if ((definitions[map[cell]] & 0x3f) == 0)
                {
                    if (firstOpen)
                    {
                        map[cell + 4] |= 2; map[cell - 191] |= 2; map[cell - 188] |= 2; map[cell + 193] |= 2; map[cell + 196] |= 2;
                        firstOpen = false;
                    }
                    map[cell - 2] |= 2; map[cell - 194] |= 2; map[cell + 190] |= 2;
                }
                left--;
            }
            QueueRow(map, row - 1, right, left, pending);
            QueueRow(map, row + 1, right, left, pending);
            if (pending.Count == 0) return revealed;
            var next = pending.Pop(); row = next.Y; right = next.X;
        }
    }

    static void QueueRow(Span<byte> map, int row, int right, int left, Stack<MapPosition> pending)
    {
        int x = right;
        while ((map[(row * 64 + x) * 3 + 1] & 8) != 0) x++;
        while (left < x && (map[(row * 64 + x) * 3 + 1] & 8) == 0) x--;
        while (left < x)
        {
            pending.Push(new((short)x, (short)row));
            while ((map[(row * 64 + x) * 3 + 1] & 8) != 0) x--;
            while (left < x && (map[(row * 64 + x) * 3 + 1] & 8) == 0) x--;
        }
    }
}
