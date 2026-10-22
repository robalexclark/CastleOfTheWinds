namespace CastleOfTheWinds.Game;

// Eight original bytes plus the resolved nested contents count used by the emptiness test.
public readonly record struct MapObjectRecord(ushort EntityReference, ushort ContentsReference, byte Flags4,
    byte Flags5, ushort Word6, ushort ContentsCount = 0)
{
    public bool IsDiscardable => EntityReference == 0 && (Flags5 & 0xfc) == 0 && (Flags4 & 0x7f) == 0 &&
        Word6 == 0 && (ContentsReference == 0 || ContentsCount == 0);
}

public readonly record struct EntityRelocation(bool Success, MapPosition? Position, byte Direction, uint Clock, byte FreedIndex);

public static class EntityRelocationRules
{
    // Ordinary branch of episode I 1090:18fe. Door changes and entry checks precede this call.
    public static EntityRelocation Commit(MapPosition? origin, MapPosition destination, short width, short height,
        ushort entityReference, byte direction, uint clock, byte costFactor, byte costDivisor,
        Span<byte> cellObjectIndices, Span<MapObjectRecord?> objects, ReadOnlySpan<byte> directionTable,
        bool allowNativeFallbackCollision = false)
    {
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(width));
        ValidatePosition(destination, width, height);
        if (origin is MapPosition old)
        {
            ValidatePosition(old, width, height);
        }
        if (cellObjectIndices.Length != height * 64 || objects.Length != 256 || directionTable.Length != 49)
            throw new ArgumentException("Expected 64-cell row stride, 256 object slots and 49 direction entries.");
        ushort cost = ActionCostRules.ScaleEntity(50, costFactor, costDivisor);
        int destinationCell = destination.Y * 64 + destination.X;
        int oldCell = origin is MapPosition point ? point.Y * 64 + point.X : -1;
        byte oldIndex = oldCell < 0 ? (byte)0 : cellObjectIndices[oldCell];
        byte destinationIndex = cellObjectIndices[destinationCell];
        if (oldCell >= 0 && (oldIndex == 0 || objects[oldIndex] is null))
            throw new ArgumentException("Origin has no object record.");
        if (destinationIndex != 0 && objects[destinationIndex] is null)
            throw new ArgumentException("Destination must have an inactive object record.");
        bool sameCell = oldCell >= 0 && oldCell == destinationCell;
        if (!allowNativeFallbackCollision && (sameCell || destinationIndex != 0 && objects[destinationIndex]!.Value.EntityReference != 0))
            throw new ArgumentException("Destination collision is only supported by the native Thief fallback.");
        if (!sameCell && oldIndex != 0 && oldIndex == destinationIndex)
            throw new ArgumentException("Origin and destination share an object slot.");

        bool reuseOld = false, discardedSameCell = false;
        byte freed = 0;
        if (oldIndex != 0)
        {
            var cleared = objects[oldIndex]!.Value with { EntityReference = 0 };
            objects[oldIndex] = cleared;
            if (cleared.IsDiscardable)
            {
                cellObjectIndices[oldCell] = 0;
                if (sameCell && destinationIndex != 0)
                {
                    objects[oldIndex] = null;
                    freed = oldIndex;
                    discardedSameCell = true;
                }
                else if (destinationIndex == 0) reuseOld = true;
                else { objects[oldIndex] = null; freed = oldIndex; }
            }
        }
        if (!discardedSameCell)
        {
            destinationIndex = cellObjectIndices[destinationCell];
            if (destinationIndex != 0 && objects[destinationIndex] is null)
                throw new ArgumentException("Destination must have an object record.");
            if (destinationIndex == 0)
            {
                if (reuseOld) destinationIndex = oldIndex;
                else
                {
                    Span<bool> occupied = stackalloc bool[256];
                    for (int index = 0; index < 256; index++) occupied[index] = objects[index].HasValue;
                    destinationIndex = MapObjectAllocation.FindFreeSlot(occupied);
                    // Original failure returns after clearing the origin header; no rollback is performed.
                    if (destinationIndex == 0) return new(false, origin, direction, clock, freed);
                    objects[destinationIndex] = new MapObjectRecord();
                }
                cellObjectIndices[destinationCell] = destinationIndex;
            }
            objects[destinationIndex] = objects[destinationIndex]!.Value with { EntityReference = entityReference };
        }
        byte nextDirection = origin is MapPosition previous
            ? directionTable[Math.Clamp(destination.Y - previous.Y + 3, 0, 6) * 7 + Math.Clamp(destination.X - previous.X + 3, 0, 6)]
            : (byte)255;
        return new(true, destination, nextDirection, unchecked(clock + cost), freed);
    }

    static void ValidatePosition(MapPosition position, short width, short height)
    {
        if (position.X < 0 || position.X >= width || position.Y < 0 || position.Y >= height)
            throw new ArgumentOutOfRangeException(nameof(position));
    }
}
