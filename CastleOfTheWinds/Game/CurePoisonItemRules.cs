namespace CastleOfTheWinds.Game;

public static class CurePoisonItemRules
{
    static readonly byte[] Potion = Convert.FromHexString("010bdc05000000005402110078100000010000000000");
    static readonly byte[] Scroll = Convert.FromHexString("020fdc05000000005402110078100000000000000000");
    public static bool Matches(ReadOnlySpan<byte> item) => MatchesExceptKnowledgeBit(item, Potion) || MatchesExceptKnowledgeBit(item, Scroll);

    static bool MatchesExceptKnowledgeBit(ReadOnlySpan<byte> item, ReadOnlySpan<byte> expected)
    {
        if (item.Length != expected.Length || ((item[9] ^ expected[9]) & ~2) != 0) return false;
        for (int index = 0; index < item.Length; index++)
            if (index != 9 && item[index] != expected[index]) return false;
        return true;
    }
}
