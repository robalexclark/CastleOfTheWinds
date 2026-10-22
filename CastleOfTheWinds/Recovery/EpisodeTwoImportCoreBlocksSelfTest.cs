using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoImportCoreBlocksSelfTest
{
    public static void Run(NeImage[] games)
    {
        const string sourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
        const string saveHash = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419";
        const string instructionHash = "54d5fd42a55ef65515e3b6c807c2840f5a54df35df815a5e29043ecb9da4f1c5";
        const string rangeHash = "dda77fbcc5ac19e1881e039792ab565a71c935f387a589679126498c30135ca9";
        const string dataHash = "84058889460064d0101c2848595da8b468c37ff920d0682bf262de82be1a1472";
        int[] sites = [0x0f37, 0x0f56, 0x0f75, 0x0f92, 0x0fb1, 0x0fd0, 0x0fef];
        int[] destinations = [0x41a0, 0x4a1e, 0x0090, 0x4e76, 0x0558, 0x073a, 0x4294];
        int[] sizes = [1, 2, 6, 6, 12, 2, 1];
        int[] counts = [80, 32, 1, 4, 40, 10, 80];

        Require(games[1].Sha256 == sourceHash, "Episode Two import blocks belong to a different executable.");
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] save = File.ReadAllBytes(Path.Combine(evidence, "application-save-stream-episode-1.bin"));
        Require(Convert.ToHexStringLower(SHA256.HashData(save)) == saveHash, "Captured Episode I save changed.");
        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidence, "episode-2-import-core-blocks-oracle.json")));
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == sourceHash && root.GetProperty("saveSha256").GetString() == saveHash,
            "Episode Two core-block oracle identity changed.");

        JsonElement core = root.GetProperty("coreBlock");
        const int fileStart = 256, fileEnd = 1010;
        ReadOnlySpan<byte> stream = save.AsSpan(fileStart, fileEnd - fileStart);
        Require(core.GetProperty("fileOffset").GetInt32() == fileStart && core.GetProperty("endOffsetExclusive").GetInt32() == fileEnd &&
                core.GetProperty("byteCount").GetInt32() == stream.Length &&
                Convert.ToHexStringLower(SHA256.HashData(stream)) == core.GetProperty("sha256").GetString(),
            "Episode Two core-block oracle no longer matches the captured file range.");

        byte[] code = games[1].Data(games[1].Segments[19]);
        JsonElement instruction = root.GetProperty("instructionSlice");
        int start = instruction.GetProperty("startOffset").GetInt32();
        int end = instruction.GetProperty("endOffsetExclusive").GetInt32();
        Require(instruction.GetProperty("segment").GetInt32() == 20 && start == 0x0f28 && end == 0x0fff &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(start, end - start))) == instructionHash &&
                instruction.GetProperty("sha256").GetString() == instructionHash,
            "Episode Two fixed-block transfer instructions changed.");

        byte[] initial = Enumerable.Range(0, 65536).Select(value => (byte)value).ToArray();
        byte[] expected = initial.ToArray();
        using IncrementalHash rangeDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[4];
        JsonElement events = root.GetProperty("events");
        JsonElement ranges = root.GetProperty("ranges");
        Require(events.GetArrayLength() == sites.Length && ranges.GetArrayLength() == sites.Length,
            "Episode Two native transfer did not record all seven fixed reads.");
        int fileOffset = fileStart;
        for (int i = 0; i < sites.Length; i++)
        {
            JsonElement e = events[i], r = ranges[i];
            int length = sizes[i] * counts[i];
            byte[] bytes = Convert.FromHexString(r.GetProperty("bytes").GetString()!);
            Require(e.GetProperty("site").GetInt32() == sites[i] && e.GetProperty("fileOffset").GetInt32() == fileOffset &&
                    e.GetProperty("destination").GetInt32() == destinations[i] && e.GetProperty("itemSize").GetInt32() == sizes[i] &&
                    e.GetProperty("count").GetInt32() == counts[i] && e.GetProperty("bytes").GetInt32() == length &&
                    r.GetProperty("fileOffset").GetInt32() == fileOffset && r.GetProperty("destination").GetInt32() == destinations[i] &&
                    r.GetProperty("length").GetInt32() == length && bytes.Length == length &&
                    bytes.AsSpan().SequenceEqual(stream.Slice(fileOffset - fileStart, length)),
                $"Episode Two native fixed read {i} changed.");
            BinaryPrimitives.WriteUInt16LittleEndian(header, checked((ushort)destinations[i]));
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)length));
            rangeDigest.AppendData(header);
            rangeDigest.AppendData(bytes);
            bytes.CopyTo(expected, destinations[i]);
            fileOffset += length;
        }
        Require(Convert.ToHexStringLower(rangeDigest.GetHashAndReset()) == rangeHash && root.GetProperty("resultSha256").GetString() == rangeHash &&
                Convert.ToHexStringLower(SHA256.HashData(expected)) == dataHash && root.GetProperty("dataSha256").GetString() == dataHash,
            "Episode Two native fixed-block output digest changed.");

        byte[] actual = initial.ToArray();
        EpisodeTwoImportRules.ApplyCoreBlocks(actual, stream);
        Require(actual.AsSpan().SequenceEqual(expected), "Managed Episode Two fixed-block transfer differs from native output.");
        byte[][] invalidStreams = [stream[..^1].ToArray(), new byte[stream.Length + 1]];
        foreach (byte[] invalid in invalidStreams)
        {
            byte[] untouched = initial.ToArray();
            bool refused = false;
            try { EpisodeTwoImportRules.ApplyCoreBlocks(untouched, invalid); }
            catch (InvalidDataException) { refused = true; }
            Require(refused && untouched.AsSpan().SequenceEqual(initial), "Truncated or oversized Episode Two core blocks mutated data before refusal.");
        }
        Console.WriteLine("PASS Episode II fixed import blocks: seven native reads, 754 bytes, exact data-segment replay and mutation-free truncation/oversize refusal.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
