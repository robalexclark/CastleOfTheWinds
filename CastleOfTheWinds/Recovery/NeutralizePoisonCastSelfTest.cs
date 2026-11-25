using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class NeutralizePoisonCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games[0]);
        SessionPath(games[0]);
        Console.WriteLine("PASS Neutralize Poison spell: 40 complete native casts cover both timed lists, mana confirmation/overdraw, animation RNG, scheduler and learned session cast.");
    }

    static void RunFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/neutralize-poison-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0;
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
            var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image, handles);
            if (count == 0) CheckRefusals(data, records, levels);

            int reads = 0; List<SpellAnimationPoint> drawn = [];
            bool accepted = levels.BeginNeutralizePoisonSpell(trace.GetProperty("proceed").GetBoolean(), finish =>
            {
                reads++;
                if (trace.GetProperty("getDC").GetBoolean())
                {
                    int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32();
                    uint random = ItemStore.Read32(data, 0x4eb2);
                    short x = unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32));
                    short y = unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32));
                    do
                    {
                        drawn.AddRange(SpellAnimationRules.Batch(true, x, y, ref random)); reads++;
                    } while (SpellAnimationRules.Continue(start, (start + (reads - 1) * step) % 8640000));
                    ItemStore.Put32(data, 0x4eb2, random);
                }
                finish();
            });
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || reads != trace.GetProperty("clockReads").GetInt32() ||
                !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Neutralize Poison cast case{count} acceptance/animation/message order differs from native.");
            var pixels = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 31).ToArray();
            if (pixels.Length != drawn.Count || drawn.Where((point, i) => point.X != pixels[i][4].GetInt32() || point.Y != pixels[i][3].GetInt32()).Any())
                throw new InvalidDataException($"Neutralize Poison cast case{count} animation points differ from native.");

            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0x504, 4), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce8, 0xf6), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Neutralize Poison cast case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Neutralize Poison cast heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Neutralize Poison cast case{count} heap record{pair.Name} differs from native.");
            count++;
        }
        if (count != 40) throw new InvalidDataException("Neutralize Poison cast cases missing.");
    }

    static void CheckRefusals(byte[] data, Dictionary<ushort, byte[]> records, LevelWorld levels)
    {
        int cost = 0x63e + 12 * 12, duration = 0x640 + 12 * 12;
        foreach (var (offset, value) in new (int, byte)[] { (cost, 0xff), (cost, 0xfe), (0x4eb6, 4) })
        {
            byte original = data[offset]; data[offset] = value; byte[] guarded = data.ToArray(); bool refused = false;
            try { levels.BeginNeutralizePoisonSpell(true, _ => throw new InvalidDataException("Refused spell animated.")); }
            catch (Exception error) when (error is ArgumentException or NotSupportedException) { refused = true; }
            if (!refused || !data.SequenceEqual(guarded)) throw new InvalidDataException("Unsupported Neutralize Poison cast mutated state.");
            data[offset] = original;
        }
        Action restore = levels.CaptureRollback();
        try
        {
            // Native00e4 uses the live operand; retain the exact former duration51 case.
            data[duration] = 51; uint clock = ItemStore.Read32(data, 0x3cfa);
            ushort elapsed = SpellCastingRules.ScaleDuration(ItemStore.Word(data, duration), ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
            if (!levels.BeginNeutralizePoisonSpell(true, finish =>
                {
                    if (ItemStore.Read32(data, 0x3cfa) != clock) throw new InvalidDataException("Short poison cure charged before its effect.");
                    finish();
                }) || ItemStore.Word(data, duration) != 51 || ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed))
                throw new InvalidDataException("Live Neutralize Poison duration51 did not charge its native post-effect time.");
        }
        finally { restore(); }
        const ushort unsupportedHandle = 0xb004;
        records.Add(unsupportedHandle, TimedEffectRules.Write([new(1, 31, 0, 0, 0)], 1));
        ItemStore.Put(data, TimedDamageQueue.SlowPointer, unsupportedHandle);
        byte[] before = data.ToArray(); var heapBefore = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); bool rejected = false;
        try { levels.BeginNeutralizePoisonSpell(true, _ => throw new InvalidDataException("Unsupported timed list animated.")); }
        catch (NotSupportedException) { rejected = true; }
        if (!rejected || !data.SequenceEqual(before) || records.Count != heapBefore.Count || records.Any(pair => !heapBefore.TryGetValue(pair.Key, out var raw) || !pair.Value.SequenceEqual(raw)))
            throw new InvalidDataException("Unsupported Neutralize Poison timed-list effect mutated state.");
        ItemStore.Put(data, TimedDamageQueue.SlowPointer, 0); records.Remove(unsupportedHandle);
    }

    static void SessionPath(NeImage image)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: 0x12345678, timeProvider: clock);
        session.Data[0x4d04] = 4; ItemStore.Put(session.Data, 0x4d00, 20); session.Data[0x4eb6] = 1; ItemStore.Put(session.Data, 0xb6, 1);
        short[] slots = Enumerable.Range(0, 10).Select(i => unchecked((short)ItemStore.Word(session.Data, 0x81c + i * 2))).ToArray();
        var learned = SpellLearningRules.Learn(session.Data.Slice(0x63a, 432), slots, 12, 4);
        for (int i = 0; i < slots.Length; i++) ItemStore.Put(session.Data, 0x81c + i * 2, unchecked((ushort)slots[i]));
        var before = session.Snapshot();
        int spellOffset = 0x63a + 12 * 12;
        if (learned.Message != 0x2a || before.Spells.Single(spell => spell.Index == 12) is not { Name: "Neutralize Poison", ManaCost: 3, CanCast: true } ||
            ItemStore.Word(session.Data, spellOffset + 6) != 50)
            throw new InvalidDataException("Learned Neutralize Poison is not exposed with its native name, cost, duration and cast action.");
        var started = session.CastSpell(12);
        if (started.Casting is not { SpellIndex: 12, Phase: "animation", Sequence: 0, Points.Length: 100 } frame ||
            started.Clock != before.Clock || started.Mana != before.Mana - 3)
            throw new InvalidDataException("Neutralize Poison did not begin its native particle animation and debit.");
        int frames = 0; OpeningSnapshot finished = started;
        while (finished.Casting is { } active)
        {
            if (++frames > 20) throw new InvalidDataException("Neutralize Poison animation did not finish.");
            clock.Advance(TimeSpan.FromMilliseconds(120));
            finished = session.AdvanceCast(active.Id, active.Sequence);
        }
        ushort elapsed = ActionCostRules.ScaleRatio(50, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        if (finished.Clock != before.Clock + elapsed || finished.Message != OriginalTextRecovery.Read(image, 900))
            throw new InvalidDataException("Neutralize Poison session cast differs in its native message or scaled action time.");
    }
}
