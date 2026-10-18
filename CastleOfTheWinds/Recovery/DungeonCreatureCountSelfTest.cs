using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DungeonCreatureCountSelfTest
{
    public static void Run()
    {
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var result = new byte[6];
        for (int test = 0; test < 8192; test++)
        {
            ushort depth = (ushort)Rand(), difficulty = (ushort)Rand(), multiplier = (ushort)Rand(); uint random = Rand();
            if (test < 4096)
            {
                depth = new ushort[] { 0, 1, 2, 8, 32768, 65535 }[test % 6];
                difficulty = new ushort[] { 0, 1, 2, 3, 32768, 65535 }[test % 6];
                multiplier = new ushort[] { 0, 1, 2, 32768, 65535 }[test % 5];
            }
            ushort attempts = DungeonCreaturePopulationRules.Attempts(depth, difficulty, multiplier, ref random);
            BinaryPrimitives.WriteUInt16LittleEndian(result, attempts); BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(2), random); hash.AppendData(result);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "0af156caff376b63e210ec0080b91c4c51e7f5861f05f64426c6a07be4dd5395")
            throw new InvalidDataException("Creature population count/RNG differs from original arithmetic.");
        Console.WriteLine("PASS dungeon creature counts: 8,192 native depth/difficulty/multiplier, zero-bound draw, unsigned wrapping and RNG cases.");
    }
}
