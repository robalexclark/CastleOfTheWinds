namespace CastleOfTheWinds.Game;

public static class FloorPlacementRules
{
    // Native1058:04f4 samples Y then X and scans once cyclically for terrain1/2.
    public static MapPosition? Find(ReadOnlySpan<byte> map, short width, short height, MapPosition player,
        ushort mode, Func<byte, MapObjectRecord> resolve, ref uint random)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || map.Length != height * 192) throw new ArgumentException("Expected original map bounds and stride.");
        if ((uint)player.X >= 64 || (uint)player.Y >= 64) throw new ArgumentOutOfRangeException(nameof(player));
        ArgumentNullException.ThrowIfNull(resolve);
        var row = OriginalRandomRules.Next(random, (ushort)height); var column = OriginalRandomRules.Next(row.State, (ushort)width); random = column.State;
        int x = column.Value, y = row.Value;
        for (int scanned = 0; scanned < width * height; scanned++, x++)
        {
            if (x == width) { x = 0; y++; if (y == height) y = 0; }
            int cell = (y * 64 + x) * 3;
            if (map[cell] is not (1 or 2)) continue;
            byte index = map[cell + 2];
            if (mode != 0 && index != 0)
            {
                var record = resolve(index);
                if ((mode & 1) != 0 && record.EntityReference != 0 || (mode & 2) != 0 && record.ContentsReference != 0) continue;
            }
            var point = new MapPosition((short)x, (short)y);
            if ((mode & 4) == 0 || point != player) return point;
        }
        return null;
    }
}
