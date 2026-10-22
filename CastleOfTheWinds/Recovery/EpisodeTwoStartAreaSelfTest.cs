using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoStartAreaSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "d7659882ae19988f5b99af8336a361374a173f60685dbf7ad9013e1b9545d766";
    const string LevelOneResultHash = "ced608f15d6d0d3e100c6311140af77b7fa390e44b9925c4e2a9aebf3f81da60";
    static readonly Dictionary<string, int> Segments = new()
    {
        ["1010"] = 2, ["1038"] = 7, ["1040"] = 8, ["1070"] = 14,
        ["1088"] = 17, ["1090"] = 18, ["10a8"] = 21, ["10b0"] = 22
    };

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash, "Episode Two start-area fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-start-area-oracle.json"));
        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash, "Episode Two native start-area oracle identity changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            int segmentNumber = Segments[info.GetProperty("segment").GetString()!];
            byte[] bytes = image.Data(image.Segments[segmentNumber]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two native instruction slice {slice.Name} changed.");
        }

        CompareArea(image, root, 0, 33, ResultHash);
        CompareArea(image, root.GetProperty("level1"), 1, 2, LevelOneResultHash);
        Reject(() => _ = EpisodeTwoStartAreaRecovery.Read(games[0]));
        RecoveredEpisodeTwoStartArea levelTwo = EpisodeTwoStartAreaRecovery.Read(image, 2);
        Require(levelTwo.Width == 25 && levelTwo.Height == 25 && levelTwo.Start == new MapPosition(12, 24) &&
                levelTwo.Objects.Select(item => item.Position).SequenceEqual([
                    new MapPosition(12, 24), new MapPosition(12, 23), new MapPosition(10, 5), new MapPosition(3, 5)]),
            "Episode Two level-two RLE constructor dimensions, arrival position or static objects differ from native data.");
        Console.WriteLine("PASS Episode Two fixed constructors: level0 48x48, level1 64x40 and type-three level2 25x25 static layouts are recovered.");
    }

    static void CompareArea(NeImage image, JsonElement expected, int level, int objectCount, string resultHash)
    {
        if (level != 0) Require(expected.GetProperty("level").GetInt32() == level, "Episode Two fixed-area fixture level changed.");
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, level);
        Require(area.Width == expected.GetProperty("width").GetInt16() && area.Height == expected.GetProperty("height").GetInt16(),
            $"Episode Two level{level} dimensions differ from native execution.");
        Require(area.Start.X == expected.GetProperty("start").GetProperty("x").GetInt16() &&
                area.Start.Y == expected.GetProperty("start").GetProperty("y").GetInt16(),
            $"Episode Two level{level} start position differs from native execution.");
        Require(Convert.ToHexStringLower(area.Metadata) == expected.GetProperty("metadataHex").GetString(),
            $"Episode Two level{level} descriptor differs from native execution.");
        Require(Convert.ToHexStringLower(area.Map) == expected.GetProperty("mapHex").GetString() &&
                Convert.ToHexStringLower(SHA256.HashData(area.Map)) == expected.GetProperty("mapSha256").GetString(),
            $"Episode Two level{level} map differs from native execution.");

        JsonElement nativeObjects = expected.GetProperty("objects");
        Require(area.Objects.Length == objectCount && nativeObjects.GetArrayLength() == area.Objects.Length &&
                expected.GetProperty("allocationCount").GetInt32() == area.Objects.Length,
            $"Episode Two level{level} object count or native allocation trace changed.");
        for (int i = 0; i < area.Objects.Length; i++)
        {
            SceneObject actual = area.Objects[i]; JsonElement item = nativeObjects[i];
            Require(actual.Index == item.GetProperty("index").GetByte() &&
                    actual.Position.X == item.GetProperty("x").GetInt16() &&
                    actual.Position.Y == item.GetProperty("y").GetInt16() &&
                    actual.State.SequenceEqual(Convert.FromHexString(item.GetProperty("state").GetString()!)),
                $"Episode Two level{level} fixed object {i + 1} differs from native execution.");
        }

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> values = stackalloc byte[8];
        BinaryPrimitives.WriteUInt16LittleEndian(values, (ushort)area.Width);
        BinaryPrimitives.WriteUInt16LittleEndian(values[2..], (ushort)area.Height);
        BinaryPrimitives.WriteUInt16LittleEndian(values[4..], (ushort)area.Start.X);
        BinaryPrimitives.WriteUInt16LittleEndian(values[6..], (ushort)area.Start.Y);
        digest.AppendData(values); digest.AppendData(area.Metadata); digest.AppendData(area.Map);
        foreach (SceneObject item in area.Objects)
        {
            digest.AppendData(new[] { item.Index, checked((byte)item.Position.X), checked((byte)item.Position.Y) });
            digest.AppendData(item.State.ToArray());
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == resultHash &&
                expected.GetProperty("resultSha256").GetString() == resultHash,
            $"Episode Two level{level} native result digest changed.");
    }

    static void Reject(Action action)
    {
        try { action(); } catch (InvalidDataException) { return; }
        throw new InvalidDataException("Episode Two fixed-area recovery accepted unsupported input.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
