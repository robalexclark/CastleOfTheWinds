using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

// Constructor capability is separate from the current metadata connection.
public static class DungeonEntrySelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0];
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Procedural entry evidence is episode-one only.");

        int reads = 0;
        var start = new DateTime(1993, 8, 7, 14, 22, 9);
        var timeZone = StartupClockRules.ParseTimeZone("CET-1CEST");
        var initial = OpeningGameRecovery.Create(image, new byte[] { 45, 45, 45, 45 });
        var store = new ItemStore(initial, image);
        // A clock that advances on every native read: a regenerated level would sample a different seed.
        var levels = new LevelWorld(initial, store, image, readLocalClock: () => start.AddMinutes(reads++), startupTimeZone: timeZone);
        byte[] data = initial.Player.Data;
        data[0x4eb6] = 1; ItemStore.Put32(data, 0x3cfa, 12345678);

        levels.Enter(1, 0);
        levels.Enter(2, 0);
        if (!levels.CanEnter(3, 0)) throw new InvalidDataException("The generated area3 remains guarded.");
        if (!levels.CanEnter(6, 0) || !levels.CanEnter(6, ushort.MaxValue) || levels.CanEnterPlayerRoute(6, 0))
            throw new InvalidDataException("Level6 random construction or the separate level5 stair route differs.");
        foreach (ushort guarded in Enumerable.Range(7, 13).Select(level => (ushort)level))
        {
            if (!levels.CanEnter(guarded, 0) || levels.CanEnterPlayerRoute(guarded, 0) ||
                levels.CanEnter(guarded, ushort.MaxValue) != levels.IsProcedural(guarded))
                throw new InvalidDataException($"Level {guarded} random-entry metadata or explicit route differs.");
        }
        if (levels.CanEnter(21, 0) || levels.CanEnter(21, ushort.MaxValue))
            throw new InvalidDataException("Burned town21 was admitted without its required story presenter.");
        levels.Enter(3, 0);

        if (ItemStore.Word(data, 0x96) != 3) throw new InvalidDataException("Area3 transition did not select the generated level.");
        var sampled = start.AddMinutes(1);
        if (reads != 3 || ItemStore.Read32(data, 0x4e48 + 3 * 4) != StartupClockRules.ToSeed(sampled.Year, sampled.Month, sampled.Day, sampled.Hour, sampled.Minute, sampled.Second, timeZone))
            throw new InvalidDataException("Generated level did not store the native seed using the process TZ value.");
        if (levels.World.Width != 48 || levels.World.Height != 48) throw new InvalidDataException("Area3 dimensions differ from the original metadata.");
        int metadata = 0x3d86 + 3 * 36;
        int entryX = data[metadata + 13], entryY = data[metadata + 12];
        if (entryX == 0 && entryY == 0) throw new InvalidDataException("Area3 entry coordinates were not generated.");
        if (data[0x4d1d] != entryX || data[0x4d1c] != entryY)
            throw new InvalidDataException("Arrival did not use the constructor-updated entry coordinates.");
        if (!levels.CanEnter(4, ushort.MaxValue) || !levels.CanEnter(5, ushort.MaxValue) ||
            levels.CanEnterPlayerRoute(6, 0) || !levels.CanEnterPlayerRoute(6, ushort.MaxValue) ||
            Enumerable.Range(10, 11).Any(level => levels.CanEnterPlayerRoute((ushort)level, 0)))
            throw new InvalidDataException("Generated player entry bypassed the random-entry boundary.");
        if (data[0xce2 + (entryY * 64 + entryX) * 3] != 18)
            throw new InvalidDataException("The area3 up staircase terrain does not match its connection entry.");
        for (int i = 2; i <= 3; i++)
        {
            int connection = metadata + 12 + i * 4;
            if (data[connection] == 0 && data[connection + 1] == 0) throw new InvalidDataException($"Area3 connection {i} was not placed.");
            if (data[connection + 2] != 4) throw new InvalidDataException($"Area3 connection {i} does not lead to the next generated level.");
        }
        ushort registry = ItemStore.Word(data, 0x4eba);
        if (registry == 0 || ItemStore.Word(store.Record(registry), 0) == 0)
            throw new InvalidDataException("Area3 population registered no creatures.");
        ApplicationSaveSelfTest.VerifyGeneratedLevelWorld(levels, store);
        byte[] map = data.AsSpan(0xce2, 0x3000).ToArray();
        int entryHandleCount = levels.ObjectHandles.Count;

        TimedDamageQueue.Insert(data, store, TimedDamageQueue.SlowPointer, new TimedEffect(2, TimedDamageQueue.Damage32, 1, 0, 0));
        TimedDamageQueue.Insert(data, store, TimedDamageQueue.FastPointer, new TimedEffect(3, TimedDamageQueue.Damage32, 2, 0, 0));
        ushort slowHandle = ItemStore.Word(data, TimedDamageQueue.SlowPointer), fastHandle = ItemStore.Word(data, TimedDamageQueue.FastPointer);
        byte[] slowRecord = store.Record(slowHandle), fastRecord = store.Record(fastHandle);
        byte[] slowBefore = slowRecord.ToArray(), fastBefore = fastRecord.ToArray();
        byte[] unsupportedBefore = slowRecord.ToArray(), dataBefore = data.ToArray(); ushort nextHandle = store.NextHandle;
        string cacheBefore = System.Text.Json.JsonSerializer.Serialize(levels.StepCachePayloads);
        foreach (ushort callback in new ushort[] { 31, 120 })
        {
            ItemStore.Put(slowRecord, TimedEffectRules.HeaderBytes + 2, callback);
            unsupportedBefore = slowRecord.ToArray();
            foreach (var (destination, entry) in new (ushort, ushort)[] { (2, 2), (4, 0) })
            {
                levels.RequireCanEnter(destination, entry);
                if (!data.SequenceEqual(dataBefore) || !slowRecord.SequenceEqual(unsupportedBefore) || store.NextHandle != nextHandle ||
                    System.Text.Json.JsonSerializer.Serialize(levels.StepCachePayloads) != cacheBefore)
                    throw new InvalidDataException($"Native type{callback} preflight changed source/cache transition state.");
            }
        }
        ItemStore.Put(slowRecord, TimedEffectRules.HeaderBytes + 2, 124);
        unsupportedBefore = slowRecord.ToArray();
        foreach (var (destination, entry) in new (ushort, ushort)[] { (2, 2), (4, 0) })
        {
            bool unsupportedEffectRefused = false;
            try { levels.RequireCanEnter(destination, entry); } catch (NotSupportedException) { unsupportedEffectRefused = true; }
            if (!unsupportedEffectRefused || !data.SequenceEqual(dataBefore) || !slowRecord.SequenceEqual(unsupportedBefore) || store.NextHandle != nextHandle ||
                System.Text.Json.JsonSerializer.Serialize(levels.StepCachePayloads) != cacheBefore)
                throw new InvalidDataException("Unsupported global timed damage did not refuse before source/cache transition mutation.");
        }
        slowBefore.CopyTo(slowRecord, 0);
        if (!levels.CanEnter(2, 2)) throw new InvalidDataException("Recovered slow/fast poison lists blocked a cached level transition.");

        // Leaving and revisiting must restore the cached level rather than regenerate it.
        levels.Enter(2, 2);
        if (ItemStore.Word(data, TimedDamageQueue.SlowPointer) != slowHandle || ItemStore.Word(data, TimedDamageQueue.FastPointer) != fastHandle ||
            !store.Record(slowHandle).AsSpan().SequenceEqual(slowBefore) || !store.Record(fastHandle).AsSpan().SequenceEqual(fastBefore))
            throw new InvalidDataException("Global poison lists changed while leaving the generated level.");
        if (ItemStore.Word(data, 0x96) != 2 || data[0x4d1d] != 29 || data[0x4d1c] != 3)
            throw new InvalidDataException("The return to the second area did not restore its original entry.");
        levels.Enter(3, 0);
        if (ItemStore.Word(data, TimedDamageQueue.SlowPointer) != slowHandle || ItemStore.Word(data, TimedDamageQueue.FastPointer) != fastHandle ||
            !store.Record(slowHandle).AsSpan().SequenceEqual(slowBefore) || !store.Record(fastHandle).AsSpan().SequenceEqual(fastBefore))
            throw new InvalidDataException("Global poison lists changed while restoring the generated level.");
        if (!map.AsSpan().SequenceEqual(data.AsSpan(0xce2, 0x3000)))
            throw new InvalidDataException("The revisited generated level differs from its cached construction.");
        if (levels.ObjectHandles.Count != entryHandleCount)
            throw new InvalidDataException("The revisited generated level changed its object handles.");
        if (data[0x4d1d] != entryX || data[0x4d1c] != entryY)
            throw new InvalidDataException("The revisited generated level did not restore the staircase arrival.");

        for (ushort level = 3; level < 6; level++)
        {
            int sourceMetadata = 0x3d86 + level * 36;
            int downConnection = sourceMetadata + 12 + 2 * 4;
            if (data[downConnection + 2] != level + 1)
                throw new InvalidDataException($"Level {level} down staircase does not lead to level {level + 1}.");
            int downCell = 0xce2 + (data[downConnection] * 64 + data[downConnection + 1]) * 3;
            if (data[downCell] != 19) throw new InvalidDataException($"Level {level} connection is not on a down staircase.");

            ushort destination = data[downConnection + 2], destinationEntry = data[downConnection + 3];
            if (!levels.CanEnter(destination, destinationEntry)) throw new InvalidDataException($"Generated level {destination} remains guarded.");
            if (destination == 6)
            {
                if (!levels.CanEnterPlayerRoute(6, destinationEntry))
                    throw new InvalidDataException("Recorded level5 stair entry to level6 is guarded.");
                byte[] beforeWrongEntry = data.ToArray(); string? wrongEntryRefusal = null;
                try { levels.RequirePlayerRoute(6, 2); } catch (NotSupportedException error) { wrongEntryRefusal = error.Message; }
                if (wrongEntryRefusal != "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." ||
                    !data.SequenceEqual(beforeWrongEntry) || levels.CanEnterPlayerRoute(6, 2))
                    throw new InvalidDataException("Level6 admitted an unrecorded player entry.");
                levels.RequirePlayerRoute(destination, destinationEntry);
                levels.Enter(destination, destinationEntry);
            }
            else
            {
                if (!levels.CanEnterPlayerRoute(destination, destinationEntry))
                    throw new InvalidDataException($"Recorded player stair entry to generated level {destination} is guarded.");
                levels.RequirePlayerRoute(destination, destinationEntry);
                levels.Enter(destination, destinationEntry);
            }

            int destinationMetadata = 0x3d86 + destination * 36;
            int upEntry = destinationMetadata + 12 + destinationEntry * 4;
            int arrivalCell = 0xce2 + (data[upEntry] * 64 + data[upEntry + 1]) * 3;
            if (ItemStore.Word(data, 0x96) != destination || data[0x4d1d] != data[upEntry + 1] || data[0x4d1c] != data[upEntry] ||
                data[arrivalCell] != 18 || levels.World.Width != data[destinationMetadata + 11] || levels.World.Height != data[destinationMetadata + 10])
                throw new InvalidDataException($"Level {destination} entry {destinationEntry}: expected ({data[upEntry + 1]},{data[upEntry]}) on terrain18; got level {ItemStore.Word(data, 0x96)} at ({data[0x4d1d]},{data[0x4d1c]}) on terrain {data[arrivalCell]}.");

            ushort currentRegistry = ItemStore.Word(data, 0x4eba);
            if (currentRegistry == 0 || ItemStore.Word(store.Record(currentRegistry), 0) == 0)
                throw new InvalidDataException($"Level {destination} population registered no creatures.");
            if (destination < 6)
            {
                for (int i = 2; i <= 3; i++)
                {
                    int next = destinationMetadata + 12 + i * 4;
                    int cell = 0xce2 + (data[next] * 64 + data[next + 1]) * 3;
                    if (data[cell] != 19 || data[next + 2] != destination + 1)
                        throw new InvalidDataException($"Level {destination} down connection {i} is incomplete.");
                }
            }
            else if (Enumerable.Range(0, levels.World.Height * 64).Any(i => data[0xce2 + i * 3] == 19) ||
                Enumerable.Range(0, 2).Any(i => data[0xce2 + (data[destinationMetadata + 12 + i * 4] * 64 + data[destinationMetadata + 13 + i * 4]) * 3] != 18))
                throw new InvalidDataException("Level6 must have two up stairs and no down stairs.");
        }
        byte[] level6Map = data.AsSpan(0xce2, 0x3000).ToArray();
        int level6Metadata = 0x3d86 + 6 * 36;
        int level5Metadata = 0x3d86 + 5 * 36;
        byte level6Entry = data[level5Metadata + 12 + 2 * 4 + 3];
        byte[] level5Entries = [data[level6Metadata + 12 + 3], data[level6Metadata + 12 + 4 + 3]];
        if (ItemStore.Word(data, 0x96) != 6 || level5Entries.Any(entry => entry is not (2 or 3) || !levels.CanEnterPlayerRoute(5, entry)) ||
            !levels.CanEnterPlayerRoute(6, ushort.MaxValue))
            throw new InvalidDataException("Level6's recorded-entry route or level5 return stairs changed.");
        if (data[level6Metadata + 12 + 2] != 5 || data[level6Metadata + 12 + 4 + 2] != 5)
            throw new InvalidDataException("Level6's two up stairs no longer connect to cached level5.");
        foreach (byte level5Entry in level5Entries)
        {
            levels.RequirePlayerRoute(5, level5Entry);
            levels.Enter(5, level5Entry);
            if (ItemStore.Word(data, 0x96) != 5 || !levels.CanEnterPlayerRoute(6, level6Entry))
                throw new InvalidDataException("Level6 return did not restore level5 and its recorded public entry.");
            levels.RequirePlayerRoute(6, level6Entry);
            levels.Enter(6, level6Entry);
            if (ItemStore.Word(data, 0x96) != 6 || !level6Map.AsSpan().SequenceEqual(data.AsSpan(0xce2, 0x3000)))
                throw new InvalidDataException("Returning through level5 regenerated the cached level6 floor.");
        }
        byte[] level6RandomGuard = data.ToArray(); string? level6RandomRefusal = null;
        try { levels.RequirePlayerRoute(6, ushort.MaxValue); } catch (NotSupportedException error) { level6RandomRefusal = error.Message; }
        if (level6RandomRefusal is not null || !data.SequenceEqual(level6RandomGuard))
            throw new InvalidDataException("Random level6 arrival preflight failed or mutated the current floor.");
        CheckExplicitEntryFailureRollback(levels, store, data);
        WorldScheduler.RequireSupported(levels, store);
        foreach (ushort guarded in Enumerable.Range(7, 14).Select(level => (ushort)level))
            if (!levels.CanEnter(guarded, 0) || levels.CanEnterPlayerRoute(guarded, 0) ||
                levels.CanEnter(guarded, ushort.MaxValue) != levels.IsProcedural(guarded))
                throw new InvalidDataException($"Level6 random-entry metadata or explicit connection to {guarded} differs.");
        if (levels.CanEnterPlayerRoute(20, 0))
            throw new InvalidDataException("Level20 admitted a player route from level3.");
        int trapCell = Enumerable.Range(0, levels.World.Height * 64).Select(i => 0xce2 + i * 3).FirstOrDefault(offset =>
            data[offset] == 34 && data[offset + 2] != 0 && (levels.World.MapObjects[data[offset + 2]][4] & 0x7f) is >= 1 and <= 10);
        if (trapCell == 0) throw new InvalidDataException("Level6 generated no native trap slot for the trapdoor boundary check.");
        byte trapIndex = data[trapCell + 2]; int trapPosition = (trapCell - 0xce2) / 3;
        data[0x4d1c] = (byte)(trapPosition / 64); data[0x4d1d] = (byte)(trapPosition % 64);
        byte[] trapRecord = levels.World.MapObjects[trapIndex]; trapRecord[4] = (byte)((trapRecord[4] & 0x80) | 11);
        ItemStore.Put32(data, 0x4eb2, 0);
        byte[] guardedData = data.ToArray(); var guardedObjects = levels.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var guardedItems = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); ushort guardedNextHandle = store.NextHandle; string? trapdoorRefusal = null;
        try { levels.TriggerTrap(trapIndex); } catch (NotSupportedException error) { trapdoorRefusal = error.Message; }
        if (trapdoorRefusal != "Trap dispatch 1088:0b70 needs its effect, storage or destination operation recovered." ||
            !data.SequenceEqual(guardedData) || store.NextHandle != guardedNextHandle ||
            guardedObjects.Any(pair => !levels.World.MapObjects.TryGetValue(pair.Key, out var current) || !current.SequenceEqual(pair.Value)) ||
            guardedItems.Any(pair => !store.Records.TryGetValue(pair.Key, out var current) || !current.SequenceEqual(pair.Value)))
            throw new InvalidDataException("Unconnected native kind11 destination did not refuse before mutation.");

        // Prove the cache comparison above is not vacuous: a later clock yields a different generation.
        int laterReads = 0;
        var later = OpeningGameRecovery.Create(image, new byte[] { 45, 45, 45, 45 });
        var laterStore = new ItemStore(later, image);
        var laterLevels = new LevelWorld(later, laterStore, image, readLocalClock: () => start.AddDays(3).AddMinutes(laterReads++));
        later.Player.Data[0x4eb6] = 1; ItemStore.Put32(later.Player.Data, 0x3cfa, 12345678);
        laterLevels.Enter(1, 0); laterLevels.Enter(2, 0); laterLevels.Enter(3, 0);
        if (map.AsSpan().SequenceEqual(later.Player.Data.AsSpan(0xce2, 0x3000)))
            throw new InvalidDataException("Distinct sampled seeds produced an identical generated level.");

        Console.WriteLine("PASS dungeon entry: stairs reach levels3–6, procedural random arrivals preflight, wrong explicit links and unsupported fixed trap destinations refuse atomically.");
    }
    static void CheckExplicitEntryFailureRollback(LevelWorld levels, ItemStore store, byte[] data)
    {
        var original = System.Text.Json.JsonSerializer.SerializeToElement(levels.StepCachePayloads);
        var memory = original.GetProperty("memory").EnumerateObject().ToDictionary(pair => byte.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        var disk = original.GetProperty("disk").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        ushort nextMemory = original.GetProperty("nextCacheHandle").GetUInt16(), nextDisk = original.GetProperty("nextDiskCacheToken").GetUInt16();
        byte[] originalData = data.ToArray();
        foreach (bool diskCache in new[] { false, true })
        {
            var preparedMemory = memory.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var preparedDisk = disk.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            byte[] zeroClock = preparedMemory[5]; Array.Clear(zeroClock, 0, 4);
            if (diskCache)
            {
                preparedMemory.Remove(5); preparedDisk.Add(nextDisk, zeroClock);
                ItemStore.Put(data, 0x3d8c + 5 * 36, 0); ItemStore.Put(data, 0x3d8e + 5 * 36, nextDisk);
            }
            var tested = new LevelWorld(levels.World, store, levels.Image, levels.ObjectHandles,
                readLocalClock: () => new DateTime(1993, 8, 7, 14, 22, 9));
            tested.RestoreStepCachePayloads(preparedMemory, preparedDisk, nextMemory, diskCache ? checked((ushort)(nextDisk + 1)) : nextDisk);
            byte[] before = data.ToArray(); var world = tested.World; ushort next = store.NextHandle;
            var records = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            string payloads = System.Text.Json.JsonSerializer.Serialize(tested.StepCachePayloads);
            bool refused = false; int draws = 0;
            var trace = OriginalRandomRules.Trace;
            try
            {
                OriginalRandomRules.Trace = (_, _, _) => draws++;
                try { tested.Enter(5, 0); }
                catch (NotSupportedException error) when (error.Message.Contains("no unused exit", StringComparison.Ordinal)) { refused = true; }
            }
            finally { OriginalRandomRules.Trace = trace; }
            if (!refused || draws != 0 || !tested.CanEnter(5, 0) || !data.SequenceEqual(before) || !ReferenceEquals(tested.World, world) || store.NextHandle != next ||
                System.Text.Json.JsonSerializer.Serialize(tested.StepCachePayloads) != payloads || records.Count != store.Records.Count ||
                records.Any(pair => !store.Records.TryGetValue(pair.Key, out var current) || !current.SequenceEqual(pair.Value)))
                throw new InvalidDataException("Direct explicit entry retained changes after native1050:0f16 nonterminating room-exit refusal.");
            originalData.CopyTo(data, 0);
        }
        byte[] invalidBefore = data.ToArray(); string invalidCaches = System.Text.Json.JsonSerializer.Serialize(levels.StepCachePayloads);
        bool invalidRefused = false;
        try { levels.Enter(5, 6); } catch (ArgumentOutOfRangeException) { invalidRefused = true; }
        if (!invalidRefused || levels.CanEnter(5, 6) || levels.CanEnterPlayerRoute(5, 6) || !data.SequenceEqual(invalidBefore) ||
            System.Text.Json.JsonSerializer.Serialize(levels.StepCachePayloads) != invalidCaches)
            throw new InvalidDataException("Invalid explicit entry6 was admitted or mutated transition state.");
    }
}
