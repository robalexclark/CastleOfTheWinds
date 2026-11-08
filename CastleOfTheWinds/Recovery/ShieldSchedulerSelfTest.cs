using CastleOfTheWinds.Game;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ShieldSchedulerSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shield-scheduler-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, attributeRecoveries = 0, worldEffectExpiries = 0; var attributeRecoveryScenarios = new HashSet<string>(); var worldEffectScenarios = new HashSet<string>(); bool levitationExpiry = false; bool[] resistanceExpiries = new bool[5];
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
            if (count == 0)
            {
                ushort original = ItemStore.Word(data, 0x4e20); ItemStore.Put(data, 0x4e20, 41);
                byte[] guarded = data.ToArray(); bool rejected = false;
                try { levels.AdvanceTurns(50); } catch (NotSupportedException) { rejected = true; }
                if (!rejected || !data.SequenceEqual(guarded)) throw new InvalidDataException("Unsupported active expiry partially advanced time/state.");
                ItemStore.Put(data, 0x4e20, original);
            }
            var result = levels.AdvanceTurns(trace.GetProperty("elapsed").GetUInt16(), trace.GetProperty("stop").GetBoolean());
            if (result.NativeResult != trace.GetProperty("success").GetBoolean() || !levels.Messages.SequenceEqual(trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!)))
                throw new InvalidDataException($"Shield scheduler case{count} result/message order differs from native: result {result.NativeResult}/{trace.GetProperty("success").GetBoolean()}, messages [{string.Join("|", levels.Messages)}]/[{string.Join("|", trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()))}].");
            if (trace.TryGetProperty("effect", out var effect))
            {
                if (effect.GetString() == "levitation") levitationExpiry = true;
                else if (effect.GetString() == "resistance") resistanceExpiries[trace.GetProperty("resistanceType").GetInt32() - 35] = true;
                else if (effect.GetString() == "attributeRecovery")
                {
                    attributeRecoveries++;
                    attributeRecoveryScenarios.Add(trace.GetProperty("scenario").GetString()!);
                }
                else if (effect.GetString() == "worldEffect")
                {
                    worldEffectExpiries++;
                    worldEffectScenarios.Add(trace.GetProperty("scenario").GetString()!);
                }
            }
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4918, 0x2c), (0x4c52, 7), (0x4cfc, 18), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eb2, 10), (0x4154, 2), (0x4de0, 10), (0x4eba, 2), (0x504, 6) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                    throw new InvalidDataException($"Shield scheduler case{count} state{offset:x} differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Shield scheduler heap count differs from native.");
            var timedListHandles = new[] { ItemStore.Word(expected, TimedDamageQueue.SlowPointer), ItemStore.Word(expected, TimedDamageQueue.FastPointer) }.Where(handle => handle != 0).ToHashSet();
            foreach (var pair in after.GetProperty("records").EnumerateObject())
            {
                ushort handle = ushort.Parse(pair.Name);
                if (!actual.TryGetValue(handle, out var raw)) throw new InvalidDataException($"Shield scheduler case{count} heap record{pair.Name} differs from native.");
                byte[] expectedRaw = Convert.FromHexString(pair.Value.GetString()!);
                int logicalLength = timedListHandles.Contains(handle) ? TimedEffectRules.HeaderBytes + ItemStore.Word(expectedRaw, 0) * TimedEffectRules.EntryBytes : expectedRaw.Length;
                if (!raw.AsSpan(0, logicalLength).SequenceEqual(expectedRaw.AsSpan(0, logicalLength)))
                    throw new InvalidDataException($"Shield scheduler case{count} heap record{pair.Name} differs from native.");
            }
            if (items.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Shield scheduler allocation counter differs from native.");
            count++;
        }
        var expectedAttributeScenarios = Enumerable.Range(0, 4)
            .SelectMany(attribute => new[] { 1, 5, 6, 10 }.Select(amount => $"attribute{attribute}-modifier2-minus{amount}"))
            .Concat(["all-four-attributes", "before-hour-boundary", "single-unit-hour-rollover", "other-modifier-components-stay", "positive-modifier-stays", "one-callback-for-long-advance"]);
        var expectedWorldEffectScenarios = new[] { "world-effect-before-expiry", "world-effect-wake-visible", "world-effect-strength-visible", "world-effect-agility-visible", "world-effect-strength-hidden", "world-effect-inactive-target", "world-effect-equal-time-order", "world-effect-object-reveal", "world-effect-clear-timed-poison" };
        if (count != 109 || worldEffectExpiries != 9 || !expectedWorldEffectScenarios.ToHashSet().SetEquals(worldEffectScenarios) || !worldEffectScenarios.Contains("world-effect-object-reveal") || !worldEffectScenarios.Contains("world-effect-clear-timed-poison") || attributeRecoveries != 22 || !expectedAttributeScenarios.ToHashSet().SetEquals(attributeRecoveryScenarios) ||
            !levitationExpiry || resistanceExpiries.Any(expiry => !expiry)) throw new InvalidDataException("Shield, Detect Monsters, Levitation, resistance or attribute-recovery scheduler cases missing.");
        Console.WriteLine($"PASS live expiry scheduler: {count} complete native scheduler/calendar/result/message/effect/heap cases including {worldEffectExpiries} world-effect expiries with object detection and timed-poison clearing, {attributeRecoveries} hourly negative-Modifier2 recoveries, Levitation and type35–39 resistance, plus unsupported-effect rejection before mutation.");
    }
}
