using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class WorldEffectContinuationSelfTest
{
    public static void Run(NeImage[] games)
    {
        CheckItemSelectors(games[0]);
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
            {
                var refusedSession = Create();
                byte[] beforeData = refusedSession.Data.ToArray();
                bool refused = false;
                try { refusedSession.MovePlayerInput(action); }
                catch (NotSupportedException error) { refused = error.Message.Contains("outer modal continuation", StringComparison.Ordinal); }
                if (!refused || !beforeData.AsSpan().SequenceEqual(refusedSession.Data))
                    throw new InvalidDataException("Unowned rest/search selector must refuse atomically before time or flags change.");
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
        Console.WriteLine("PASS timed Identify/Remove Curse: player/world expiry owns selector pause and completion without cast cost.");
    }

}
