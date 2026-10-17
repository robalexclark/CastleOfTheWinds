using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryCapacitySelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[16]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x175e, 0x17da - 0x175e))) == "788a39be2a0024635610c2b0dd5ff44fc039197894f2a3c5f9395f2081e9b72d", "Capacity source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[5];
        for (int present = 0; present < 2; present++)
        for (int strength = 0; strength < 256; strength++)
        {
            var result = InventoryCapacityRules.Change((byte)strength, present != 0, 0xdeadbeef);
            BinaryPrimitives.WriteUInt32LittleEndian(output, result.Capacity);
            output[4] = result.RecalculateInventory ? (byte)1 : (byte)0;
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "9c7606a8d26194f79c20bea3811259dca4e4293ce69eeed7ecc1c7a9c3405de0", "Capacity differs from native execution.");
        Require(InventoryCapacityRules.Change(32, true, 0).Capacity == 25000 && InventoryCapacityRules.Change(100, true, 0).Capacity == 77000, "Capacity boundary mismatch.");
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (14, 0x1ce4, 0x1d73, "4d315f7069ccd5a5b23463ab5793584acf103d84d8cf9a953f98a09dac353a1a"),
            (3, 0xb0a, 0xb3c, "8c62adb4c675947443e01a6ed0c071c6226326bcf97f2e8dc07a2e3461f161d4"),
            (3, 0xbb8, 0xc17, "7a5aec7334e3d937127ffc7c0250792e5b586c0d4182d528f8580ea91011f7d4")];
        foreach (var range in ranges)
            Require(Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start))) == range.Hash, "Inventory load source changed.");
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        for (int test = 0; test < 8192; test++)
        {
            uint capacity = Rand(); if (capacity == 0) capacity = 1;
            uint weight = Rand();
            if (test % 8 == 0) weight = capacity / 2;
            if (test % 8 == 1) weight = capacity / 2 == 0 ? 0 : capacity / 2 - 1;
            if (test % 8 == 2) weight = capacity;
            var result = InventoryCapacityRules.RecalculateLoad(weight, capacity, test % 7 != 0, 0xbeef);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Value);
            output[2] = result.RefreshStatus ? (byte)1 : (byte)0;
            hash.AppendData(output[..3]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "925c5fa4e2c9ea635fed1ea299be58b34446913890b262d22eb7309e531f0330", "Inventory load differs from native execution.");
        bool rejected = false;
        try { InventoryCapacityRules.RecalculateLoad(0, 0, true, 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Zero capacity accepted for a present inventory.");
        Require(InventoryCapacityRules.RecalculateLoad(0, 0, false, 123) == new InventoryLoadChange(123, false), "Absent inventory changed load state.");
        Console.WriteLine("PASS episode-one inventory load: 8,192 arithmetic/status-request cases match original instructions.");
        Console.WriteLine("PASS episode-one inventory capacity: 512 capacity/write/recalculation-request cases match original instructions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
