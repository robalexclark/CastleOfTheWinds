using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonItemPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 5 ||
            ItemStore.Word(data, 0x0388) != 24 + level * 8 ||
            ItemStore.Word(data, 0x038a) != 24 + level * 8)
            throw new NotSupportedException("C2 generated floor-item population is recovered only for captured levels three through five.");
        if (random != ItemStore.Read32(data, 0x4fca))
            throw new ArgumentException("C2 floor-item population RNG differs from DS:4fca.", nameof(random));

        byte[] templates = image.Data(image.Segments[16]);
        byte[] visibility = image.Data(image.Segments[17]);
        byte[] definitions = image.Data(image.Segments[11]);
        byte[] kindTables = image.Data(image.Segments[10]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        byte[] contributionTables = image.Data(image.Segments[12]);
        ushort depth = ItemStore.Word(data, 0x3d98 + level * 0x24);
        RandomStep draw = EpisodeTwoRandomRules.Next(random, depth);
        random = draw.State;
        ushort attempts = unchecked((ushort)(draw.Value + ItemStore.Word(data, 0x00a0) * ItemStore.Word(data, 0x4d66) + 3));
        try
        {
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                MapPosition? point;
                while (true)
                {
                    point = EpisodeTwoDungeonFloorPlacementRules.Find(data, 1, index =>
                    {
                        if (!objects.TryGetValue(index, out byte[]? record) || record.Length != 8)
                            throw new InvalidDataException("C2 item floor selector references an unresolved map object.");
                        return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                            ItemStore.Word(record, 6));
                    }, ref random);
                    bool visible = point is MapPosition candidate && VisibleFromPlayer(data, visibility, candidate);
                    if (point is null || !visible) break;
                }
                if (point is not MapPosition position) continue;

                byte template = EpisodeTwoGeneratedItemSelectionRules.SelectRandomTemplate(templates, depth, ref random);
                int cell = 0x0cf2 + (position.X * 64 + position.Y) * 3;
                byte index = data[cell + 2];
                if (index == 0 && !HasFreeObjectSlot(objects))
                    throw new NotSupportedException("C2 generated floor items are recovered only while a map-object slot is available.");
                ushort item = EpisodeTwoGeneratedItemFactoryRules.CreateTemplate(templates, template,
                    ItemStore.Word(data, 0x3d0a), ItemStore.Word(data, 0x3d0c), data, definitions,
                    ref random, items.Allocate, items.CreateContainer,
                    (container, child) => items.Append(container, child, false), items.Free,
                    nestedRandom =>
                    {
                        ushort nestedKind = EpisodeTwoRandomItemKindRules.Select(kindTables.AsSpan(0xa59, 42),
                            0, depth, ref nestedRandom);
                        ushort nestedItem = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(nestedKind,
                            0, depth, definitions, data, spellPrices, kindTables, contributionTables, items,
                            ref nestedRandom);
                        return (nestedItem, nestedRandom);
                    },
                    (selectedTemplate, handle, state) => EpisodeTwoGeneratedItemFactoryRules.InitializeActionClassOne(
                        selectedTemplate, handle, definitions, data, spellPrices, kindTables.AsSpan(0xa59, 42),
                        state, items.Allocate, items.Record, items.CreateContainer,
                        (container, child) => items.Append(container, child, false),
                        (purse, coin) => items.StackThiefCoin(purse, coin),
                        items.Free));
                if (item == 0) continue;

                byte[] entity = items.Record(item);
                if (entity[0] != 5)
                {
                    RandomStep active = EpisodeTwoRandomRules.Next(random, 2);
                    random = active.State;
                    if (active.Value == 0) entity[10] &= 0xfe;
                    else entity[10] |= 1;
                }
                else entity[10] |= 1;

                byte[] mapObject;
                if (index == 0)
                {
                    index = MapObjectAllocation.FindFreeSlot(ObjectSlots(objects));
                    if (index == 0) throw new InvalidDataException("C2 map-object availability changed during item placement.");
                    mapObject = new byte[8];
                    ushort objectHandle = items.Allocate(mapObject);
                    objects.Add(index, mapObject);
                    objectHandles.Add(index, objectHandle);
                    ItemStore.Put(data, 0x4a66 + index * 2, objectHandle);
                    data[cell + 2] = index;
                }
                else if (!objects.TryGetValue(index, out mapObject!) || mapObject.Length != 8 ||
                         !objectHandles.ContainsKey(index))
                    throw new InvalidDataException("C2 item placement references an unresolved map object.");

                ItemStore.Put(mapObject, 0, item);
                if (entity[22] != 0xff)
                    throw new NotSupportedException("C2 generated item relocation from an existing tile is not recovered.");
                entity[21] = 0xff;
                entity[22] = checked((byte)position.X);
                entity[23] = checked((byte)position.Y);
                if (entity[6] == 0) throw new InvalidDataException("C2 generated item has a zero expiration divisor.");
                uint lifetime = (uint)(entity[7] * 50) / entity[6];
                if (lifetime == 0) lifetime = 1;
                ItemStore.Put32(entity, 0x0e, unchecked(ItemStore.Read32(entity, 0x0e) + lifetime));
                items.RegisterEntity(item);
            }
        }
        finally { ItemStore.Put32(data, 0x4fca, random); }
    }

    static bool VisibleFromPlayer(byte[] data, byte[] visibilitySegment, MapPosition position)
        => VisibilityRules.HasLineOfSight(new((short)position.Y, (short)position.X),
            new(data[0x4e23], data[0x4e22]), point =>
            {
                // Native 1088:161c reads each tile from DS:0x0cf2.
                byte tile = data[0x0cf2 + (point.Y * 64 + point.X) * 3];
                return (visibilitySegment[0xf6 + tile * 4] & 0x40) == 0;
            });

    static bool HasFreeObjectSlot(IDictionary<byte, byte[]> objects)
    {
        var occupied = ObjectSlots(objects);
        return MapObjectAllocation.FindFreeSlot(occupied) != 0;
    }

    static bool[] ObjectSlots(IDictionary<byte, byte[]> objects)
    {
        var occupied = new bool[256];
        foreach (byte index in objects.Keys) occupied[index] = true;
        return occupied;
    }
}
