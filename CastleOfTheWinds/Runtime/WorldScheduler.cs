using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class WorldScheduler
{
    internal static void RequireSupported(LevelWorld world, ItemStore items)
    {
        byte[] data = world.World.Player.Data;
        ushort Word(int offset) => ItemStore.Word(data, offset);
        WorldEffectQueue.RequireSupported(data, items, world.Image, canPauseExperience: true, canSelectItems: world.CanSelectEffectItems);
        PlayerExpiryQueue.RequireSupported(data, items, canSelectItems: world.CanSelectEffectItems, canPauseExperience: true);
        TimedDamageQueue.RequireSupported(data, items, canSelectItems: world.CanSelectEffectItems);
        if (Word(0x4eba) == 0) return;
        byte[] list = items.Record(Word(0x4eba)); int count = ItemStore.Word(list, 0);
        if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
        for (int i = 0; i < count; i++)
        {
            byte[] entity = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (!world.UsesSupportedEntityHandler(entity[1]))
                throw new NotSupportedException("This creature needs additional turn handlers."); // recovery-guard: e1-creatures
            world.RequireEntityMeleeSupported(entity);
        }
    }

    // shortcut: only recovered handlers and effect tuples run; add remaining AI/effects after their native traces.
    public static SchedulerAdvance Advance(LevelWorld world, ItemStore items, ushort elapsed, bool stopOnActivity, Action? afterResume = null)
    {
        if (world.HasSpellChoice) throw new NotSupportedException("Choose a spell before advancing time."); // recovery-guard: e1-calendar
        if (world.HasEffectSelector) throw new NotSupportedException("Finish native1030:019c item selection before advancing time."); // recovery-guard: e1-effect-105
        byte[] data = world.World.Player.Data;
        ushort Word(int offset) => ItemStore.Word(data, offset);
        if (elapsed == 0) return new(0, 0, true);
        RequireSupported(world, items);
        ushort spawn = Word(0x3d88 + Word(0x96) * 36);
        var turn = new SchedulerTurnState { Clock = ItemStore.Read32(data, 0x3cfa), Phase = data[0x4eb6], EntityStoragePresent = Word(0x4eba) != 0 };
        var entities = new Dictionary<ushort, ScheduledEntity>();
        var stableHandlerByEntity = new Dictionary<ushort, (byte Species, bool Safe, bool Default)>();
        var defaultHandlerBySpecies = new Dictionary<byte, bool>();
        var awarenessBySpecies = new Dictionary<byte, byte>();
        byte[]? terrainDefinitions = null;
        // Recovered no-wake sleeper callbacks only synchronize NextAction.
        bool IsStableSleepingNoWake(byte[] raw, bool supportedHandler)
        {
            if ((raw[10] & 1) != 0 || !supportedHandler) return false;
            ushort flags = ItemStore.Word(raw, 10);
            if ((flags & 0x201) != 0) return true;
            if (!awarenessBySpecies.TryGetValue(raw[1], out byte range))
                awarenessBySpecies.Add(raw[1], range = EntityDataRecovery.ReadAwarenessRange(world.Image, raw[1]));
            var origin = new MapPosition(raw[23], raw[22]);
            var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
            ushort distance = (ushort)MovementRules.GetDistance(origin, player);
            if (distance >= range) return true;
            if (terrainDefinitions is null)
            {
                byte[] code = world.Image.Data(world.Image.Segments[20]);
                terrainDefinitions = Enumerable.Range(0, 256).Select(index => code[0x10e + index * 4]).ToArray();
            }
            byte[] definitions = terrainDefinitions;
            bool lineOfSight = VisibilityRules.HasLineOfSight(origin, player, point =>
            {
                int tileOffset = 0xce2 + (point.Y * 64 + point.X) * 3;
                return (definitions[data[tileOffset]] & 64) == 0;
            });
            int playerOffset = 0xce3 + (player.Y * 64 + player.X) * 3;
            bool visible = lineOfSight && (distance < range || (data[playerOffset] & 4) != 0);
            return !EntityActivationRules.CanAttemptWake(flags, distance, range, visible);
        }
        if (turn.EntityStoragePresent)
        {
            byte[] list = items.Record(Word(0x4eba)); int count = ItemStore.Word(list, 0);
            if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
            for (int i = 0; i < count; i++)
            {
                ushort id = ItemStore.Word(list, 4 + i * 2); byte[] raw = items.Record(id);
                if (!entities.TryGetValue(id, out var entity)) entities.Add(id, entity = new(id, ItemStore.Read32(raw, 14)));
                entity.PeriodicDeadline = TrollHealingDeadline(raw, turn.Clock);
                turn.Entities.Add(entity);
            }
            foreach (var pair in entities)
            {
                byte species = items.Record(pair.Key)[1];
                if (!defaultHandlerBySpecies.TryGetValue(species, out bool isDefault))
                    defaultHandlerBySpecies.Add(species, isDefault = EntityDataRecovery.UsesDefaultHandler(world.Image, species));
                stableHandlerByEntity.Add(pair.Key, (species,
                    EntityDataRecovery.HasEventSteppingHandler(world.Image, species), isDefault));
                pair.Value.SynchronizesDeadlineWhileSleeping = IsStableSleepingNoWake(items.Record(pair.Key), isDefault || species is 55 or 74);
            }
            turn.StableEventSteppingHandlers = CallbacksCanBeFastForwarded();
            turn.EveryTickCallbacksSupported = EveryTickCallbacksAreSupported();
        }
        bool CallbacksCanBeFastForwarded() => turn.Entities.All(entity =>
        {
            byte[] raw = items.Record(entity.Id);
            var handler = stableHandlerByEntity[entity.Id];
            return raw[1] == handler.Species &&
                (((raw[10] & 1) != 0 && handler.Safe) || IsStableSleepingNoWake(raw, handler.Default || handler.Species is 55 or 74));
        });
        bool EveryTickCallbacksAreSupported() => turn.Entities.All(entity =>
        {
            byte[] raw = items.Record(entity.Id);
            var handler = stableHandlerByEntity[entity.Id];
            return raw[1] == handler.Species &&
                ((raw[10] & 1) != 0 && handler.Safe || (raw[10] & 1) == 0 && (handler.Default || handler.Species is 0 or 17 or 36 or 54 or 55 or 74));
        });
        static uint? TrollHealingDeadline(byte[] entity, uint clock)
        {
            if (entity[1] != 17 || unchecked((short)ItemStore.Word(entity, 2)) >= unchecked((short)ItemStore.Word(entity, 4))) return null;
            ushort timer = ItemStore.Word(entity, 30), now = (ushort)clock;
            if (timer == 0 || timer == ushort.MaxValue) return null;
            if (timer < now) return unchecked(clock + 1);
            return NextTrollHealingDeadline(clock, timer);
        }
        var calendar = new SchedulerState
        {
            Day = data[0x4c52],
            Hour = data[0x4c53],
            TenMinutes = data[0x4c54],
            Minute = data[0x4c55],
            FiveSeconds = data[0x4c56],
            Second = data[0x4c57],
            Fraction = data[0x4c58],
            SpawnBase = spawn,
            SpawnLevel = Word(0x4c60),
            EntityCount = (ushort)turn.Entities.Count,
            QueueRevision = Word(0x508)
        };
        void ReadVitals()
        {
            calendar.Health = unchecked((short)Word(0x4cfc)); calendar.MaximumHealth = unchecked((short)Word(0x4cfe));
            calendar.Mana = unchecked((short)Word(0x4d00)); calendar.MaximumMana = unchecked((short)Word(0x4d02)); calendar.Flags = data[0x4eb7];
        }
        ReadVitals(); bool resetPenalty = false; bool calendarSuspended = false;
        void PublishClock()
        {
            if (!resetPenalty) { data[0x4d28] = 0; resetPenalty = true; }
            ItemStore.Put32(data, 0x3cfa, turn.Clock);
        }
        ushort Act(ScheduledEntity entity)
        {
            PublishClock(); bool activity = world.RunEntityTurn(entity.Id);
            if (items.Records.TryGetValue(entity.Id, out byte[]? updated))
            {
                entity.NextAction = ItemStore.Read32(updated, 14);
                entity.PeriodicDeadline = TrollHealingDeadline(updated, turn.Clock);
                var handler = stableHandlerByEntity[entity.Id];
                entity.SynchronizesDeadlineWhileSleeping = IsStableSleepingNoWake(updated, handler.Default || handler.Species is 55 or 74);
            }
            else { entity.PeriodicDeadline = null; entity.SynchronizesDeadlineWhileSleeping = false; }
            turn.Phase = data[0x4eb6]; turn.ActivityByte = data[0x4d28]; ReadVitals();
            // A synchronous terminal paint can tear down the registry inside a ranged attack.
            if (Word(0x4eba) == 0)
            {
                turn.EntityStoragePresent = false;
                turn.Entities.Clear();
                return (ushort)((activity ? 1 : 0) | 2);
            }
            turn.StableEventSteppingHandlers = CallbacksCanBeFastForwarded();
            turn.EveryTickCallbacksSupported = EveryTickCallbacksAreSupported();
            return activity ? (ushort)1 : (ushort)0;
        }
        ushort Nearby() => world.HasActiveObjectNearby() ? (ushort)1 : (ushort)0;
        void Event(SchedulerEvent kind, ushort value)
        {
            if (kind == SchedulerEvent.RefreshClock) PublishClock();
            else if (kind == SchedulerEvent.PlayerExpiry) { calendarSuspended = world.AdvancePlayerExpiry(value); ReadVitals(); }
            else if (kind == SchedulerEvent.WorldExpiry)
            {
                var result = world.AdvanceWorldEffects(value, calendar.Health);
                calendar.Health = result.Health; calendarSuspended = result.Suspended;
                calendar.MaximumHealth = unchecked((short)Word(0x4cfe));
                calendar.Mana = unchecked((short)Word(0x4d00));
                calendar.MaximumMana = unchecked((short)Word(0x4d02));
                calendar.Flags = data[0x4eb7];
            }
            else if (kind == SchedulerEvent.RecoverAttributes) world.RecoverNegativeAttributes();
            // Native1058:0bb0 calls1080:0618 on DS:0506 at the five-second carry and on DS:0504 at the minute carry.
            else if (kind is SchedulerEvent.FastEffects or SchedulerEvent.SlowEffects)
            {
                ushort pointer = kind == SchedulerEvent.FastEffects ? TimedDamageQueue.FastPointer : TimedDamageQueue.SlowPointer;
                var result = world.AdvanceTimedEffects(pointer, value, calendar.Health);
                calendar.Health = result.Health; calendarSuspended = result.Suspended;
                calendar.MaximumHealth = unchecked((short)Word(0x4cfe));
                calendar.Mana = unchecked((short)Word(0x4d00));
                calendar.MaximumMana = unchecked((short)Word(0x4d02));
                calendar.Flags = data[0x4eb7];
            }
            else if (kind == SchedulerEvent.RecoverStamina)
                foreach (var entity in turn.Entities)
                {
                    if (!items.Records.TryGetValue(entity.Id, out byte[]? raw)) continue;
                    if (unchecked((short)ItemStore.Word(raw, 2)) < unchecked((short)ItemStore.Word(raw, 4))) ItemStore.Put(raw, 2, unchecked((ushort)(ItemStore.Word(raw, 2) + 1)));
                }
            else if (kind == SchedulerEvent.Spawn)
            {
                PublishClock(); data[0x4eb7] = calendar.Flags;
                world.SpawnCreature();
                ushort registry = Word(0x4eba);
                calendar.EntityCount = registry == 0 ? (ushort)0 : ItemStore.Word(items.Record(registry), 0);
            }
            // Native0bb0 compares live0508 after the expiry callbacks, not its entry snapshot.
            calendar.QueueRevision = Word(0x508);
        }
        void PublishState()
        {
            ItemStore.Put32(data, 0x3cfa, turn.Clock);
            foreach (var entity in entities.Values)
                if (items.Records.TryGetValue(entity.Id, out byte[]? raw)) ItemStore.Put32(raw, 14, entity.NextAction);
            byte[] time = [calendar.Day, calendar.Hour, calendar.TenMinutes, calendar.Minute, calendar.FiveSeconds, calendar.Second, calendar.Fraction]; time.CopyTo(data, 0x4c52);
            ItemStore.Put(data, 0x4cfc, unchecked((ushort)calendar.Health)); ItemStore.Put(data, 0x4d00, unchecked((ushort)calendar.Mana)); data[0x4eb7] = calendar.Flags;
        }
        // AdvanceTurns owns the outer checkpoint, so an inactive probe can be rolled back before refusal.
        var result = SchedulerRules.Advance(turn, calendar, elapsed, stopOnActivity, Act, Nearby, Event,
            () =>
            {
                var roll = OriginalRandomRules.Next(ItemStore.Read32(data, 0x4eb2), 2);
                ItemStore.Put32(data, 0x4eb2, roll.State); return roll.Value;
            }, () => { }, () => calendarSuspended,
            resume => world.SetSchedulerContinuation(() => { ReadVitals(); return resume(); }, PublishState, afterResume), nearbyStableWhenNoEntities: true,
            atomicCallbacks: true);
        PublishState();
        return result;
    }

    internal static uint? NextTrollHealingDeadline(uint clock, ushort timer)
    {
        // The timer is checked only on reachable +50 ticks; its low-word orbit preserves parity.
        uint candidate = clock;
        for (int step = 1; step <= 32768; step++)
        {
            candidate = unchecked(candidate + 50);
            if ((ushort)candidate > timer) return candidate;
        }
        return null;
    }
}
