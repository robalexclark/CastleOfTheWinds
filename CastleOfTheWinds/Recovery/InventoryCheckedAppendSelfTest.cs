using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryCheckedAppendSelfTest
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
            item[0] = (byte)(Rand() % 21); item[1] = (byte)(Rand() % 16); item[9] = (byte)((Rand() >> 8) & 127);
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(offset), Rand());
            var result = InventoryAppendRules.AppendChecked(ref slots, ref count, ref capacity, 0x6004, item, tables, chain, player < 2 ? player : -1, silent);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Inserted ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], count); BinaryPrimitives.WriteUInt16LittleEndian(output[4..], capacity);
            hash.AppendData(output[..6]); hash.AppendData(slots);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Totals.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Totals.Word10); hash.AppendData(output);
            }
            output[0] = result.RecalculateLoad ? (byte)1 : (byte)0; hash.AppendData(output[..1]);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Message); hash.AppendData(output[..2]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "cf763932b200cb5566c433da001fb435caa2f573f95e843f6eb2d619075d8589", "Append integration differs from native execution.");
        byte[] slotsGuard = []; ushort n = 0, capacityGuard = 0; var itemGuard = new byte[36]; itemGuard[0] = 2;
        ContainerCapacity[] guarded = [new(new(0, 0, 0), 1, 1)];
        var before = guarded[0];
        Require(InventoryAppendRules.AppendChecked(ref slotsGuard, ref n, ref capacityGuard, 1, itemGuard, tables, guarded, -1, false)
            == new InventoryAppend(false, false, 0x2be) && n == 0 && capacityGuard == 0 && slotsGuard.Length == 0 && guarded[0] == before,
            "Admission failure changed inventory or grew storage.");
        Require(InventoryAppendRules.AppendChecked(ref slotsGuard, ref n, ref capacityGuard, 1, itemGuard, tables, guarded, -1, true)
            == new InventoryAppend(false, false), "Silent rejection changed admission.");
        guarded[0] = new(new(0, 0, 0), 150, 200);
        Require(InventoryAppendRules.AppendChecked(ref slotsGuard, ref n, ref capacityGuard, 1, itemGuard, tables, guarded, -1, false).Inserted
            && n == 1 && capacityGuard == 2 && guarded[0].Totals == new ContainerTotals(0, 150, 200), "Checked boundary append failed.");
        Console.WriteLine("PASS episode-one checked append: 4,096 native admission/slot/growth/total/message integration cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
