using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ActionCostSelfTest
{
    public static void Run(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (12, 0x10c5, 0x10f1, "68c19ba6c561dd2ab1398b34a94fe7449d6cccd015b0b191691efee274bd7768"),
            (12, 0x1109, 0x1136, "220954bec27821cca909640672e7dd3245112252291695a516e984e00f62c5d1"),
            (3, 0xb0a, 0xb3c, "8c62adb4c675947443e01a6ed0c071c6226326bcf97f2e8dc07a2e3461f161d4"),
            (3, 0xbb8, 0xc20, "df09202d1b863bb97755362e3c95033b12c54bcc6700762f929b47d3067b24f8")];
        foreach (var range in ranges)
            Require(Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start))) == range.Hash, "Cost arithmetic source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        uint[] costs = Enumerable.Range(0, 256).Select(i => (uint)i).Concat(new uint[] { 32767, 65535, 65536, uint.MaxValue }).ToArray();
        Span<byte> output = stackalloc byte[2];
        int cases = 0;
        foreach (int kind in new[] { 0, 1 })
        foreach (uint cost in costs)
        foreach (ushort factor in new ushort[] { 0, 1, 50, 100, 101, 32767, 65535 })
        foreach (ushort divisor in kind == 0 ? new ushort[] { 1, 50, 100, 65535 } : new ushort[] { 100 })
        {
            ushort result = kind == 0 ? ActionCostRules.ScaleRatio(cost, factor, divisor) : ActionCostRules.ScalePercent(cost, factor);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result);
            hash.AppendData(output);
            cases++;
        }
        Require(cases == 9100 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "532ca47c7e33be0d849bef0b0dc1715442fdbed19f9e2dad9d1fd2d7a1a07525", "Cost scaling differs from native instructions.");
        bool rejected = false;
        try { ActionCostRules.ScaleRatio(50, 100, 0); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Zero divisor accepted.");
        Console.WriteLine("PASS episode-one cost scaling: 9,100 cases match original arithmetic and runtime helpers.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
