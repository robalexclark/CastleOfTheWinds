using System.Buffers.Binary;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class TableItemNameRecovery
{
    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Table item names are recovered only for the supplied episode-one executable.");
        if (item.Length < 1 || item[0] is not (1 or 2 or 3 or 4 or 5 or >= 12 and <= 16)) throw new ArgumentException("Expected a table-named item record.", nameof(item));
        byte kind = item[0];
        if (item.Length < (kind is 1 or 2 ? 22 : kind is 3 or 4 ? 16 : 12)) throw new ArgumentException("Expected a table-named item record.", nameof(item));
        byte subtype = item[1], flags = item[9];
        bool identified = (flags & 1) != 0;
        if (!identified && (kind == 1 || kind == 2 && subtype != 1))
        {
            int knowledge = (kind == 1 ? 0x3d6c : 0x3d7c) + (subtype >> 3);
            if (data.Length <= knowledge) throw new ArgumentException("Expected the original item-knowledge tables.", nameof(data));
            identified = (data[knowledge] & (1 << (subtype & 7))) != 0;
        }
        if (kind is 1 or 2 && !identified)
        {
            if (kind == 1) return FormatParts(image, 0x33, [0x1b0, 0x150]);
            if (subtype != 1) return FormatParts(image, 0x33, [0x1b0, 0x149]);
            ushort spell = BinaryPrimitives.ReadUInt16LittleEndian(item[16..]);
            if (spell >= 36 || data.Length < 0x63a + 36 * 12) throw new ArgumentException("Expected the complete original spell table.", nameof(data));
            if (data[0x63e + spell * 12] == 0xff) return OriginalTextRecovery.Read(image, 0x208);
            return FormatParts(image, 0x3e, [BinaryPrimitives.ReadUInt16LittleEndian(data[(0x63a + spell * 12)..])]);
        }
        if (kind is 3 or 4 && !identified)
        {
            int knowledge = (kind == 3 ? 0x4100 : 0x3d81) + (subtype >> 3);
            if (data.Length <= knowledge) throw new ArgumentException("Expected the original item-knowledge tables.", nameof(data));
            identified = (data[knowledge] & (1 << (subtype & 7))) != 0;
            if (!identified) return OriginalTextRecovery.Read(image, kind == 3 ? (ushort)0x141 : (ushort)0x14d);
        }
        int count = kind switch { 1 => 43, 2 => 39, 3 => 20, 4 => 17, 5 => 11, 12 => 18, 13 => 7, 14 => 10, 15 => 6, 16 => 14, _ => 0 };
        if (subtype >= count) throw new ArgumentOutOfRangeException(nameof(item), $"Subtype {subtype} is not present for item kind {kind}.");
        if (!identified)
        {
            if (kind == 4) return OriginalTextRecovery.Read(image, 0x14d);
            if (kind == 5) return FormatParts(image, 0x33, [0x24c, 0x14c]);
            if (kind == 12) return FormatParts(image, 0x33, [0x1b0, 0x144]);
            if (kind == 13) return FormatParts(image, 0x33, [0x1b0, 0x145]);
            if (kind == 14) return OriginalTextRecovery.Read(image, 0x147);
        }

        byte[] code = image.Data(image.Segments[15]);
        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(offset, 2));
        ushort template, name, number = 0;
        switch (kind)
        {
            case 1:
                int potionEntry = 0x2b6 + subtype * 6;
                template = Word(potionEntry); name = Word(potionEntry + 2);
                string potion = FormatParts(image, template, [name, Word(potionEntry + 4)]);
                return Prefix(image, kind, subtype, flags) + potion;
            case 2:
                if (subtype == 1)
                {
                    ushort spell = BinaryPrimitives.ReadUInt16LittleEndian(item[16..]);
                    if (spell >= 36 || data.Length < 0x63a + 36 * 12) throw new ArgumentException("Expected the complete original spell table.", nameof(data));
                    name = BinaryPrimitives.ReadUInt16LittleEndian(data[(0x63a + spell * 12)..]); template = 0x3e;
                }
                else
                {
                    int scrollEntry = 0x3b8 + subtype * 4;
                    template = Word(scrollEntry); name = Word(scrollEntry + 2);
                }
                return Prefix(image, kind, subtype, flags) + FormatParts(image, template, [name]);
            case 3:
                int wandEntry = 0x252 + subtype * 4;
                template = Word(wandEntry); name = Word(wandEntry + 2);
                number = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) >> 2);
                break;
            case 4:
                int quantityEntry = 0x77a + subtype * 4;
                template = Word(quantityEntry); name = Word(quantityEntry + 2);
                number = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) >> 2);
                break;
            case 5:
                int entry = 0x53e + subtype * 4;
                template = Word(entry + 2); name = Word(entry);
                break;
            case 12:
                entry = 0x7be + subtype * 4;
                template = Word(entry); name = Word(entry + 2);
                if (template == 0) template = Word(0x2ae + (item[11] & 7) * 2);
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

        string value = template == 0
            ? kind == 12 ? ReadDataString(data, name) : OriginalTextRecovery.Read(image, name)
            : kind switch
            {
                3 => FormatKind3(image, template, name, number, (flags & 1) != 0),
                4 => FormatKind4(image, template, name, number),
                _ => Format(image, template, name)
            };
        if (kind is 3 or 4 && (flags & 1) == 0) value = ItemNameRecovery.WithoutChargeDigits(value);
        return Prefix(image, kind, subtype, flags) + value;
    }

    static string ReadDataString(ReadOnlySpan<byte> data, ushort offset)
    {
        if (offset >= data.Length) throw new ArgumentException("Expected the original DS string table.", nameof(data));
        int length = data[offset..].IndexOf((byte)0);
        if (length < 0) throw new InvalidDataException("Original DS string is not terminated.");
        return Encoding.Latin1.GetString(data.Slice(offset, length));
    }

    static string Prefix(NeImage image, byte kind, byte subtype, byte flags)
    {
        if ((flags & 1) == 0) return "";
        ushort prefix = ((flags >> 1) & 3) switch
        {
            1 => kind is 1 or 2 or 3 or 4 ? (ushort)0 : (ushort)0x30b,
            2 => 0x311,
            3 => 0x31a,
            _ => kind == 14 && subtype != 0 ? (ushort)0x313 : (ushort)0
        };
        return prefix == 0 ? "" : OriginalTextRecovery.Read(image, prefix);
    }

    static string FormatParts(NeImage image, ushort templateId, ReadOnlySpan<ushort> names)
    {
        string template = OriginalTextRecovery.Read(image, templateId);
        string[] parts = template.Split("%i", StringSplitOptions.None);
        if (parts.Length > names.Length + 1 || string.Join("", parts).Contains('%'))
            throw new NotSupportedException($"Item-name template {templateId} uses an unrecovered format.");
        var value = new StringBuilder();
        for (int i = 0; i < parts.Length; i++)
        {
            value.Append(parts[i]);
            if (i < names.Length && i + 1 < parts.Length) value.Append(OriginalTextRecovery.Read(image, names[i]));
        }
        return value.ToString();
    }

    static string FormatKind3(NeImage image, ushort templateId, ushort nameId, ushort number, bool showCharges)
    {
        if (OriginalTextRecovery.Read(image, templateId) != "Wand of %i %d charge%z")
            throw new NotSupportedException($"Item-name template {templateId} uses an unrecovered kind 3 format.");
        string name = OriginalTextRecovery.Read(image, nameId);
        return showCharges ? $"Wand of {name} {number} charge{(number == 1 ? "" : "s")}" : $"Wand of {name} ";
    }

    static string FormatKind4(NeImage image, ushort templateId, ushort nameId, ushort number)
    {
        string template = OriginalTextRecovery.Read(image, templateId);
        return template switch
        {
            "Staff of %i %d charge%z" => $"Staff of {OriginalTextRecovery.Read(image, nameId)} {number} charge{(number == 1 ? "" : "s")}",
            "%ld piece%z of %i" => QuantityTemplate(image, nameId, number, " piece%z of %i"),
            "%ld g.p. worth of %i" => QuantityTemplate(image, nameId, number, " g.p. worth of %i"),
            _ => throw new NotSupportedException($"Item-name template {templateId} uses an unrecovered kind 4 format.")
        };
    }

    static string QuantityTemplate(NeImage image, ushort nameId, ushort number, string suffix)
    {
        // Native 1078:0808 passes nameId before number; %ld consumes both words in that order.
        uint value = nameId | ((uint)number << 16);
        string plural = value == 1 ? "" : "s";
        return value.ToString(System.Globalization.CultureInfo.InvariantCulture) + suffix.Replace("%z", plural, StringComparison.Ordinal)
            .Replace("%i", OriginalTextRecovery.Read(image, 0), StringComparison.Ordinal);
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
