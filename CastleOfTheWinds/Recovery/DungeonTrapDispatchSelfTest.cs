using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonTrapDispatchSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-trap-dispatch-episode-1.json.gz"));
        string populationPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var root = oracle.RootElement; var image = games[0];
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("populationSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(populationPath))))
            throw new InvalidDataException("Dungeon trap fixture source mismatch.");
        int count = 0; var kinds = new HashSet<byte>();
        foreach (var trace in root.GetProperty("cases").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle == 0) continue;
                handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle);
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, image, before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, image, handles);
            byte kind = trace.GetProperty("kind").GetByte(); kinds.Add(kind);
            int cell = 0xce2 + (trace.GetProperty("y").GetInt32() * 64 + trace.GetProperty("x").GetInt32()) * 3;
            string[] messages = levels.TriggerTrap(data[cell + 2]);
            var expectedMessages = trace.GetProperty("messages").EnumerateArray().Select(message =>
            {
                if (message.GetProperty("mode").GetInt32() != 0) throw new InvalidDataException("Dungeon trap fixture includes an unrecovered message mode.");
                return message.GetProperty("kind").GetString() switch
                {
                    "id" => OriginalTextRecovery.Read(image, message.GetProperty("id").GetUInt16()),
                    "text" => message.GetProperty("text").GetString()!,
                    _ => throw new InvalidDataException("Unknown native trap-message capture.")
                };
            }).ToArray();
            if (!messages.SequenceEqual(expectedMessages)) throw new InvalidDataException($"Dungeon trap case{count} message order differs from native.");
            byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Dungeon trap case{count} data{offset:x4} differs from native: {data[offset]:x2}/{expectedData[offset]:x2}.");
            if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException($"Dungeon trap case{count} allocation order differs from native.");
            var actualRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actualRecords.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = after.GetProperty("records");
            if (actualRecords.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException($"Dungeon trap case{count} heap count differs from native.");
            foreach (var pair in expectedRecords.EnumerateObject())
                if (!actualRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Dungeon trap case{count} heap record{pair.Name} differs from native.");
            if (count == 0)
            {
                byte[] trap = levels.World.MapObjects[data[cell + 2]]; trap[4] = (byte)((trap[4] & 0x80) | 8);
                byte[] savedData = data.ToArray(); var savedRecords = actualRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool refused = false; try { levels.TriggerTrap(data[cell + 2]); } catch (NotSupportedException) { refused = true; }
                var currentRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) currentRecords.Add(levels.FreeObjectHandle, new byte[8]);
                if (!refused || !data.SequenceEqual(savedData) || items.NextHandle != after.GetProperty("nextHandle").GetUInt16() ||
                    savedRecords.Count != currentRecords.Count || savedRecords.Any(pair => !currentRecords.TryGetValue(pair.Key, out var value) || !pair.Value.SequenceEqual(value)))
                    throw new InvalidDataException("Unsupported dungeon trap did not refuse before mutation.");
            }
            count++;
        }
        if (count != 14 || !kinds.SetEquals(Enumerable.Range(1, 7).Select(value => (byte)value)))
            throw new InvalidDataException("Dungeon trap fixture must cover generated trap types1..7.");
        Console.WriteLine($"PASS generated dungeon traps: {count} original dispatcher cases cover types1..7, game data through5fff, heap/RNG and ordered messages; unsupported types refuse without mutation.");
    }
}
