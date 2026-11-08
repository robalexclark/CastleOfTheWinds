using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ObjectDetectionRules
{
    // Episode I10a8:0f68, map cells at stride64; occupants without floor contents are not detected.
    public static void Reveal(Span<byte> map, int width, int height, ReadOnlySpan<ushort> floorContents)
    {
        if ((uint)width > 64 || (uint)height > 64 || map.Length < height * 64 * 3)
            throw new ArgumentException("Expected the original bounded map stride.", nameof(map));
        if (floorContents.Length != 256) throw new ArgumentException("Expected all256 map-object slots.", nameof(floorContents));
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int cell = (y * 64 + x) * 3; byte index = map[cell + 2];
            if (index != 0 && floorContents[index] != 0) map[cell + 1] |= 2;
        }
    }

    public static void Reveal(Span<byte> map, int width, int height, IEnumerable<KeyValuePair<byte, byte[]>> objects)
    {
        ushort[] contents = new ushort[256];
        foreach (var (index, record) in objects)
        {
            if (record.Length < 4) throw new ArgumentException("Expected native map-object records.", nameof(objects));
            contents[index] = BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(2));
        }
        Reveal(map, width, height, contents);
    }

    // Episode I 10a8:1036: far traps consume one seeded native RNG draw each before the flag update.
    public static uint RevealTraps(Span<byte> map, int width, int height, ReadOnlySpan<byte> terrainDefinitions,
        MapPosition player, uint randomState)
    {
        if ((uint)width > 64 || (uint)height > 64 || map.Length < height * 64 * 3)
            throw new ArgumentException("Expected the original bounded map stride.", nameof(map));
        if (terrainDefinitions.Length < 0x10f + 256 * 4) throw new ArgumentException("Expected the original terrain definitions.", nameof(terrainDefinitions));
        uint random = randomState;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int cell = (y * 64 + x) * 3;
            if (terrainDefinitions[0x10f + map[cell] * 4] != 11) continue;
            short distance = MovementRules.GetDistance(new((short)x, (short)y), player);
            if (distance > 10)
            {
                var step = OriginalRandomRules.Next(random, 100); random = step.State;
                if (step.Value <= (distance - 10) * 2) continue;
            }
            map[cell + 1] = (byte)((map[cell + 1] | 2) & 0xef);
        }
        return random;
    }

    public static ushort AnimationWait(int startCentiseconds, int currentCentiseconds, int frame)
    {
        if ((uint)frame >= 12) throw new ArgumentOutOfRangeException(nameof(frame));
        int current = AdjustClock(startCentiseconds, currentCentiseconds);
        int deadline = startCentiseconds + 14 * (frame + 1);
        return current < deadline ? unchecked((ushort)(deadline - current)) : (ushort)0;
    }
    public static bool Waiting(int startCentiseconds, int currentCentiseconds, ushort duration)
        => AdjustClock(startCentiseconds, currentCentiseconds) < startCentiseconds + duration;
    static int AdjustClock(int start, int current)
    {
        if ((uint)start >= 8640000 || (uint)current >= 8640000) throw new ArgumentOutOfRangeException(nameof(current));
        return current / 360000 < start / 360000 ? current + 8640000 : current;
    }

    // Native2096(128,...): eight expanding circles, erased four frames behind;12 frames,14cs apart.
    public static int[] AnimationRadii(int frame)
    {
        if ((uint)frame >= 12) throw new ArgumentOutOfRangeException(nameof(frame));
        int radius = (frame + 1) * 16;
        return frame < 4 ? [radius] : frame < 8 ? [radius, radius - 64] : [radius - 64];
    }
}
