using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoStartWorldSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "c79cd17dfc8a5cbd3f3fdbd8ed4c54793815b241d3bf623b086eb3eeef455738";
    static readonly (string Name, int Offset, int Length)[] Ranges = [
        ("attributes", 0x4DEE, 8), ("derived", 0x4E02, 0x4D), ("map", 0x0CF2, 0x3000),
        ("level", 0x0096, 2), ("levelDimensions", 0x0388, 4), ("levelTable", 0x3D96, 0x3F0),
        ("mapFocus", 0x4E22, 2), ("mapFocusHistory", 0x4E24, 2), ("viewCursor", 0x4D68, 4),
        ("objectHandles", 0x4A66, 512), ("playerHandle", 0x4EF0, 2), ("clock", 0x4E0C, 8),
    ];

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash, "Episode Two new-game world fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-new-game-world-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash, "Episode Two native new-game world source identity changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two new-game world instruction slice {slice.Name} changed.");
        }

        Reject(() => _ = EpisodeTwoStartWorldRecovery.Create(games[0], [45, 45, 45, 45]));
        RecoveredEpisodeTwoStartWorld actual = EpisodeTwoStartWorldRecovery.Create(image, [45, 45, 45, 45]);
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach ((string name, int offset, int length) in Ranges)
        {
            byte[] bytes = actual.Player.Data.AsSpan(offset, length).ToArray();
            Require(Convert.ToHexStringLower(bytes) == root.GetProperty("state").GetProperty(name).GetString(),
                $"Episode Two new-game {name} state differs from native execution.");
            digest.AppendData(bytes);
        }

        var allocations = actual.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(actual.ObjectHandles.Select(item => (Handle: item.Value, Record: actual.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement nativeAllocations = root.GetProperty("allocations");
        Require(allocations.Length == 41 && nativeAllocations.GetArrayLength() == allocations.Length,
            "Episode Two new-game allocation count differs from native execution.");
        Span<byte> word = stackalloc byte[2];
        for (int i = 0; i < allocations.Length; i++)
        {
            (ushort handle, byte[] record) = allocations[i];
            JsonElement expected = nativeAllocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() && record.Length == expected.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"Episode Two new-game allocation {handle:x4} differs from native execution.");
            BinaryPrimitives.WriteUInt16LittleEndian(word, handle); digest.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)record.Length); digest.AppendData(word); digest.AppendData(record);
        }

        JsonElement calls = root.GetProperty("userCalls");
        Require(calls.GetArrayLength() == 23 && calls.EnumerateArray().Count(call => call.GetProperty("name").GetString() == "LOADBITMAP") == 19 &&
                calls.EnumerateArray().Count(call => call.GetProperty("name").GetString() == "SETSCROLLRANGE") == 2 &&
                calls.EnumerateArray().Count(call => call.GetProperty("name").GetString() == "INVALIDATERECT") == 2,
            "Episode Two new-game bounded presentation calls changed.");
        using var encodedCalls = new MemoryStream();
        using (var writer = new Utf8JsonWriter(encodedCalls))
        {
            writer.WriteStartArray();
            foreach (JsonElement call in calls.EnumerateArray()) call.WriteTo(writer);
            writer.WriteEndArray();
        }
        digest.AppendData(encodedCalls.GetBuffer().AsSpan(0, (int)encodedCalls.Length));
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == ResultHash && root.GetProperty("resultSha256").GetString() == ResultHash,
            "Episode Two new-game native world records and presentation trace changed.");
        Console.WriteLine("PASS Episode Two new-game core: C2 map/focus, level table, 33 fixed objects and all 41 heap records match native; UI, session and gameplay remain disconnected.");
    }

    static void Reject(Action action)
    {
        try { action(); } catch (InvalidDataException) { return; }
        throw new InvalidDataException("Episode Two new-game world recovery accepted Episode One input.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
