using System.Security.Cryptography;
using System.Text.Json;
using System.IO.Compression;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoItemGraphicsSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "d7abdadf0f4693a6ceb842597928b27fbd0c715dad46fb1ddbc9444690e03219";
    const string ResultsHash = "7afcaea99446581387aa3988223aac59a2da5c929e5639f18a98a5b338cf4aca";

    public static void Run(NeImage[] games)
    {
        if (games[1].Sha256 != SourceHash) throw new InvalidDataException("Episode Two item icon fixture source mismatch.");
        using Stream stream = typeof(EpisodeTwoItemGraphicsSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoItemGraphicsOracle.gz")
            ?? throw new InvalidDataException("Episode Two item icon fixture is missing.");
        using MemoryStream compressed = new(); stream.CopyTo(compressed);
        byte[] fixture = compressed.ToArray();
        if (Convert.ToHexStringLower(SHA256.HashData(fixture)) != FixtureHash)
            throw new InvalidDataException("Episode Two item icon fixture identity mismatch.");
        using var input = new MemoryStream(fixture);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        var root = oracle.RootElement;
        byte[] data = new byte[65536], item = new byte[45], encoded = new byte[2];
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int count = 0;
        void Add(ushort icon)
        {
            encoded[0] = (byte)icon; encoded[1] = (byte)(icon >> 8); digest.AppendData(encoded); count++;
        }
        Add(EpisodeTwoItemGraphicsRules.ReadIcon(games[1], [], data));
        int[] knowledgeOffsets = [0, 0x3D7C, 0x3D8C, 0x41F2, 0x3D91];
        foreach (byte kind in Enumerable.Range(0, 21).Select(index => (byte)index).Append((byte)255))
        for (int subtype = 0; subtype < 48; subtype++)
        for (int flags = 0; flags < 8; flags++)
        for (int known = 0; known < 2; known++)
        {
            item[0] = kind; item[1] = (byte)subtype; item[9] = (byte)flags;
            data.AsSpan(0x3D7C, 32).Clear(); data.AsSpan(0x41F2, 8).Clear();
            int knowledge = knowledgeOffsets[kind <= 4 ? kind : 0];
            if (known != 0 && knowledge != 0) data[knowledge + subtype / 8] = (byte)(1 << (subtype % 8));
            Add(EpisodeTwoItemGraphicsRules.ReadIcon(games[1], item, data));
        }
        if (count != root.GetProperty("cases").GetInt32() || root.GetProperty("resultsSha256").GetString() != ResultsHash ||
            Convert.ToHexStringLower(digest.GetHashAndReset()) != ResultsHash)
            throw new InvalidDataException("Episode Two item icon selection differs from original1050:0caa/196c execution.");
        Console.WriteLine($"PASS C2 item graphics: {count} native icon selections match item classes, raw subtypes, identification/quality flags and global knowledge.");
    }
}
