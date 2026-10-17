using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryStackSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x17a9, 0x1828 - 0x17a9))) == "b5b2ba3e3134a05b71584e77ff6d232752a7679f06187785d0a1875c5dea8c6d", "Stack source changed.");
        var tables = ItemDataRecovery.ReadContributionSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        var item = new byte[36];
        for (int test = 0; test < 4096; test++)
        {
            int player = (int)(Rand() % 3); bool silent = Rand() % 2 != 0;
            var chain = new ContainerCapacity[2];
            for (int i = 0; i < 2; i++)
            {
                byte flags = (byte)(Rand() >> 8); uint a = Rand(), b = Rand(), cap = Rand(), otherCap = Rand();
                if (test % 4 != 3) cap = otherCap = uint.MaxValue;
                chain[i] = new(new(flags, a, b), cap, otherCap);
            }
            Array.Clear(item); item[0] = (byte)(Rand() % 21); item[1] = (byte)(Rand() % 5); item[9] = (byte)((Rand() >> 8) & 127);
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(offset), Rand());
            uint quantity = Rand();
            var result = InventoryStackRules.Add(ref quantity, item, tables, chain, player < 2 ? player : -1, silent);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Accepted ? (ushort)1 : (ushort)0); hash.AppendData(output[..2]);
            BinaryPrimitives.WriteUInt32LittleEndian(output, quantity); hash.AppendData(output[..4]);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Totals.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Totals.Word10); hash.AppendData(output);
            }
            output[0] = result.RecalculateLoad ? (byte)1 : (byte)0; output[1] = result.Message != 0 ? (byte)1 : (byte)0; hash.AppendData(output[..2]);
            if (result.Message != 0) { BinaryPrimitives.WriteUInt16LittleEndian(output, result.Message); hash.AppendData(output[..2]); }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "b9c25c3f63989d804bf99d70f846e652b5058ba75e49f8c137d92f2b854f5c49", "Stack quantity/admission/totals differ from native execution.");
        TransferCases(games);
        Console.WriteLine("PASS episode-one quantity stacking: 4,096 native contribution/admission/quantity/total/load cases.");
    }
    static void TransferCases(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x1843, 0x18b7 - 0x1843))) == "c13c970088e7515cbc9d063e4ebe5a5e0448d3254ce1a5feb9d8c20f510af485", "Four-stack source changed.");
        var tables = ItemDataRecovery.ReadContributionSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[8];
        int failures = 0, partialFailures = 0;
        for (int test = 0; test < 4096; test++)
        {
            int player = (int)(Rand() % 3); bool silent = Rand() % 2 != 0;
            var nodes = new ContainerCapacity[2];
            for (int i = 0; i < 2; i++)
            {
                byte flags = (byte)(Rand() >> 8); uint a = Rand(), b = Rand(), cap = Rand(), otherCap = Rand();
                if (test % 4 != 3) cap = otherCap = uint.MaxValue;
                nodes[i] = new(new(flags, a, b), cap, otherCap);
            }
            var items = new byte[144]; var destinations = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                uint q = Rand(); destinations[i] = Rand();
                if (test % 8 == 0) q = 0;
                items[i * 36] = 18; items[i * 36 + 1] = (byte)(i + 1);
                BinaryPrimitives.WriteUInt32LittleEndian(items.AsSpan(i * 36 + 18), q);
            }
            var result = InventoryStackRules.TransferFour(items, destinations, tables, nodes.AsSpan(1), nodes.AsSpan(0, 1), player == 1 ? 0 : -1, player == 0 ? 0 : -1, silent);
            if (!result.Complete) { failures++; if (result.Transferred != 0) partialFailures++; }
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Complete ? (ushort)1 : (ushort)0); hash.AppendData(output[..2]);
            for (int i = 0; i < 4; i++)
            {
                hash.AppendData(items.AsSpan(i * 36 + 18, 4)); BinaryPrimitives.WriteUInt32LittleEndian(output, destinations[i]); hash.AppendData(output[..4]);
            }
            foreach (var node in nodes)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Totals.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Totals.Word10); hash.AppendData(output);
            }
            output[0] = (byte)result.LoadRequests; output[1] = result.Message != 0 ? (byte)1 : (byte)0; hash.AppendData(output[..2]);
            if (result.Message != 0) { BinaryPrimitives.WriteUInt16LittleEndian(output, result.Message); hash.AppendData(output[..2]); }
        }
        Require(failures == 978 && partialFailures == 217, "Four-stack failure distribution differs.");
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "4c62ac75bee850af990a8ae0bca7048c9261e2e70d8b541e5a280c1f270dfa48", "Four-stack transfer differs from native partial-commit execution.");
        Console.WriteLine("PASS episode-one four-stack transfers: 4,096 native cases, 978 failures including 217 partial commits.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
