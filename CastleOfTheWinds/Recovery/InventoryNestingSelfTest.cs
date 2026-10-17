using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class InventoryNestingSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x4d4, 0x571 - 0x4d4))) == "e9a29de787fc8c1194df9eb3f6eddbf032ad706c6e7edd7e60c363a4d6fa01e0", "Nesting safeguard source changed.");
        uint seed = 0x12345678;
        byte Rand() { seed = unchecked(1664525 * seed + 1013904223); return (byte)(seed >> 8); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[4];
        var flags = new byte[10];
        for (int test = 0; test < 8192; test++)
        {
            for (int i = 0; i < flags.Length; i++) flags[i] = Rand();
            ContainerNode Tree(int i) => new(flags[i], i < 3 ? [Tree(i * 2 + 1), Tree(i * 2 + 2)] : []);
            var result = InventoryNestingRules.Check(test % 4 == 0 ? [] : flags.AsSpan(7), Tree(0));
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.Allowed ? (ushort)0 : (ushort)1);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], result.Message);
            hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "c3cc6449e385ea1e684fef11fe7e96b4662a243298ec0f0d224adce02b991408", "Nesting safeguard differs from native execution.");
        var restricted = new ContainerNode(2, []);
        Require(InventoryNestingRules.Check([0], restricted).Allowed, "Unrestricted destination incorrectly scanned candidate.");
        Require(InventoryNestingRules.Check([], restricted) == new InventoryEntry(false, 0x428), "Direct scan missed restriction.");
        Require(InventoryNestingRules.Check([2], new(0, [null, restricted])).Allowed, "Non-container child was recursively scanned.");
        Require(!InventoryNestingRules.Check([2], new(0, [new(0x82, [])])).Allowed, "Nested restricted container was missed.");
        Require(InventoryNestingRules.Check([6], restricted).Allowed, "Flag 4 did not cancel flag-2 pattern.");
        bool rejected = false;
        try { InventoryNestingRules.Check([], null!); } catch (ArgumentNullException) { rejected = true; }
        Require(rejected, "Null candidate accepted.");
        Console.WriteLine("PASS episode-one inventory nesting: 8,192 native recursive flag/message cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
