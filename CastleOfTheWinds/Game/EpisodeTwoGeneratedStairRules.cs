using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct EpisodeTwoStairConnection(byte Index, byte X, byte Y, byte DestinationLevel, byte DestinationEntry);

public static class EpisodeTwoGeneratedStairRules
{
    public static EpisodeTwoStairConnection? FindConnection(ReadOnlySpan<byte> data, ushort action, bool floorLoot = false)
    {
        if (data.Length != 65536 || action is not (9 or 10))
            throw new ArgumentException("Expected a C2 data segment and a climb-up or climb-down action.");
        ushort level = BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]);
        int x = data[0x4e23], y = data[0x4e22];
        if (level is < 2 or > 27)
            throw new ArgumentOutOfRangeException(nameof(data), "Generated stair lookup requires an Episode II dungeon level.");
        if (x >= 64 || y >= 64) return null;
        int cell = 0x0cf2 + (y * 64 + x) * 3;
        if (data[cell] != (action == 9 ? 0x12 : 0x13) || data[cell + 2] != 0 && !floorLoot) return null;
        int descriptor = 0x3da2 + level * 36;
        for (byte index = 0; index <= 6; index++)
        {
            int entry = descriptor + index * 4;
            if (data[entry] == y && data[entry + 1] == x)
                return new(index, (byte)x, (byte)y, data[entry + 2], data[entry + 3]);
        }
        return null;
    }
}
