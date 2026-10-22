namespace CastleOfTheWinds.Game;

public static class InvisibilityPotionRules
{
    static readonly byte[] Record = Convert.FromHexString("010dd007000000005402320047907800ffff000000004710000001000000000000000000000000000000");
    public static bool Matches(ReadOnlySpan<byte> item) => item.SequenceEqual(Record);
}
