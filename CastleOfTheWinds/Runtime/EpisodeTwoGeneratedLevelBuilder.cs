using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoGeneratedLevelBuilder
{
    public static RecoveredEpisodeTwoStartWorld Create(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, uint seed)
    {
        byte[] data = world.Player.Data;
        ushort level = ItemStore.Word(data, 0x0096);
        ushort width = ItemStore.Word(data, 0x0388), height = ItemStore.Word(data, 0x038a);
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 5 || width != 24 + level * 8 || height != width ||
            world.MapObjects.Count != 0 || world.ObjectHandles.Count != 0 ||
            data.AsSpan(0x0cf2, 0x3000).ContainsAnyExcept((byte)0) ||
            data.AsSpan(0x4a66, 512).ContainsAnyExcept((byte)0))
            throw new NotSupportedException("C2 generated construction is recovered only for empty-map levels three through five.");

        byte[] worldCode = image.Data(image.Segments[7]);
        byte[] terrain = image.Data(image.Segments[17]);
        byte[] appearances = Enumerable.Range(0, 256).Select(tile => terrain[0xf6 + tile * 4]).ToArray();
        byte[] floorClasses = Enumerable.Range(0, 256).Select(tile => terrain[0xf5 + tile * 4]).ToArray();
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        if (ItemStore.Word(data, 0x0ce0) == 0) ItemStore.Put(data, 0x0ce0, 1);
        data[0x4fcf] |= 0x80;
        ItemStore.Put32(data, 0x4f48 + level * 4, seed);
        uint random = seed;
        ItemStore.Put32(data, 0x4fca, random);

        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(random, bound);
            random = step.State;
            return step.Value;
        }

        byte CreateTrap(MapPosition point, byte kind)
        {
            int cell = 0x0cf2 + (point.Y * 64 + point.X) * 3;
            byte index = data[cell + 2];
            if (index == 0)
            {
                index = AllocateObject();
                data[cell + 2] = index;
            }
            if (!objects.TryGetValue(index, out byte[]? record))
                throw new InvalidDataException("C2 generated corridor trap references an unresolved map object.");
            record[4] = (byte)((record[4] & 0x80) | kind);
            return index;
        }

        byte AllocateObject()
        {
            bool[] occupied = new bool[256];
            foreach (byte index in objects.Keys) occupied[index] = true;
            byte objectIndex = MapObjectAllocation.FindFreeSlot(occupied);
            if (objectIndex == 0) throw new NotSupportedException("C2 generated map-object slots are exhausted.");
            byte[] record = new byte[8];
            ushort handle = items.Allocate(record);
            objects.Add(objectIndex, record);
            handles.Add(objectIndex, handle);
            ItemStore.Put(data, 0x4a66 + objectIndex * 2, handle);
            return objectIndex;
        }

        ushort depth = ItemStore.Word(data, 0x3d98 + level * 36);
        int roomCount = Next(10) + 10;
        int lightChance = Math.Max(0, (11 - depth) * 10);
        short originY = checked((short)(width / 3 + Next((ushort)(width / 3))));
        short originX = checked((short)(height / 3 + Next((ushort)(height / 3))));
        short roomHeight = (short)(Next(10) + 4), roomWidth = (short)(Next(10) + 4);
        Carve(originX, originY, roomWidth, roomHeight);
        if (Next(100) < lightChance) Light(originX, originY, roomWidth, roomHeight);
        bool eastWest = Math.Abs(width / 2 - originX) < Math.Abs(height / 2 - originY);
        EpisodeTwoDungeonConnectionRules.Connect(data, appearances, floorClasses, [], eastWest ? (ushort)2 : (ushort)0,
            (ushort)roomWidth, (ushort)roomHeight, (ushort)originX, (ushort)originY, CreateTrap, ref random);
        EpisodeTwoDungeonConnectionRules.Connect(data, appearances, floorClasses, [], eastWest ? (ushort)6 : (ushort)4,
            (ushort)roomWidth, (ushort)roomHeight, (ushort)originX, (ushort)originY, CreateTrap, ref random);

        ushort baseRoom = ItemStore.Word(worldCode, 0x9f + level * 0x24);
        if (baseRoom != 0)
        {
            ItemStore.Put32(data, 0x4fca, random);
            bool applied = level switch
            {
                3 => EpisodeTwoSpecialRoomBuilder.Apply(image, data, items, objects, handles, ref random),
                4 => EpisodeTwoSpecialRoomBuilder.ApplyLevelFour(image, data, items, objects, handles, ref random),
                _ => throw new NotSupportedException("C2 level-five base special-room construction is not recovered.")
            };
            if (!applied) throw new NotSupportedException("C2 generated base special room has no recovered placement.");
        }

        int room = 1;
        while (room < roomCount)
        {
            ushort roomKind = Next(10);
            if (roomKind == 0)
            {
                bool light = Next(100) < lightChance;
                ItemStore.Put32(data, 0x4fca, random);
                EpisodeTwoSpecialRoomBuilder.ApplyRandom(image, data, items, objects, handles,
                    light, ushort.MaxValue, ref random, out _);
            }
            else
            {
                roomWidth = (short)(Next(8) + 4);
                roomHeight = (short)(Next(8) + 4);
                MapPosition? placed = EpisodeTwoDungeonRoomRules.TryPlace(data.AsSpan(0x0cf2, height * 192),
                    (short)width, (short)height, roomWidth, roomHeight, ref random);
                if (placed is null)
                {
                    roomCount--;
                    room--;
                }
                else
                {
                    originX = placed.Value.X; originY = placed.Value.Y;
                    Carve(originY, originX, roomHeight, roomWidth);
                    if (Next(100) < lightChance) Light(originY, originX, roomHeight, roomWidth);
                    EpisodeTwoDungeonPassageRules.Carve(data, appearances, floorClasses, [],
                        (ushort)roomHeight, (ushort)roomWidth, (ushort)originY, (ushort)originX, CreateTrap, ref random);
                    EpisodeTwoDungeonConnectionRules.Connect(data, appearances, floorClasses, [], 4,
                        (ushort)roomHeight, (ushort)roomWidth, (ushort)originY, (ushort)originX, CreateTrap, ref random);
                }
            }
            room++;
        }

        MapPosition FirstStair()
        {
            return EpisodeTwoDungeonFloorPlacementRules.Find(data, 0, ResolveObject, ref random)
                ?? throw new NotSupportedException("C2 generated dungeon has no available stair floor.");
        }
        bool Visible(MapPosition from, MapPosition to) => VisibilityRules.HasLineOfSight(from, to, point =>
            {
                byte tile = data[0x0cf2 + (point.X * 64 + point.Y) * 3];
                return (terrain[0xf6 + tile * 4] & 0x40) == 0;
            });
        void Stair(MapPosition point, byte tile, int connection)
        {
            data[0x0cf2 + (point.X * 64 + point.Y) * 3] = tile;
            int entry = 0x3da2 + level * 36 + connection * 4;
            data[entry] = checked((byte)point.X);
            data[entry + 1] = checked((byte)point.Y);
        }

        MapPosition up = FirstStair();
        Stair(up, 18, 0);
        if (level > 3)
        {
            MapPosition other;
            do { other = FirstStair(); } while (Visible(other, up));
            Stair(other, 18, 1);
        }
        if (level != 27)
        {
            MapPosition down = FirstStair();
            Stair(down, 19, 2);
            MapPosition other;
            do { other = FirstStair(); } while (Visible(other, down));
            Stair(other, 19, 3);
        }

        ItemStore.Put32(data, 0x4fca, random);
        EpisodeTwoDungeonContainerPopulationBuilder.Populate(image, data, items, objects, handles, ref random);
        ItemStore.Put32(data, 0x4fca, random);
        EpisodeTwoDungeonItemPopulationBuilder.Populate(image, data, items, objects, handles, ref random);
        ItemStore.Put32(data, 0x4fca, random);
        EpisodeTwoDungeonTrapPopulationBuilder.Populate(image, data, items, objects, handles, ref random);
        data[0x4fcf] &= 0x7f;
        ItemStore.Put32(data, 0x4fca, random);
        return world with { Width = (short)width, Height = (short)height, MapObjects = objects, ObjectHandles = handles };

        void Carve(short x, short y, short w, short h)
            => EpisodeTwoDungeonRoomRules.Carve(data.AsSpan(0x0cf2, height * 192), (short)width, (short)height,
                new(x, y), w, h);
        void Light(short x, short y, short w, short h)
            => EpisodeTwoDungeonRoomRules.Light(data.AsSpan(0x0cf2, height * 192), (short)width, (short)height,
                new(x, y), w, h);
        MapObjectRecord ResolveObject(byte index)
        {
            if (!objects.TryGetValue(index, out byte[]? record))
                throw new InvalidDataException("C2 generated floor selector references an unresolved map object.");
            return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6));
        }
    }
}
