namespace CastleOfTheWinds.Game;

public sealed class ScheduledEntity(ushort id, uint nextAction)
{
    public ushort Id { get; } = id;
    public uint NextAction = nextAction;
    public uint? PeriodicDeadline;
    public bool SynchronizesDeadlineWhileSleeping;
}

public sealed class SchedulerTurnState
{
    public uint Clock;
    public byte Phase, ActivityByte;
    public bool EntityStoragePresent, StableEventSteppingHandlers, EveryTickCallbacksSupported;
    public List<ScheduledEntity> Entities { get; } = [];
}

public readonly record struct SchedulerTurn(ushort Elapsed, ushort Activity, bool SkipCalendar, bool NativeSuccess);

public static class SchedulerTurnRules
{
    // Episode I 1058:0bbf..0d73. Callbacks supply actual entity actions and nearby checks; list changes require result bit 2.
    public static SchedulerTurn AdvanceEntities(SchedulerTurnState state, ushort elapsed, bool stopOnActivity,
        Func<ScheduledEntity, ushort> act, Func<ushort> nearby, Action refreshClock, bool nearbyStableWhenNoEntities = false,
        bool atomicCallbacks = false)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(act);
        ArgumentNullException.ThrowIfNull(nearby); ArgumentNullException.ThrowIfNull(refreshClock);
        // The native unsigned clamp can take many iterations if a 50-unit step wraps before its target.
        bool crossesWrapBeforeTarget = state.EntityStoragePresent && stopOnActivity && elapsed != 0 &&
            (ulong)state.Clock + elapsed <= uint.MaxValue && (ulong)state.Clock + 50 > uint.MaxValue;
        if (crossesWrapBeforeTarget && !(nearbyStableWhenNoEntities && state.Entities.Count == 0) &&
            !state.StableEventSteppingHandlers && !state.EveryTickCallbacksSupported && !atomicCallbacks)
            throw new NotSupportedException("Native actor-present near-wrap stepping before the target is not recovered."); // recovery-guard: e1-calendar
        if (elapsed == 0) return new(0, 0, true, true);
        uint target = unchecked(state.Clock + elapsed);
        uint step = stopOnActivity ? 50u : elapsed;
        ushort activity = 0;
        state.ActivityByte = 0;
        if (state.EntityStoragePresent)
        {
            bool finished = false;
            if (crossesWrapBeforeTarget && nearbyStableWhenNoEntities && state.Entities.Count == 0)
            {
                state.Clock = Math.Min(unchecked(state.Clock + step), target);
                activity |= nearby();
                if (activity == 0) state.Clock = target;
                finished = activity != 0 || state.Clock >= target;
            }
            while (!finished)
            {
                state.Clock = Math.Min(unchecked(state.Clock + step), target);
                bool restart;
                do
                {
                    restart = false;
                    int count = state.Entities.Count;
                    for (int i = 0; i < count; i++)
                    {
                        ushort result = act(state.Entities[i]);
                        activity |= (ushort)(result & 1);
                        if (state.Phase == 4) break;
                        if ((result & 2) != 0)
                        {
                            if (state.EntityStoragePresent) restart = true;
                            else { state.Clock = target; finished = true; }
                            break;
                        }
                    }
                } while (restart);
                if (finished) break;
                activity |= nearby();
                if ((stopOnActivity && activity != 0) || state.Clock >= target) finished = true;
                else if (crossesWrapBeforeTarget && state.StableEventSteppingHandlers)
                {
                    ulong stopStep = FirstStepAtLeast(state.Clock, target);
                    ulong dueStep = state.Entities.Select(entity =>
                    {
                        ulong actorStep = !entity.SynchronizesDeadlineWhileSleeping && entity.NextAction < target
                            ? FirstStepAtLeast(state.Clock, entity.NextAction + 1u) : ulong.MaxValue;
                        ulong periodicStep = entity.PeriodicDeadline is uint deadline && deadline <= target
                            ? FirstStepAtLeast(state.Clock, deadline) : ulong.MaxValue;
                        ulong syncStep = entity.SynchronizesDeadlineWhileSleeping ? stopStep : ulong.MaxValue;
                        return Math.Min(Math.Min(actorStep, periodicStep), syncStep);
                    }).DefaultIfEmpty(ulong.MaxValue).Min();
                    if (dueStep != ulong.MaxValue && (stopStep == ulong.MaxValue || dueStep <= stopStep))
                    {
                        if (dueStep > 1) state.Clock = ClockAfterSteps(state.Clock, dueStep - 1);
                    }
                    else if (stopStep == ulong.MaxValue)
                        throw new NotSupportedException("Native near-wrap target has no reachable 50-unit clock tick."); // recovery-guard: e1-calendar
                    else { state.Clock = target; finished = true; }
                }
                else if (crossesWrapBeforeTarget && !state.EveryTickCallbacksSupported && atomicCallbacks)
                    throw new NotSupportedException("Native actor-present near-wrap continuation after an inactive first step is not recovered."); // recovery-guard: e1-calendar
            }
        }
        else state.Clock = target;
        ushort effectiveElapsed = unchecked((ushort)(elapsed + state.Clock - target));
        refreshClock();
        if (state.Phase == 4) return new(effectiveElapsed, activity, true, false);
        if (state.Clock > 0xfffff000)
        {
            state.Clock = unchecked(state.Clock + 0x1000);
            if (state.EntityStoragePresent)
                foreach (var entity in state.Entities) entity.NextAction = unchecked(entity.NextAction + 0x1000);
        }
        return new(effectiveElapsed, activity, false, true);
    }

    // The overflowing 50-unit clock is a modulo-2^32 progression. Skip only inert ticks,
    // then invoke callbacks in roster order at the first tick after any actor deadline.
    internal static ulong FirstStepAtLeast(uint clock, uint threshold)
    {
        // Dividing the even 50-unit steps by two gives 25; this is 25's inverse modulo 2^31.
        const ulong Modulus = 1UL << 31, InverseStep = 0x428f5c29;
        uint first = unchecked(clock + 50);
        if (first >= threshold) return 1;
        uint last = first + (uint)(((uint.MaxValue - first) / 50) * 50);
        if (threshold <= last) return 1 + ((threshold - first + 49u) / 50u);

        ulong start = (clock & 1) == 0 ? clock / 2u : (clock - 1u) / 2u;
        ulong best = Modulus;
        bool found = false;
        for (ulong value = threshold; value <= uint.MaxValue; value++)
        {
            if ((value & 1) != (clock & 1)) continue;
            ulong delta = ((value / 2u) + Modulus - start) % Modulus;
            ulong step = delta * InverseStep % Modulus;
            if (step == 0) step = Modulus;
            found = true;
            if (step < best) best = step;
        }
        return found ? best : ulong.MaxValue;
    }

    internal static uint ClockAfterSteps(uint clock, ulong steps) => (uint)((clock + steps * 50) & uint.MaxValue);
}
