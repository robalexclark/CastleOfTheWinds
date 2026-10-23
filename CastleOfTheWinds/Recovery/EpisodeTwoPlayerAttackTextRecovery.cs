using System.Buffers.Binary;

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
        if (species != 19 || name != 504)
            throw new NotSupportedException("C2 Magic Arrow hit text is recovered only for the captured Huge Ogre name.");
        return "The Magic Arrow hit the Huge Ogre!";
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
}
