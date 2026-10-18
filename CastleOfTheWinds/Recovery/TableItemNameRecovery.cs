using System.Buffers.Binary;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class TableItemNameRecovery
{
    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Table item names are recovered only for the supplied episode-one executable.");
        if (item.Length < 12 || item[0] is not (5 or >= 12 and <= 16)) throw new ArgumentException("Expected a table-named item record.", nameof(item));
        byte kind = item[0], subtype = item[1], flags = item[9];
        if ((flags & 1) == 0) throw new NotSupportedException($"Unknown item naming is not recovered for kind {kind}.");
        int count = kind switch { 5 => 11, 12 => 18, 13 => 7, 14 => 10, 15 => 6, 16 => 14, _ => 0 };
        if (subtype >= count) throw new ArgumentOutOfRangeException(nameof(item), $"Subtype {subtype} is not present for item kind {kind}.");

        byte[] code = image.Data(image.Segments[15]);
        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(offset, 2));
        ushort template, name;
        switch (kind)
        {
            case 5:
                int entry = 0x53e + subtype * 4;
                template = Word(entry + 2); name = Word(entry);
                break;
            case 12:
                entry = 0x7be + subtype * 4;
                template = Word(entry); name = Word(entry + 2);
                if (template == 0)
                {
                    template = Word(0x2ae + (item[11] & 7) * 2);
                    if (template == 0) throw new NotSupportedException("Kind 12 name fallback selector 6 is not recovered.");
                }
                break;
            case 13:
                template = 0x13; name = Word(0x244 + subtype * 2);
                break;
            case 14:
                entry = 0x21c + subtype * 4;
                template = Word(entry); name = Word(entry + 2);
                break;
            case 15:
                template = 0x36; name = Word(0x2a2 + subtype * 2);
                break;
            default:
                entry = 0x6be + subtype * 4;
                template = Word(entry); name = Word(entry + 2);
                break;
        }

        string value = template == 0 ? OriginalTextRecovery.Read(image, name) : Format(image, template, name);
        ushort prefix = ((flags >> 1) & 3) switch
        {
            1 => 0x30b,
            2 => 0x311,
            3 => 0x31a,
            _ => kind == 14 && subtype != 0 ? (ushort)0x313 : (ushort)0
        };
        return (prefix == 0 ? "" : OriginalTextRecovery.Read(image, prefix)) + value;
    }

    static string Format(NeImage image, ushort templateId, ushort nameId)
    {
        string template = OriginalTextRecovery.Read(image, templateId);
        string[] parts = template.Split("%i", StringSplitOptions.None);
        if (parts.Length > 6 || string.Join("", parts).Contains('%'))
            throw new NotSupportedException($"Item-name template {templateId} uses an unrecovered format.");
        var value = new StringBuilder();
        for (int i = 0; i < parts.Length; i++)
        {
            value.Append(parts[i]);
            if (i + 1 < parts.Length) value.Append(OriginalTextRecovery.Read(image, i == 0 ? nameId : (ushort)0));
        }
        return value.ToString();
    }
}
