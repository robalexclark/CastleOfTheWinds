using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class WorldScheduler
{
    internal static void RequireSupported(LevelWorld world, ItemStore items)
    {
        byte[] data = world.World.Player.Data;
        ushort Word(int offset) => ItemStore.Word(data, offset);
        ushort spawn = Word(0x3d88 + Word(0x96) * 36);
        if (spawn != 0 || new[] { 0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e }.Any(offset => Word(offset) != 0) ||
            Enumerable.Range(0, 4).Any(i => unchecked((sbyte)data[0x4cf4 + i]) < 0))
            throw new NotSupportedException("This turn requires effect, attribute recovery or spawning integration.");
        if (Word(0x4eba) == 0) return;
        byte[] list = items.Record(Word(0x4eba)); int count = ItemStore.Word(list, 0);
        if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
        for (int i = 0; i < count; i++)
            if (items.Record(ItemStore.Word(list, 4 + i * 2))[1] is not (6 or 7 or 51))
                throw new NotSupportedException("This creature needs additional turn handlers.");
    }

    // shortcut: fixed default creatures without effect queues, debuffs or spawning; add those bodies before other encounters.
    public static SchedulerAdvance Advance(LevelWorld world, ItemStore items, ushort elapsed, bool stopOnActivity)
    {
        if (world.HasSpellChoice) throw new NotSupportedException("Choose a spell before advancing time.");
        byte[] data = world.World.Player.Data;
        ushort Word(int offset) => ItemStore.Word(data, offset);
        if (elapsed == 0) return new(0, 0, true);
        RequireSupported(world, items);
        ushort spawn = Word(0x3d88 + Word(0x96) * 36);
        var turn = new SchedulerTurnState { Clock = ItemStore.Read32(data, 0x3cfa), Phase = data[0x4eb6], EntityStoragePresent = Word(0x4eba) != 0 };
        var entities = new Dictionary<ushort, ScheduledEntity>();
        if (turn.EntityStoragePresent)
        {
            byte[] list = items.Record(Word(0x4eba)); int count = ItemStore.Word(list, 0);
            if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
            for (int i = 0; i < count; i++)
            {
                ushort id = ItemStore.Word(list, 4 + i * 2); byte[] raw = items.Record(id);
                if (raw[1] is not (6 or 7 or 51)) throw new NotSupportedException("This creature needs additional turn handlers.");
                if (!entities.TryGetValue(id, out var entity)) entities.Add(id, entity = new(id, ItemStore.Read32(raw, 14)));
                turn.Entities.Add(entity);
            }
        }
        var calendar = new SchedulerState
        {
            Day = data[0x4c52], Hour = data[0x4c53], TenMinutes = data[0x4c54], Minute = data[0x4c55], FiveSeconds = data[0x4c56], Second = data[0x4c57], Fraction = data[0x4c58],
            SpawnBase = spawn, SpawnLevel = Word(0x4c60), EntityCount = (ushort)turn.Entities.Count, QueueRevision = Word(0x508)
        };
        void ReadVitals()
        {
            calendar.Health = unchecked((short)Word(0x4cfc)); calendar.MaximumHealth = unchecked((short)Word(0x4cfe));
            calendar.Mana = unchecked((short)Word(0x4d00)); calendar.MaximumMana = unchecked((short)Word(0x4d02)); calendar.Flags = data[0x4eb7];
        }
        ReadVitals(); bool resetPenalty = false;
        void PublishClock()
        {
            if (!resetPenalty) { data[0x4d28] = 0; resetPenalty = true; }
            ItemStore.Put32(data, 0x3cfa, turn.Clock);
        }
        ushort Act(ScheduledEntity entity)
        {
            PublishClock(); bool activity = world.RunEntityTurn(entity.Id);
            entity.NextAction = ItemStore.Read32(items.Record(entity.Id), 14); turn.Phase = data[0x4eb6]; turn.ActivityByte = data[0x4d28]; ReadVitals();
            return activity ? (ushort)1 : (ushort)0;
        }
        ushort Nearby()
        {
            var current = world.World;
            byte[] indices = Enumerable.Range(0, current.Height * 64).Select(i => data[0xce4 + i * 3]).ToArray(); var firstWords = new ushort[256];
            foreach (var pair in current.MapObjects) firstWords[pair.Key] = ItemStore.Word(pair.Value, 0);
            return EntityPeriodicRules.HasActiveObject(new(data[0x4d1d], data[0x4d1c]), current.Width, current.Height, Word(0x4d20), indices, firstWords) ? (ushort)1 : (ushort)0;
        }
        void Event(SchedulerEvent kind, ushort value)
        {
            if (kind == SchedulerEvent.RefreshClock) PublishClock();
            else if (kind == SchedulerEvent.RecoverStamina)
                foreach (var entity in turn.Entities)
                {
                    byte[] raw = items.Record(entity.Id);
                    if (unchecked((short)ItemStore.Word(raw, 2)) < unchecked((short)ItemStore.Word(raw, 4))) ItemStore.Put(raw, 2, unchecked((ushort)(ItemStore.Word(raw, 2) + 1)));
                }
            else if (kind is SchedulerEvent.Spawn or SchedulerEvent.Random) throw new InvalidOperationException("Unexpected fixed-area spawn.");
        }
        var result = SchedulerRules.Advance(turn, calendar, elapsed, stopOnActivity, Act, Nearby, Event,
            () => throw new InvalidOperationException("Unexpected fixed-area spawn RNG."), () => { });
        ItemStore.Put32(data, 0x3cfa, turn.Clock);
        foreach (var entity in entities.Values) ItemStore.Put32(items.Record(entity.Id), 14, entity.NextAction);
        byte[] time = [calendar.Day, calendar.Hour, calendar.TenMinutes, calendar.Minute, calendar.FiveSeconds, calendar.Second, calendar.Fraction]; time.CopyTo(data, 0x4c52);
        ItemStore.Put(data, 0x4cfc, unchecked((ushort)calendar.Health)); ItemStore.Put(data, 0x4d00, unchecked((ushort)calendar.Mana)); data[0x4eb7] = calendar.Flags;
        return result;
    }
}
