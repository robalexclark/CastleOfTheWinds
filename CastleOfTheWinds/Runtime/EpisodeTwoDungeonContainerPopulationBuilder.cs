using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonContainerPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        ushort depth = level <= 24 ? ItemStore.Word(data, 0x3d98 + level * 0x24) : (ushort)0;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 24 ||
            level is >= 21 and <= 24 && (data[0x4fce] != 0 || depth != (level <= 22 ? 17 : 18)) ||
            ItemStore.Word(data, 0x0388) != Math.Min(64, 24 + level * 8) ||
            ItemStore.Word(data, 0x038a) != Math.Min(64, 24 + level * 8) || ItemStore.Word(data, 0x4d66) != 0 ||
            level == 6 && !IsCapturedLevelSixInput(data, items, random) ||
            level == 7 && !(depth == 10 && data[0x4fce] == 0 ||
                depth == 10 && ItemStore.Read32(data, 0x4f64) == 0xee80d900 &&
                random == 0x785ed97a && items.NextHandle == 0x62ca && items.Records.Count == 11 &&
                items.LogicalStateSha256() == "5b5aff21f4398cf4ff1a71ee7708c76396060432f52017e03aabc3c1d2637159" ||
                ItemStore.Read32(data, 0x4f64) == 0xee87675e && random == 0x932b9e72 &&
                items.NextHandle == 0x62c6 && items.Records.Count == 9 &&
                items.LogicalStateSha256() == "9dca8b59d1a619c105a0278ca3964e4197a5ecc7e289ac0185b58f6c4423fc98") ||
            level == 8 && !(depth == 10 && data[0x4fce] == 0 ||
                depth == 10 && ItemStore.Read32(data, 0x4f64 + 4) == 0xee80d900 &&
                random == 0x0bee17dc && items.NextHandle == 0x6364 && items.Records.Count == 20 &&
                items.LogicalStateSha256() == "f9a212cfa61fe6bb0328867128f6c57e188efa225fc951447d974b3622f62d6e") ||
            level == 9 && !(depth == 11 && data[0x4fce] == 0 ||
                depth == 11 && ItemStore.Read32(data, 0x4f6c) == 0xee80d900 &&
                random == 0x785ed97a && items.NextHandle == 0x640c && items.Records.Count == 12 &&
                items.LogicalStateSha256() == "ec96024a5c33bf879b23d3c1599f7ede24e6ae16a31a36fcbe1e3b6cfc2e2bc0") ||
            level == 10 && depth != 11 ||
            level == 11 && !(depth == 12 && data[0x4fce] == 0 ||
                depth == 12 && ItemStore.Read32(data, 0x4f74) == 0xee87675e &&
                random == 0x932b9e72 && items.NextHandle == 0x6558 && items.Records.Count == 9 &&
                items.LogicalStateSha256() == "e0f119c99d156e8720679ec95736f7bda73d7c6ead0ee26d68887c5f57481897") ||
            !(data[0x4fce] == 0 && depth == 12) &&
            level == 12 && !(depth == 12 && ItemStore.Read32(data, 0x4f78) == 0xee87675e &&
                random == 0x61d5ec2b && items.NextHandle == 0x6636 && items.Records.Count == 23 &&
                items.LogicalStateSha256() == "a2508535ce31c6d5f2409595a2ecb8f0c176bcd1885e6ccb95a3372ab99401c3") ||
            !(data[0x4fce] == 0 && depth == 13) &&
            level == 13 && !(depth == 13 && ItemStore.Read32(data, 0x4f7c) == 0xee87675e &&
                random == 0x932b9e72 && items.NextHandle == 0x6704 && items.Records.Count == 9 &&
                items.LogicalStateSha256() == "fe717cb465013ab6c2ae0ade50870a5a88ff78702d32e1a0d789ff0704787c0e") ||
            !(data[0x4fce] == 0 && depth == 13) &&
            level == 14 && !(depth == 13 && ItemStore.Read32(data, 0x4f80) == 0xee87675e &&
                random == 0x068f1b39 && items.NextHandle == 0x67dc && items.Records.Count == 23 &&
                items.LogicalStateSha256() == "2b6971a600c65c96a8d39c7da9026db00979b6fe385cb8945b3e9d9edd261c29") ||
            !(data[0x4fce] == 0 && depth == 14) &&
            level == 15 && !(depth == 14 && ItemStore.Read32(data, 0x4f84) == 0xee87675e &&
                random == 0x932b9e72 && items.NextHandle == 0x68d0 && items.Records.Count == 9 &&
                items.LogicalStateSha256() == "3ba1cc8926d647d84068819ee3ed2123436a322190fb67208176648c3ba7f917") ||
            !(data[0x4fce] == 0 && depth == 14) &&
            level == 16 && !(depth == 14 && ItemStore.Read32(data, 0x4f88) == 0xee87675e &&
                random == 0xbd07c668 && items.NextHandle == 0x69d4 && items.Records.Count == 17 &&
                items.LogicalStateSha256() == "db1aa43b68fc5fc65acbce35e4d0abb8618940e6b66258a77c3ec15c36554d6e") ||
            !(data[0x4fce] == 0 && depth == 15) &&
            level == 17 && !(depth == 15 && ItemStore.Read32(data, 0x4f8c) == 0xee87675e &&
                random == 0x932b9e72 && items.NextHandle == 0x6a7e && items.Records.Count == 10 &&
                items.LogicalStateSha256() == "ca2a563da79ac4c689dbd5530be4c3f728b38d35705564cb4dddb42ead1e70f2") ||
            !(data[0x4fce] == 0 && depth == 15) &&
            level == 18 && !(depth == 15 && ItemStore.Read32(data, 0x4f90) == 0xee87675e &&
                random == 0x67ddc08b && items.NextHandle == 0x6bbe && items.Records.Count == 55 &&
                items.LogicalStateSha256() == "7748a95d38f18568d0faeed3a6209fe16ebaab6993f3114629b946cd58591d24") ||
            !(data[0x4fce] == 0 && depth == 16) &&
            level == 19 && !(depth == 16 && ItemStore.Read32(data, 0x4f94) == 0xee87675e &&
                random == 0x9b697a5e && items.NextHandle == 0x6c7a && items.Records.Count == 13 &&
                items.LogicalStateSha256() == "0d50a1323f153db47b465ee965b7c06c785cf820aaf5e25dff3b196e68aaa501") ||
            !(data[0x4fce] == 0 && depth == 16) &&
            level == 20 && !(depth == 16 && ItemStore.Read32(data, 0x4f98) == 0xee87675e &&
                random == 0x5cfb6275 && items.NextHandle == 0x6dca && items.Records.Count == 56 &&
                items.LogicalStateSha256() == "e11b83269a266b7547a3ef565f093989e1209a36ca16fe37d0ae07d558ba3066") ||
            random != ItemStore.Read32(data, 0x4fca))
            throw new NotSupportedException($"C2 generated container population is unrecovered for level {level}, depth {depth}, seed 0x{ItemStore.Read32(data, 0x4f48 + level * 4):x8}, RNG 0x{random:x8}, next handle 0x{items.NextHandle:x4}, {items.Records.Count} records ({items.LogicalStateSha256()}).");

        byte[] kindFactory = image.Data(image.Segments[10]);
        byte[] definitions = image.Data(image.Segments[11]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        ReadOnlySpan<byte> thresholds = kindFactory.AsSpan(0xa59, 42);
        int attempts = Math.Min(Math.Max(depth + 5, 12), 22);
        try
        {
            for (int i = 0; i < attempts; i++)
            {
                MapPosition? point = EpisodeTwoDungeonFloorPlacementRules.Find(data, 2, index =>
                {
                    if (!objects.TryGetValue(index, out byte[]? record) || record.Length != 8)
                        throw new InvalidDataException("C2 generated container selector references an unresolved map object.");
                    return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                        ItemStore.Word(record, 6));
                }, ref random);
                if (point is not MapPosition position) return;

                int cell = 0x0cf2 + (position.X * 64 + position.Y) * 3;
                byte index = data[cell + 2];
                if (index == 0)
                {
                    index = MapObjectAllocation.FindFreeSlot(ObjectSlots(objects));
                    if (index == 0) throw new NotSupportedException("C2 generated containers are recovered only while a map-object slot is available.");
                    byte[] mapObject = items.AllocateMapObject(out ushort objectHandle);
                    objects.Add(index, mapObject);
                    objectHandles.Add(index, objectHandle);
                    ItemStore.Put(data, 0x4a66 + index * 2, objectHandle);
                    data[cell + 2] = index;
                }
                if (!objects.TryGetValue(index, out byte[]? target) || !objectHandles.ContainsKey(index))
                    throw new InvalidDataException("C2 generated container placement references an unresolved map object.");
                ushort container = items.CreateContainer();
                ItemStore.Put(target, 2, container);
                ushort kind = EpisodeTwoRandomItemKindRules.Select(thresholds, 0, depth, ref random);
                ushort item = CreateItem(kind, 0x20, depth, definitions, data, spellPrices,
                    kindFactory, image.Data(image.Segments[12]), items, ref random);
                if (item != 0 && items.Append(container, item, false)) continue;
                if (item != 0) items.FreeInventory(item);
                items.Free(container);
                ItemStore.Put(target, 2, 0);
                return;
            }
        }
        finally { ItemStore.Put32(data, 0x4fca, random); }
    }

    internal static ushort CreateItem(ushort kind, ushort mode, ushort level, byte[] definitions,
        byte[] data, byte[] spellPrices, byte[] randomKindThresholds, byte[] contributionTables,
        ItemStore items, ref uint random, ushort subtype = 0)
    {
        if (kind == 0) kind = EpisodeTwoRandomItemKindRules.Select(randomKindThresholds.AsSpan(0xa59, 42), 0, level, ref random);
        byte[]? item = kind switch
        {
            1 => EpisodeTwoRandomItemFactoryRules.CreateKindOne(mode, level, subtype, definitions, ref random),
            2 => EpisodeTwoRandomItemFactoryRules.CreateKindTwo(mode, level, subtype, definitions, spellPrices, ref random),
            3 => EpisodeTwoRandomItemFactoryRules.CreateKindThree(mode, level, subtype, definitions, ref random),
            4 => EpisodeTwoRandomItemFactoryRules.CreateKindFour(mode, level, subtype, definitions, ref random),
            5 => EpisodeTwoRandomItemFactoryRules.CreateKindFive(mode, level, subtype, definitions, ref random),
            6 => EpisodeTwoRandomItemFactoryRules.CreateKindSix(mode, level, subtype, definitions, data, ref random),
            7 => EpisodeTwoRandomItemFactoryRules.CreateKindSeven(mode, level, subtype, definitions, data, ref random),
            8 => EpisodeTwoRandomItemFactoryRules.CreateKindEight(mode, level, subtype, definitions, ref random),
            9 => EpisodeTwoRandomItemFactoryRules.CreateKindNine(mode, level, subtype, definitions, ref random),
            10 => EpisodeTwoRandomItemFactoryRules.CreateKindTen(mode, level, subtype, definitions, ref random),
            11 => EpisodeTwoRandomItemFactoryRules.CreateKindEleven(mode, level, subtype, definitions, ref random),
            12 => EpisodeTwoRandomItemFactoryRules.CreateKindTwelve(mode, level, subtype, definitions, ref random),
            13 => EpisodeTwoRandomItemFactoryRules.CreateKindThirteen(mode, level, subtype, definitions, ref random),
            14 => EpisodeTwoRandomItemFactoryRules.CreateKindFourteen(mode, level, subtype, definitions, ref random),
            15 => null,
            16 => null,
            17 => EpisodeTwoRandomItemFactoryRules.CreateKindSeventeen(0),
            18 => EpisodeTwoCurrencyFactoryRules.Create(0, level, data, definitions, ref random),
            19 => EpisodeTwoRandomItemFactoryRules.CreateKindNineteen(0),
            _ => throw new NotSupportedException($"C2 generated container item category {kind} is not recovered.")
        };
        if (kind == 15)
            return EpisodeTwoRandomItemFactoryRules.CreateKindFifteen(mode, level, subtype, definitions, spellPrices,
                contributionTables,
                ref random, items.Allocate, (parent, child, slot) =>
                {
                    byte[] record = items.Record(parent);
                    int offset = 43 + slot * 5;
                    if (offset + 2 > record.Length || ItemStore.Word(record, offset) != 0) return false;
                    ItemStore.Put(record, offset, child);
                    ItemContribution contribution = ItemContributionRules.Read(items.Record(child), contributionTables);
                    ItemStore.Put32(record, 12, unchecked(ItemStore.Read32(record, 12) + contribution.Weight));
                    ItemStore.Put32(record, 16, unchecked(ItemStore.Read32(record, 16) + contribution.Word10));
                    return true;
                }, items.Free);
        if (kind == 16)
        {
            ushort CreateNestedItem(ushort nestedKind, ushort nestedMode, ushort nestedLevel, ref uint nestedRandom) =>
                CreateItem(nestedKind, nestedMode, nestedLevel, definitions, data, spellPrices,
                    randomKindThresholds, contributionTables, items, ref nestedRandom);
            return EpisodeTwoRandomItemFactoryRules.CreateKindSixteen(mode, level, subtype, definitions, data, spellPrices,
                randomKindThresholds.AsSpan(0xa59, 42), ref random, items.Allocate,
                (parent, child) => items.Append(parent, child), items.Free, CreateNestedItem);
        }
        return items.Allocate(item!);
    }

    static bool[] ObjectSlots(IDictionary<byte, byte[]> objects)
    {
        var occupied = new bool[256];
        foreach (byte index in objects.Keys) occupied[index] = true;
        return occupied;
    }

    static bool IsCapturedLevelSixInput(byte[] data, ItemStore items, uint random)
        => ItemStore.Word(data, 0x3d98 + 6 * 36) == 9 && (
            data[0x4fce] == 0 ||
            random == 0xc789c5c8 && items.NextHandle == 0x6116 && items.Records.Count == 129 &&
            items.LogicalStateSha256() == "8568ca62bdcf3d3f65b127c6fd5db02470830182642bbafc5d16d7f79f966066" &&
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                "2ec0e83552a39e2bf212870fdafd5487053ec093c87e977efd4ad9c762b18461" ||
            ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x76c9d909 &&
            items.NextHandle == 0x612a && items.Records.Count == 141 && items.LogicalStateSha256() ==
                "e42192735ccad9ce312493480c0b41547678b7cb34e6dce815ae5ae7cb31ade8" ||
            ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x61d5ec2b &&
            items.NextHandle == 0x612c && items.Records.Count == 81 && items.LogicalStateSha256() ==
                "d0ea932b2c3d0e062aa8cafeaaf79529b3f010d093bf06de7360c52d4401d369" ||
            ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x61d5ec2b &&
            items.NextHandle == 0x6230 && items.Records.Count == 25 && items.LogicalStateSha256() ==
                "e9c4928db492d641abb46b7c69fdb54a28c71fe778a861fbb307ac7e2b76c987" ||
            ItemStore.Read32(data, 0x4f60) == 0xee891662 && random == 0xecede4d8 &&
            items.NextHandle == 0x6232 && items.Records.Count == 26 && items.LogicalStateSha256() ==
                "9bbe87dc8ce5ecf51262a3a442c4fdbef3740f1119805fb51293729316659155" ||
            ItemStore.Read32(data, 0x4f60) == 0xee8a37f0 && random == 0x653f37ce &&
            items.NextHandle == 0x623e && items.Records.Count == 30 && items.LogicalStateSha256() ==
                "a5a2a03b7b3769d03449aa4b1e46becffa455eec6d13c4e4f7627cd2be96742a" ||
            ItemStore.Read32(data, 0x4f60) == 0xee8a3dd0 && random == 0x6def70d4 &&
            items.NextHandle == 0x6238 && items.Records.Count == 25 && items.LogicalStateSha256() ==
                "5d66f9fea2fb9b26c86ecf63a3cf5763e88b6dab0fecc63ef5548439b8ebd33e" ||
            ItemStore.Read32(data, 0x4f60) == 0xee98d1f2 && random == 0xba76eb47 &&
            items.NextHandle == 0x623c && items.Records.Count == 27 && items.LogicalStateSha256() ==
                "0ef6c5b07a059b2060510ea717a6763967839afa25672d420f9737c16b8b1ede" ||
            ItemStore.Read32(data, 0x4f60) == 0xee9c7e3e && random == 0xb0cade0d &&
            items.NextHandle == 0x624c && items.Records.Count == 31 && items.LogicalStateSha256() ==
                "cee9b971e7aff41c77654f8fe3d3d34d5055eeb3e05763efa2fbc548b329d522" ||
            ItemStore.Read32(data, 0x4f60) == 0xee80d900 && random == 0xabad0264 &&
            items.NextHandle == 0x623c && items.Records.Count == 27 && items.LogicalStateSha256() ==
                "83d35688dd3650ae2189304aaa8bf0011c2c75a7e2cb7cc059a914766e924f5b" ||
            ItemStore.Read32(data, 0x4f60) == 0xee94b542 && random == 0xf1134dca &&
            items.NextHandle == 0x6240 && items.Records.Count == 27 && items.LogicalStateSha256() ==
                "a2e6143213ac6dc3ca4c7c13141481d2ccf60e7817dfc989948e7fe1b01af103");
}
