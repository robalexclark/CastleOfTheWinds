using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryAppendSelfTest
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
            var chain = new ContainerTotals[2];
            for (int i = 0; i < 2; i++) chain[i] = new((byte)(Rand() >> 8), Rand(), Rand());
            var slots = new byte[(capacity + 2) * 5];
            for (int i = 0; i < capacity + 2; i++)
            {
                slots[i * 5] = (byte)Rand(); slots[i * 5 + 1] = (byte)Rand(); slots[i * 5 + 2] = (byte)Rand();
                BinaryPrimitives.WriteUInt16LittleEndian(slots.AsSpan(i * 5 + 3), (ushort)(0x6010 + i * 2));
            }
            Array.Clear(item);
            item[0] = (byte)(Rand() % 21); item[1] = (byte)(Rand() % 16); item[9] = (byte)((Rand() >> 8) & 127);
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(offset), Rand());
            var result = InventoryAppendRules.AppendUnchecked(ref slots, ref count, ref capacity, 0x6004, item, tables, chain, player < 2 ? player : -1);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Inserted ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], count); BinaryPrimitives.WriteUInt16LittleEndian(output[4..], capacity);
            hash.AppendData(output[..6]); hash.AppendData(slots);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Word10); hash.AppendData(output);
            }
            output[0] = result.RecalculateLoad ? (byte)1 : (byte)0; hash.AppendData(output[..1]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "ae170dc801124cd7fb99f3fe8542d1c20c45641badba84ea3dcd40c3422031de", "Append integration differs from native execution.");
        byte[] empty = []; ushort n = 0, cap = 0; ContainerTotals[] totals = [new(0, 0, 0)];
        Array.Clear(item); item[0] = 2;
        Require(InventoryAppendRules.AppendUnchecked(ref empty, ref n, ref cap, 1, item, tables, totals, 0) == new InventoryAppend(true, true)
            && n == 1 && cap == 2 && empty.Length == 10 && totals[0].Weight == 150, "Empty list growth failed.");
        item[9] = 0x80;
        var before = empty.ToArray(); var prior = totals[0]; bool rejected = false;
        try { InventoryAppendRules.AppendUnchecked(ref empty, ref n, ref cap, 2, item, tables, totals, 0); } catch (NotSupportedException) { rejected = true; }
        Require(rejected && n == 1 && cap == 2 && empty.SequenceEqual(before) && totals[0] == prior, "Unsupported container mutated inventory.");
        Console.WriteLine("PASS episode-one ordinary append: 4,096 native slot/growth/contribution/total/load-request integration cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
