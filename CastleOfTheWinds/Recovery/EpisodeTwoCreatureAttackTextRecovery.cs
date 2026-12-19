using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoCreatureAttackTextRecovery
{
    public static string ReadWizardSpell(NeImage image, byte species, ushort message)
    {
        byte[] code = image.Data(image.Segments[15]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x0c32 + species * 2)) & 0x3fff);
        return $"The {OriginalTextRecovery.Read(image, nameId)} casts {OriginalTextRecovery.Read(image, message)}!";
    }

    public static string Read(NeImage image, byte species, byte kind, int hits, int repeats)
    {
        int type = kind >> 1;
        if (type == 32)
        {
            if (species is not (109 or 112 or 115) || hits != 1 || repeats != 1)
                throw new NotSupportedException("C2 elemental buffet text is recovered only for its captured single-hit attack.");
            string element = species switch { 109 => "Air", 112 => "Water", _ => "Dust" };
            return $"The {element} Elemental buffets you!";
        }
        if (type == 33)
        {
            if (species != 66 || hits != 1 || repeats != 1)
                throw new NotSupportedException("C2 paralysis attack text is recovered only for the captured single-hit Glob attack.");
            return "The Gelatinous Glob paralyzes you!";
        }
        if (type is 9 or 14 or 35)
        {
            if ((type, species) is not ((9 or 14, 80 or 81 or 82) or (9, 74 or 77 or 78 or 79) or (35, 76)) ||
                repeats != 1 || hits is < 0 or > 1)
                throw new NotSupportedException("C2 touch text requires one supported creature attack."); // recovery-guard: e2-actor-scheduler
            byte[] wightCode = image.Data(image.Segments[15]);
            ushort wightNameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(wightCode.AsSpan(0xc32 + species * 2)) & 0x3fff);
            ushort wightTemplateId = hits == 0 ? (ushort)0x1b : (ushort)0x1a;
            string wightTemplate = OriginalTextRecovery.Read(image, wightTemplateId);
            string wightName = OriginalTextRecovery.Read(image, wightNameId);
            string wightDeterminer = wightNameId is 0x367 or 0x368 ? ""
                : OriginalTextRecovery.Read(image, wightTemplate.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
            string wightText = wightTemplate.Replace("%t%i", wightDeterminer + wightName, StringComparison.Ordinal);
            int wightVerbPosition = wightText.IndexOf("%i", StringComparison.Ordinal);
            if (wightVerbPosition >= 0)
                wightText = wightText[..wightVerbPosition] + OriginalTextRecovery.Read(image, 0x392) + wightText[(wightVerbPosition + 2)..];
            if (wightText.Contains('%')) throw new NotSupportedException("C2 touch text has an unrecovered format token."); // recovery-guard: e2-actor-scheduler
            return wightText;
        }
        if (type == 0)
        {
            if (repeats == 1)
            {
                string attackText = FormatActorText(image, species, 0x1a);
                int verbIndex = attackText.IndexOf("%i", StringComparison.Ordinal);
                if (verbIndex < 0) throw new InvalidDataException("C2 ordinary attack text template lost its verb token.");
                return attackText[..verbIndex] + OriginalTextRecovery.Read(image, 0x216) + attackText[(verbIndex + 2)..];
            }
            string repeated = FormatActorText(image, species, (ushort)(hits == 0 ? 0xd5 : 0xd3))
                .Replace("%i", OriginalTextRecovery.Read(image, 0x216), StringComparison.Ordinal);
            int repeatedCountPosition = repeated.IndexOf("%d", StringComparison.Ordinal);
            if (repeatedCountPosition >= 0)
                repeated = repeated[..repeatedCountPosition] + repeats.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                    repeated[(repeatedCountPosition + 2)..];
            repeated = repeated.Replace("%d", hits.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("%z", hits == 1 ? "" : "s", StringComparison.Ordinal);
            if (repeated.Contains('%')) throw new NotSupportedException("C2 repeated ordinary-attack text has an unrecovered format token.");
            return repeated;
        }
        if (type == 28)
        {
            if (hits != 1 || repeats != 1)
                throw new NotSupportedException("C2 type-28 attack text is recovered only for its single-hit narrative.");
            byte[] dragonCode = image.Data(image.Segments[15]);
            ushort dragonNameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(dragonCode.AsSpan(0xc32 + species * 2)) & 0x3fff);
            string dragonTemplate = OriginalTextRecovery.Read(image, 0xd4);
            string dragonName = OriginalTextRecovery.Read(image, dragonNameId);
            string dragonDeterminer = dragonNameId is 0x367 or 0x368 ? ""
                : OriginalTextRecovery.Read(image, dragonTemplate.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
            return $"{dragonDeterminer}{dragonName} {OriginalTextRecovery.Read(image, 0x266)} you!";
        }
        bool giantBoulder = species is 21 or 23 or 24 or 132 or 133 or 135 && type == 29 && hits == 1 && repeats == 1;
        bool iceball = species == 22 && type == 30 && repeats == 1;
        bool arrow = type == 34;
        if (arrow && (species != 2 || kind != 0x45 || hits is < 0 or > 1 || repeats != 1))
            throw new NotSupportedException("C2 Bandit arrow text is recovered only for its captured single-attack outcomes.");
        ushort verb = type switch
        {
            1 => 0x217,
            2 => 0x218,
            3 when species == 65 => 0x231,
            4 when species == 131 => 0x219,
            36 when species == 131 => 0x417,
            5 or 6 or 7 => 0x21a,
            20 => 0x221,
            21 => 0x222,
            22 => 0x223,
            29 when giantBoulder => 0x284,
            30 when iceball => 0x285,
            31 => 0x2af,
            34 => 0x3c4,
            _ => throw new NotSupportedException("C2 attack verb is not recovered.") // recovery-guard: e2-actor-scheduler
        };
        ushort templateId = giantBoulder || iceball || arrow && repeats == 1 ? (ushort)0xd4 : repeats == 1 ? hits == 0 ? (ushort)0x1b : (ushort)0x1a
            : hits == 0 ? (ushort)0xd5 : (ushort)0xd3;
        byte[] code = image.Data(image.Segments[15]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        string template = OriginalTextRecovery.Read(image, templateId);
        string name = OriginalTextRecovery.Read(image, nameId);
        string determiner = nameId is 0x31f or 0x367 or 0x368 or 0x369 ? ""
            : OriginalTextRecovery.Read(image, template.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
        string text = template.Replace("%t%i", determiner + name, StringComparison.Ordinal);
        int verbPosition = text.IndexOf("%i", StringComparison.Ordinal);
        if (verbPosition >= 0)
            text = text[..verbPosition] + OriginalTextRecovery.Read(image, verb) + text[(verbPosition + 2)..];
        if (iceball || arrow && repeats == 1)
        {
            int outcomePosition = text.IndexOf("%i", StringComparison.Ordinal);
            if (outcomePosition >= 0)
                text = text[..outcomePosition] + OriginalTextRecovery.Read(image, hits == 0 ? (ushort)0x3c6 : (ushort)0x216) + text[(outcomePosition + 2)..];
        }
        if (giantBoulder)
        {
            int outcomePosition = text.IndexOf("%i", StringComparison.Ordinal);
            if (outcomePosition >= 0)
                text = text[..outcomePosition] + OriginalTextRecovery.Read(image, 0x216) + text[(outcomePosition + 2)..];
        }
        int countPosition = text.IndexOf("%d", StringComparison.Ordinal);
        if (countPosition >= 0)
            text = text[..countPosition] + repeats.ToString(System.Globalization.CultureInfo.InvariantCulture) + text[(countPosition + 2)..];
        text = text.Replace("%d", hits.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("%z", hits == 1 ? "" : "s", StringComparison.Ordinal);
        if (text.Contains('%')) throw new NotSupportedException("C2 Manticore attack text has an unrecovered format token.");
        return text;
    }

    public static string ReadBreath(NeImage image, byte species, byte kind)
    {
        int type = kind >> 1;
        if (type is < 23 or > 27) throw new NotSupportedException("C2 breath narrative is outside the recovered type set.");
        byte[] code = image.Data(image.Segments[15]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        string template = OriginalTextRecovery.Read(image, 0x2d);
        string name = OriginalTextRecovery.Read(image, nameId);
        string actor = nameId is 0x367 or 0x368 || template.StartsWith("The ", StringComparison.Ordinal) ? name
            : OriginalTextRecovery.Read(image, template.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377) + name;
        int nameToken = template.IndexOf("%i", StringComparison.Ordinal);
        int breathToken = nameToken < 0 ? -1 : template.IndexOf("%i", nameToken + 2, StringComparison.Ordinal);
        if (nameToken < 0 || breathToken < 0) throw new InvalidDataException("Native C2 breath narrative template changed.");
        template = template[..breathToken] + OriginalTextRecovery.Read(image, (ushort)(type + 0x15b)) + template[(breathToken + 2)..];
        return template[..nameToken] + actor + template[(nameToken + 2)..];
    }

    public static string ReadMiss(NeImage image, byte species) => FormatActorText(image, species, 0x1b);

    static string FormatActorText(NeImage image, byte species, ushort templateId)
    {
        byte[] code = image.Data(image.Segments[15]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        string template = OriginalTextRecovery.Read(image, templateId);
        string name = OriginalTextRecovery.Read(image, nameId);
        string determiner = nameId is 0x31f or 0x367 or 0x368 or 0x369 ? ""
            : OriginalTextRecovery.Read(image, template.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
        string text = template.Replace("%t%i", determiner + name, StringComparison.Ordinal);
        if (templateId is not (0x1a or 0xd3 or 0xd5) && text.Contains('%'))
            throw new NotSupportedException("C2 creature attack text has an unrecovered format token.");
        return text;
    }
}
