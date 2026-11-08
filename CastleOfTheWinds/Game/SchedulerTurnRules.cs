namespace CastleOfTheWinds.Game;

public sealed class ScheduledEntity(ushort id, uint nextAction)
{
    public ushort Id { get; } = id;
    public uint NextAction = nextAction;
}

public sealed class SchedulerTurnState
{
    public uint Clock;
    public byte Phase, ActivityByte;
    public bool EntityStoragePresent, StableAwakeInactiveHandlers;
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
        if (crossesWrapBeforeTarget && !(nearbyStableWhenNoEntities && state.Entities.Count == 0) && !atomicCallbacks)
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
                else if (crossesWrapBeforeTarget && state.StableAwakeInactiveHandlers &&
                         state.Entities.All(entity => entity.NextAction >= target))
                {
                    state.Clock = target;
                    finished = true;
                }
                else if (crossesWrapBeforeTarget && atomicCallbacks)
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
}
