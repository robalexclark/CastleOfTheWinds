using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PlayerStepSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunDomain(games, 132, "ef3274c0673075781a0a246b6af6f88fcdcbd136c04d7442ed854dfa1c92ef3e");
        RunDomain(games, 256, "40c45eaa1a4b9697128749afa7816b17d932e6661ee7ff6e03738b03e0f356c3");
    }
    static void RunDomain(NeImage[] games, int tileCount, string expected)
    {
        var code = games[0].Data(games[0].Segments[8]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0, 0x3bf))) == "8e1d90f1f7fa9339135b638e694b6a55641cfafdd4e8d14ec0a30a081c5a6c4c", "Player step dispatcher changed.");
        var graphics = games[0].Data(games[0].Segments[20]);
        byte[] definitions = Enumerable.Range(0, tileCount).Select(i => graphics[0x10e + i * 4]).ToArray();
        byte[] categories = Enumerable.Range(0, tileCount).Select(i => graphics[0x10f + i * 4]).ToArray();
        var dynamic = new byte[tileCount];
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[13];
        ushort[] repeats = [0, 1, 65535]; ushort?[] occupants = [null, 0, 1, 65535];
        for (int test = 0; test < 8192; test++)
        {
            short width = (short)(1 + Rand(64)), height = (short)(1 + Rand(64));
            var origin = new MapPosition((short)Rand(width), (short)Rand(height)); int direction = Rand(16); ushort action = (ushort)(direction < 8 ? direction + 1 : direction + 35);
            byte terrain = (byte)Rand(tileCount), flags = (byte)Rand(256), originFlags = (byte)Rand(256);
            ushort repeat = repeats[Rand(3)], mode = (ushort)Rand(2), option = (ushort)Rand(2);
            ushort? occupant = occupants[Rand(4)]; ushort second = (ushort)Rand(65536); dynamic[terrain] = (byte)Rand(256);
            byte objectIndex = occupant is null ? (byte)0 : (byte)1;
            if (MovementRules.GetBoundedDestination(action, origin, width, height, repeat)!.Value.Position == origin) originFlags = flags;
            var result = PlayerStepRules.Evaluate(action, origin, width, height, terrain, flags, objectIndex, occupant,
                objectIndex == 0 ? null : second, originFlags, repeat, mode, option, definitions, categories, dynamic);
            BinaryPrimitives.WriteInt16LittleEndian(output, result.Destination.X); BinaryPrimitives.WriteInt16LittleEndian(output[2..], result.Destination.Y);
            output[4] = result.Terrain; output[5] = result.Flags; output[6] = result.ObjectIndex;
            BinaryPrimitives.WriteUInt16LittleEndian(output[7..], result.Repeat); BinaryPrimitives.WriteUInt16LittleEndian(output[9..], result.DoorCost);
            output[11] = result.Redraw ? (byte)1 : (byte)0; output[12] = (byte)result.Route; hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == expected, "Combined player step decisions differ from native execution.");
        Console.WriteLine($"PASS episode-one player step: 8,192 native adjacency/bounds/door/occupant/terrain/running cases across {tileCount} byte values.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
