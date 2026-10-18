namespace CastleOfTheWinds.Game;

public static class DungeonCreaturePopulationRules
{
    // Episode I 1050:1dbc counts down to zero, including wrapped unsigned counts.
    public static ushort Attempts(ushort depth, ushort difficulty, ushort multiplier, ref uint random)
    {
        var step = OriginalRandomRules.Next(random, depth); random = step.State;
        return unchecked((ushort)(step.Value + (uint)multiplier * difficulty + 3));
    }
}
