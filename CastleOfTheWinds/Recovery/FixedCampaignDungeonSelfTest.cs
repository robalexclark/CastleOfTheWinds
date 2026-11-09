using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class FixedCampaignDungeonSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var root = oracle.RootElement; var image = games[0];
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 || image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Fixed campaign dungeon fixture source mismatch.");
        var initialRecords = root.GetProperty("initialRecords").EnumerateObject()
            .ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        ushort initialNextHandle = root.GetProperty("initialNextHandle").GetUInt16();
        int count = 0; var levels = new HashSet<ushort>();
        foreach (var trace in root.GetProperty("cases").EnumerateArray())
        {
            ushort level = trace.GetProperty("level").GetUInt16(); levels.Add(level);
            byte[] before = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            byte[] data = new byte[65536]; before.CopyTo(data, 0);
            var records = initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
            var items = new ItemStore(world, image, initialNextHandle);
            var recovered = FixedCampaignDungeonRecovery.Read(image, level);
            if (level == 7)
            {
                int connections = 0x3d86 + level * 36 + 12;
                if (!data.AsSpan(connections, 4).SequenceEqual(new byte[] { 10, 22, 1, 2 }) ||
                    !data.AsSpan(connections + 4, 4).SequenceEqual(new byte[] { 11, 22, 1, 3 }) ||
                    !data.AsSpan(connections + 8, 4).SequenceEqual(new byte[] { 0, 11, 8, 0 }))
                    throw new InvalidDataException("Fixed level7 native town-return and north-exit connections changed.");
            }
            if (level == 21)
            {
                var exits = recovered.Objects.Where(obj => obj.State[5] >> 2 == 7).ToArray();
                if (exits.Length != 1 || exits[0].Position != new MapPosition(13, 0) ||
                    recovered.Objects.Count(obj => obj.State[5] >> 2 == 11) != 5)
                    throw new InvalidDataException("Burned-town constructor must retain its north return exit and five scenery objects.");
            }
            var built = FixedCampaignDungeonBuilder.Create(image, world, items);
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetString()!);
            if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData))
                throw new InvalidDataException($"Fixed level {level} case {count} data differs from its native constructor.");
            if (items.NextHandle != trace.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"Fixed level {level} case {count} allocation cursor differs from native.");
            if (ItemStore.Read32(data, 0x4eb2) != trace.GetProperty("random").GetUInt32())
                throw new InvalidDataException($"Fixed level {level} case {count} RNG differs from native.");
            byte[] expectedMap = Convert.FromHexString(trace.GetProperty("map").GetString()!);
            if (!data.AsSpan(0xce2, expectedMap.Length).SequenceEqual(expectedMap) || built.World.MapObjects.Count != trace.GetProperty("objects").GetArrayLength())
                throw new InvalidDataException($"Fixed level {level} case {count} map or object count differs from native.");
            var actualRecords = items.Records.Concat(built.Handles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, built.World.MapObjects[pair.Key])))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            ushort freeObject = ItemStore.Word(data, 0x4960);
            if (freeObject != 0) actualRecords.Add(freeObject, new byte[8]);
            var expectedRecords = trace.GetProperty("records");
            if (actualRecords.Count != expectedRecords.EnumerateObject().Count())
                throw new InvalidDataException($"Fixed level {level} case {count} retained heap count differs from native.");
            foreach (var pair in expectedRecords.EnumerateObject())
                if (!actualRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Fixed level {level} case {count} heap record {pair.Name} differs from native: {Convert.ToHexString(raw ?? [])}/{pair.Value.GetString()}.");
            if (recovered.Objects.Length != (level == 7 ? 19 : level == 8 ? 5 : level == 21 ? 6 : 1))
                throw new InvalidDataException($"Fixed level {level} object descriptors changed.");
            count++;
        }
        if (count != 32 || !levels.SetEquals(new ushort[] { 7, 8, 9, 21 }))
            throw new InvalidDataException("Fixed campaign fixture must contain eight constructor cases for levels 7, 8, 9 and 21.");
        Console.WriteLine($"PASS fixed campaign maps: {count} native constructor traces match map data, object records, actors, registry, RNG and allocation for levels7–9 and21.");
    }
}
