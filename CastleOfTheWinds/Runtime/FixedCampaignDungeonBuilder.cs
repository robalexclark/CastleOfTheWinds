using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class FixedCampaignDungeonBuilder
{
    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(
        NeImage image, RecoveredOpeningGame current, ItemStore items)
    {
        byte[] data = current.Player.Data; ushort level = ItemStore.Word(data, 0x96);
        var recovered = FixedCampaignDungeonRecovery.Read(image, level);
        if (current.MapObjects.Count != 0 || ItemStore.Word(data, 0x4eba) != 0 || data.AsSpan(0xce2, 0x3000).ContainsAnyExcept((byte)0) ||
            data.AsSpan(0x4960, 512).ContainsAnyExcept((byte)0))
            throw new ArgumentException("Fixed dungeon construction requires an empty map and object table.");
        if (ItemStore.Word(data, 0x482) != recovered.Width || ItemStore.Word(data, 0x480) != recovered.Height)
            throw new InvalidDataException("Fixed dungeon dimensions differ from the original level metadata.");

        recovered.Map.CopyTo(data, 0xce2);
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        foreach (var entry in recovered.Objects)
        {
            var occupied = new bool[256]; foreach (byte occupiedIndex in objects.Keys) occupied[occupiedIndex] = true;
            byte index = MapObjectAllocation.FindFreeSlot(occupied);
            if (index != entry.Index) throw new InvalidDataException("Fixed dungeon object allocation order differs from the native table.");
            objects.Add(index, entry.State.ToArray());
            ushort handle = items.ReserveHandle(); handles.Add(index, handle); ItemStore.Put(data, 0x4960 + index * 2, handle);
        }

        uint random = ItemStore.Read32(data, 0x4eb2);
        if (recovered.CreatureDescriptors.Length != 0)
        {
            var templates = EntityDataRecovery.ReadTemplates(image); byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image);
            var factory = new GeneratedItemFactory(items, image, data);
            byte[] directions = image.Data(image.Segments[18]).AsSpan(0x627, 49).ToArray();
            for (int offset = 0; offset < recovered.CreatureDescriptors.Length; offset += 4)
            {
                byte group = recovered.CreatureDescriptors[offset], species = recovered.CreatureDescriptors[offset + 1];
                var position = new MapPosition(recovered.CreatureDescriptors[offset + 3], recovered.CreatureDescriptors[offset + 2]);
                if (!templates.TryGetValue(species, out var template)) throw new NotSupportedException("Fixed dungeon creature template is not recovered.");
                ushort actor = EntityCreationRules.Create(template, group, ItemStore.Word(data, 0x3d88 + level * 36),
                    ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), ItemStore.Read32(data, 0x3cfa), definitions, ref random,
                    items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
                    factory.Create, (ref uint state) => ThiefInventoryFactory.Create(items, definitions, ref state));
                if (actor == 0) continue;
                if (!EntityPlacementBuilder.PlaceUnpositioned(data, items, objects, handles, actor, position, directions))
                    throw new InvalidDataException("Fixed dungeon creature placement failed at its original coordinate.");
                items.Record(actor)[10] &= 0xfe;
                items.RegisterEntity(actor);
            }
        }
        ItemStore.Put32(data, 0x4eb2, random);
        return (current with { Width = recovered.Width, Height = recovered.Height, MapObjects = objects }, handles);
    }
}
