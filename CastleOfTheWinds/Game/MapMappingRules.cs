namespace CastleOfTheWinds.Game;

public static class MapMappingRules
{
    // Native 10a8:2e56/2f12 and C2 1050:1538 reveal the full map or the player's half on each axis.
    // Episode II uses its tile marker table at 0xf5; Episode I uses its terrain field at 0x10f.
    // Screen invalidation is left to the caller.
    public static void Reveal(Span<byte> map, int width, int height, MapPosition player,
        ReadOnlySpan<byte> terrainDefinitions, bool wholeLevel)
        => Reveal(map, width, height, player, terrainDefinitions, wholeLevel, episodeTwo: false);

    public static void RevealEpisodeTwo(Span<byte> map, int width, int height, MapPosition player,
        ReadOnlySpan<byte> terrainDefinitions, bool wholeLevel)
        => Reveal(map, width, height, player, terrainDefinitions, wholeLevel, episodeTwo: true);

    static void Reveal(Span<byte> map, int width, int height, MapPosition player,
        ReadOnlySpan<byte> terrainDefinitions, bool wholeLevel, bool episodeTwo)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || map.Length < height * 64 * 3)
            throw new ArgumentException("Expected a nonempty original bounded map stride.", nameof(map));
        if ((uint)player.X >= width || (uint)player.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(player));
        if (terrainDefinitions.Length < 0x10f + 256 * 4)
            throw new ArgumentException("Expected the original terrain definitions.", nameof(terrainDefinitions));

        int yHalf = height / 2, xHalf = width / 2;
        int top = wholeLevel || player.Y < yHalf ? 0 : yHalf;
        int bottom = wholeLevel ? height : player.Y < yHalf ? yHalf : height;
        int left = wholeLevel || player.X < xHalf ? 0 : xHalf;
        int right = wholeLevel ? width : player.X < xHalf ? xHalf : width;
        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
        {
            int cell = (y * 64 + x) * 3;
            byte terrain = map[cell];
            map[cell + 1] |= 2;
            if (episodeTwo ? terrainDefinitions[0xf7 + terrain * 4] == 11 : terrainDefinitions[0x10f + terrain * 4] == 11)
                map[cell + 1] &= 0xef;
            if (terrain == 0x19) map[cell] = terrain = 0x10;
            if ((map[cell + 1] & 8) != 0)
            {
                if (terrain == 1) terrain = 2;
                else if (((terrainDefinitions[(episodeTwo ? 0xf5 : 0x10d) + terrain * 4]) & 0x7f) == 2) terrain = unchecked((byte)(terrain + 0x1b));
                map[cell] = terrain;
                map[cell + 1] |= 4;
            }
        }
    }
}
