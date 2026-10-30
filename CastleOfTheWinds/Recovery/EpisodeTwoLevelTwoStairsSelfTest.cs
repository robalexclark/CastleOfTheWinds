using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelTwoStairsSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string EntryFixtureHash = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11";
    const string FixtureHash = "acc5e2e6fec600901a7901723af938fc98abdf3a74cffc67c0e21da4ecdbc551";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-two-stairs-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 level-two stairs fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == EntryFixtureHash &&
                root.GetProperty("cases").GetArrayLength() == 4,
            "C2 level-two stairs fixture targets a different executable or source state.");
        JsonElement slice = root.GetProperty("instructionSlices").GetProperty("playerAction");
        byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                slice.GetProperty("sha256").GetString(),
            "C2 level-two stair action instructions changed.");

        JsonElement input = root.GetProperty("input");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        string[] expected = ["No stairs up here", "No stairs down here", "", "No stairs down here"];
        int index = 0;
        foreach (JsonElement native in root.GetProperty("cases").EnumerateArray())
        {
            ushort action = native.GetProperty("action").GetUInt16();
            string message = expected[index++];
            byte[] caseInput = sourceData.ToArray();
            if (native.GetProperty("inputPosition").ValueKind == JsonValueKind.Array)
            {
                caseInput[0x4e23] = native.GetProperty("inputPosition")[0].GetByte();
                caseInput[0x4e22] = native.GetProperty("inputPosition")[1].GetByte();
            }
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            EpisodeTwoStartSession session = CreateSession(games[1], caseInput, sourceRecords);
            EpisodeTwoMoveResult managed = session.Move(action);
            int expectedStatusCount = message.Length == 0 ? 0 : 1;
            Require(!managed.Moved && managed.Message == (message.Length == 0 ? null : message) &&
                    native.GetProperty("returnAx").GetInt32() == 0 &&
                    session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                    nativeRecords.Count == sourceRecords.Count && session.World.Player.Items.Count == nativeRecords.Count &&
                    nativeRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                        record.AsSpan().SequenceEqual(pair.Value)) &&
                    native.GetProperty("statusCalls").GetArrayLength() == expectedStatusCount &&
                    (expectedStatusCount == 0 || native.GetProperty("statusCalls")[0][1].GetString() == message) &&
                    native.GetProperty("userCalls").GetArrayLength() == 0,
                $"C2 level-two entry action{action} differs from its native blocked/no-stairs response.");
        }
        Console.WriteLine("PASS C2 level-two entry: blocked link-cell approach and native no-stairs responses match.");
    }

    static EpisodeTwoStartSession CreateSession(NeImage image, byte[] data, Dictionary<ushort, byte[]> records)
    {
        var player = new RecoveredEpisodeTwoNewPlayer(data.ToArray(), Word(data, 0x4ef0), records);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = Word(data, 0x4a66 + index * 2);
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)Word(data, 0x0388),
            (short)Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
        return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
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
