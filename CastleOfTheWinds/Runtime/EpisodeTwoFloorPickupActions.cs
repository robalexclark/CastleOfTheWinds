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
        if (ItemStore.Word(data, 0x0096) != 2)
            throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.");
        if (!world.MapObjects.TryGetValue(index, out byte[]? mapObject) ||
            !world.ObjectHandles.TryGetValue(index, out ushort objectHandle))
            throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.");
        ushort root = ItemStore.Word(mapObject, 2);
        if (root == 0)
            return (world, ["Floor is Empty!"]);
        if (ItemStore.Word(mapObject, 0) != 0 || (mapObject[5] & 0xFC) != 0 ||
            (mapObject[4] & 0x7F) != 0 || ItemStore.Word(mapObject, 6) != 0)
            throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.");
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
                byte[] bagRecord = items.Record(bag);
                if (ItemStore.Word(bagRecord, 36) != 0 || ItemStore.Word(bagRecord, 38) != 1)
                    throw new NotSupportedException("C2 no-purse currency Get is recovered only for an empty one-slot bag.");
                messages.Add("You have no purse!");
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
            if (contents.Length != 1) throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.");
            byte[] item = items.Record(contents[0]);
            pickupName = (data[0x4E23], data[0x4E22], index, item[0], item[1]) switch
            {
                (17, 21, 41, 3, 5) => "Wand",
                (1, 14, 40, 7, 5) => "Suit of Chain Mail",
                (17, 21, 41, 1, 2) when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                _ => throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.")
            };
            if (item.Length < 10) throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.");
            bool capturedWandOrArmor = item[0] is 3 or 7 && item[1] == 5 && item[9] == (item[0] == 3 ? 2 : 0);
            bool capturedPotion = data[0x4E23] == 17 && data[0x4E22] == 21 && index == 41 && item[0] == 1 && item[1] == 2 &&
                item[9] is 0 or 1 && EpisodeTwoTableItemNameRecovery.IsSupported(item, data);
            if (!(capturedWandOrArmor || capturedPotion) || !bagSupported)
                throw new NotSupportedException("C2 Get is recovered only for the captured level-two Wand, Chain Mail and identified-potion cases.");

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
}
