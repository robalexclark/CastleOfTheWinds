using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record FixedMapObject(MapPosition Position, IReadOnlyList<byte> TileBytes, IReadOnlyList<byte> ObjectBytes);
public sealed record RecoveredOpeningMap(string SourceSha256, int TerrainSegment, int TerrainOffset,
    int ObjectRecordsOffset, int MetadataSegment, int MetadataOffset, short Width, short Height,
    MapPosition Start, IReadOnlyList<byte> BaseTerrain, IReadOnlyList<FixedMapObject> FixedObjects,
    IReadOnlyList<string> Limitations);

public static class OpeningMapRecovery
{
    public static RecoveredOpeningMap Read(NeImage episodeOne)
    {
        if (episodeOne.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Opening-map offsets apply only to the verified episode-one executable.");
        // Constructor 10c0:0000; level-table initialization 1050:0000 and loader 1050:0494.
        byte[] scene = episodeOne.Data(episodeOne.Segments[24]);
        byte[] levels = episodeOne.Data(episodeOne.Segments[10]);
        const int metadata = 0x63, terrain = 0x15a, objects = 0xb1, stride = 64;
        short height = levels[metadata + 10], width = levels[metadata + 11];
        var start = new MapPosition(levels[metadata + 13], levels[metadata + 12]);
        List<byte> tiles = new(width * height);
        for (int y = 0; y < height; y++) tiles.AddRange(scene.AsSpan(terrain + y * stride, width).ToArray());
        List<FixedMapObject> fixedObjects = [];
        for (int i = 0; i < 13; i++)
        {
            int offset = objects + i * 13;
            fixedObjects.Add(new(new(scene[offset + 1], scene[offset]),
                scene.AsSpan(offset + 2, 3).ToArray().ToList(), scene.AsSpan(offset + 5, 8).ToArray().ToList()));
        }
        return new(episodeOne.Sha256, 25, terrain, objects, 11, metadata, width, height, start, tiles, fixedObjects,
            ["Original base terrain and fixed-object records, not a fully initialized level.",
             "Object allocation/indices, visibility, graphics mapping and story-dependent state are not applied."]);
    }
}
