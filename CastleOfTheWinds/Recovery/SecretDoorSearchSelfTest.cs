using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SecretDoorSearchSelfTest
{
    public static void Run(NeImage[] games)
    {
        string fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/secret-door-search-episode-1.json.gz"));
        string fixedPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz"));
        using var file = File.OpenRead(fixturePath); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var fixture = JsonDocument.Parse(gzip);
        var root = fixture.RootElement; var image = games[0];
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("fixedCampaignSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixedPath))))
            throw new InvalidDataException("Secret-search fixture source mismatch.");

        string[] names = ["secret-wall-found", "secret-wall-roll-misses", "hidden-category11-found", "no-hidden-cell-nearby", "creature-turn-interrupts-search"];
        int count = 0;
        foreach (var trace in root.GetProperty("cases").EnumerateArray())
        {
            if (trace.GetProperty("name").GetString() != names[count]) throw new InvalidDataException("Secret-search fixture order changed.");
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject()
                .ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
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
            uint beforeClock = ItemStore.Read32(data, 0x3cfa), beforeRandom = ItemStore.Read32(data, 0x4eb2);
            levels.SearchNearby();

            var expectedMessages = trace.GetProperty("messages").EnumerateArray().Select(message =>
            {
                if (message.GetProperty("mode").GetInt32() != 0) throw new InvalidDataException("Secret-search fixture contains an unsupported message mode.");
                return OriginalTextRecovery.Read(image, message.GetProperty("id").GetUInt16());
            }).ToArray();
            if (!levels.Messages.SequenceEqual(expectedMessages)) throw new InvalidDataException($"Secret-search case {count} message order differs from native.");
            byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
            if (trace.GetProperty("name").GetString() == "creature-turn-interrupts-search")
            {
                int secretCell = 0xce2 + (8 * 64 + 12) * 3;
                if (!expectedMessages.SequenceEqual([OriginalTextRecovery.Read(image, 0x27f)]) || expectedData[secretCell] != 25 ||
                    ItemStore.Read32(expectedData, 0x3cfa) - beforeClock != 50 || ItemStore.Read32(expectedData, 0x4eb2) != beforeRandom)
                    throw new InvalidDataException("Native creature activity must interrupt search after50 units without revealing the wall or drawing search RNG.");
            }
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Secret-search case {count} data{offset:x4} differs from native: {data[offset]:x2}/{expectedData[offset]:x2}.");
            if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException($"Secret-search case {count} allocation cursor differs from native.");
            var actualRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actualRecords.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = after.GetProperty("records");
            if (actualRecords.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException($"Secret-search case {count} heap count differs from native.");
            foreach (var pair in expectedRecords.EnumerateObject())
                if (!actualRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Secret-search case {count} heap record {pair.Name} differs from native.");
            count++;
        }
        if (count != 5) throw new InvalidDataException("Secret-search fixture must contain all five native cases.");
        Console.WriteLine("PASS secret search: five native level-nine cases match the 600-unit action, creature interruption, clock/RNG, map, heap and messages.");
    }
}
