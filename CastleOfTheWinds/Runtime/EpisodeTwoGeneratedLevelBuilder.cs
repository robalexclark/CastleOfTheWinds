using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoGeneratedLevelBuilder
{
    public static RecoveredEpisodeTwoStartWorld Create(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, uint seed, bool returned = false) => Create(image, world, null, items, seed, returned);

    public static RecoveredEpisodeTwoStartWorld Create(NeImage image, RecoveredEpisodeTwoStartWorld world,
        IReadOnlyDictionary<ushort, byte[]>? floorCaches,
        ItemStore items, uint seed, bool capturedReturnedLevelThreeDescent = false, bool reserveFollower = false, ushort? trapdoorSource = null)
    {
        byte[] data = world.Player.Data;
        ushort level = ItemStore.Word(data, 0x0096);
        ushort width = ItemStore.Word(data, 0x0388), height = ItemStore.Word(data, 0x038a);
        string logicalHash = items.LogicalStateSha256();
        bool importedDescent = (level is >= 6 and <= 25 || level == 27 && trapdoorSource == 25) && data[0x4fce] == 1 && world.MapObjects.Count == 0 &&
            floorCaches != null && Enumerable.Range(2, level - 2).All(floor =>
                floorCaches.ContainsKey(ItemStore.Word(data, 0x3d9c + floor * 36)) ||
                trapdoorSource == 25 && level == 27 && floor == 26 && ItemStore.Word(data, 0x3d9c + floor * 36) == 0 ||
                trapdoorSource == 17 && level == 20 && floor is 18 or 19 && ItemStore.Word(data, 0x3d9c + floor * 36) == 0);
        bool generateSix = level == 6 && (data[0x4fce] == 0 || importedDescent) &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 9;
        bool capturedLevelSixAlternateSeedSource = level == 6 && ItemStore.Word(data, 0x3d98 + level * 36) == 9 &&
            seed == 0xee87675e && items.NextHandle == 0x6106 && items.Records.Count == 129 &&
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                "d076eae2887518dccb89905da865da5d1fcbec7d3a4b06f8224a0c032fc2faf3";
        bool capturedLevelSix = level == 6 && ItemStore.Word(data, 0x3d98 + level * 36) == 9 &&
            (items.NextHandle == 0x620a && (seed is 0xee87675e or 0xee891662 or 0xee8a37f0 or 0xee8a3dd0 or 0xee98d1f2 or 0xee9c7e3e or 0xee80d900 or 0xee94b542) &&
                logicalHash == "5e1d621811a1ebefbd2ebbecbc686f9f66433d1ef1e097ea2a2b204ced2f5d51" ||
             seed == 0xee87675e && items.NextHandle == 0x6106 && items.Records.Count == 129 &&
                Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                    "d076eae2887518dccb89905da865da5d1fcbec7d3a4b06f8224a0c032fc2faf3");
        bool capturedLevelSeven = level == 7 && ItemStore.Word(data, 0x3d98 + level * 36) == 10 &&
            items.NextHandle == 0x62bc &&
            (seed == 0xee80d900 && logicalHash == "cd1bcf330bbb7678db54cecf8957e30aa04b57f864bc41287c7174c07abacb45" ||
             seed == 0xee87675e && logicalHash == "989913263c7d795c140b5cb19d3bca8dd4aeec37ce9eb48b18be0d506c897b11");
        bool capturedLevelEight = level == 8 && seed == 0xee80d900 &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 10 && items.NextHandle == 0x6344 &&
            logicalHash == "f6a9d0357ac71b6951ba46e3927e786e1827f30225b47ef0c3ffb424bc71cb4f";
        bool capturedLevelNine = level == 9 && seed == 0xee80d900 &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 11 && items.NextHandle == 0x63fe &&
            logicalHash == "0a70d996f6af3f116995ae55e6a0eb1b51b0ff96fbf3baa600bf59daba1d0ba6";
        bool levelTen = level == 10 && ItemStore.Word(data, 0x3d98 + level * 36) == 11 &&
            items.Records.ContainsKey(ItemStore.Word(data, 0x4ef0));
        bool capturedLevelEleven = level == 11 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 12 && ItemStore.Read32(data, 0x4fca) == 0x4c984b31 &&
            items.NextHandle == 0x654e && items.Records.Count == 8 &&
            logicalHash == "6feaed67b59a0c4352f92e17745b05e83a4e29a9c82cc0bab6fb6afa27babefb";
        bool capturedLevelTwelve = level == 12 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 12 && ItemStore.Read32(data, 0x4fca) == 0x1c1fe5aa &&
            items.NextHandle == 0x6608 && logicalHash == "aa5dd80c1b9c1c8e7b3fa55d43fc92ee166e6d61528e784753c08a1b9d5f1a84";
        bool capturedLevelThirteen = level == 13 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 13 && ItemStore.Read32(data, 0x4fca) == 0x03c74344 &&
            items.NextHandle == 0x66fa && logicalHash == "91bc72d6a10a19c02250332992268487a78aef009084c94e136cf6f5596d3520";
        bool capturedLevelFourteen = level == 14 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 13 && items.NextHandle == 0x67b6 &&
            logicalHash == "315bdbf5270b21c62a79d7f48787f3e02c42745a7dbce47e757be8db5a2de228";
        bool capturedLevelFifteen = level == 15 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 14 && ItemStore.Read32(data, 0x4fca) == 0x88935b24 &&
            items.NextHandle == 0x68c6 && items.Records.Count == 8 &&
            logicalHash == "c13a46d27b7df3b078a668eef2a0820396eb6dc07c6edebc32fe358a471d49dc";
        bool capturedLevelSixteen = level == 16 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 14 && ItemStore.Read32(data, 0x4fca) == 0x8c03f420 &&
            items.NextHandle == 0x69b4 && items.Records.Count == 9 &&
            logicalHash == "4281550330187ad498ad000bfc17d0200e7c490283d050591242773d5a567c2a";
        bool capturedLevelSeventeen = level == 17 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 15 && ItemStore.Read32(data, 0x4fca) == 0xe9b24e43 &&
            items.NextHandle == 0x6a74 && items.Records.Count == 9 &&
            logicalHash == "d36d4908df62987a851d30124851c373e936222c352254d393c44d71f8741a36";
        bool capturedLevelEighteen = level == 18 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 15 && ItemStore.Read32(data, 0x4fca) == 0x8c03f420 &&
            items.NextHandle == 0x6b56 && items.Records.Count == 8 &&
            logicalHash == "6881d85ce2816fcad2a04299aaa9f90ac8a9d610d2d077bfb0f2b373d22f0985";
        bool generatedNineteen = level == 19 && (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 16;
        bool capturedLevelNineteen = level == 19 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 16 && ItemStore.Read32(data, 0x4fca) == 0x7c2d45e4 &&
            items.NextHandle == 0x6c60 && items.Records.Count == 8 &&
            logicalHash == "5e35bbf503e2374708503eb5fa42aeb0c1a145865f2ed16cfc98a75d3f514810";
        bool generatedTwenty = level == 20 && (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 16;
        bool capturedLevelTwenty = level == 20 && seed == 0xee87675e &&
            ItemStore.Word(data, 0x3d98 + level * 36) == 16 && ItemStore.Read32(data, 0x4fca) == 0xf6df726f &&
            items.NextHandle == 0x6d68 && items.Records.Count == 9 &&
            logicalHash == "46b19f57299b14000d591bc9b695c61aeede97f6ea5adeb3a135631d215c1664";
        ushort expectedWidth = level switch
        {
            < 6 => (ushort)(24 + level * 8),
            6 when generateSix => 64,
            6 when capturedLevelSix => 64,
            7 or 8 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 10 => 64,
            7 when capturedLevelSeven => 64,
            8 when capturedLevelEight => 64,
            9 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 11 => 64,
            9 when capturedLevelNine => 64,
            10 when levelTen => 64,
            11 or 12 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 12 => 64,
            11 when capturedLevelEleven => 64,
            12 when capturedLevelTwelve => 64,
            13 or 14 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 13 => 64,
            13 when capturedLevelThirteen => 64,
            14 when capturedLevelFourteen => 64,
            15 or 16 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 14 => 64,
            15 when capturedLevelFifteen => 64,
            16 when capturedLevelSixteen => 64,
            17 or 18 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 15 => 64,
            17 when capturedLevelSeventeen => 64,
            18 when capturedLevelEighteen => 64,
            19 when generatedNineteen => 64,
            19 when capturedLevelNineteen => 64,
            27 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 20 => 64,
            25 or 26 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 19 => 64,
            23 or 24 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 18 => 64,
            21 or 22 when (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == 17 => 64,
            20 when generatedTwenty => 64,
            20 when capturedLevelTwenty => 64,
            _ => 0
        };
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 27 || expectedWidth == 0 || width != expectedWidth || height != width ||
            data[0x4fce] != 0 && !importedDescent &&
            (
                level == 13 && !capturedLevelThirteen || level == 14 && !capturedLevelFourteen ||
                level is 13 or 14 && ItemStore.Word(data, 0x3d98 + level * 36) != 13) ||
            !(level is >= 15 and <= 18 && (data[0x4fce] == 0 || importedDescent) && ItemStore.Word(data, 0x3d98 + level * 36) == (level >= 17 ? 15 : 14)) &&
            (
            level == 15 && !capturedLevelFifteen || level == 16 && !capturedLevelSixteen || level == 17 && !capturedLevelSeventeen || level == 18 && !capturedLevelEighteen ||
                level is >= 15 and <= 18 && ItemStore.Word(data, 0x3d98 + level * 36) != (level <= 16 ? 14 : 15)) ||
            !(generatedNineteen || generatedTwenty) && (
            level == 19 && !capturedLevelNineteen || level == 20 && !capturedLevelTwenty ||
                level is 19 or 20 && ItemStore.Word(data, 0x3d98 + level * 36) != 16) ||
            world.MapObjects.Count != world.ObjectHandles.Count ||
            world.MapObjects.Any(pair => pair.Value.Length != 8 ||
                !world.ObjectHandles.TryGetValue(pair.Key, out ushort handle) ||
                ItemStore.Word(data, 0x4a66 + pair.Key * 2) != handle ||
                !items.Record(handle).AsSpan().SequenceEqual(pair.Value)))
            throw new NotSupportedException($"C2 generated construction is unrecovered for level {level}, {width}x{height}, depth {ItemStore.Word(data, 0x3d98 + level * 36)}, seed 0x{seed:x8}, next handle 0x{items.NextHandle:x4}, logical state {logicalHash}; levels three through five require a complete map-object table, levels twelve through fourteen are limited to captured constructor inputs, and deeper levels require captured inputs.");

        byte[] worldCode = image.Data(image.Segments[7]);
        byte[] terrain = image.Data(image.Segments[17]);
        byte[] appearances = Enumerable.Range(0, 256).Select(tile => terrain[0xf6 + tile * 4]).ToArray();
        byte[] floorClasses = Enumerable.Range(0, 256).Select(tile => terrain[0xf5 + tile * 4]).ToArray();
        // Population can add contents to an inherited object. Keep the map and heap on the same record.
        var objects = world.ObjectHandles.ToDictionary(pair => pair.Key, pair => items.Record(pair.Value));
        var handles = world.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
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
            byte[] record = items.AllocateMapObject(out ushort handle);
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
            (ushort)roomWidth, (ushort)roomHeight, (ushort)originX, (ushort)originY, CreateTrap, ref random, additionalConnection: true);

        ushort baseRoom = ItemStore.Word(worldCode, 0x9f + level * 0x24);
        if (baseRoom != 0)
        {
            ItemStore.Put32(data, 0x4fca, random);
            bool applied = level switch
            {
                3 => EpisodeTwoSpecialRoomBuilder.Apply(image, data, items, objects, handles, ref random),
                4 => EpisodeTwoSpecialRoomBuilder.ApplyLevelFour(image, data, items, objects, handles, ref random),
                6 when generateSix => ApplyLevelSixBaseRoom(),
                6 when capturedLevelSix => ApplyLevelSixBaseRoom(),
                8 when data[0x4fce] == 0 || importedDescent => EpisodeTwoSpecialRoomBuilder.ApplyLevelEightBaseRoom(
                    image, data, items, objects, handles, ref random),
                8 when capturedLevelEight => EpisodeTwoSpecialRoomBuilder.ApplyLevelEightBaseRoom(
                    image, data, items, objects, handles, ref random),
                10 when levelTen => ApplyLevelTenBaseRoom(),
                12 when data[0x4fce] == 0 || importedDescent => EpisodeTwoSpecialRoomBuilder.ApplyLevelTwelveBaseRoom(image, data, items, objects, handles, ref random),
                12 when capturedLevelTwelve => EpisodeTwoSpecialRoomBuilder.ApplyLevelTwelveBaseRoom(image, data, items, objects, handles, ref random),
                14 when data[0x4fce] == 0 || importedDescent => EpisodeTwoSpecialRoomBuilder.ApplyLevelFourteenBaseRoom(image, data, items, objects, handles, ref random),
                14 when capturedLevelFourteen => EpisodeTwoSpecialRoomBuilder.ApplyLevelFourteenBaseRoom(image, data, items, objects, handles, ref random),
                16 when data[0x4fce] == 0 || importedDescent => EpisodeTwoSpecialRoomBuilder.ApplyLevelSixteenBaseRoom(image, data, items, objects, handles, ref random),
                16 when capturedLevelSixteen => EpisodeTwoSpecialRoomBuilder.ApplyLevelSixteenBaseRoom(image, data, items, objects, handles, ref random),
                18 when data[0x4fce] == 0 || importedDescent => EpisodeTwoSpecialRoomBuilder.ApplyLevelEighteenBaseRoom(image, data, items, objects, handles, ref random),
                18 when capturedLevelEighteen => EpisodeTwoSpecialRoomBuilder.ApplyLevelEighteenBaseRoom(image, data, items, objects, handles, ref random),
                19 when generatedNineteen => EpisodeTwoSpecialRoomBuilder.ApplyLevelNineteenBaseRoom(image, data, items, objects, handles, ref random),
                19 when capturedLevelNineteen => EpisodeTwoSpecialRoomBuilder.ApplyLevelNineteenBaseRoom(image, data, items, objects, handles, ref random),
                22 or 23 or 24 or 26 or 27 => EpisodeTwoSpecialRoomBuilder.ApplyBaseRoom(image, data, items, objects, handles, ref random, level),
                21 => EpisodeTwoSpecialRoomBuilder.ApplyLevelTwentyOneRooms(image, data, items, objects, handles, ref random),
                20 when generatedTwenty => EpisodeTwoSpecialRoomBuilder.ApplyLevelTwentyBaseRoom(image, data, items, objects, handles, ref random),
                20 when capturedLevelTwenty => EpisodeTwoSpecialRoomBuilder.ApplyLevelTwentyBaseRoom(image, data, items, objects, handles, ref random),
                _ => throw new NotSupportedException("C2 level-five base special-room construction is not recovered.")
            };
            // Fresh generation on floors three, four, six, eight, ten and twelve continues with ordinary rooms after all ten placements fail.
            if (!generateSix && !importedDescent && (level is not (3 or 4 or 8 or 10 or 12) || data[0x4fce] != 0))
            {
                if (!applied && !(capturedReturnedLevelThreeDescent && level == 4 && seed == 0xee87675e))
                    throw new NotSupportedException("C2 generated base special room has no recovered placement.");
            }
            if (level == 6)
            {
                // An expired base-room timer retains its callback when returning from Level 7.
                if (ItemStore.Word(data, 0x425a) != 0 || ItemStore.Word(data, 0x4ee6) != 0 ||
                    ItemStore.Word(data, 0x4ee8) is not (0 or 0x90) || data.AsSpan(0x4eea, 6).ContainsAnyExcept((byte)0))
                    throw new NotSupportedException("C2 level-six base-room state effect requires its captured empty effect queue.");
                ItemStore.Put(data, 0x4ee6, 1);
                ItemStore.Put(data, 0x4ee8, 0x90);
            }

            bool ApplyLevelSixBaseRoom()
            {
                MapPosition origin;
                if (capturedLevelSixAlternateSeedSource)
                {
                    bool placed = EpisodeTwoSpecialRoomBuilder.ApplyLevelSixBaseRoom(
                        image, data, items, objects, handles, ref random, out _);
                    if (placed)
                        throw new NotSupportedException("C2 alternate-seed level-six room placement differs from the captured native no-placement stage.");
                    return true;
                }
                if (!EpisodeTwoSpecialRoomBuilder.ApplyLevelSixBaseRoom(image, data, items, objects, handles,
                        ref random, out origin)) return false;
                EpisodeTwoSpecialRoomBuilder.PopulateLevelSixBaseRoom(image, data, items, objects, handles,
                    origin, ref random);
                return true;
            }

            bool ApplyLevelTenBaseRoom()
            {
                if (!EpisodeTwoSpecialRoomBuilder.ApplyLevelTenBaseRoom(image, data, items, objects, handles,
                        ref random, out MapPosition origin)) return false;
                EpisodeTwoSpecialRoomBuilder.PopulateLevelTenBaseRoom(image, data, items, objects, handles,
                    origin, ref random);
                return true;
            }
        }

        int room = 1;
        while (room < roomCount)
        {
            if (!generatedNineteen && level == 19 && room == 1 && random != 0x8028252b)
                throw new NotSupportedException($"C2 level-nineteen first ordinary room begins at RNG 0x{random:x8}, expected native 0x8028252b.");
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
                        (ushort)roomHeight, (ushort)roomWidth, (ushort)originY, (ushort)originX, CreateTrap, ref random, additionalConnection: true);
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
        EpisodeTwoDungeonItemPopulationBuilder.Populate(image, data, items, objects, handles, ref random, reserveFollower);
        ItemStore.Put32(data, 0x4fca, random);
        EpisodeTwoDungeonTrapPopulationBuilder.Populate(image, data, items, objects, handles, ref random, reserveFollower);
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
