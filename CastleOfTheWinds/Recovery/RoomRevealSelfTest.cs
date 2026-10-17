using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class RoomRevealSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[20]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x1785, 0x19de - 0x1785))) == "90e4aaa500b3f5626c197c4c5d0d4705e7e481311a7929541d185c2e5826dd8b", "Room reveal source changed.");
        var markers = Enumerable.Range(0, 132).Select(i => code[0x10d + i * 4]).ToArray();
        var definitions = Enumerable.Range(0, 132).Select(i => code[0x10e + i * 4]).ToArray();
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 4096; test++)
        {
            int width = 8 + Rand(13), height = 8 + Rand(13), x = 1 + Rand(width - 2), y = 1 + Rand(height - 2), pattern = Rand(4);
            var raw = new byte[height * 64 * 3];
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                byte tile = (byte)Rand(105), flags = (byte)(Rand(256) & 247), obj = (byte)Rand(256);
                bool marked = pattern == 0 || (pattern == 1 && Rand(2) != 0) || (pattern == 2 && (col == x || row == y))
                    || (pattern == 3 && col % 4 != 0 && row % 4 != 0);
                if (col > 0 && col < width - 1 && row > 0 && row < height - 1 && marked) flags |= 8;
                int offset = (row * 64 + col) * 3; raw[offset] = tile; raw[offset + 1] = flags; raw[offset + 2] = obj;
            }
            raw[(y * 64 + x) * 3 + 1] |= 8;
            RoomRevealRules.Reveal(raw, width, height, new((short)x, (short)y), markers, definitions); hash.AppendData(raw);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "4c74ab0a96b0e563e18268f11c931d135c04a2fb6d0232146c4073ac4e157970", "Room reveal differs from native execution.");
        Console.WriteLine("PASS episode-one room reveal: 4,096 native region/tile/neighbor-flag mutation cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
