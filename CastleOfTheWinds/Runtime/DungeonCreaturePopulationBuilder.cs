using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonCreaturePopulationBuilder
{
    // Episode I 1050:1dbc and1098:133a/12a6, using recovered random-item and coin-loot creation paths.
    // shortcut: loot variants other than0/1/6..10 reject; recover before widening population.
    public static void Populate(NeImage image, byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> objectHandles, ref uint random, ushort? spawnAttempts = null, Action<string>? message = null,
        Action<MapPosition>? invalidateTile = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort level = ItemStore.Word(data, 0x96);
        if (level > 21) throw new InvalidDataException("Population level is outside the original species table.");
        short width = (short)ItemStore.Word(data, 0x482), height = (short)ItemStore.Word(data, 0x480);
        if (width is < 1 or > 64 || height is < 1 or > 64) throw new ArgumentException("Invalid dungeon map dimensions.");
        ushort depth = ItemStore.Word(data, 0x3d88 + level * 36);
        var templates = EntityDataRecovery.ReadTemplates(image); byte[] definitions = EntityDataRecovery.ReadSelectionSegment(image), itemDefinitions = ItemDataRecovery.ReadBuilderSegment(image), graphics = image.Data(image.Segments[20]);
        var itemFactory = new GeneratedItemFactory(items, image, data, message);
        byte[] directions = image.Data(image.Segments[18]).AsSpan(0x627, 49).ToArray();
        var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
        bool Visible(MapPosition point) => VisibilityRules.HasLineOfSight(point, player,
            position => (graphics[0x10e + data[0xce2 + (position.Y * 64 + position.X) * 3] * 4] & 64) == 0);
        MapObjectRecord Resolve(byte index) { var obj = objects[index]; return new(ItemStore.Word(obj, 0), ItemStore.Word(obj, 2), obj[4], obj[5], ItemStore.Word(obj, 6)); }
        ushort attempts = spawnAttempts ?? DungeonCreaturePopulationRules.Attempts(depth, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa0), ref random);
        try
        {
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                MapPosition? point;
                do { point = FloorPlacementRules.Find(data.AsSpan(0xce2, height * 192), width, height, player, 1, Resolve, ref random); }
                while (point is not null && Visible(point.Value));
                if (point is null) continue;
                var choice = EntitySpeciesSelectionRules.Select(depth, definitions, ref random);
                if (!templates.TryGetValue((byte)choice.Species, out var template))
                    throw new NotSupportedException("Native1098:0000 selected creature template pointer and segment-boundary alias are not recovered."); // recovery-guard: e1-effect-124
                ushort actor = EntityCreationRules.Create(template, choice.Group, depth, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), ItemStore.Read32(data, 0x3cfa),
                    itemDefinitions, ref random, items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free, itemFactory.Create,
                    (ref uint state) => ThiefInventoryFactory.Create(items, itemDefinitions, ref state));
                if (actor == 0) continue;
                var entity = items.Record(actor);
                bool hostile = entity[0] == 5;
                if (!hostile) { var roll = OriginalRandomRules.Next(random, 2); random = roll.State; hostile = roll.Value != 0; }
                entity[10] = (byte)((entity[10] & ~1) | (hostile ? 1 : 0));
                EntityPlacementBuilder.PlaceUnpositioned(data, items, objects, objectHandles, actor, point.Value, directions);
                items.RegisterEntity(actor);
                invalidateTile?.Invoke(point.Value); // Native1098:12a6 invalidates after registration, even outside sight.
            }
        }
        finally { ItemStore.Put32(data, 0x4eb2, random); }
    }
}
