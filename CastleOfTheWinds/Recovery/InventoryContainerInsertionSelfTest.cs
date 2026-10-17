using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryContainerInsertionSelfTest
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
            int index = (int)(Rand() % 15), player = (int)(Rand() % 3); bool silent = Rand() % 2 != 0;
            if (test % 8 == 1) { index = 5; player = 0; }
            if (test % 8 == 2) { index = 2; player = 0; }
            var chain = new ContainerCapacity[2];
            for (int i = 0; i < 2; i++)
            {
                byte flags = (byte)(Rand() >> 8); uint a = Rand(), b = Rand(), cap = Rand(), otherCap = Rand();
                if (test % 4 != 3) cap = otherCap = uint.MaxValue;
                chain[i] = new(new(flags, a, b), cap, otherCap);
            }
            Array.Clear(item); item[0] = (byte)(Rand() % 21); item[1] = (byte)(Rand() % 16); item[9] = (byte)((Rand() >> 8) | 128);
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(offset), Rand());
            if (test % 8 == 1) item[0] = 8;
            if (test % 8 == 2) { item[0] = 6; item[1] = 17; }
            if (test % 8 == 3) item[9] |= 0x40;
            var candidate = new ContainerNode(item[9], [new((byte)(Rand() >> 8), []), new((byte)(Rand() >> 8), [])]);
            var slots = new byte[75]; byte slot2Subtype = 0;
            for (int i = 0; i < 15; i++)
            {
                byte kind = (byte)Rand(), reserved = (byte)Rand(), sub = (byte)Rand(); bool occupied = Rand() % 2 != 0; byte otherSubtype = (byte)(Rand() % 32);
                if (i == index && test % 4 != 3) { kind = (byte)((kind & 128) | item[0]); sub = item[1]; occupied = false; }
                if (test % 8 == 3 && i == index) { kind = (byte)(128 | item[0]); sub = item[1]; occupied = false; }
                if (test % 8 == 1 && i == 2) { occupied = true; otherSubtype = 17; }
                if (test % 8 == 2 && i == 5) occupied = true;
                slots[i * 5] = kind; slots[i * 5 + 1] = reserved; slots[i * 5 + 2] = sub;
                BinaryPrimitives.WriteUInt16LittleEndian(slots.AsSpan(i * 5 + 3), occupied ? (ushort)(0x6010 + i * 2) : (ushort)0);
                if (i == 2) slot2Subtype = otherSubtype;
            }
            var result = InventoryInsertionRules.InsertChecked(slots, index, 0x6004, item, tables, chain, player < 2 ? player : -1, slot2Subtype, silent, candidate, 0x6000);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Inserted ? (ushort)1 : (ushort)0); hash.AppendData(output[..2]); hash.AppendData(slots);
            foreach (var node in chain)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(output, node.Totals.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], node.Totals.Word10); hash.AppendData(output);
            }
            output[0] = result.RecalculateLoad ? (byte)1 : (byte)0; output[1] = (byte)result.Messages.Length; hash.AppendData(output[..2]);
            foreach (ushort message in result.Messages) { BinaryPrimitives.WriteUInt16LittleEndian(output, message); hash.AppendData(output[..2]); }
            hash.AppendData(item.AsSpan(10, 2));
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "89fe80d5f51167b571f523d770693dfd41a4f6172b611e0c902047cde94d1f68", "Explicit-slot insertion differs from native execution.");
        Console.WriteLine("PASS episode-one container slot insertion: 4,096 native admission/nesting/compatibility/parent/message integration cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
