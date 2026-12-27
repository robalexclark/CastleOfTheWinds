namespace CastleOfTheWinds.Game;

public static class EpisodeTwoDungeonConnectionRules
{
    public static void Connect(byte[] data, ReadOnlySpan<byte> tileAppearances,
        ReadOnlySpan<byte> tileFloorClasses, ReadOnlySpan<byte> roomRecord, ushort direction,
        ushort roomWidth, ushort roomHeight, ushort originX, ushort originY,
        Func<MapPosition, byte, byte> createTrap, ref uint random, bool additionalConnection = false)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.");
        if (direction is not (0 or 2 or 4 or 6)) throw new ArgumentOutOfRangeException(nameof(direction));
        ArgumentNullException.ThrowIfNull(createTrap);
        byte[] roomBytes = roomRecord.ToArray();
        ushort mapWidth = Word(data, 0x0388), mapHeight = Word(data, 0x038A);
        uint state = random;
        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(state, bound);
            state = step.State;
            return step.Value;
        }

        if (direction == 4)
        {
            if (Next(2) == 0)
                direction = (ushort)(mapHeight - roomWidth - originX < originX ? 6 : 2);
            else
                direction = (ushort)(mapWidth - roomHeight - originY < originY ? 0 : 4);
        }

        bool reuseBackground = false, findBackground = false, skipOccupiedEdge = false;
        if (roomRecord.IsEmpty && HasNoEmptyTargetEdge(data, mapWidth, mapHeight, direction,
                roomWidth, roomHeight, originX, originY, out bool onlyBackground, out bool hasPassage, out bool scanAllowed))
        {
            // 1038:1328 retries this same side forever. Keep the existing passage
            // when the room already has one, without drawing a new random target.
            if (additionalConnection || hasPassage && Word(data, 0x96) is >= 3 and <= 12 && data[0x4fce] == 0)
            {
                random = state;
                return;
            }
            // A fresh Level 3 can inherit plain terrain outside the 25-row fixed area.
            // Keep the original random target and let Carve replace that one cell.
            reuseBackground = onlyBackground && Word(data, 0x96) == 3 && data[0x4fce] == 0;
            findBackground = data[0x4fce] == 0 && (Word(data, 0x96) is >= 4 and <= 12 ||
                Word(data, 0x96) == 3 && !reuseBackground && scanAllowed);
            if (!findBackground && !reuseBackground && Word(data, 0x96) == 3 && data[0x4fce] == 0 && HasOtherPassage())
            {
                random = state;
                return;
            }
            // Fresh Level 3 can inherit objects along the entire selected side.
            // Only consider other sides, retaining the original target and length rolls.
            if (!reuseBackground && !findBackground && Word(data, 0x96) == 3 && data[0x4fce] == 0 && originY >= 26)
                skipOccupiedEdge = findBackground = true;
            if (!reuseBackground && !findBackground)
                RefuseBlockedEdge();
        }

        ushort startX, startY, targetX, targetY;
        do
        {
            (startX, startY, targetX, targetY) = direction switch
            {
                0 => North(),
                2 => East(),
                4 => South(),
                6 => West(),
                _ => throw new InvalidOperationException()
            };
        }
        while (!reuseBackground && !findBackground && roomRecord.IsEmpty && data[Offset(data, targetX, targetY)] != 0);

        if (findBackground)
        {
            // The original would retry forever. Scan from its rolled target without
            // consuming additional random numbers or crossing objects or special tiles.
            int length = direction is 0 or 4 ? Math.Abs(startY - targetY) : Math.Abs(startX - targetX);
            if (startX >= mapWidth || startY >= mapHeight || length < 2) RefuseBlockedEdge();
            int rolled = direction is 0 or 4 ? targetX - originX - 1 : targetY - originY - 1;
            bool found = false;
            // Keep existing choices first. On Level 11 a single empty wall cell
            // can also separate the room from an already carved passage.
            int passes = Word(data, 0x96) == 11 ? 2 : 1;
            for (int pass = 0; pass < passes && !found; pass++)
            {
                for (int side = skipOccupiedEdge ? 1 : 0; side < 4 && !found; side++)
                {
                    ushort facing = (ushort)((direction + side * 2) % 8);
                    bool vertical = facing is 0 or 4;
                    int count = (vertical ? roomWidth : roomHeight) - 1;
                    int dx = facing switch { 2 => 1, 6 => -1, _ => 0 };
                    int dy = facing switch { 4 => 1, 0 => -1, _ => 0 };
                    for (int i = 0; i < count; i++)
                    {
                        int offset = 1 + (rolled + i) % count;
                        int x = originX + (vertical ? offset : dx < 0 ? -1 : roomWidth);
                        int y = originY + (!vertical ? offset : dy < 0 ? -1 : roomHeight);
                        int endX = x + dx * length, endY = y + dy * length;
                        if (x < 1 || y < 25 || x >= mapWidth - 1 || y >= mapHeight - 1 ||
                            endX < 1 || endY < 1 || endX >= mapWidth - 1 || endY >= mapHeight - 1) continue;
                        int cell = Offset(data, (ushort)x, (ushort)y);
                        int stride = (dy * 64 + dx) * 3;
                        if (data[cell + 2] != 0) continue;
                        if (pass == 0)
                        {
                            if (Word(data, 0x96) == 3 && data[cell] != 4) continue;
                            if (!IsBackground(data, cell) || !ClearCorridor(data, cell, stride, length)) continue;
                        }
                        else if (data[cell] != 0 || data[cell - stride] != 1 || data[cell + stride] != 1)
                            continue;
                        (startX, startY, targetX, targetY) = ((ushort)endX, (ushort)endY, (ushort)x, (ushort)y);
                        direction = facing;
                        found = true;
                        break;
                    }
                }
                if (pass == 0 && !found && Word(data, 0x96) is 6 or 7 or 11 or 12 && HasOtherPassage())
                {
                    random = state;
                    return;
                }
            }
            if (!found)
                RefuseBlockedEdge();
        }

        EpisodeTwoDungeonCorridorRules.Carve(data, tileAppearances, tileFloorClasses,
            direction, direction, new((short)startX, (short)startY), new((short)targetX, (short)targetY),
            createTrap, ref state);
        random = state;

        (ushort, ushort, ushort, ushort) North()
        {
            targetY = roomBytes.Length == 0 ? (ushort)(originY - 1) : AddSigned(roomBytes, 4, originY);
            targetX = roomBytes.Length == 0 ? (ushort)(Next((ushort)(roomWidth - 1)) + originX + 1) : AddSigned(roomBytes, 5, originX);
            startX = targetX;
            startY = EdgeOffset(targetY, Next(10));
            return (startX, startY, targetX, targetY);
        }

        (ushort, ushort, ushort, ushort) East()
        {
            targetY = roomBytes.Length == 0 ? (ushort)(Next((ushort)(roomHeight - 1)) + originY + 1) : AddSigned(roomBytes, 6, originY);
            targetX = roomBytes.Length == 0 ? (ushort)(roomWidth + originX) : AddSigned(roomBytes, 7, originX);
            startY = targetY;
            startX = (ushort)Math.Min(Next(10) + targetX + 6, mapHeight - 2);
            return (startX, startY, targetX, targetY);
        }

        (ushort, ushort, ushort, ushort) South()
        {
            targetY = roomBytes.Length == 0 ? (ushort)(roomHeight + originY) : AddSigned(roomBytes, 8, originY);
            targetX = roomBytes.Length == 0 ? (ushort)(Next((ushort)(roomWidth - 1)) + originX + 1) : AddSigned(roomBytes, 9, originX);
            startX = targetX;
            startY = (ushort)Math.Min(Next(10) + targetY + 6, mapWidth - 2);
            return (startX, startY, targetX, targetY);
        }

        (ushort, ushort, ushort, ushort) West()
        {
            targetY = roomBytes.Length == 0 ? (ushort)(Next((ushort)(roomHeight - 1)) + originY + 1) : AddSigned(roomBytes, 10, originY);
            targetX = roomBytes.Length == 0 ? (ushort)(originX - 1) : AddSigned(roomBytes, 11, originX);
            startX = EdgeOffset(targetX, Next(10));
            startY = targetY;
            return (startX, startY, targetX, targetY);
        }

        bool HasOtherPassage()
        {
            for (int side = 1; side < 4; side++)
            {
                ushort facing = (ushort)((direction + side * 2) % 8);
                HasNoEmptyTargetEdge(data, mapWidth, mapHeight, facing, roomWidth, roomHeight,
                    originX, originY, out _, out bool connected, out _);
                if (connected) return true;
            }
            return false;
        }

        ushort EdgeOffset(ushort edge, ushort roll)
        {
            ushort value = unchecked((ushort)(edge - roll - 6));
            return value == 0 ? (ushort)1 : value;
        }
    }

    static bool IsBackground(ReadOnlySpan<byte> data, int cell) =>
        data[cell + 1] == 6 && (data[cell] is 4 or 7 || data[cell] == 15 && Word(data, 0x96) is 11 or 12);

    static bool ClearCorridor(ReadOnlySpan<byte> data, int cell, int stride, int length)
    {
        for (int step = 1; step < length; step++)
        {
            cell += stride;
            if (data[cell] == 1) return true;
            if (Word(data, 0x96) == 3 && data[cell] == 7) return false;
            if (data[cell + 2] != 0 || !(data[cell] == 0 || IsBackground(data, cell)))
                return false;
        }
        return true;
    }

    static void RefuseBlockedEdge()
    {
        throw new NotSupportedException("C2 native room-connection retry has no empty target edge cell and cannot terminate.");
    }

    static bool HasNoEmptyTargetEdge(ReadOnlySpan<byte> data, ushort mapWidth, ushort mapHeight,
        ushort direction, ushort roomWidth, ushort roomHeight, ushort originX, ushort originY, out bool onlyBackground, out bool hasPassage, out bool scanAllowed)
    {
        onlyBackground = scanAllowed = true;
        hasPassage = false;
        int count = direction is 0 or 4 ? roomWidth : roomHeight;
        if (count <= 1) return false;
        bool blocked = true;
        for (int offset = 1; offset < count; offset++)
        {
            int x = direction switch
            {
                0 or 4 => originX + offset,
                2 => originX + roomWidth,
                _ => originX - 1
            };
            int y = direction switch
            {
                0 => originY - 1,
                2 or 6 => originY + offset,
                _ => originY + roomHeight
            };
            if ((uint)x >= mapWidth || (uint)y >= mapHeight) return false;
            int cell = Offset(data, (ushort)x, (ushort)y);
            if (data[cell] == 0) blocked = false;
            if (data[cell] == 1 && data[cell + 2] == 0 &&
                (direction is 0 or 4 ? y > 0 && y + 1 < mapHeight : x > 0 && x + 1 < mapWidth))
            {
                int stride = direction switch { 0 => -192, 2 => 3, 4 => 192, _ => -3 };
                hasPassage |= data[cell - stride] == 1 && data[cell + stride] == 1;
            }
            // The Level 3 scan checks each candidate and its path. Other terrain on the edge stays intact.
            scanAllowed &= y >= 25 && data[cell + 1] == 6 && data[cell + 2] == 0;
            onlyBackground &= y >= 25 && data[cell] == 4 && data[cell + 1] == 6 && data[cell + 2] == 0;
        }
        return blocked;
    }

    static ushort AddSigned(ReadOnlySpan<byte> roomRecord, int offset, ushort origin)
        => unchecked((ushort)(origin + (sbyte)roomRecord[offset]));

    static int Offset(ReadOnlySpan<byte> data, ushort x, ushort y)
    {
        ushort width = Word(data, 0x0388), height = Word(data, 0x038A);
        if (width is < 1 or > 64 || height is < 1 or > 64 || x >= width || y >= height)
            throw new ArgumentOutOfRangeException(nameof(x));
        return 0x0CF2 + (y * 64 + x) * 3;
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset)
        => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
