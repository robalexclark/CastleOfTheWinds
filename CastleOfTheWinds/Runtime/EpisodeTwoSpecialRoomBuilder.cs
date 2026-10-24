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

    public static bool ApplyLevelFour(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        if (!ApplyCapturedRoom(image, data, items, objects, objectHandles, ref random, 4, out MapPosition origin))
            return false;
        ushort level = ItemStore.Word(data, 0x0096);
        byte[] worldCode = image.Data(image.Segments[7]);
        ushort tablePointer = ItemStore.Word(worldCode, 0x9f + level * 0x24);
        if (tablePointer == 0 || ItemStore.Word(worldCode, tablePointer) != 1 ||
            ItemStore.Word(worldCode, tablePointer + 2) != 8 || ItemStore.Word(data, 0x4d66) != 0)
            throw new NotSupportedException("C2 level-four special-room spawn table variant is not recovered.");
        ReadOnlySpan<byte> row = worldCode.AsSpan(tablePointer + 2, 0x1b);
        if (row[14] != 6 || row[15] != 3 || row[16] != 29 ||
            row[19] != 3 || row[20] != 3 || row[21] != 30 || row[24] != 4 || row[25] != 4 || row[26] != 4)
            throw new NotSupportedException("C2 level-four special-room creature or stair fields are not recovered.");

        byte[] definitions = image.Data(image.Segments[16]);
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        byte[] tileData = image.Data(image.Segments[17]);
        ushort depth = ItemStore.Word(data, 0x3d98 + level * 0x24);
        int left = origin.X, top = origin.Y;
        int right = left + 7, bottom = top + 7;
        uint state = random;
        try
        {
            SpawnGroup(row[15], row[16], row[14]);
            SpawnGroup(row[20], row[21], row[19]);
            int connection = 0x3da2 + level * 36 + row[24] * 4;
            data[connection] = checked((byte)(origin.Y + row[25]));
            data[connection + 1] = checked((byte)(origin.X + row[26]));
        }
        finally { random = state; ItemStore.Put32(data, 0x4fca, random); }
        return true;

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
                int pointer = ItemStore.Word(definitions, 0x11b8 + species * 2);
                if (pointer == 0 || pointer + 34 > definitions.Length || definitions[pointer + 1] != species)
                    throw new NotSupportedException("C2 level-four special-room creature template is not recovered.");
                int length = 34 + definitions[pointer + 18] * 4;
                if (pointer + length > definitions.Length) throw new InvalidDataException("C2 room creature template is truncated.");
                ushort actor = EntityCreationRules.Create(definitions.AsSpan(pointer, length), group, depth,
                    ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0x00a8), ItemStore.Read32(data, 0x3d0a),
                    itemDefinitions, ref state, items.Allocate, items.CreateContainer,
                    (container, child) => items.Append(container, child, false), items.Free,
                    randomStep: EpisodeTwoRandomRules.Next);
                if (actor == 0) continue;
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
                    byte[] record = new byte[8];
                    ushort handle = items.Allocate(record);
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
                entity[27] |= 2;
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
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 5 || width != 24 + level * 8 || height != width ||
            random != ItemStore.Read32(data, 0x4fca) || objects.Any(pair => pair.Key == 0) ||
            objects.Count != objectHandles.Count)
            throw new NotSupportedException("C2 random special-room placement requires a recovered level3–5 world and synchronized allocator state.");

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
            ApplyMap(image, data, items, objects, objectHandles, asset, origin, light);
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
                    byte[] record = new byte[8];
                    ushort handle = items.Allocate(record);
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

    static bool ApplyCapturedRoom(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random,
        ushort expectedLevel, out MapPosition roomOrigin)
    {
        roomOrigin = default;
        ushort level = ItemStore.Word(data, 0x0096);
        short mapWidth = checked((short)(24 + level * 8)), mapHeight = mapWidth;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level != expectedLevel || ItemStore.Word(data, 0x0388) != mapWidth ||
            ItemStore.Word(data, 0x038a) != mapHeight || random != ItemStore.Read32(data, 0x4fca))
            throw new NotSupportedException($"C2 special-room application is recovered only for the captured level-{expectedLevel} descriptor.");

        byte[] worldCode = image.Data(image.Segments[7]);
        int tableOffset = 0x9f + level * 0x24;
        ushort templateIndex = level == 3 ? (ushort)20 : (ushort)8;
        ushort tablePointer = ItemStore.Word(worldCode, tableOffset);
        if (tablePointer == 0 || tablePointer + 0x1d > worldCode.Length ||
            ItemStore.Word(worldCode, tablePointer) != 1 || ItemStore.Word(worldCode, tablePointer + 2) != templateIndex ||
            (level == 3 && worldCode.AsSpan(tablePointer + 4, 0x19).IndexOfAnyExcept((byte)0) >= 0))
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
            ApplyMap(image, data, items, objects, objectHandles, asset, roomOrigin, true);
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
            byte[] record = new byte[8];
            ushort handle = items.Allocate(record);
            objects.Add(objectId, record);
            objectHandles.Add(objectId, handle);
            ItemStore.Put(data, 0x4a66 + objectId * 2, handle);
            return objectId;
        }
    }

    internal static void ApplyMap(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles,
        EpisodeTwoSpecialRoomAsset room, MapPosition origin, bool light)
    {
        ushort width = ItemStore.Word(data, 0x0388), height = ItemStore.Word(data, 0x038a);
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || room.Template.Length != 0x19 || room.Header.Length != 12 ||
            room.Room.Length != room.Header[0] * room.Header[1] || origin.X < 0 || origin.Y < 0 ||
            origin.X + room.Header[1] > width || origin.Y + room.Header[0] > height)
            throw new NotSupportedException("C2 special-room map application is outside the recovered native bounds.");

        for (int index = 0; index < 4; index++)
        {
            int entry = 1 + index * 6;
            if (room.Template[entry] == 0xff) continue;
            byte type = room.Template[entry + 3];
            ushort value = ItemStore.Word(room.Template, entry + 4);
            if (type != 0 || value is not (0 or 0x16))
                throw new NotSupportedException("C2 special-room decoration type/value is not recovered.");
            int cell = Cell(origin.X + room.Template[entry + 1], origin.Y + room.Template[entry]);
            if (value != 0 && data[cell + 2] != 0)
                throw new NotSupportedException("C2 special-room decoration over an existing map object is not recovered.");
        }

        byte[] visibility = image.Data(image.Segments[17]);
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

        for (int index = 0; index < 4; index++)
        {
            int entry = 1 + index * 6;
            if (room.Template[entry] == 0xff) continue;
            ushort value = ItemStore.Word(room.Template, entry + 4);
            int y = origin.Y + room.Template[entry], x = origin.X + room.Template[entry + 1];
            int cell = Cell(x, y);
            data[cell] = room.Template[entry + 2];
            if (value == 0) continue;
            byte objectIndex = AllocateObject();
            data[cell + 1] |= 1;
            if (data[cell] == 0x22) data[cell + 1] |= 0x10;
            data[cell + 2] = objectIndex;
            ItemStore.Put(objects[objectIndex], 4, value);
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
            byte[] record = new byte[8];
            ushort handle = items.Allocate(record);
            objects.Add(objectId, record);
            objectHandles.Add(objectId, handle);
            ItemStore.Put(data, 0x4a66 + objectId * 2, handle);
            return objectId;
        }
    }
}
