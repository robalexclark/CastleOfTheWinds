namespace CastleOfTheWinds.Game;

public static class ExpiringEffectRules
{
    // Episode I 1080:0000: current holds the first delay; pending delays are relative.
    public static void Insert(ref TimedEffect current, List<TimedEffect> pending, TimedEffect effect)
    {
        ArgumentNullException.ThrowIfNull(pending);
        if (current.Remaining == 0) { current = effect; return; }
        if (effect.Remaining < current.Remaining) (current, effect) = (effect, current);
        effect = effect with { Remaining = (ushort)(effect.Remaining - current.Remaining) };
        int index = 0;
        while (index < pending.Count && pending[index].Remaining < effect.Remaining)
        {
            effect = effect with { Remaining = (ushort)(effect.Remaining - pending[index].Remaining) };
            index++;
        }
        if (index < pending.Count)
            pending[index] = pending[index] with { Remaining = (ushort)(pending[index].Remaining - effect.Remaining) };
        pending.Insert(index, effect);
    }

    // Episode I 1080:02e4/0332. Returns whether the pending storage was released.
    // shortcut: callbacks must not change current/pending; revisit with queue-changing effect handlers.
    public static bool Advance(ref TimedEffect current, List<TimedEffect> pending, ushort elapsed, Action<TimedEffect> apply)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(apply);
        bool released = false;
        while (current.Remaining != 0)
        {
            if (elapsed < current.Remaining)
            {
                current = current with { Remaining = (ushort)(current.Remaining - elapsed) };
                return released;
            }
            elapsed = (ushort)(elapsed - current.Remaining);
            current = current with { Remaining = 0 };
            do
            {
                apply(current);
                if (pending.Count == 0) break;
                current = pending[0];
                pending.RemoveAt(0);
                if (pending.Count == 0) released = true;
            } while (current.Remaining == 0);
            if (elapsed == 0 || current.Remaining == 0) return released;
        }
        return released;
    }
}
