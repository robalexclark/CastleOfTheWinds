using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonContainerPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        ushort depth = level <= 27 ? ItemStore.Word(data, 0x3d98 + level * 0x24) : (ushort)0;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 27 ||
            level is >= 21 and <= 27 && (data[0x4fce] != 0 && !((level <= 25 || level == 27) && data[0x4fce] == 1) || depth != (level + 1) / 2 + 6) ||
            ItemStore.Word(data, 0x0388) != Math.Min(64, 24 + level * 8) ||
            ItemStore.Word(data, 0x038a) != Math.Min(64, 24 + level * 8) || ItemStore.Word(data, 0x4d66) != 0 ||
            level == 6 && (depth != 9 || data[0x4fce] > 1) ||
            level == 7 && (depth != 10 || data[0x4fce] > 1) ||
            level == 8 && (depth != 10 || data[0x4fce] > 1) ||
            level == 9 && (depth != 11 || data[0x4fce] > 1) ||
            level == 10 && depth != 11 ||
            level == 11 && (depth != 12 || data[0x4fce] > 1) ||
            level == 12 && (depth != 12 || data[0x4fce] > 1) ||
            level == 13 && (depth != 13 || data[0x4fce] > 1) ||
            !(data[0x4fce] <= 1 && depth == 13) &&
            level == 14 && !(depth == 13 && ItemStore.Read32(data, 0x4f80) == 0xee87675e &&
                random == 0x068f1b39 && items.NextHandle == 0x67dc && items.Records.Count == 23 &&
                items.LogicalStateSha256() == "2b6971a600c65c96a8d39c7da9026db00979b6fe385cb8945b3e9d9edd261c29") ||
            !(data[0x4fce] <= 1 && depth == 14) &&
            level == 15 && !(depth == 14 && ItemStore.Read32(data, 0x4f84) == 0xee87675e &&
                random == 0x932b9e72 && items.NextHandle == 0x68d0 && items.Records.Count == 9 &&
                items.LogicalStateSha256() == "3ba1cc8926d647d84068819ee3ed2123436a322190fb67208176648c3ba7f917") ||
            !(data[0x4fce] <= 1 && depth == 14) &&
            level == 16 && !(depth == 14 && ItemStore.Read32(data, 0x4f88) == 0xee87675e &&
                random == 0xbd07c668 && items.NextHandle == 0x69d4 && items.Records.Count == 17 &&
                items.LogicalStateSha256() == "db1aa43b68fc5fc65acbce35e4d0abb8618940e6b66258a77c3ec15c36554d6e") ||
            !(data[0x4fce] <= 1 && depth == 15) &&
            level == 17 && !(depth == 15 && ItemStore.Read32(data, 0x4f8c) == 0xee87675e &&
                random == 0x932b9e72 && items.NextHandle == 0x6a7e && items.Records.Count == 10 &&
                items.LogicalStateSha256() == "ca2a563da79ac4c689dbd5530be4c3f728b38d35705564cb4dddb42ead1e70f2") ||
            !(data[0x4fce] <= 1 && depth == 15) &&
            level == 18 && !(depth == 15 && ItemStore.Read32(data, 0x4f90) == 0xee87675e &&
                random == 0x67ddc08b && items.NextHandle == 0x6bbe && items.Records.Count == 55 &&
                items.LogicalStateSha256() == "7748a95d38f18568d0faeed3a6209fe16ebaab6993f3114629b946cd58591d24") ||
            !(data[0x4fce] <= 1 && depth == 16) &&
            level == 19 && !(depth == 16 && ItemStore.Read32(data, 0x4f94) == 0xee87675e &&
                random == 0x9b697a5e && items.NextHandle == 0x6c7a && items.Records.Count == 13 &&
                items.LogicalStateSha256() == "0d50a1323f153db47b465ee965b7c06c785cf820aaf5e25dff3b196e68aaa501") ||
            !(data[0x4fce] <= 1 && depth == 16) &&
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
                }, ref random, requireExistingSlot: level == 12 && data[0x4fce] == 0 && objects.Count == byte.MaxValue);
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

    internal static void OpenMerchant(NeImage image, byte[] data, ItemStore items, int shop)
    {
        if ((uint)shop >= 12) throw new ArgumentOutOfRangeException(nameof(shop));
        int descriptor = 0x42a + shop * 14;
        if (ItemStore.Word(data, descriptor + 12) != 0) return;
        byte[] merchants = image.Data(image.Segments[14]);
        // CASTLE2 14:0828 skips stock creation for the sage and junk store.
        if (shop is 5 or 11)
        {
            EnsureTitle();
            return;
        }
        void EnsureTitle()
        {
            if (ItemStore.Word(data, descriptor + 10) == 0)
                ItemStore.Put(data, descriptor + 10, items.AllocateText(OriginalTextRecovery.Read(image, ItemStore.Word(merchants, 0x70 + shop * 2))));
        }
        byte[] definitions = image.Data(image.Segments[11]), prices = image.Data(image.Segments[27]);
        byte[] thresholds = image.Data(image.Segments[10]), contributions = image.Data(image.Segments[12]);
        uint random = ItemStore.Read32(data, 0x4fca);
        ushort stock = items.CreateContainer();
        void Add(ushort kind, ushort mode, ushort level, ushort subtype)
        {
            ushort item = CreateItem(kind, mode, level, definitions, data, prices,
                thresholds, contributions, items, ref random, subtype);
            items.Record(item)[9] |= 1;
            if (!items.Append(stock, item, check: false)) throw new InvalidDataException("Cannot add merchant stock.");
        }

        if (shop is 0 or 1 or 6 or 7)
        {
            int start = shop is 0 or 6 ? 0x1ba : 0x64;
            for (int offset = start; offset < start + 12; offset += 4)
                Add(merchants[offset], ItemStore.Word(merchants, offset + 2), 1, merchants[offset + 1]);
        }
        for (ushort kind = 0; kind < 22; kind++)
        for (int n = 0; n < merchants[0xb2 + shop * 22 + kind]; n++)
        {
            var roll = EpisodeTwoRandomRules.Next(random, 15);
            random = roll.State;
            Add(kind, 2, (ushort)(1 + roll.Value), 0);
        }
        ItemStore.Put(data, descriptor + 12, stock);
        EnsureTitle();
        ItemStore.Put32(data, 0x4fca, random);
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
}
