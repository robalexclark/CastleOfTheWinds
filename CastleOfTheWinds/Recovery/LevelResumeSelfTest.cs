using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LevelResumeSelfTest
{
    public static void Run()
    {
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int i = 0; i < 2048; i++)
        {
            uint saved = 12345678, now = saved + (uint)i * 60123;
            if (i % 4 == 0) saved = now + 123;
            if (i % 31 == 0) saved = 0;
            for (int j = 0; j < 4; j++)
            {
                var entity = new byte[38];
                BinaryPrimitives.WriteInt16LittleEndian(entity.AsSpan(2), unchecked((short)(((i * 97 + j * 13) & 65535) - 32768)));
                BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(4), (ushort)(100 + j * 10));
                BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), 0x87654321u + (uint)j);
                LevelResumeRules.ResumeEntity(entity, saved, now);
                digest.AppendData(entity.AsSpan(2, 2)); digest.AppendData(entity.AsSpan(14, 4));
            }
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "db2eb0ba1c9d4ba5a7fcf93489d13ad7140b7fefbb61778493f6a6fa25a90393")
            throw new InvalidDataException($"Creature return-time healing/clock differs from native0714: {actual}.");
        Console.WriteLine("PASS creature level resume: 2,048 native four-creature cases match healing, clock synchronization, future/zero save times and 16-bit health arithmetic.");
    }
}
