using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LineOfSightSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] code = games[0].Data(games[0].Segments[20]);
        byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        byte clear = (byte)Array.FindIndex(definitions, f => (f & 64) == 0), opaque = (byte)Array.FindIndex(definitions, f => (f & 64) != 0);
        using var traces = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/line-of-sight-traces-episode-1.json"))));
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(seed * 1664525 + 1013904223); return (int)((seed >> 8) % n); }
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int i = 0; i < 4096; i++)
        {
            var a = new MapPosition((short)Rand(64), (short)Rand(64)); var b = new MapPosition((short)Rand(64), (short)Rand(64));
            var raw = new byte[64 * 64 * 3];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                raw[(y * 64 + x) * 3] = i % 4 == 0 ? clear : i % 4 == 1 ? opaque : i % 4 == 2 ? (byte)((x * 17 + y * 31 + i) % 256) : (x * 17 + y * 31 + i) % 29 == 0 ? opaque : clear;
            var queried = new List<byte>();
            bool Transparent(MapPosition position)
            {
                queried.Add((byte)position.X); queried.Add((byte)position.Y);
                return (definitions[raw[(position.Y * 64 + position.X) * 3]] & 64) == 0;
            }
            bool visible = VisibilityRules.HasLineOfSight(a, b, Transparent);
            {
                var native = traces.RootElement[i]; var expected = native.GetProperty("queries").EnumerateArray().SelectMany(p => p.EnumerateArray().Select(n => n.GetByte())).ToArray();
                if (!expected.SequenceEqual(queried) || native.GetProperty("visible").GetInt32() != (visible ? 1 : 0))
                    throw new InvalidDataException($"LOS case{i} {a}->{b}: expected {string.Join(',', expected)}, actual {string.Join(',', queried)}.");
            }
            var header = new byte[3]; header[0] = visible ? (byte)1 : (byte)0; BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(1), (ushort)(queried.Count / 2));
            digest.AppendData(header); digest.AppendData(queried.ToArray());
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "48fd0eb6aa35e34a2f8e79c04c3c97c3aeea0de2f22856afa35c02e8fc308ddd") throw new InvalidDataException($"Line-of-sight result/queried cells differ from native14ce: {actual}.");
        Console.WriteLine("PASS line of sight: 4,096 native terrain-opacity and exact visited-cell traces, including endpoints, blocked paths and diagonal ties.");
    }
}
