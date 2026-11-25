using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class MapMessageRules
{
    // Episode I 1088:0b70 message projection; native18d5 default cases preserve the event and text.
    public static ushort? Visit(Span<byte> obj)
    {
        if (obj.Length != 8) throw new ArgumentException("Expected an eight-byte map object.", nameof(obj));
        byte kind = (byte)(obj[5] >> 2);
        if (kind is 0 or 11 or 12 or 14 or >= 20) return null;
        if (kind is not (8 or 10 or 13)) throw new ArgumentException("Unsupported map message event.", nameof(obj));
        ushort text = BinaryPrimitives.ReadUInt16LittleEndian(obj[6..]);
        if (kind == 13)
        {
            ushort packed = BinaryPrimitives.ReadUInt16LittleEndian(obj[4..]);
            BinaryPrimitives.WriteUInt16LittleEndian(obj[4..], (ushort)((packed & 0x3ff) | 0x3800));
            BinaryPrimitives.WriteUInt16LittleEndian(obj[6..], 0);
        }
        return text;
    }
}
