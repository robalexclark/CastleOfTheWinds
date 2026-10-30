using System.Buffers.Binary;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class EquipmentNameRecovery
{
    public static bool IsSupported(NeImage image, ReadOnlySpan<byte> item) =>
        (image.Sha256 is "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0" or
            "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e") &&
        item.Length >= 10 && (item[9] & 128) == 0 && (item[0] switch
        {
            6 => item[1] < 18,
            7 => item[1] < 11,
            8 => item[1] < 14,
            9 => item[1] < 9,
            10 => item[1] < 3,
            11 => item[1] < 7,
            _ => false
        });

    // Episode I 1078:0808, ordinary equipment with base-name mode 1 (custom names are bypassed).
    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item)
    {
        if (!IsSupported(image, item)) throw new ArgumentException("Expected ordinary equipment.", nameof(item));
        var (table, stride, count) = item[0] switch
        {
            6 => (0x454, 13, 18), 7 => (0x6f6, 12, 11), 8 => (0x5e8, 14, 14),
            9 => (0x56a, 14, 9), 10 => (0x6ac, 6, 3), 11 => (0x7de, 6, 7),
            _ => throw new NotSupportedException("Only equipment kinds 6 through 11 are recovered here.")
        };
        if (item[1] >= count) throw new ArgumentOutOfRangeException(nameof(item));
        if ((item[9] & 1) == 0 && item[0] is 10 or 11) return OriginalTextRecovery.Read(image, item[0] == 10 ? (ushort)0x14b : (ushort)0x146);
        int definitionsSegment = image.Sha256 == "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0" ? 15 : 12;
        var definitions = image.Data(image.Segments[definitionsSegment]); int entry = table + item[1] * stride;
        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(offset));
        var result = new StringBuilder();
        int quality = (item[9] & 6) >> 1;
        ushort prefix = (ushort)((item[9] & 1) == 0 ? 0 : quality switch { 1 => 0x30b, 2 => 0x311, 3 => 0x31a, _ => item[1] == 0 ? 0 : 0x313 });
        if (prefix != 0) result.Append(OriginalTextRecovery.Read(image, prefix));
        ushort template = Word(entry);
        if (template == 0) result.Append(OriginalTextRecovery.Read(image, Word(entry + 2)));
        else
        {
            string[] parts = OriginalTextRecovery.Read(image, template).Split("%i", StringSplitOptions.None);
            if (parts.Length > 3) throw new NotSupportedException("Equipment template exceeds the recovered two-text-argument form.");
            for (int i = 0; i < parts.Length; i++)
            {
                result.Append(parts[i]);
                if (i + 1 < parts.Length) result.Append(OriginalTextRecovery.Read(image, Word(entry + 2 + i * 2)));
            }
        }
        return result.ToString();
    }
}
