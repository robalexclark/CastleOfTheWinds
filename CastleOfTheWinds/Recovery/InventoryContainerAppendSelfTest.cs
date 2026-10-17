using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryContainerAppendSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x171, 0x31a - 0x171))) == "fe13a3183c2bb76590f46f233c1f920aa61fd61d018b053e7fe7784f70e4480c", "Append source changed.");
        var tables = ItemDataRecovery.ReadContributionSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        var item = new byte[36];
        for (int test = 0; test < 4096; test++)
        {
            ushort count = (ushort)(Rand() % 8), capacity = (ushort)(count + Rand() % 3);
            int player = (int)(Rand() % 3);
            bool silent = Rand() % 2 != 0;
            var chain = new ContainerCapacity[2];
            for (int i = 0; i < 2; i++)
            {
                byte flags = (byte)(Rand() >> 8); uint a = Rand(), b = Rand(), cap = Rand(), otherCap = Rand();
                if (test % 4 == 0) cap = otherCap = uint.MaxValue;
                chain[i] = new(new(flags, a, b), cap, otherCap);
            }
            var slots = new byte[(capacity + 2) * 5];
            for (int i = 0; i < capacity + 2; i++)
            {
                slots[i * 5] = (byte)Rand(); slots[i * 5 + 1] = (byte)Rand(); slots[i * 5 + 2] = (byte)Rand();
                BinaryPrimitives.WriteUInt16LittleEndian(slots.AsSpan(i * 5 + 3), (ushort)(0x6010 + i * 2));
            }
            Array.Clear(item);
            item[0] = (byte)(Rand() % 21); item[1] = (byte)(Rand() % 16); item[9] = (byte)((Rand() >> 8) | 128);
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(offset), Rand());
            var candidate = new ContainerNode(item[9], [new((byte)(Rand() >> 8), []), new((byte)(Rand() >> 8), [])]);
            var result = InventoryAppendRules.AppendContainerChecked(ref slots, ref count, ref capacity, 0x6004, item, tables, chain, player < 2 ? player : -1, 0x6000, candidate, silent);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Inserted ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], count); BinaryPrimitives.WriteUInt16LittleEndian(output[4..], capacity);
            hash.AppendData(output[..6]); hash.AppendData(slots);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Totals.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Totals.Word10); hash.AppendData(output);
            }
            output[0] = result.RecalculateLoad ? (byte)1 : (byte)0; hash.AppendData(output[..1]);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Message); hash.AppendData(output[..2]); hash.AppendData(item.AsSpan(10, 2));
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "ec82439ba8006f82d656a789e6d8045d844c8fd48210117fc0fd145e5a9e7fdb", "Append integration differs from native execution.");
        byte[] slotsGuard = []; ushort n = 0, capGuard = 0; var itemGuard = new byte[36]; itemGuard[9] = 0x82;
        ContainerCapacity[] guarded = [new(new(2, 0, 0), uint.MaxValue, uint.MaxValue)];
        var candidateGuard = new ContainerNode(0x82, []);
        var rejected = InventoryAppendRules.AppendContainerChecked(ref slotsGuard, ref n, ref capGuard, 1, itemGuard, tables, guarded, -1, 2, candidateGuard, false);
        Require(rejected == new InventoryAppend(false, false, 0x428) && n == 0 && capGuard == 0 && slotsGuard.Length == 0 && guarded[0].Totals.Weight == 0, "Nesting failure mutated inventory.");
        Console.WriteLine("PASS episode-one container append: 4,096 native admission/nesting/commit/parent/message integration cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
