using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class CharacterCreationSelfTest
{
    public static void Run(NeImage[] games)
    {
        // Golden result comes from executing original x86, not a second C# implementation.
        // Reproduce with analysis/check_allocation.py; provenance is in evidence/ghidra/allocation-oracle.json.
        string[] sourceHashes = ["e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0", "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"];
        string[] sliceHashes = ["f185d961d844e20d89f0b9de3774145169c1de39ada381343fa5f12e02fbfb0e", "500187fcf11dba574ccbd25ea30fa26f2d52ffe4e6cff57f1b64fc5c66e88180"];
        int[] segmentIndices = [6, 3], sliceOffsets = [0x1ac6, 0x1af0];
        for (int episode = 0; episode < 2; episode++)
        {
            Require(games[episode].Sha256 == sourceHashes[episode], "Allocation oracle belongs to a different executable.");
            byte[] segment = games[episode].Data(games[episode].Segments[segmentIndices[episode]]);
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(sliceOffsets[episode], 79))) ==
                sliceHashes[episode], "Allocation instruction bytes changed.");
        }
        Require(CharacterCreationRules.InitialAttribute == 45 && CharacterCreationRules.InitialAvailablePoints == 50,
            "Initial allocation differs from original x86 oracle.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> resultBytes = stackalloc byte[6];
        int count = 0;
        for (int value = 20; value <= 72; value++)
        for (int points = 0; points <= 100; points++)
        for (int requested = -100; requested <= 100; requested++)
        {
            var result = CharacterCreationRules.AdjustAttribute(value, points, requested);
            Require(result.Value + result.AvailablePoints == value + points, "Attribute adjustment lost points.");
            BinaryPrimitives.WriteInt16LittleEndian(resultBytes, (short)result.Value);
            BinaryPrimitives.WriteInt16LittleEndian(resultBytes[2..], (short)result.AvailablePoints);
            BinaryPrimitives.WriteInt16LittleEndian(resultBytes[4..], (short)result.AppliedDelta);
            hash.AppendData(resultBytes);
            count++;
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) ==
            "62fdadbeabd51a660d8cb231fd767ca4ef20212037796e0f9ee94238948507d3", "C# allocation differs from original x86 oracle.");
        Require(CharacterCreationRules.AdjustAttribute(45, 50, int.MaxValue) == new AttributeAdjustment(72, 23, 27), "Large positive request overflowed.");
        Require(CharacterCreationRules.AdjustAttribute(45, 50, int.MinValue) == new AttributeAdjustment(20, 75, -25), "Large negative request overflowed.");
        foreach (var input in new[] { (19, 50), (73, 50), (45, -1), (45, 101) })
        {
            try { CharacterCreationRules.AdjustAttribute(input.Item1, input.Item2, 1); }
            catch (ArgumentOutOfRangeException) { continue; }
            throw new InvalidOperationException("Invalid character allocation was accepted.");
        }
        Console.WriteLine($"PASS recovered character allocation: {count:N0} cases match both episodes’ original x86 oracles, with source identity and input validation checks.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
