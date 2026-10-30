using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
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
        RunEpisodeTwo(games[1]);
    }

    static void RunEpisodeTwo(NeImage game)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-action-cost-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(game.Sha256 == root.GetProperty("sourceSha256").GetString(), "C2 action-cost fixture belongs to another executable.");
        JsonElement slice = root.GetProperty("instructionSlice");
        byte[] code = game.Data(game.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
            "C2 1040:10b6 instruction slice changed.");

        JsonElement cases = root.GetProperty("cases");
        Require(cases.GetArrayLength() == 60, "C2 action-cost fixture case count changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        foreach (JsonElement item in cases.EnumerateArray())
        {
            ushort cost = item.GetProperty("cost").GetUInt16();
            ushort factor = item.GetProperty("factor").GetUInt16();
            ushort divisor = item.GetProperty("divisor").GetUInt16();
            ushort expected = item.GetProperty("result").GetUInt16();
            Require(ActionCostRules.ScaleRatio(cost, factor, divisor) == expected, "C2 action-cost result differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(output, cost);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], factor);
            BinaryPrimitives.WriteUInt16LittleEndian(output[4..], divisor);
            BinaryPrimitives.WriteUInt16LittleEndian(output[6..], expected);
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == root.GetProperty("resultsSha256").GetString(),
            "C2 action-cost results differ from the native fixture digest.");
        Console.WriteLine("PASS episode-two cost scaling: 60 native 1040:10b6 cases for equipment's 50/100-unit actions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
