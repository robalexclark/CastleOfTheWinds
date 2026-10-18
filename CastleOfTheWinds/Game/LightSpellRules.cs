namespace CastleOfTheWinds.Game;

public static class LightSpellRules
{
    // Native10a8:0caa; commit only after all bounded room/reveal preconditions have passed.
    public static void Apply(Span<byte> map, int width, int height, MapPosition player, MapPosition target,
        ReadOnlySpan<byte> markers, ReadOnlySpan<byte> definitions)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || map.Length != height * 192 || markers.Length < 256 || definitions.Length < 256)
            throw new ArgumentException("Expected original map extents and terrain tables.");
        if ((uint)player.X >= width || (uint)player.Y >= height) throw new ArgumentOutOfRangeException(nameof(player));
        if ((uint)target.X >= width || (uint)target.Y >= height) throw new ArgumentOutOfRangeException(nameof(target));
        byte[] working = map.ToArray(), table = definitions.ToArray();
        var clipped = SpellTargetRules.Clip(player, target, point => (table[working[(point.Y * 64 + point.X) * 3]] & 64) != 0);
        if ((working[(clipped.Y * 64 + clipped.X) * 3 + 1] & 32) == 0)
        {
            for (int y = Math.Max(0, clipped.Y - 1); y < Math.Min(height, clipped.Y + 2); y++)
            for (int x = Math.Max(0, clipped.X - 1); x < Math.Min(width, clipped.X + 2); x++)
            {
                int cell = (y * 64 + x) * 3; byte tile = working[cell];
                working[cell] = tile == 1 ? (byte)2 : tile == 10 ? (byte)11 : (markers[tile] & 128) != 0 ? unchecked((byte)(tile + 27)) : tile;
                working[cell + 1] |= 6;
            }
        }
        else
        {
            RoomLightingRules.Illuminate(working, width, height, clipped, markers);
            if ((working[(player.Y * 64 + player.X) * 3 + 1] & 8) != 0)
                RoomRevealRules.Reveal(working, width, height, player, markers, table);
        }
        working.CopyTo(map);
    }
}
