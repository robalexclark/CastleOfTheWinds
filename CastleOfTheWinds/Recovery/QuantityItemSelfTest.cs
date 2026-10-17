using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class QuantityItemSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[14]);
        Require(Hash(code.AsSpan(0x20d8, 0x212d - 0x20d8)) == "891b84fc4152548e6c96b8e186a00440aa1dc53be1e47c22a158a719baa38e92", "Quantity builder source changed.");
        var definitions = games[0].Data(games[0].Segments[15]);
        Require(Hash(definitions.AsSpan(0x79a, 16)) == "d93f5d8f4de97d33e02ff6065ee60da65c077d0e713cda0f8d802164ccee8a91", "Quantity naming table changed.");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[2];
        for (int denomination = 1; denomination <= 4; denomination++)
        foreach (uint quantity in new uint[] { 0, 1, 2, 9, 10, 1000, 65535, 65536, 2147483647, 2147483648, uint.MaxValue })
        {
            byte[] item = QuantityItemRules.Create(denomination, quantity);
            byte[] name = Encoding.Latin1.GetBytes(QuantityNameRecovery.ReadBaseName(games[0], item));
            digest.AppendData(item);
            BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)name.Length);
            digest.AppendData(length); digest.AppendData(name);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == "e783483dd858739ab42a117fc35e866e64f5423f355b0e1de1d80cd9c03050b5", "Quantity creation/naming differs from native execution.");
        foreach (int invalid in new[] { 0, 5 })
        {
            bool rejected = false;
            try { QuantityItemRules.Create(invalid, 1); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected, "Unsupported currency denomination accepted.");
        }
        bool unknownRejected = false;
        try { QuantityNameRecovery.ReadBaseName(games[0], new byte[22]); } catch (ArgumentException) { unknownRejected = true; }
        Require(unknownRejected, "Unknown quantity item was named as known currency.");
        Console.WriteLine("PASS episode-one loose currency: 44 complete native builder/name cases across all four denominations, singular/plural and signed display overflow.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
