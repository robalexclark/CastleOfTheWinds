using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed class LiveTileGraphics(NeImage image)
{
    readonly byte[] definitions = Enumerable.Range(0, 256).Select(i => image.Data(image.Segments[20])[0x10e + i * 4]).ToArray();
    readonly byte[] creatures = image.Data(image.Segments[18]), itemIcons = image.Data(image.Segments[13]);

    readonly Dictionary<(byte Terrain, byte Flags, ushort Level, byte TrapType), IReadOnlyList<SceneDraw>> backgrounds = new();
    internal IReadOnlyList<SceneDraw> Background(SceneCell cell, ushort level, byte trapType = 0)
    {
        var key = (cell.Terrain, cell.Flags, level, trapType);
        if (!backgrounds.TryGetValue(key, out var draws)) backgrounds.Add(key, draws = SceneGraphicsRecovery.ReadTerrainTile(image, cell, level, trapType));
        return draws;
    }
    internal bool IsVisible(byte[] data, MapPosition position, byte[] entity) => EntityGraphicsRules.IsVisible(data, position, EntityDataRecovery.ReadDisplayRange(image, entity[1]), definitions);

    bool HasIcon(ushort icon) => image.Resources.Any(resource => resource.Type == "group-icon" && resource.Name == icon.ToString(System.Globalization.CultureInfo.InvariantCulture));

    // shortcut: tile-only calls refuse anchors; full scenes supply the map context for building draws.
    public IReadOnlyList<SceneDraw> Read(RecoveredOpeningGame world, ItemStore items, MapPosition position, ushort flags = 0,
        Func<IReadOnlyList<SceneDraw>>? sceneBackground = null)
    {
        if (position.X < 0 || position.X >= world.Width || position.Y < 0 || position.Y >= world.Height || (flags & ~7) != 0)
            throw new ArgumentOutOfRangeException(nameof(position));
        byte[] data = world.Player.Data;
        int offset = 0xce2 + (position.Y * 64 + position.X) * 3; byte index = data[offset + 2];
        byte[]? obj = index == 0 ? null : world.MapObjects[index];
        ushort actor = obj is null ? (ushort)0 : ItemStore.Word(obj, 0), floor = obj is null ? (ushort)0 : ItemStore.Word(obj, 2);
        byte[]? entity = actor == 0 ? null : items.Record(actor);
        bool mapMode = (flags & 4) != 0;
        if (ItemStore.Word(data, 0x5b4) != 0 || mapMode && ItemStore.Word(data, 0x5b2) != 0)
            throw new NotSupportedException("Monochrome and symbolic-map rendering require additional composition.");
        bool visible = entity is not null && EntityGraphicsRules.IsVisible(data, position, EntityDataRecovery.ReadDisplayRange(image, entity[1]), definitions, mapMode);
        ushort traits = entity is null ? (ushort)0 : ItemStore.Word(creatures, 0xc9 + entity[1] * 18);
        bool mirror = visible && (flags & 6) == 0 && EntityGraphicsRules.IsMirrored(entity!, traits, data[0x4d1d]);
        short x = (short)(position.X * 32), y = (short)(position.Y * 32);
        List<SceneDraw> result = [];
        if (mirror && (flags & 1) != 0) result.Add(new(1, 0, x, y, 32, 32));
        else
        {
            if (sceneBackground is null)
                result.AddRange(Background(new(data[offset], data[offset + 1], 0), ItemStore.Word(data, 0x96), obj is null ? (byte)0 : (byte)(obj[4] & 127)).Select(draw => draw with { X = (short)(draw.X + x), Y = (short)(draw.Y + y) }));
            else result.AddRange(sceneBackground());
            if (floor != 0 && (flags & 1) == 0)
            {
                byte[] container = items.Record(floor); ushort count = ItemStore.Word(container, 36);
                ushort icon = count == 0 ? result.LastOrDefault(draw => draw.Kind == 2).ResourceId :
                    ItemGraphicsRules.ReadIcon(count == 1 ? items.Record(ItemStore.Word(container, 43)) : [], data, itemIcons);
                if (icon != 0 && HasIcon(icon)) result.Add(new(2, icon, x, y, 32, 32));
            }
        }
        if (visible && (flags & 2) == 0)
        {
            ushort icon = EntityDataRecovery.ReadIcon(image, entity![1]);
            if (icon != 0 && HasIcon(icon))
                result.Add(new(2, icon, x, y, 32, 32, mirror));
            if (!mapMode) entity[11] |= 1;
        }
        return result;
    }
}
