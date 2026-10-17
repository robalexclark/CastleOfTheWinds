using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class SecondAreaBuilder
{
    // Complete10d8 constructor; caller owns level storage, position, scheduler and publication of the occupied world.
    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(NeImage image, RecoveredOpeningGame current, ItemStore items, ref uint random)
    {
        var area = SecondAreaRecovery.Read(image); var templates = EntityDataRecovery.ReadTemplates(image); var definitions = ItemDataRecovery.ReadBuilderSegment(image);
        byte[] data = current.Player.Data;
        if (ItemStore.Word(data, 0x4eba) != 0 || current.MapObjects.Values.Any(obj => ItemStore.Word(obj, 0) != 0 || ItemStore.Word(obj, 2) != 0))
            throw new NotSupportedException("Release the prior world's owned contents before constructing this area.");
        ItemStore.Put(data, 0x96, 2); ItemStore.Put(data, 0x480, (ushort)area.Height); ItemStore.Put(data, 0x482, (ushort)area.Width);
        area.Map.CopyTo(data, 0xce2); data.AsSpan(0x4960, 512).Clear();
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        byte AddObject(byte[] raw)
        {
            var occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
            byte free = MapObjectAllocation.FindFreeSlot(occupied); if (free == 0) throw new InvalidDataException("No fixed-area object slots remain.");
            objects.Add(free, raw); ushort handle = items.ReserveHandle(); handles.Add(free, handle); ItemStore.Put(data, 0x4960 + free * 2, handle); return free;
        }
        foreach (var obj in area.Objects) AddObject(obj.State.ToArray());
        foreach (var fixedItem in area.Items)
        {
            var obj = new byte[8]; byte index = AddObject(obj); data[0xce2 + (fixedItem.Position.Y * 64 + fixedItem.Position.X) * 3 + 2] = index;
            ushort container = items.CreateContainer(); ItemStore.Put(obj, 2, container);
            ushort item = items.Allocate(PlainItemFactoryRules.Create(fixedItem.Request, definitions, ref random));
            if (!items.Append(container, item, false)) throw new InvalidDataException("Original fixed-item insertion failed.");
        }
        var indices = Enumerable.Range(0, area.Height * 64).Select(i => data[0xce2 + i * 3 + 2]).ToArray();
        var typed = new MapObjectRecord?[256];
        foreach (var pair in objects) typed[pair.Key] = new(ItemStore.Word(pair.Value, 0), ItemStore.Word(pair.Value, 2), pair.Value[4], pair.Value[5], ItemStore.Word(pair.Value, 6));
        byte[] directions = image.Data(image.Segments[18]).AsSpan(0x627, 49).ToArray();
        foreach (var spawn in area.Creatures)
        {
            ushort actor = EntityCreationRules.Create(templates[spawn.Species], spawn.Group, ItemStore.Word(data, 0x3d88 + 72), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8),
                ItemStore.Read32(data, 0x3cfa), definitions, ref random, items.Allocate, items.CreateContainer, (container, item) => items.Append(container, item, false), items.Free);
            byte[] entity = items.Record(actor); entity[10] &= 0xfe; entity[22] = 255;
            var placement = EntityRelocationRules.Commit(null, spawn.Position, area.Width, area.Height, actor, entity[21], ItemStore.Read32(entity, 14), entity[7], entity[6], indices, typed, directions);
            if (!placement.Success) throw new InvalidDataException("Original fixed creature placement failed.");
            byte index = indices[spawn.Position.Y * 64 + spawn.Position.X];
            if (!objects.TryGetValue(index, out var obj))
            {
                obj = new byte[8]; byte allocated = AddObject(obj);
                if (allocated != index) throw new InvalidDataException("Entity placement and allocation slot scans disagree.");
            }
            ItemStore.Put(obj, 0, actor); entity[22] = (byte)spawn.Position.Y; entity[23] = (byte)spawn.Position.X; entity[21] = placement.Direction; ItemStore.Put32(entity, 14, placement.Clock);
            items.RegisterEntity(actor);
        }
        for (int i = 0; i < indices.Length; i++) data[0xce2 + i * 3 + 2] = indices[i];
        ItemStore.Put32(data, 0x4eb2, random);
        return (current with { Width = area.Width, Height = area.Height, MapObjects = objects }, handles);

    }
}
