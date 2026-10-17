using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryEntrySelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x336, 0x43d - 0x336))) == "3a7040bc5ef15a4e6edb226c8b64087e2713088d22cd3413157e9fc4d97adc3c", "Inventory entry source changed.");
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[4];
        for (int test = 0; test < 8192; test++)
        {
            int count = 1 + (int)(Rand() % 6);
            uint first = Rand(), second = Rand();
            int player = (int)(Rand() % (count + 1));
            bool silent = Rand() % 2 != 0;
            var chain = new ContainerCapacity[count];
            for (int i = 0; i < count; i++)
            {
                byte flags = (byte)(Rand() >> 8);
                uint a = Rand(), b = Rand(), cap = Rand(), otherCap = Rand();
                if (test % 4 == 0) { cap = unchecked(a + second); otherCap = unchecked(b + first); }
                if (test % 4 == 1) cap = otherCap = uint.MaxValue;
                chain[i] = new(new(flags, a, b), cap, otherCap);
            }
            var result = InventoryEntryRules.Check(chain, new(second, first), player == count ? -1 : player, silent);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Allowed ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], result.Message);
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "abad4019280f28590c31e54b039812656a36d87255628bf8ae3f1a7f6437e496", "Inventory entry differs from native execution.");
        ContainerCapacity[] boundary = [new(new(0, 0, 0), 100, 100)];
        Require(InventoryEntryRules.Check(boundary, new(200, 100), 0, false).Allowed, "Player double-capacity equality rejected.");
        Require(InventoryEntryRules.Check(boundary, new(201, 100), 0, false) == new InventoryEntry(false, 0x343), "Player weight rejection mismatch.");
        Require(InventoryEntryRules.Check(boundary, new(100, 101), -1, false) == new InventoryEntry(false, 0x2bd), "Other-capacity rejection mismatch.");
        bool rejected = false;
        try { InventoryEntryRules.Check([], default, -1, false); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Empty chain accepted.");
        rejected = false;
        try { InventoryEntryRules.Check(boundary, default, 1, false); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Invalid player index accepted.");
        Console.WriteLine("PASS episode-one inventory entry: 8,192 native admission/message cases and capacity boundaries.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
