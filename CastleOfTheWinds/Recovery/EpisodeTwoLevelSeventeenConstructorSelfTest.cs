using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelSeventeenConstructorSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-sixteen-to-seventeen-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) !=
            "a5873ae8abfdbd640739f5557e9334ddd7780777b4163659e13330c5bb2b2ab8")
            throw new InvalidDataException("C2 level-seventeen constructor fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != games[1].Sha256 ||
            root.GetProperty("stair").GetProperty("index").GetByte() != 2 ||
            root.GetProperty("stair").GetProperty("x").GetByte() != 31 ||
            root.GetProperty("stair").GetProperty("y").GetByte() != 2)
            throw new InvalidDataException("C2 level-seventeen constructor fixture targets another executable or stair.");

        JsonElement input = root.GetProperty("generationStages").GetProperty("input");
        JsonElement expected = root.GetProperty("generationStages").GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("handle").GetUInt16(),
                entry => Convert.FromHexString(entry.GetProperty("hex").GetString()!));
        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, games[1]);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        RecoveredEpisodeTwoStartWorld actual = EpisodeTwoGeneratedLevelBuilder.Create(games[1], world, items, 0xee87675e);

        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("handle").GetUInt16(),
                entry => Convert.FromHexString(entry.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in actual.ObjectHandles) actualRecords[pair.Value] = actual.MapObjects[pair.Key];
        if (actual.Player.Data.Length != 65536 || !actual.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != expected.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-seventeen generated map, state, allocator or complete logical heap differs from native.");

        Console.WriteLine("PASS C2 level-seventeen constructor: exact native level-sixteen down-stair input, generated map, RNG, allocator and complete logical heap match.");
    }
}
