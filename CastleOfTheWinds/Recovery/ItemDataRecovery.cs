namespace CastleOfTheWinds.Recovery;

public static class ItemDataRecovery
{
    public static byte[] ReadBuilderSegment(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Item builders are recovered only for the supplied episode-one executable.");
        return image.Data(image.Segments[14]);
    }

    public static ushort[] ReadCategoryThresholds(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Item category selection requires the supplied episode-one image.");
        byte[] code = image.Data(image.Segments[13]);
        return Enumerable.Range(0, 17).Select(index => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xa5b + index * 2))).ToArray();
    }

    public static byte[] ReadPlayerSlotKinds(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Player slots are established only for the supplied episode-one executable.");
        return image.Data(image.Segments[13]).AsSpan(0x56, 15).ToArray();
    }

    public static byte[] ReadContributionSegment(NeImage image)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Item contribution tables are established only for the supplied episode-one executable.");
        return image.Data(image.Segments[15]);
    }
}
