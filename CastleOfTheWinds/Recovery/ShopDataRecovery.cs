using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ShopDataRecovery
{
    public static ushort[] ReadTitleIds(NeImage image)
    {
        Validate(image); var code = image.Data(image.Segments[17]);
        return Enumerable.Range(0, 8).Select(i => BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x64 + i * 2))).ToArray();
    }
    public static byte[] ReadCounts(NeImage image, ushort shop)
    {
        Validate(image);
        if (shop is not (0 or 1 or 4 or 5 or 6 or 7)) throw new ArgumentOutOfRangeException(nameof(shop));
        return image.Data(image.Segments[17]).AsSpan(0xa2 + shop * 22, 22).ToArray();
    }
    public static ShopItemRequest[] ReadFixedItems(NeImage image)
    {
        Validate(image); var code = image.Data(image.Segments[17]);
        return Enumerable.Range(0, 6).Select(i => new ShopItemRequest(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x180 + i * 4)),
            code[0x17f + i * 4], code[0x17e + i * 4], 1)).ToArray();
    }
    static void Validate(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Shop tables are recovered only for the supplied episode-one executable.");
    }
}
