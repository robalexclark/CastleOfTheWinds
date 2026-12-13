using System.Buffers.Binary;
using System.Globalization;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoQuantityNameRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static string ReadBaseName(NeImage image, ReadOnlySpan<byte> item)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 quantity names require the supplied Episode Two executable.");
        if (item.Length < 22 || item[0] != 18 || item[9] != 9 || item[10] is not (0 or 0x10) || item[1] is < 1 or > 4)
            throw new ArgumentException("Expected a native Episode Two denomination record.", nameof(item));
        string denomination = item[1] switch
        {
            1 => "Copper",
            2 => "Silver",
            3 => "Gold",
            4 => "Platinum",
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };
        int quantity = BinaryPrimitives.ReadInt32LittleEndian(item[18..]);
        return $"{quantity.ToString(CultureInfo.InvariantCulture)} piece{(quantity == 1 ? "" : "s")} of {denomination}";
    }
}
