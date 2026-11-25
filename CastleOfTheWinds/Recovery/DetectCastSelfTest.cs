using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DetectCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games, "detect-cast-episode-1.json.gz", 1);
        RunFixture(games, "detect-traps-spell-cast-episode-1.json.gz", 9);
        SessionPath(games[0]);
        Console.WriteLine("PASS Detect Objects and Detect Traps spells: 144 complete native casts, animation/map state and learned session/API gating.");
    }

    static void RunFixture(NeImage[] games, string fixture, int spellIndex)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixture));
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
            var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0], handles);
            if (count == 0)
            {
                int spellOffset = 0x63e + spellIndex * 12;
                foreach (var (offset, value) in new (int, byte)[] { (spellOffset, 0xff), (spellOffset, 0xfe), (0x4eb6, 4), (0x504, 1) })
                {
                    byte original = data[offset]; data[offset] = value; byte[] guarded = data.ToArray(); bool rejected = false;
                    try { Begin(true, _ => throw new InvalidDataException("Rejected cast animated.")); }
                    catch (Exception error) when (error is ArgumentException or NotSupportedException) { rejected = true; }
                    if (!rejected || !data.SequenceEqual(guarded)) throw new InvalidDataException($"Unsupported Detect spell{spellIndex} mutated state.");
                    data[offset] = original;
                }
                Action restore = levels.CaptureRollback();
                try
                {
                    // Native00e4 reads a live word: this exact former low-byte45 input is duration301.
                    int offset = 0x640 + spellIndex * 12; data[offset] = 45;
                    uint clock = ItemStore.Read32(data, 0x3cfa);
                    ushort elapsed = SpellCastingRules.ScaleDuration(ItemStore.Word(data, offset), ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
                    bool animated = false;
                    if (!Begin(true, finish => { animated = true; finish(); }) || ItemStore.Word(data, offset) != 301 ||
                        (animated ? ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed) : !levels.Messages.Contains(OriginalTextRecovery.Read(games[0], 0x27f))))
                        throw new InvalidDataException($"Live Detect spell{spellIndex} duration301 lost its precharge/interruption behavior.");
                }
                finally { restore(); }
            }
            int reads = 0; List<ushort[]> drawn = [];
            bool accepted = Begin(trace.GetProperty("proceed").GetBoolean(), finish =>
            {
                short x = unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32 + 16));
                short y = unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32 + 16));
                reads++;
                for (int frame = 0; frame < 12; frame++)
                {
                    foreach (int radius in ObjectDetectionRules.AnimationRadii(frame))
                        drawn.Add(new ushort[] { unchecked((ushort)y), unchecked((ushort)(x - radius)), unchecked((ushort)y), unchecked((ushort)(x - radius)),
                            unchecked((ushort)(y + radius)), unchecked((ushort)(x + radius)), unchecked((ushort)(y - radius)), unchecked((ushort)(x - radius)) });
                    reads++;
                }
                finish();
            });
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || reads != trace.GetProperty("clockReads").GetInt32() || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Detect cast case{count} acceptance/animation/message order differs from native.");
            var arcs = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 23).ToArray();
            if (arcs.Length != drawn.Count || drawn.Where((arc, i) => !arc.SequenceEqual(arcs[i].EnumerateArray().Skip(1).Take(8).Select(value => value.GetUInt16()))).Any())
                throw new InvalidDataException($"Detect cast case{count} expanding/erasing arc geometry differs from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Detect cast case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Detect cast heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Detect cast case{count} heap record{pair.Name} differs from native.");
            count++;

            bool Begin(bool proceed, Action<Action> animate) => spellIndex == 1
                ? levels.BeginDetectSpell(proceed, animate)
                : levels.BeginDetectTrapsSpell(proceed, animate);
        }
        if (count != 72) throw new InvalidDataException("Detect cast cases missing.");
    }

    static void SessionPath(NeImage image)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: 0x12345678, timeProvider: clock);
        session.Data[0x4d04] = 4;
        short[] slots = Enumerable.Range(0, 10).Select(i => unchecked((short)ItemStore.Word(session.Data, 0x81c + i * 2))).ToArray();
        var learned = SpellLearningRules.Learn(session.Data.Slice(0x63a, 432), slots, 9, 4);
        for (int i = 0; i < slots.Length; i++) ItemStore.Put(session.Data, 0x81c + i * 2, unchecked((ushort)slots[i]));
        var before = session.Snapshot();
        if (learned.Message != 0x2a || before.Spells.Single(spell => spell.Index == 9) is not { Name: "Detect Traps", ManaCost: 2, CanCast: true } ||
            ItemStore.Word(session.Data, 0x640 + 9 * 12) != 300)
            throw new InvalidDataException("Learned Detect Traps is not exposed with its native name, cost, duration and cast action.");
        byte[] terrain = image.Data(image.Segments[20]); byte tile = Enumerable.Range(0, 256).Select(i => (byte)i).First(i => terrain[0x10f + i * 4] == 11);
        int x = session.Data[0x4d1d], y = session.Data[0x4d1c], width = ItemStore.Word(session.Data, 0x482), height = ItemStore.Word(session.Data, 0x480);
        int trapX = x + 1 < width ? x + 1 : x - 1; int cell = 0xce2 + (y * 64 + trapX) * 3; session.Data[cell] = tile; session.Data[cell + 1] = 0x10;
        var started = session.CastSpell(9);
        if (started.Casting is not { SpellIndex: 9, Phase: "animation", Sequence: 0, Arcs: [{ Radius: 16 }] } ||
            started.Clock != before.Clock + 300 || started.Mana != before.Mana - 2)
            throw new InvalidDataException("Detect Traps cast did not start its native 300-unit ring animation.");
        for (int sequence = 0; sequence < 12; sequence++)
        {
            var frame = session.Snapshot().Casting!; clock.Advance(TimeSpan.FromMilliseconds(140));
            var next = session.AdvanceCast(frame.Id, frame.Sequence);
            if (sequence < 11 && next.Casting?.Sequence != sequence + 1) throw new InvalidDataException("Detect Traps ring animation ended early.");
            if (sequence == 11 && (next.Casting is not null || !next.Message.EndsWith("You sense traps", StringComparison.Ordinal) ||
                (session.Data[cell + 1] & 2) == 0 || (session.Data[cell + 1] & 0x10) != 0))
                throw new InvalidDataException("Detect Traps did not reveal and narrate the native nearby trap.");
        }
    }
}
