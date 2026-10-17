using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class BoundarySelfTest
{
    public static void Run(NeImage[] games)
    {
        // Independent original-instruction results: analysis/check_boundaries.py.
        string[] sliceHashes = ["80e13ffe33369e759966052da4f547f8072eb0ac306fd7ae39c74250aab89035", "7681cbdf5a73b6af17b88229b4d9815ff18d66fe8aa386698378380f06a20242"];
        for (int episode = 0; episode < 2; episode++)
        {
            byte[] code = games[episode].Data(games[episode].Segments[episode == 0 ? 8 : 5]);
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x126, 120))) == sliceHashes[episode], "Boundary instruction source changed.");
        }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        short[] sizes = [1, 2, 32, 64];
        int[] actions = [.. Enumerable.Range(1, 8), .. Enumerable.Range(43, 8)];
        ushort[] repeats = [0, 7];
        Span<byte> encoded = stackalloc byte[6];
        int count = 0;
        foreach (short width in sizes)
        foreach (short height in sizes)
        for (short x = 0; x < width; x++)
        for (short y = 0; y < height; y++)
        foreach (int action in actions)
        foreach (ushort repeat in repeats)
        {
            var result = MovementRules.GetBoundedDestination((ushort)action, new(x, y), width, height, repeat)
                ?? throw new InvalidOperationException("Valid direction was rejected.");
            BinaryPrimitives.WriteInt16LittleEndian(encoded, result.Position.X);
            BinaryPrimitives.WriteInt16LittleEndian(encoded[2..], result.Position.Y);
            BinaryPrimitives.WriteUInt16LittleEndian(encoded[4..], result.Repeat);
            hash.AppendData(encoded);
            count++;
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "20764c8e833131fb53c03928fcb5a7497a9c1e2f7dc3e81d028568249ce04b8c", "Boundary behavior differs from original x86.");
        Require(MovementRules.GetBoundedDestination(9, new(0, 0), 64, 64, 1) is null, "Stair action was treated as planar movement.");
        foreach (var input in new[] { (new MapPosition(0, 0), (short)0, (short)64), (new MapPosition(0, 0), (short)64, (short)0), (new MapPosition(-1, 0), (short)64, (short)64), (new MapPosition(64, 0), (short)64, (short)64) })
        {
            try { MovementRules.GetBoundedDestination(1, input.Item1, input.Item2, input.Item3, 0); }
            catch (ArgumentOutOfRangeException) { continue; }
            throw new InvalidOperationException("Invalid map dimensions or origin were accepted.");
        }
        Console.WriteLine($"PASS recovered map boundaries: {count:N0} cases match both episodes; invalid map states rejected.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
