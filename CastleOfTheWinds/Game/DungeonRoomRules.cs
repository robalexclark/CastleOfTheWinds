namespace CastleOfTheWinds.Game;

public static class DungeonRoomRules
{
    // Native1050:0e30 preserves object indices and existing flags while carving room floor.
    public static void Carve(Span<byte> map, short width, short height, MapPosition origin, short roomWidth, short roomHeight)
    {
        Validate(map.Length, width, height, origin, roomWidth, roomHeight);
        for (int y = origin.Y; y < origin.Y + roomHeight; y++)
        for (int x = origin.X; x < origin.X + roomWidth; x++)
        {
            int offset = (y * 64 + x) * 3; map[offset] = 1; map[offset + 1] |= 32;
        }
    }
    // Native1050:1a88 sets initial lit/region flags without changing the floor terrain byte.
    public static void Light(Span<byte> map, short width, short height, MapPosition origin, short roomWidth, short roomHeight)
    {
        Validate(map.Length, width, height, origin, roomWidth, roomHeight);
        for (int y = origin.Y; y < origin.Y + roomHeight; y++)
        for (int x = origin.X; x < origin.X + roomWidth; x++) map[(y * 64 + x) * 3 + 1] |= 12;
    }
    // Native1050:164e checks a two-cell margin, clamped at the permanent outer border.
    public static bool CanPlace(ReadOnlySpan<byte> map, short width, short height, MapPosition origin, short roomWidth, short roomHeight)
    {
        Validate(map.Length, width, height, origin, roomWidth, roomHeight);
        if (origin.X < 1 || origin.Y < 1 || origin.X + roomWidth >= width || origin.Y + roomHeight >= height)
            throw new ArgumentOutOfRangeException(nameof(origin));
        int right = origin.X + roomWidth, bottom = origin.Y + roomHeight;
        if (right < width - 1) right++; if (bottom < height - 1) bottom++;
        for (int y = Math.Max(0, origin.Y - 2); y <= bottom; y++)
        for (int x = Math.Max(0, origin.X - 2); x <= right; x++) if (map[(y * 64 + x) * 3] != 0) return false;
        return true;
    }
    // Native1050:15e8 draws Y before X; unsuccessful searches still consume all20 RNG draws.
    public static MapPosition? TryPlace(ReadOnlySpan<byte> map, short width, short height, short roomWidth, short roomHeight, ref uint random)
    {
        Validate(map.Length, width, height, new(0, 0), roomWidth, roomHeight);
        if (width - roomWidth < 2 || height - roomHeight < 2) throw new ArgumentOutOfRangeException(nameof(roomWidth));
        for (int attempt = 0; attempt < 10; attempt++)
        {
            var y = OriginalRandomRules.Next(random, (ushort)(height - roomHeight - 1));
            var x = OriginalRandomRules.Next(y.State, (ushort)(width - roomWidth - 1)); random = x.State;
            var origin = new MapPosition((short)(x.Value + 1), (short)(y.Value + 1));
            if (CanPlace(map, width, height, origin, roomWidth, roomHeight)) return origin;
        }
        return null;
    }
    static void Validate(int length, short width, short height, MapPosition origin, short roomWidth, short roomHeight)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || length != height * 192) throw new ArgumentException("Expected original bounded map and64-cell stride.");
        if (roomWidth < 1 || roomHeight < 1 || origin.X < 0 || origin.Y < 0 || origin.X + roomWidth > width || origin.Y + roomHeight > height)
            throw new ArgumentOutOfRangeException(nameof(origin));
    }
}
