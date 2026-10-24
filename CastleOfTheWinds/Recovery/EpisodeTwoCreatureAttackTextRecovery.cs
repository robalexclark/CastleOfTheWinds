using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoCreatureAttackTextRecovery
{
    public static string Read(NeImage image, byte species, byte kind, int hits, int repeats)
    {
        int type = kind >> 1;
        ushort verb = type switch { 20 => 0x221, 21 => 0x222, _ => throw new NotSupportedException("C2 attack verb is not recovered.") };
        ushort templateId = repeats == 1 ? hits == 0 ? (ushort)0x1b : (ushort)0x1a
            : hits == 0 ? (ushort)0xd5 : (ushort)0xd3;
        byte[] code = image.Data(image.Segments[15]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        string template = OriginalTextRecovery.Read(image, templateId);
        string name = OriginalTextRecovery.Read(image, nameId);
        string determiner = nameId is 0x367 or 0x368 ? ""
            : OriginalTextRecovery.Read(image, template.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
        string text = template.Replace("%t%i", determiner + name, StringComparison.Ordinal);
        int verbPosition = text.IndexOf("%i", StringComparison.Ordinal);
        if (verbPosition >= 0)
            text = text[..verbPosition] + OriginalTextRecovery.Read(image, verb) + text[(verbPosition + 2)..];
        int countPosition = text.IndexOf("%d", StringComparison.Ordinal);
        if (countPosition >= 0)
            text = text[..countPosition] + repeats.ToString(System.Globalization.CultureInfo.InvariantCulture) + text[(countPosition + 2)..];
        text = text.Replace("%d", hits.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("%z", hits == 1 ? "" : "s", StringComparison.Ordinal);
        if (text.Contains('%')) throw new NotSupportedException("C2 Manticore attack text has an unrecovered format token.");
        return text;
    }
}
