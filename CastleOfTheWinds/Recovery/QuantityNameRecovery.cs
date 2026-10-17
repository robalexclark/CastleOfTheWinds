using System.Buffers.Binary;
using System.Globalization;

namespace CastleOfTheWinds.Recovery;

public static class QuantityNameRecovery
{
    // Episode I 1078:0808, known currency quantity records in base-name mode 1.
    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Quantity names are recovered only for the supplied episode-one executable.");
        if (item.Length < 22 || item[0] != 18 || (item[9] & 1) == 0 || (item[9] & 128) != 0)
            throw new ArgumentException("Expected a known ordinary quantity record.", nameof(item));
        if (item[1] is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(item));
        var definitions = image.Data(image.Segments[15]);
        int entry = 0x796 + item[1] * 4;
        ushort templateId = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(entry));
        ushort nameId = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(entry + 2));
        string template = OriginalTextRecovery.Read(image, templateId);
        if (template != "%ld piece%z of %i") throw new InvalidDataException("Unsupported original quantity-name template.");
        uint quantity = BinaryPrimitives.ReadUInt32LittleEndian(item[18..]);
        return template.Replace("%ld", unchecked((int)quantity).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("%z", quantity == 1 ? "" : "s", StringComparison.Ordinal)
            .Replace("%i", OriginalTextRecovery.Read(image, nameId), StringComparison.Ordinal);
    }
}
