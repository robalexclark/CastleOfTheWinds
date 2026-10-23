namespace CastleOfTheWinds.Game;

public static class EpisodeTwoItemKnowledgeRules
{
    public static bool IsKnown(ReadOnlySpan<byte> data, byte kind, byte subtype)
    {
        int table = Table(kind), offset = table + (subtype >> 3);
        return table >= 0 && data.Length > offset && (data[offset] & (1 << (subtype & 7))) != 0;
    }

    public static byte Apply(ushort mode, Span<byte> data, Span<byte> item)
    {
        if (data.Length <= 0x4211 || item.Length <= 9) throw new ArgumentException("Expected a complete C2 data segment and item record.");
        if ((mode & 1) != 0) item[9] |= 1;
        int table = Table(item[0]);
        if (table < 0) return 0;
        int offset = table + (item[1] >> 3), mask = 1 << (item[1] & 7);
        if ((mode & 2) != 0)
        {
            data[offset] |= (byte)mask;
            return 1;
        }
        return (byte)(data[offset] & mask);
    }

    static int Table(byte kind) => kind switch
    {
        1 => 0x3D7C,
        2 => 0x3D8C,
        3 => 0x41F2,
        4 => 0x3D91,
        _ => -1
    };
}
