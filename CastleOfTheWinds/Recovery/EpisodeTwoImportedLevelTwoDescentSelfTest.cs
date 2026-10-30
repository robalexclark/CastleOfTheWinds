using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoImportedLevelTwoDescentSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "cf73539dac74a69de657ac9a9e583284469ca828f345f6014485dbe648718b54";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-imported-level-two-descent-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 imported level-two descent fixture bytes changed.");
        using var gzip = new GZipStream(new MemoryStream(compressed), CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash,
            "C2 imported level-two descent fixture targets a different executable.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 imported level-two descent {property.Name} instructions changed.");
        }

        JsonElement source = root.GetProperty("source"), descent = root.GetProperty("descent");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        byte[] expectedData = Convert.FromHexString(descent.GetProperty("resultDataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(descent.GetProperty("allocations"));
        JsonElement generatorEntry = descent.GetProperty("generatorEntry")[0];
        byte[] generatorData = Convert.FromHexString(generatorEntry.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> generatorRecords = ReadAllocations(generatorEntry.GetProperty("allocations"));
        JsonElement[] nativeRandomCalls = descent.GetProperty("randomCalls").EnumerateArray().ToArray();
        Require(data.Length == 0x10000 && ItemStore.Word(data, 0x0096) == 2 &&
                source.GetProperty("allocations").GetArrayLength() == 27 &&
                expectedRecords.Count == 65 && ItemStore.Word(expectedData, 0x0096) == 3 &&
                ItemStore.Word(expectedData, 0x0388) == 48 && ItemStore.Word(expectedData, 0x038a) == 48 &&
                expectedData[0x4e22] == 15 && expectedData[0x4e23] == 39 &&
                generatorData.Length == 0x10000 && ItemStore.Word(generatorData, 0x0096) == 3 &&
                ItemStore.Word(generatorData, 0x0388) == 48 && ItemStore.Word(generatorData, 0x038a) == 48 &&
                generatorRecords.Count == 8 && nativeRandomCalls.Length == 366 &&
                nativeRandomCalls[0].GetProperty("bound").GetUInt16() == 10 &&
                descent.GetProperty("dosCalls").EnumerateArray().Select(call => call.GetInt32())
                    .SequenceEqual([0x2a, 0x2c, 0x2a]),
            "C2 imported level-two descent capture is incomplete.");
        byte[] coldSave = File.ReadAllBytes(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15.bin")));
        var coldWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], coldSave);
        var coldSession = new EpisodeTwoStartSession(games[1], coldWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, coldStartConnector: true,
            readLocalClock: () => new DateTime(2026, 10, 25, 10, 20, 30, 400));
        foreach (JsonElement routeAction in root.GetProperty("routeActions").EnumerateArray())
        {
            _ = coldSession.Move(routeAction.GetUInt16());
            if (coldSession.Snapshot().Story is not null) _ = coldSession.AdvanceStory();
        }
        Dictionary<ushort, byte[]> expectedSourceRecords = ReadAllocations(source.GetProperty("allocations"));
        int sourceDifference = Enumerable.Range(0, 0x6000)
            .FirstOrDefault(index => (index < 0x4186 || index >= 0x41a0) &&
                coldSession.World.Player.Data[index] != data[index], -1);
        Dictionary<ushort, byte[]> actualSourceRecords = SnapshotAllocations(coldSession.World);
        bool sourceRecordsMatch = AllocationsMatch(expectedSourceRecords, actualSourceRecords);
        Require(sourceDifference < 0 && sourceRecordsMatch,
            $"C2 cold application-save route differs from native source at 0x{sourceDifference:X4}; " +
            $"records={actualSourceRecords.Count}/{expectedSourceRecords.Count} match={sourceRecordsMatch}.");
        EpisodeTwoMoveResult coldDescent = coldSession.Move(descent.GetProperty("action").GetUInt16());
        Dictionary<ushort, byte[]> actualResultRecords = SnapshotAllocations(coldSession.World);
        int resultDifference = Enumerable.Range(0, 0x6000)
            .FirstOrDefault(index => (index < 0x4186 || index >= 0x41a0) &&
                coldSession.World.Player.Data[index] != expectedData[index], -1);
        Require(coldDescent.Moved && coldDescent.State.Level == 3 &&
                resultDifference < 0 &&
                AllocationsMatch(expectedRecords, actualResultRecords),
            $"C2 cold application-save route differs from native descent at 0x{resultDifference:X4}; " +
            $"records={actualResultRecords.Count}/{expectedRecords.Count}.");
        var session = new EpisodeTwoStartSession(games[1], CreateWorld(data,
            ReadAllocations(source.GetProperty("allocations"))), importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 25, 10, 20, 30, 400));
        EpisodeTwoMoveResult managed = session.Move(descent.GetProperty("action").GetUInt16());
        byte[] actualData = session.World.Player.Data;
        int difference = Enumerable.Range(0, 0x6000)
            .FirstOrDefault(index => actualData[index] != expectedData[index], -1);
        bool recordsMatch = expectedRecords.Count == session.World.Player.Items.Count &&
            expectedRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                record.AsSpan().SequenceEqual(pair.Value));
        Require(descent.GetProperty("nativeReturn").GetInt32() == 1 && managed.Moved &&
                managed.State.Level == 3 && difference < 0 && recordsMatch,
            $"C2 imported level-two descent differs from native at data 0x{difference:X4}; " +
            $"records={session.World.Player.Items.Count}/{expectedRecords.Count} match={recordsMatch}.");
        Console.WriteLine("PASS C2 imported level-two descent: cold page15 route matches native outside its established native-only 0x4186..0x419f range; action10 matches level3 data and all 65 records.");
    }

    static RecoveredEpisodeTwoStartWorld CreateWorld(byte[] data, Dictionary<ushort, byte[]> records)
    {
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        return new(new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement array) => array.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static Dictionary<ushort, byte[]> SnapshotAllocations(RecoveredEpisodeTwoStartWorld world)
    {
        var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        foreach ((byte index, ushort handle) in world.ObjectHandles)
            records[handle] = world.MapObjects[index].ToArray();
        return records;
    }

    static bool AllocationsMatch(Dictionary<ushort, byte[]> left, Dictionary<ushort, byte[]> right) =>
        left.Count == right.Count && left.All(pair => right.TryGetValue(pair.Key, out byte[]? record) &&
            record.AsSpan().SequenceEqual(pair.Value));

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
