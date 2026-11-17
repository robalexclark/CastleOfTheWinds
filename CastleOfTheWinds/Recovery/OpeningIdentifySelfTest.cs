using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningIdentifySelfTest
{
    const string ResultHash = "ac6c5c607f1c61eb934b0a44021c90146d573d40a9a63096337476484f931e9a";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/identify-spell-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 || root.GetProperty("resultSha256").GetString() != ResultHash)
            throw new InvalidDataException("Episode I Identify fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0];
        JsonElement setup = trace.GetProperty("setup");
        foreach (string key in new[] { "castSlice", "dispatcherSlice", "identifySlice", "knowledgeSlice", "nameSlice", "menuRefreshSlice" })
        {
            JsonElement slice = setup.GetProperty(key); byte[] code = games[0].Data(games[0].Segments[slice.GetProperty("segment").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"Episode I Identify native {key} slice changed.");
        }

        var (world, handles) = Restore(trace.GetProperty("before"));
        var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0], handles);
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        if (!levels.BeginIdentifySpell(handle, true) || !levels.Messages.SequenceEqual(Array.Empty<string>()))
            throw new InvalidDataException("Episode I Identify direct native dispatch differed.");
        Compare(trace.GetProperty("after"), world, items, levels);

        (world, handles) = Restore(trace.GetProperty("before"));
        var session = new OpeningGameSession(games[0], world, false, null, null, handles);
        OpeningSnapshot before = session.Snapshot();
        if (before.Spells.Single(spell => spell.Index == 10) is not { Name: "Identify", ManaCost: 3, CanCast: true } ||
            before.IdentifyTargets is not [{ Handle: var target }] || target != handle)
            throw new InvalidDataException($"Episode I Identify view differs: spell={before.Spells.Single(spell => spell.Index == 10)}, targets={string.Join(',', before.IdentifyTargets?.Select(item => $"{item.Handle:x4}:{item.Name}") ?? [])}, expected={handle:x4}.");
        OpeningSnapshot result = session.CastSpell(10, handle);
        if (result.Message != "Normal Dagger" || result.Clock != before.Clock + 600 || result.Mana != before.Mana - 3 ||
            !session.ItemRecords.TryGetValue(handle, out byte[]? identified) || (identified[9] & 1) == 0)
            throw new InvalidDataException("Episode I Identify session result differs from native.");
        items = new ItemStore(world, games[0]); levels = new LevelWorld(world, items, games[0], handles);
        Compare(trace.GetProperty("after"), world, items, levels);

        (world, handles) = Restore(trace.GetProperty("before")); session = new OpeningGameSession(games[0], world, false, null, null, handles);
        OpeningSnapshot selection = session.CastSpell(10);
        if (selection.Casting is not { Phase: "item-selection" } modal || selection.Clock != before.Clock + 600 || selection.Mana != before.Mana - 3)
            throw new InvalidDataException("Identify selection did not follow native mana/time charging.");
        byte[] unchanged = session.Data.ToArray(); bool refused = false;
        try { _ = session.SelectIdentifyItem(modal.Id, 0x1234); } catch (ArgumentException) { refused = true; }
        if (!refused || !session.Data.SequenceEqual(unchanged) || session.Snapshot().Casting?.Id != modal.Id)
            throw new InvalidDataException("Invalid Identify selection changed the pending modal or gameplay.");
        OpeningSnapshot cancelled = session.SelectIdentifyItem(modal.Id, null);
        if (cancelled.Casting is not null || cancelled.Clock != selection.Clock || cancelled.Mana != selection.Mana || (session.ItemRecords[handle][9] & 1) != 0)
            throw new InvalidDataException("Identify cancel refunded costs or changed the target.");
        (world, handles) = Restore(trace.GetProperty("before")); session = new OpeningGameSession(games[0], world, false, null, null, handles);
        unchanged = session.Data.ToArray(); refused = false;
        try { _ = session.CastSpell(10, 0x1234); } catch (ArgumentException) { refused = true; }
        if (!refused || !session.Data.SequenceEqual(unchanged)) throw new InvalidDataException("Episode I Identify with an uncarried handle did not refuse before mutation.");
        CheckSelectorExitConfirmation(games[0], trace.GetProperty("before"), 10, handle);
        Console.WriteLine("PASS Episode I Identify: native target identification/name, charged selection/cancel and atomic invalid-target refusal.");
        CheckRemoveCurse(games[0]);
        CheckLearnedRemoveCurseModal(games[0]);
        CheckLearnedRemoveCurseLevelChoice(games[0]);
    }

    static void CheckRemoveCurse(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/remove-curse-spell-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "2c4fc12bd8bcb7d551b3d3e031090a624633f52ecf3d2a57a3faca5ad7c5f83e")
            throw new InvalidDataException("Episode I Remove Curse fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "castSlice", "dispatcherSlice", "effectSlice" })
        {
            JsonElement slice = setup.GetProperty(key); byte[] code = image.Data(image.Segments[slice.GetProperty("segment").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"Episode I Remove Curse native {key} slice changed.");
        }
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        (RecoveredOpeningGame world, Dictionary<byte, ushort> handles) = Restore(trace.GetProperty("before"));
        var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image, handles);
        if (!levels.BeginRemoveCurseSpell(handle, true)) throw new InvalidDataException("Episode I Remove Curse direct native dispatch differed.");
        Compare(trace.GetProperty("after"), world, items, levels);

        (world, handles) = Restore(trace.GetProperty("before"));
        var session = new OpeningGameSession(image, world, false, null, null, handles);
        OpeningSnapshot before = session.Snapshot();
        if (before.Spells.Single(spell => spell.Index == 17) is not { Name: "Remove Curse", ManaCost: 4, CanCast: true } ||
            before.RemoveCurseTargets is not [{ Handle: var target }] || target != handle)
            throw new InvalidDataException("Episode I Remove Curse spell or target view differs from native.");
        OpeningSnapshot selection = session.CastSpell(17);
        if (selection.Casting is not { Phase: "item-selection", SpellIndex: 17 } modal || selection.Clock != before.Clock + 600 || selection.Mana != before.Mana - 4)
            throw new InvalidDataException("Remove Curse without a preselected target did not pay native costs before its modal.");
        OpeningSnapshot cancelled = session.SelectRemoveCurseItem(modal.Id, null);
        if (cancelled.Casting is not null || cancelled.Clock != selection.Clock || cancelled.Mana != selection.Mana || (session.ItemRecords[handle][9] & 7) != 5)
            throw new InvalidDataException("Learned Remove Curse cancel refunded costs or changed the target.");
        (world, handles) = Restore(trace.GetProperty("before"));
        session = new OpeningGameSession(image, world, false, null, null, handles);
        OpeningSnapshot result = session.CastSpell(17, handle);
        if (result.Message.Length != 0 || result.Clock != before.Clock + 600 || result.Mana != before.Mana - 4 ||
            !session.ItemRecords.TryGetValue(handle, out byte[]? cursed) || (cursed[9] & 7) != 7)
            throw new InvalidDataException("Episode I Remove Curse session result differs from native.");
        items = new ItemStore(world, image); levels = new LevelWorld(world, items, image, handles);
        Compare(trace.GetProperty("after"), world, items, levels);
        CheckSelectorExitConfirmation(image, trace.GetProperty("before"), 17, handle);
        Console.WriteLine("PASS Episode I Remove Curse: native selector mode25, curse flag update, 4 mana, 600 time and full data/heap replay.");
    }

    static void CheckSelectorExitConfirmation(NeImage image, JsonElement original, int spellIndex, ushort target)
    {
        foreach (var (empty, selectAfterNo) in new[] { (false, false), (true, false), (false, true) })
        {
            var (world, handles) = Restore(original);
            var session = new OpeningGameSession(image, world, false, null, null, handles);
            byte[] targetRecord = session.ItemRecords[target];
            if (empty) targetRecord[9] |= spellIndex == 10 ? (byte)1 : (byte)2;
            byte originalFlags = targetRecord[9];
            OpeningSnapshot before = session.Snapshot(), selection = session.CastSpell(spellIndex);
            if (selection.Casting is not { Phase: "item-selection" } modal ||
                selection.Clock != before.Clock + 600 || selection.Mana != before.Mana - (spellIndex == 10 ? 3 : 4) ||
                (spellIndex == 10 ? selection.IdentifyTargets : selection.RemoveCurseTargets)!.Length != (empty ? 0 : 1))
                throw new InvalidDataException("Learned selector confirmation preparation did not charge once or expose the expected targets.");
            OpeningSnapshot Resolve(ushort? handle, bool submit = false, bool? proceed = null) => spellIndex == 10
                ? session.SelectIdentifyItem(modal.Id, handle, submit, proceed)
                : session.SelectRemoveCurseItem(modal.Id, handle, submit, proceed);
            string Gameplay() => JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            string state = Gameplay();
            var question = Resolve(null, submit: true);
            if (question.SelectionConfirmation is not { Title: "Castle", Text: "Really exit with no object selected?" } ||
                question.SelectionConfirmation.Text != OriginalTextRecovery.Read(image, 0x37b) ||
                question.Casting?.Id != modal.Id || Gameplay() != state)
                throw new InvalidDataException("Unselected OK did not retain the original selector and open its native exit question.");
            string questionState = JsonSerializer.Serialize(session.Snapshot());
            void Refuse(Action action)
            {
                bool rejected = false;
                try { action(); } catch (ArgumentException) { rejected = true; } catch (NotSupportedException) { rejected = true; }
                if (!rejected || Gameplay() != state || JsonSerializer.Serialize(session.Snapshot()) != questionState)
                    throw new InvalidDataException("A pending selector question accepted unrelated input or changed gameplay/modal state.");
            }
            Refuse(() => Resolve(target));
            Refuse(() => Resolve(null));
            Refuse(() => Resolve(null, submit: true));
            Refuse(() => Resolve(target, proceed: true));
            Refuse(() => Resolve(null, submit: true, proceed: true));
            Refuse(() => session.Move(1));
            Refuse(() => session.EncodeApplicationSave());
            var declined = Resolve(null, proceed: false);
            if (declined.SelectionConfirmation is not null || declined.Casting?.Id != modal.Id || Gameplay() != state ||
                ItemStore.Word(session.Data, 0x3d66) != (spellIndex == 10 ? 15 : 25))
                throw new InvalidDataException("Declining selector exit resumed its caller, changed costs or cleared the selector mode.");
            OpeningSnapshot completed;
            if (selectAfterNo) completed = Resolve(target);
            else
            {
                Resolve(null, submit: true);
                completed = Resolve(null, proceed: true);
            }
            byte expectedFlags = selectAfterNo ? (byte)(originalFlags | (spellIndex == 10 ? 1 : 2)) : originalFlags;
            if (completed.SelectionConfirmation is not null || completed.Casting is not null ||
                completed.Clock != selection.Clock || completed.Mana != selection.Mana ||
                session.ItemRecords[target][9] != expectedFlags || ItemStore.Word(session.Data, 0x3d66) != 0)
                throw new InvalidDataException("Selector exit/selection resumed twice, duplicated costs or changed the wrong item.");
            state = Gameplay(); questionState = JsonSerializer.Serialize(session.Snapshot());
            Refuse(() => Resolve(null, proceed: true));
        }
    }

    static void CheckLearnedRemoveCurseModal(NeImage image)
    {
        foreach (var (cancel, empty) in new[] { (false, false), (true, false), (true, true) })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new FixedClock());
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", flags)!.GetValue(session)!;
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", flags)!.GetValue(session)!;
            // Original104 callback teaches the spell; no hand-written learned cost or shortcut entry.
            ItemStore.Put(session.Data, 0x4de0, 1); ItemStore.Put(session.Data, 0x4de2, 104); ItemStore.Put(session.Data, 0x4de4, 17);
            levels.AdvanceTurns(600);
            ushort target = items.PlayerSlot(2); byte[] item = items.Record(target); item[9] = (byte)((item[9] & 0xf8) | (empty ? 1 : 5));
            ItemStore.Put(session.Data, 0x4d00, 20); ItemStore.Put(session.Data, 0x4d02, 20);
            if (session.Data[0x63e + 17 * 12] != 4 || !session.Snapshot().Spells.Single(spell => spell.Index == 17).CanCast)
                throw new InvalidDataException("Original104 did not expose learned Remove Curse, including the empty-selector case.");
            if ((!cancel || empty) && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, empty ? "learned-remove-curse-empty.sav" : "learned-remove-curse.sav"), session.EncodeApplicationSave());
            var before = session.Snapshot(); var pending = session.CastSpell(17);
            if (pending.Casting is not { Phase: "item-selection", SpellIndex: 17 } modal || pending.Clock - before.Clock != 600 || pending.Mana != 16 ||
                ItemStore.Word(session.Data, 0x3d66) != 25 || ItemStore.Word(session.Data, 0x4c28) != 0 || pending.RemoveCurseTargets!.Length != (empty ? 0 : 1))
                throw new InvalidDataException("Learned Remove Curse did not commit mana/time before its selector.");
            string state = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            try { session.SelectIdentifyItem(modal.Id, target); throw new InvalidDataException("Wrong selector resolved learned Remove Curse."); } catch (ArgumentException) { }
            try { session.SelectRemoveCurseItem(modal.Id, ushort.MaxValue); throw new InvalidDataException("Invalid target resolved learned Remove Curse."); } catch (ArgumentException) { }
            try { session.Move(1); throw new InvalidDataException("Movement interrupted learned Remove Curse."); } catch (NotSupportedException) { }
            try { session.EncodeApplicationSave(); throw new InvalidDataException("Pending learned Remove Curse allowed saving."); } catch (NotSupportedException) { }
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != state || session.Snapshot().Mana != 16)
                throw new InvalidDataException("Rejected input refunded or changed learned Remove Curse.");
            var completed = session.SelectRemoveCurseItem(modal.Id, cancel ? null : target);
            if (completed.Casting is not null || completed.Clock != pending.Clock || completed.Mana != pending.Mana || completed.Message.Length != 0 ||
                (item[9] & 7) != (cancel && !empty ? 5 : empty ? 1 : 7) || ItemStore.Word(session.Data, 0x3d66) != 0)
                throw new InvalidDataException("Learned Remove Curse resolution duplicated costs, added a message or changed the wrong flag.");
            var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider: new FixedClock()).Snapshot();
            if (restored.Clock != completed.Clock || restored.Mana != completed.Mana ||
                !restored.Equipment.Select(slot => slot.Name).SequenceEqual(completed.Equipment.Select(slot => slot.Name)))
                throw new InvalidDataException("Learned Remove Curse did not survive save/reload.");
        }
    }
    static void CheckLearnedRemoveCurseLevelChoice(NeImage image)
    {
        foreach (bool cancel in new[] { true, false })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new FixedClock());
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", flags)!.GetValue(session)!;
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", flags)!.GetValue(session)!;
            ItemStore.Put(session.Data, 0x4de0, 1); ItemStore.Put(session.Data, 0x4de2, 104); ItemStore.Put(session.Data, 0x4de4, 17);
            levels.AdvanceTurns(600);
            ushort target = items.PlayerSlot(2); byte[] targetRecord = items.Record(target);
            targetRecord[9] = (byte)((targetRecord[9] & 0xf8) | 5);
            ItemStore.Put(session.Data, 0x4d00, 20); ItemStore.Put(session.Data, 0x4d02, 20);
            for (int offset = 0x4de0; offset < 0x4dea; offset += 2) ItemStore.Put(session.Data, offset, 0);
            ItemStore.Put(session.Data, 0x4de0, 1); ItemStore.Put(session.Data, 0x4de2, 103);
            if (cancel && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "learned-remove-curse-level-choice.sav"), session.EncodeApplicationSave());
            OpeningSnapshot before = session.Snapshot();
            ushort cost = ActionCostRules.ScaleRatio(600, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
            OpeningSnapshot pending = session.CastSpell(17);
            if (pending.SpellChoice is not { Level: 2 } choice || pending.Casting is not null || pending.Message.Contains("interrupted", StringComparison.OrdinalIgnoreCase) ||
                pending.Mana != pending.MaximumMana || pending.Clock < before.Clock || pending.Clock > before.Clock + cost)
                throw new InvalidDataException("Learned Remove Curse lost its outer cast or falsely interrupted at the world103 spell choice.");
            string unchanged = JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            var originalArrays = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
            try { session.ChooseSpell(int.MaxValue); throw new InvalidDataException("Invalid spell choice resumed the learned cast."); } catch (ArgumentException) { }
            if (JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) != unchanged ||
                originalArrays.Any(pair => !ReferenceEquals(pair.Value, session.ItemRecords[pair.Key])) ||
                session.Snapshot().SpellChoice?.Choices[0].Index != choice.Choices[0].Index)
                throw new InvalidDataException("Rejected XP spell choice changed state, item array identity or the suspended learned cast.");
            OpeningSnapshot selection = session.ChooseSpell(choice.Choices[0].Index);
            if (selection.SpellChoice is not null || selection.Casting is not { Phase: "item-selection", SpellIndex: 17 } modal ||
                selection.Clock != before.Clock + cost || selection.Mana != selection.MaximumMana || ItemStore.Word(session.Data, 0x3d66) != 25 ||
                ItemStore.Word(session.Data, 0x4c28) != 0 || (targetRecord[9] & 7) != 5)
                throw new InvalidDataException("Completing the XP choice did not resume learned Remove Curse exactly once with its live mana refill.");
            OpeningSnapshot completed = session.SelectRemoveCurseItem(modal.Id, cancel ? null : target);
            if (completed.Casting is not null || completed.SpellChoice is not null || completed.Clock != selection.Clock || completed.Mana != selection.Mana ||
                (targetRecord[9] & 7) != (cancel ? 5 : 7))
                throw new InvalidDataException("Learned Remove Curse resolution after XP duplicated its mana/time or changed Cancel semantics.");
        }
        Console.WriteLine("PASS learned Remove Curse XP continuation: original104 teaching, world103 spell choice, atomic invalid choice, one cast cost and post-choice selector Cancel/select.");
    }

    sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    static (RecoveredOpeningGame World, Dictionary<byte, ushort> Handles) Restore(JsonElement state)
    {
        byte[] data = Convert.FromHexString(state.GetProperty("data").GetString()!);
        var records = state.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
            if (handle != 0) { objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle); }
        }
        var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
        return (new(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects), handles);
    }

    static void Compare(JsonElement state, RecoveredOpeningGame world, ItemStore items, LevelWorld levels)
    {
        byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
        foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce8, 0xf6), (0x4eb2, 10) })
            if (!world.Player.Data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                throw new InvalidDataException($"Episode I Identify data at {offset:x} differs from native.");
        var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, world.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
        if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
        var expectedRecords = state.GetProperty("records");
        if (actual.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException("Episode I Identify heap count differs from native.");
        foreach (JsonProperty pair in expectedRecords.EnumerateObject())
            if (!actual.TryGetValue(ushort.Parse(pair.Name), out byte[]? raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                throw new InvalidDataException($"Episode I Identify heap record {pair.Name} differs from native.");
    }
}
