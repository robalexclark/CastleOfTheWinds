using System.Buffers.Binary;
using System.Globalization;

namespace CastleOfTheWinds.Recovery;

public static class QuantityNameRecovery
{
    // Episode I 1078:0808 currency case and shared identification/quality prefix.
    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item, ushort mode = 1)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Quantity names are recovered only for the supplied episode-one executable.");
        if (item.Length < 22 || item[0] != 18)
            throw new ArgumentException("Expected an original currency quantity record.", nameof(item));
        if (item[1] is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(item));
        var definitions = image.Data(image.Segments[15]);
        int entry = 0x796 + item[1] * 4;
        ushort templateId = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(entry));
        ushort nameId = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(entry + 2));
        string template = OriginalTextRecovery.Read(image, templateId);
        if (template != "%ld piece%z of %i") throw new InvalidDataException("Unsupported original quantity-name template.");
        uint quantity = BinaryPrimitives.ReadUInt32LittleEndian(item[18..]);
        ushort prefix = (item[9] & 1) != 0 && (mode != 0 || BinaryPrimitives.ReadUInt16LittleEndian(item[6..]) == 0)
            ? (ushort)((item[9] & 6) switch { 2 => 0x30b, 4 => 0x311, 6 => 0x31a, _ => 0 }) : (ushort)0;
        return (prefix == 0 ? "" : OriginalTextRecovery.Read(image, prefix)) + template.Replace("%ld", unchecked((int)quantity).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("%z", quantity == 1 ? "" : "s", StringComparison.Ordinal)
            .Replace("%i", OriginalTextRecovery.Read(image, nameId), StringComparison.Ordinal);
    }
}
