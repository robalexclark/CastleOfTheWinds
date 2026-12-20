using System.Buffers.Binary;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoPlayerAttackTextRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static string ReadCarrionCreeperHit(NeImage image, ushort message)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 player attack text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + 95 * 2)) & 0x3fff);
        if (name != 503) throw new NotSupportedException("The C2 Carrion Creeper name argument differs from the captured native formatter call.");
        return message switch
        {
            0x77 => "You hit the Carrion Creeper in the head!",
            _ => throw new NotSupportedException($"C2 Carrion Creeper hit narrative {message} has no recovered wording."),
        };
    }

    public static string ReadHugeOgreHit(NeImage image, ushort message)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 player attack text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + 19 * 2)) & 0x3fff);
        if (name != 504) throw new NotSupportedException("The C2 Huge Ogre name argument differs from the captured native formatter call.");
        return message switch
        {
            0x1e => "You hit the Huge Ogre!",
            0x75 => "You hit the Huge Ogre in the leg!",
            0x76 => "You hit the Huge Ogre in the arm!",
            0x77 => "You hit the Huge Ogre in the head!",
            0x78 => "You hit the Huge Ogre in the chest!",
            0x7b => "You deal the Huge Ogre a solid blow!",
            0x7d => "You barely hit the Huge Ogre.",
            0xa7 => "The Huge Ogre flinches as you score a hit.",
            0xb8 => "You merely bruise the Huge Ogre as it dodges to one side.",
            0xcd => "You smite the Huge Ogre, driving it back a step.",
            0xce => "You strike a ringing blow against the Huge Ogre, which stumbles under your assault.",
            _ => throw new NotSupportedException($"C2 Huge Ogre hit narrative {message} has no recovered wording."),
        };
    }

    public static string ReadMagicArrowHit(NeImage image, byte species)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 Magic Arrow text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        if (species == 19 && name == 504) return "The Magic Arrow hit the Huge Ogre!";
        if (species == 13 && name == 959) return "The Magic Arrow hit the Rat-Man!";
        throw new NotSupportedException("C2 Magic Arrow hit text is recovered only for captured Huge Ogre and Rat-Man names.");
    }

    public static string ReadColdBoltHit(NeImage image, byte species)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 Cold Bolt text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        if (species != 19 || name != 504)
            throw new NotSupportedException("C2 Cold Bolt hit text is recovered only for the captured Huge Ogre name.");
        return "The Cold Bolt hit the Huge Ogre!";
    }

    public static string ReadFireBoltHit(NeImage image, byte species)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 Fire Bolt text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        if (species != 19 || name != 504)
            throw new NotSupportedException("C2 Fire Bolt hit text is recovered only for the captured Huge Ogre name.");
        return "The Fire Bolt hit the Huge Ogre!";
    }

    public static string ReadLightningBoltHit(NeImage image, byte species)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 Lightning Bolt text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        if (species != 19 || name != 504)
            throw new NotSupportedException("C2 Lightning Bolt hit text is recovered only for the captured Huge Ogre name.");
        return "The Lightning Bolt hit the Huge Ogre!";
    }

    public static string ReadHugeOgreMiss(NeImage image, ushort message)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 player attack text requires the supplied episode-two executable.");
        byte[] code = image.Data(image.Segments[15]);
        ushort name = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + 19 * 2)) & 0x3fff);
        if (name != 504) throw new NotSupportedException("The C2 Huge Ogre name argument differs from the captured native formatter call.");
        return message switch
        {
            0x1f => "You missed the Huge Ogre!",
            0x7f => "Your swing goes wide!",
            0x80 => "You miss the Huge Ogre by a league!",
            0x84 => "The Huge Ogre evades your clumsy blow!",
            0x85 => "The Huge Ogre evades your swing!",
            0x86 => "The Huge Ogre evades your attack!",
            0x87 => "The Huge Ogre dodges your clumsy blow!",
            0x88 => "The Huge Ogre dodges your swing!",
            0x89 => "The Huge Ogre dodges your attack!",
            0x8a => "The Huge Ogre blocks your clumsy blow!",
            0x8b => "The Huge Ogre blocks your swing!",
            0x8c => "The Huge Ogre blocks your attack!",
            0xa0 => "The Huge Ogre easily parries your strike.",
            0xa1 => "The Huge Ogre parries your strike.",
            0xa2 => "The Huge Ogre avoids your blow.",
            0xa3 => "The Huge Ogre barely deflects your strike.",
            0xa5 => "The Huge Ogre ignores your puny attack.",
            0xae => "The Huge Ogre ignores your feeble flailings.",
            0xaf => "The Huge Ogre laughs fiendishly at your futile attack.",
            0xc0 => "You slash at air as the Huge Ogre dances back.",
            _ => throw new NotSupportedException($"C2 Huge Ogre miss narrative {message} has no recovered wording."),
        };
    }

    public static string ReadGeneratedMelee(NeImage image, byte species, ReadOnlySpan<byte> actor, ushort message)
    {
        bool levelFiveYoungAdultGreenDragon = species == 54 && actor.Length == 50 && actor[1] == 54 && actor[18] == 4 &&
            actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228004202380081022c00a1082a0041"));
        bool levelEightWizard = species == 0 && actor.Length == 38 && actor[18] == 1 &&
            actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000061"));
        bool levelFourteenThief = species == 1 && actor.Length == 38 && actor[18] == 1 &&
            actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081"));
        bool levelThreeCarrionCreeper = species == 95 && actor.Length == 38 && actor[18] == 1 &&
            actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000026"));
        bool levelThreeWildDog = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeWildDog(3, actor);
        bool levelThreeGrayWolf = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGrayWolf(3, actor);
        bool levelThreeTrapdoorSpider = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeTrapdoorSpider(3, actor);
        bool levelThreeAnimatedWoodenStatue = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeAnimatedWoodenStatue(3, actor);
        bool levelThreeGiantBat = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGiantBat(3, actor);
        bool levelFourGiantBat = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourGiantBat(4, actor);
        bool levelThreeCapturedMeleeRecord = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(3, actor);
        bool levelFourCapturedMeleeRecord = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(4, actor);
        bool levelFiveCapturedMeleeRecord = EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(5, actor);
        bool returnedLevelFourBronzeStatue = species == 126 && actor.SequenceEqual(Convert.FromHexString(
            "0a7e30003000283200000f0000001d100000010001002a252925000090610000000004000071"));
        if (image.Sha256 != SourceHash || species is not (2 or 3 or 5 or 8 or 12 or 13 or 15 or 16 or 19 or 20 or 21 or 22 or 23 or 24 or 29 or 30 or 31 or 35 or 36 or 37 or 38 or 39 or 43 or 44 or 45 or 46 or 47 or 48 or 49 or 50 or 51 or 52 or 53 or 57 or 58 or 65 or 66 or 73 or 78 or 79 or 81 or 82 or 83 or 93 or 97 or 100 or 104 or 106 or 109 or 111 or 112 or 113 or 114 or 115 or 119 or 121 or 127 or 128 or 131 or 132 or 133) &&
            !EpisodeTwoGeneratedPlayerMeleeActions.IsEerieGhost(actor) &&
            !(species == 77 && EpisodeTwoGeneratedPlayerMeleeActions.IsTunnelWight(actor)) &&
            !EpisodeTwoGeneratedPlayerMeleeActions.SupportsSpikedDevil(26, actor) &&
            !EpisodeTwoGeneratedPlayerMeleeActions.IsVampire(actor) &&
            !EpisodeTwoGeneratedPlayerMeleeActions.SupportsIceDevil(actor) &&
            !levelFiveYoungAdultGreenDragon && !levelEightWizard && !levelFourteenThief && !levelThreeCarrionCreeper &&
            !levelThreeWildDog && !levelThreeGrayWolf && !levelThreeTrapdoorSpider && !levelThreeAnimatedWoodenStatue && !levelThreeGiantBat && !levelFourGiantBat &&
            !levelThreeCapturedMeleeRecord && !levelFourCapturedMeleeRecord && !levelFiveCapturedMeleeRecord && !returnedLevelFourBronzeStatue)
            throw new NotSupportedException("C2 generated-floor player attack text is not recovered for this creature.");
        byte[] code = image.Data(image.Segments[15]);
        ushort nameId = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc32 + species * 2)) & 0x3fff);
        string template = OriginalTextRecovery.Read(image, message), name = OriginalTextRecovery.Read(image, nameId);
        if (species == 16 && name != "Bull-Man")
            throw new NotSupportedException("C2 Bull-Man player attack text has an unrecovered name argument.");
        string determiner = nameId is 0x31f or 0x367 or 0x368 or 0x369 ? ""
            : OriginalTextRecovery.Read(image, template.StartsWith("%t", StringComparison.Ordinal) ? (ushort)0x376 : (ushort)0x377);
        string text = template.Replace("%t%i", determiner + name, StringComparison.Ordinal);
        if (text.Contains('%')) throw new NotSupportedException("C2 generated-floor player attack text has an unrecovered format token.");
        return text;
    }
}
