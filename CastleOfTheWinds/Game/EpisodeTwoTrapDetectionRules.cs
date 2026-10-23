namespace CastleOfTheWinds.Game;

public static class EpisodeTwoTrapDetectionRules
{
    public static void Apply(byte[] data, byte[] tileCategories, ref uint random)
    {
        if (data.Length != 65536 || tileCategories.Length < 256 ||
            Word(data, 0x0388) is < 1 or > 64 || Word(data, 0x038A) is < 1 or > 64)
            throw new NotSupportedException("C2 trap detection requires a complete map and tile-category table.");
        int width = Word(data, 0x038A), height = Word(data, 0x0388);
        int playerX = data[0x4E23], playerY = data[0x4E22];
        if (playerX >= width || playerY >= height)
            throw new NotSupportedException("C2 trap detection from outside the recovered map is not supported.");

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int cell = 0x0CF2 + (y * 64 + x) * 3;
            if (tileCategories[data[cell]] != 11) continue;
            int distance = MovementRules.GetDistance(new((short)x, (short)y), new((short)playerX, (short)playerY));
            if (distance > 10)
            {
                RandomStep step = EpisodeTwoRandomRules.Next(random, 100);
                random = step.State;
                if (step.Value <= (distance - 10) * 2) continue;
            }
            data[cell + 1] = (byte)((data[cell + 1] | 2) & 0xEF);
        }
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
