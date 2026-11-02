using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedSpiderTurnSelfTest
{
    const string FixtureHash = "9d363113f9c0862cf74d6b2db7dcae5eae722013a46d188ce860ef73dcda3907";
    const string ResultHash = "ed45360a0351bdf58b84d83025ca430ddb9738bf38261cec987e7b9d0774b5c8";
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-spider-turn-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 native Spider-turn fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(new ushort[] { 5, 1, 5 }) &&
                root.GetProperty("steps")[2].GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()).SequenceEqual(["The Giant Trapdoor Spider bites you!"]),
            "C2 native Spider-turn fixture source or outcome changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] segment = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 Spider native {property.Name} bytes changed.");
        }

        JsonElement state = root.GetProperty("input");
        byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(state.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var session = new EpisodeTwoStartSession(games[1], world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true);

        JsonElement[] steps = root.GetProperty("steps").EnumerateArray().ToArray();
        foreach (JsonElement step in steps)
        {
            EpisodeTwoMoveResult result = session.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string[] messages = step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            string actualMessage = string.Join("\n", messages);
            if (!result.Moved || result.Message != (actualMessage.Length == 0 ? null : actualMessage) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 generated Spider action {step.GetProperty("action").GetUInt16()} differs from native movement, actor, message or heap state.");
        }
        Console.WriteLine("PASS C2 generated level-three Spider: three native floor moves reproduce the due scheduled bite, clock, RNG, messages, gameplay data and complete heap.");
    }

    static Dictionary<ushort, byte[]> SessionRecords(EpisodeTwoStartSession session)
    {
        var records = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!records.TryAdd(pair.Value, session.World.MapObjects[pair.Key]) &&
                !records[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 Spider-turn map-object record conflicts with its item heap record.");
        return records;
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
