using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class SecondAreaBuilder
{
    // Native10d8 constructor; caller owns level storage, position, scheduler and publication of the occupied world.
    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(NeImage image, RecoveredOpeningGame current, ItemStore items, ref uint random)
    {
        var area = SecondAreaRecovery.Read(image); var templates = EntityDataRecovery.ReadTemplates(image); var definitions = ItemDataRecovery.ReadBuilderSegment(image);
        byte[] data = current.Player.Data; ushort level = ItemStore.Word(data, 0x96);
        short width = checked((short)ItemStore.Word(data, 0x482)), height = checked((short)ItemStore.Word(data, 0x480));
        if (255 - current.MapObjects.Count < area.Objects.Length + area.Items.Length)
            throw new NotSupportedException("Native10d8 fixed descriptor1088:0000 exhaustion leaves its output pointer undefined."); // recovery-guard: e1-level-cache-transition
        // Native10d8 writes terrain alone; inherited flags and object indices survive reconstruction.
        for (int cell = 0; cell < 0xa00; cell++) data[0xce2 + cell * 3] = area.Map[cell * 3];
        var objects = current.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        var handles = objects.Keys.ToDictionary(index => index, index => ItemStore.Word(data, 0x4960 + index * 2));
        byte AddObject(byte[] raw)
        {
            var occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
            byte free = MapObjectAllocation.FindFreeSlot(occupied); if (free == 0) throw new InvalidDataException("No fixed-area object slots remain.");
            objects.Add(free, raw);
            ushort handle = ItemStore.Word(data, 0x4960);
            if (handle == 0) handle = items.ReserveHandle(); else ItemStore.Put(data, 0x4960, 0);
            handles.Add(free, handle); ItemStore.Put(data, 0x4960 + free * 2, handle); return free;
        }
        foreach (var obj in area.Objects)
        {
            int cell = (obj.Position.Y * 64 + obj.Position.X) * 3;
            area.Map.AsSpan(cell, 2).CopyTo(data.AsSpan(0xce2 + cell));
            data[0xce4 + cell] = AddObject(obj.State.ToArray());
        }
        foreach (var fixedItem in area.Items)
        {
            var obj = new byte[8]; byte index = AddObject(obj); data[0xce2 + (fixedItem.Position.Y * 64 + fixedItem.Position.X) * 3 + 2] = index;
            ushort container = items.CreateContainer(); ItemStore.Put(obj, 2, container);
            ushort item = items.Allocate(PlainItemFactoryRules.Create(fixedItem.Request, definitions, ref random));
            if (!items.Append(container, item, false))
            {
                items.FreeInventory(item); items.FreeInventory(container); ItemStore.Put(obj, 2, 0);
                ItemStore.Put32(data, 0x4eb2, random);
                return (current with { Width = width, Height = height, MapObjects = objects }, handles);
            }
        }
        byte[] directions = image.Data(image.Segments[18]).AsSpan(0x627, 49).ToArray();
        foreach (var spawn in area.Creatures)
        {
            ushort actor = EntityCreationRules.Create(templates[spawn.Species], spawn.Group, ItemStore.Word(data, 0x3d88 + level * 36), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8),
                ItemStore.Read32(data, 0x3cfa), definitions, ref random, items.Allocate, items.CreateContainer, (container, item) => items.Append(container, item, false), items.Free);
            if (actor == 0) continue;
            items.Record(actor)[10] &= 0xfe;
            _ = EntityPlacementBuilder.PlaceUnpositioned(data, items, objects, handles, actor, spawn.Position, directions, allowNativeCollision: true);
            items.RegisterEntity(actor);
        }
        ItemStore.Put32(data, 0x4eb2, random);
        return (current with { Width = width, Height = height, MapObjects = objects }, handles);

    }
}
