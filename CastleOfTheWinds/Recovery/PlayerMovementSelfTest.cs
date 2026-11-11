using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PlayerMovementSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[8]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0, 0x3bf))) == "8e1d90f1f7fa9339135b638e694b6a55641cfafdd4e8d14ec0a30a081c5a6c4c", "Player step dispatcher changed.");
        var graphics = games[0].Data(games[0].Segments[20]);
        byte[] definitions = Enumerable.Range(0, 132).Select(i => graphics[0x10e + i * 4]).ToArray();
        byte[] categories = Enumerable.Range(0, 132).Select(i => graphics[0x10f + i * 4]).ToArray();
        var dynamic = new byte[132];
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[16];
        ushort[] repeats = [0, 1, 65535]; ushort?[] occupants = [null, 0];
        for (int test = 0; test < 8192; test++)
        {
            short width = (short)(1 + Rand(64)), height = (short)(1 + Rand(64));
            var origin = new MapPosition((short)Rand(width), (short)Rand(height)); int direction = Rand(16); ushort action = (ushort)(direction < 8 ? direction + 1 : direction + 35);
            byte terrain = (byte)Rand(132), flags = (byte)Rand(256), originFlags = (byte)Rand(256);
            ushort repeat = repeats[Rand(3)], mode = (ushort)Rand(2), option = (ushort)Rand(2);
            ushort? occupant = occupants[Rand(2)]; ushort second = (ushort)Rand(65536); dynamic[terrain] = (byte)Rand(256);
            ushort load = (ushort)Rand(65536), factor = (ushort)Rand(65536), divisor = (ushort)(1 + Rand(65535));
            byte objectIndex = occupant is null ? (byte)0 : (byte)1;
            if (MovementRules.GetBoundedDestination(action, origin, width, height, repeat)!.Value.Position == origin) originFlags = flags;
            var result = PlayerStepRules.Evaluate(action, origin, width, height, terrain, flags, objectIndex, occupant,
                objectIndex == 0 ? null : second, originFlags, repeat, mode, option, definitions, categories, dynamic);
            var movement = PlayerMovementRules.Complete(result, origin, action, load, factor, divisor);
            output[0] = (byte)movement.Current.Y; output[1] = (byte)movement.Current.X;
            output[2] = movement.Previous is MapPosition previous ? (byte)previous.Y : (byte)255;
            output[3] = movement.Previous is MapPosition prior ? (byte)prior.X : (byte)255;
            output[4] = result.Terrain; output[5] = result.Flags; output[6] = result.ObjectIndex;
            BinaryPrimitives.WriteUInt16LittleEndian(output[7..], result.Repeat);
            BinaryPrimitives.WriteUInt16LittleEndian(output[9..], (ushort)movement.Requests.Count); hash.AppendData(output[..11]);
            foreach (var request in movement.Requests)
            {
                output[0] = (byte)request.Kind; BinaryPrimitives.WriteUInt16LittleEndian(output[1..], request.First);
                BinaryPrimitives.WriteUInt16LittleEndian(output[3..], request.Second); hash.AppendData(output[..5]);
            }
        }
        var actualHash = Convert.ToHexStringLower(hash.GetHashAndReset());
        Require(actualHash == "ab209b6c38e089eb68ac13f7d8c95fee8fc6dfbecb6bc0d10c32f9d627b6e3e0", "Combined player movement requests differ from native execution.");
        Console.WriteLine("PASS episode-one player movement: 8,192 native decision/position/time/request-order integration cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
