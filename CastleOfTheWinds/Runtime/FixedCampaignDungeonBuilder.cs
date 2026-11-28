using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class FixedCampaignDungeonBuilder
{
    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(
        NeImage image, RecoveredOpeningGame current, ItemStore items, Action<string>? message = null)
    {
        byte[] data = current.Player.Data; ushort level = ItemStore.Word(data, 0x96);
        var recovered = FixedCampaignDungeonRecovery.Read(image, level, data);
        if (ItemStore.Word(data, 0x482) != recovered.Width || ItemStore.Word(data, 0x480) != recovered.Height)
            throw new InvalidDataException("Fixed dungeon dimensions differ from the original level metadata.");
        if (255 - current.MapObjects.Count < recovered.Objects.Length)
            throw new NotSupportedException("Native fixed constructor1088:0000 exhaustion leaves its descriptor destination undefined."); // recovery-guard: e1-level-cache-transition

        // Native0694 overlays a zero-clock restored world without clearing its object indices or heap.
        for (int cell = 0; cell < recovered.WrittenCells; cell++)
            recovered.Map.AsSpan(cell * 3, 2).CopyTo(data.AsSpan(0xce2 + cell * 3));
        var objects = current.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        var handles = objects.Keys.ToDictionary(index => index, index => ItemStore.Word(data, 0x4960 + index * 2));
        foreach (var entry in recovered.Objects)
        {
            var occupied = new bool[256]; foreach (byte occupiedIndex in objects.Keys) occupied[occupiedIndex] = true;
            byte index = MapObjectAllocation.FindFreeSlot(occupied);
            objects.Add(index, entry.State.ToArray());
            ushort handle = ItemStore.Word(data, 0x4960);
            if (handle == 0) handle = items.ReserveHandle(); else ItemStore.Put(data, 0x4960, 0);
            handles.Add(index, handle); ItemStore.Put(data, 0x4960 + index * 2, handle);
            data[0xce4 + (entry.Position.Y * 64 + entry.Position.X) * 3] = index;
        }

        if (ItemStore.Word(data, 0x3d86 + level * 36) is 0 or 4 or 7)
            MapMappingRules.Reveal(data.AsSpan(0xce2, 0x3000), recovered.Width, recovered.Height,
                new(0, 0), image.Data(image.Segments[20]), true);

        uint random = ItemStore.Read32(data, 0x4eb2);
        if (recovered.CreatureDescriptors.Length != 0)
        {
            var templates = EntityDataRecovery.ReadTemplates(image); byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image);
            var factory = new GeneratedItemFactory(items, image, data, message);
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
                _ = EntityPlacementBuilder.PlaceUnpositioned(data, items, objects, handles, actor, position, directions, allowNativeCollision: true);
                items.Record(actor)[10] &= 0xfe;
                items.RegisterEntity(actor);
            }
        }
        ItemStore.Put32(data, 0x4eb2, random);
        return (current with { Width = recovered.Width, Height = recovered.Height, MapObjects = objects }, handles);
    }
}
