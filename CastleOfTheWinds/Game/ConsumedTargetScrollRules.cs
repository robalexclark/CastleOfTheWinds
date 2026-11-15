using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ConsumedTargetScrollRules
{
    //1068:1522 executes a single immediate use descriptor through1080:070a.
    // Price, subtype and spare allocation capacity do not select its operation.
    public static bool TryRead(ReadOnlySpan<byte> item, out ushort spell)
    {
        spell = 0;
        if (!ItemEffectRecordRules.HasLayout(item, 1) || item[0] != 2 ||
            (item[8] & 0xf4) != 0x54 || Word(item, 12) != 0x1069 ||
            Word(item, 14) != 0 || Word(item, 18) != 0 || Word(item, 20) != 0)
            return false;
        spell = Word(item, 16);
        return spell is 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35;
    }
    static ushort Word(ReadOnlySpan<byte> item, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(item[offset..]);
}
