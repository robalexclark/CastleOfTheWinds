using System.Buffers.Binary;

namespace CastleOfTheWinds.Recovery;

public readonly record struct SceneDraw(byte Kind, ushort ResourceId, short X, short Y, short Width, short Height,
    bool Mirrored = false, short PatternOriginX = 0, short PatternOriginY = 0);
public sealed record SceneAsset(byte Kind, ushort ResourceId, int ResourceIndex);
public sealed record SceneBrush(ushort Id, string? Color, ushort? BitmapResourceId);
public sealed record RecoveredSceneGraphics(RecoveredOpeningScene Scene, IReadOnlyList<SceneDraw> Operations,
    IReadOnlyList<SceneAsset> Assets, IReadOnlyList<SceneBrush> Brushes, IReadOnlyList<string> Limitations)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<int, string>? MapSymbols { get; init; }
}

public static class SceneGraphicsRecovery
{
    public static RecoveredSceneGraphics Read(NeImage image) => Read(image, OpeningSceneRecovery.Read(image), 0);
    public static RecoveredSceneGraphics ReadFirstArea(NeImage image)
    {
        var area = FirstAreaRecovery.Read(image);
        var cells = Enumerable.Range(0, area.Width * area.Height).Select(i =>
        {
            int offset = (i / area.Width * 64 + i % area.Width) * 3;
            return new SceneCell(area.Map[offset], area.Map[offset + 1], area.Map[offset + 2]);
        }).ToArray();
        return Read(image, new(area.Width, area.Height, area.Start, cells, area.Objects, []), 1);
    }
    internal static RecoveredSceneGraphics ReadFixedWorld(NeImage image, RecoveredOpeningGame world)
    {
        byte[] data = world.Player.Data; ushort level = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x96));
        if (level > 1) throw new ArgumentOutOfRangeException(nameof(world));
        var cells = Enumerable.Range(0, world.Width * world.Height).Select(index =>
        {
            int offset = 0xce2 + (index / world.Width * 64 + index % world.Width) * 3;
            return new SceneCell(data[offset], data[offset + 1], data[offset + 2]);
        }).ToArray();
        var objects = cells.Select((cell, index) => (cell, index)).Where(pair => pair.cell.ObjectIndex != 0)
            .Select(pair => new SceneObject(pair.cell.ObjectIndex, new((short)(pair.index % world.Width), (short)(pair.index / world.Width)), world.MapObjects[pair.cell.ObjectIndex].ToArray())).ToArray();
        var scene = new RecoveredOpeningScene(world.Width, world.Height, new(data[0x4d1d], data[0x4d1c]), cells, objects, []);
        return Read(image, scene, level) with { Limitations = ["Current fixed-area terrain and original building/asset composition at zero scroll; actor/floor overlays remain guarded.", "Original Windows/browser pixels and full dirty-rectangle behavior remain unverified."] };
    }
    internal static RecoveredSceneGraphics ReadSecondAreaTerrain(NeImage image)
    {
        var area = SecondAreaRecovery.Read(image);
        var cells = Enumerable.Range(0, area.Width * area.Height).Select(i =>
        {
            int offset = (i / area.Width * 64 + i % area.Width) * 3;
            return new SceneCell(area.Map[offset], area.Map[offset + 1], 0);
        }).ToArray();
        return Read(image, new(area.Width, area.Height, area.Start, cells, [], []), 2);
    }
    internal static IReadOnlyList<SceneDraw> ReadTerrainTile(NeImage image, SceneCell cell, ushort level, byte trapType = 0)
    {
        if (cell.Terrain is >= 103 and <= 118) throw new NotSupportedException("Building anchors require complete scene composition.");
        return ReadTerrainTile(image, cell, level, trapType, null, 0, 0, []);
    }
    internal static IReadOnlyList<SceneDraw> ReadSceneTerrainTile(NeImage image, RecoveredOpeningScene scene,
        int x, int y, ushort level, byte trapType, HashSet<byte> drawnBuildings) =>
        ReadTerrainTile(image, scene.Cells[y * scene.Width + x], level, trapType, scene, x, y, drawnBuildings);
    static RecoveredSceneGraphics Read(NeImage image, RecoveredOpeningScene scene, int level, byte trapType = 0)
    {
        List<SceneDraw> draws = [];
        HashSet<byte> drawnBuildings = [];
        for (int y = 0; y < scene.Height; y++)
            for (int x = 0; x < scene.Width; x++)
            {
                var cell = scene.Cells[y * scene.Width + x];
                draws.AddRange(ReadTerrainTile(image, cell, (ushort)level, (byte)trapType, scene, x, y, drawnBuildings));
            }
        foreach (var obj in scene.Objects)
            if (obj.State.Take(4).Any(value => value != 0)) throw new InvalidDataException("Actor/item overlays require additional rendering logic.");
        return Package(image, scene, draws, ["Original normal-color tile drawing decisions at zero scroll; graphics resources remain unmodified.", "Static terrain preview; live actors, visibility and Windows GDI pixels are not established."]);
    }
    static IReadOnlyList<SceneDraw> ReadTerrainTile(NeImage image, SceneCell cell, ushort level, byte trapType,
        RecoveredOpeningScene? scene, int x, int y, HashSet<byte> drawnBuildings)
    {
        byte[] code = image.Data(image.Segments[20]), data = image.Data(image.Segments[31]);
        int definition = 0x10d + cell.Terrain * 4;
        List<SceneDraw> draws = [];
        int brush = code[definition] & 0x7f;
        if (brush != 0)
        {
            if (brush is < 1 or > 19) throw new InvalidDataException("Opening-scene brush mapping is incomplete.");
            draws.Add(new(1, (ushort)brush, checked((short)(x * 32)), checked((short)(y * 32)), 32, 32));
        }
        byte category = code[definition + 2];
        if (category != 0)
        {
            if (category is 33 or 35 or 37 or 39 or 48 or 50 or 52 or 54)
                draws.AddRange(ReadStatefulSymbol(code[0x10f + cell.Terrain * 4], x * 32, y * 32));
            else
            {
                byte icon = category == 11 ? (cell.Flags & 16) != 0 ? (byte)0 : data[0x5f2 + trapType] : data[0x5b6 + category];
                if (icon != 0) draws.Add(new(2, icon, checked((short)(x * 32)), checked((short)(y * 32)), 32, 32));
            }
        }
        int appearance = code[definition + 1] & 0x3f;
        if (appearance == 0) return draws;
        if (cell.Terrain is >= 103 and <= 118)
        {
            if (scene is null) throw new NotSupportedException("Building anchors require complete scene composition.");
            if (!drawnBuildings.Add(cell.Terrain)) return draws;
            int descriptor = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xb1 + level * 2)) + (cell.Terrain - 103) * 3;
            int variant = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(descriptor));
            if (variant == 0) return draws;
            if (code[descriptor + 2] != 0) throw new InvalidDataException("Opening-scene bitmap transformation is unsupported.");
            int top = y, left = x;
            while (top > 0 && scene.Cells[(top - 1) * scene.Width + x].Terrain == cell.Terrain) top--;
            while (left > 0 && scene.Cells[top * scene.Width + left - 1].Terrain == cell.Terrain) left--;
            DrawBitmap((ushort)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x60a + (variant - 48) * 2)), left, top);
        }
        else
        {
            if (appearance > 36) throw new InvalidDataException("Opening-scene appearance mapping is incomplete.");
            DrawBitmap((ushort)(18 + appearance), x, y);
        }
        return draws;

        void DrawBitmap(ushort bitmap, int tileX, int tileY)
        {
            byte[] dib = image.Data(image.Resources[ResourceIndex(image, "bitmap", bitmap)]);
            int width = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(4)), height = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(8));
            draws.Add(new(3, bitmap, checked((short)(tileX * 32)), checked((short)(tileY * 32)), checked((short)width), checked((short)height)));
        }
    }
    internal static IReadOnlyList<SceneDraw> ReadStatefulSymbol(byte symbol, int x, int y)
    {
        ReadOnlySpan<SceneDraw> source = symbol switch
        {
            (byte)'0' or (byte)'4' => [new(1, 5, 0, 0, 32, 12), new(1, 25, 0, 12, 32, 8, false, 0, 4), new(1, 5, 0, 20, 32, 12)],
            (byte)'2' or (byte)'6' => [new(1, 5, 0, 0, 12, 32), new(1, 24, 12, 0, 8, 32, false, 4, 0), new(1, 5, 20, 0, 12, 32)],
            (byte)'!' => [new(1, 20, 0, 2, 32, 8, false, 0, 2), new(1, 1, 0, 10, 32, 16),
                new(4, 0x8007, 0, 26, 32, 0), new(1, 2, 0, 27, 32, 4), new(4, 0x8007, 0, 31, 32, 0)],
            (byte)'\'' => [new(1, 23, 2, 0, 8, 32, false, 2, 0), new(1, 1, 10, 0, 16, 32),
                new(4, 0x8007, 26, 0, 0, 32), new(1, 2, 27, 0, 4, 32), new(4, 0x8007, 31, 0, 0, 32)],
            (byte)'#' => [new(4, 0x8007, 0, 0, 0, 32), new(1, 2, 1, 0, 4, 32), new(4, 0x8007, 5, 0, 0, 32),
                new(1, 1, 6, 0, 16, 32), new(1, 21, 22, 0, 8, 32, false, 6, 0)],
            (byte)'%' => [new(4, 0x8007, 0, 0, 32, 0), new(1, 2, 0, 1, 32, 4), new(4, 0x8007, 0, 5, 32, 0),
                new(1, 1, 0, 6, 32, 16), new(1, 22, 0, 22, 32, 8, false, 0, 6)],
            _ => throw new NotSupportedException($"Native terrain symbol {symbol} is not recovered.")
        };
        return source.ToArray().Select(draw => draw with
        {
            X = checked((short)(draw.X + x)), Y = checked((short)(draw.Y + y))
        }).ToArray();
    }
    internal static RecoveredSceneGraphics Package(NeImage image, RecoveredOpeningScene scene, IReadOnlyList<SceneDraw> draws, IReadOnlyList<string> limitations)
    {
        // Native1008:04ca initializes the indexed brush table, including the lit-terrain variants.
        List<SceneBrush> brushes = [new(0, "#ffffff", null), new(1, "#c0c0c0", null), new(2, null, 2), new(3, null, 4),
            new(4, "#808000", null), new(5, "#008000", null), new(6, null, 180), new(7, null, 181), new(8, null, 182),
            new(9, "#808080", null), new(10, "#008000", null), new(11, "#c0c0c0", null), new(12, null, 2), new(13, null, 4),
            new(14, "#c0c0c0", null), new(15, "#808000", null), new(16, "#ffffff", null), new(17, "#ffffff", null), new(18, null, 2), new(19, null, 4),
            new(20, null, 120), new(21, null, 121), new(22, null, 122), new(23, null, 123), new(24, null, 124), new(25, null, 125)];
        brushes = brushes.Where(brush => brush.BitmapResourceId is null || brush.Id == 6 ||
            draws.Any(draw => draw.Kind == 1 && draw.ResourceId == brush.Id)).ToList();
        List<SceneAsset> assets = brushes.Where(brush => brush.BitmapResourceId is not null)
            .Select(brush => new SceneAsset(1, brush.Id, ResourceIndex(image, "bitmap", brush.BitmapResourceId!.Value))).ToList();
        foreach (var key in draws.Where(draw => draw.Kind is 2 or 3).Select(draw => (draw.Kind, draw.ResourceId)).Distinct())
            assets.Add(new(key.Kind, key.ResourceId, key.Kind == 2 ? Images.GroupIconIndex(image, key.ResourceId) : ResourceIndex(image, "bitmap", key.ResourceId)));
        return new(scene, draws, assets, brushes, limitations);
    }
    static int ResourceIndex(NeImage image, string type, int id)
    {
        int index = image.Resources.FindIndex(resource => resource.Type == type && resource.Name == id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (index < 0) throw new InvalidDataException($"Missing original {type} resource {id}.");
        return index;
    }

}
