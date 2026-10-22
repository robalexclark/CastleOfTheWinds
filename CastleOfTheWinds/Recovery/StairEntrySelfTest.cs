using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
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
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/stair-entry-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Stair encounter fixture source mismatch.");
        var bodies = root.GetProperty("encounterBodies").EnumerateArray().ToArray();
        if (bodies.Length != 2) throw new InvalidDataException("Native occupied stair cases are missing.");
        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i]; var calls = body.GetProperty("calls").EnumerateArray().ToArray();
            if (body.GetProperty("action").GetInt32() != 9 + i || body.GetProperty("terrain").GetInt32() != 18 + i || calls.Length != 3 ||
                calls[0].GetProperty("call").GetString() != "1040:125a" || !calls[0].GetProperty("args").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual([0x6000]) ||
                calls[1].GetProperty("call").GetString() != "1058:10b8" || !calls[1].GetProperty("args").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual([50, 0]) || calls[1].GetProperty("result").GetInt32() != 50 ||
                calls[2].GetProperty("call").GetString() != "1058:0bb0" || !calls[2].GetProperty("args").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual([0, 50]))
                throw new InvalidDataException($"Native action{9 + i} occupied stair encounter boundary differs.");
        }
        Console.WriteLine("PASS stair entry: 8,192 native gates plus both occupied-stair routes to125a, 50-unit time scaling and the0bb0 scheduler boundary.");
    }
}
