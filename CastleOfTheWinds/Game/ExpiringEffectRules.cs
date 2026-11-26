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
    // Live-record callers publish and reread current/pending around each callback.
    public static bool Advance(ref TimedEffect current, List<TimedEffect> pending, ushort elapsed, Action<TimedEffect> apply)
        => Advance(ref current, pending, elapsed, apply, null, false, out _, out _, out _);

    public static bool Advance(ref TimedEffect current, List<TimedEffect> pending, ushort elapsed, Action<TimedEffect> apply,
        Func<bool>? suspendAfterCallback, bool resumeAfterCallback, out ushort remainingElapsed, out bool suspended, out bool resumeAfterCallbackRequired)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(apply);
        bool released = false; remainingElapsed = 0; suspended = false; resumeAfterCallbackRequired = false;
        bool callbackCompleted = resumeAfterCallback;
        while (current.Remaining != 0 || callbackCompleted)
        {
            if (!callbackCompleted)
            {
                if (elapsed < current.Remaining)
                {
                    current = current with { Remaining = (ushort)(current.Remaining - elapsed) };
                    return released;
                }
                elapsed = (ushort)(elapsed - current.Remaining);
                current = current with { Remaining = 0 };
            }
            do
            {
                if (!callbackCompleted)
                {
                    apply(current);
                    if (suspendAfterCallback?.Invoke() == true)
                    {
                        remainingElapsed = elapsed; suspended = true; resumeAfterCallbackRequired = true;
                        return released;
                    }
                }
                callbackCompleted = false;
                if (pending.Count == 0) break; // Return from0332;02e4 can still age a callback-installed current record.
                current = pending[0]; pending.RemoveAt(0);
                if (pending.Count == 0) released = true;
            } while (current.Remaining == 0);
            if (elapsed == 0) return released;
        }
        return released;
    }
}
