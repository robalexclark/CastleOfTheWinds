using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonItemPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        ushort depth = level <= 27 ? ItemStore.Word(data, 0x3d98 + level * 0x24) : (ushort)0;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 27 ||
            level is >= 21 and <= 27 && (data[0x4fce] != 0 || depth != (level + 1) / 2 + 6) ||
            ItemStore.Word(data, 0x0388) != Math.Min(64, 24 + level * 8) ||
            ItemStore.Word(data, 0x038a) != Math.Min(64, 24 + level * 8) ||
            level == 6 && !(depth == 9 && (
                data[0x4fce] == 0 ||
                ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x7ba988ae &&
                items.NextHandle == 0x616e && items.Records.Count == 173 &&
                items.LogicalStateSha256() == "60518582846293460879ab8e84e143ef46804ac91c82a52eeb22b94a733a195c" &&
                Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                    "cf0b013a0304c49bc0262449855746f39bbef43ec5146d2494baa0f25786b28b" ||
                ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x01444fc2 &&
                items.NextHandle == 0x6184 && items.Records.Count == 125 &&
                items.LogicalStateSha256() == "b43c7d675f5f60f0f9406d4ccc3309ebdd7f5023e7b4306004d8084ad52d8312" ||
                ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x01444fc2 &&
                items.NextHandle == 0x6288 && items.Records.Count == 69 &&
                items.LogicalStateSha256() == "a03876d71ff54044d6a04eaa54afd87f1cdd5d428a335b88164993584eaba5d9" ||
                ItemStore.Read32(data, 0x4f60) == 0xee891662 && random == 0x3b83b099 &&
                items.NextHandle == 0x6286 && items.Records.Count == 68 &&
                items.LogicalStateSha256() == "3c981a6c79e73d66e1cd2b2c3948421eaed751c41e197a17d20e0e3d592ac5a3" ||
                ItemStore.Read32(data, 0x4f60) == 0xee8a37f0 && random == 0x37ea2318 &&
                items.NextHandle == 0x6292 && items.Records.Count == 72 &&
                items.LogicalStateSha256() == "dbad7cf29b9fd71c9052b8ce2a4cc2cdee206c46f5404673e3680779c0fba8a2" ||
                ItemStore.Read32(data, 0x4f60) == 0xee8a3dd0 && random == 0xfac7327d &&
                items.NextHandle == 0x628c && items.Records.Count == 67 &&
                items.LogicalStateSha256() == "08ecfa8ce2f76f5f3aaf926d6ed63144cdc5b49f626aac6dc0f32d44e73e8abd" ||
                ItemStore.Read32(data, 0x4f60) == 0xee98d1f2 && random == 0x0c0589ed &&
                items.NextHandle == 0x6290 && items.Records.Count == 69 &&
                items.LogicalStateSha256() == "d964e4f985d5f7e73d058b56dfe2946590ab5f98ba5246f074f17dacc6e40278" ||
                ItemStore.Read32(data, 0x4f60) == 0xee9c7e3e && random == 0x19804eae &&
                items.NextHandle == 0x62a2 && items.Records.Count == 74 &&
                items.LogicalStateSha256() == "3e3687cac85ddb7322626b4a23c78642974b83cfe237819ec8f3cdaa8834b209" ||
                ItemStore.Read32(data, 0x4f60) == 0xee80d900 && random == 0xab33e1e9 &&
                items.NextHandle == 0x6290 && items.Records.Count == 69 &&
                items.LogicalStateSha256() == "0dc6918a5be18ef49785f2c03331dce048bd267a96f6a1084ee3022c5b7fde6a" ||
                ItemStore.Read32(data, 0x4f60) == 0xee94b542 && random == 0x925cd441 &&
                items.NextHandle == 0x6294 && items.Records.Count == 69 &&
                items.LogicalStateSha256() == "4343b03153de811d8fa2e9fb76017dc9f84e19117283c0ddf1bd830e1b0308c0")) ||
            level == 7 && !(depth == 10 && data[0x4fce] == 0 ||
                depth == 10 && ItemStore.Read32(data, 0x4f64) == 0xee80d900 &&
                random == 0x05da5229 && items.NextHandle == 0x632a && items.Records.Count == 59 &&
                items.LogicalStateSha256() == "4c278e6626ac6de7c6929415a8b836fbeddc51a6088a273a2384a2981e5c5895" ||
                ItemStore.Read32(data, 0x4f64) == 0xee87675e && random == 0xcd8a6ed8 && items.NextHandle == 0x6324 &&
                items.Records.Count == 56 && items.LogicalStateSha256() == "cb057e95e5c07a96b5882fc7f07ad6aef6124464c161eab299b8e710254ecd78") ||
            level == 8 && !(depth == 10 && data[0x4fce] == 0 ||
                depth == 10 && ItemStore.Read32(data, 0x4f68) == 0xee80d900 &&
                random == 0x261c0377 && items.NextHandle == 0x63be && items.Records.Count == 65 &&
                items.LogicalStateSha256() == "e23dadf64cbd7c0a093eb4c205ed09f9ecad92f3c1a88a30804cfe68c6af8dab") ||
            level == 9 && !(depth == 11 && data[0x4fce] == 0 ||
                depth == 11 && ItemStore.Read32(data, 0x4f6c) == 0xee80d900 &&
                random == 0x938d590d && items.NextHandle == 0x646c && items.Records.Count == 60 &&
                items.LogicalStateSha256() == "b9a946d057e216aab68c3bb8f21c03bcb364c0276801d296f44c151429102322") ||
            level == 10 && depth != 11 ||
            level == 11 && !(depth == 12 && data[0x4fce] == 0 ||
                depth == 12 && ItemStore.Read32(data, 0x4f74) == 0xee87675e &&
                random == 0x6799bdeb && items.NextHandle == 0x65c2 && items.Records.Count == 62 &&
                items.LogicalStateSha256() == "cb1c01548cdc3379cd0cf9b7b17cc566d3a41f2c4421b19650b8775107a9cdb5") ||
            !(data[0x4fce] == 0 && depth == 12) &&
            level == 12 && !(depth == 12 && ItemStore.Read32(data, 0x4f78) == 0xee87675e &&
                random == 0x3362813b && items.NextHandle == 0x66a0 && items.Records.Count == 76 &&
                items.LogicalStateSha256() == "4bb135a83efc8251b47facb48280a482676a9d0135a29e1a9ed1aadd445a7c55") ||
            !(data[0x4fce] == 0 && depth == 13) &&
            level == 13 && !(depth == 13 && ItemStore.Read32(data, 0x4f7c) == 0xee87675e &&
                random == 0x9b77f6fc && items.NextHandle == 0x6774 && items.Records.Count == 65 &&
                items.LogicalStateSha256() == "19ea607dbf4adc65772fdcafd07114e7ff13b3c8d2f3290fe3d4013b1f5680c7") ||
            !(data[0x4fce] == 0 && depth == 13) &&
            level == 14 && !(depth == 13 && ItemStore.Read32(data, 0x4f80) == 0xee87675e &&
                random == 0xc234c09d && items.NextHandle == 0x684c && items.Records.Count == 79 &&
                items.LogicalStateSha256() == "48f575a47f291296e83588b0f72406faa5bb92bb9df654a7eef894243034f6a1") ||
            !(data[0x4fce] == 0 && depth == 14) &&
            level == 15 && !(depth == 14 && ItemStore.Read32(data, 0x4f84) == 0xee87675e &&
                random == 0x0f02d488 && items.NextHandle == 0x6946 && items.Records.Count == 68 &&
                items.LogicalStateSha256() == "70743eb4c8b2c5578055a2c7f24e3b4090379f6848a2d53db69c9d35acbea696") ||
            !(data[0x4fce] == 0 && depth == 14) &&
            level == 16 && !(depth == 14 && ItemStore.Read32(data, 0x4f88) == 0xee87675e &&
                random == 0x7ba988ae && items.NextHandle == 0x6a4a && items.Records.Count == 76 &&
                items.LogicalStateSha256() == "169dee0a7e18e677960b6383e78428d9d2ee62801de01c3d2df3e2726512237a") ||
            !(data[0x4fce] == 0 && depth == 15) &&
            level == 17 && !(depth == 15 && ItemStore.Read32(data, 0x4f8c) == 0xee87675e &&
                random == 0x0f02d488 && items.NextHandle == 0x6af6 && items.Records.Count == 70 &&
                items.LogicalStateSha256() == "b2b6ad2e99bfaf723a0e366914ec9148241981188bc8ede6f799389dc0572494") ||
            !(data[0x4fce] == 0 && depth == 15) &&
            level == 18 && !(depth == 15 && ItemStore.Read32(data, 0x4f90) == 0xee87675e &&
                random == 0x636369d8 && items.NextHandle == 0x6c3a && items.Records.Count == 117 &&
                items.LogicalStateSha256() == "d8d6e49a61ba083210876d1c3c371e94d8fe7608f8a4fb675613b1e331329ea4") ||
            !(data[0x4fce] == 0 && depth == 16) &&
            level == 19 && !(depth == 16 && ItemStore.Read32(data, 0x4f94) == 0xee87675e &&
                random == 0x01444fc2 && items.NextHandle == 0x6cf8 && items.Records.Count == 76 &&
                items.LogicalStateSha256() == "ac259a8bb7ad3ef7a69c4fc44a98d7dc7285460e839822615ac9e4187efe9af3") ||
            !(data[0x4fce] == 0 && depth == 16) &&
            level == 20 && !(depth == 16 && ItemStore.Read32(data, 0x4f98) == 0xee87675e &&
                random == 0x46b01da1 && items.NextHandle == 0x6e46 && items.Records.Count == 118 &&
                items.LogicalStateSha256() == "86c375242485ea8d526a1e73565f4c710e15e1e27595b9c4c0c084601c5c6c17"))
            throw new NotSupportedException($"C2 generated floor-item population is unrecovered for level {level}, depth {depth}, seed 0x{ItemStore.Read32(data, 0x4f48 + level * 4):x8}, RNG 0x{random:x8}, next handle 0x{items.NextHandle:x4}, {items.Records.Count} records ({items.LogicalStateSha256()}).");
        if (random != ItemStore.Read32(data, 0x4fca))
            throw new ArgumentException("C2 floor-item population RNG differs from DS:4fca.", nameof(random));

        RandomStep draw = EpisodeTwoRandomRules.Next(random, depth);
        random = draw.State;
        ushort attempts = unchecked((ushort)(draw.Value + ItemStore.Word(data, 0x00a0) * ItemStore.Word(data, 0x4d66) + 3));
        PlaceActors(image, data, items, objects, objectHandles, ref random, attempts);
    }

    internal static void PlaceActors(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random, int attempts)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        ushort depth = ItemStore.Word(data, 0x3d98 + level * 0x24);
        byte[] templates = image.Data(image.Segments[16]);
        byte[] visibility = image.Data(image.Segments[17]);
        byte[] definitions = image.Data(image.Segments[11]);
        byte[] kindTables = image.Data(image.Segments[10]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        byte[] contributionTables = image.Data(image.Segments[12]);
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
                // A full Level 12 table can still accept an actor on a ground pile.
                // Continue the selector's scan without drawing another random position.
                if (index == 0 && level == 12 && data[0x4fce] == 0 && objects.Count == byte.MaxValue)
                {
                    for (int offset = 1; offset < 64 * 64; offset++)
                    {
                        int next = (position.X * 64 + position.Y + offset) % (64 * 64);
                        int candidate = 0x0cf2 + next * 3;
                        byte slot = data[candidate + 2];
                        if (slot == 0 || data[candidate] is not (1 or 2) || (data[candidate + 1] & 1) != 0 ||
                            ItemStore.Word(objects[slot], 0) != 0 || ItemStore.Word(objects[slot], 2) == 0) continue;
                        var shared = new MapPosition((short)(next / 64), (short)(next % 64));
                        if (VisibleFromPlayer(data, visibility, shared)) continue;
                        position = shared;
                        cell = candidate;
                        index = slot;
                        break;
                    }
                }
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
                        items.Free),
                    createRandomItemWithParameters: (mode, subtype, kind, itemLevel, state) =>
                    {
                        ushort child = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(kind, mode, itemLevel,
                            definitions, data, spellPrices, kindTables, contributionTables, items, ref state, subtype);
                        return (child, state);
                    },
                    appendWithMode: (parent, child, mode) => items.Append(parent, child, mode == 1));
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
                    mapObject = items.AllocateMapObject(out ushort objectHandle);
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
