using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityMathSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[11]);
        Require(Hash(code.AsSpan(0x1185, 0x11a3 - 0x1185)) == "af1a64057b1852c9ae9ac681d9ae7bebd47bce288bcf0386397c3b160b2f9903", "Entity distance source changed.");
        Require(Hash(code.AsSpan(0x1151, 0x116c - 0x1151)) == "40f2c220ed4f79119017fec2ead0c3872b92121a29904a0c68435a1d57f34747", "Entity cost source changed.");
        using var distance = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        uint seed = 0x12345678;
        short Rand() { seed = unchecked(1664525 * seed + 1013904223); return unchecked((short)((seed >> 8) % 65536)); }
        short[] edges = [short.MinValue, -32767, -1, 0, 1, 63, 32766, short.MaxValue];
        Span<short> coordinates = stackalloc short[4];
        Span<byte> output = stackalloc byte[2];
        for (int test = 0; test < 8192; test++)
        {
            for (int i = 0; i < 4; i++) coordinates[i] = test < 4096 ? edges[(test >> (i * 3)) & 7] : Rand();
            short result = MovementRules.GetDistance(new(coordinates[0], coordinates[1]), new(coordinates[2], coordinates[3]));
            BinaryPrimitives.WriteInt16LittleEndian(output, result);
            distance.AppendData(output);
        }
        Require(Convert.ToHexStringLower(distance.GetHashAndReset()) == "6e97f93c6fa9689e526b0f7bdec66f5f127b8849a227744ed73a19c9cc496603", "Entity distance differs from native arithmetic.");
        using var cost = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int cases = 0;
        foreach (ushort raw in Enumerable.Range(0, 256).Select(i => (ushort)i).Concat(new ushort[] { 32767, 65535 }))
        foreach (byte factor in new byte[] { 0, 1, 50, 100, 255 })
        foreach (byte divisor in new byte[] { 1, 50, 255 })
        {
            BinaryPrimitives.WriteUInt16LittleEndian(output, ActionCostRules.ScaleEntity(raw, factor, divisor));
            cost.AppendData(output);
            cases++;
        }
        Require(cases == 3870 && Convert.ToHexStringLower(cost.GetHashAndReset()) == "fc78916e146f15910cefd34ff50613c7b91eb9c876cd4e65efca4fcf60723138", "Entity cost differs from native arithmetic.");
        bool rejected = false;
        try { ActionCostRules.ScaleEntity(50, 100, 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Zero entity divisor accepted.");
        Console.WriteLine("PASS episode-one entity arithmetic: 8,192 distance and 3,870 cost cases match original instructions.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
