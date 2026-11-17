namespace CastleOfTheWinds.Game;

public static class MerchantIdentificationRules
{
    public static bool IsKnown(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data)
    {
        if (item.Length < 10 || data.Length != 65536) throw new ArgumentException("Expected an item record and complete game data.");
        if ((item[9] & 1) != 0) return true;
        int offset = item[0] switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
        return offset >= 0 && (data[offset + (item[1] >> 3)] & (1 << (item[1] & 7))) != 0;
    }

    // Native1068:1956: bit0 identifies this record; bit1 learns its shared subtype.
    public static byte Apply(Span<byte> item, Span<byte> data, ushort mode = 3)
    {
        if (item.Length < 10 || data.Length != 65536) throw new ArgumentException("Expected an item record and complete game data.");
        byte kind = item[0], subtype = item[1];
        if ((mode & 1) != 0) item[9] |= 1;
        int offset = kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
        if (offset < 0) return 0;
        if ((mode & 2) == 0) return (byte)(data[offset + (subtype >> 3)] & (1 << (subtype & 7)));
        data[offset + (subtype >> 3)] |= (byte)(1 << (subtype & 7));
        return 1;
    }
}
