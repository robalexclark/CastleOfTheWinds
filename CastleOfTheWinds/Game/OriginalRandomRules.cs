namespace CastleOfTheWinds.Game;

public readonly record struct RandomStep(uint State, ushort Value);

public delegate RandomStep RandomStepProvider(uint state, ushort bound);

public static class OriginalRandomRules
{
    static readonly AsyncLocal<Action<uint, ushort, RandomStep>?> trace = new();
    internal static Action<uint, ushort, RandomStep>? Trace { get => trace.Value; set => trace.Value = value; }
    // Episode I 1058:0314: advance even when bound is zero.
    public static RandomStep Next(uint state, ushort bound)
    {
        var result = Preview(state, bound);
        Trace?.Invoke(state, bound, result);
        return result;
    }

    // Capability checks predict a destination without committing a gameplay draw.
    internal static RandomStep Preview(uint state, ushort bound)
    {
        uint next = unchecked(state * 69069 + 1);
        return new(next, (ushort)(((next >> 16) * bound) >> 16));
    }
}

public static class EpisodeTwoRandomRules
{
    // Episode II 1040:031a keeps its 32-bit state at DS:4fca/4fcc.
    public static RandomStep Next(uint state, ushort bound)
    {
        uint product = unchecked(state * 0x0dcd);
        ushort low = (ushort)product;
        ushort nextLow = unchecked((ushort)(low + 1));
        ushort nextHigh = unchecked((ushort)((product >> 16) + (state & 0xffff) + (low == 0xffff ? 1u : 0u)));
        uint next = ((uint)nextHigh << 16) | nextLow;
        return new(next, (ushort)(((uint)nextHigh * bound) >> 16));
    }
}
