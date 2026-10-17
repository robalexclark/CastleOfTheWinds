using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventorySlotSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x622, 0x6c8 - 0x622))) == "3f50fca33dc396cb3fff195f229eedd45f4b547a063b2c9cc53262e4b68aa984", "Slot predicate source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)(seed % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[4];
        for (int test = 0; test < 8192; test++)
        {
            bool player = Rand(2) != 0;
            int index = Rand(15);
            byte kind = (byte)Rand(256), subtype = (byte)Rand(256), slotKind = (byte)Rand(256), slotSubtype = (byte)Rand(256);
            bool occupied = Rand(2) != 0;
            int other = Rand(3);
            ushort silent = (ushort)Rand(3);
            if (test % 4 == 0) { index = 5; kind = 8; slotKind = slotSubtype = 0; }
            if (test % 4 == 1) { index = 2; kind = 6; subtype = 17; slotKind = slotSubtype = 0; }
            if (test % 4 == 2) { slotKind = kind; slotSubtype = subtype; occupied = false; }
            if (index is 2 or 5) occupied = other != 0; // Native slot occupancy fields overlap the referenced equipment handles.
            var result = InventorySlotRules.Check(index, new(slotKind, slotSubtype, occupied), kind, subtype, player,
                other == 0 ? null : other == 1 ? (byte)17 : (byte)3, other != 0, silent);
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Allowed ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], result.Message);
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "75b654c9a862f988c04ec11c3b516d6485831248db7077667cce3ee47eee1749", "Slot compatibility differs from native execution.");
        Require(InventorySlotRules.Check(0, new(0x80, 0, false), 255, 255, false, null, false, 0).Allowed, "Masked wildcard rejected.");
        Require(InventorySlotRules.Check(5, default, 8, 0, true, 17, false, 0) == new InventoryEntry(false, 0x2dc), "Equipment conflict message mismatch.");
        bool rejected = false;
        try { InventorySlotRules.Check(-1, default, 0, 0, false, null, false, 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Negative slot accepted.");
        Console.WriteLine("PASS episode-one inventory slots: 8,192 native compatibility/conflict/message cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
