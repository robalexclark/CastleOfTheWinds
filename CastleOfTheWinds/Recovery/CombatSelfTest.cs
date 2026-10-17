using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class CombatSelfTest
{
    public static void Run(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (12, 0x321, 0x351, "1275ea6cd7da23b5258bc07aacd73558e9e55485f675e8257717ef11a4a50846"),
            (19, 0x21c2, 0x2241, "0ec37a3983b11b3cf5f650eff7ef8765e85f801bab11572a35d596573b13c2d1"),
            (3, 0xb0a, 0xb3c, "8c62adb4c675947443e01a6ed0c071c6226326bcf97f2e8dc07a2e3461f161d4"),
            (3, 0xbb8, 0xc20, "df09202d1b863bb97755362e3c95033b12c54bcc6700762f929b47d3067b24f8")];
        foreach (var range in ranges)
            Require(Hash(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start)) == range.Hash, "Combat/RNG source changed.");
        using var random = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[6];
        foreach (uint seed in new uint[] { 0, 1, 65535, 65536, 0x7fffffff, 0x80000000, 0xfffffffe, uint.MaxValue })
        for (int bound = 0; bound < 65536; bound++)
        {
            var step = OriginalRandomRules.Next(seed, (ushort)bound);
            BinaryPrimitives.WriteUInt32LittleEndian(output, step.State);
            BinaryPrimitives.WriteUInt16LittleEndian(output[4..], step.Value);
            random.AppendData(output);
        }
        Require(Convert.ToHexStringLower(random.GetHashAndReset()) == "6009d32bbdc6e3ac2c44c6366cd061e7fa5b9ccd1d5df32bb2f7a57528fce9db", "Original RNG differs from native execution.");
        using var hits = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int cases = 0;
        foreach (byte flags in new byte[] { 0, 15, 16, 255 })
        foreach (short species in new short[] { 0, 1, 10, 50, 32767, -1, -32768 })
        foreach (sbyte penalty in new sbyte[] { -128, 0, 127 })
        foreach (short defense in new short[] { -32768, 0, 100, 32767 })
        foreach (ushort level in new ushort[] { 0, 1, 10, 65535 })
        foreach (ushort difficulty in new ushort[] { 0, 1, 2, 65535 })
        foreach (uint seed in new uint[] { 0, 1, 65535, 65536, 0x80000000, uint.MaxValue })
        {
            var result = CombatRules.CheckHit(flags, species, penalty, defense, level, difficulty, seed);
            output[0] = result.Hit ? (byte)1 : (byte)0;
            output[1] = result.RandomUsed ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt32LittleEndian(output[2..], result.RandomState);
            hits.AppendData(output);
            cases++;
        }
        Require(cases == 32256 && Convert.ToHexStringLower(hits.GetHashAndReset()) == "d41de4f0561f477e95ec05c1e40f665912089d67c7ebadc9bf567d86906055fe", "Hit decision differs from native execution.");
        Console.WriteLine("PASS episode-one combat: 524,288 RNG and 32,256 hit cases match original instructions and arithmetic helpers.");
        CheckHealth(games);
        CheckDamageRoll(games);
    }
    static void CheckHealth(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[18]);
        Require(Hash(code.AsSpan(0x2698, 0x26d3 - 0x2698)) == "39d3b8378cc3923a617d7369ce97e11c1969f82b26227d2711a1b47336eaaa4f", "Health subtraction source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[5];
        for (int health = short.MinValue; health <= short.MaxValue; health++)
        foreach (short damage in new short[] { 0, 1, 50, 32767, -1, -32768 })
        {
            var result = CombatRules.ApplyHealthDamage((short)health, damage);
            BinaryPrimitives.WriteInt16LittleEndian(output, result.Remaining);
            output[2] = result.DeathRequested ? (byte)1 : (byte)0;
            output[3] = output[2];
            output[4] = result.StatusRefreshRequested ? (byte)1 : (byte)0;
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "100d470364d8f0c14bd69d6ac7b8f62c506a12e4bab6c3ff440ed037102fda7b", "Health damage differs from native instructions.");
        Console.WriteLine("PASS episode-one health damage: 393,216 wrapped subtraction and death/refresh request cases match original instructions.");
    }
    static void CheckDamageRoll(NeImage[] games)
    {
        Require(Hash(games[0].Data(games[0].Segments[18]).AsSpan(0x2297, 0x231d - 0x2297)) == "6c76deaf06521e82cbec4df967b1bdbc9012c4d99179d706c7e7e7c86dd0cc9c", "Damage dice source changed.");
        Require(Hash(games[0].Data(games[0].Segments[11]).AsSpan(0x314, 0x35b - 0x314)) == "d5027dc7bd5a4a8b022df6b163c350b6ce952e59ee7a2d222181bb63dd584b24", "Damage RNG source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        foreach (byte count in new byte[] { 0, 1, 2, 8, 127 })
        for (byte sides = 0; sides < 16; sides++)
        foreach (short resistance in new short[] { -32768, -33, -32, -31, -16, -1, 0, 1, 15, 16, 31, 32, 32767 })
        foreach (bool mapped in new[] { false, true })
        foreach (uint seed in new uint[] { 0, 65535, uint.MaxValue })
        {
            var result = CombatRules.RollOrdinaryDamage(count, sides, mapped, resistance, seed);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Amount);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], result.Message ?? 0);
            BinaryPrimitives.WriteUInt32LittleEndian(output[4..], result.RandomState);
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "8d7453e39d20d1b144e58bab0948bfe43f9ed831b5c0671385afd71dd8443eae", "Damage roll differs from original instructions.");
        int rejected = 0;
        try { CombatRules.RollOrdinaryDamage(128, 1, false, 0, 0); } catch (ArgumentOutOfRangeException) { rejected++; }
        try { CombatRules.RollOrdinaryDamage(1, 16, false, 0, 0); } catch (ArgumentOutOfRangeException) { rejected++; }
        Require(rejected == 2, "Invalid packed dice fields accepted.");
        Console.WriteLine("PASS episode-one ordinary damage: 6,240 dice/shift cases and resulting RNG states match original instructions.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
