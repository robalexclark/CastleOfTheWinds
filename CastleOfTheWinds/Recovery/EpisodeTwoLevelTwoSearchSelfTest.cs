using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelTwoSearchSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string EntryFixtureHash = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11";
    const string FixtureHash = "53de00ccd7c3a505bfc2af9ffa6810b3d54ca25270107342590f3b4bdc480ddd";
    const string ResultHash = "738f449aa31046f7e8c2648594968961d6d6f30c317d25dc6b8ad21d2808832c";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-two-search-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 level-two Search fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == EntryFixtureHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash,
            "C2 level-two Search fixture targets a different executable, source or result.");

        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = games[1].Data(games[1].Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    value.GetProperty("sha256").GetString(),
                $"C2 level-two Search native instruction slice {slice.Name} changed.");
        }

        Require(root.GetProperty("cases").GetArrayLength() == 2,
            "C2 level-two Search fixture case count changed.");
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
            Replay(games[1], trace);
        Console.WriteLine("PASS C2 level-two Search: entry and adjacent-link candidate 600-unit native schedulers and all 64 retained allocations match; Search does not activate the candidate tile.");
    }

    static void Replay(NeImage image, JsonElement trace)
    {
        JsonElement input = trace.GetProperty("input"), native = trace.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        var player = new RecoveredEpisodeTwoNewPlayer(sourceData, Word(sourceData, 0x4ef0), sourceRecords);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0 || !sourceRecords.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)Word(sourceData, 0x0388),
            (short)Word(sourceData, 0x038a), new(sourceData[0x4e23], sourceData[0x4e22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult managed;
        try { managed = session.Move(42); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 level-two Search did not replay its native 600-unit scheduler path.", exception);
        }

        byte[] managedData = session.World.Player.Data;
        int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => managedData[index] != nativeData[index], -1);
        int candidateCell = 0x0cf2 + (14 * 64 + 9) * 3;
        Require(difference < 0 && nativeData[candidateCell] == 0x14 && nativeData[candidateCell + 1] == 0 &&
                nativeData[candidateCell + 2] == 0 && nativeRecords.Count == sourceRecords.Count &&
                session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                managed.Moved && managed.Message is null && native.GetProperty("statusCalls").GetArrayLength() == 0 &&
                BinaryPrimitives.ReadUInt32LittleEndian(managedData.AsSpan(0x3d0a)) == 0x8b2 &&
                BinaryPrimitives.ReadUInt32LittleEndian(managedData.AsSpan(0x4fca)) == 0x22dc176b,
            $"C2 level-two Search {trace.GetProperty("name").GetString()} differs from native state at 0x{difference:x4}, retained heap or scheduler result.");
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement array) => array.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
