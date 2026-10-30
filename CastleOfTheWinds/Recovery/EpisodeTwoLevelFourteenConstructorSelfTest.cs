using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelFourteenConstructorSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-to-fourteen-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) !=
            "89fd9b4279fcab28baa6e61291b5843f587485c2c47198d38fb791ae13e9c9c3")
            throw new InvalidDataException("C2 level-fourteen constructor fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != games[1].Sha256 ||
            root.GetProperty("stair").GetProperty("index").GetByte() != 2 ||
            root.GetProperty("stair").GetProperty("x").GetByte() != 17 ||
            root.GetProperty("stair").GetProperty("y").GetByte() != 54)
            throw new InvalidDataException("C2 level-fourteen constructor fixture targets another executable or stair.");

        VerifyBaseRoomMap(games[1], root.GetProperty("specialRoomCalls")[0]);
        VerifyBaseRoom(games[1], root.GetProperty("specialRoomCalls")[0], root.GetProperty("baseRoomResult"));

        JsonElement input = root.GetProperty("generationStages").GetProperty("input");
        JsonElement expected = root.GetProperty("generationStages").GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadRecords(input.GetProperty("allocations"));
        ushort playerHandle = ItemStore.Word(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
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
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in actual.ObjectHandles) actualRecords[pair.Value] = actual.MapObjects[pair.Key];
        if (actual.Player.Data.Length != 65536 || !actual.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != expected.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-fourteen generated map, state, allocator or complete logical heap differs from native.");

        Console.WriteLine("PASS C2 level-fourteen constructor: exact native level-thirteen down-stair input, generated map, RNG, allocator and complete logical heap match.");
    }

    static Dictionary<ushort, byte[]> ReadRecords(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static string Describe(Dictionary<ushort, byte[]> records) => string.Join(',', records.OrderBy(pair => pair.Key)
        .Select(pair => $"{pair.Key:x4}:{pair.Value.Length}:{Convert.ToHexString(pair.Value.AsSpan(0, Math.Min(4, pair.Value.Length)))}"));

    static void VerifyBaseRoom(NeImage image, JsonElement call, JsonElement expected)
    {
        byte[] data = Convert.FromHexString(call.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadRecords(call.GetProperty("allocations"));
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
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(call.GetProperty("nextHandle").GetUInt16());
        uint random = call.GetProperty("random").GetUInt32();
        EpisodeTwoSpecialRoomBuilder.ApplyLevelFourteenBaseRoom(image, data, items, objects, handles, ref random);
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in handles) actualRecords[pair.Value] = objects[pair.Key];
        if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            random != ItemStore.Read32(expectedData, 0x4fca) ||
            items.NextHandle != expected.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level-fourteen base room differs from native; RNG {random:x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, next handle {items.NextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}, records {Describe(actualRecords)}/{Describe(expectedRecords)}, first record delta {string.Join(';', expectedRecords.Where(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? value) || !value.AsSpan().SequenceEqual(pair.Value)).Take(4).Select(pair => $"{pair.Key:x4}:{(actualRecords.TryGetValue(pair.Key, out byte[]? value) ? Convert.ToHexString(value) : "missing")}/{Convert.ToHexString(pair.Value)}"))}.");
    }

    static void VerifyBaseRoomMap(NeImage image, JsonElement call)
    {
        byte[] data = Convert.FromHexString(call.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadRecords(call.GetProperty("allocations"));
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
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(call.GetProperty("nextHandle").GetUInt16());
        uint random = call.GetProperty("random").GetUInt32();
        if (!EpisodeTwoSpecialRoomBuilder.ApplyCapturedRoom(image, data, items, objects, handles, ref random, 14, out _))
            throw new InvalidDataException("C2 native level-fourteen base room was not placed.");
        JsonElement expected = call.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in handles) actualRecords[pair.Value] = objects[pair.Key];
        if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            random != ItemStore.Read32(expectedData, 0x4fca) ||
            items.NextHandle != expected.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level-fourteen base-room placement differs from native; RNG {random:x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, next handle {items.NextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
    }
}
