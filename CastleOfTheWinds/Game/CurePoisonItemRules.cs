namespace CastleOfTheWinds.Game;

public static class CurePoisonItemRules
{
    static readonly byte[] Potion = Convert.FromHexString("010bdc05000000005402110078100000010000000000");
    static readonly byte[] Scroll = Convert.FromHexString("020fdc05000000005402110078100000000000000000");
    public static bool Matches(ReadOnlySpan<byte> item) => item.SequenceEqual(Potion) || item.SequenceEqual(Scroll);
}
