namespace CastleOfTheWinds.Game;

public readonly record struct MapView(short Left, short Top, short Width, short Height,
    short MarginX, short MarginY, short CenterX, short CenterY);
public readonly record struct ScrollUpdate(ushort Bar, ushort Position);
public sealed record PositionUpdate(MapPosition Current, MapPosition Previous, MapView View, IReadOnlyList<ScrollUpdate> Scroll, bool RightRecomputed = false, bool BottomRecomputed = false);

public static class PositionRules
{
    // Episode I 1040:0444 and 056c. Flags use the original 64-cell row stride.
    public static PositionUpdate Commit(MapPosition previous, MapPosition destination, short width, short height,
        MapView view, ReadOnlySpan<byte> flags, ushort rawOption, ushort force, bool allowInheritedView = false, ushort? currentRight = null, ushort? currentBottom = null)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(width));
        ValidatePosition(previous, width, height);
        ValidatePosition(destination, width, height);
        ValidateAxis(view.Left, view.Width, view.MarginX, view.CenterX, width, allowInheritedView);
        ValidateAxis(view.Top, view.Height, view.MarginY, view.CenterY, height, allowInheritedView);
        if (flags.Length != height * 64) throw new ArgumentException("Expected flags at a 64-cell row stride.", nameof(flags));
        int left = view.Left, top = view.Top;
        bool recomputedRight = false, recomputedBottom = false;
        if (rawOption != 0 && (flags[destination.Y * 64 + destination.X] & 0x20) != 0 &&
            (force != 0 || (flags[previous.Y * 64 + previous.X] & 0x20) == 0))
        {
            int north = destination.Y, south = destination.Y, west = destination.X, east = destination.X;
            while (north != 0 && (flags[north * 64 + destination.X] & 0x20) != 0) north--;
            while (south < height && (flags[south * 64 + destination.X] & 0x20) != 0) south++;
            while (west != 0 && (flags[destination.Y * 64 + west] & 0x20) != 0) west--;
            while (east < width && (flags[destination.Y * 64 + east] & 0x20) != 0) east++;
            top = AdjustRegion(destination.Y, north, south, top, view.Height, view.MarginY, currentBottom);
            left = AdjustRegion(destination.X, west, east, left, view.Width, view.MarginX, currentRight);
            currentRight = null; currentBottom = null; recomputedRight = recomputedBottom = true;
        }
        var scroll = new List<ScrollUpdate>(2);
        left = Recenter(destination.X, left, view.Width, view.MarginX, view.CenterX, width, 0, scroll, currentRight);
        top = Recenter(destination.Y, top, view.Height, view.MarginY, view.CenterY, height, 1, scroll, currentBottom);
        return new(destination, previous, view with { Left = (short)left, Top = (short)top }, scroll, recomputedRight || scroll.Any(update=>update.Bar==0), recomputedBottom || scroll.Any(update=>update.Bar==1));
    }

    static int AdjustRegion(int position, int low, int high, int start, int span, int margin, int? currentEnd = null)
    {
        int end = currentEnd ?? U(start + span);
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

    static int Recenter(int position, int start, int span, int margin, int center, int size, ushort bar, List<ScrollUpdate> scroll, int? currentEnd = null)
    {
        if (U(start + margin) > position || U((currentEnd ?? (start + span)) - margin) < position)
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
    static void ValidateAxis(int start, int span, int margin, int center, int size, bool allowInheritedView)
    {
        if (span is < 1 or > 64 || (!allowInheritedView && (span > size || start + span > size)) ||
            start is < 0 or >= 64 || margin < 0 || margin > span / 2 || center < 0 || center > span)
            throw new ArgumentException("Invalid map view.");
    }
}
