using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonContainerPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 5 ||
            ItemStore.Word(data, 0x0388) != 24 + level * 8 ||
            ItemStore.Word(data, 0x038a) != 24 + level * 8 || ItemStore.Word(data, 0x4d66) != 0 ||
            random != ItemStore.Read32(data, 0x4fca))
            throw new NotSupportedException("C2 generated container population is recovered only for captured levels three through five with an empty container-stage counter.");

        byte[] kindFactory = image.Data(image.Segments[10]);
        byte[] definitions = image.Data(image.Segments[11]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        ReadOnlySpan<byte> thresholds = kindFactory.AsSpan(0xa59, 42);
        ushort depth = ItemStore.Word(data, 0x3d98 + level * 0x24);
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
                    byte[] mapObject = new byte[8];
                    ushort objectHandle = items.Allocate(mapObject);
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
        ItemStore items, ref uint random)
    {
        byte[]? item = kind switch
        {
            1 => EpisodeTwoRandomItemFactoryRules.CreateKindOne(mode, level, 0, definitions, ref random),
            2 => EpisodeTwoRandomItemFactoryRules.CreateKindTwo(mode, level, 0, definitions, spellPrices, ref random),
            3 => EpisodeTwoRandomItemFactoryRules.CreateKindThree(mode, level, 0, definitions, ref random),
            4 => EpisodeTwoRandomItemFactoryRules.CreateKindFour(mode, level, 0, definitions, ref random),
            5 => EpisodeTwoRandomItemFactoryRules.CreateKindFive(mode, level, 0, definitions, ref random),
            6 => EpisodeTwoRandomItemFactoryRules.CreateKindSix(mode, level, 0, definitions, data, ref random),
            7 => EpisodeTwoRandomItemFactoryRules.CreateKindSeven(mode, level, 0, definitions, data, ref random),
            8 => EpisodeTwoRandomItemFactoryRules.CreateKindEight(mode, level, 0, definitions, ref random),
            9 => EpisodeTwoRandomItemFactoryRules.CreateKindNine(mode, level, 0, definitions, ref random),
            10 => EpisodeTwoRandomItemFactoryRules.CreateKindTen(mode, level, 0, definitions, ref random),
            11 => EpisodeTwoRandomItemFactoryRules.CreateKindEleven(mode, level, 0, definitions, ref random),
            12 => EpisodeTwoRandomItemFactoryRules.CreateKindTwelve(mode, level, 0, definitions, ref random),
            13 => EpisodeTwoRandomItemFactoryRules.CreateKindThirteen(mode, level, 0, definitions, ref random),
            14 => EpisodeTwoRandomItemFactoryRules.CreateKindFourteen(mode, level, 0, definitions, ref random),
            15 => null,
            16 => null,
            17 => EpisodeTwoRandomItemFactoryRules.CreateKindSeventeen(0),
            18 => EpisodeTwoCurrencyFactoryRules.Create(0, level, data, definitions, ref random),
            19 => EpisodeTwoRandomItemFactoryRules.CreateKindNineteen(0),
            _ => throw new NotSupportedException($"C2 generated container item category {kind} is not recovered.")
        };
        if (kind == 15)
            return EpisodeTwoRandomItemFactoryRules.CreateKindFifteen(mode, level, 0, definitions, spellPrices,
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
            return EpisodeTwoRandomItemFactoryRules.CreateKindSixteen(mode, level, 0, definitions, data, spellPrices,
                randomKindThresholds.AsSpan(0xa59, 42), ref random, items.Allocate,
                (parent, child) => items.Append(parent, child, false), items.Free, CreateNestedItem);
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
