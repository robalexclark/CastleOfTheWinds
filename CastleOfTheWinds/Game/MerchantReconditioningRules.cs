using System.Buffers.Binary;
namespace CastleOfTheWinds.Game;

public static class MerchantReconditioningRules
{
    // Episode I 1070:2c6a. The caller supplies the added charge count after its first RNG draw.
    public static bool Apply(Span<byte> item, ReadOnlySpan<byte> definitions, ushort added, ushort chance)
    {
        ushort packed = BinaryPrimitives.ReadUInt16LittleEndian(item[14..]);
        if (chance < unchecked((ushort)((packed >> 2) + added + 15))) return false;
        int entry = (item[0] == 3 ? 0x22d9 : 0x1f7f) + item[1] * 14;
        uint unit = BinaryPrimitives.ReadUInt32LittleEndian(definitions[entry..]);
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(item[2..]);
        BinaryPrimitives.WriteUInt32LittleEndian(item[2..], unchecked(value + unit * (uint)(int)(short)added));
        ushort total = unchecked((ushort)(packed + added * 4));
        BinaryPrimitives.WriteUInt16LittleEndian(item[14..], (ushort)((total & ~3) | (packed & 3)));
        return true;
    }
}
