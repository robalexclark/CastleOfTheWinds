using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed class GeneratedItemFactory
{
    readonly ItemStore items;
    readonly byte[] data, definitions;
    readonly ushort[] thresholds;
    public GeneratedItemFactory(ItemStore items, NeImage image, byte[] data)
    {
        this.items = items; this.data = data;
        definitions = ItemDataRecovery.ReadBuilderSegment(image); thresholds = ItemDataRecovery.ReadCategoryThresholds(image);
    }
    // Episode I 1068:07c2; dungeon mode 32 with successful logical allocation.
    public ushort Create(ShopItemRequest request, ref uint random)
    {
        if ((request.Mode != 32 && !(request.Mode == 0 && request.Kind == 18)) || request.Kind > 16 && request.Kind != 18)
            throw new NotSupportedException("Only recovered dungeon item creation is connected.");
        var selected = ItemFactorySelectionRules.Select(request.Kind, request.Subtype, request.Level, thresholds, ref random);
        request = request with { Kind = selected.Kind, Subtype = selected.Subtype };
        byte[] record = request.Kind switch
        {
            1 or 2 => ConsumableItemFactoryRules.Create(request, definitions, data.AsSpan(0x63a, 36 * 12), ref random),
            3 or 4 => ChargedItemFactoryRules.Create(request, definitions, ref random),
            5 or >= 7 and <= 14 => EffectItemFactoryRules.Create(request, definitions, ref random),
            6 => WeaponFactoryRules.Create(request, definitions, ref random),
            15 or 16 => ContainerFactoryRules.CreateEmpty(request, definitions, ref random),
            18 => request.Subtype == 0
                ? CurrencyFactoryRules.CreateRandom(request.Mode, request.Level, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), definitions, ref random)
                : CurrencyFactoryRules.Create(request.Subtype, request.Level, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), definitions, ref random),
            _ => throw new NotSupportedException("Unrecovered generated item kind.")
        };
        ushort handle = items.Allocate(record);
        if (request.Kind is 15 or 16)
            ContainerContentRules.Populate(request.Mode, request.Level, record, definitions, ref random, Create,
                (child, slot, check) => slot == ushort.MaxValue ? items.Append(handle, child, check) : items.Insert(handle, slot, child, check), items.FreeInventory);
        return handle;
    }
}
