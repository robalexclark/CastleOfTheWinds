namespace CastleOfTheWinds.Game;

public static class PhaseDoorRules
{
    // Native10a8:122c with1058:0a4a/0724; predicates resolve the current terrain and object records.
    public static MapPosition ChooseDestination(short width, short height, MapPosition origin,
        Func<MapPosition, bool> canEnter, Func<MapPosition, bool> isBlocked, ref uint random)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64 || origin.X < 0 || origin.X >= width || origin.Y < 0 || origin.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(origin));
        ArgumentNullException.ThrowIfNull(canEnter); ArgumentNullException.ThrowIfNull(isBlocked);
        int left = Math.Max(0, origin.X - 10), top = Math.Max(0, origin.Y - 10);
        int right = Math.Min(width, origin.X + 10), bottom = Math.Min(height, origin.Y + 10);
        bool passable = false, eligible = false, anywhere = false;
        for (short y = 0; y < height; y++)
        for (short x = 0; x < width; x++)
        {
            var point = new MapPosition(x, y);
            if (!canEnter(point)) continue;
            bool allowed = point != origin && !isBlocked(point); anywhere |= allowed;
            if (x >= left && x < right && y >= top && y < bottom) { passable = true; eligible |= allowed; }
        }
        // shortcut: reject maps where native rejection loops forever or leaves output uninitialized.
        if (!anywhere || passable && !eligible) throw new NotSupportedException("Phase Door has no supported destination.");
        uint state = random; MapPosition selected = default;
        for (int attempt = 1; attempt < 10; attempt++)
        {
            if (passable)
            {
                while (true)
                {
                    int y = top + Next((ushort)(bottom - top));
                    var columns = new List<short>();
                    for (int scanned = 0; scanned < bottom - top; scanned++)
                    {
                        columns.Clear();
                        for (short x = (short)left; x < right; x++) if (canEnter(new(x, (short)y))) columns.Add(x);
                        if (columns.Count != 0) break;
                        y++; if (y == bottom) y = top;
                    }
                    selected = new(columns[Next((ushort)columns.Count)], (short)y);
                    if (selected != origin && !isBlocked(selected)) break;
                }
            }
            else
            {
                _ = Next((ushort)(bottom - top));
                int y = Next((ushort)height), x = Next((ushort)width);
                for (int scanned = 0; scanned < width * height; scanned++, x++)
                {
                    if (x == width) { x = 0; y++; if (y == height) y = 0; }
                    selected = new((short)x, (short)y);
                    if (canEnter(selected) && selected != origin && !isBlocked(selected)) break;
                }
            }
            if (MovementRules.GetDistance(selected, origin) >= 5) break;
        }
        random = state; return selected;

        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
    }
}
