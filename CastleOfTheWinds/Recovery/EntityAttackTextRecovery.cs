using System.Globalization;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityAttackTextRecovery
{
    // Native1048:0f08 jump table at CS:0f40 keyed by descriptor[1]>>1: verb message, the extra message that
    //1048:0298 prints after the narrative, and the0xd4 "and hits/and misses" template of indices29/30/34.
    readonly record struct AttackMessage(ushort Verb, ushort Extra, ushort Template);
    static readonly AttackMessage[] Entries =
    [
        new(0x216, 0, 0),        //  0 hits
        new(0x217, 0, 0),        //  1 burns
        new(0x218, 0, 0),        //  2 freezes
        new(0x231, 0x224, 0),    //  3 hit + "You are covered with acid!"
        new(0x219, 0, 0),        //  4 calls lightning down on
        new(0x21a, 0, 0),        //  5..7 poisons
        new(0x21a, 0, 0),
        new(0x21a, 0, 0),
        new(0x231, 0x2a5, 0),    //  8 hit + "You feel your life drain away!"
        new(0x392, 0, 0),        //  9 touches
        new(0, 0, 0),            // 10..12 no message
        new(0, 0, 0),
        new(0, 0, 0),
        new(0x231, 0x21b, 0),    // 13 hit + effect sentence
        new(0x392, 0, 0),        // 14 touches
        new(0x231, 0x21c, 0),    // 15..18 hit + effect sentence
        new(0x231, 0x21d, 0),
        new(0x231, 0x21e, 0),
        new(0x231, 0x21f, 0),
        new(0, 0x220, 0),        // 19 effect sentence only
        new(0x221, 0, 0),        // 20 claws
        new(0x222, 0, 0),        // 21 bites
        new(0x223, 0, 0),        // 22 tramples
        new(0, 0, 0),            // 23..27 own message at index+0x15b, breath weapon
        new(0, 0, 0),
        new(0, 0, 0),
        new(0, 0, 0),
        new(0, 0, 0),
        new(0x266, 0, 0),        // 28 lashes
        new(0x284, 0, 0xd4),     // 29 throws a boulder at
        new(0x285, 0, 0xd4),     // 30 throws an iceball at
        new(0x2af, 0, 0),        // 31 tailspikes hit
        new(0x2b0, 0, 0),        // 32 buffets
        new(0x2b2, 0x2b1, 0),    // 33 paralyzes + "You can't move!"
        new(0x3c4, 0, 0xd4),     // 34 fires an arrow at
        new(0x392, 0, 0),        // 35 touches
    ];
    // The narrative is reproduced for every index whose1048:0f08 verb text is transcribed, including the optional
    //1090:0298 extra message (DI) that1048:0f08 prints after the narrative whenever it is non-zero. The
    // own-breath group23..27 uses its separate native template and text table entries.
    public static bool IsNarrated(byte kind)
    {
        int index = kind >> 1;
        if (index == Entries.Length) return true;
        // Native indices10..12 are silent on hits but keep the generic miss;19 emits only its extra sentence.
        return index < Entries.Length && (Entries[index].Verb != 0 || Entries[index].Extra != 0 || index is 10 or 11 or 12 or (>= 23 and <= 27));
    }
    // Native1048:0f08: the extra message is printed after the narrative, also when the entry has no verb.
    // A lone miss goes through1048:1120 instead, which never prints the extra message.
    public static string? ReadExtra(NeImage image, byte kind)
    {
        int index = kind >> 1;
        if (index == Entries.Length) return null;
        if (index >= Entries.Length) throw new NotSupportedException("This creature attack needs additional message recovery.");
        ushort extra = Entries[index].Extra;
        return extra == 0 ? null : OriginalTextRecovery.Read(image, extra);
    }
    // Native1048:0f08 with the caller's summary choice: one narrative per attack action, followed by the caller's
    // resistance sentence. Repeats of one keep1048:1120 for a lone miss. The per-round style calls this once per
    // hit with (1, 1) and once per miss with (0, 1).
    public static string Read(NeImage image, byte species, byte kind, int hits, int repeats)
    {
        int index = kind >> 1;
        if (index == Entries.Length) return string.Empty;
        if (index is >= 23 and <= 27 && (hits > 0 || repeats > 1))
        {
            string breathText = OriginalTextRecovery.Read(image, 0x2d);
            int name = breathText.IndexOf("%i", StringComparison.Ordinal), breath = breathText.IndexOf("%i", name + 2, StringComparison.Ordinal);
            if (name < 0 || breath < 0) throw new InvalidDataException("Native breath narrative template changed.");
            breathText = breathText[..breath] + OriginalTextRecovery.Read(image, (ushort)(index + 0x15b)) + breathText[(breath + 2)..];
            return breathText[..name] + EntityDataRecovery.ReadName(image, species) + breathText[(name + 2)..];
        }
        if (!IsNarrated(kind)) throw new NotSupportedException("This creature attack needs additional message recovery.");
        AttackMessage entry = Entries[index];
        // The caller appends an extra-only native sentence separately.
        if (entry.Verb == 0 && hits != 0) return string.Empty;
        ushort verb = entry.Verb;
        ushort template;
        ushort outcome = 0;
        if (repeats == 1 && hits == 0)
        {
            template = entry.Template != 0 ? entry.Template : (ushort)0x1b;
            // 1048:1120 substitutes a verb only for the explicit "throws/fires" templates; its plain miss text
            // names the creature and nothing else.
            if (entry.Template != 0) outcome = 0x3c6; else verb = 0;
        }
        else if (repeats == 1)
        {
            template = entry.Template != 0 ? entry.Template : (ushort)0x1a;
            if (entry.Template != 0) outcome = 0x216;
        }
        else template = hits == 0 ? (ushort)0xd5 : (ushort)0xd3;
        string text = PlayerAttackTextRecovery.Read(image, template, species, allowRemainingTokens: true);
        text = SubstituteFirst(image, text, verb);
        if (outcome != 0) text = SubstituteFirst(image, text, outcome);
        int first = text.IndexOf("%d", StringComparison.Ordinal);
        if (first >= 0) text = text[..first] + repeats.ToString(CultureInfo.InvariantCulture) + text[(first + 2)..];
        text = text.Replace("%d", hits.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal).Replace("%z", hits == 1 ? "" : "s", StringComparison.Ordinal);
        if (text.Contains('%')) throw new NotSupportedException("Creature narrative uses an unrecovered format token.");
        return text;
    }
    // A template that carries no token for a recovered verb simply leaves it unused, exactly as the native
    // formatter does; a template that still needs a token after this pass is caught by the '%' check in Read.
    static string SubstituteFirst(NeImage image, string text, ushort verb)
    {
        if (verb == 0) return text;
        int at = text.IndexOf("%i", StringComparison.Ordinal);
        if (at < 0) return text;
        return text[..at] + OriginalTextRecovery.Read(image, verb) + text[(at + 2)..];
    }
}
