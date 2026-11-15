using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class HealingItemRules
{
    public static bool TryRead(ReadOnlySpan<byte> item, out ushort percentage, out ushort minimum)
    {
        percentage = minimum = 0;
        if (item.Length != 22 || item[0] is not (1 or 2) || item[10] != 0x11 || (item[8] & 0x14) != 0x14 || (item[8] & 0xc0) != 0x40 ||
            (Word(item, 12) & 0x3ff) != 100 || item[13] != 0x10 || Word(item, 14) != 0 || Word(item, 20) != 0) return false;
        (percentage, minimum) = (item[0], item[1]) switch
        {
            (1, 2) => ((ushort)20, (ushort)8), (1, 10) => ((ushort)40, (ushort)16),
            (1, 16) => ((ushort)60, (ushort)24), (1, 27) => ((ushort)100, (ushort)32),
            (2, 5) => ((ushort)20, (ushort)8), (2, 31) => ((ushort)40, (ushort)16),
            _ => ((ushort)0, (ushort)0)
        };
        return percentage != 0 && Word(item, 16) == percentage && Word(item, 18) == minimum;
    }

    public static ushort Heal(ReadOnlySpan<byte> item, ushort health, ushort maximum)
    {
        if (!TryRead(item, out ushort percentage, out ushort minimum))
            throw new NotSupportedException("Only the six recovered healing items can be used.");
        return Heal(health, maximum, percentage, minimum);
    }

    public static ushort Heal(ushort health, ushort maximum, ushort percentage, ushort minimum)
    {
        int amount = Math.Max(minimum, unchecked((ushort)(maximum * percentage)) / 100);
        return Math.Min(unchecked((ushort)(health + amount)), maximum);
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
