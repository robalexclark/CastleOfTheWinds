using System.Globalization;

namespace CastleOfTheWinds.Recovery;

public static class EntityAttackTextRecovery
{
    // Native1048:0f08/1120 ordinary fixed-area attacks, followed by1060:4d72 formatting.
    public static string Read(NeImage image, byte species, byte kind, int hits, int repeats)
    {
        ushort verb = (kind >> 1) switch { 0 => 0x216, 21 => 0x222, _ => throw new NotSupportedException("This creature attack needs additional message recovery.") };
        ushort template = repeats == 1 ? (hits == 0 ? (ushort)0x1b : (ushort)0x1a) : hits == 0 ? (ushort)0xd5 : (ushort)0xd3;
        string text = PlayerAttackTextRecovery.Read(image, template, species, allowRemainingTokens: true);
        text = text.Replace("%i", OriginalTextRecovery.Read(image, verb), StringComparison.Ordinal);
        int first = text.IndexOf("%d", StringComparison.Ordinal);
        if (first >= 0) text = text[..first] + repeats.ToString(CultureInfo.InvariantCulture) + text[(first + 2)..];
        text = text.Replace("%d", hits.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal).Replace("%z", hits == 1 ? "" : "s", StringComparison.Ordinal);
        if (text.Contains('%')) throw new NotSupportedException("Creature narrative uses an unrecovered format token.");
        return text;
    }
}
