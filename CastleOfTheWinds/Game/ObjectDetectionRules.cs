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
