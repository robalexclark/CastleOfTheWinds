using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class RunningSelfTest
{
    public static void Run(NeImage[] games)
    {
        var dispatcher = games[0].Data(games[0].Segments[8]);
        var graphics = games[0].Data(games[0].Segments[20]);
        Require(Hash(dispatcher.AsSpan(0x27f, 0x2e2 - 0x27f)) == "1b2a3f9923b67cffe720f7833f905abf816c8d6a585e3c347b6fa66d1fac0ccf", "Running dispatcher source changed.");
        Require(Hash(dispatcher.AsSpan(0x3c2, 0x444 - 0x3c2)) == "6352ce8f262ae9588293028ec3f8dc778f3540216475dcc4cdc62ab8ddef9205", "Running interest helper source changed.");
        Require(Hash(graphics.AsSpan(0x2210, 0x2235 - 0x2210)) == "1c06d1e57e4bcfe2a64547def9cfa828bf52cc9024f33bfe46365df266979cd1", "Category helper source changed.");
        byte[] categories = Enumerable.Range(0, 132).Select(i => graphics[0x10f + i * 4]).ToArray();
        Require(Hash(categories) == "5a8bca797ec00fe14f11fff7cf78d8f3539335806efa843a00918977a90030e6", "Category table changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[3];
        int cases = 0;
        for (int terrain = 0; terrain < 132; terrain++)
        foreach (byte flags in new byte[] { 0, 16, 32, 48, 255 })
        foreach (byte originFlags in new byte[] { 0, 32 })
        foreach (ushort repeat in new ushort[] { 0, 1, 65535 })
        foreach (ushort mode in new ushort[] { 0, 7 })
        foreach (ushort option in new ushort[] { 0, 1 })
        foreach (ushort? obj in new ushort?[] { null, 0, 1, 65535 })
        {
            var result = RunningRules.Evaluate((byte)terrain, categories[terrain], flags, originFlags, repeat, mode, option, obj);
            output[0] = result.CommitAllowed ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[1..], result.Repeat);
            hash.AppendData(output);
            cases++;
        }
        Require(cases == 63360 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "afdc178ecaad5c2cb0a19fa83154fc9e4180ccf909a5613973fab4a284d8eb2d", "Running rules differ from native instructions.");
        Console.WriteLine("PASS episode-one running gates: 63,360 cases match original dispatcher and helpers.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
