using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed class LiveSceneGraphics(NeImage image)
{
    readonly LiveTileGraphics tiles = new(image);

    // shortcut: area2, dungeon3..20 and burned town21 normal frames at zero scroll; extend before other scenes or map views.
    public RecoveredSceneGraphics Read(RecoveredOpeningGame world, ItemStore items)
    {
        byte[] data = world.Player.Data; ushort level = ItemStore.Word(data, 0x96);
        bool supportedDungeon = level is >= 3 and <= 6 && ItemStore.Word(data, 0x3d86 + level * 36) == 2 ||
            level is >= 7 and <= 9 && ItemStore.Word(data, 0x3d86 + level * 36) == level - 3 ||
            level is >= 10 and <= 20 && ItemStore.Word(data, 0x3d86 + level * 36) == 2 ||
            level == 21 && ItemStore.Word(data, 0x3d86 + level * 36) == 7;
        bool supportedFixed = level is 0 or 1 && world.Width is > 0 and <= 64 && world.Height is > 0 and <= 64;
        bool supported = supportedFixed || level == 2 && world.Width == 48 && world.Height == 40 || supportedDungeon &&
            world.Width == data[0x3d91 + level * 36] && world.Height == data[0x3d90 + level * 36];
        // The API exposes a semantic full-world scene; native viewport scrolling does not change its map data.
        if (!supported || ItemStore.Word(data, 0x5b4) != 0)
            throw new NotSupportedException("This scene needs additional terrain, view or color composition.");
        var cells = new SceneCell[world.Width * world.Height]; var sceneObjects = new Dictionary<byte, SceneObject>();
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                int offset = 0xce2 + (y * 64 + x) * 3;
                var cell = cells[y * world.Width + x] = new(data[offset], data[offset + 1], data[offset + 2]);
                if (cell.ObjectIndex != 0) sceneObjects.Add(cell.ObjectIndex, new(cell.ObjectIndex, new((short)x, (short)y), world.MapObjects[cell.ObjectIndex].ToArray()));
            }
        var actors = new List<ushort>(); ushort listHandle = ItemStore.Word(data, 0x4eba);
        if (listHandle != 0)
        {
            byte[] list = items.Record(listHandle); ushort count = ItemStore.Word(list, 0);
            if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
            for (int i = 0; i < count; i++)
            {
                ushort actor = ItemStore.Word(list, 4 + i * 2); byte[] entity = items.Record(actor);
                _ = EntityDataRecovery.ReadDisplayRange(image, entity[1]); actors.Add(actor);
            }
        }
        var scene = new RecoveredOpeningScene(world.Width, world.Height, new(data[0x4d1d], data[0x4d1c]), cells, sceneObjects.Values.ToArray(), []);
        List<SceneDraw> draws = []; HashSet<byte> drawnBuildings = [];
        IReadOnlyList<SceneDraw> SceneBackground(int index)
        {
            var cell = cells[index]; byte trapType = cell.ObjectIndex == 0 ? (byte)0 : (byte)(world.MapObjects[cell.ObjectIndex][4] & 127);
            return SceneGraphicsRecovery.ReadSceneTerrainTile(image, scene, index % world.Width, index / world.Width, level, trapType, drawnBuildings);
        }
        for (short y = 0; y < world.Height; y++)
            for (short x = 0; x < world.Width; x++)
            {
                int index = y * world.Width + x; var cell = cells[index];
                if ((cell.Flags & 2) != 0)
                    draws.AddRange(tiles.Read(world, items, new(x, y), 0, () => SceneBackground(index)));
                else draws.Add(new(1, 0, (short)(x * 32), (short)(y * 32), 32, 32));
            }
        foreach (ushort actor in actors)
        {
            byte[] entity = items.Record(actor); var position = new MapPosition(entity[23], entity[22]);
            if (tiles.IsVisible(data, position, entity))
            {
                ushort flags = (ushort)((data[0xce3 + (position.Y * 64 + position.X) * 3] & 2) == 0 ? 1 : 0);
                int index = position.Y * world.Width + position.X;
                draws.AddRange(tiles.Read(world, items, position, flags, () => SceneBackground(index)));
            }
            else entity[11] &= 254;
        }
        return SceneGraphicsRecovery.Package(image, scene, draws, ["Complete supported-area normal-color terrain/fog, item and creature composition; player drawn separately by the client.", "Original Windows/browser pixels, dirty rectangles and map/monochrome views remain unverified."]);
    }
}
