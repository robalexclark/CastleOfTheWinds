namespace CastleOfTheWinds.Game;

public readonly record struct MapView(short Left, short Top, short Width, short Height,
    short MarginX, short MarginY, short CenterX, short CenterY);
public readonly record struct ScrollUpdate(ushort Bar, ushort Position);
public sealed record PositionUpdate(MapPosition Current, MapPosition Previous, MapView View, IReadOnlyList<ScrollUpdate> Scroll);

public static class PositionRules
{
    public static short ClientViewSize(short mapSize, ushort clientSize, short maximum) =>
        (short)Math.Min(Math.Min((int)clientSize, mapSize), maximum);

    // Native dungeon-entry positioning keeps four extra scroll cells when the map exceeds the client view.
    public static short ScrollExtent(short mapSize, short viewSize)
    {
        if (mapSize is < 1 or > 64 || viewSize < 1 || viewSize > mapSize)
            throw new ArgumentOutOfRangeException(nameof(viewSize));
        return (short)(mapSize > viewSize ? Math.Min(64, mapSize + 4) : mapSize);
    }

    // Episode I 1040:0444 and 056c. Flags use the original 64-cell row stride.
    public static PositionUpdate Commit(MapPosition previous, MapPosition destination, short width, short height,
        MapView view, ReadOnlySpan<byte> flags, ushort rawOption, ushort force, bool allowOversizedEntryView = false)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(width));
        ValidatePosition(previous, width, height);
        ValidatePosition(destination, width, height);
        ValidateAxis(view.Left, view.Width, view.MarginX, view.CenterX, width, allowOversizedEntryView);
        ValidateAxis(view.Top, view.Height, view.MarginY, view.CenterY, height, allowOversizedEntryView);
        if (flags.Length != height * 64) throw new ArgumentException("Expected flags at a 64-cell row stride.", nameof(flags));
        int left = view.Left, top = view.Top;
        if (rawOption != 0 && (flags[destination.Y * 64 + destination.X] & 0x20) != 0 &&
            (force != 0 || (flags[previous.Y * 64 + previous.X] & 0x20) == 0))
        {
            int north = destination.Y, south = destination.Y, west = destination.X, east = destination.X;
            while (north != 0 && (flags[north * 64 + destination.X] & 0x20) != 0) north--;
            while (south < height && (flags[south * 64 + destination.X] & 0x20) != 0) south++;
            while (west != 0 && (flags[destination.Y * 64 + west] & 0x20) != 0) west--;
            while (east < width && (flags[destination.Y * 64 + east] & 0x20) != 0) east++;
            top = AdjustRegion(destination.Y, north, south, top, view.Height, view.MarginY);
            left = AdjustRegion(destination.X, west, east, left, view.Width, view.MarginX);
        }
        var scroll = new List<ScrollUpdate>(2);
        left = Recenter(destination.X, left, view.Width, view.MarginX, view.CenterX, width, 0, scroll);
        top = Recenter(destination.Y, top, view.Height, view.MarginY, view.CenterY, height, 1, scroll);
        return new(destination, previous, view with { Left = (short)left, Top = (short)top }, scroll);
    }

    static int AdjustRegion(int position, int low, int high, int start, int span, int margin)
    {
        int end = U(start + span);
        if (low < start && U(position - low) < span)
        {
            int delta = Math.Max(0, S(Math.Min(U(end - margin - position), U(start - low))));
            return U(start - delta);
        }
        if (high > end && U(high - position) < span)
        {
            int delta = S(high - end);
            if (start < low) delta = Math.Min(S(low - start), delta);
            delta = Math.Max(0, Math.Min(S(position - margin - start), delta));
            return U(start + delta);
        }
        return start;
    }

    static int Recenter(int position, int start, int span, int margin, int center, int size, ushort bar, List<ScrollUpdate> scroll)
    {
        if (U(start + margin) > position || U(start + span - margin) < position)
        {
            start = Math.Min(Math.Max(0, S(position - center)), U(size - span));
            scroll.Add(new(bar, (ushort)start));
        }
        return start;
    }

    static int U(int value) => unchecked((ushort)value);
    static int S(int value) => unchecked((short)value);
    static void ValidatePosition(MapPosition position, short width, short height)
    {
        if (position.X < 0 || position.X >= width || position.Y < 0 || position.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(position));
    }
    static void ValidateAxis(int start, int span, int margin, int center, int size, bool allowOversizedEntryView)
    {
        if (span < 1 || (!allowOversizedEntryView && (span > size || start + span > size)) ||
            start < 0 || margin < 0 || margin > span / 2 || center < 0 || center > span)
            throw new ArgumentException("Invalid map view.");
    }
}
