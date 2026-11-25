using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class HealingCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games[0], "healing-cast-episode-1.json.gz", 0);
        RunFixture(games[0], "heal-medium-cast-episode-1.json.gz", 14);
        RunFixture(games[0], "healing-spell-cast-episode-1.json.gz", 30);
        RunFixture(games[0], "heal-major-cast-episode-1.json.gz", 27);
        SessionPath(games[0], 14, 6, "Heal Medium Wounds", 3, 60);
        SessionPath(games[0], 27, 12, "Heal Major Wounds", 4, 80);
        SessionPath(games[0], 30, 10, "Healing", 7, 100);
        Console.WriteLine("PASS complete Heal Minor/Medium/Major Wounds and Healing spell casts: 288 native entry, mana, animation/RNG, health, scheduler and full heap cases; learned index14/index27/index30 session casts.");
    }

    static void RunFixture(NeImage image, string fixture, int spellIndex)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixture));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input);
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException($"Spell{spellIndex} fixture belongs to a different executable.");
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
            var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image, handles);
            if (count == 0)
            {
                foreach (var (offset, value) in new (int, byte)[] { (0x63e + spellIndex * 12, 0xff), (0x63e + spellIndex * 12, 0xfe),
                             (0x4eb6, 4), (0x504, 1) })
                {
                    byte original = data[offset]; data[offset] = value; byte[] guarded = data.ToArray(); bool rejected = false;
                    try { Begin(levels, spellIndex, true, _ => throw new InvalidDataException("Rejected cast animated.")); }
                    catch (Exception error) when (error is ArgumentException or NotSupportedException) { rejected = true; }
                    if (!rejected || !data.SequenceEqual(guarded)) throw new InvalidDataException($"Unsupported spell{spellIndex} cast mutated state.");
                    data[offset] = original;
                }
                Action restore = levels.CaptureRollback();
                try
                {
                    // Native00e4 uses the duration operand; retain this formerly rejected51 input.
                    int offset = 0x640 + spellIndex * 12; data[offset] = 51;
                    uint clock = ItemStore.Read32(data, 0x3cfa);
                    ushort elapsed = SpellCastingRules.ScaleDuration(ItemStore.Word(data, offset), ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
                    if (!Begin(levels, spellIndex, true, finish =>
                        {
                            if (ItemStore.Read32(data, 0x3cfa) != clock) throw new InvalidDataException("Short healing cast charged before its effect.");
                            finish();
                        }) || ItemStore.Word(data, offset) != 51 || data[0x4eb6] == 1 && ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed))
                        throw new InvalidDataException($"Live healing spell{spellIndex} duration51 was not accepted with post-effect time.");
                }
                finally { restore(); }
            }
            int reads = 0; List<SpellAnimationPoint> drawn = [];
            bool accepted = Begin(levels, spellIndex, trace.GetProperty("proceed").GetBoolean(), finish =>
            {
                int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32(); reads++;
                uint random = ItemStore.Read32(data, 0x4eb2);
                short x = unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32));
                short y = unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32));
                do
                {
                    drawn.AddRange(SpellAnimationRules.Batch(true, x, y, ref random)); reads++;
                } while (SpellAnimationRules.Continue(start, (start + (reads - 1) * step) % 8640000));
                ItemStore.Put32(data, 0x4eb2, random);
                finish();
            });
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || reads != trace.GetProperty("clockReads").GetInt32() || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Spell{spellIndex} cast case{count} acceptance/animation/message order differs from native.");
            var pixels = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 31).ToArray();
            if (pixels.Length != drawn.Count || drawn.Where((point, i) => point.X != pixels[i][4].GetInt32() || point.Y != pixels[i][3].GetInt32()).Any())
                throw new InvalidDataException($"Spell{spellIndex} cast case{count} animation points differ from native.");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce8, 0xf6), (0x4eb2, 10) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Spell{spellIndex} cast case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException($"Spell{spellIndex} cast heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Spell{spellIndex} cast case{count} heap record{pair.Name} differs from native.");
            count++;
        }
        if (count != 72) throw new InvalidDataException($"Spell{spellIndex} cast cases missing.");
        bool Begin(LevelWorld levels, int index, bool proceed, Action<Action> animate) => levels.BeginHealingSpell(index, proceed, animate);
    }

    static void SessionPath(NeImage image, int index, ushort level, string name, int manaCost, ushort expectedHealth)
    {
        var clock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: 0x12345678, timeProvider: clock);
        session.Data[0x4d04] = (byte)level; ItemStore.Put(session.Data, 0x4d00, 20); ItemStore.Put(session.Data, 0x4cfc, 20); ItemStore.Put(session.Data, 0x4cfe, 100);
        session.Data[0x4eb6] = 1; ItemStore.Put(session.Data, 0xb6, 1);
        short[] slots = Enumerable.Range(0, 10).Select(i => unchecked((short)ItemStore.Word(session.Data, 0x81c + i * 2))).ToArray();
        if (!SpellLearningRules.Choices(session.Data.Slice(0x63a, 432), level).Contains(index))
            throw new InvalidDataException($"Spell index{index} is missing from its native level{level} choices.");
        var learned = SpellLearningRules.Learn(session.Data.Slice(0x63a, 432), slots, index, level);
        for (int i = 0; i < slots.Length; i++) ItemStore.Put(session.Data, 0x81c + i * 2, unchecked((ushort)slots[i]));
        var before = session.Snapshot(); int spellOffset = 0x63a + index * 12;
        var spell = before.Spells.Single(spell => spell.Index == index);
        if (learned.Message != 0x2a || !spell.CanCast || spell.Name != name || spell.ManaCost != manaCost ||
            ItemStore.Word(session.Data, spellOffset + 6) != 50)
            throw new InvalidDataException($"Learned spell index{index} is not exposed with its native name, cost, duration and cast action.");
        var started = session.CastSpell(index);
        if (started.Casting is not { Phase: "animation", Sequence: 0, Points.Length: 100 } frame || frame.SpellIndex != index ||
            started.Clock != before.Clock || started.Mana != before.Mana - manaCost)
            throw new InvalidDataException($"Spell index{index} did not begin its native particle animation and debit.");
        int frames = 0; OpeningSnapshot finished = started;
        while (finished.Casting is { } active)
        {
            if (++frames > 20) throw new InvalidDataException($"Spell index{index} animation did not finish.");
            clock.Advance(TimeSpan.FromMilliseconds(120)); finished = session.AdvanceCast(active.Id, active.Sequence);
        }
        ushort elapsed = ActionCostRules.ScaleRatio(50, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        if (finished.Health != expectedHealth || finished.Clock != before.Clock + elapsed || finished.Message != "You feel healthier!")
            throw new InvalidDataException($"Spell index{index} session cast differs in its native healing, message or scaled action time.");
    }
}
