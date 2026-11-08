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
        => Advance(ref current, pending, elapsed, apply, null, false, out _, out _, out _);

    public static bool Advance(ref TimedEffect current, List<TimedEffect> pending, ushort elapsed, Action<TimedEffect> apply,
        Func<bool>? suspendAfterCallback, bool resumeAtCurrent, out ushort remainingElapsed, out bool suspended, out bool hasResumableCurrent)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(apply);
        bool released = false; remainingElapsed = 0; suspended = false; hasResumableCurrent = false;
        while (current.Remaining != 0 || resumeAtCurrent)
        {
            if (current.Remaining != 0 && elapsed < current.Remaining)
            {
                current = current with { Remaining = (ushort)(current.Remaining - elapsed) };
                return released;
            }
            if (current.Remaining != 0)
            {
                elapsed = (ushort)(elapsed - current.Remaining);
                current = current with { Remaining = 0 };
            }
            resumeAtCurrent = false;
            do
            {
                apply(current);
                if (suspendAfterCallback?.Invoke() == true)
                {
                    if (pending.Count != 0)
                    {
                        current = pending[0]; pending.RemoveAt(0);
                        hasResumableCurrent = true;
                        if (pending.Count == 0) released = true;
                    }
                    remainingElapsed = elapsed; suspended = true;
                    return released;
                }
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
