namespace CastleOfTheWinds.Game;

public enum SchedulerEvent : byte
{
    FastEffects, PlayerExpiry, WorldExpiry, SlowEffects, RefreshHealth,
    RecoverStamina, RecoverAttributes, RefreshMana, Spawn, Random, RefreshClock
}

public sealed class SchedulerState
{
    // Original 4c52..4c58, slowest to fastest.
    public byte Day, Hour, TenMinutes, Minute, FiveSeconds, Second, Fraction;
    public short Health, MaximumHealth, Mana, MaximumMana;
    public byte Flags;
    public ushort SpawnBase, SpawnLevel, EntityCount, QueueRevision;
}

public readonly record struct SchedulerAdvance(ushort Elapsed, ushort Activity, bool NativeResult);

public static class SchedulerRules
{
    public static SchedulerAdvance Advance(SchedulerTurnState turn, SchedulerState calendar, ushort elapsed, bool stopOnActivity,
        Func<ScheduledEntity, ushort> act, Func<ushort> nearby, Action<SchedulerEvent, ushort> invoke,
        Func<ushort> randomTwo, Action notifyActivity, Func<bool>? isSuspended = null, Action<Func<bool>>? onSuspended = null,
        bool nearbyStableWhenNoEntities = false, bool atomicCallbacks = false)
    {
        ArgumentNullException.ThrowIfNull(calendar); ArgumentNullException.ThrowIfNull(invoke);
        ArgumentNullException.ThrowIfNull(randomTwo); ArgumentNullException.ThrowIfNull(notifyActivity);
        if ((isSuspended is null) != (onSuspended is null)) throw new ArgumentException("Suspension detection and continuation ownership must be supplied together.");
        ValidateCalendar(calendar);
        var result = SchedulerTurnRules.AdvanceEntities(turn, elapsed, stopOnActivity, act, nearby,
            () => invoke(SchedulerEvent.RefreshClock, 3), nearbyStableWhenNoEntities, atomicCallbacks);
        if (result.SkipCalendar) return new(result.Elapsed, result.Activity, result.NativeSuccess);
        bool suspended = false;
        Func<bool>? resumeCalendar = null;
        bool changed = AdvanceCalendar(calendar, result.Elapsed, invoke, randomTwo, isSuspended,
            onSuspended is null ? null : continuation => { suspended = true; resumeCalendar = continuation; });
        ushort activity = (ushort)(result.Activity | (changed ? 1 : 0));
        if (suspended)
        {
            if (onSuspended is null) throw new InvalidOperationException("A suspended scheduler requires a continuation owner.");
            onSuspended!(() =>
            {
                bool resumedChanged = resumeCalendar!();
                ushort resumedActivity = (ushort)(result.Activity | (resumedChanged ? 1 : 0));
                if (resumedActivity != 0) notifyActivity();
                return resumedActivity == 0;
            });
        }
        else if (activity != 0) notifyActivity();
        return new(result.Elapsed, activity, !suspended && activity == 0);
    }

    // Episode I 1058:0d73..0f36, after entity turns and the phase/death check.
    // shortcut: callbacks own the effect/recovery/spawn bodies; provide recovered effect/recovery/spawn bodies when integrating a live game.
    public static bool AdvanceCalendar(SchedulerState state, ushort elapsed,
        Action<SchedulerEvent, ushort> invoke, Func<ushort> randomTwo, Func<bool>? isSuspended = null,
        Action<Func<bool>>? onSuspended = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(invoke);
        ArgumentNullException.ThrowIfNull(randomTwo);
        ValidateCalendar(state);
        ushort carry = Carry(ref state.Fraction, elapsed, 10);
        if (carry == 0) return false;
        carry = Carry(ref state.Second, carry, 5);
        if (carry == 0) return false;
        invoke(SchedulerEvent.FastEffects, carry);
        if (isSuspended?.Invoke() == true)
        {
            if (onSuspended is null) throw new InvalidOperationException("A suspended calendar requires a continuation owner.");
            onSuspended(() => ContinueAfterFastEffects(state, carry, invoke, randomTwo, isSuspended, onSuspended));
            return false;
        }
        return ContinueAfterFastEffects(state, carry, invoke, randomTwo, isSuspended, onSuspended);
    }

    static bool ContinueAfterFastEffects(SchedulerState state, ushort carry,
        Action<SchedulerEvent, ushort> invoke, Func<ushort> randomTwo, Func<bool>? isSuspended,
        Action<Func<bool>>? onSuspended)
    {
        // Native samples the player-queue revision only after the fast list returns.
        ushort revision = state.QueueRevision;
        carry = Carry(ref state.FiveSeconds, carry, 12);
        if (carry == 0) return false;
        invoke(SchedulerEvent.PlayerExpiry, carry);
        if (isSuspended?.Invoke() == true)
        {
            if (onSuspended is null) throw new InvalidOperationException("A suspended calendar requires a continuation owner.");
            onSuspended(() => ContinueAfterPlayerExpiry(state, carry, revision, invoke, randomTwo, isSuspended, onSuspended));
            return revision != state.QueueRevision;
        }
        return ContinueAfterPlayerExpiry(state, carry, revision, invoke, randomTwo, isSuspended, onSuspended);
    }

    static bool ContinueAfterPlayerExpiry(SchedulerState state, ushort carry, ushort revision,
        Action<SchedulerEvent, ushort> invoke, Func<ushort> randomTwo, Func<bool>? isSuspended,
        Action<Func<bool>>? onSuspended)
    {
        invoke(SchedulerEvent.WorldExpiry, carry);
        bool changed = revision != state.QueueRevision;
        if (isSuspended?.Invoke() == true)
        {
            if (onSuspended is null) throw new InvalidOperationException("A suspended calendar requires a continuation owner.");
            onSuspended(() => ContinueAfterWorldExpiry(state, carry, changed, invoke, randomTwo, isSuspended, onSuspended));
            return changed;
        }
        return ContinueAfterWorldExpiry(state, carry, changed, invoke, randomTwo, isSuspended, onSuspended);
    }

    static bool ContinueAfterWorldExpiry(SchedulerState state, ushort carry, bool changed,
        Action<SchedulerEvent, ushort> invoke, Func<ushort> randomTwo, Func<bool>? isSuspended,
        Action<Func<bool>>? onSuspended)
    {
        invoke(SchedulerEvent.SlowEffects, carry);
        if (isSuspended?.Invoke() == true)
        {
            if (onSuspended is null) throw new InvalidOperationException("A suspended calendar requires a continuation owner.");
            onSuspended(() => ContinueAfterSlowEffects(state, carry, changed, invoke, randomTwo));
            return changed;
        }
        return ContinueAfterSlowEffects(state, carry, changed, invoke, randomTwo);
    }

    static bool ContinueAfterSlowEffects(SchedulerState state, ushort carry, bool changed,
        Action<SchedulerEvent, ushort> invoke, Func<ushort> randomTwo)
    {
        if (state.Health < state.MaximumHealth)
        {
            state.Health = unchecked((short)Math.Min(unchecked((ushort)(state.Health + carry)), (ushort)state.MaximumHealth));
            invoke(SchedulerEvent.RefreshHealth, 0);
        }
        carry = Carry(ref state.Minute, carry, 10);
        if (carry == 0) return changed;
        invoke(SchedulerEvent.RecoverStamina, 0);
        carry = Carry(ref state.TenMinutes, carry, 6);
        if (carry == 0) return changed;
        invoke(SchedulerEvent.RecoverAttributes, 0);
        if (state.Mana < state.MaximumMana)
        {
            state.Mana = unchecked((short)(state.Mana + 1));
            if ((state.Flags & 0x40) != 0 && state.Mana < state.MaximumMana)
                state.Mana = unchecked((short)(state.Mana + 1));
            invoke(SchedulerEvent.RefreshMana, 0);
        }
        ushort limit = Math.Min(unchecked((ushort)(state.SpawnBase + 10)), unchecked((ushort)((state.SpawnLevel + 10) * 2)));
        if (state.SpawnBase != 0 && state.EntityCount < limit)
        {
            state.Flags |= 0x80;
            invoke(SchedulerEvent.Spawn, 0);
            // The native RNG call occurs even if the first spawn filled the limit.
            invoke(SchedulerEvent.Random, 2);
            if (randomTwo() != 0 && state.EntityCount < limit) invoke(SchedulerEvent.Spawn, 0);
            state.Flags &= 0x7f;
        }
        carry = Carry(ref state.Hour, carry, 24);
        state.Day = unchecked((byte)(state.Day + carry));
        return changed;
    }

    static void ValidateCalendar(SchedulerState state)
    {
        if (state.Hour >= 24 || state.TenMinutes >= 6 || state.Minute >= 10 ||
            state.FiveSeconds >= 12 || state.Second >= 5 || state.Fraction >= 10)
            throw new ArgumentOutOfRangeException(nameof(state), "Calendar components must be normalized.");
    }

    static ushort Carry(ref byte component, ushort elapsed, ushort divisor)
    {
        ushort sum = unchecked((ushort)(component + elapsed));
        component = (byte)(sum % divisor);
        return (ushort)(sum / divisor);
    }
}
