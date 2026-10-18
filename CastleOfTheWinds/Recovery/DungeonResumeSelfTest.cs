using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DungeonResumeSelfTest
{
    public static void Run()
    {
        uint state = 0x12345678;
        uint Next() => state = unchecked(state * 1664525 + 1013904223);
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> result = stackalloc byte[4];
        for (int test = 0; test < 8192; test++)
        {
            uint saved = Next(), now = Next();
            ushort depth = (ushort)Next(), difficulty = (ushort)Next(), count = (ushort)Next();
            bool present = (Next() >> 31) != 0;
            if (test < 4096)
            {
                saved = new uint[] { 0, 1, 600, 18000, uint.MaxValue }[test % 5];
                now = new uint[] { 0, 599, 600, 17999, 18000, uint.MaxValue }[test % 6];
                depth = new ushort[] { 0, 1, 20, 32768, 65535 }[test % 5];
                difficulty = new ushort[] { 0, 1, 3, 32768, 65535 }[test % 5];
                count = (ushort)(test % 40); present = (test / 3) % 2 != 0;
            }
            var plan = LevelResumeRules.DungeonCatchUp(saved, now, depth, difficulty, count, present);
            BinaryPrimitives.WriteUInt16LittleEndian(result, plan.SpawnAttempts);
            BinaryPrimitives.WriteUInt16LittleEndian(result[2..], plan.EffectTicks);
            digest.AppendData(result);
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "ec98962bb5095f68888efd37d389d55510140751106d0d14451dc2fe64790653")
            throw new InvalidDataException($"Dungeon return-time replenishment differs from native0714: {actual}.");
        Console.WriteLine("PASS dungeon resume: 8,192 native cases match replenishment attempts, registry admission and effect ticks, including unsigned clock and 16-bit arithmetic boundaries.");
    }
}
