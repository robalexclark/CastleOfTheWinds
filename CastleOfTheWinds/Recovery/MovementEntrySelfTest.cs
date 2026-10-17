using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class MovementEntrySelfTest
{
    public static void Run(NeImage[] games)
    {
        var source = games[0].Data(games[0].Segments[8]);
        Require(Hash(source.AsSpan(0x19e, 0x20a - 0x19e)) == "07272e8c51fc68f0ef5c2c5207a6ec8165aaaa22ad08868a4c9fe456e41e735f", "Movement entry source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[9];
        int cases = 0;
        for (int terrain = 0; terrain < 256; terrain++)
        foreach (byte flags in new byte[] { 0, 6, 255 })
        foreach (ushort repeat in new ushort[] { 0, 1, 65535 })
        foreach (ushort? occupant in new ushort?[] { null, 0, 1, 65535 })
        {
            var result = MovementEntryRules.Evaluate((byte)terrain, repeat, occupant);
            output[0] = result.Terrain;
            output[1] = flags;
            output[2] = occupant.HasValue ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[3..], result.Repeat);
            BinaryPrimitives.WriteUInt16LittleEndian(output[5..], result.ExtraCost);
            output[7] = result.Redraw ? (byte)1 : (byte)0;
            output[8] = (byte)result.Route;
            hash.AppendData(output);
            cases++;
        }
        Require(cases == 9216 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "b5a4f4a8aed40872246b3a302048b6bcee694ea11876947c2bf7cdee1e3978fd", "Movement entry differs from native oracle.");
        Console.WriteLine("PASS episode-one movement entry: 9,216 door/occupant cases match original instructions.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
