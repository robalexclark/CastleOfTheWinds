namespace CastleOfTheWinds.Game;

public static class DungeonItemPopulationRules
{
    // Native1050:1b90 uses unsigned16-bit clamps, then signed loop-count tests.
    public static (int Items, int Coins) Counts(ushort level, ushort depth, ushort difficulty)
    {
        ushort candidate = unchecked((ushort)(depth - difficulty + 5));
        ushort minimum = unchecked((ushort)(12 - difficulty)), maximum = unchecked((ushort)((11 - difficulty) * 2));
        ushort items = Math.Min(Math.Max(candidate, minimum), maximum);
        ushort coins = Math.Min(Math.Max(unchecked((ushort)(5 - difficulty)), unchecked((ushort)(depth * 2))), (ushort)15);
        return (Math.Max(0, (int)unchecked((short)items)), level is >= 3 and <= 6 ? coins : 0);
    }
}
