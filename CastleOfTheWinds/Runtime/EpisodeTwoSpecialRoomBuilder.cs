using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoSpecialRoomBuilder
{
    public static bool Apply(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyCapturedRoom(image, data, items, objects, objectHandles, ref random, 3, out _);

    public static bool ApplyBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyCapturedRoom(image, data, items, objects, objectHandles, ref random, 4, out _);

    public static bool ApplyLevelSixBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random,
        out MapPosition origin)
        => ApplyCapturedRoom(image, data, items, objects, objectHandles, ref random, 6, out origin);

    public static void PopulateLevelSixBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
        MapPosition origin, ref uint random)
        => PopulateCapturedBaseRoom(image, data, items, objects, objectHandles, origin, ref random, 6);

    public static void PopulateLevelTenBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
        MapPosition origin, ref uint random)
        => PopulateCapturedBaseRoom(image, data, items, objects, objectHandles, origin, ref random, 10);

    public static bool ApplyLevelTwelveBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 12);

    public static bool ApplyLevelFourteenBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 14);

    public static bool ApplyLevelSixteenBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 16);

    public static bool ApplyLevelEighteenBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 18);

    public static bool ApplyLevelNineteenBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 19);

    public static bool ApplyLevelTwentyBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 20);



    static void PopulateCapturedBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
        MapPosition origin, ref uint random, ushort expectedLevel)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        byte[] worldCode = image.Data(image.Segments[7]);
        ushort table = ItemStore.Word(worldCode, 0x9f + level * 0x24);
        ReadOnlySpan<byte> row = table + 0x1d <= worldCode.Length ? worldCode.AsSpan(table + 2, 0x1b) : [];
        bool supportedRow = expectedLevel switch
        {
            6 => row.Length == 0x1b && row[0] == 14 && row[14] == 1 && row[15] == 16 && row[16] == 136 &&
                row[17] == 5 && row[18] == 5 && row[19] == 5 && row[20] == 2 && row[21] == 19 &&
                row[24] == 0 && row[25] == 0 && row[26] == 0,
            10 => row.Length == 0x1b && row[0] == 2 && row[1..14].IndexOfAnyExcept((byte)0) < 0 &&
                row[14] == 1 && row[15] == 1 && row[16] == 15 && row[17] == 5 && row[18] == 5 &&
                row[19] == 2 && row[20] == 10 && row[21] == 100 && row[22] == 0 && row[23] == 0 &&
                row[24] == 0 && row[25] == 0 && row[26] == 0,
            _ => false
        };
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            level != expectedLevel || table == 0 || table + 0x1d > worldCode.Length ||
            ItemStore.Word(worldCode, table) != 1 || !supportedRow ||
            ItemStore.Word(data, 0x4d66) != 0 || random != ItemStore.Read32(data, 0x4fca))
            throw new NotSupportedException($"C2 level-{expectedLevel} base-room population requires its captured descriptor and room counter.");

        byte[] definitions = image.Data(image.Segments[16]);
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        byte[] tileData = image.Data(image.Segments[17]);
        ushort depth = ItemStore.Word(data, 0x3d98 + level * 36);
        uint state = random;
        int created = 0;
        try
        {
            Place(row[15], row[16], new((short)(origin.X + row[18]), (short)(origin.Y + row[17])));
            for (int attempt = 0; attempt < row[19] + ItemStore.Word(data, 0x4d66) - 1; attempt++)
            {
                int extent = expectedLevel == 10 ? 9 : 11;
                MapPosition? point = EpisodeTwoRoomSpawnRules.Find(data, tileData, 1,
                    checked((ushort)origin.X), checked((ushort)origin.Y), checked((ushort)(origin.X + extent)),
                    checked((ushort)(origin.Y + extent)), ResolveObject, ref state);
                if (point is not MapPosition position)
                    throw new NotSupportedException($"C2 level-{expectedLevel} room creature placement exhausted the captured native search area.");
                Place(row[20], row[21], position);
            }
        }
        finally { random = state; ItemStore.Put32(data, 0x4fca, random); }
        if (created != row[14] + row[19] - 1)
            throw new NotSupportedException($"C2 level-{expectedLevel} room population did not create the captured {row[14] + row[19] - 1} actors.");

        MapObjectRecord ResolveObject(byte index)
        {
            if (!objects.TryGetValue(index, out byte[]? record))
                throw new InvalidDataException($"C2 level-{expectedLevel} room spawn references an unresolved map object.");
            return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6));
        }

        void Place(byte group, byte species, MapPosition position)
        {
            int pointer = ItemStore.Word(definitions, 0x11b8 + species * 2);
            if (pointer == 0 || pointer + 34 > definitions.Length || definitions[pointer + 1] != species)
                throw new NotSupportedException($"C2 level-{expectedLevel} room creature template is not recovered.");
            int length = 34 + definitions[pointer + 18] * 4;
            if (pointer + length > definitions.Length) throw new InvalidDataException("C2 room creature template is truncated.");
            ushort actor = EntityCreationRules.Create(definitions.AsSpan(pointer, length), group, depth,
                ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0x00a8), ItemStore.Read32(data, 0x3d0a),
                itemDefinitions, ref state, items.Allocate, items.CreateContainer,
                (container, child) => items.Append(container, child, false), items.Free,
                randomStep: EpisodeTwoRandomRules.Next,
                createCurrencyItem: (int denomination, ushort worldLevel, ref uint stateRandom) =>
                    EpisodeTwoCurrencyFactoryRules.Create(denomination, worldLevel, data, itemDefinitions, ref stateRandom));
            if (actor == 0) throw new NotSupportedException($"C2 level-{expectedLevel} room creature construction returned no actor.");
            byte[] entity = items.Record(actor);
            entity[10] &= 0xfe;
            entity[22] = 0xff;
            int cell = 0x0cf2 + (position.Y * 64 + position.X) * 3;
            byte objectIndex = data[cell + 2];
            if (objectIndex == 0)
            {
                bool[] occupied = new bool[256];
                foreach (byte index in objects.Keys) occupied[index] = true;
                objectIndex = MapObjectAllocation.FindFreeSlot(occupied);
                if (objectIndex == 0) throw new NotSupportedException("C2 room creature object slots are exhausted.");
                byte[] record = items.AllocateMapObject(out ushort handle);
                objects.Add(objectIndex, record);
                objectHandles.Add(objectIndex, handle);
                ItemStore.Put(data, 0x4a66 + objectIndex * 2, handle);
                data[cell + 2] = objectIndex;
            }
            if (!objects.TryGetValue(objectIndex, out byte[]? mapObject))
                throw new InvalidDataException("C2 room creature object index is unresolved.");
            ItemStore.Put(mapObject, 0, actor);
            entity[21] = 0xff;
            entity[22] = checked((byte)position.Y);
            entity[23] = checked((byte)position.X);
            if (entity[6] == 0) throw new NotSupportedException("C2 room creature has a zero movement divisor.");
            ushort delay = Math.Max((ushort)1, (ushort)(entity[7] * 50 / entity[6]));
            ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + delay));
                entity[27] |= expectedLevel == 14 && species == 97 || expectedLevel == 10 && species == 15
                    ? (byte)3 : (byte)2;
            items.RegisterEntity(actor);
            created++;
        }
    }

    public static bool ApplyLevelFour(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 4);

    public static bool ApplyLevelEightBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
        => ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 8);

    public static bool ApplyLevelTenBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random,
        out MapPosition origin)
    {
        if (!ApplyCapturedRoom(image, data, items, objects, objectHandles, ref random, 10, out origin)) return false;
        ushort level = ItemStore.Word(data, 0x0096);
        byte[] worldCode = image.Data(image.Segments[7]);
        ushort tablePointer = ItemStore.Word(worldCode, 0x9f + level * 0x24);
        if (tablePointer == 0 || ItemStore.Word(worldCode, tablePointer) != 1 ||
            ItemStore.Word(worldCode, tablePointer + 2) != 2 || ItemStore.Word(data, 0x4d66) != 0)
            throw new NotSupportedException("C2 level-ten special-room spawn table is not recovered.");
        return true;
    }

    internal static bool ApplyLevelTwentyOneRooms(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        bool first = ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 21);
        bool second = ApplyBaseRoom(image, data, items, objects, objectHandles, ref random, 21, 1);
        return first && second;
    }

    internal static bool ApplyBaseRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random,
        ushort expectedLevel, int roomIndex = 0)
    {
        if (!ApplyRoomDescriptor(image, data, items, objects, objectHandles, ref random, expectedLevel, out MapPosition origin, roomIndex))
            return false;
        ushort level = ItemStore.Word(data, 0x0096);
        byte[] worldCode = image.Data(image.Segments[7]);
        ushort tablePointer = ItemStore.Word(worldCode, 0x9f + level * 0x24);
        ushort expectedTemplate = expectedLevel switch { 10 => 2, 12 => 18, 14 => 19, 16 => 23, 18 or 20 or 22 or 24 or 27 => 17, 23 => 21, 26 => 16, 19 => 24, 21 => (ushort)(roomIndex == 0 ? 9 : 21), _ => 8 };
        if (tablePointer == 0 || ItemStore.Word(worldCode, tablePointer) != (level == 21 ? 2 : 1) ||
            ItemStore.Word(worldCode, tablePointer + 2 + roomIndex * 0x1b) != expectedTemplate || ItemStore.Word(data, 0x4d66) != 0)
            throw new NotSupportedException($"C2 level-{level} special-room spawn table variant is not recovered.");
        ReadOnlySpan<byte> row = worldCode.AsSpan(tablePointer + 2 + roomIndex * 0x1b, 0x1b);
        bool supportedRow = expectedLevel switch
        {
            4 => row[14] == 6 && row[15] == 3 && row[16] == 29 && row[19] == 3 &&
                 row[20] == 3 && row[21] == 30 && row[24] == 4 && row[25] == 4 && row[26] == 4,
            8 => row[14] == 1 && row[15] == 1 && row[16] == 14 && row[17] == 4 && row[18] == 4 &&
                 row[19] == 3 && row[20] == 10 && row[21] == 98 && row[24] == 0 && row[25] == 0 && row[26] == 0,
            10 => row[14] == 1 && row[15] == 1 && row[16] == 15 && row[17] == 5 && row[18] == 5 &&
                  row[19] == 2 && row[20] == 10 && row[21] == 100 && row[24] == 0 && row[25] == 0 && row[26] == 0,
            12 => row.SequenceEqual(new byte[] { 18, 0, 16, 9, 3, 1, 16, 8, 3, 2, 0xa2, 0, 0xa2, 0, 0, 0, 1, 0, 4, 2, 2, 3, 0, 3, 0, 0, 0 }),
            14 => row.SequenceEqual(new byte[] { 19, 0, 5, 0, 2, 6, 3, 0, 2, 5, 2, 0, 2, 0, 1, 0, 0, 1, 6, 2, 10, 97, 0, 0, 0, 0, 0 }),
            16 => row.SequenceEqual(new byte[] { 23, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 9, 79, 4, 4, 3, 9, 78, 0, 0, 0, 0, 0 }),
            18 => row.SequenceEqual(new byte[] { 17, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 16, 132, 3, 0, 7, 2, 23, 0, 0, 0, 0, 0 }),
            19 => row.SequenceEqual(new byte[] { 24, 0, 9, 3, 3, 4, 0, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }),
            20 => row.SequenceEqual(new byte[] { 17, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 16, 133, 3, 0, 7, 2, 24, 0, 0, 0, 0, 0 }),
            23 => row.SequenceEqual(new byte[] { 21, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 4, 39, 4, 4, 3, 13, 111, 0, 0, 0, 0, 0 }),
            27 => row[0] == 17 && !row[1..].ContainsAnyExcept((byte)0),
            26 => row.SequenceEqual(new byte[] { 16, 0, 6, 17, 4, 4, 0, 0, 0, 0, 6, 0, 0, 0, 1, 14, 121, 5, 5, 0, 0, 0, 0, 0, 0, 0, 0 }),
            24 => row.SequenceEqual(new byte[] { 17, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 16, 135, 3, 0, 7, 2, 21, 0, 0, 0, 0, 0 }),
            22 => row.SequenceEqual(new byte[] { 17, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 16, 134, 3, 0, 7, 2, 22, 0, 0, 0, 0, 0 }),
            21 => row.SequenceEqual(roomIndex == 0
                ? new byte[] { 9, 0, 19, 0, 5, 5, 0, 0, 0, 0, 0, 0, 0, 0, 4, 13, 109, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }
                : new byte[] { 21, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 4, 13, 112, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }),
            _ => false
        };
        if (!supportedRow)
            throw new NotSupportedException($"C2 level-{level} special-room creature or stair fields are not recovered.");

        byte[] definitions = image.Data(image.Segments[16]);
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        byte[] kindTables = image.Data(image.Segments[10]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        byte[] contributionTables = image.Data(image.Segments[12]);
        byte[] tileData = image.Data(image.Segments[17]);
        ushort depth = ItemStore.Word(data, 0x3d98 + level * 0x24);
        EpisodeTwoSpecialRoomAsset asset = EpisodeTwoSpecialRoomCatalogRules.Read(
            image.Data(image.Segments[20]), expectedTemplate);
        int left = origin.X, top = origin.Y + (expectedLevel == 16 ? 1 : 0);
        int right = left + (expectedLevel is >= 18 and <= 24 or 27 ? asset.Header[1] : 7);
        int bottom = top + (expectedLevel is >= 18 and <= 24 or 27 ? asset.Header[0] : 7);
        // Only the descent fixture has fixed intermediate RNG and placement checks.
        bool checkLevelEightDescent = expectedLevel == 8 && ItemStore.Read32(data, 0x4f68) == 0xee80d900 &&
            (data[0x4fce] != 0 || ItemStore.Word(data, 0x3d9c + 9 * 36) == 0);
        uint state = random;
        try
        {
            // Segment 8:2046 uses a separate throne-room table, outside the two descriptor groups.
            if (expectedLevel == 27)
            {
                for (int entry = 0x216c; entry < 0x216c + 11 * 8; entry += 8)
                {
                    short x = checked((short)(origin.X + ItemStore.Word(worldCode, entry + 6)));
                    short y = checked((short)(origin.Y + ItemStore.Word(worldCode, entry + 4)));
                    SpawnAt(worldCode[entry], worldCode[entry + 2], 1, new(x, y));
                }
                return true;
            }
            if (expectedLevel is 19 or 26 || expectedLevel == 21 && roomIndex == 0) PopulateFixedRoomItem(image, data, items, objects, objectHandles, origin, row, ref state);
            if (expectedLevel == 12) PopulateLevelTwelveRoomItems(image, data, items, objects, objectHandles, origin, row, ref state);
            if (expectedLevel == 14) PopulateLevelFourteenRoomItems(image, data, items, objects, objectHandles, origin, row, 0, ref state);
            if (expectedLevel == 14) PopulateLevelFourteenRoomItems(image, data, items, objects, objectHandles, origin, row, 1, ref state);
            if (expectedLevel is 8 or 14 or 16 or 18 or 20 or 22 or 23 or 24 or 26)
            {
                int xOffset = expectedLevel is 14 or 16 or 18 or 20 or 22 or 23 or 24 or 26 ? row[18] : row[17];
                int yOffset = expectedLevel is 14 or 16 or 18 or 20 or 22 or 23 or 24 or 26 ? row[17] : row[18];
                SpawnAt(row[15], row[16], row[14], new((short)(origin.X + xOffset), (short)(origin.Y + yOffset)));
                if (checkLevelEightDescent && state != 0x1ead3d59)
                    throw new NotSupportedException($"C2 level-eight fixed room actor ended at RNG 0x{state:x8}, expected native 0x1ead3d59.");
            }
            else
                SpawnGroup(row[15], row[16], row[14]);
            SpawnGroup(row[20], row[21], row[19]);
            if (row[24] != 0 || row[25] != 0 || row[26] != 0)
            {
                int connection = 0x3da2 + level * 36 + row[24] * 4;
                data[connection] = checked((byte)(origin.Y + row[25]));
                data[connection + 1] = checked((byte)(origin.X + row[26]));
            }
        }
        finally { random = state; ItemStore.Put32(data, 0x4fca, random); }
        return true;

        static void PopulateFixedRoomItem(NeImage image, byte[] data, ItemStore items,
            IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
            MapPosition origin, ReadOnlySpan<byte> descriptor, ref uint state)
        {
            int cell = 0x0cf4 + ((origin.Y + descriptor[4]) * 64 + origin.X + descriptor[5]) * 3;
            byte index = data[cell];
            if (index == 0)
            {
                bool[] occupied = new bool[256];
                foreach (byte existing in objects.Keys) occupied[existing] = true;
                index = MapObjectAllocation.FindFreeSlot(occupied);
                if (index == 0) throw new InvalidDataException("C2 fixed room item has no free map-object slot.");
                byte[] mapObject = items.AllocateMapObject(out ushort handle);
                objects.Add(index, mapObject);
                objectHandles.Add(index, handle);
                ItemStore.Put(data, 0x4a66 + index * 2, handle);
                data[cell] = index;
            }
            if (!objects.TryGetValue(index, out byte[]? target) || target.Length != 8 || ItemStore.Word(target, 2) != 0)
                throw new InvalidDataException("C2 fixed room item target is unresolved or occupied.");
            ushort container = items.CreateContainer();
            if (container == 0) throw new InvalidDataException("C2 fixed room item container allocation failed.");
            ItemStore.Put(target, 2, container);
            byte[] itemDefinitions = image.Data(image.Segments[11]);
            byte[] kindTables = image.Data(image.Segments[10]);
            byte[] spellPrices = image.Data(image.Segments[27]);
            byte[] contributions = image.Data(image.Segments[12]);
            ushort item = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(
                descriptor[2], ItemStore.Word(descriptor, 10), ItemStore.Word(data, 0x3d98 + ItemStore.Word(data, 0x96) * 36),
                itemDefinitions, data, spellPrices, kindTables, contributions, items, ref state,
                descriptor[3]);
            if (item == 0 || !items.Append(container, item, false))
                throw new InvalidDataException("C2 fixed room item insertion failed.");
        }

        static void PopulateLevelTwelveRoomItems(NeImage image, byte[] data, ItemStore items,
            IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
            MapPosition origin, ReadOnlySpan<byte> descriptor, ref uint state)
        {
            if (!descriptor.SequenceEqual(new byte[]
                { 18, 0, 16, 9, 3, 1, 16, 8, 3, 2, 0xa2, 0, 0xa2, 0, 0, 0, 1, 0, 4, 2, 2, 3, 0, 3, 0, 0, 0 }))
                throw new NotSupportedException("C2 level-twelve room contents require the captured native descriptor.");
            byte[] definitions = image.Data(image.Segments[11]);
            byte[] dataDefinitions = image.Data(image.Segments[10]);
            byte[] prices = image.Data(image.Segments[27]);
            byte[] contributions = image.Data(image.Segments[12]);
            foreach ((int xOffset, int yOffset, int subtype) in new[] { (1, 3, 9), (2, 3, 8) })
            {
                int cell = 0x0cf2 + ((origin.Y + yOffset) * 64 + origin.X + xOffset) * 3;
                byte index = data[cell + 2];
                if (index == 0)
                {
                    bool[] occupied = new bool[256];
                    foreach (byte existing in objects.Keys) occupied[existing] = true;
                    index = MapObjectAllocation.FindFreeSlot(occupied);
                    if (index == 0) throw new NotSupportedException("C2 level-twelve room contents have no free map-object slot.");
                    byte[] mapObject = items.AllocateMapObject(out ushort handle);
                    objects.Add(index, mapObject);
                    objectHandles.Add(index, handle);
                    ItemStore.Put(data, 0x4a66 + index * 2, handle);
                    data[cell + 2] = index;
                }
                if (!objects.TryGetValue(index, out byte[]? target) || target.Length != 8 || ItemStore.Word(target, 2) != 0)
                    throw new InvalidDataException("C2 level-twelve room item target is unresolved or occupied.");
                ushort container = items.CreateContainer();
                if (container == 0) throw new NotSupportedException("C2 level-twelve room item container allocation failed.");
                ItemStore.Put(target, 2, container);
                ushort item = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(16, 0xa2, 12,
                    definitions, data, prices, dataDefinitions, contributions, items, ref state, (ushort)subtype);
                if (item == 0 || !items.Append(container, item, false))
                    throw new NotSupportedException("C2 level-twelve room item insertion failed.");
            }
        }

        static void PopulateLevelFourteenRoomItems(NeImage image, byte[] data, ItemStore items,
            IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
            MapPosition origin, ReadOnlySpan<byte> descriptor, int itemIndex, ref uint state)
        {
            if (!descriptor.SequenceEqual(new byte[]
                { 19, 0, 5, 0, 2, 6, 3, 0, 2, 5, 2, 0, 2, 0, 1, 0, 0, 1, 6, 2, 10, 97, 0, 0, 0, 0, 0 }))
                throw new NotSupportedException("C2 level-fourteen room contents require the captured native descriptor.");
            byte[] definitions = image.Data(image.Segments[11]);
            byte[] dataDefinitions = image.Data(image.Segments[10]);
            byte[] prices = image.Data(image.Segments[27]);
            byte[] contributions = image.Data(image.Segments[12]);
            ushort depth = ItemStore.Word(data, 0x3d98 + 14 * 36);
            (int xOffset, int yOffset, ushort kind) = itemIndex switch
            {
                0 => (6, 2, (ushort)5),
                1 => (5, 2, (ushort)3),
                _ => throw new ArgumentOutOfRangeException(nameof(itemIndex))
            };
            {
                int cell = 0x0cf2 + ((origin.Y + yOffset) * 64 + origin.X + xOffset) * 3;
                byte index = data[cell + 2];
                if (index == 0)
                {
                    bool[] occupied = new bool[256];
                    foreach (byte existing in objects.Keys) occupied[existing] = true;
                    index = MapObjectAllocation.FindFreeSlot(occupied);
                    if (index == 0) throw new NotSupportedException("C2 level-fourteen room contents have no free map-object slot.");
                    byte[] mapObject = items.AllocateMapObject(out ushort handle);
                    objects.Add(index, mapObject);
                    objectHandles.Add(index, handle);
                    ItemStore.Put(data, 0x4a66 + index * 2, handle);
                    data[cell + 2] = index;
                }
                if (!objects.TryGetValue(index, out byte[]? target) || target.Length != 8 || ItemStore.Word(target, 2) != 0)
                    throw new InvalidDataException("C2 level-fourteen room item target is unresolved or occupied.");
                ushort container = items.CreateContainer();
                if (container == 0) throw new NotSupportedException("C2 level-fourteen room item container allocation failed.");
                ItemStore.Put(target, 2, container);
                ushort item = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(kind, 2, depth,
                    definitions, data, prices, dataDefinitions, contributions, items, ref state);
                if (item == 0 || !items.Append(container, item, false))
                    throw new NotSupportedException("C2 level-fourteen room item insertion failed.");
            }
        }

        void SpawnGroup(byte group, byte species, byte count)
        {
            int attempts = count + ItemStore.Word(data, 0x4d66) - 1;
            for (int i = 0; i < attempts; i++)
            {
                MapPosition? point = EpisodeTwoRoomSpawnRules.Find(data, tileData, 1,
                    checked((ushort)left), checked((ushort)top), checked((ushort)right), checked((ushort)bottom),
                    index =>
                    {
                        if (!objects.TryGetValue(index, out byte[]? record))
                            throw new InvalidDataException("C2 special-room spawn references an unresolved map object.");
                        return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6));
                    }, ref state);
                if (point is not MapPosition position) continue;
                if (checkLevelEightDescent && species == 98 &&
                    (i == 0 ? position != new MapPosition(8, 13) || state != 0x6f1cf935 :
                        position != new MapPosition(8, 11) || state != 0x807cd8d1))
                    throw new NotSupportedException($"C2 level-eight grouped actor {i + 1} placement was ({position.X},{position.Y}) at RNG 0x{state:x8}.");
                SpawnAt(group, species, 1, position);
            }
        }

        void SpawnAt(byte group, byte species, byte count, MapPosition position)
        {
            for (int i = 0; i < count; i++)
            {
                int pointer = ItemStore.Word(definitions, 0x11b8 + species * 2);
                if (pointer == 0 || pointer + 34 > definitions.Length || definitions[pointer + 1] != species)
                    throw new NotSupportedException($"C2 level-{level} special-room creature template is not recovered.");
                int length = 34 + definitions[pointer + 18] * 4;
                if (pointer + length > definitions.Length) throw new InvalidDataException("C2 room creature template is truncated.");
                uint creationState = state;
                ushort actor = EntityCreationRules.Create(definitions.AsSpan(pointer, length), group, depth,
                    ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0x00a8), ItemStore.Read32(data, 0x3d0a),
                    itemDefinitions, ref state, items.Allocate, items.CreateContainer,
                    (container, child) => items.Append(container, child, false), items.Free,
                    createGeneratedItem: (ShopItemRequest request, ref uint stateRandom) =>
                        EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(request.Kind, request.Mode, request.Level,
                            itemDefinitions, data, spellPrices, kindTables, contributionTables, items, ref stateRandom,
                            request.Subtype),
                    randomStep: EpisodeTwoRandomRules.Next,
                    createCurrencyItem: (int denomination, ushort worldLevel, ref uint stateRandom) =>
                        EpisodeTwoCurrencyFactoryRules.Create(denomination, worldLevel, data, itemDefinitions, ref stateRandom),
                    genericSpeciesZeroLoot: expectedLevel == 14 && species == 0);
                if (checkLevelEightDescent && species == 98 && state !=
                    (creationState == 0x6f1cf935 ? 0x9cbb654bu : 0x83c81d47u))
                    throw new NotSupportedException($"C2 level-eight grouped actor creation ended at RNG 0x{state:x8}.");
                if (actor == 0) continue;
                byte[] entity = items.Record(actor);
                if (expectedLevel == 27 && species == 131)
                {
                    ushort inventory = items.CreateContainer();
                    ushort item = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(9, 6, depth,
                        itemDefinitions, data, spellPrices, kindTables, contributionTables, items, ref state, 8);
                    if (inventory == 0 || item == 0 || !items.Append(inventory, item, false))
                        throw new InvalidDataException("C2 throne-room inventory allocation failed.");
                    ItemStore.Put(entity, 8, inventory);
                }
                entity[10] &= expectedLevel == 27 ? (byte)0xf6 : (byte)0xfe;
                entity[22] = 0xff;
                int cell = 0x0cf2 + (position.Y * 64 + position.X) * 3;
                byte objectIndex = data[cell + 2];
                if (objectIndex == 0)
                {
                    bool[] occupied = new bool[256];
                    foreach (byte index in objects.Keys) occupied[index] = true;
                    objectIndex = MapObjectAllocation.FindFreeSlot(occupied);
                    if (objectIndex == 0) throw new NotSupportedException("C2 room creature object slots are exhausted.");
                    byte[] record = items.AllocateMapObject(out ushort handle);
                    objects.Add(objectIndex, record);
                    objectHandles.Add(objectIndex, handle);
                    ItemStore.Put(data, 0x4a66 + objectIndex * 2, handle);
                    data[cell + 2] = objectIndex;
                }
                if (!objects.TryGetValue(objectIndex, out byte[]? mapObject))
                    throw new InvalidDataException("C2 room creature object index is unresolved.");
                ItemStore.Put(mapObject, 0, actor);
                entity[21] = 0xff;
                entity[22] = checked((byte)position.Y);
                entity[23] = checked((byte)position.X);
                if (entity[6] == 0) throw new NotSupportedException("C2 room creature has a zero movement divisor.");
                ushort delay = Math.Max((ushort)1, (ushort)(entity[7] * 50 / entity[6]));
                ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + delay));
                entity[27] |= (expectedLevel == 8 && species == 14 || expectedLevel == 14 && species == 0)
                    ? (byte)3 : (byte)2;
                items.RegisterEntity(actor);
            }
        }
    }

    internal static bool ApplyRandom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
        bool light, ushort requestedTemplate, ref uint random,
        out (ushort Left, ushort Top, ushort Right, ushort Bottom)? bounds)
    {
        bounds = null;
        ushort level = ItemStore.Word(data, 0x0096);
        ushort width = ItemStore.Word(data, 0x0388), height = ItemStore.Word(data, 0x038a);
        string logicalHash = items.LogicalStateSha256();
        bool capturedLevelTwelve = level == 12 && ItemStore.Word(data, 0x3d98 + level * 36) == 12 && ItemStore.Read32(data, 0x4f78) == 0xee87675e &&
            (random == 0x762b929c && items.NextHandle == 0x662a && logicalHash == "d5263c6ee8cb7025ac690b1e13eeb6d93bd94397a15dcd16bcc86599b3647436" ||
             random == 0x4baaefe4 && items.NextHandle == 0x662e && logicalHash == "c6c318c3c8d4bb9366ebff6a356b7016954c4fe3cbba315d23fe1082508f6384" ||
             random == 0x8c6e798b && items.NextHandle == 0x6632 && logicalHash == "b38c08cba8fad6118616506adf968a07a1869e8b40dbbcbec17ed92deb1a841a");
        bool capturedLevelEleven = level == 11 && ItemStore.Word(data, 0x3d98 + level * 36) == 12 &&
            ItemStore.Read32(data, 0x4f74) == 0xee87675e && items.Records.Count == 9 &&
            (random == 0x99a35062 && items.NextHandle == 0x6550 &&
                logicalHash == "3b6b3e4d007dae04e9634c734d78a7ffb5cc72cb3bf7407d939c9ee34a56ee29" ||
             random == 0x7f270524 && items.NextHandle == 0x6554 &&
                logicalHash == "c23936f8856ef06220060cbb6f7d10f1c44ba9ee8d499f22d16fcd20f74edddc");
        bool capturedLevelThirteen = level == 13 && ItemStore.Word(data, 0x3d98 + level * 36) == 13 &&
            ItemStore.Read32(data, 0x4f7c) == 0xee87675e &&
            (random == 0x99a35062 && items.NextHandle == 0x66fc &&
                logicalHash == "20d3651106048844a04d98cc7f6a41257fbb219fd7b9e1db370368e37d98e8e3" ||
             random == 0x7f270524 && items.NextHandle == 0x6700 &&
                logicalHash == "dc4195b62a7fc7b6461b7a0d09d1cdd762fbc4165b846cff4761207be01804d0");
        bool capturedLevelFourteen = level == 14 && ItemStore.Word(data, 0x3d98 + level * 36) == 13 &&
            ItemStore.Read32(data, 0x4f80) == 0xee87675e && random == 0x7f270524 &&
            items.NextHandle == 0x67d6 && logicalHash == "cef482d03a78d4aa84da8c28233c34acb1285266dbca5158d6fe82b5eedce0ab";
        bool capturedLevelSixteen = level == 16 && ItemStore.Word(data, 0x3d98 + level * 36) == 14 &&
            ItemStore.Read32(data, 0x4f88) == 0xee87675e && random == 0x5fd6568c &&
            items.NextHandle == 0x69b4 && items.Records.Count == 9 &&
            logicalHash == "b0798772c3c1ac99763ab39d9acaf75c75e17da85e38471b2bb89a0e518ab7eb";
        bool capturedLevelEighteen = level == 18 && ItemStore.Word(data, 0x3d98 + level * 36) == 15 &&
            ItemStore.Read32(data, 0x4f90) == 0xee87675e && random == 0x5fd6568c &&
            items.NextHandle == 0x6b56 && items.Records.Count == 8 &&
            logicalHash == "42ffca343a8ee29a980bdc1635c2723c3710db5629ac3dba434a549081fde707";
        bool capturedLevelTwenty = level == 20 && ItemStore.Word(data, 0x3d98 + level * 36) == 16 &&
            ItemStore.Read32(data, 0x4f98) == 0xee87675e && random == 0x5fd6568c &&
            items.NextHandle == 0x6d68 && items.Records.Count == 9 &&
            logicalHash == "8f5315cd6925b0bba0915aa98815f08f93204324e1ac814710488030941e668c";
        bool capturedLevelFifteen = level == 15 && ItemStore.Word(data, 0x3d98 + level * 36) == 14 &&
            ItemStore.Read32(data, 0x4f84) == 0xee87675e &&
            (random == 0x99a35062 && items.NextHandle == 0x68c8 &&
                logicalHash == "5a56b1b958714649e538e707f32edfe09674e63af1caacb4e280f17e78819fb6" ||
             random == 0x7f270524 && items.NextHandle == 0x68cc &&
                logicalHash == "9994330bf814974d06bb264d29fc8174d182dc070e10a7bec63d71dde748d4ae");
        bool capturedLevelSixteenRandomRoom = level == 16 && ItemStore.Word(data, 0x3d98 + level * 36) == 14 &&
            ItemStore.Read32(data, 0x4f88) == 0xee87675e && items.Records.Count == 17 &&
            (random == 0x99a35062 && items.NextHandle == 0x69c8 &&
                logicalHash == "8abd9e18d144fad1de53e9492f2f57c6d21e684df9d98437dd8f1e6584705f5d" ||
             random == 0x7f270524 && items.NextHandle == 0x69cc &&
                logicalHash == "a35a2e2780c4c5f5b6c4ba1f421fc843979e60ed49a4d6ebebda59bd20070b0f" ||
             random == 0x4baaefe4 && items.NextHandle == 0x69d0 &&
                logicalHash == "8329ceb7a2fedc7f34c36dba1b7edcb65134df111437e5adf4ca9ca4bbdceebe");
        bool capturedLevelSeventeen = level == 17 && ItemStore.Word(data, 0x3d98 + level * 36) == 15 &&
            ItemStore.Read32(data, 0x4f8c) == 0xee87675e && items.Records.Count == 10 &&
            (random == 0x99a35062 && items.NextHandle == 0x6a76 &&
                logicalHash == "433d713e9190f643636054346cf67ba5b0e7350a46a0fc60a7e64f92e9580e59" ||
             random == 0x7f270524 && items.NextHandle == 0x6a7a &&
                logicalHash == "e3871a0fc09a853f8113b37a0e316cb85ec72ff3d71da7bc0705414435974012");
        bool capturedLevelEighteenRandomRoom = level == 18 && ItemStore.Word(data, 0x3d98 + level * 36) == 15 &&
            ItemStore.Read32(data, 0x4f90) == 0xee87675e && items.Records.Count == 55 &&
            random == 0xaa66a30a && items.NextHandle == 0x6bba &&
            logicalHash == "2beceb9903e3145d8179e57dace320c66c8018ba004099c3bf687049105d0dd5";
        bool capturedLevelNineteenRandomRoom = level == 19 && ItemStore.Word(data, 0x3d98 + level * 36) == 16 &&
            ItemStore.Read32(data, 0x4f94) == 0xee87675e &&
            (random == 0xfb073a28 && items.NextHandle == 0x6c6a && items.Records.Count == 11 &&
                logicalHash == "5b764298e131ec542d643bc48e2e1afc5eb3c4de6db2a7704ba295c0efd2a687" ||
             random == 0xf038812a && items.NextHandle == 0x6c6e && items.Records.Count == 11 &&
                logicalHash == "ec5a56475a7431fbcc374501dce449ba064ca84decd79fe69ba98fb34a1d0ffd" ||
             random == 0xf4eac9c6 && items.NextHandle == 0x6c74 && items.Records.Count == 12 &&
                logicalHash == "9da0a8b371590001115f5e86fa5dadaeacf46810807949a504b5465cdb7f584e");
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 27 || width != Math.Min(64, 24 + level * 8) || height != width ||
            level is >= 21 and <= 27 && (data[0x4fce] != 0 && !((level <= 25 || level == 27) && data[0x4fce] == 1) || ItemStore.Word(data, 0x3d98 + level * 36) != (level + 1) / 2 + 6) ||
            level == 20 && (data[0x4fce] > 1 || ItemStore.Word(data, 0x3d98 + level * 36) != 16) ||
            random != ItemStore.Read32(data, 0x4fca) || objects.Any(pair => pair.Key == 0) ||
            objects.Count != objectHandles.Count ||
            level == 8 && (data[0x4fce] > 1 || ItemStore.Word(data, 0x3d98 + level * 36) != 10) ||
            !(level is 11 or 12 && data[0x4fce] is 0 or 1 && ItemStore.Word(data, 0x3d98 + level * 36) == 12) && (
                level == 11 && !capturedLevelEleven || level == 12 && !capturedLevelTwelve ||
                level == 12 && ItemStore.Word(data, 0x3d98 + level * 36) != 12) ||
            !(data[0x4fce] <= 1 && ItemStore.Word(data, 0x3d98 + level * 36) == 13) &&
            (
                level == 13 && !capturedLevelThirteen || level == 14 && !capturedLevelFourteen ||
                level is 13 or 14 && ItemStore.Word(data, 0x3d98 + level * 36) != 13) ||
            !(data[0x4fce] <= 1 && ItemStore.Word(data, 0x3d98 + level * 36) == 14) &&
            (
            level == 15 && !capturedLevelFifteen || level == 16 && !capturedLevelSixteenRandomRoom ||
                level is 15 or 16 && ItemStore.Word(data, 0x3d98 + level * 36) != 14) ||
            !(data[0x4fce] <= 1 && ItemStore.Word(data, 0x3d98 + level * 36) == 15) &&
            (
            level == 17 && !capturedLevelSeventeen || level == 18 && !capturedLevelEighteenRandomRoom ||
                level is 17 or 18 && ItemStore.Word(data, 0x3d98 + level * 36) != 15) ||
            !(data[0x4fce] <= 1 && ItemStore.Word(data, 0x3d98 + level * 36) == 16) &&
            level == 19 && !capturedLevelNineteenRandomRoom)
            throw new NotSupportedException($"C2 random special-room placement is unrecovered for level {level}, RNG 0x{random:x8}, next handle 0x{items.NextHandle:x4}, logical state {logicalHash}.");

        uint state = random;
        ushort templateIndex = requestedTemplate == ushort.MaxValue
            ? EpisodeTwoSpecialRoomCatalogRules.SelectRandomTemplate(
                ItemStore.Word(data, 0x3d98 + level * 36), ref state)
            : requestedTemplate;
        EpisodeTwoSpecialRoomAsset asset = EpisodeTwoSpecialRoomCatalogRules.Read(
            image.Data(image.Segments[20]), templateIndex);
        ushort templateHandle = items.Allocate(asset.Template.ToArray());
        ushort roomHandle = 0;
        try
        {
            byte[] roomRecord = new byte[asset.Header.Length + asset.Room.Length];
            asset.Header.CopyTo(roomRecord, 0);
            asset.Room.CopyTo(roomRecord, asset.Header.Length);
            roomHandle = items.Allocate(roomRecord);
            MapPosition? selected = EpisodeTwoDungeonRoomRules.TryPlace(
                data.AsSpan(0x0cf2, height * 192), checked((short)width), checked((short)height),
                asset.Header[0], asset.Header[1], ref state);
            if (selected is not MapPosition placed) return false;

            MapPosition origin = new(placed.Y, placed.X);
            ApplyMap(image, data, items, objects, objectHandles, asset, origin, light, ref state);
            byte[] tileData = image.Data(image.Segments[17]);
            byte[] appearances = Enumerable.Range(0, 256).Select(tile => tileData[0xf6 + tile * 4]).ToArray();
            byte[] floorClasses = Enumerable.Range(0, 256).Select(tile => tileData[0xf5 + tile * 4]).ToArray();
            byte CreateTrap(MapPosition point, byte kind)
            {
                int cell = 0x0cf2 + (point.Y * 64 + point.X) * 3;
                byte index = data[cell + 2];
                if (index == 0)
                {
                    bool[] occupied = new bool[256];
                    foreach (byte objectIndex in objects.Keys) occupied[objectIndex] = true;
                    index = MapObjectAllocation.FindFreeSlot(occupied);
                    if (index == 0) throw new NotSupportedException("C2 special-room corridor has no available map-object slot.");
                    byte[] record = items.AllocateMapObject(out ushort handle);
                    objects.Add(index, record);
                    objectHandles.Add(index, handle);
                    ItemStore.Put(data, 0x4a66 + index * 2, handle);
                    data[cell + 2] = index;
                }
                if (!objects.TryGetValue(index, out byte[]? mapObject) || mapObject.Length != 8)
                    throw new InvalidDataException("C2 special-room corridor references an unresolved map object.");
                mapObject[4] = (byte)((mapObject[4] & 0x80) | kind);
                return index;
            }

            EpisodeTwoDungeonPassageRules.Carve(data, appearances, floorClasses, asset.Header,
                asset.Header[1], asset.Header[0], checked((ushort)origin.X), checked((ushort)origin.Y),
                CreateTrap, ref state);
            EpisodeTwoDungeonConnectionRules.Connect(data, appearances, floorClasses, asset.Header, 4,
                asset.Header[1], asset.Header[0], checked((ushort)origin.X), checked((ushort)origin.Y),
                CreateTrap, ref state);
            ushort right = checked((ushort)(origin.X + asset.Header[1]));
            ushort bottom = checked((ushort)(origin.Y + asset.Header[0]));
            bounds = (checked((ushort)origin.X), checked((ushort)origin.Y), right, bottom);
            return true;
        }
        finally
        {
            random = state;
            ItemStore.Put32(data, 0x4fca, random);
            if (roomHandle != 0) items.Free(roomHandle);
            items.Free(templateHandle);
        }
    }

    internal static bool ApplyCapturedRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random,
        ushort expectedLevel, out MapPosition roomOrigin)
        => ApplyRoomDescriptor(image, data, items, objects, objectHandles, ref random, expectedLevel, out roomOrigin, 0);

    static bool ApplyRoomDescriptor(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random,
        ushort expectedLevel, out MapPosition roomOrigin, int roomIndex)
    {
        roomOrigin = default;
        ushort level = ItemStore.Word(data, 0x0096);
        short mapWidth = checked((short)Math.Min(64, 24 + level * 8)), mapHeight = mapWidth;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || expectedLevel is not (3 or 4 or 6 or 8 or 10 or 12 or 14 or 16 or 18 or 19 or 20 or 21 or 22 or 23 or 24 or 26 or 27) || level != expectedLevel || ItemStore.Word(data, 0x0388) != mapWidth ||
            ItemStore.Word(data, 0x038a) != mapHeight || random != ItemStore.Read32(data, 0x4fca))
            throw new NotSupportedException($"C2 special-room application is recovered only for captured descriptors.");

        byte[] worldCode = image.Data(image.Segments[7]);
        int tableOffset = 0x9f + level * 0x24;
        ushort templateIndex = level switch { 3 => 20, 4 or 8 => 8, 6 => 14, 10 => 2, 12 => 18, 14 => 19, 16 => 23, 18 or 20 or 22 or 24 or 27 => 17, 23 => 21, 26 => 16, 19 => 24, 21 => (ushort)(roomIndex == 0 ? 9 : 21), _ => 0 };
        ushort tablePointer = ItemStore.Word(worldCode, tableOffset);
        if (tablePointer == 0 || tablePointer + roomIndex * 0x1b + 0x1d > worldCode.Length ||
            ItemStore.Word(worldCode, tablePointer) != (level == 21 ? 2 : 1) ||
            ItemStore.Word(worldCode, tablePointer + 2 + roomIndex * 0x1b) != templateIndex ||
            (level == 3 && worldCode.AsSpan(tablePointer + 4, 0x19).IndexOfAnyExcept((byte)0) >= 0) ||
            (level == 6 && !worldCode.AsSpan(tablePointer + 16, 11)
                .SequenceEqual(new byte[] { 1, 16, 136, 5, 5, 5, 2, 19, 0, 0, 0 })) ||
            (level == 8 && !worldCode.AsSpan(tablePointer + 16, 11)
                .SequenceEqual(new byte[] { 1, 1, 14, 4, 4, 3, 10, 98, 0, 0, 0 })) ||
            (level == 10 && !worldCode.AsSpan(tablePointer + 16, 11)
                .SequenceEqual(new byte[] { 1, 1, 15, 5, 5, 2, 10, 100, 0, 0, 0 })) ||
            (level == 12 && !worldCode.AsSpan(tablePointer + 2, 0x1b).SequenceEqual(new byte[] { 18, 0, 16, 9, 3, 1, 16, 8, 3, 2, 0xa2, 0, 0xa2, 0, 0, 0, 1, 0, 4, 2, 2, 3, 0, 3, 0, 0, 0 })) ||
            (level == 14 && !worldCode.AsSpan(tablePointer + 2, 0x1b).SequenceEqual(new byte[] { 19, 0, 5, 0, 2, 6, 3, 0, 2, 5, 2, 0, 2, 0, 1, 0, 0, 1, 6, 2, 10, 97, 0, 0, 0, 0, 0 })) ||
            (level == 16 && (
                ItemStore.Word(data, 0x3d98 + level * 36) != 14 ||
                !worldCode.AsSpan(tablePointer + 2, 0x1b).SequenceEqual(new byte[] { 23, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 9, 79, 4, 4, 3, 9, 78, 0, 0, 0, 0, 0 }))) ||
            level == 18 && (ItemStore.Word(data, 0x3d98 + level * 36) != 15 || !worldCode.AsSpan(tablePointer + 2, 0x1b).SequenceEqual(new byte[] { 17, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 16, 132, 3, 0, 7, 2, 23, 0, 0, 0, 0, 0 })) ||
            level == 19 && !worldCode.AsSpan(tablePointer + 2, 0x1b).SequenceEqual(new byte[] { 24, 0, 9, 3, 3, 4, 0, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }) ||
            level == 20 && (ItemStore.Word(data, 0x3d98 + level * 36) != 16 || !worldCode.AsSpan(tablePointer + 2, 0x1b).SequenceEqual(new byte[] { 17, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 16, 133, 3, 0, 7, 2, 24, 0, 0, 0, 0, 0 })))
            throw new NotSupportedException($"C2 level-{expectedLevel} special-room table has unrecovered entries or object state.");

        byte[] catalog = image.Data(image.Segments[20]);
        EpisodeTwoSpecialRoomAsset asset = EpisodeTwoSpecialRoomCatalogRules.Read(catalog, templateIndex);
        if (asset.Template.Length != 0x19 || asset.Header.Length != 12 || asset.Room.Length != asset.Header[0] * asset.Header[1])
            throw new InvalidDataException("C2 special-room catalog entry20 has an invalid room asset.");

        ushort templateHandle = items.Allocate(asset.Template.ToArray());
        byte[] roomRecord = new byte[asset.Header.Length + asset.Room.Length];
        asset.Header.CopyTo(roomRecord, 0);
        asset.Room.CopyTo(roomRecord, asset.Header.Length);
        ushort roomHandle = items.Allocate(roomRecord);
        try
        {
            MapPosition? origin = EpisodeTwoDungeonRoomRules.TryPlace(data.AsSpan(0x0cf2, mapHeight * 192), mapWidth, mapHeight,
                asset.Header[0], asset.Header[1], ref random);
            if (origin is not MapPosition placed) return false;

            roomOrigin = new(placed.Y, placed.X);
            ApplyMap(image, data, items, objects, objectHandles, asset, roomOrigin, expectedLevel != 16, ref random);
            byte[] tileData = image.Data(image.Segments[17]);
            byte[] appearances = Enumerable.Range(0, 256).Select(tile => tileData[0xf6 + tile * 4]).ToArray();
            byte[] floorClasses = Enumerable.Range(0, 256).Select(tile => tileData[0xf5 + tile * 4]).ToArray();
            byte CreateTrap(MapPosition point, byte kind)
            {
                int cell = Cell(point);
                byte index = data[cell + 2];
                if (index == 0)
                {
                    index = AllocateObject();
                    data[cell + 2] = index;
                }
                objects[index][4] = (byte)((objects[index][4] & 0x80) | kind);
                return index;
            }

            EpisodeTwoDungeonPassageRules.Carve(data, appearances, floorClasses, asset.Header,
                asset.Header[1], asset.Header[0], checked((ushort)roomOrigin.X), checked((ushort)roomOrigin.Y),
                CreateTrap, ref random);
            EpisodeTwoDungeonConnectionRules.Connect(data, appearances, floorClasses, asset.Header, 4,
                asset.Header[1], asset.Header[0], checked((ushort)roomOrigin.X), checked((ushort)roomOrigin.Y),
                CreateTrap, ref random);
            return true;
        }
        finally
        {
            ItemStore.Put32(data, 0x4fca, random);
            items.Free(roomHandle);
            items.Free(templateHandle);
        }

        int Cell(MapPosition point)
        {
            if ((uint)point.X >= mapWidth || (uint)point.Y >= mapHeight)
                throw new NotSupportedException("C2 special-room operation leaves the captured map.");
            return 0x0cf2 + (point.Y * 64 + point.X) * 3;
        }

        byte AllocateObject()
        {
            bool[] occupied = new bool[256];
            foreach (byte existingId in objects.Keys) occupied[existingId] = true;
            byte objectId = MapObjectAllocation.FindFreeSlot(occupied);
            if (objectId == 0) throw new NotSupportedException("C2 special-room map-object slots are exhausted.");
            byte[] record = items.AllocateMapObject(out ushort handle);
            objects.Add(objectId, record);
            objectHandles.Add(objectId, handle);
            ItemStore.Put(data, 0x4a66 + objectId * 2, handle);
            return objectId;
        }
    }

    internal static void ApplyMap(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
        EpisodeTwoSpecialRoomAsset room, MapPosition origin, bool light, ref uint random)
    {
        ushort width = ItemStore.Word(data, 0x0388), height = ItemStore.Word(data, 0x038a);
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || room.Template.Length != 0x19 || room.Header.Length != 12 ||
            room.Room.Length != room.Header[0] * room.Header[1] || origin.X < 0 || origin.Y < 0 ||
            origin.X + room.Header[1] > width || origin.Y + room.Header[0] > height)
            throw new NotSupportedException("C2 special-room map application is outside the recovered native bounds.");

        byte[] visibility = image.Data(image.Segments[17]);
        var decorations = new List<(int X, int Y, byte Tile, ushort Value)>();
        for (int index = 0; index < 4; index++)
        {
            int entry = 1 + index * 6;
            if (room.Template[entry] == 0xff) continue;
            byte type = room.Template[entry + 3];
            ushort value = ItemStore.Word(room.Template, entry + 4);
            if (type != 0 || value is not (0 or 0x16 or 0x17 or 0xff))
                throw new NotSupportedException("C2 special-room decoration type/value is not recovered.");
            byte tile = room.Template[entry + 2];
            int x = origin.X + room.Template[entry + 1], y = origin.Y + room.Template[entry];
            int cell = Cell(x, y);
            byte existing = data[cell + 2];
            if (value != 0 && existing != 0 &&
                (!objects.TryGetValue(existing, out byte[]? record) || record.Length != 8 ||
                 !objectHandles.TryGetValue(existing, out ushort handle) ||
                 handle != ItemStore.Word(data, 0x4a66 + existing * 2) ||
                 !record.AsSpan().SequenceEqual(items.Record(handle))))
                throw new InvalidDataException("C2 special-room decoration has an unresolved map object.");
            if (value == 0xff)
            {
                int category = visibility[0xf7 + tile * 4];
                int maximumDepth = category switch
                {
                    5 => 0x17,
                    9 => 0x1b,
                    _ => throw new NotSupportedException("C2 random special-room decoration has an unrecovered tile category.")
                };
                ushort depth = ItemStore.Word(data, 0x3d98 + ItemStore.Word(data, 0x0096) * 36);
                ushort bound = checked((ushort)(Math.Min(depth, maximumDepth) - 1));
                RandomStep draw = EpisodeTwoRandomRules.Next(random, bound);
                random = draw.State;
                value = checked((ushort)(draw.Value + 1));
            }
            decorations.Add((x, y, tile, value));
        }

        int cursor = 0;
        for (int y = 0; y < room.Header[0]; y++)
        for (int x = 0; x < room.Header[1]; x++)
        {
            int cell = 0x0cf2 + ((origin.Y + y) * 64 + origin.X + x) * 3;
            byte tile = room.Room[cursor++];
            if (light)
            {
                byte tileFlags = visibility[0xf5 + tile * 4];
                if ((tileFlags & 0x7f) == 2 || (tileFlags & 0x80) != 0) data[cell + 1] |= 0x0c;
            }
            if (tile != 0) data[cell + 1] |= 0x20;
            data[cell] = tile;
        }

        foreach ((int x, int y, byte tile, ushort value) in decorations)
        {
            int cell = Cell(x, y);
            data[cell] = tile;
            if (value == 0) continue;
            // Native 1038:22ee replaces the index and strands the previous record.
            // Keep its links and overwrite only the decoration word.
            byte objectIndex = data[cell + 2];
            if (objectIndex == 0) objectIndex = AllocateObject();
            data[cell + 1] |= 1;
            if (data[cell] == 0x22) data[cell + 1] |= 0x10;
            data[cell + 2] = objectIndex;
            ItemStore.Put(objects[objectIndex], 4, value);
            ItemStore.Put(items.Record(objectHandles[objectIndex]), 4, value);
        }

        int Cell(int x, int y)
        {
            if ((uint)x >= width || (uint)y >= height)
                throw new NotSupportedException("C2 special-room decoration leaves the recovered map.");
            return 0x0cf2 + (y * 64 + x) * 3;
        }

        byte AllocateObject()
        {
            bool[] occupied = new bool[256];
            foreach (byte existingId in objects.Keys) occupied[existingId] = true;
            byte objectId = MapObjectAllocation.FindFreeSlot(occupied);
            if (objectId == 0) throw new NotSupportedException("C2 special-room map-object slots are exhausted.");
            byte[] record = items.AllocateMapObject(out ushort handle);
            objects.Add(objectId, record);
            objectHandles.Add(objectId, handle);
            ItemStore.Put(data, 0x4a66 + objectId * 2, handle);
            return objectId;
        }
    }
}
