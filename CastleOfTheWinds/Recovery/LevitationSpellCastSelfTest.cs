using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class LevitationSpellCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        const string executableHash = "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0";
        if (games[0].Sha256 != executableHash) throw new InvalidDataException("Levitation casting is established only for the supplied episode-one executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/levitation-spell-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(input);
        int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, games[0], handles);
            if (count == 0) CheckLiveDuration(data, levels);

            bool accepted = levels.BeginLevitationSpell(trace.GetProperty("proceed").GetBoolean());
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Levitation cast case{count} acceptance/message order differs from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4cfc, 0x28), (0x492e, 2), (0x4ce6, 2), (0x4e1e, 10), (0x4eb2, 4), (0x4eb6, 2), (0x4d00, 2), (0x4d04, 2), (0x4d8e, 80) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Levitation cast case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = after.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16() || actual.Count != expectedRecords.Count ||
                actual.Any(pair => !expectedRecords.TryGetValue(pair.Key, out byte[]? raw) || !pair.Value.SequenceEqual(raw)))
                throw new InvalidDataException($"Levitation cast case{count} retained heap differs from native.");
            count++;
        }
        if (count != 32) throw new InvalidDataException("Levitation cast cases are missing.");
        SessionPath(games[0]);
        Console.WriteLine($"PASS Levitation spell: {count} complete native casts plus learned-spell session, status, level+15 expiry and scaled time.");
    }

    static void CheckLiveDuration(byte[] data, LevelWorld levels)
    {
        Action restore = levels.CaptureRollback();
        try
        {
            // Native00e4 reads the live operand, including this exact former duration+1 case.
            int duration = 0x640 + 11 * 12;
            ushort changed = unchecked((ushort)(ItemStore.Word(data, duration) + 1)); ItemStore.Put(data, duration, changed);
            uint clock = ItemStore.Read32(data, 0x3cfa);
            ushort elapsed = SpellCastingRules.ScaleDuration(changed, ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
            if (!levels.BeginLevitationSpell(true) || ItemStore.Word(data, duration) != changed || ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed))
                throw new InvalidDataException("Live Levitation duration+1 did not charge its native post-effect time.");
        }
        finally { restore(); }
    }

    static void SessionPath(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: 0x12345678,
            timeProvider: new OpeningCastingSelfTest.CastingClock());
        const int index = 11; const ushort level = 4;
        session.Data[0x4eb6] = 1; ItemStore.Put(session.Data, 0x4d00, 100); ItemStore.Put(session.Data, 0x4d04, level);
        short[] slots = Enumerable.Range(0, 10).Select(i => unchecked((short)ItemStore.Word(session.Data, 0x81c + i * 2))).ToArray();
        var learned = SpellLearningRules.Learn(session.Data.Slice(0x63a, 432), slots, index, level);
        for (int i = 0; i < slots.Length; i++) ItemStore.Put(session.Data, 0x81c + i * 2, unchecked((ushort)slots[i]));
        var before = session.Snapshot();
        if (!learned.NewlyLearned || before.Spells.Single(spell => spell.Index == index) is not { Name: "Levitation", CanCast: true })
            throw new InvalidDataException("Learned Levitation is not exposed with its original name and cast action.");
        ushort spellTime = ItemStore.Word(session.Data, 0x640 + index * 12);
        ushort elapsed = ActionCostRules.ScaleRatio(spellTime, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        var change = ResistanceEffectRules.Change(11, 0, 1, 1, CombatDataRecovery.ReadResistanceMessages(image));
        var cast = session.CastSpell(index);
        if (cast.Casting is not null || cast.Clock != before.Clock + elapsed || cast.Mana != before.Mana - before.Spells.Single(spell => spell.Index == index).ManaCost ||
            ItemStore.Word(session.Data, 0x492e) != 1 || ItemStore.Word(session.Data, 0x4e1e) != level + 15 ||
            ItemStore.Word(session.Data, 0x4e20) != 62 || ItemStore.Word(session.Data, 0x4e22) != 0xffff ||
            cast.Message != OriginalTextRecovery.Read(image, change.Notice.Message))
            throw new InvalidDataException("Learned Levitation did not apply its native status, expiry, message and action time.");
    }
}
