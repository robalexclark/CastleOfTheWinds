namespace CastleOfTheWinds.Recovery;

public static class FixedItemNameRecovery
{
    // Episode I 1078:0808 fixed names for item kinds17,19 and20 in base-name mode1.
    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Fixed item names are recovered only for the supplied episode-one executable.");
        if (item.Length < 10) throw new ArgumentException("Expected an item record.", nameof(item));
        byte kind = item[0], flags = item[9];
        ushort name = kind switch
        {
            17 => 0x151,
            19 => (flags & 1) == 0 ? (ushort)0x398 : (ushort)0x3eb,
            20 => 0x3e9,
            _ => throw new NotSupportedException($"Base item naming is not recovered for kind {kind}.")
        };
        ushort prefix = (flags & 1) == 0 ? (ushort)0 : (ushort)(((flags >> 1) & 3) switch
        {
            0 => 0,
            1 => 0x30b,
            2 => 0x311,
            _ => 0x31a
        });
        return (prefix == 0 ? "" : OriginalTextRecovery.Read(image, prefix)) + OriginalTextRecovery.Read(image, name);
    }
}
