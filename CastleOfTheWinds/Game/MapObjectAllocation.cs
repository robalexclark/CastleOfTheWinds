namespace CastleOfTheWinds.Game;

public static class MapObjectAllocation
{
    // Slot zero is reserved; only the logical index scan is portable from the Win16 allocator.
    public static byte FindFreeSlot(ReadOnlySpan<bool> occupied)
    {
        if (occupied.Length != 256) throw new ArgumentException("The object table has 256 entries.", nameof(occupied));
        for (int index = 1; index < occupied.Length; index++)
            if (!occupied[index]) return (byte)index;
        return 0;
    }
}
