using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoFloorPickupActions
{
    public static (RecoveredEpisodeTwoStartWorld World, string[] Messages) Run(
        RecoveredEpisodeTwoStartWorld world, ItemStore items, NeImage image)
    {
        byte[] data = world.Player.Data;
        int cell = 0x0CF4 + (data[0x4E22] * 64 + data[0x4E23]) * 3;
        byte index = data[cell];
        if (index == 0)
            return (world, ["Floor is Empty!"]);
        if (ItemStore.Word(data, 0x0096) is < 2 or > 5)
            throw new NotSupportedException("C2 Get is recovered for captured floor-object and inventory states on levels two through five only.");
        if (!world.MapObjects.TryGetValue(index, out byte[]? mapObject) ||
            !world.ObjectHandles.TryGetValue(index, out ushort objectHandle))
            throw new NotSupportedException("C2 Get is recovered for captured floor-object and inventory states on levels two through five only.");
        ushort root = ItemStore.Word(mapObject, 2);
        if (root == 0)
            return (world, ["Floor is Empty!"]);
        if (ItemStore.Word(mapObject, 0) != 0 || (mapObject[5] & 0xFC) != 0 ||
            (mapObject[4] & 0x7F) != 0 || ItemStore.Word(mapObject, 6) != 0)
            throw new NotSupportedException("C2 Get is recovered for captured floor-object and inventory states on levels two through five only.");
        ushort[] contents = items.Contents(root);
        ushort bag = items.PlayerSlot(13);
        List<string> messages = [];
        string? pickupName = null;
        if (contents.Length == 1 && items.Record(contents[0]) is { Length: >= 22 } coin && coin[0] == 18)
        {
            if (coin[1] is < 1 or > 4 || coin[9] != 9 || coin[10] != 0x10 || bag == 0)
                throw new NotSupportedException("C2 Get supports captured ordinary currency denominations only.");
            pickupName = EpisodeTwoQuantityNameRecovery.ReadBaseName(image, coin);
            ushort purse = items.PlayerSlot(14);
            if (purse != 0)
            {
                if (!items.CollectQuantity(contents[0], (_, _) => { }))
                    throw new NotSupportedException("C2 currency-purse capacity refusals are still being recovered.");
                messages.Add(pickupName);
                items.Remove(root, contents[0]);
                items.FreeInventory(contents[0]);
            }
            else
            {
                messages.Add("You have no purse!");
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
            items.FreeInventory(root);
        }
        else
        {
            bool bagSupported = false;
            if (bag != 0)
            {
                byte[] bagRecord = items.Record(bag);
                ushort count = ItemStore.Word(bagRecord, 36), capacity = ItemStore.Word(bagRecord, 38);
                bagSupported = count == 0 && capacity == 1 || count == 1 && capacity == 1 &&
                    EpisodeTwoTableItemNameRecovery.IsCapturedAmulet(items.Record(items.Contents(bag)[0]));
            }
            if (contents.Length != 1) throw new NotSupportedException("C2 Get is recovered for captured floor-object and inventory states on levels two through five only.");
            byte[] item = items.Record(contents[0]);
            if (item.Length < 10)
                throw new NotSupportedException("C2 Get item naming is not recovered for this floor record.");
            bool capturedChainMail = item[0] == 7 && item[1] == 5 && item[9] == 0;
            pickupName = capturedChainMail ? "Suit of Chain Mail" :
                EpisodeTwoTableItemNameRecovery.IsSupported(item, data)
                    ? EpisodeTwoTableItemNameRecovery.ReadName(image, item, data)
                    : throw new NotSupportedException("C2 Get item naming is not recovered for this floor record.");
            if (!(capturedChainMail || EpisodeTwoTableItemNameRecovery.IsSupported(item, data)) || !bagSupported)
                throw new NotSupportedException("C2 Get is recovered for captured floor-object and inventory states on levels two through five only.");
            if (IsFullNonExpandingContainer(items, bag, contents[0]))
                return (world, []);

            items.Remove(root, contents[0]);
            if (!items.Append(bag, contents[0]))
            {
                if (!items.Append(root, contents[0], false)) throw new InvalidDataException("Native floor restoration failed.");
                throw new NotSupportedException("C2 Get for a full inventory is still being recovered.");
            }
            items.FreeInventory(root);
        }

        ItemStore.Put(mapObject, 2, 0);
        var state = new MapObjectRecord(ItemStore.Word(mapObject, 0), 0, mapObject[4], mapObject[5], ItemStore.Word(mapObject, 6));
        if (!state.IsDiscardable)
            throw new InvalidDataException("The captured empty C2 floor object did not match native cleanup rules.");
        items.Record(objectHandle).AsSpan().Clear();
        mapObject.AsSpan().Clear();
        var handles = world.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        handles.Remove(index);
        ItemStore.Put(data, 0x4A66 + index * 2, 0);
        if (ItemStore.Word(data, 0x4A66) == 0) ItemStore.Put(data, 0x4A66, objectHandle);
        world = world with
        {
            MapObjects = world.MapObjects.Where(pair => pair.Key != index).ToDictionary(pair => pair.Key, pair => pair.Value),
            ObjectHandles = handles
        };
        data[cell] = 0;
        if (messages.Count == 0 && pickupName is not null) messages.Add(pickupName);
        return (world, messages.ToArray());
    }

    static bool IsFullNonExpandingContainer(ItemStore items, ushort container, ushort item)
    {
        byte[] record = items.Record(container);
        return (items.Record(item)[9] & 0x80) == 0 && ItemStore.Word(record, 36) == ItemStore.Word(record, 38) && (record[9] & 0x40) != 0 &&
            items.Admission(container, item).Result.Allowed;
    }
}
