namespace CastleOfTheWinds.Game;

public readonly record struct TimedEffect(ushort Remaining, ushort Type, ushort Parameter, ushort Arg0, ushort Arg1);

public static class TimedEffectRules
{
    // Episode I 1080:03e0: equal durations are inserted before existing entries.
    public static void Insert(List<TimedEffect> effects, TimedEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effects);
        int index = 0;
        while (index < effects.Count && effects[index].Remaining < effect.Remaining) index++;
        effects.Insert(index, effect);
    }

    // Episode I 1080:0618.
    // shortcut: callbacks must not change this list; revisit when implementing queue-changing effects.
    // Returns true when expiration releases the final logical record/list.
    public static bool Advance(List<TimedEffect> effects, short steps, Action<TimedEffect> apply)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(apply);
        for (int step = 0; step < steps; step++)
        {
            int index = 0;
            while (index < effects.Count)
            {
                apply(effects[index]);
                var effect = effects[index] with { Remaining = unchecked((ushort)(effects[index].Remaining - 1)) };
                if (effect.Remaining == 0)
                {
                    effects.RemoveAt(index);
                    if (effects.Count == 0) return true;
                }
                else { effects[index] = effect; index++; }
            }
        }
        return false;
    }
}
