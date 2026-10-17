using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryRemovalSelfTest
{
    public static void Run(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (14, 0x6e3, 0x7b5, "cbafdaa44007da396eaf3e20252379a85dcb58152a572ad6bdf12f844a3d33ac"),
            (14, 0x44a, 0x4d3, "e5fd1a993c6882224ab40edc30cf980c1f835b2e77a9af24603073fe3f183f0d")];
        foreach (var range in ranges)
            Require(Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start))) == range.Hash, "Removal source changed.");
        var tables = ItemDataRecovery.ReadContributionSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        var item = new byte[36];
        for (int test = 0; test < 4096; test++)
        {
            ushort count = (ushort)(1 + Rand() % 8);
            int index = (int)(Rand() % count);
            bool search = Rand() % 2 != 0;
            int player = (int)(Rand() % 3);
            var chain = new ContainerTotals[2];
            for (int i = 0; i < 2; i++) chain[i] = new((byte)(Rand() >> 8), Rand(), Rand());
            var slots = new byte[count * 5];
            for (int i = 0; i < count; i++)
            {
                slots[i * 5] = (byte)Rand(); slots[i * 5 + 1] = (byte)Rand(); slots[i * 5 + 2] = (byte)Rand();
                BinaryPrimitives.WriteUInt16LittleEndian(slots.AsSpan(i * 5 + 3), i == index ? (ushort)0x6004 : (ushort)(0x6010 + i * 2));
            }
            Array.Clear(item);
            item[0] = (byte)(Rand() % 21); item[1] = (byte)(Rand() % 16); item[9] = (byte)(Rand() >> 8);
            BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(10), 0x6000);
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(offset), Rand());
            bool refresh = InventoryRemovalRules.Remove(slots, ref count, search ? -1 : index, 0x6004, item, tables, chain, player < 2 ? player : -1);
            BinaryPrimitives.WriteUInt16LittleEndian(output, count); hash.AppendData(output[..2]); hash.AppendData(slots);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Word10); hash.AppendData(output);
            }
            hash.AppendData(item.AsSpan(10, 2)); output[0] = refresh ? (byte)1 : (byte)0; hash.AppendData(output[..1]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "0850485dd7133867dc51223e80b3dfb5fbfdde7756fd0c83b1fd449be35eed78", "Removal integration differs from native execution.");
        var guardedSlots = new byte[5]; var guardedItem = new byte[36]; ContainerTotals[] guardedChain = [new(0, 10, 20)];
        ushort guardedCount = 1;
        bool rejected = false;
        try { InventoryRemovalRules.Remove(guardedSlots, ref guardedCount, -1, 1, guardedItem, tables, guardedChain, -1); } catch (ArgumentException) { rejected = true; }
        Require(rejected && guardedCount == 1 && guardedSlots.All(b => b == 0) && guardedChain[0] == new ContainerTotals(0, 10, 20), "Missing-item rejection mutated inventory.");
        guardedItem[0] = 6;
        rejected = false;
        try { InventoryRemovalRules.Remove(guardedSlots, ref guardedCount, 0, 1, guardedItem, [], guardedChain, -1); } catch (ArgumentException) { rejected = true; }
        Require(rejected && guardedCount == 1 && guardedSlots.All(b => b == 0) && guardedChain[0] == new ContainerTotals(0, 10, 20), "Invalid contribution mutated inventory.");
        Console.WriteLine("PASS episode-one inventory removal: 4,096 native slot/contribution/total/parent/load-request integration cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
