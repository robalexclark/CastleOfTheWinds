namespace CastleOfTheWinds.Game;

public static class EpisodeTwoRoomSpawnRules
{
    // Native 1040:0a50 chooses a row, collects passable columns, then samples one column.
    // A rejected occupied cell restarts at a newly sampled row.
    public static MapPosition? Find(byte[] data, ReadOnlySpan<byte> tileData,
        ushort mode, ushort left, ushort top, ushort right, ushort bottom,
        Func<byte, MapObjectRecord> resolve, ref uint random)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.", nameof(data));
        if (tileData.Length < 0x4f6) throw new ArgumentException("C2 tile segment lacks 1088:224e/230a tables.", nameof(tileData));
        ArgumentNullException.ThrowIfNull(resolve);
        if (mode is not (1 or 13)) throw new NotSupportedException("C2 room-spawn placement is recovered only for modes1 and13.");
        if (left > right || top > bottom || right > 64 || bottom > 64)
            throw new ArgumentOutOfRangeException(nameof(left));
        int rows = bottom - top;
        uint state = random;
        if (rows < 1) { random = state; WriteRandom(); return null; }
        while (true)
        {
            int y = top + Draw((ushort)rows);
            int emptyRows = 0;
            while (true)
            {
                var columns = new List<byte>();
                for (int x = left; x < right; x++)
                {
                    int cell = 0x0cf2 + (y * 64 + x) * 3;
                    if (NativePassable(data, tileData, data[cell], data[cell + 2])) columns.Add((byte)x);
                }

                if (columns.Count != 0)
                {
                    ushort xOffset = Draw((ushort)columns.Count);
                    int x = columns[xOffset];
                    int cell = 0x0cf2 + (y * 64 + x) * 3;
                    byte objectIndex = data[cell + 2];
                    bool retry = false;
                    if (objectIndex != 0)
                    {
                        MapObjectRecord record = resolve(objectIndex);
                        retry = (mode & 1) != 0 && record.EntityReference != 0 ||
                            (mode & 2) != 0 && record.ContentsReference != 0;
                    }
                    retry |= (mode & 4) != 0 && x == data[0x4e23] && y == data[0x4e22];
                    retry |= (mode & 8) != 0 && tileData[0xf7 + data[cell] * 4] == 11;
                    if (!retry)
                    {
                        random = state;
                        WriteRandom();
                        return new((short)x, (short)y);
                    }
                    break;
                }

                y++;
                if (y == bottom) y = top;
                emptyRows++;
                if (emptyRows == rows)
                {
                    random = state;
                    WriteRandom();
                    return null;
                }
            }
        }

        ushort Draw(ushort bound)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(state, bound);
            state = draw.State;
            return draw.Value;
        }

        void WriteRandom() => System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), state);
    }
    public static MapPosition? FindRandom(byte[] data, byte[] tileData, ushort mode,
        Func<byte, MapObjectRecord> resolve, ref uint random)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.", nameof(data));
        if (tileData.Length < 0x4f6) throw new ArgumentException("C2 tile segment lacks 1088:224e/230a tables.", nameof(tileData));
        ArgumentNullException.ThrowIfNull(resolve);
        if (mode is not (5 or 13)) throw new NotSupportedException("C2 random map scan is recovered only for modes5 and13.");
        int width = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x38a));
        int height = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x388));
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(data));
        uint state = random;
        int y = Draw((ushort)height), x = Draw((ushort)width);
        for (int scanned = 0; scanned < width * height; scanned++)
        {
            int cell = 0x0cf2 + (y * 64 + x) * 3;
            byte tile = data[cell], objectIndex = data[cell + 2];
            if (NativePassable(data, tileData, tile, objectIndex))
            {
                MapObjectRecord? record = objectIndex == 0 ? null : resolve(objectIndex);
                bool rejected = (mode & 1) != 0 && record is { EntityReference: not 0 } ||
                    (mode & 2) != 0 && record is { ContentsReference: not 0 } ||
                    (mode & 4) != 0 && x == data[0x4e23] && y == data[0x4e22] ||
                    (mode & 8) != 0 && tileData[0xf7 + tile * 4] == 11;
                if (!rejected)
                {
                    random = state;
                    WriteRandom();
                    return new((short)x, (short)y);
                }
            }
            if (++x == width) { x = 0; if (++y == height) y = 0; }
        }
        random = state;
        WriteRandom();
        return null;

        int Draw(ushort bound)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(state, bound);
            state = draw.State;
            return draw.Value;
        }
        void WriteRandom() => System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), state);
    }

    public static MapPosition? FindAdjacent(byte[] data, ReadOnlySpan<byte> tileData, ushort mode,
        Func<byte, MapObjectRecord> resolve)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.", nameof(data));
        return FindAdjacent(data, tileData, mode, new(data[0x4e23], data[0x4e22]), resolve);
    }

    public static MapPosition? FindAdjacent(byte[] data, ReadOnlySpan<byte> tileData, ushort mode,
        MapPosition origin, Func<byte, MapObjectRecord> resolve)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.", nameof(data));
        if (tileData.Length < 0x4f6) throw new ArgumentException("C2 tile segment lacks 1088:224e/230a tables.", nameof(tileData));
        ArgumentNullException.ThrowIfNull(resolve);
        if (mode != 5) throw new NotSupportedException("C2 adjacent creature placement is recovered only for mode5.");
        int width = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x38a));
        int height = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x388));
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(data));
        int x = origin.X, y = origin.Y, playerX = data[0x4e23], playerY = data[0x4e22];
        foreach ((int dx, int dy) in new (int, int)[]
                 { (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1) })
        {
            int candidateX = x + dx, candidateY = y + dy;
            if ((uint)candidateX >= width || (uint)candidateY >= height) continue;
            int cell = 0x0cf2 + (candidateY * 64 + candidateX) * 3;
            byte tile = data[cell], objectIndex = data[cell + 2];
            if (!NativePassable(data, tileData, tile, objectIndex)) continue;
            MapObjectRecord? record = objectIndex == 0 ? null : resolve(objectIndex);
            if (record is { EntityReference: not 0 } || candidateX == playerX && candidateY == playerY) continue;
            return new((short)candidateX, (short)candidateY);
        }
        return null;
    }

    static bool NativePassable(byte[] data, ReadOnlySpan<byte> tileData, byte tile, byte objectIndex)
    {
        byte appearance = (byte)(tileData[0xf6 + tile * 4] & 0x3f);
        if (appearance == 0x30) appearance = data[0x411f + tile];
        return appearance != 0 && tile is >= 0x67 and <= 0x80 && objectIndex != 0 ||
            (tileData[0xf6 + tile * 4] & 0x80) != 0;
    }

}
