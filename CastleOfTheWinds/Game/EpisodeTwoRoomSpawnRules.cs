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
        if (mode != 1) throw new NotSupportedException("C2 room-spawn placement is recovered only for mode1.");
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
                    byte tile = data[cell];
                    byte appearance = (byte)(tileData[0xf6 + tile * 4] & 0x3f);
                    if (appearance == 0x30) appearance = data[0x411f + tile];
                    bool passable = appearance == 0 || tile < 0x67 || tile > 0x80 || data[cell + 1] == 0
                        ? (tileData[0xf6 + tile * 4] & 0x80) != 0
                        : true;
                    if (passable) columns.Add((byte)x);
                }

                if (columns.Count != 0)
                {
                    ushort xOffset = Draw((ushort)columns.Count);
                    int x = columns[xOffset];
                    int cell = 0x0cf2 + (y * 64 + x) * 3;
                    byte objectIndex = data[cell + 2];
                    bool retry = false;
                    if (mode != 0 && objectIndex != 0)
                    {
                        MapObjectRecord record = resolve(objectIndex);
                        retry = record.EntityReference != 0;
                    }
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
}
