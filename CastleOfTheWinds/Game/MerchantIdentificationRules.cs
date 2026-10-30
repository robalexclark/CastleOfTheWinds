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

    // Episode I 1068:1956 with the merchant caller's mode3: mark the record identified and set
    // shared subtype knowledge for kinds1..4. Other fee-eligible kinds only receive the record flag.
    public static byte Apply(Span<byte> item, Span<byte> data)
    {
        if (item.Length < 10 || data.Length != 65536) throw new ArgumentException("Expected an item record and complete game data.");
        byte kind = item[0], subtype = item[1];
        item[9] |= 1;
        int offset = kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
        if (offset < 0) return 0;
        data[offset + (subtype >> 3)] |= (byte)(1 << (subtype & 7));
        return 1;
    }
}
