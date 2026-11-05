namespace CastleOfTheWinds.Game;

public static class ItemGraphicsRules
{
    public static ushort ReadIcon(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data, ReadOnlySpan<byte> code)
        => ReadIcon(item, data, code, false);

    internal static ushort ReadEpisodeTwoIcon(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data, ReadOnlySpan<byte> code)
        => ReadIcon(item, data, code, true);

    // C2 1050:0caa and 196c share these branches; their lookup tables and knowledge bytes are relocated.
    static ushort ReadIcon(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data, ReadOnlySpan<byte> code, bool episodeTwo)
    {
        if (item.IsEmpty) return 0x5f;
        if (item.Length < 10 || data.Length != 65536 || code.Length < (episodeTwo ? 0x122f : 0x12f9)) throw new ArgumentException("Expected item flags, original world and icon tables.");
        byte kind = item[0], subtype = item[1], flags = item[9];
        int knowledge = episodeTwo
            ? kind switch { 1 => 0x3d7c, 2 => 0x3d8c, 3 => 0x41f2, 4 => 0x3d91, _ => -1 }
            : kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
        int tableOffset = episodeTwo ? 10 : 0;
        bool known = (flags & 1) != 0 || knowledge >= 0 && (data[knowledge + (subtype >> 3)] & (1 << (subtype & 7))) != 0;
        int quality = (flags & 1) == 0 || (flags & 6) == 6 ? 0 : flags & 6;
        return kind switch
        {
            1 => !known ? (ushort)0x46 : (ushort)(subtype switch
            {
                0 => 0x90, 2 => 0x8b, 4 or 5 or 8 => 0xa1, 10 => 0x8c, 16 => 0x8d,
                >= 34 and <= 37 => 0x8f, >= 38 and <= 42 => 0x8e, _ => 0x46
            }),
            2 => subtype == 1 ? (ushort)0x48 : (ushort)0x47,
            3 => known ? code[0x119e + tableOffset + subtype] : (ushort)0x49,
            4 => known ? code[0x118d + tableOffset + subtype] : (ushort)0x4a,
            5 => (flags & 1) != 0 ? code[0x11ee + tableOffset + subtype] : (ushort)0x4b,
            6 => code[(quality == 2 ? 0x11b8 : quality == 4 ? 0x11ca : 0x11dc) + tableOffset + subtype],
            7 => quality switch
            {
                2 => subtype < 4 ? (ushort)0x85 : (ushort)0x6c,
                4 => subtype < 4 ? (ushort)0x86 : (ushort)0x6d,
                _ => subtype == 0 ? (ushort)0x6e : subtype < 4 ? (ushort)0x50 : (ushort)0x4f
            },
            8 => quality switch
            {
                2 => subtype < 3 || subtype == 4 ? (ushort)0x87 : (ushort)0x93,
                4 => subtype < 3 || subtype == 4 ? (ushort)0x88 : (ushort)0x94,
                _ => subtype == 0 ? (ushort)0xa2 : subtype < 3 || subtype == 4 ? (ushort)0x52 : (ushort)0x51
            },
            9 when episodeTwo && subtype == 8 => 0xac,
            9 => quality switch
            {
                2 => subtype == 1 ? (ushort)0x84 : (ushort)0x81,
                4 => subtype == 1 ? (ushort)0x83 : (ushort)0x80,
                _ => subtype == 0 ? (ushort)0xa3 : subtype == 1 ? (ushort)0x54 : (ushort)0x53
            },
            10 => subtype == 0 ? (ushort)0xae : quality == 2 ? (ushort)0x7a : quality == 4 ? (ushort)0x79 : (ushort)0x55,
            11 => subtype == 0 ? (ushort)0xad : quality == 2 ? subtype == 5 ? (ushort)0x7f : (ushort)0x7e : quality == 4 ? (ushort)0x7d : (ushort)0x56,
            12 => subtype == 0 ? (ushort)0xaf : quality == 2 ? (ushort)0x7c : quality == 4 ? (ushort)0x7b : (ushort)0x57,
            13 => quality == 2 ? (ushort)0x91 : quality == 4 ? (ushort)0x92 : (ushort)0x58,
            14 => subtype == 0 ? (ushort)0xb2 : quality == 2 ? subtype == 6 ? (ushort)0x76 : (ushort)0x77 : quality == 4 ? (ushort)0x78 : (ushort)0x59,
            15 => code[0x11b2 + tableOffset + subtype], 16 => code[0x11f9 + tableOffset + subtype], 17 => 0x5e,
            18 => code[0x1194 + tableOffset + subtype], 19 => 0x28, 20 => 0xc2, _ => 1
        };
    }
}
