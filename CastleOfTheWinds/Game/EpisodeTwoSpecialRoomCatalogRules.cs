using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct EpisodeTwoSpecialRoomAsset(byte[] Template, byte[] Header, byte[] Room);

public static class EpisodeTwoSpecialRoomCatalogRules
{
    public static ushort SelectRandomTemplate(ushort depth, ref uint random)
    {
        ushort bound = (ushort)Math.Min(depth * 2, 18);
        RandomStep draw = EpisodeTwoRandomRules.Next(random, bound);
        random = draw.State;
        return draw.Value;
    }

    public static EpisodeTwoSpecialRoomAsset Read(ReadOnlySpan<byte> catalog, ushort templateIndex)
    {
        int templateOffset = checked(0x6e + templateIndex * 0x19);
        if (catalog.Length < 0x6c7 || templateOffset + 0x19 > catalog.Length)
            throw new NotSupportedException("C2 special-room template is outside the recovered 10a0 catalog.");

        byte[] template = catalog.Slice(templateOffset, 0x19).ToArray();
        int type = template[0];
        int headerTableOffset = 0x43 + type * 2, roomTableOffset = 0x6c5 + type * 2;
        if (roomTableOffset + 2 > catalog.Length)
            throw new NotSupportedException("C2 special-room type is outside the recovered 10a0 catalog.");
        ushort headerOffset = BinaryPrimitives.ReadUInt16LittleEndian(catalog.Slice(headerTableOffset, 2));
        ushort roomOffset = BinaryPrimitives.ReadUInt16LittleEndian(catalog.Slice(roomTableOffset, 2));
        if (headerOffset + 0x0c > catalog.Length)
            throw new NotSupportedException("C2 special-room header is outside the recovered 10a0 catalog.");
        byte[] header = catalog.Slice(headerOffset, 0x0c).ToArray();
        int roomLength = header[0] * header[1];
        if (roomOffset + roomLength > catalog.Length)
            throw new NotSupportedException("C2 special-room map is outside the recovered 10a0 catalog.");
        return new(template, header, catalog.Slice(roomOffset, roomLength).ToArray());
    }
}
