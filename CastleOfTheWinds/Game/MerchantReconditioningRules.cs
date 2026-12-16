using System.Buffers.Binary;
namespace CastleOfTheWinds.Game;

public static class MerchantReconditioningRules
{
    // Episode I 1070:2c6a. The caller supplies the added charge count after its first RNG draw.
    public static bool Apply(Span<byte> item, ReadOnlySpan<byte> definitions, ushort added, ushort chance, bool episodeTwo = false)
    {
        ushort packed = BinaryPrimitives.ReadUInt16LittleEndian(item[14..]);
        if (chance < unchecked((ushort)((packed >> 2) + added + 15))) return false;
        // CASTLE2 11:2c3c uses the same arithmetic with different unit-price tables.
        int table = item[0] == 3 ? (episodeTwo ? 0x22ab : 0x22d9) : (episodeTwo ? 0x1f51 : 0x1f7f);
        int entry = table + item[1] * 14;
        uint unit = BinaryPrimitives.ReadUInt32LittleEndian(definitions[entry..]);
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(item[2..]);
        BinaryPrimitives.WriteUInt32LittleEndian(item[2..], unchecked(value + unit * (uint)(int)(short)added));
        ushort total = unchecked((ushort)(packed + added * 4));
        BinaryPrimitives.WriteUInt16LittleEndian(item[14..], (ushort)((total & ~3) | (packed & 3)));
        return true;
    }
}
