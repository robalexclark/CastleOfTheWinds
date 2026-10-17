using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityDecisionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[18]);
        Require(Hash(code.AsSpan(0x9ab, 0xa7b - 0x9ab)) == "e4799443b8f47ec48aae53a8dcc15fd523049229c9aaa3769258f8735fd26ace", "Entity decision source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        int cases = 0;
        for (int flags10 = 0; flags10 < 256; flags10++)
        foreach (byte flags11 in new byte[] { 0, 4 })
        foreach (ushort distance in new ushort[] { 0, 1, 2 })
        foreach (bool visible in new[] { false, true })
        foreach (bool capable in new[] { false, true })
        foreach (byte remembered in new byte[] { 0, 255 })
        foreach (byte marker in new byte[] { 0, 255 })
        foreach (byte cellFlags in new byte[] { 0, 32 })
        foreach (ushort randomResult in new ushort[] { 0, 1 })
        {
            var result = EntityDecisionRules.Choose((byte)flags10, flags11, distance, visible, capable, remembered, marker, cellFlags, randomResult);
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)result.Routine);
            output[2] = result.Flags11;
            output[3] = result.RandomRequested ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt32LittleEndian(output[4..], result.SynchronizeClock ? 0x12345678u : 65535u);
            hash.AppendData(output);
            cases++;
        }
        Require(cases == 98304 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "55b01183d8cafa67cc43d6429f0b66574f0443839622811678b93aeed979b05c", "Entity decision differs from native branches.");
        Console.WriteLine("PASS episode-one entity action selection: 98,304 native cases, RNG requests and inline effects match.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
