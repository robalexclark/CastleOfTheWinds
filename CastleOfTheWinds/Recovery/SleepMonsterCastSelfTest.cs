using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SleepMonsterCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/sleep-monster-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, targets = 0, cancellations = 0;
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
            var session = new OpeningGameSession(games[0], world, false, new OpeningCastingSelfTest.CastingClock(), null, handles);
            OpeningSnapshot state = session.CastSpell(23);
            bool proceed = trace.GetProperty("proceed").GetBoolean();
            if (state.Casting is { Phase: "confirmation" } prompt) state = session.ConfirmCast(prompt.Id, proceed);
            bool accepted = state.Casting is { Phase: "target", SpellIndex: 23 };
            if (accepted != (trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean())) throw new InvalidDataException("Sleep Monster overdraw decision differs from native.");
            Check(trace.GetProperty("pending")); Texts("entryTexts");
            if (state.Casting is { Phase: "target", SpellIndex: 23 } targetCast)
            {
                if (trace.GetProperty("canceled").GetBoolean()) { state = session.CancelTarget(targetCast.Id); cancellations++; }
                else
                {
                    var target = trace.GetProperty("target");
                    state = session.TargetSpell(targetCast.Id, target[0].GetInt16(), target[1].GetInt16()); targets++;
                }
            }
            Check(trace.GetProperty("after")); Texts("texts"); count++;

            void Texts(string key)
            {
                if (!session.Messages.SequenceEqual(trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!)))
                    throw new InvalidDataException($"Sleep Monster case{count} {key} message order differs: [{string.Join(" | ", session.Messages)}] / [{string.Join(" | ", trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!))}].");
            }
            void Check(JsonElement state)
            {
                byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0x98, 2), (0x32a, 10), (0x830, 2), (0xce2, 0x3000), (0x4154, 2), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4de0, 10), (0x4eac, 10), (0x4eb2, 10) })
                    if (!session.Data.Slice(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Sleep Monster case{count} data at 0x{offset:x} differs from native.");
                var actual = session.ItemRecords.Concat(session.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, session.MapObject(pair.Key).ToArray()))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (actual.Count != state.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException($"Sleep Monster case{count} heap count differs from native.");
                foreach (var pair in state.GetProperty("records").EnumerateObject())
                    if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"Sleep Monster case{count} heap record{pair.Name} differs from native.");
            }
        }
        if (count != 96) throw new InvalidDataException("Sleep Monster native cast cases are missing.");
        Console.WriteLine($"PASS Sleep Monster: {count} Episode I native entry/overdraw/target/cancel and scheduler cases, {targets} completed targets, {cancellations} cancellations, complete gameplay state and heap.");
    }
}
