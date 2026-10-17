using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryTotalSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x459, 0x4c7 - 0x459))) == "6477be0e807c9252ed100dc534642e344930f54daa92e91257f287037ea747c7", "Inventory propagation source changed.");
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        for (int test = 0; test < 4096; test++)
        {
            int count = 1 + (int)(Rand() % 6);
            ushort add = (ushort)(Rand() % 3);
            uint first = Rand(), second = Rand();
            int player = (int)(Rand() % (count + 1));
            var chain = new ContainerTotals[count];
            for (int i = 0; i < count; i++) chain[i] = new((byte)(Rand() >> 8), Rand(), Rand());
            bool result = InventoryTotalRules.Change(chain, second, first, add, player == count ? -1 : player);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Weight);
                BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Word10);
                hash.AppendData(output);
            }
            BinaryPrimitives.WriteUInt16LittleEndian(output, result ? (ushort)1 : (ushort)0);
            hash.AppendData(output[..2]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "5ec2424e5efa79baf7d297ad03e0d78a780ff0c492ef8ec7327a1dc0cb492b90", "Inventory totals differ from native execution.");
        bool rejected = false;
        try { InventoryTotalRules.Change([], 1, 2, 1, -1); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Empty container chain accepted.");
        ContainerTotals[] guarded = [new(0, 1, 2)];
        rejected = false;
        try { InventoryTotalRules.Change(guarded, 1, 2, 1, 1); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected && guarded[0] == new ContainerTotals(0, 1, 2), "Invalid player index mutated totals.");
        Console.WriteLine("PASS episode-one inventory totals: 4,096 nested-container add/remove cases match original instructions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
