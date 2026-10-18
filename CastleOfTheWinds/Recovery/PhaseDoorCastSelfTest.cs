using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class PhaseDoorCastSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/phase-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, animations = 0;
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
            int phase = 0;
            bool accepted = levels.BeginPhaseDoorSpell(trace.GetProperty("proceed").GetBoolean(),
                finish => Present(false, finish), finish => Present(true, finish));
            if (phase != trace.GetProperty("phases").GetArrayLength()) throw new InvalidDataException("Phase Door presentation gate differs.");
            if (accepted != (trace.GetProperty("prompted").GetInt32() == 0 || trace.GetProperty("proceed").GetBoolean())) throw new InvalidDataException("Phase Door acceptance differs from native.");
            Check(trace.GetProperty("after"), "completed"); Texts("texts"); count++;

            void Present(bool appear, Action finish)
            {
                var native = trace.GetProperty("phases")[phase++];
                if (native.GetProperty("appear").GetInt32() != (appear ? 1 : 0)) throw new InvalidDataException("Phase Door presentation order differs.");
                Check(native, appear ? "reappearance" : "disappearance"); animations++; finish();
            }
            void Texts(string key)
            {
                if (!levels.Messages.SequenceEqual(trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!)))
                    throw new InvalidDataException($"Phase Door case{count} {key} message order differs from native.");
            }
            void Check(JsonElement state, string stage)
            {
                byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0x98, 2), (0x3d84, 2), (0x4be8, 2), (0x4dde, 2), (0x3cf6, 2), (0x32a, 10), (0x830, 2), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4e1e, 10), (0x4eac, 2), (0x4eb2, 10) })
                    if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Phase Door case{count} {stage} state{offset:x} differs from native.");
                var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
                if (actual.Count != state.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Phase Door heap count differs from native.");
                foreach (var pair in state.GetProperty("records").EnumerateObject())
                    if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"Phase Door case{count} {stage} heap record{pair.Name} differs from native.");
            }
        }
        if (count != 72) throw new InvalidDataException("Phase Door cast cases missing.");
        Console.WriteLine($"PASS Phase Door cast engine: {count} native complete mana/overdraw/death, relocation/visibility, scheduler/calendar, RNG, messages and full heap cases; {animations} presentation callbacks.");
    }
}
