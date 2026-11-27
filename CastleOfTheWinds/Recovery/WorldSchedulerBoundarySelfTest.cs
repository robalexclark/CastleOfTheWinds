using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class WorldSchedulerBoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0]);
        byte[] data = world.Player.Data; data[0x4d28] = 17; byte[] initial = data.ToArray();
        var records = items.Records.ToDictionary(p => p.Key, p => p.Value.ToArray()); int checks = 0;
        foreach (int offset in new[] { 0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e, 0x4c53 })
        {
            initial.CopyTo(data, 0);
            if (offset == 0x4c53) data[offset] = 255; else ItemStore.Put(data, offset, 1);
            // Type0 is a native no-op in both queues; unresolved callbacks remain the refusal controls.
            if (offset == 0x4e1e) { ItemStore.Put(data, 0x4e20, 105); ItemStore.Put(data, 0x4e22, 36); }
            if (offset == 0x4de0) ItemStore.Put(data, 0x4de2, 0x7f);
            byte[] before = data.ToArray(); bool rejected = false;
            try { levels.AdvanceTurns(25); } catch (NotSupportedException) { rejected = true; } catch (ArgumentOutOfRangeException) { rejected = true; } catch (InvalidDataException) when (offset == 0x4ce6) { rejected = true; }
            if (!rejected || !data.SequenceEqual(before) || records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
                throw new InvalidDataException($"Rejected scheduler state at {offset:x} mutated clock, penalty, data or ownership.");
            checks++;
        }
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4e1e, 1);
        uint clock = ItemStore.Read32(data, 0x3cfa);
        levels.AdvanceTurns(25);
        if (ItemStore.Read32(data, 0x3cfa) != clock + 25 || ItemStore.Word(data, 0x4e1e) != 1 || ItemStore.Word(data, 0x4e20) != 0 ||
            records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Native duration1/type0 no-op scheduler state was not accepted without changing its queue/ownership.");
        initial.CopyTo(data,0); ItemStore.Put(data,0x4e1e,1); ItemStore.Put(data,0x4e20,105);
        clock=ItemStore.Read32(data,0x3cfa); levels.AdvanceTurns(25);
        if(ItemStore.Read32(data,0x3cfa)!=clock+25||ItemStore.Word(data,0x4e1e)!=1||ItemStore.Word(data,0x4e22)!=0||
            records.Count!=items.Records.Count||records.Any(p=>!p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Recovered105/0 scheduler preflight changed its unexpired queue or ownership.");
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 105); ItemStore.Put(data, 0x4e22, 32);
        clock = ItemStore.Read32(data, 0x3cfa); levels.AdvanceTurns(25);
        if (ItemStore.Read32(data, 0x3cfa) != clock + 25 || ItemStore.Word(data, 0x4e1e) != 1 || ItemStore.Word(data, 0x4e22) != 32 ||
            records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Unexpired Create Traps callback changed its queue or ownership.");
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 105); ItemStore.Put(data, 0x4e22, 31);
        clock = ItemStore.Read32(data, 0x3cfa); levels.AdvanceTurns(25);
        if (ItemStore.Read32(data, 0x3cfa) != clock + 25 || ItemStore.Word(data, 0x4e1e) != 1 || ItemStore.Word(data, 0x4e22) != 31 ||
            records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Unexpired target callback changed its queue or ownership.");
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4de0, 10); ItemStore.Put(data, 0x4de2, 0xa6); ItemStore.Put(data, 0x4de4, 0x1234); ItemStore.Put(data, 0x4de6, 1);
        byte[] malformed = data.ToArray(); bool rejectedTuple = false;
        try { levels.AdvanceTurns(6000); } catch (NotSupportedException error) when (error.Message.Contains("world-effect callback", StringComparison.Ordinal)) { rejectedTuple = true; }
        if (!rejectedTuple || !data.SequenceEqual(malformed) || records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException("Unsupported world-effect tuple was not refused before mutation.");
        checks++;
        var unsupportedQueue = TimedEffectRules.Insert(TimedEffectRules.Create(), new TimedEffect(1, 0x21, 0, 0, 0));
        ushort unsupportedHandle = items.Allocate(unsupportedQueue);
        ItemStore.Put(data, 0x504, unsupportedHandle);
        byte[] unsupportedQueueBefore = data.ToArray();
        TimedDamageQueue.RequireSupported(data, items);
        if (!data.SequenceEqual(unsupportedQueueBefore) || !items.Record(unsupportedHandle).SequenceEqual(unsupportedQueue))
            throw new InvalidDataException("Native timed callback0x21 epilogue preflight changed state.");
        bool legacyRefused = false;
        try { TimedDamageQueue.RequireSupported(data, items, 0x504, 0x506); }
        catch (NotSupportedException) { legacyRefused = true; }
        if (!legacyRefused) throw new InvalidDataException("The Episode II arbitrary-pointer timed-list contract was widened.");
        // Preserve both recovered callbacks as positive controls; unknown callbacks still refuse atomically.
        ItemStore.Put(items.Record(unsupportedHandle), 6, 120);
        TimedDamageQueue.RequireSupported(data, items);
        ItemStore.Put(items.Record(unsupportedHandle), 6, 105); ItemStore.Put(items.Record(unsupportedHandle), 8, 25);
        TimedDamageQueue.RequireSupported(data, items);
        legacyRefused = false;
        try { TimedDamageQueue.RequireSupported(data, items, 0x504, 0x506); }
        catch (NotSupportedException) { legacyRefused = true; }
        if (!legacyRefused) throw new InvalidDataException("Episode II admitted Episode I timed Teleport.");
        ItemStore.Put(items.Record(unsupportedHandle), 6, 124);
        unsupportedQueue = items.Record(unsupportedHandle).ToArray();
        bool rejectedTimedQueue = false;
        try { TimedDamageQueue.RequireSupported(data, items); }
        catch (NotSupportedException error) when (error.Message.Contains("timed effect needs additional effect integration", StringComparison.Ordinal)) { rejectedTimedQueue = true; }
        if (!rejectedTimedQueue || !data.SequenceEqual(unsupportedQueueBefore) || !items.Record(unsupportedHandle).SequenceEqual(unsupportedQueue))
            throw new InvalidDataException("Unsupported timed effect was not refused without mutating its queue.");
        items.Free(unsupportedHandle); ItemStore.Put(data, 0x504, 0);
        checks++;
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 105); ItemStore.Put(data, 0x4e22, 25);
        byte[] teleportBefore = data.ToArray(); bool unownedRefused = false;
        try { PlayerExpiryQueue.Advance(data, items, games[0], 1); }
        catch (NotSupportedException error) when (error.Message.Contains("Teleport requires an active level handler", StringComparison.Ordinal)) { unownedRefused = true; }
        if (!unownedRefused || !data.SequenceEqual(teleportBefore)) throw new InvalidDataException("Unowned player Teleport did not refuse atomically.");
        initial.CopyTo(data, 0); ItemStore.Put(data, 0x4154, 1); byte[] zeroBefore = data.ToArray();
        if (!levels.AdvanceTurns(0).NativeResult || !data.SequenceEqual(zeroBefore)) throw new InvalidDataException("Zero-time scheduler call changed state.");
        CheckCreatureAdmission(games[0], 1, true);
        CheckCreatureAdmission(games[0], 44, true);
        CheckCreatureAdmission(games[0], 74, true);
        CheckAllCreatureAttackDescriptors(games[0]);
        Console.WriteLine($"PASS world scheduler boundaries: {checks} unsupported effect/invalid expiry storage/debuff/calendar rejections preserve data/ownership; all51 original creature templates and their attack descriptors are enumerated; zero time is a no-op.");
    }

    static void CheckAllCreatureAttackDescriptors(NeImage image)
    {
        byte[] data = OpeningGameRecovery.Create(image, [45, 45, 45, 45]).Player.Data;
        var templates = EntityDataRecovery.ReadTemplates(image);
        if (templates.Count != 51) throw new InvalidDataException("Expected all51 original creature templates.");
        foreach (var (species, entity) in templates)
            try { EntityMeleeActions.RequireSupported(data, entity, image); }
            catch (NotSupportedException error)
            {
                throw new InvalidDataException($"Original species{species} attack descriptor is not generally admitted: {error.Message}", error);
            }
    }

    static void CheckCreatureAdmission(NeImage image, byte species, bool expected)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); var items = new ItemStore(world, image);
        byte[] entity = EntityDataRecovery.ReadTemplates(image)[species].ToArray();
        ushort actor = items.Allocate(entity); ItemStore.Put(entity, 28, actor); items.RegisterEntity(actor);
        if (species == 1 && !Enumerable.Range(0, entity[18]).Any(i => (entity[35 + i * 4] & 1) != 0))
            throw new InvalidDataException("Species1 fixture no longer has its native odd-kind descriptor.");
        var levels = new LevelWorld(world, items, image);
        byte[] data = world.Player.Data.ToArray(); var records = items.Records.ToDictionary(p => p.Key, p => p.Value.ToArray());
        bool accepted = true; string? refusal = null;
        try { WorldScheduler.RequireSupported(levels, items); }
        catch (NotSupportedException error) { accepted = false; refusal = error.Message; }
        if (accepted != expected || !data.SequenceEqual(world.Player.Data) || records.Count != items.Records.Count || records.Any(p => !p.Value.SequenceEqual(items.Record(p.Key))))
            throw new InvalidDataException($"Species{species} scheduler admission or read-only boundary differs.");
        if (!expected && string.IsNullOrWhiteSpace(refusal)) throw new InvalidDataException($"Species{species} did not explain its unrecovered path.");
    }
}
