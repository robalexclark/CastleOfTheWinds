namespace CastleOfTheWinds.Game;

public static class EpisodeTwoDungeonFloorPlacementRules
{
    public static MapPosition? Find(byte[] data, ushort mode,
        Func<byte, MapObjectRecord> resolve, ref uint random, bool requireExistingSlot = false)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.");
        ushort width = Word(data, 0x0388), height = Word(data, 0x038A);
        if (width is < 1 or > 64 || height is < 1 or > 64)
            throw new ArgumentOutOfRangeException(nameof(width));
        ArgumentNullException.ThrowIfNull(resolve);

        uint state = random;
        ushort x = Next(width), y = Next(height);
        for (int scanned = 0; scanned < width * height; scanned++)
        {
            // Native 1040:04fa indexes this C2 map as x*64+y.
            int cell = 0x0CF2 + (x * 64 + y) * 3;
            if (data[cell] is 1 or 2)
            {
                byte index = data[cell + 2];
                if (requireExistingSlot && index == 0)
                {
                    Advance();
                    continue;
                }
                if (mode != 0 && index != 0)
                {
                    MapObjectRecord record = resolve(index);
                    if ((mode & 1) != 0 && record.EntityReference != 0 ||
                        (mode & 2) != 0 && record.ContentsReference != 0)
                    {
                        Advance();
                        continue;
                    }
                }
                if ((mode & 4) == 0 || x != data[0x4E23] || y != data[0x4E22])
                {
                    random = state;
                    return new((short)x, (short)y);
                }
            }
            Advance();
        }
        random = state;
        return null;

        ushort Next(ushort bound)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(state, bound);
            state = draw.State;
            return draw.Value;
        }

        void Advance()
        {
            y++;
            if (y == height)
            {
                y = 0;
                x++;
                if (x == width) x = 0;
            }
        }
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset)
        => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
