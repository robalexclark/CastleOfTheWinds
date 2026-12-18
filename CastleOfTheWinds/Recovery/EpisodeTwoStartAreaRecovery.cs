using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredEpisodeTwoStartArea(short Width, short Height, MapPosition Start,
    byte[] Map, byte[] Metadata, SceneObject[] Objects);

public static class EpisodeTwoStartAreaRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    // Strip only linked floor piles on the four keep approaches before matching the fixed map.
    internal static int StripKeepPiles(Span<byte> map, IReadOnlyDictionary<byte, byte[]> objects, int fixedCount)
    {
        var extra = new HashSet<byte>();
        for (int y = 21; y <= 24; y++)
        {
            int cell = (y * 64 + 28) * 3 + 2;
            byte index = map[cell];
            if (index == 0) continue;
            if (index <= fixedCount || !extra.Add(index) || extra.Count > 2 ||
                !objects.TryGetValue(index, out var pile) || pile is not [0, 0, _, _, 0, 0, 0, 0] ||
                (pile[2] | pile[3]) == 0) return -1;
            map[cell] = 0;
        }
        return extra.Count;
    }

    internal static bool MatchesTownObject(SceneObject expected, byte[] record) =>
        record.SequenceEqual(expected.State) ||
        expected.Index is 31 or 32 && record is [0, 0, _, _, 0, 0x60, 0, 0];

    internal static bool MatchesTownWithPiles(RecoveredEpisodeTwoStartArea area, ReadOnlySpan<byte> map,
        IReadOnlyDictionary<byte, byte[]> objects)
    {
        if (objects.Count > area.Objects.Length + 2 || objects.Count < area.Objects.Length) return false;
        byte[] layout = map[..area.Map.Length].ToArray();
        return StripKeepPiles(layout, objects, area.Objects.Length) == objects.Count - area.Objects.Length &&
            layout.AsSpan().SequenceEqual(area.Map) &&
            area.Objects.All(o => objects.TryGetValue(o.Index, out var obj) &&
                MatchesTownObject(o, obj));
    }

    public static RecoveredEpisodeTwoStartArea Read(NeImage image) => Read(image, 0);

    public static RecoveredEpisodeTwoStartArea Read(NeImage image, int level)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("Episode Two fixed-area offsets require the supplied executable.");
        if (level == 2) return ReadLevelTwo(image);
        if (level is not (0 or 1)) throw new InvalidDataException($"Episode Two level{level} constructor is not recovered.");
        byte[] levelDefinitions = image.Data(image.Segments[7]);
        int areaSegmentIndex = level == 0 ? 21 : 22;
        byte[] areaDefinitions = image.Data(image.Segments[areaSegmentIndex]);
        byte[] tileMappings = image.Data(image.Segments[17]);
        int metadataOffset = 0x9b + level * 0x24;
        int terrainOffset = level == 0 ? 0x25e : 0xcb;
        int cellCount = level == 0 ? 0x0c00 : 0x0a00;
        int objectCount = level == 0 ? 33 : 2;
        const int mapLength = 0x3000, objectTableOffset = 0x00b1;

        if (levelDefinitions.Length < metadataOffset + 36 || (level == 0 && tileMappings.Length < 0x4f4))
            throw new InvalidDataException("Episode Two level-zero source tables are truncated.");
        var metadata = levelDefinitions.AsSpan(metadataOffset, 36).ToArray();
        if (metadata[0] != level || metadata[1] != 0)
            throw new InvalidDataException($"Episode Two level{level} does not use its recovered fixed-area constructor.");
        int height = metadata[10], width = metadata[11];
        if (width is < 1 or > 64 || height is < 1 or > 64)
            throw new InvalidDataException($"Episode Two level{level} dimensions are outside the native map bounds.");
        if (areaDefinitions.Length < terrainOffset || image.Segments[areaSegmentIndex].MinimumAllocation < terrainOffset + cellCount)
            throw new InvalidDataException($"Episode Two level{level} fixed-area terrain is truncated.");
        if (areaDefinitions.Length < terrainOffset + cellCount) Array.Resize(ref areaDefinitions, terrainOffset + cellCount);

        var map = new byte[mapLength];
        for (int cell = 0; cell < cellCount; cell++)
        {
            map[cell * 3] = areaDefinitions[terrainOffset + cell];
            map[cell * 3 + 1] = 6;
        }

        var objects = new SceneObject[objectCount];
        for (byte index = 1; index <= objectCount; index++)
        {
            int entry = objectTableOffset + (index - 1) * 13;
            var position = new MapPosition(areaDefinitions[entry + 1], areaDefinitions[entry]);
            int cell = (position.Y * 64 + position.X) * 3;
            areaDefinitions.AsSpan(entry + 2, 3).CopyTo(map.AsSpan(cell, 3));
            map[cell + 2] = index;
            objects[index - 1] = new(index, position, areaDefinitions.AsSpan(entry + 5, 8).ToArray());
        }

        if (level == 0)
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int cell = (y * 64 + x) * 3;
            byte terrain = map[cell];
            byte flags = (byte)(map[cell + 1] | 2);
            if (tileMappings[0xf7 + terrain * 4] == 11) flags &= 0xef;
            if (terrain == 25) terrain = 16;
            if ((flags & 8) != 0)
            {
                if (terrain == 1) terrain = 2;
                else if ((tileMappings[0xf5 + terrain * 4] & 0x7f) == 2) terrain = unchecked((byte)(terrain + 0x1b));
                flags |= 4;
            }
            map[cell] = terrain;
            map[cell + 1] = flags;
        }

        return new((short)width, (short)height, new(metadata[13], metadata[12]), map, metadata, objects);
    }

    static RecoveredEpisodeTwoStartArea ReadLevelTwo(NeImage image)
    {
        byte[] levelDefinitions = image.Data(image.Segments[7]);
        const int metadataOffset = 0x9b + 2 * 0x24, mapLength = 0x3000, cells = 25 * 64, rleOffset = 0x238;
        if (levelDefinitions.Length < metadataOffset + 36)
            throw new InvalidDataException("Episode Two level-two metadata is truncated.");
        byte[] metadata = levelDefinitions.AsSpan(metadataOffset, 36).ToArray();
        if (metadata[0] != 3 || metadata[1] != 0 || metadata[10] != 25 || metadata[11] != 25)
            throw new InvalidDataException("Episode Two level2 does not use its recovered type-three constructor.");

        Segment codeSegment = image.Segments[23];
        byte[] definitions = image.Data(codeSegment);
        if (definitions.Length < 0x238 || codeSegment.MinimumAllocation < 0x8fa)
            throw new InvalidDataException("Episode Two level-two RLE data or native allocation is truncated.");
        if (definitions.Length < codeSegment.MinimumAllocation) Array.Resize(ref definitions, codeSegment.MinimumAllocation);

        var map = new byte[mapLength];
        int source = rleOffset;
        byte flags = 0;
        for (int cell = 0; cell < cells; cell++)
        {
            while (definitions[source] == 0xff)
            {
                if (source + 1 >= definitions.Length) throw new InvalidDataException("Truncated Episode Two level-two RLE flag run.");
                flags = definitions[source + 1]; source += 2;
            }
            map[cell * 3] = definitions[source++];
            map[cell * 3 + 1] = flags;
        }

        var objects = new SceneObject[4];
        for (byte index = 1; index <= objects.Length; index++)
        {
            int entry = 0x1dc + (index - 1) * 13;
            var position = new MapPosition(definitions[entry + 1], definitions[entry]);
            if (position.X >= metadata[11] || position.Y >= metadata[10])
                throw new InvalidDataException("Episode Two level-two static object is outside its map.");
            int cell = (position.Y * 64 + position.X) * 3;
            definitions.AsSpan(entry + 2, 3).CopyTo(map.AsSpan(cell, 3));
            map[cell + 2] = index;
            objects[index - 1] = new(index, position, definitions.AsSpan(entry + 5, 8).ToArray());
        }

        return new(25, 25, new(metadata[13], metadata[12]), map, metadata, objects);
    }
}
