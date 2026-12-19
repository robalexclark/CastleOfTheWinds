using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoFloorPickupActions
{
    static NotSupportedException UnsupportedFreeHandPickup() =>
        new NotSupportedException("C2 free-hand pickup requires a supported item in a single-item floor object.");

    public static (RecoveredEpisodeTwoStartWorld World, string[] Messages) TakeToFreeHand(
        RecoveredEpisodeTwoStartWorld world, ItemStore items, NeImage image)
    {
        byte[] data = world.Player.Data;
        int cell = 0x0CF4 + (data[0x4E22] * 64 + data[0x4E23]) * 3;
        byte index = data[cell];
        if (index == 0) return (world, ["Floor is Empty!"]);
        ushort level = ItemStore.Word(data, 0x0096);
        if (level is < 2 or > 27 ||
            !world.MapObjects.TryGetValue(index, out byte[]? mapObject) ||
            !world.ObjectHandles.TryGetValue(index, out ushort objectHandle))
            throw UnsupportedFreeHandPickup();
        ushort root = ItemStore.Word(mapObject, 2);
        ushort[] contents = items.Contents(root);
        if (contents.Length == 0) return (world, ["Floor is Empty!"]);
        if (items.PlayerSlot(7) != 0) return (world, ["Free Hand is full"]);
        if (contents.Length != 1 || items.Record(contents[0]) is not { Length: >= 12 } item ||
            !EpisodeTwoTableItemNameRecovery.IsGetNameSupported(item, data) ||
            ItemStore.Word(mapObject, 0) != 0 || (mapObject[5] & 0xFC) != 0 || (mapObject[4] & 0x7F) != 0 || ItemStore.Word(mapObject, 6) != 0)
            throw UnsupportedFreeHandPickup();

        items.Remove(root, contents[0]);
        if (!items.InsertPlayer(7, contents[0], recalculatePlayerLoad: false))
            throw new NotSupportedException("C2 free-hand insertion refusal is not recovered for this floor item.");
        string name = EpisodeTwoTableItemNameRecovery.ReadGetName(image, item, data, items);
        world = RemoveEmptyFloorObject(world, items, index, cell, objectHandle, mapObject, root);
        return (world, [name]);
    }

    public static (RecoveredEpisodeTwoStartWorld World, string[] Messages) Run(
        RecoveredEpisodeTwoStartWorld world, ItemStore items, NeImage image)
    {
        byte[] data = world.Player.Data;
        int cell = 0x0CF4 + (data[0x4E22] * 64 + data[0x4E23]) * 3;
        byte index = data[cell];
        if (index == 0)
            return (world, ["Floor is Empty!"]);
        ushort level = ItemStore.Word(data, 0x0096);
        bool laterGeneratedLevel = level is >= 6 and <= 20;
        bool throneRoom = level == 27 && data[0x4fce] == 0 && data[0x4e4c] != 0;
        if (!world.MapObjects.TryGetValue(index, out byte[]? mapObject) ||
            !world.ObjectHandles.TryGetValue(index, out ushort objectHandle))
            throw new NotSupportedException("C2 Get requires a recovered floor-object record.");
        ushort root = ItemStore.Word(mapObject, 2);
        if (root == 0)
            return (world, ["Floor is Empty!"]);
        ushort[] contents = items.Contents(root);
        ushort bag = items.PlayerSlot(13);
        // InventoryStorage restores capacity to count. An empty expandable bag grows on append.
        byte[]? bagRecord = bag == 0 ? null : items.Record(bag);
        bool emptyBag = bagRecord != null && ItemStore.Word(bagRecord, 36) == 0 &&
            (ItemStore.Word(bagRecord, 38) == 1 ||
             ItemStore.Word(bagRecord, 38) == 0 && (bagRecord[9] & 0x40) == 0);
        bool singleItem = data[0x4fce] == 0 && contents.Length == 1 && items.Record(contents[0]) is [not 18, ..];
        bool deepPickup = level is >= 21 and <= 27 && !throneRoom && singleItem;
        bool expandableBag = level is >= 6 and <= 27 && !throneRoom && singleItem &&
            bagRecord != null && (bagRecord[9] & 0x40) == 0;
        bool coinPickup = level is >= 6 and <= 27 && data[0x4fce] == 0 &&
            contents.Length == 1 && items.Record(contents[0]) is { Length: >= 22 } currency && currency[0] == 18;
        bool dungeonPile = level is >= 6 and <= 27 && data[0x4fce] == 0 && contents.Length > 1 &&
            (mapObject[5] & 0xfc) == 0 && contents.All(handle => items.Record(handle) is [>= 1 and <= 14, ..]);
        if (laterGeneratedLevel && !dungeonPile && !coinPickup && (contents.Length != 1 || !emptyBag && !expandableBag))
            throw new NotSupportedException("C2 level-six-to-twenty Get requires a single-item floor object and an empty one-slot bag.");
        List<string> messages = [];
        bool AppendToBag(ushort handle) => items.Append(bag, handle, message: id =>
        {
            string text = OriginalTextRecovery.Read(image, id);
            if (id is 0x2bd or 0x2be)
                text += EpisodeTwoTableItemNameRecovery.ReadName(image, items.Record(items.Admission(bag, handle).FailedContainer), data);
            messages.Add(text);
        });

        string? pickupName = null;
        bool townPile = level == 0 && (mapObject[5] == 0 || EpisodeTwoPlayerMovementRules.IsKeepGate(data, new(data[0x4e23], data[0x4e22])));
        if ((townPile || dungeonPile || throneRoom && (mapObject[5] & 0xfc) == 0) && bag != 0 && ItemStore.Word(mapObject, 0) == 0 &&
            contents.All(handle => EpisodeTwoTableItemNameRecovery.IsGetNameSupported(items.Record(handle), data)))
        {
            // The original walks the pile backwards. A rejected item stays on the floor.
            foreach (ushort handle in contents.Reverse())
            {
                string name = EpisodeTwoTableItemNameRecovery.ReadGetName(image, items.Record(handle), data, items);
                items.Remove(root, handle);
                if (AppendToBag(handle)) messages.Add(name);
                else if (!items.Append(root, handle, false))
                    throw new InvalidDataException("Failed to return rejected loot to the floor.");
            }
        }
        else if (level is < 2 or > 5 && !laterGeneratedLevel && !deepPickup && !coinPickup)
            throw new NotSupportedException("C2 Get is recovered for levels two through five and supported single-item records on levels six through twenty.");
        else if (contents.Length == 1 && items.Record(contents[0]) is { Length: >= 22 } coin && coin[0] == 18)
        {
            if (coin[1] is < 1 or > 4 || coin[9] != 9 || coin[10] is not (0 or 0x10))
                throw new NotSupportedException("C2 Get supports captured ordinary currency denominations only.");
            ushort purse = items.PlayerSlot(14);
            pickupName = EpisodeTwoQuantityNameRecovery.ReadBaseName(image, coin);
            if (purse != 0)
            {
                if (!items.CollectQuantity(contents[0], (id, container) =>
                    {
                        string text = OriginalTextRecovery.Read(image, id);
                        if (id is 0x2bd or 0x2be)
                            text += EpisodeTwoTableItemNameRecovery.ReadName(image, items.Record(container), data);
                        messages.Add(text);
                    }))
                    return (world, messages.ToArray());
                messages.Add(pickupName);
                items.Remove(root, contents[0]);
                items.FreeInventory(contents[0]);
            }
            else
            {
                messages.Add("You have no purse!");
                if (bag == 0)
                {
                    messages.Add(OriginalTextRecovery.Read(image, 0x1db));
                    return (world, messages.ToArray());
                }
                if (IsFullNonExpandingContainer(items, bag, contents[0]))
                    return (world, messages.ToArray());
                items.Remove(root, contents[0]);
                if (!items.Append(bag, contents[0]))
                {
                    if (!items.Append(root, contents[0], false)) throw new InvalidDataException("Native floor restoration failed.");
                    throw new NotSupportedException("C2 no-purse currency Get bag admission is still being recovered.");
                }
                messages.Add(pickupName);
            }
        }
        else
        {
            bool bagSupported = emptyBag || expandableBag || bagRecord != null && ItemStore.Word(bagRecord, 36) == 1 &&
                ItemStore.Word(bagRecord, 38) == 1 &&
                EpisodeTwoTableItemNameRecovery.IsCapturedAmulet(items.Record(items.Contents(bag)[0]));
            if (contents.Length > 1)
            {
                byte[] first = items.Record(contents[0]), second = items.Record(contents[1]);
                bool capturedThreePotionPile = level == 2 && contents.Length == 3 &&
                    items.LogicalStateSha256() == "2d4234b5d5f509ef9621d14cb662903f6c5723e890d1a38a1ca5ed87df98c9d7" &&
                    contents.All(handle => EpisodeTwoTableItemNameRecovery.IsGetNameSupported(items.Record(handle), data));
                bool capturedWandOrStaff = first.Length >= 10 &&
                    (first[0] == 3 && first[1] == 5 || first[0] == 4 && first[1] is >= 7 and <= 16);
                bool capturedPotion = first.Length >= 22 && first[0] == 1 && first[1] == 2 && first[9] == 1;
                bool capturedPotionPair = first.Length >= 22 && second.Length >= 22 &&
                    first[0] == 1 && second[0] == 1 &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(first, data) &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(second, data);
                bool capturedScrollPair = first.Length >= 22 && second.Length >= 22 &&
                    first[0] == 2 && first[1] != 1 && second[0] == 2 && second[1] != 1 &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(first, data) &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(second, data);
                bool capturedPotionScrollPair = first.Length >= 22 && second.Length >= 22 &&
                    first[0] == 1 && second[0] == 2 && second[1] != 1 &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(first, data) &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(second, data);
                bool capturedScrollPotionPair = first.Length >= 22 && second.Length >= 22 &&
                    first[0] == 2 && first[1] != 1 && second[0] == 1 &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(first, data) &&
                    EpisodeTwoTableItemNameRecovery.IsGetNameSupported(second, data);
                if (contents.Length != 2 && !capturedThreePotionPile || first.Length < 10 || second.Length < 10 || !bagSupported || ItemStore.Word(items.Record(bag), 36) != 0 ||
                    !(capturedWandOrStaff || capturedPotion || capturedPotionPair || capturedScrollPair || capturedPotionScrollPair || capturedScrollPotionPair || capturedThreePotionPile) ||
                    !(EpisodeTwoTableItemNameRecovery.IsCapturedAmulet(second) || capturedPotionPair || capturedScrollPair || capturedPotionScrollPair || capturedScrollPotionPair || capturedThreePotionPile))
                    throw new NotSupportedException("C2 multi-item Get is recovered only for captured wand, staff or potion with Amulet of Kings piles, and supported potion, scroll or mixed potion/scroll pairs.");
                string[] names = contents.Select(handle => CapturedName(items.Record(handle), data, image, items)).ToArray();
                foreach (int i in Enumerable.Range(0, contents.Length).Reverse())
                {
                    ushort handle = contents[i];
                    items.Remove(root, handle);
                    if (!items.Append(bag, handle)) throw new InvalidDataException("Captured C2 pile admission changed unexpectedly.");
                    messages.Add(names[i]);
                }
                if (items.Contents(root).Length != 0) return (world, messages.ToArray());
            }
            else
            {
                if (contents.Length != 1) throw new NotSupportedException("C2 Get does not support this floor-list shape.");
                byte[] item = items.Record(contents[0]);
                if (item.Length < 10)
                    throw new NotSupportedException("C2 Get item naming is not recovered for this floor record.");
                bool capturedChainMail = item[0] == 7 && item[1] == 5 && item[9] == 0;
                pickupName = capturedChainMail ? "Suit of Chain Mail" : CapturedName(item, data, image, items);
                if (!(capturedChainMail || EpisodeTwoTableItemNameRecovery.IsGetNameSupported(item, data)) || !bagSupported)
                    throw new NotSupportedException("C2 Get requires a supported named item and an empty or captured one-item bag.");
                bool beltSlot = item[0] == 15 && (item[9] & 0x80) != 0 && items.PlayerSlot(4) == 0;
                if (!beltSlot && IsFullNonExpandingContainer(items, bag, contents[0]))
                    return (world, []);

                items.Remove(root, contents[0]);
                bool inserted = beltSlot ? items.InsertPlayer(4, contents[0]) : AppendToBag(contents[0]);
                if (!inserted)
                {
                    if (!items.Append(root, contents[0], false)) throw new InvalidDataException("Native floor restoration failed.");
                    if (messages.Count > 0) return (world, messages.ToArray());
                    throw new NotSupportedException("C2 Get inventory admission is still being recovered.");
                }
            }
        }

        if (items.Contents(root).Length != 0) return (world, messages.ToArray());
        world = RemoveEmptyFloorObject(world, items, index, cell, objectHandle, mapObject, root);
        if (messages.Count == 0 && pickupName is not null) messages.Add(pickupName);
        return (world, messages.ToArray());
    }

    internal static RecoveredEpisodeTwoStartWorld RemoveEmptyFloorObject(RecoveredEpisodeTwoStartWorld world,
        ItemStore items, byte index, int cell, ushort objectHandle, byte[] mapObject, ushort root)
    {
        items.FreeInventory(root);
        ItemStore.Put(mapObject, 2, 0);
        var state = new MapObjectRecord(ItemStore.Word(mapObject, 0), 0, mapObject[4], mapObject[5], ItemStore.Word(mapObject, 6));
        if (!state.IsDiscardable) return world;
        items.Record(objectHandle).AsSpan().Clear();
        mapObject.AsSpan().Clear();
        world.Player.Data[cell] = 0;
        ItemStore.Put(world.Player.Data, 0x4A66 + index * 2, 0);
        if (ItemStore.Word(world.Player.Data, 0x4A66) == 0) ItemStore.Put(world.Player.Data, 0x4A66, objectHandle);
        return world with
        {
            MapObjects = world.MapObjects.Where(pair => pair.Key != index).ToDictionary(pair => pair.Key, pair => pair.Value),
            ObjectHandles = world.ObjectHandles.Where(pair => pair.Key != index).ToDictionary(pair => pair.Key, pair => pair.Value)
        };
    }

    static bool IsFullNonExpandingContainer(ItemStore items, ushort container, ushort item)
    {
        byte[] record = items.Record(container);
        return (items.Record(item)[9] & 0x80) == 0 && ItemStore.Word(record, 36) == ItemStore.Word(record, 38) && (record[9] & 0x40) != 0 &&
            items.Admission(container, item).Result.Allowed;
    }

    static string CapturedName(byte[] item, byte[] data, NeImage image, ItemStore items)
    {
        if (item.Length < 10 || !EpisodeTwoTableItemNameRecovery.IsGetNameSupported(item, data))
            throw new NotSupportedException("C2 Get item naming is not recovered for this floor record.");
        return EpisodeTwoTableItemNameRecovery.ReadGetName(image, item, data, items);
    }
}
