using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredFixedDungeonLevel(short Width, short Height, byte[] Map, SceneObject[] Objects,
    byte[] CreatureDescriptors);

public static class FixedCampaignDungeonRecovery
{
    public static RecoveredFixedDungeonLevel Read(NeImage image, ushort level)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Fixed dungeon offsets require the supplied episode-one executable.");
        int metadataOffset = 0x63 + level * 36;
        byte[] metadata = image.Data(image.Segments[10]);
        ushort type = BinaryWord(metadata, metadataOffset);
        bool openingTown = level <= 1 && type == level;
        bool fixedDungeon = level is >= 7 and <= 9 && type == level - 3;
        bool burnedTown = level == 21 && type == 7;
        if (!openingTown && !fixedDungeon && !burnedTown)
            throw new NotSupportedException("Native1050:0694 construction for this fixed area is not recovered."); // recovery-guard: e1-level-cache-transition
        short height = metadata[metadataOffset + 10], width = metadata[metadataOffset + 11];
        var segment = image.Segments[level switch { 0 => 24, 1 => 26, 21 => 25, _ => level + 21 }];
        byte[] source = image.Data(segment);
        if (source.Length < segment.MinimumAllocation) Array.Resize(ref source, segment.MinimumAllocation);
        var map = new byte[0x3000];
        int cells = height * 64;
        var objects = new List<SceneObject>();
        byte[] creatures = [];
        if (openingTown)
        {
            CopyTerrain(source, level == 0 ? 0x15a : 0x119, cells, map);
            ReadObjects(source, 0xb1, level == 0 ? 13 : 8, map, objects);
            if (level == 0) MapMappingRules.Reveal(map, width, height, new(0, 0), image.Data(image.Segments[20]), true);
        }
        else if (level == 21)
        {
            CopyTerrain(source, 0xb1, cells, map);
            ReadObjects(source, 0x7b1, 6, map, objects);
            MapMappingRules.Reveal(map, width, height, new(0, 0), image.Data(image.Segments[20]), true);
        }
        else if (level == 7)
        {
            CopyTerrain(source, 0xb1, cells, map);
            ReadObjects(source, 0x631, 19, map, objects);
            MapMappingRules.Reveal(map, width, height, new(0, 0), image.Data(image.Segments[20]), true);
        }
        else if (level == 8)
        {
            CopyTerrain(source, 0xf2, cells, map);
            ReadObjects(source, 0xb1, 5, map, objects);
        }
        else
        {
            DecodeTerrain(source, 0x211, cells, map);
            ReadObject(source, 0x1dc, map, objects);
            int itemCount = source[0x1e9];
            if (itemCount != 0) throw new NotSupportedException("Level 9 fixed item records still need their native factory route.");
            int count = source[0x1eb];
            if (0x201 + count * 4 > source.Length) throw new InvalidDataException("Level 9 creature descriptors exceed their original code segment.");
            creatures = source.AsSpan(0x201, count * 4).ToArray();
        }
        return new(width, height, map, objects.ToArray(), creatures);
    }

    static void CopyTerrain(byte[] source, int offset, int cells, byte[] map)
    {
        if (offset < 0 || cells > source.Length - offset) throw new InvalidDataException("Fixed dungeon terrain exceeds its original code segment.");
        for (int i = 0; i < cells; i++) { map[i * 3] = source[offset + i]; map[i * 3 + 1] = 6; }
    }

    static void DecodeTerrain(byte[] source, int offset, int cells, byte[] map)
    {
        byte flags = 0;
        for (int i = 0; i < cells; i++)
        {
            if (offset >= source.Length) throw new InvalidDataException("Truncated fixed dungeon terrain stream.");
            byte terrain = source[offset++];
            if (terrain == 0xff)
            {
                if (offset + 1 >= source.Length) throw new InvalidDataException("Truncated fixed dungeon terrain escape.");
                flags = source[offset++]; terrain = source[offset++];
            }
            int cell = i * 3; map[cell] = terrain; map[cell + 1] = flags;
        }
    }

    static void ReadObjects(byte[] source, int offset, int count, byte[] map, List<SceneObject> objects)
    {
        for (byte index = 1; index <= count; index++, offset += 13) ReadObject(source, offset, map, objects, index);
    }

    static void ReadObject(byte[] source, int offset, byte[] map, List<SceneObject> objects, byte index = 1)
    {
        if (offset + 13 > source.Length) throw new InvalidDataException("Fixed dungeon object descriptor exceeds its original code segment.");
        var point = new MapPosition(source[offset + 1], source[offset]);
        if (point.X >= 64 || point.Y >= 64 || (index == 0 || objects.Any(item => item.Index == index)))
            throw new InvalidDataException("Fixed dungeon object coordinate or index is invalid.");
        int cell = (point.Y * 64 + point.X) * 3;
        source.AsSpan(offset + 2, 3).CopyTo(map.AsSpan(cell)); map[cell + 2] = index;
        objects.Add(new(index, point, source.AsSpan(offset + 5, 8).ToArray()));
    }

    static ushort BinaryWord(ReadOnlySpan<byte> bytes, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
