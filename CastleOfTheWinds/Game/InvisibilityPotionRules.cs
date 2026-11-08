using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class InvisibilityPotionRules
{
    public static bool Matches(ReadOnlySpan<byte> item)
    {
        int count = item.Length >= 11 ? item[10] & 15 : 0, capacity = item.Length >= 11 ? item[10] >> 4 : 0;
        if (item.Length < 32 || item[0] != 1 || item[1] != 13 || (item[8] & 4) == 0 || count != 2 ||
            capacity < count || item[11] != 0 || item.Length < 12 + capacity * 10) return false;
        return Word(item, 12) == 0x9047 && Word(item, 14) == 120 && Word(item, 16) == 0xffff &&
            Word(item, 18) == 0 && Word(item, 20) == 0 && Word(item, 22) == 0x1047 &&
            Word(item, 24) == 0 && Word(item, 26) == 1 && Word(item, 28) == 0 && Word(item, 30) == 0;
    }

    static ushort Word(ReadOnlySpan<byte> item, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(item[offset..]);
}
