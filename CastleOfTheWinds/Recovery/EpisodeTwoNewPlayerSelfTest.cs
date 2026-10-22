using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoNewPlayerSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "c8f27ee5b6090efad218ffb922c0a1e6bc91674143fc9a6a20b08c6a2b5c00f9";
    static readonly (string Name, int Offset, int Length)[] Ranges = [
        ("attributes", 0x4DEE, 8), ("derived", 0x4E02, 0x4D), ("screen", 0x4D58, 0x14),
        ("statusCounters", 0x4A1E, 0x40), ("position", 0x3D08, 8), ("attack", 0x0090, 6),
    ];

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash, "Episode Two new-player fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-new-player-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash, "Episode Two native new-player source identity changed.");
        Require(root.GetProperty("cases").GetArrayLength() == 73, "Episode Two native new-player case count changed.");

        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two new-player native instruction slice {slice.Name} changed.");
        }

        bool wrongEpisodeRejected = false;
        try { _ = EpisodeTwoNewPlayerRecovery.Create(games[0], [45, 45, 45, 45]); }
        catch (InvalidDataException) { wrongEpisodeRejected = true; }
        Require(wrongEpisodeRejected, "Episode Two new-player recovery accepted Episode One data.");
        Reject(image, [72, 72, 72, 72]);
        Reject(image, [20, 20, 20, 20]);

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> word = stackalloc byte[2];
        int caseCount = 0;
        foreach (JsonElement expected in root.GetProperty("cases").EnumerateArray())
        {
            byte[] attributes = expected.GetProperty("attributes").EnumerateArray().Select(value => value.GetByte()).ToArray();
            RecoveredEpisodeTwoNewPlayer actual = EpisodeTwoNewPlayerRecovery.Create(image, attributes);
            JsonElement nativeRecords = expected.GetProperty("allocations");
            Require(actual.Items.Count == nativeRecords.GetArrayLength() && actual.PlayerHandle == expected.GetProperty("playerHandle").GetUInt16() &&
                    BinaryPrimitives.ReadUInt16LittleEndian(actual.Data.AsSpan(0x4EF0)) == actual.PlayerHandle,
                $"Episode Two new-player handles differ in fixture {caseCount + 1}.");

            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)actual.Items.Count); digest.AppendData(attributes); digest.AppendData(word);
            int recordIndex = 0;
            foreach (KeyValuePair<ushort, byte[]> item in actual.Items.OrderBy(item => item.Key))
            {
                JsonElement native = nativeRecords[recordIndex++];
                byte[] nativeBytes = Convert.FromHexString(native.GetProperty("hex").GetString()!);
                Require(item.Key == native.GetProperty("handle").GetUInt16() && item.Value.SequenceEqual(nativeBytes) &&
                        item.Value.Length == native.GetProperty("length").GetInt32(),
                    $"Episode Two new-player item {item.Key:x4} differs from native fixture {caseCount + 1}.");
                BinaryPrimitives.WriteUInt16LittleEndian(word, item.Key); digest.AppendData(word);
                BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)item.Value.Length); digest.AppendData(word); digest.AppendData(item.Value);
            }
            BinaryPrimitives.WriteUInt16LittleEndian(word, actual.PlayerHandle); digest.AppendData(word);
            foreach ((string name, int offset, int length) in Ranges)
            {
                byte[] bytes = actual.Data.AsSpan(offset, length).ToArray();
                Require(Convert.ToHexStringLower(bytes) == expected.GetProperty("state").GetProperty(name).GetString(),
                    $"Episode Two new-player {name} state differs in fixture {caseCount + 1}.");
                digest.AppendData(bytes);
            }
            JsonElement statusCalls = expected.GetProperty("statusCalls");
            Require(statusCalls.GetArrayLength() == 1 && statusCalls[0][0].GetInt32() == 0 &&
                    statusCalls[0][1].GetString() == "You feel more resistant to Drain Life!",
                $"Episode Two new-player status-renderer trace changed in fixture {caseCount + 1}.");
            caseCount++;
        }
        Require(caseCount == 73 && Convert.ToHexStringLower(digest.GetHashAndReset()) == ResultHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash,
            "Episode Two new-player records and state differ from the 73 native fixtures.");
        Console.WriteLine("PASS Episode Two fresh player: 73 native attribute cases match all eight item records, derived stats, capacity and captured status text; no session connection.");
    }

    static void Reject(NeImage image, byte[] attributes)
    {
        try { _ = EpisodeTwoNewPlayerRecovery.Create(image, attributes); }
        catch (ArgumentException) { return; }
        throw new InvalidDataException("Episode Two new-player recovery accepted unsupported attributes.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
