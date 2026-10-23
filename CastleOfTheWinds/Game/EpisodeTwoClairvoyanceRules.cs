namespace CastleOfTheWinds.Game;

public static class EpisodeTwoClairvoyanceRules
{
    public static void Reveal(Span<byte> map, int width, int height, MapPosition target, ReadOnlySpan<byte> terrainDefinitions)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || map.Length < height * 64 * 3)
            throw new ArgumentException("Expected an original bounded map stride.", nameof(map));
        if ((uint)target.X >= width || (uint)target.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(target));
        if (terrainDefinitions.Length < 0x10f + 256 * 4)
            throw new ArgumentException("Expected original terrain definitions.", nameof(terrainDefinitions));

        int left = Math.Max(0, target.X - 5), top = Math.Max(0, target.Y - 5);
        int right = Math.Min(width, target.X + 5), bottom = Math.Min(height, target.Y + 5);
        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
        {
            int cell = (y * 64 + x) * 3;
            byte terrain = map[cell];
            map[cell + 1] |= 2;
            if (terrainDefinitions[0x10f + terrain * 4] == 11) map[cell + 1] &= 0xef;
            if (terrain == 0x19) map[cell] = terrain = 0x10;
            if ((map[cell + 1] & 8) != 0)
            {
                if (terrain == 1) terrain = 2;
                else if ((terrainDefinitions[0x10d + terrain * 4] & 0x7f) == 2) terrain = unchecked((byte)(terrain + 0x1b));
                map[cell] = terrain;
                map[cell + 1] |= 4;
            }
        }
    }
}
