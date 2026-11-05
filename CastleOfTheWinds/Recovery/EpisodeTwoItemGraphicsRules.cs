using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoItemGraphicsRules
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static ushort ReadIcon(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data)
    {
        if (image.Sha256 != SourceHash || image.Segments.Count <= 10)
            throw new InvalidDataException("Episode Two item icons require the supplied executable.");
        return ItemGraphicsRules.ReadEpisodeTwoIcon(item, data, image.Data(image.Segments[10]));
    }
}
