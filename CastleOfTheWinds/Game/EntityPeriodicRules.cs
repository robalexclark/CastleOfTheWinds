namespace CastleOfTheWinds.Game;

public readonly record struct PeriodicEntityWords(short Offset2, short Offset4);

public static class EntityPeriodicRules
{
    // Episode I 1058:0ff6: a clipped square scan, including the player's cell.
    public static bool HasActiveObject(MapPosition position, short width, short height, int radius,
        ReadOnlySpan<byte> objectIndices, ReadOnlySpan<ushort> firstWords)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(width));
        if (position.X < 0 || position.X >= width || position.Y < 0 || position.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(position));
        if (radius is < 0 or > 64) throw new ArgumentOutOfRangeException(nameof(radius));
        if (objectIndices.Length != height * 64 || firstWords.Length != 256)
            throw new ArgumentException("Expected a 64-cell row stride and 256 object words.");
        for (int y = Math.Max(0, position.Y - radius); y < Math.Min(height, position.Y + radius + 1); y++)
        for (int x = Math.Max(0, position.X - radius); x < Math.Min(width, position.X + radius + 1); x++)
        {
            byte index = objectIndices[y * 64 + x];
            if (index != 0 && firstWords[index] != 0) return true;
        }
        return false;
    }

    // Episode I 1058:0fa0: signed compare, once per list entry, including aliases.
    public static void IncrementSecondWords(Span<PeriodicEntityWords> entities, ReadOnlySpan<int> order)
    {
        foreach (int index in order)
            if ((uint)index >= (uint)entities.Length) throw new ArgumentOutOfRangeException(nameof(order));
        foreach (int index in order)
        {
            var entity = entities[index];
            if (entity.Offset2 < entity.Offset4)
                entities[index] = entity with { Offset2 = (short)(entity.Offset2 + 1) };
        }
    }
}
