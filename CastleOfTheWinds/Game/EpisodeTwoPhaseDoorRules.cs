using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoPhaseDoorRules
{
    public static void Apply(byte[] data, byte[] tileDefinitions, byte[] tileCategories,
        byte[] tileRevealMarkers,
        IReadOnlyDictionary<byte, byte[]> mapObjects, ref uint random)
    {
        if (data.Length != 65536 || tileDefinitions.Length < 256 || tileCategories.Length < 256 || tileRevealMarkers.Length < 256 ||
            mapObjects is null || (Word(data, 0x0096), Word(data, 0x0388), Word(data, 0x038A)) is not
                ((2, 25, 25) or (3, 48, 48) or (4, 56, 56) or (>= 5 and <= 27, 64, 64)))
            throw new NotSupportedException("C2 Phase Door requires a complete town or dungeon map."); // recovery-guard: e2-actor-scheduler

        int width = Word(data, 0x038A), height = Word(data, 0x0388);
        int originX = data[0x4E23], originY = data[0x4E22];
        if (originX >= width || originY >= height)
            throw new NotSupportedException("C2 Phase Door from outside the recovered map is not supported.");

        bool CanEnter(int x, int y)
        {
            int cell = Cell(x, y);
            byte tile = data[cell], objectIndex = data[cell + 2];
            return TerrainRules.CanEnter(2, tile, tileDefinitions[tile], data[0x411F + tile], objectIndex);
        }

        bool Eligible(int x, int y)
        {
            int cell = Cell(x, y);
            byte objectIndex = data[cell + 2];
            if (x == originX && y == originY || tileCategories[data[cell]] == 0x0b) return false;
            if (objectIndex == 0) return true;
            if (!mapObjects.TryGetValue(objectIndex, out byte[]? record) || record.Length < 4)
                throw new InvalidDataException("C2 Phase Door found an unresolved floor object.");
            // CASTLE2 permits landing on a ground pile. Only an occupant blocks the tile.
            return Word(record, 0) == 0;
        }

        int left = Math.Max(0, originX - 10), top = Math.Max(0, originY - 10);
        int right = Math.Min(width, originX + 10), bottom = Math.Min(height, originY + 10);
        bool hasNearPassable = false, hasNearEligible = false;
        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
            if (CanEnter(x, y)) { hasNearPassable = true; hasNearEligible |= Eligible(x, y); }
        if (hasNearPassable && !hasNearEligible)
            throw new NotSupportedException("C2 Phase Door has no recovered open destination in range.");
        uint state = random;
        (int X, int Y) destination = default;
        bool found = false;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            if (!TryNear()) TryAnywhere();
            if (!found) throw new NotSupportedException("C2 Phase Door has no recovered open destination.");
            if (Math.Max(Math.Abs(destination.X - originX), Math.Abs(destination.Y - originY)) > 4) break;
        }

        Relocate(data, destination.X, destination.Y, width, height,
            "C2 Phase Door into a scroll-triggered room is not recovered.",
            () => RoomRevealRules.Reveal(data.AsSpan(0x0CF2, height * 64 * 3), width, height,
                new MapPosition((short)destination.X, (short)destination.Y), tileRevealMarkers, tileDefinitions),
            forceRoomViewport: true, allowUninitializedViewport: Word(data, 0x0096) >= 3 &&
                Word(data, 0x4A64) == 0 && Word(data, 0x4E6E) == 0 && Word(data, 0x3D92) == 0 &&
                Word(data, 0x4CEE) == 0 && Word(data, 0x4EE4) == 0 && Word(data, 0x3D06) == 0);
        random = state;
        return;

        bool TryNear()
        {
            int rows = bottom - top;
            if (!hasNearPassable) return false;
            while (true)
            {
                int y = top + Next((ushort)rows);
                var columns = new List<int>();
                for (int scanned = 0; scanned < rows; scanned++)
                {
                    columns.Clear();
                    for (int x = left; x < right; x++) if (CanEnter(x, y)) columns.Add(x);
                    if (columns.Count != 0) break;
                    if (++y == bottom) y = top;
                }
                if (columns.Count == 0) return false;
                int xCandidate = columns[Next((ushort)columns.Count)];
                if (Eligible(xCandidate, y))
                {
                    destination = (xCandidate, y); found = true;
                    return true;
                }
            }
        }

        bool TryAnywhere()
        {
            int y = Next((ushort)height), x = Next((ushort)width);
            for (int scanned = 0; scanned < width * height; scanned++)
            {
                if (CanEnter(x, y) && Eligible(x, y))
                {
                    destination = (x, y); found = true;
                    return true;
                }
                if (++x == width) { x = 0; if (++y == height) y = 0; }
            }
            return false;
        }

        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(state, bound);
            state = step.State;
            return step.Value;
        }
    }

    internal static void Relocate(byte[] data, int x, int y, int width, int height, string eventRefusal,
        Action? revealRoom = null, bool forceRoomViewport = false, bool allowUninitializedViewport = false)
    {
        int originX = data[0x4E23], originY = data[0x4E22];
        if (originX >= width || originY >= height || x < 0 || x >= width || y < 0 || y >= height)
            throw new NotSupportedException("C2 relocation is outside the recovered map bounds.");
        int destinationCell = Cell(x, y);
        bool roomEvent = (data[destinationCell + 1] & 0x08) != 0;
        if (roomEvent && revealRoom is null) throw new NotSupportedException(eventRefusal);
        int originCell = Cell(originX, originY);
        if (data[0x00B4] != 0 && (data[destinationCell + 1] & 0x20) != 0 &&
            (forceRoomViewport || (data[originCell + 1] & 0x20) == 0))
        {
            if (!allowUninitializedViewport)
            {
                int viewX = Word(data, 0x3D92), viewY = Word(data, 0x4CEE);
                int viewWidth = Word(data, 0x4A64), viewHeight = Word(data, 0x4E6E);
                if (viewWidth == 0 || viewHeight == 0 || viewWidth > width || viewHeight > height ||
                    viewX + viewWidth > width || viewY + viewHeight > height ||
                    Word(data, 0x4EE4) != viewX + viewWidth || Word(data, 0x3D06) != viewY + viewHeight)
                    throw new NotSupportedException("C2 room viewport state is outside recovered map bounds or has inconsistent edges.");
            }
            UpdateRoomViewport(data, x, y, width, height);
        }

        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = (byte)y; data[0x4E23] = (byte)x;
        UpdateViewport(data, x, y, width, height);
        int radius = Word(data, 0x4E26);
        for (int visibleY = Math.Max(0, y - radius); visibleY < Math.Min(height, y + radius + 1); visibleY++)
        for (int visibleX = Math.Max(0, x - radius); visibleX < Math.Min(width, x + radius + 1); visibleX++)
            data[Cell(visibleX, visibleY) + 1] |= 2;
        if (roomEvent) revealRoom!();
    }

    static void UpdateRoomViewport(Span<byte> data, int x, int y, int width, int height)
    {
        int top = y, bottom = y, left = x, right = x;
        while (top != 0 && IsRoom(data, x, top)) top--;
        while (bottom < height && IsRoom(data, x, bottom)) bottom++;
        while (left != 0 && IsRoom(data, left, y)) left--;
        while (right < width && IsRoom(data, right, y)) right++;

        int viewX = Word(data, 0x3D92), viewY = Word(data, 0x4CEE);
        int viewRight = Word(data, 0x4EE4), viewBottom = Word(data, 0x3D06);
        int viewWidth = Word(data, 0x4A64), viewHeight = Word(data, 0x4E6E);
        int marginX = Word(data, 0x0244), marginY = Word(data, 0x0242);
        if (top < viewY && y - top < viewHeight)
        {
            int delta = Math.Min(Math.Max(0, viewBottom - marginY - y), viewY - top);
            viewY -= delta;
        }
        else if (bottom > viewBottom && viewHeight > bottom - y)
        {
            int delta = bottom - viewBottom;
            if (viewY < top) delta = Math.Min(delta, top - viewY);
            delta = Math.Min(delta, Math.Max(0, y - marginY - viewY));
            viewY += delta;
        }
        data[0x4CEE] = (byte)viewY;
        WriteWord(data, 0x3D06, viewY + viewHeight);

        if (left < viewX && x - left < viewWidth)
        {
            int delta = Math.Min(Math.Max(0, viewRight - marginX - x), viewX - left);
            viewX -= delta;
        }
        else if (right > viewRight && viewWidth > right - x)
        {
            int delta = right - viewRight;
            if (viewX < left) delta = Math.Min(delta, left - viewX);
            delta = Math.Min(delta, Math.Max(0, x - marginX - viewX));
            viewX += delta;
        }
        data[0x3D92] = (byte)viewX;
        WriteWord(data, 0x4EE4, viewX + viewWidth);
    }

    internal static void UpdateViewport(Span<byte> data, int x, int y, int width, int height)
    {
        if (x < Word(data, 0x0244) + Word(data, 0x3D92) ||
            unchecked((ushort)(Word(data, 0x4EE4) - Word(data, 0x0244))) < x)
        {
            int offset = Math.Max(0, x - Word(data, 0x0248));
            int minimum = width - Word(data, 0x4A64);
            WriteWord(data, 0x3D92, Math.Min(offset, minimum));
            WriteWord(data, 0x4EE4, Word(data, 0x3D92) + Word(data, 0x4A64));
        }
        if (y < Word(data, 0x4CEE) + Word(data, 0x0242) ||
            unchecked((ushort)(Word(data, 0x3D06) - Word(data, 0x0242))) < y)
        {
            int offset = Math.Max(0, y - Word(data, 0x0246));
            int minimum = height - Word(data, 0x4E6E);
            WriteWord(data, 0x4CEE, Math.Min(offset, minimum));
            WriteWord(data, 0x3D06, Word(data, 0x4CEE) + Word(data, 0x4E6E));
        }
    }

    static bool IsRoom(ReadOnlySpan<byte> data, int x, int y) => (data[Cell(x, y) + 1] & 0x20) != 0;
    static int Cell(int x, int y) => 0x0CF2 + (y * 64 + x) * 3;
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void WriteWord(Span<byte> data, int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], checked((ushort)value));
}
