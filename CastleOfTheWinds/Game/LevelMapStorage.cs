namespace CastleOfTheWinds.Game;

public static class LevelMapStorage
{
    // Episode I 10b0:1d8c and1fc0: three separate 4096-cell planes, (count,value) runs limited to255.
    public static byte[] Encode(ReadOnlySpan<byte> map)
    {
        if (map.Length != 0x3000) throw new ArgumentException("Expected the complete 64 by64 map.", nameof(map));
        var output = new List<byte>();
        for (int plane = 0; plane < 3; plane++)
        {
            byte value = map[plane]; int count = 1;
            for (int cell = 1; cell < 4096; cell++)
            {
                byte next = map[cell * 3 + plane];
                if (next == value && count < 255) count++;
                else { output.Add((byte)count); output.Add(value); value = next; count = 1; }
            }
            output.Add((byte)count); output.Add(value);
        }
        return output.ToArray();
    }

    public static byte[] Decode(ReadOnlySpan<byte> input, out int consumed)
    {
        var map = new byte[0x3000]; consumed = 0;
        for (int plane = 0; plane < 3; plane++)
        {
            int cell = 0;
            while (cell < 4096)
            {
                if (input.Length - consumed < 2) throw new InvalidDataException("Truncated map run.");
                int count = input[consumed++]; byte value = input[consumed++];
                if (count == 0 || count > 4096 - cell) throw new InvalidDataException("Map run crosses its plane boundary or has zero length.");
                for (int end = cell + count; cell < end; cell++) map[cell * 3 + plane] = value;
            }
        }
        return map;
    }
}
