using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityTurnSelfTest
{
    public static void Run(NeImage[] games)
    {
        string fixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/entity-turn-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(fixture));
        byte[][] bases = oracle.RootElement.GetProperty("bases").EnumerateArray().Select(b => Convert.FromHexString(b.GetProperty("hex").GetString()!)).ToArray();
        byte[] code = games[0].Data(games[0].Segments[20]); byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int actionCalls = 0;
        for (int i = 0; i < 2048; i++)
        {
            byte[] data = new byte[65536], entity = bases[i % 3].ToArray();
            entity[10] = (byte)i; entity[11] = (byte)((i >> 8) & 7); entity[21] = i % 2 == 0 ? (byte)255 : (byte)0;
            entity[22] = 20; entity[23] = (byte)(18 + i % 5); entity[24] = i % 2 == 0 ? (byte)255 : (byte)20; entity[25] = 20; entity[26] = 99;
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), (uint)(1000 - i % 4 * 30));
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3cfa), 1000);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4dde), 63); BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x3cf6), 63);
            data[0x4d1c] = 20; data[0x4d1d] = (byte)(20 + i % 3);
            for (int cell = 0; cell < 4096; cell++) data[0xce2 + cell * 3] = 1;
            data[0xce3 + (20 * 64 + 20 + i % 3) * 3] = ((i >> 4) & 1) != 0 ? (byte)4 : (byte)0;
            uint random = 0x12345678u + (uint)i;
            ushort Random(ushort bound) { var next = OriginalRandomRules.Next(random, bound); random = next.State; return next.Value; }
            var trace = new List<ushort>(); var draws = new List<byte>();
            void Action(EntityActionRoutine routine)
            {
                if (entity[26] != 0) throw new InvalidDataException("Turn did not clear per-action marker.");
                trace.Add((ushort)routine);
                BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) + 25);
                entity[23] ^= 1; entity[26] = 7;
            }
            bool activity = EntityTurnRules.Run(data, entity, EntityDataRecovery.ReadAwarenessRange(games[0], entity[1]), definitions, Random, Action,
                p => { draws.Add((byte)p.X); draws.Add((byte)p.Y); });
            if (draws.Count != 2) throw new InvalidDataException("Turn redraw count differs.");
            digest.AppendData(entity); var randomBytes = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(randomBytes, random); digest.AppendData(randomBytes);
            var header = new byte[3]; header[0] = activity ? (byte)1 : (byte)0; BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(1), (ushort)trace.Count); digest.AppendData(header);
            foreach (ushort routine in trace) { var bytes = new byte[2]; BinaryPrimitives.WriteUInt16LittleEndian(bytes, routine); digest.AppendData(bytes); }
            digest.AppendData(draws.ToArray()); actionCalls += trace.Count;
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "640749797682f1cb82e6c0f513a44a134a65fcbdc4c8f666f5edcb283fccad7c" || actionCalls != 2227)
            throw new InvalidDataException($"Default creature turn differs from native0874: {actual}, actions {actionCalls}.");
        Console.WriteLine("PASS default creature turn: 2,048 full native mode1 cases match raw records, actual perception/RNG/delay, 2,227 action callbacks and redraw origins.");
    }
}
