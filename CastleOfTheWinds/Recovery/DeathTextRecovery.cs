using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public static class DeathTextRecovery
{
    // Native1090:30a4(mode1),1060:4d72(template3a) and %y%i determiner handling.
    public static string ReadCreatureReason(NeImage image, byte species)
    {
        if (!EntityDataRecovery.ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        byte[] code = image.Data(image.Segments[18]); ushort entry = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x70a + species * 2));
        ushort id = (ushort)((entry & 0x3fff) + ((entry & 0x4000) != 0 ? 1 : 0));
        return ReadReason(image, id);
    }

    // Native1090:268a formats1060:4d72(template3a) with any subject text, for instance the type32 "poison".
    public static string ReadReason(NeImage image, ushort subjectId)
    {
        string name = OriginalTextRecovery.Read(image, subjectId), template = OriginalTextRecovery.Read(image, 0x3a);
        if (template != "Killed by %y%i") throw new InvalidDataException("Unsupported original creature death template.");
        bool noArticle = subjectId == 0x36a && name.StartsWith("Rungnir, ", StringComparison.Ordinal) ||
            subjectId == 0x320 && name.StartsWith("The ", StringComparison.Ordinal) || subjectId is 0x367 or 0x368 or >= 0x165 and <= 0x16b or >= 0x1e0 and <= 0x1e2 or 0x1e7 or >= 0x229 and <= 0x22b or 0x255 or 0x390 or 0x391;
        string article = noArticle ? "" : name.Length != 0 && "AEIOUaeiou".Contains(name[0]) ? "an " : "a ";
        return template.Replace("%y%i", article + name, StringComparison.Ordinal);
    }
}
