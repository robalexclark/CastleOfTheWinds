using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public sealed record StartingSpellChoice(int Index, ushort NameId, string Name);

public static class StartingSpellRecovery
{
    public static byte[] ReadTable(NeImage image) => ReadData(image).AsSpan(0x63a, 36 * 12).ToArray();

    public static short[] ReadLearnedSlots(NeImage image)
    {
        var data = ReadData(image);
        return Enumerable.Range(0, 10).Select(i => BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x81c + i * 2))).ToArray();
    }

    public static StartingSpellChoice[] ReadChoices(NeImage image)
    {
        var table = ReadTable(image);
        return Enumerable.Range(0, 6).Select(i =>
        {
            ushort name = BinaryPrimitives.ReadUInt16LittleEndian(table.AsSpan(i * 12));
            return new StartingSpellChoice(i, name, OriginalTextRecovery.Read(image, name));
        }).ToArray();
    }

    static byte[] ReadData(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Starting spells are established only for the supplied episode-one executable.");
        return image.Data(image.Segments[31]);
    }
}
