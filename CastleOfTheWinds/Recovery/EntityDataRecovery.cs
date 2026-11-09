using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public static class EntityDataRecovery
{
    public static byte[] ReadSelectionSegment(NeImage image) { Validate(image); return image.Data(image.Segments[19]); }

    public static IReadOnlyDictionary<byte, byte[]> ReadTemplates(NeImage image)
    {
        Validate(image); var code = image.Data(image.Segments[19]);
        int count = Word(code, 0x99c + 16 * 2) + Word(code, 0x276 + 16 * 2);
        var templates = new Dictionary<byte, byte[]>();
        for (int species = 0; species < count; species++)
        {
            int pointer = Word(code, 0xa96 + species * 2); if (pointer == 0) continue;
            int length = 34 + code[pointer + 18] * 4;
            if (pointer + length > code.Length || code[pointer + 1] != species) throw new InvalidDataException("Invalid original entity template.");
            templates.Add((byte)species, code.AsSpan(pointer, length).ToArray());
        }
        return templates;
    }
    // Native1090:07a4: six species dispatch to custom handlers, all others to0874.
    public static bool UsesDefaultHandler(NeImage image, byte species)
    {
        Validate(image);
        if (!ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        return species is not (0 or 17 or 36 or 54 or 55 or 74);
    }
    public static bool HasInactiveTurnHandler(NeImage image, byte species) =>
        UsesDefaultHandler(image, species) || species is 54 or 74;
    public static bool HasStableNoDueTurnHandler(NeImage image, byte species) =>
        HasInactiveTurnHandler(image, species) || species is 0 or 36 or 55;
    public static bool HasEventSteppingHandler(NeImage image, byte species) =>
        HasStableNoDueTurnHandler(image, species) || species == 17;
    public static byte ReadAwarenessRange(NeImage image, byte species)
    {
        Validate(image); if (!ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        return image.Data(image.Segments[18])[0xbd + species * 18 + 4];
    }
    public static byte ReadDisplayRange(NeImage image, byte species)
    {
        Validate(image); if (!ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        return image.Data(image.Segments[18])[0xc2 + species * 18];
    }
    public static ushort ReadIcon(NeImage image, byte species)
    {
        Validate(image); if (!ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        return Word(image.Data(image.Segments[18]), 0x670 + species * 2);
    }
    public static string ReadName(NeImage image, byte species)
    {
        Validate(image); if (!ReadTemplates(image).ContainsKey(species)) throw new ArgumentOutOfRangeException(nameof(species));
        var code = image.Data(image.Segments[18]);
        return OriginalTextRecovery.Read(image, (ushort)(Word(code, 0x70a + species * 2) & 0x3fff));
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Validate(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0") throw new InvalidDataException("Entity tables require the supplied episode-one executable.");
    }
}
