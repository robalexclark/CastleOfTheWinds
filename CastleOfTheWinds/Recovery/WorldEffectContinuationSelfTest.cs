using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class WorldEffectContinuationSelfTest
{
    public static void Run(NeImage[] games)
    {
        CheckUnownedCreateTraps(games[0]);
        CheckPlayerTargetExpiry(games[0]);
        CheckMerchantPlayerTargetExpiry(games[0]);
        CheckTimedListSelectors(games[0]);
        CheckPendingTeleportPersistence(games[0]);
        CheckItemSelectors(games[0]);
        CheckAttackSelectors(games[0]);
        CheckRestSearchRollback(games[0]);
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var items = new ItemStore(world, games[0]);
        var levels = new LevelWorld(world, items, games[0]);
        byte[] data = world.Player.Data;
        StartingSpellRecovery.ReadTable(games[0]).CopyTo(data, 0x63a);
        for (int index = 0; index < 10; index++) ItemStore.Put(data, 0x81c + index * 2, 0xffff);
        ItemStore.Put(data, 0x4d04, 1); ItemStore.Put32(data, 0x4d06, 0);
        data[0x4c57] = 4; data[0x4c58] = 9;
        ItemStore.Put(data, 0x4de0, 1); ItemStore.Put(data, 0x4de2, 0x67);

        var interrupted = levels.AdvanceTurns(600);
        if (interrupted.NativeResult || !levels.HasSpellChoice || levels.PendingSpellLevel != 2 || levels.PendingSpellChoices.Count == 0 ||
            data[0x4c57] != 4 || data[0x4c56] != 0)
            throw new InvalidDataException($"World expiry did not suspend at the pending level-up choice boundary: pending {levels.HasSpellChoice}, level {levels.PendingSpellLevel}, choices {levels.PendingSpellChoices.Count}, second {data[0x4c57]}, fiveSeconds {data[0x4c56]}, worldEffect {ItemStore.Word(data, 0x4de0)}:{ItemStore.Word(data, 0x4de2)}, level {ItemStore.Word(data, 0x4d04)}, experience {ItemStore.Read32(data, 0x4d06)}.");
        levels.ChooseLevelUpSpell(levels.PendingSpellChoices[0]);
        if (levels.HasSpellChoice || ItemStore.Word(data, 0x4d04) != 2 || data[0x4c57] != 4 || data[0x4c56] != 0)
            throw new InvalidDataException("Choosing a level-up spell did not resume and finish the calendar phases.");
        Console.WriteLine("PASS world-effect progression continuation: spell choice resumes world expiry and the remaining calendar phases.");
    }
    static void CheckMerchantPlayerTargetExpiry(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider:new OpeningCastingSelfTest.CastingClock());
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
        {
            var prepared = new OpeningGameSession(image, [45,45,45,45], timeProvider:new OpeningCastingSelfTest.CastingClock());
            ItemStore.Put(prepared.Data, 0x4e1e, 1); ItemStore.Put(prepared.Data, 0x4e20, 105); ItemStore.Put(prepared.Data, 0x4e22, 3);
            prepared.Data[0x4c56] = 10; prepared.Data[0x4c57] = 0; prepared.Data[0x4c58] = 0;
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, "merchant-player-target.sav"), prepared.EncodeApplicationSave());
        }
        foreach (ushort action in new ushort[] { 6, 7, 7 }) session.MovePlayerInput(action);
        var shop = session.Snapshot();
        var purchase = shop.Merchant?.Stock.FirstOrDefault(item => item.Price > 0 && item.Price <= shop.Wallet)
            ?? throw new InvalidDataException("Prepared merchant has no affordable item.");
        ItemStore.Put(session.Data, 0x4e1e, 1); ItemStore.Put(session.Data, 0x4e20, 105); ItemStore.Put(session.Data, 0x4e22, 3);
        session.Data[0x4c56] = 11; session.Data[0x4c57] = 4; session.Data[0x4c58] = 0;
        session.Buy(purchase.Handle);
        var result = session.ResolvePurchase(true);
        if (result.Merchant is not null || result.Casting is not { Phase: "target", SpellIndex: 3 } target)
            throw new InvalidDataException("Player-expiry target did not close the merchant and publish Magic Arrow.");
        if (session.CancelTarget(target.Id).Casting is not null)
            throw new InvalidDataException("Merchant player-expiry target could not be cancelled.");
    }

    static void CheckPlayerTargetExpiry(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider:new OpeningCastingSelfTest.CastingClock());
        ItemStore.Put(session.Data, 0x4e1e, 1); ItemStore.Put(session.Data, 0x4e20, 105); ItemStore.Put(session.Data, 0x4e22, 3);
        session.Data[0x4c56] = 11; session.Data[0x4c57] = 4; session.Data[0x4c58] = 0;
        var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider:new OpeningCastingSelfTest.CastingClock());
        var result = restored.MovePlayerInput(40);
        if (result.Casting is not { Phase: "target", SpellIndex: 3 } target)
            throw new InvalidDataException("Player-expiry Magic Arrow did not publish its target after save/load and Wait.");
        var cancelled = restored.CancelTarget(target.Id);
        if (cancelled.Casting is not null)
            throw new InvalidDataException("Player-expiry target could not be cancelled.");
    }

    static void CheckUnownedCreateTraps(NeImage image)
    {
        var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var items = new ItemStore(world, image);
        byte[] data = world.Player.Data;
        ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 105); ItemStore.Put(data, 0x4e22, 32);
        byte[] before = data.ToArray();
        var records = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { PlayerExpiryQueue.Advance(data, items, image, 1); }
        catch (NotSupportedException error) when (error.Message.Contains("Create Traps requires an active level handler", StringComparison.Ordinal)) { refused = true; }
        if (!refused || !before.SequenceEqual(data) || records.Count != items.Records.Count ||
            records.Any(pair => !pair.Value.AsSpan().SequenceEqual(items.Record(pair.Key))))
            throw new InvalidDataException("Unowned player-expiry Create Traps changed state before refusing.");
        ItemStore.Put(data, 0x4e22, 31); before = data.ToArray(); refused = false;
        try { PlayerExpiryQueue.Advance(data, items, image, 1); }
        catch (NotSupportedException error) when (error.Message.Contains("target spell requires its active level handler", StringComparison.Ordinal)) { refused = true; }
        if (!refused || !before.SequenceEqual(data) || records.Count != items.Records.Count ||
            records.Any(pair => !pair.Value.AsSpan().SequenceEqual(items.Record(pair.Key))))
            throw new InvalidDataException("Unowned player-expiry target changed state before refusing.");
    }

    static void CheckPendingTeleportPersistence(NeImage image)
    {
        foreach (ushort pointer in new ushort[] { 0x4de0, 0x4e1e, 0x504, 0x506 })
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock());
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            new byte[] { 11,4,9 }.CopyTo(session.Data.Slice(0x4c56,3));
            if (pointer is 0x4de0 or 0x4e1e)
            {
                ItemStore.Put(session.Data,pointer,1); ItemStore.Put(session.Data,pointer+2,105); ItemStore.Put(session.Data,pointer+4,25);
            }
            else ItemStore.Put(session.Data,pointer,items.Allocate(TimedEffectRules.Write([new(1,105,25,0,0)],1)));
            byte[] saved = session.EncodeApplicationSave();
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $"pending-teleport-{pointer:x}.sav"),saved);
            var restored = OpeningGameSession.RestoreApplicationSave(image,saved,timeProvider:new OpeningCastingSelfTest.CastingClock());
            ushort handle = ItemStore.Word(restored.Data,pointer);
            ushort index = pointer is 0x4de0 or 0x4e1e ? ItemStore.Word(restored.Data,pointer+4) : ItemStore.Word(restored.ItemRecords[handle],8);
            if (pointer == 0x4de0)
            {
                if (index != 24) throw new InvalidDataException("Native2e8c world parameter low-bit alias was not retained.");
                continue;
            }
            if (index != 25) throw new InvalidDataException("Pending Teleport index changed during player/timed save restore.");
            var completed = restored.MovePlayerInput(40);
            if (ItemStore.Word(restored.Data,pointer) != 0 || completed.Casting is not null)
                throw new InvalidDataException("Restored pending Teleport did not complete through an ordinary Wait.");
        }
    }

    static void CheckTimedListSelectors(NeImage image)
    {
        foreach (ushort pointer in new ushort[] { 0x504, 0x506 })
        foreach (ushort index in new ushort[] { 10, 17 })
        foreach (bool select in new[] { false, true })
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock());
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            ushort weapon = ItemStore.Word(session.ItemRecords[ItemStore.Word(session.Data, 0x4dea)], 53);
            session.ItemRecords[weapon][9] = index == 10 ? (byte)(session.ItemRecords[weapon][9] & 254) : (byte)((session.ItemRecords[weapon][9] & 248) | 5);
            new byte[] { 11,4,9 }.CopyTo(session.Data.Slice(0x4c56, 3));
            ushort handle = items.Allocate(TimedEffectRules.Write([new(1,105,index,0,0)], 1));
            ItemStore.Put(session.Data, pointer, handle);
            byte[] prepared = session.EncodeApplicationSave();
            if (!select && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $"timed-list-{pointer:x}-{index}.sav"), prepared);
            var pending = session.MovePlayerInput(40);
            if (pending.Casting is not { Phase: "item-selection" } selector || ItemStore.Word(session.ItemRecords[handle],4) != 1 ||
                ItemStore.Word(session.Data,pointer) != handle || session.Data[0x4c56] != (pointer == 0x506 ? 11 : 0))
                throw new InvalidDataException("Timed-list selector did not pause before native duration decrement and calendar carry.");
            var targets = index == 10 ? pending.IdentifyTargets : pending.RemoveCurseTargets;
            var completed = index == 10 ? session.SelectIdentifyItem(selector.Id, select ? targets![0].Handle : null) :
                session.SelectRemoveCurseItem(selector.Id, select ? targets![0].Handle : null);
            if (completed.Casting is not null || ItemStore.Word(session.Data,pointer) != 0 || session.ItemRecords.ContainsKey(handle))
                throw new InvalidDataException("Timed-list completion did not release the final row and continue its calendar.");
            if (!select && index == 10)
            {
                var retry = OpeningGameSession.RestoreApplicationSave(image, prepared, timeProvider: new OpeningCastingSelfTest.CastingClock());
                ItemStore.Put(retry.Data, 0x32c, 80);
                string before = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(retry));
                bool refused = false;
                try { retry.MovePlayerInput(40); }
                catch (NotSupportedException error) { refused = error.Message.Contains("Queued action", StringComparison.Ordinal); }
                if (!refused || System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) != before)
                    throw new InvalidDataException("Existing queued caller refusal did not preserve the timed-list input.");
                retry = OpeningGameSession.RestoreApplicationSave(image, prepared, timeProvider: new OpeningCastingSelfTest.CastingClock());
                before = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(retry));
                var paused = retry.MovePlayerInput(40);
                var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(retry)!;
                levels.AfterEffectSelector(() => throw new NotSupportedException("Unowned0618 test caller."));
                refused = false;
                try { retry.SelectIdentifyItem(paused.Casting!.Id, null); }
                catch (NotSupportedException error) { refused = error.Message == "Unowned0618 test caller."; }
                if (!refused || System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) != before)
                    throw new InvalidDataException("Timed-list late caller refusal did not restore list cursor, heap and original command state.");
                var restarted = retry.MovePlayerInput(40);
                var finished = retry.SelectIdentifyItem(restarted.Casting!.Id, null);
                if (finished.Casting is not null || ItemStore.Word(retry.Data, pointer) != 0)
                    throw new InvalidDataException("Timed-list retry retained a stale cursor after rollback.");
            }
        }
    }

    static void CheckAttackSelectors(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/default-creature-scheduler-episode-1.json.gz"));
        using var file = File.OpenRead(path);
        using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var document = System.Text.Json.JsonDocument.Parse(input);
        if (document.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Attack preparation source differs.");
        var source = document.RootElement.GetProperty("traces")[0].GetProperty("before");
        foreach (bool lethal in new[] { false, true })
        foreach (bool player in new[] { false, true })
        foreach (ushort index in new ushort[] { 10, 17 })
        foreach (bool select in new[] { false, true })
        {
            byte[] data = Convert.FromHexString(source.GetProperty("data").GetString()!);
            var records = source.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            byte[] roster = records[ItemStore.Word(data, 0x4eba)];
            for (int row = 0; row < ItemStore.Word(roster, 0); row++)
            {
                byte[] creature = records[ItemStore.Word(roster, 4 + row * 2)];
                ItemStore.Put32(creature, 14, unchecked(ItemStore.Read32(data, 0x3cfa) + 100000));
                // The old scheduler capture omits these inventory allocations; prepare complete empty ownership.
                ushort loot = ItemStore.Word(creature, 8);
                if (loot != 0 && !records.ContainsKey(loot)) ItemStore.Put(creature, 8, 0);
            }
            int cell = 0xce2 + (data[0x4d1c] * 64 + data[0x4d1d] - 1) * 3;
            byte objectIndex = data[cell + 2]; ushort actor = ItemStore.Word(records[ItemStore.Word(data, 0x4960 + objectIndex * 2)], 0);
            ItemStore.Put(records[actor], 2, lethal ? (ushort)1 : ItemStore.Word(records[actor], 4));
            ItemStore.Put(data, 0x4d04, 20); ItemStore.Put(data, 0x4d10, 1000);
            ItemStore.Put(data, 0x5ae, ushort.MaxValue); ItemStore.Put(data, 0xb6, 0); data[0x4eb6] = 1;
            for (int level = 0; level < 22; level++) { ItemStore.Put(data, 0x3d8c + level * 36, 0); ItemStore.Put(data, 0x3d8e + level * 36, 0); }
            foreach (int current in new[] { 0x4e1e, 0x4de0 }) data.AsSpan(current, 10).Clear();
            ItemStore.Put(data, 0x4ce6, 0); ItemStore.Put(data, 0x4154, 0);
            new byte[] { 11,4,9 }.CopyTo(data, 0x4c56);
            int effect = player ? 0x4e1e : 0x4de0;
            ItemStore.Put(data, effect, 1); ItemStore.Put(data, effect + 2, 105); ItemStore.Put(data, effect + 4, index);
            byte[] weapon = records[ItemStore.Word(records[ItemStore.Word(data, 0x4dea)], 43 + 2 * 5)];
            weapon[9] = index == 10 ? (byte)(weapon[9] & 254) : (byte)((weapon[9] & 248) | 5);
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int slot = 1; slot < 256; slot++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + slot * 2);
                if (handle != 0) { objects.Add((byte)slot, records[handle]); handles.Add((byte)slot, handle); records.Remove(handle); }
            }
            ushort free = ItemStore.Word(data, 0x4960);
            byte[] freeRecord = free != 0 ? records[free] : new byte[8];
            if (free != 0) records.Remove(free);
            var world = new RecoveredOpeningGame(new(data, ItemStore.Word(data, 0x4dea), records, []),
                (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var session = new OpeningGameSession(image, world, false, new OpeningCastingSelfTest.CastingClock(), null, handles, source.GetProperty("nextHandle").GetUInt16());
            session.RestoreFreeObjectRecord(freeRecord);
            if (!select && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, $"attack-selector-{(lethal ? "lethal" : "alive")}-{(player ? "player" : "world")}-{index}.sav"), session.EncodeApplicationSave());
            byte[]? rollbackSource = lethal && player && index == 10 && !select ? session.EncodeApplicationSave() : null;
            var pending = session.MovePlayerInput(7);
            if (pending.Casting is not { Phase: "item-selection" } choice || data[cell + 2] != objectIndex ||
                session.ItemRecords.ContainsKey(actor) == lethal)
                throw new InvalidDataException("Attack failed to preserve native object ownership during the scheduler selector.");
            var targets = index == 10 ? pending.IdentifyTargets : pending.RemoveCurseTargets;
            var completed = index == 10 ? session.SelectIdentifyItem(choice.Id, select ? targets![0].Handle : null) : session.SelectRemoveCurseItem(choice.Id, select ? targets![0].Handle : null);
            if (completed.Casting is not null || (lethal ? data[cell + 2] != 0 : data[cell + 2] != objectIndex))
                throw new InvalidDataException("Attack failed to finish original post-scheduler cleanup.");
            if (rollbackSource is not null)
            {
                CheckPublicMoveTrace(image, rollbackSource);
                var retry = OpeningGameSession.RestoreApplicationSave(image, rollbackSource, timeProvider: new OpeningCastingSelfTest.CastingClock());
                var freed = new List<ushort>(); retry.FreeObserver = freed.Add;
                ItemStore.Put(retry.Data, 0x4d04, 1); ItemStore.Put(retry.Data, 0x4d10, 1000);
                ItemStore.Put32(retry.Data, 0x4d06, ExperienceRules.Threshold(2, ItemStore.Word(retry.Data, 0x4c60), ItemStore.Word(retry.Data, 0xae)) - 1);
                ItemStore.Put(retry.Data, 0x32c, 80);
                string before = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(retry));
                var xp = retry.MovePlayerInput(7);
                if (xp.SpellChoice is not { } learned) throw new InvalidDataException("Attack rollback input did not reach its initial XP choice.");
                var selector = retry.ChooseSpell(learned.Choices[0].Index);
                while (selector.SpellChoice is { } nextChoice) selector = retry.ChooseSpell(nextChoice.Choices[0].Index);
                if (selector.Casting is not { Phase: "item-selection" } paused) throw new InvalidDataException("Attack did not transfer XP ownership to its timed selector.");
                bool refused = false;
                try { retry.SelectIdentifyItem(paused.Id, null); }
                catch (NotSupportedException error) { refused = error.Message.Contains("Queued action", StringComparison.Ordinal); }
                if (!refused || freed.Count != 0 || System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) != before)
                    throw new InvalidDataException("Late queued-operation refusal failed whole attack rollback across XP and selector.");
            }
        }
    }

    static void CheckPublicMoveTrace(NeImage image, byte[] save)
    {
        foreach (bool experience in new[] { false, true })
        {
            List<(uint Before, ushort Bound, RandomStep Result)>? expected = null;
            foreach (bool queued in new[] { true, false })
            {
                var session = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: new OpeningCastingSelfTest.CastingClock());
                // Keep the native free-object slot occupied so post-selector cleanup releases its map object.
                ItemStore.Put(session.Data, 0x4960, 0x5ffe); session.RestoreFreeObjectRecord(new byte[8]);
                if (experience)
                {
                    ItemStore.Put(session.Data, 0x4d04, 1);
                    ItemStore.Put32(session.Data, 0x4d06, ExperienceRules.Threshold(2, ItemStore.Word(session.Data, 0x4c60), ItemStore.Word(session.Data, 0xae)) - 1);
                }
                var emitted = new List<(uint Before, ushort Bound, RandomStep Result)>();
                var freed = new List<ushort>(); session.FreeObserver = freed.Add;
                var previous = OriginalRandomRules.Trace;
                OriginalRandomRules.Trace = (before, bound, result) => emitted.Add((before, bound, result));
                try
                {
                    var pending = queued ? session.RunQueuedMovement(7) : session.MovePlayerInput(7);
                    while (pending.SpellChoice is { } choice) pending = session.ChooseSpell(choice.Choices[0].Index);
                    if (pending.Casting is not { Phase: "item-selection" } selector || emitted.Count != 0 || freed.Count != 0 || session.PendingCommandDraws.Count == 0)
                        throw new InvalidDataException("Attack must buffer nonzero RNG until its modal command completes.");
                    var buffered = session.PendingCommandDraws.ToArray();
                    var laterFrees = new List<ushort>(); session.FreeObserver = laterFrees.Add;
                    session.SelectIdentifyItem(selector.Id, null);
                    if (freed.Count == 0) throw new InvalidDataException("Completed attack did not publish its buffered frees.");
                    if (laterFrees.Count == 0) throw new InvalidDataException("Continuation frees did not reach the current observer.");
                    if (!emitted.SequenceEqual(buffered) || expected is not null && !emitted.SequenceEqual(expected))
                        throw new InvalidDataException($"Public attack RNG publication differs from its buffered/native-driver order (queued={queued}, experience={experience}, emitted={emitted.Count}, buffered={buffered.Length}).");
                    expected = emitted;
                }
                finally { OriginalRandomRules.Trace = previous; }
            }
        }
        var throwing = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: new OpeningCastingSelfTest.CastingClock());
        ItemStore.Put(throwing.Data, 0x4960, 0x5ffe); throwing.RestoreFreeObjectRecord(new byte[8]);
        var published = new List<ushort>(); throwing.FreeObserver = published.Add;
        var prior = OriginalRandomRules.Trace;
        OriginalRandomRules.Trace = (_, _, _) => throw new InvalidOperationException("trace probe");
        bool threw = false;
        try
        {
            var pending = throwing.MovePlayerInput(7);
            if (pending.Casting is not { Phase: "item-selection" } selector) throw new InvalidDataException("Expected selector.");
            try { throwing.SelectIdentifyItem(selector.Id, null); }
            catch (InvalidOperationException error) when (error.Message == "trace probe") { threw = true; }
        }
        finally { OriginalRandomRules.Trace = prior; }
        if (!threw || published.Count == 0 || throwing.Snapshot().Casting is not null)
            throw new InvalidDataException("A throwing RNG observer suppressed committed session frees or rolled back the command.");
    }

    static void CheckRestSearchRollback(NeImage image)
    {
        foreach (ushort action in new ushort[] { 59, 80, 42 })
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock());
            ItemStore.Put(session.Data, 0x4cfc, (ushort)(ItemStore.Word(session.Data, 0x4cfe) - 2));
            ItemStore.Put(session.Data, 0x4d00, (ushort)(ItemStore.Word(session.Data, 0x4d02) - 1));
            new byte[] { 11,4,9 }.CopyTo(session.Data.Slice(0x4c56, 3));
            ItemStore.Put(session.Data, 0x4de0, 1); ItemStore.Put(session.Data, 0x4de2, 103);
            ItemStore.Put(session.Data, 0x32c, 40); ItemStore.Put(session.Data, 0x330, 1);
            string before = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            Guid restId = Guid.NewGuid();
            var pending = action == 42 ? session.MovePlayerInput(action) : session.MoveWithInterruptibleRest(action, restId);
            if (pending.SpellChoice is not { } choice) throw new InvalidDataException("Rest/search did not suspend in its first XP callback.");
            if (action != 42 && !session.InterruptRest(restId)) throw new InvalidDataException("Suspended rest lost its interruption identity.");
            bool refused = false;
            try { session.ChooseSpell(choice.Choices[0].Index); }
            catch (NotSupportedException error) { refused = error.Message.Contains("nonmovement repeat", StringComparison.Ordinal); }
            if (!refused || session.InterruptRest(restId) || System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != before)
                throw new InvalidDataException("Late queued repeat refusal failed whole rest/search rollback across XP selection.");
        }
    }

    static void CheckItemSelectors(NeImage image)
    {
        foreach (bool player in new[] { false, true })
        foreach (ushort index in new ushort[] { 10, 17 })
        {
            int current = player ? 0x4e1e : 0x4de0;
            OpeningGameSession Create()
            {
                var candidate = new OpeningGameSession(image, [45,45,45,45], timeProvider: new OpeningCastingSelfTest.CastingClock());
                ushort inventory = ItemStore.Word(candidate.Data, 0x4dea);
                ushort weapon = ItemStore.Word(candidate.ItemRecords[inventory], 43 + 2 * 5);
                byte[] item = candidate.ItemRecords[weapon];
                item[9] = index == 10 ? (byte)(item[9] & 254) : (byte)((item[9] & 248) | 5);
                new byte[] { 11,4,9 }.CopyTo(candidate.Data.Slice(0x4c56, 3));
                ItemStore.Put(candidate.Data, current, 1); ItemStore.Put(candidate.Data, current + 2, 105);
                ItemStore.Put(candidate.Data, current + 4, index);
                return candidate;
            }
            var source = Create();
            byte[] saved = source.EncodeApplicationSave();
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!,
                    $"timed-selector-{(player ? "player" : "world")}-{index}.sav"), saved);
            var restored = OpeningGameSession.RestoreApplicationSave(image, saved, timeProvider: new OpeningCastingSelfTest.CastingClock());
            ushort restoredIndex = ItemStore.Word(restored.Data, current + 4);
            if (restoredIndex != (player ? index : (ushort)(index & 0xfffe)))
                throw new InvalidDataException("Native world-cache parameter flag normalization changed.");
            foreach (ushort action in new ushort[] { 59, 80, 42 })
            foreach (bool select in new[] { false, true })
            {
                var session = Create();
                ItemStore.Put(session.Data, 0x4cfc, (ushort)(ItemStore.Word(session.Data, 0x4cfe) - 2));
                ItemStore.Put(session.Data, 0x4d00, (ushort)(ItemStore.Word(session.Data, 0x4d02) - 1));
                if (action == 59 && !select && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } restOutput)
                    File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(restOutput))!,
                        $"timed-rest-{(player ? "player" : "world")}-{index}.sav"), session.EncodeApplicationSave());
                var pending = session.MovePlayerInput(action);
                if (pending.Casting is not { Phase: "item-selection" } choice || choice.SpellIndex != index ||
                    (session.Data[0x4eb7] & 0x40) != (action == 80 ? 0x40 : 0) ||
                    pending.Message.Contains(OriginalTextRecovery.Read(image, 0x27f), StringComparison.Ordinal))
                    throw new InvalidDataException("Rest/search ran its outer completion before the timed selector returned.");
                var targets = index == 10 ? pending.IdentifyTargets : pending.RemoveCurseTargets;
                ushort? selected = select ? targets![0].Handle : null;
                var completed = index == 10 ? session.SelectIdentifyItem(choice.Id, selected) : session.SelectRemoveCurseItem(choice.Id, selected);
                if (completed.Casting is not null || completed.SpellChoice is not null || (session.Data[0x4eb7] & 0x40) != 0 ||
                    completed.Clock < pending.Clock)
                    throw new InvalidDataException("Rest/search did not finish its original outer continuation.");
            }
            foreach (bool select in new[] { false, true })
            {
                var session = Create();
                var before = session.Snapshot();
                var pending = session.MovePlayerInput(40);
                if (pending.Casting is not { Phase: "item-selection" } choice || choice.SpellIndex != index ||
                    pending.Clock != before.Clock + 50 || pending.Mana != before.Mana || ItemStore.Word(session.Data, current) != 0)
                    throw new InvalidDataException("Timed item selector did not retain its callback without spell cost.");
                var targets = index == 10 ? pending.IdentifyTargets : pending.RemoveCurseTargets;
                if (targets is null || targets.Length == 0) throw new InvalidDataException("Prepared selector has no eligible weapon.");
                ushort? selected = select ? targets[0].Handle : null;
                var completed = index == 10 ? session.SelectIdentifyItem(choice.Id, selected) : session.SelectRemoveCurseItem(choice.Id, selected);
                if (completed.Casting is not null || completed.Clock != pending.Clock || completed.Mana != before.Mana ||
                    ItemStore.Word(session.Data, 0x3d66) != 0)
                    throw new InvalidDataException("Timed item selector failed to resume its original scheduler once.");
            }
        }
        Console.WriteLine("PASS timed Identify/Remove Curse: player/world expiry and rest/search own selector pause and completion without cast cost.");
    }

}
