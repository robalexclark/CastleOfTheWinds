namespace CastleOfTheWinds.Game;

public readonly record struct RandomStep(uint State, ushort Value);

public static class OriginalRandomRules
{
    // Episode I 1058:0314: advance even when bound is zero.
    public static RandomStep Next(uint state, ushort bound)
    {
        uint next = unchecked(state * 69069 + 1);
        return new(next, (ushort)(((next >> 16) * bound) >> 16));
    }
}
