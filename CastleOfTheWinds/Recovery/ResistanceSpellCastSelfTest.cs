using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ResistanceSpellCastSelfTest
{
    static readonly string[] Names = ["Resist Fire", "Resist Cold", "Resist Lightning", "Resist Acid", "Resist Fear"];

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/resistance-spell-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(input);
        byte[] palette = games[0].Data(games[0].Segments[21]); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            int spellIndex = trace.GetProperty("spellIndex").GetInt32(); var before = trace.GetProperty("before");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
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
            if (spellIndex is 21 or 22)
            {
                byte[] guarded = data.ToArray(); bool refused = false;
                try { levels.BeginResistanceSpell(spellIndex, true, _ => throw new InvalidDataException("Disabled resistance spell animated.")); }
                catch (NotSupportedException) { refused = true; }
                if (!refused || !data.SequenceEqual(guarded)) throw new InvalidDataException($"Disabled native resistance spell{spellIndex} mutated state.");
                count++; continue;
            }
            if (count == 0)
            {
                Action restore = levels.CaptureRollback();
                try
                {
                    // Native00e4 uses the operand, not the shipped50 profile; retain former valid-1.
                    int offset = 0x640 + spellIndex * 12;
                    ushort changed = unchecked((ushort)(ItemStore.Word(data, offset) - 1)); ItemStore.Put(data, offset, changed);
                    uint clock = ItemStore.Read32(data, 0x3cfa);
                    ushort elapsed = SpellCastingRules.ScaleDuration(changed, ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
                    if (!levels.BeginResistanceSpell(spellIndex, true, finish =>
                        {
                            if (ItemStore.Read32(data, 0x3cfa) != clock) throw new InvalidDataException("Short resistance cast charged before its effect.");
                            finish();
                        }) || ItemStore.Word(data, offset) != changed || ItemStore.Read32(data, 0x3cfa) != unchecked(clock + elapsed))
                        throw new InvalidDataException("Live resistance duration49 did not charge its native post-effect time.");
                }
                finally { restore(); }
            }
            int animationReads = 0; List<SpellAnimationPoint> drawn = [];
            bool accepted = levels.BeginResistanceSpell(spellIndex, trace.GetProperty("proceed").GetBoolean(), finish =>
            {
                int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32(); animationReads++;
                uint random = ItemStore.Read32(data, 0x4eb2);
                short x = unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32));
                short y = unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32));
                do { drawn.AddRange(SpellAnimationRules.Batch(true, x, y, ref random)); animationReads++; }
                while (SpellAnimationRules.Continue(start, (start + (animationReads - 1) * step) % 8640000));
                ItemStore.Put32(data, 0x4eb2, random); finish();
            });
            bool expectedAccepted = trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean();
            if (accepted != expectedAccepted || animationReads != trace.GetProperty("clockReads").GetInt32() ||
                !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Resistance spell{spellIndex} case{count} acceptance, animation or text differs from native.");
            var pixels = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 31).ToArray();
            if (pixels.Length != drawn.Count) throw new InvalidDataException($"Resistance spell{spellIndex} case{count} animation count differs from native.");
            for (int i = 0; i < drawn.Count; i++)
            {
                var point = drawn[i]; var native = pixels[i]; uint color = BinaryPrimitives.ReadUInt32LittleEndian(palette.AsSpan(0x2641 + point.PaletteIndex * 4));
                if (point.X != native[4].GetInt32() || point.Y != native[3].GetInt32() ||
                    (color & 0xffff) != native[1].GetUInt32() || (color >> 16) != native[2].GetUInt32())
                    throw new InvalidDataException($"Resistance spell{spellIndex} case{count} particle{ i } differs from native.");
            }
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4cfc, 0x28), (0x4918, 10), (0x4ce6, 2), (0x4e1e, 10), (0x4eb2, 4), (0x4eb6, 2), (0x4d28, 1), (0x4d8e, 80) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Resistance spell{spellIndex} case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Resistance spell heap next handle differs from native.");
            var expectedRecords = after.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            if (actual.Count != expectedRecords.Count || actual.Any(pair => !expectedRecords.TryGetValue(pair.Key, out byte[]? raw) || !pair.Value.SequenceEqual(raw)))
                throw new InvalidDataException($"Resistance spell{spellIndex} case{count} retained heap differs from native.");
            count++;
        }
        if (count != 40) throw new InvalidDataException("Resistance spell native cases are missing.");
        SessionPath(games[0]);
        Console.WriteLine("PASS resistance spells: 24 native full-cast replays for learnable indices18–20; 16 native-only direct-dispatch cases for disabled indices21/22 remain guarded; three learned-session routes.");
    }

    static void SessionPath(NeImage image)
    {
        for (int offset = 0; offset < Names.Length; offset++)
        {
            int index = offset + 18; var clock = new OpeningCastingSelfTest.CastingClock();
            var session = new OpeningGameSession(image, [45, 45, 45, 45], startingSpell: 1, randomSeed: (uint)(0x12345678 + index), timeProvider: clock);
            if (index is 21 or 22)
            {
                if (SpellLearningRules.Choices(session.Data.Slice(0x63a, 432), ushort.MaxValue).Contains(index) || session.Snapshot().Spells.Any(spell => spell.Index == index))
                    throw new InvalidDataException($"Disabled spell {Names[offset]} entered the native learning/cast list.");
                byte[] unchanged = session.Data.ToArray(); bool refused = false;
                try { session.CastSpell(index); } catch (ArgumentException) { refused = true; }
                if (!refused || !session.Data.SequenceEqual(unchanged)) throw new InvalidDataException($"Disabled spell {Names[offset]} did not refuse before mutation.");
                continue;
            }
            ReadOnlySpan<byte> table = session.Data.Slice(0x63a, 432); int learnLevel = 1;
            while (learnLevel < 256 && !SpellLearningRules.Choices(table, (ushort)learnLevel).Contains(index)) learnLevel++;
            if (learnLevel == 256) throw new InvalidDataException($"{Names[offset]} has no native learn level.");
            ushort level = (ushort)learnLevel;
            ItemStore.Put(session.Data, 0x4d00, 1000); ItemStore.Put(session.Data, 0x4d04, level);
            short[] slots = Enumerable.Range(0, 10).Select(slot => unchecked((short)ItemStore.Word(session.Data, 0x81c + slot * 2))).ToArray();
            var learned = SpellLearningRules.Learn(session.Data.Slice(0x63a, 432), slots, index, level);
            if (!learned.NewlyLearned || learned.Message != 0x2a) throw new InvalidDataException($"{Names[offset]} did not enter through native spell learning.");
            for (int slot = 0; slot < slots.Length; slot++) ItemStore.Put(session.Data, 0x81c + slot * 2, unchecked((ushort)slots[slot]));
            ItemStore.Put(session.Data, 0x4918 + offset * 2, 0); ItemStore.Put(session.Data, 0x4ce6, 0);
            var position = session.Snapshot(); int left = Math.Max(0, position.X - 1), top = Math.Max(0, position.Y - 2);
            ItemStore.Put(session.Data, 0x3d84, unchecked((ushort)left)); ItemStore.Put(session.Data, 0x4be8, unchecked((ushort)top));
            var before = session.Snapshot(); var view = before.Spells.Single(spell => spell.Index == index);
            if (view is not { CanCast: true } || view.Name != Names[offset]) throw new InvalidDataException($"Learned {Names[offset]} is not exposed with a Cast action.");
            var started = session.CastSpell(index); var animation = started.Casting;
            ushort time = ItemStore.Word(session.Data, 0x640 + index * 12);
            ushort elapsed = ActionCostRules.ScaleRatio(time, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
            if (animation is not { Phase: "animation", Sequence: 0, Points.Length: 100 } || animation.SpellIndex != index ||
                started.Mana != before.Mana - view.ManaCost || started.Clock != before.Clock || ItemStore.Word(session.Data, 0x4918 + offset * 2) != 0)
                throw new InvalidDataException($"{Names[offset]} did not defer its effect and time behind the native animation.");
            int screenX = (before.X - left) * 32, screenY = (before.Y - top) * 32;
            if (animation.Points.Any(point => point.X < screenX || point.X >= screenX + 32 || point.Y < screenY || point.Y >= screenY + 32))
                throw new InvalidDataException($"{Names[offset]} animation did not use the visible player tile coordinates.");
            clock.Advance(TimeSpan.FromSeconds(1)); var finished = session.AdvanceCast(animation.Id, animation.Sequence);
            ushort duration = unchecked((ushort)(level + 10));
            if (finished.Casting is not null || finished.Clock != started.Clock + elapsed || ItemStore.Word(session.Data, 0x4918 + offset * 2) != 1 ||
                ItemStore.Word(session.Data, 0x4e1e) != duration || ItemStore.Word(session.Data, 0x4e20) != 35 + offset ||
                finished.Message != $"You feel more resistant to {new[] { "Fire", "Cold", "Lightning", "Acid", "Fear" }[offset]}!")
                throw new InvalidDataException($"{Names[offset]} did not apply its native resistance and level+10 expiry after animation.");
        }
    }
}
