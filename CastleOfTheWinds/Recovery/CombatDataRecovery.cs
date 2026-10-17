using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public static class CombatDataRecovery
{
    public static byte[] ReadPlayerNarratives(NeImage image, bool hit)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Player narratives require the supplied episode-one executable.");
        return image.Data(image.Segments[18]).AsSpan(hit ? 0x3341 : 0x3292, (hit ? 40 : 35) * 5).ToArray();
    }

    public static ushort[] ReadResistanceMessages(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Resistance messages are established only for the supplied episode-one executable.");
        var code = image.Data(image.Segments[16]);
        return Enumerable.Range(0, 15).Select(i => BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0x1581 + i * 2))).ToArray();
    }

    public static short[] ReadResistanceMapping(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Combat mapping is established only for the supplied episode-one executable.");
        var code = image.Data(image.Segments[18]);
        return Enumerable.Range(0, 37).Select(i => BinaryPrimitives.ReadInt16LittleEndian(code.AsSpan(0x73 + i * 2))).ToArray();
    }
}
