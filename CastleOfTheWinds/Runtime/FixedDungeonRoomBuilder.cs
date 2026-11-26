using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class FixedDungeonRoomBuilder
{
    // Native1050:224c descriptors are recovered for levels6,10,13,15,17 and20.
    public static void Populate(NeImage image, byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> handles, byte[] descriptor, (MapPosition Origin, short Width, short Height) room,
        Func<(byte Index, byte[] Record)> allocate, ref uint random, Action<string>? message = null)
    {
        ushort level = ItemStore.Word(data, 0x96);
        if (level is not (6 or 10 or 13 or 15 or 17 or 20) || descriptor.Length != 27) throw new NotSupportedException("This fixed-room descriptor is not recovered."); // recovery-guard: e1-level-cache-transition
        uint state = random;
        ushort depth = ItemStore.Word(data, 0x3d88 + level * 36);
        var factory = new GeneratedItemFactory(items, image, data, message);
        ushort firstFloorItem = 0;
        if (descriptor[2] != 0 && descriptor[4] != 255)
            firstFloorItem = AddItem(ItemStore.Word(descriptor, 10), descriptor[2], descriptor[3], descriptor[4], descriptor[5]);
        if (descriptor[6] != 0)
            AddItem(ItemStore.Word(descriptor, 12), descriptor[6], descriptor[7], descriptor[8], descriptor[9]);

        var templates = EntityDataRecovery.ReadTemplates(image); byte[] definitions = EntityDataRecovery.ReadSelectionSegment(image);
        byte[] itemDefinitions = ItemDataRecovery.ReadBuilderSegment(image), directions = image.Data(image.Segments[18]).AsSpan(0x627, 49).ToArray();
        foreach (var spawn in new[]
        {
            (descriptor[14], descriptor[15], descriptor[16], descriptor[17], descriptor[18], descriptor[2] != 0 && descriptor[4] == 255),
            (descriptor[19], descriptor[20], descriptor[21], descriptor[22], descriptor[23], false)
        })
        {
            byte count = spawn.Item1;
            if (count == 0) continue;
            ushort attempts = count == 1 ? (ushort)1 : unchecked((ushort)(count + ItemStore.Word(data, 0x4c60) - 1));
            for (int i = 0; i < attempts; i++)
            {
                MapPosition? point = count == 1 ? new MapPosition((short)(room.Origin.X + spawn.Item5), (short)(room.Origin.Y + spawn.Item4)) :
                    FindRoomFloor(data, image.Data(image.Segments[20]), objects, room, 1, ref state);
                if (point is not MapPosition position) continue;
                if (!templates.TryGetValue(spawn.Item3, out var template)) throw new NotSupportedException("Fixed-room creature template is not recovered."); // recovery-guard: e1-level-cache-transition
                ushort actor = EntityCreationRules.Create(template, spawn.Item2, depth, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8),
                    ItemStore.Read32(data, 0x3cfa), itemDefinitions, ref state, items.Allocate, items.CreateContainer,
                    (container, child) => items.Append(container, child, false), items.Free, factory.Create,
                    (ref uint randomState) => ThiefInventoryFactory.Create(items, itemDefinitions, ref randomState));
                if (actor == 0) continue;
                EntityPlacementBuilder.PlaceUnpositioned(data, items, objects, handles, actor, position, directions);
                items.RegisterEntity(actor); byte[] entity = items.Record(actor); entity[10] &= 0xfe; entity[27] |= 2;
                if (spawn.Item6 && count == 1)
                {
                    ushort carried = factory.Create(new(ItemStore.Word(descriptor, 10), descriptor[3], descriptor[2], depth), ref state);
                    if (carried != 0)
                    {
                        ushort inventory = ItemStore.Word(entity, 8);
                        if (inventory == 0) { inventory = items.CreateContainer(); ItemStore.Put(entity, 8, inventory); }
                        if (inventory == 0 || !items.Append(inventory, carried, false)) items.FreeInventory(carried);
                    }
                }
            }
        }
        random = state;
        // Native1050:1ef8 marks the first fixed-room floor item on level17.
        if (level == 17 && firstFloorItem != 0) items.Record(firstFloorItem)[8] |= 8;

        ushort AddItem(ushort mode, byte kind, byte subtype, byte yOffset, byte xOffset)
        {
            var point = new MapPosition((short)(room.Origin.X + xOffset), (short)(room.Origin.Y + yOffset));
            int cell = 0xce2 + (point.Y * 64 + point.X) * 3;
            byte index = data[cell + 2]; byte[] mapObject;
            if (index == 0)
            {
                var created = allocate(); index = created.Index; mapObject = created.Record; data[cell + 2] = index;
            }
            else mapObject = objects[index];
            // Native1050:236c/23de replaces the pointer without freeing an earlier container.
            ushort container = items.CreateContainer(); ItemStore.Put(mapObject, 2, container);
            ushort item = factory.Create(new(mode, subtype, kind, depth), ref state);
            if (item != 0 && !items.Append(container, item, false))
            {
                items.FreeInventory(item); items.FreeInventory(container); ItemStore.Put(mapObject, 2, 0);
                return 0;
            }
            return item;
        }
    }

    static MapPosition? FindRoomFloor(byte[] data, byte[] graphics, IDictionary<byte, byte[]> objects,
        (MapPosition Origin, short Width, short Height) room, ushort mode, ref uint random)
    {
        int left = room.Origin.X, top = room.Origin.Y, right = left + room.Width, bottom = top + room.Height;
        int rows = bottom - top;
        if (rows < 1) return null;
        var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
        while (true)
        {
            var row = OriginalRandomRules.Next(random, (ushort)rows); random = row.State;
            ushort rowOffset = row.Value;
            int y = top + rowOffset;
            for (int scannedRows = 0; scannedRows < rows; scannedRows++)
            {
                var columns = new List<byte>();
                for (int x = left; x < right; x++)
                {
                    int cell = 0xce2 + (y * 64 + x) * 3; byte tile = data[cell], definition = graphics[0x10e + tile * 4];
                    byte appearance = (byte)(definition & 0x3f);
                    if (appearance == 0x30) appearance = data[0x4037 + tile];
                    bool canEnter = appearance != 0 && tile is >= 0x67 and <= 0x76 && data[cell + 1] != 0 || (definition & 0x80) != 0;
                    if (canEnter) columns.Add((byte)x);
                }
                if (columns.Count != 0)
                {
                    var selection = OriginalRandomRules.Next(random, (ushort)columns.Count); random = selection.State;
                    int x = columns[selection.Value]; var point = new MapPosition((short)x, (short)y);
                    int cell = 0xce2 + (y * 64 + x) * 3; byte index = data[cell + 2];
                    if (mode != 0 && index != 0)
                    {
                        if (!objects.TryGetValue(index, out var mapObject)) throw new InvalidDataException("Fixed-room floor object is unresolved."); // recovery-guard: e1-level-cache-transition
                        if ((mode & 1) != 0 && ItemStore.Word(mapObject, 0) != 0 || (mode & 2) != 0 && ItemStore.Word(mapObject, 2) != 0) goto retry;
                    }
                    if ((mode & 8) != 0 && graphics[0x10f + data[cell] * 4] == 11) goto retry;
                    if ((mode & 4) == 0 || point != player) return point;
                    goto retry;
                }
                y++; if (y == bottom) y = top;
            }
            return null;
        retry:
            continue;
        }
    }
}
