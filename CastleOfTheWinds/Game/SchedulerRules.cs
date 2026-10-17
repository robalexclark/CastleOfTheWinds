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
        Func<ushort> randomTwo, Action notifyActivity)
    {
        ArgumentNullException.ThrowIfNull(calendar); ArgumentNullException.ThrowIfNull(invoke);
        ArgumentNullException.ThrowIfNull(randomTwo); ArgumentNullException.ThrowIfNull(notifyActivity);
        ValidateCalendar(calendar);
        var result = SchedulerTurnRules.AdvanceEntities(turn, elapsed, stopOnActivity, act, nearby,
            () => invoke(SchedulerEvent.RefreshClock, 3));
        if (result.SkipCalendar) return new(result.Elapsed, result.Activity, result.NativeSuccess);
        bool changed = AdvanceCalendar(calendar, result.Elapsed, invoke, randomTwo);
        ushort activity = (ushort)(result.Activity | (changed ? 1 : 0));
        if (activity != 0) notifyActivity();
        return new(result.Elapsed, activity, activity == 0);
    }

    // Episode I 1058:0d73..0f36, after entity turns and the phase/death check.
    // shortcut: callbacks own the effect/recovery/spawn bodies; provide recovered effect/recovery/spawn bodies when integrating a live game.
    public static bool AdvanceCalendar(SchedulerState state, ushort elapsed,
        Action<SchedulerEvent, ushort> invoke, Func<ushort> randomTwo)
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
        ushort revision = state.QueueRevision;
        carry = Carry(ref state.FiveSeconds, carry, 12);
        if (carry == 0) return false;
        invoke(SchedulerEvent.PlayerExpiry, carry);
        invoke(SchedulerEvent.WorldExpiry, carry);
        bool changed = revision != state.QueueRevision;
        invoke(SchedulerEvent.SlowEffects, carry);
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
