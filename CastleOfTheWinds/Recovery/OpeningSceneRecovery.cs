using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public readonly record struct SceneCell(byte Terrain, byte Flags, byte ObjectIndex);
public sealed record SceneObject(byte Index, MapPosition Position, IReadOnlyList<byte> State);
public sealed record RecoveredOpeningScene(short Width, short Height, MapPosition Start,
    IReadOnlyList<SceneCell> Cells, IReadOnlyList<SceneObject> Objects, IReadOnlyList<string> Limitations);

public static class OpeningSceneRecovery
{
    public static RecoveredOpeningScene Read(NeImage image)
    {
        var map = OpeningMapRecovery.Read(image);
        SceneCell[] cells = map.BaseTerrain.Select(terrain => new SceneCell(terrain, 6, 0)).ToArray();
        bool[] occupied = new bool[256];
        List<SceneObject> objects = [];
        foreach (var record in map.FixedObjects)
        {
            byte index = MapObjectAllocation.FindFreeSlot(occupied);
            if (index == 0) throw new InvalidDataException("No free object slots for the opening scene.");
            occupied[index] = true;
            cells[record.Position.Y * map.Width + record.Position.X] = new(record.TileBytes[0], record.TileBytes[1], index);
            objects.Add(new(index, record.Position, record.ObjectBytes));
        }
        return new(map.Width, map.Height, map.Start, cells, objects,
            ["Original base terrain with fixed-object overlays and logical object slots applied.",
             "Win16 heap failure/reuse, story processing, visibility and a complete game loop are not implemented."]);
    }
}
