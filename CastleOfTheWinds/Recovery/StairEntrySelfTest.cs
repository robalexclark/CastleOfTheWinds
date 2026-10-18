using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class StairEntrySelfTest
{
    public static void Run()
    {
        uint state = 0x12345678;
        int Next(int limit) { state = unchecked(state * 1664525 + 1013904223); return (int)((state >> 8) % limit); }
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> bytes = stackalloc byte[5];
        for (int test = 0; test < 8192; test++)
        {
            ushort action = (ushort)(9 + Next(2));
            byte[] terrainChoices = [18, 19, (byte)Next(256)]; byte terrain = terrainChoices[Next(3)];
            ushort repeat = new ushort[] { 0, 1, 65535 }[Next(3)];
            ushort? occupant = new ushort?[] { null, 0, 1, 65535 }[Next(4)];
            _ = Next(64); _ = Next(64);
            var result = MovementEntryRules.EvaluateStair(action, terrain, repeat, occupant);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, result.MessageId);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[2..], result.Repeat);
            bytes[4] = (byte)result.Route; digest.AppendData(bytes);
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "7b79a4622f13dcf42c6ff88e47a22e1c0eb8e33d0f11c65d1fd37077dda3f90b")
            throw new InvalidDataException($"Stair entry differs from original1040: {actual}.");
        Console.WriteLine("PASS stair entry: 8,192 native up/down commands match terrain messages, occupant/connection routes and repeat cancellation before combat or transition.");
    }
}
