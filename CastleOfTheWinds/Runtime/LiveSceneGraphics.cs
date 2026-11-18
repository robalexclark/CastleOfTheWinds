using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed class LiveSceneGraphics(NeImage image)
{
    readonly LiveTileGraphics tiles = new(image);

    internal static void RequireNativePaintResources(byte[] data)
    {
        if (ItemStore.Word(data,0x413c)==0 || ItemStore.Word(data,0x413e)==0 || ItemStore.Word(data,0x4140)!=0 || ItemStore.Word(data,0x4142)!=0)
            throw new NotSupportedException("Native1058:1e92 paint requires initialized available compatible-DC resources."); // recovery-guard: e1-run-scroll-paint
    }

    // Normal03aa dirty-tile pass followed by1106's complete registry pass. Rectangle is in client pixels.
    internal void ApplyNormalPaintGameplay(RecoveredOpeningGame world, ItemStore items,
        int left, int top, int right, int bottom, Action<int,int,int,int>? invalidate = null)
    {
        byte[] data = world.Player.Data;
        ItemStore.Put(data, 0x5b4, 0); // Original137e resets normal-paint brush-origin state.
        byte[] graphics = image.Data(image.Segments[20]);
        int descriptor = ItemStore.Word(graphics,0xb1+ItemStore.Word(data,0x96)*2);
        if (descriptor != 0) data.AsSpan(0x4104,32).Clear();
        int viewX = ItemStore.Word(data, 0x3d84), viewY = ItemStore.Word(data, 0x4be8);
        int firstX = left / 32 + viewX, firstY = top / 32 + viewY;
        int lastX = Math.Min(world.Width, (right + 31) / 32 + viewX);
        int lastY = Math.Min(world.Height, (bottom + 31) / 32 + viewY);
        for (int y = firstY; y < lastY; y++)
        for (int x = firstX; x < lastX; x++)
            if ((data[0xce3 + (y * 64 + x) * 3] & 2) != 0)
                tiles.ApplyTilePaintGameplay(world, items, new((short)x, (short)y));
        ushort registry = ItemStore.Word(data, 0x4eba);
        if (registry == 0) return;
        byte[] list = items.Record(registry);
        int count = ItemStore.Word(list, 0);
        if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
        for (int i = 0; i < count; i++)
        {
            byte[] entity = items.Record(ItemStore.Word(list, 4 + i * 2));
            var position = new MapPosition(entity[23], entity[22]);
            if (tiles.IsVisible(data, position, entity))
                tiles.ApplyTilePaintGameplay(world, items, position, (ushort)((data[0xce3+(position.Y*64+position.X)*3] & 2) == 0 ? 1 : 0));
            else
            {
                if ((entity[11] & 1) != 0 && position.X >= viewX && position.X <= ItemStore.Word(data,0x4dde) &&
                    position.Y >= viewY && position.Y <= ItemStore.Word(data,0x3cf6))
                    invalidate?.Invoke((position.X-viewX)*32,(position.Y-viewY)*32,(position.X-viewX+1)*32,(position.Y-viewY+1)*32);
                entity[11] &= 254;
            }
        }
    }

    // shortcut: area2, dungeon3..20 and burned town21 normal frames at zero scroll; extend before other scenes or map views.
    public RecoveredSceneGraphics Read(RecoveredOpeningGame world, ItemStore items, bool applyGameplay = true)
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
        if (!supported)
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
                    draws.AddRange(tiles.Read(world, items, new(x, y), 0, () => SceneBackground(index), applyGameplay));
                else draws.Add(new(1, 0, (short)(x * 32), (short)(y * 32), 32, 32));
            }
        foreach (ushort actor in actors)
        {
            byte[] entity = items.Record(actor); var position = new MapPosition(entity[23], entity[22]);
            if (tiles.IsVisible(data, position, entity))
            {
                ushort flags = (ushort)((data[0xce3 + (position.Y * 64 + position.X) * 3] & 2) == 0 ? 1 : 0);
                int index = position.Y * world.Width + position.X;
                draws.AddRange(tiles.Read(world, items, position, flags, () => SceneBackground(index), applyGameplay));
            }
            else if (applyGameplay) entity[11] &= 254;
        }
        return SceneGraphicsRecovery.Package(image, scene, draws, ["Complete supported-area normal-color terrain/fog, item and creature composition; player drawn separately by the client.", "Original Windows/browser pixels, dirty rectangles and map/monochrome views remain unverified."]);
    }
}
