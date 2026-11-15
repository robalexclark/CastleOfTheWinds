using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ManaRestorationItemRules
{
    public static bool TryRead(ReadOnlySpan<byte> item, out ushort percentage, out ushort minimum)
    {
        percentage = minimum = 0;
        if (item.Length != 22 || item[0] != 1 || item[8] != 0x54 || (item[9] & ~1) != 2 || item[10] != 0x11 || item[11] != 0 ||
            Word(item, 12) != 0x1072 || Word(item, 14) != 0 || Word(item, 20) != 0) return false;
        (percentage, minimum) = item[1] switch
        {
            12 => ((ushort)30, (ushort)12),
            17 => ((ushort)60, (ushort)25),
            28 => ((ushort)100, (ushort)40),
            _ => ((ushort)0, (ushort)0)
        };
        return percentage != 0 && Word(item, 16) == percentage && Word(item, 18) == minimum;
    }

    public static short Restore(ReadOnlySpan<byte> item, short mana, short maximum, out bool worked)
    {
        if (!TryRead(item, out ushort percentage, out ushort minimum))
            throw new NotSupportedException("Only the three recovered mana-restoring potions can be used.");
        worked = maximum >= 0;
        if (!worked) return mana;
        int amount = Math.Max(minimum, maximum * percentage / 100);
        return (short)Math.Min(mana + amount, maximum);
    }

    public static short Restore(short mana, short maximum, ushort percentage, ushort minimum, out bool worked)
    {
        worked = maximum >= 0;
        if (!worked) return mana;
        // Native1080:0bf4 IMUL followed by0bf9 CWD discards the high product word.
        short proportional = (short)(unchecked((short)(maximum * (short)percentage)) / 100);
        short amount = Math.Max(unchecked((short)minimum), proportional);
        if (mana < 0 && percentage == 100) amount = unchecked((short)(maximum - mana));
        return Math.Min(unchecked((short)(mana + amount)), maximum);
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
