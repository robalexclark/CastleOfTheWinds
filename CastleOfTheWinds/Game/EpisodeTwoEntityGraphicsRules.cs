using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoEntityGraphicsRules
{
    public static ushort ReadIconResourceId(ReadOnlySpan<byte> creatureCode, byte species)
    {
        if (creatureCode.Length < 0x0af0 + 256 * 2)
            throw new ArgumentException("Expected the original C2 species icon table.", nameof(creatureCode));
        return BinaryPrimitives.ReadUInt16LittleEndian(creatureCode.Slice(0x0af0 + species * 2, 2));
    }

    public static bool ShouldDraw(byte[] data, ReadOnlySpan<byte> actor, byte[] creatureDefinitions)
    {
        if (data.Length != 65536 || actor.Length < 24 || creatureDefinitions.Length < 0xc9 + 256 * 0x12)
            throw new ArgumentException("Expected C2 world, actor record and creature definitions.");
        byte species = actor[1];
        return (creatureDefinitions[0xc9 + species * 0x12 + 1] & 0x80) == 0 &&
            (actor[10] & 1) != 0 && (actor[21] == 0xff
                ? actor[23] >= data[0x4e23]
                : actor[21] >= 4);
    }

    public static bool IsVisible(byte[] data, MapPosition target, byte species,
        byte[] creatureDefinitions, byte[] terrainDefinitions, bool mapMode = false)
    {
        if (data.Length != 65536 || creatureDefinitions.Length < 0xc2 + 256 * 0x12 ||
            terrainDefinitions.Length < 0xf6 + 256 * 4)
            throw new ArgumentException("Expected C2 world, creature and terrain definitions.");
        if (target.X is < 0 or > 63 || target.Y is < 0 or > 63) throw new ArgumentOutOfRangeException(nameof(target));

        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
        if (!mapMode && (target.Y < Word(0x4cee) || target.Y > Word(0x3d06) ||
            target.X < Word(0x3d92) || target.X > Word(0x4ee4))) return false;
        if (Word(0x4a48) != 0) return true;

        int cell = 0x0cf2 + (target.Y * 64 + target.X) * 3;
        MapPosition player = new(data[0x4e23], data[0x4e22]);
        if ((data[cell + 1] & 4) == 0 &&
            creatureDefinitions[0xc2 + species * 0x12] < MovementRules.GetDistance(target, player)) return false;
        return VisibilityRules.HasLineOfSight(target, player, position =>
        {
            byte tile = data[0x0cf2 + (position.Y * 64 + position.X) * 3];
            return (terrainDefinitions[0xf6 + tile * 4] & 0x40) == 0;
        });
    }
}
