namespace CastleOfTheWinds.Game;

public static class EpisodeTwoDungeonRoomRules
{
    // Native C2 1038:104a sets terrain1 and ORs room flag20 without touching the other tile bytes.
    public static void Carve(Span<byte> map, short width, short height, MapPosition origin,
        short roomWidth, short roomHeight)
    {
        Validate(map.Length, width, height, origin, roomWidth, roomHeight);
        for (int y = origin.Y; y < origin.Y + roomHeight; y++)
        for (int x = origin.X; x < origin.X + roomWidth; x++)
        {
            int offset = (y * 64 + x) * 3;
            map[offset] = 1;
            map[offset + 1] |= 32;
        }
    }

    // Native C2 1038:1c9c ORs initial light/region flags0c without changing terrain.
    public static void Light(Span<byte> map, short width, short height, MapPosition origin,
        short roomWidth, short roomHeight)
    {
        Validate(map.Length, width, height, origin, roomWidth, roomHeight);
        for (int y = origin.Y; y < origin.Y + roomHeight; y++)
        for (int x = origin.X; x < origin.X + roomWidth; x++) map[(y * 64 + x) * 3 + 1] |= 12;
    }

    // Native C2 1038:17fc draws X before Y, unlike the Episode I generator.
    public static MapPosition? TryPlace(ReadOnlySpan<byte> map, short width, short height,
        short roomWidth, short roomHeight, ref uint random)
    {
        if (width - roomWidth < 2 || height - roomHeight < 2)
            throw new ArgumentOutOfRangeException(nameof(roomWidth));
        for (int attempt = 0; attempt < 10; attempt++)
        {
            RandomStep x = EpisodeTwoRandomRules.Next(random, (ushort)(width - roomWidth - 1));
            random = x.State;
            RandomStep y = EpisodeTwoRandomRules.Next(random, (ushort)(height - roomHeight - 1));
            random = y.State;
            var origin = new MapPosition((short)(x.Value + 1), (short)(y.Value + 1));
            if (CanPlace(map, width, height, origin, roomWidth, roomHeight)) return origin;
        }
        return null;
    }

    static bool CanPlace(ReadOnlySpan<byte> map, short width, short height, MapPosition origin,
        short roomWidth, short roomHeight)
    {
        if (map.Length != height * 192 || origin.X < 1 || origin.Y < 1 ||
            origin.X + roomWidth >= width || origin.Y + roomHeight >= height)
            throw new ArgumentException("Expected a bounded C2 dungeon map and interior room.");
        int right = origin.X + roomWidth, bottom = origin.Y + roomHeight;
        if (right < width - 1) right++;
        if (bottom < height - 1) bottom++;
        for (int x = Math.Max(0, origin.X - 2); x <= right; x++)
        for (int y = Math.Max(0, origin.Y - 2); y <= bottom; y++)
            if (map[(x * 64 + y) * 3] != 0) return false;
        return true;
    }

    static void Validate(int length, short width, short height, MapPosition origin,
        short roomWidth, short roomHeight)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || length != height * 192)
            throw new ArgumentException("Expected the bounded C2 dungeon map span.");
        if (roomWidth < 1 || roomHeight < 1 || origin.X < 0 || origin.Y < 0 ||
            origin.X + roomWidth > width || origin.Y + roomHeight > height)
            throw new ArgumentOutOfRangeException(nameof(origin));
    }
}
