using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DetectMonstersSpellCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/detect-monsters-spell-cast-episode-1.json.gz"));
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
            var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0], handles);
            if (count == 0)
            {
                Action restore = levels.CaptureRollback();
                try
                {
                    // Native00e4 reads a live word: this exact former low-byte43 input is duration299.
                    data[0x6a0] = 43; uint clock = ItemStore.Read32(data, 0x3cfa);
                    ushort elapsed = SpellCastingRules.ScaleDuration(ItemStore.Word(data, 0x6a0), ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
                    if (!levels.BeginDetectMonstersSpell(true) || ItemStore.Word(data, 0x6a0) != 299 ||
                        (levels.Messages.Contains(OriginalTextRecovery.Read(games[0], 0x27f))
                            ? unchecked(ItemStore.Read32(data, 0x3cfa) - clock) > elapsed
                            : ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed)))
                        throw new InvalidDataException("Live Detect Monsters duration299 lost its precharge/interruption behavior.");
                }
                finally { restore(); }
            }
            bool accepted = levels.BeginDetectMonstersSpell(trace.GetProperty("proceed").GetBoolean());
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Detect Monsters spell case{count} acceptance/message order differs from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4cfc, 0x28), (0x4942, 2), (0x4e1e, 10), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Detect Monsters spell case{count} state{offset:x} differs from native: actual={Convert.ToHexString(data.AsSpan(offset, length))} expected={Convert.ToHexString(expected.AsSpan(offset, length))}.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = after.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            ushort actualQueue = ItemStore.Word(data, 0x4ce6), expectedQueue = ItemStore.Word(expected, 0x4ce6);
            if ((actualQueue == 0) != (expectedQueue == 0)) throw new InvalidDataException("Detect Monsters spell expiry queue presence differs from native.");
            if (actualQueue != 0)
            {
                if (!actual.TryGetValue(actualQueue, out var actualRaw) || !expectedRecords.TryGetValue(expectedQueue, out var expectedRaw) || !actualRaw.SequenceEqual(expectedRaw))
                    throw new InvalidDataException($"Detect Monsters spell case{count} expiry queue contents differ from native.");
                actual.Remove(actualQueue); expectedRecords.Remove(expectedQueue);
            }
            if (actual.Count != expectedRecords.Count) throw new InvalidDataException("Detect Monsters spell heap count differs from native.");
            foreach (var pair in expectedRecords)
                if (!actual.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value))
                    throw new InvalidDataException($"Detect Monsters spell case{count} heap record{pair.Key} differs from native.");
            count++;
        }
        if (count != 32) throw new InvalidDataException("Detect Monsters spell cases missing.");
        SessionPath(games[0]);
        Console.WriteLine($"PASS Detect Monsters spell: {count} native complete casts plus learned-spell session/API state, mana, expiry and time.");
    }

    static void SessionPath(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: 0x12345678, timeProvider: new OpeningCastingSelfTest.CastingClock());
        session.Data[0x4d04] = 4; session.Data[0x69e] = 2; ItemStore.Put(session.Data, 0x81e, 8);
        var before = session.Snapshot();
        if (before.Spells.Single(spell => spell.Index == 8) is not { Name: "Detect Monsters", CanCast: true }) throw new InvalidDataException("Learned Detect Monsters spell is not exposed with its original name and cast action.");
        var cast = session.CastSpell(8);
        var expiry = new TimedEffect(19, 93, 0xffff, 0, 0);
        if (cast.Casting is not null || cast.Clock != before.Clock + 300 || cast.Mana != before.Mana - 2 || ItemStore.Word(session.Data, 0x4942) != 1 ||
            ItemStore.Word(session.Data, 0x4e1e) != expiry.Remaining || ItemStore.Word(session.Data, 0x4e20) != expiry.Type || ItemStore.Word(session.Data, 0x4e22) != expiry.Parameter ||
            !cast.Message.Contains("You sense monsters", StringComparison.Ordinal))
            throw new InvalidDataException("Detect Monsters learned-spell cast did not match its native immediate effect and time.");
    }
}
