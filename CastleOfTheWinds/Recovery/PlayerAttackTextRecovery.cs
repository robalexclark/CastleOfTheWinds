using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public static class PlayerAttackTextRecovery
{
    // Native340a/3148 use one mode0 creature-name argument; all table templates use only %t%i.
    public static string Read(NeImage image, ushort message, byte species, bool allowRemainingTokens = false)
    {
        if (!EntityDataRecovery.ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        byte[] code = image.Data(image.Segments[18]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x70a + species * 2)) & 0x3fff);
        string template = OriginalTextRecovery.Read(image, message), name = OriginalTextRecovery.Read(image, nameId);
        string determiner = nameId is 0x367 or 0x368 ? "" : OriginalTextRecovery.Read(image, template.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
        string text = template.Replace("%t%i", determiner + name, StringComparison.Ordinal);
        if (!allowRemainingTokens && text.Contains('%')) throw new NotSupportedException("Player narrative uses an unrecovered format token.");
        return text;
    }
}
