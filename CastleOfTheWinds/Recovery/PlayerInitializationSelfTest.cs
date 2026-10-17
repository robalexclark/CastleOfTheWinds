using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PlayerInitializationSelfTest
{
    public static void Run(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] sources = [
            (2, 0x3194, 0x324a, "65124a37c8a8ab9d652958a0a5fe578ce62d89e0817bd9392b05e5f773fc025c"),
            (17, 0x15a0, 0x17da, "105dc82efdf53177bf9ba9b415a537f7c10370ebe674b81a1a9b28c09bd368aa")];
        foreach (var source in sources)
            Require(Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[source.Segment - 1]).AsSpan(source.Start, source.End - source.Start))) == source.Hash, "Player initialization source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        (int Offset, int Length)[] ranges = [(0x3cf8, 8), (0x4916, 68), (0x4c50, 24), (0x4ce6, 90)];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var data = new byte[65536];
        for (int test = 0; test < 4096; test++)
        {
            Array.Fill(data, (byte)test);
            foreach (var range in ranges)
                for (int i = 0; i < range.Length; i++) data[range.Offset + i] = (byte)Rand(256);
            for (int i = 0; i < 4; i++) data[0x4cec + i] = (byte)(20 + Rand(53));
            data[0x4dea] = data[0x4deb] = 0;
            var refreshes = PlayerInitializationRules.Initialize(data);
            foreach (var range in ranges) hash.AppendData(data.AsSpan(range.Offset, range.Length));
            hash.AppendData(refreshes);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "81f4d02de4e3981f676b693512aed788ff8085383513c5a6b9a90a5f25f9c3f4", "Player initialization differs from native execution.");
        var before = data.ToArray(); data[0x4cec] = 19; var invalid = data.ToArray(); bool rejected = false;
        try { PlayerInitializationRules.Initialize(data); } catch (ArgumentException) { rejected = true; }
        Require(rejected && data.SequenceEqual(invalid), "Invalid player attributes were partially initialized.");
        before.CopyTo(data, 0); data[0x4dea] = 1; rejected = false;
        try { PlayerInitializationRules.Initialize(data); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Existing inventory accepted by pre-inventory initializer.");
        Console.WriteLine("PASS episode-one player initialization: 4,096 native field-reset/derived-stat/status-order cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
