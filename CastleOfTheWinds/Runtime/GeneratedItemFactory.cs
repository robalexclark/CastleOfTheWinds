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
    // Episode I1068:07c2; contextual mode restrictions remain integration debt, not native input validation.
    public ushort Create(ShopItemRequest request, ref uint random)
    {
        bool level10FixedRoomItem = request.Mode == 64 && request.Subtype == 0 && request.Kind is 7 or 9;
        bool level20HrungnirItem = request.Mode == 6 && request.Subtype == 10 && request.Kind == 5 && request.Level == 8;
        bool shopFiveStock = request.Mode == 2 && request.Kind == 6;
        bool shopSixStock = request.Mode == 2 && request.Kind is 1 or 2 or 3 or 4 or 5 or 13;
        bool shopSevenStock = request.Mode == 2 && request.Kind is 1 or 2 or 12 or 14 or 15 or 16;
        if (request.Mode is not (0 or 32 or 162) && !level10FixedRoomItem && !level20HrungnirItem && !shopFiveStock && !shopSixStock && !shopSevenStock || request.Kind > 16 && request.Kind is not (18 or 20) || request.Kind == 20 && request.Subtype > byte.MaxValue)
            throw new NotSupportedException("Only recovered dungeon item creation is connected."); // recovery-guard: e1-item-factory-dispatch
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
            20 => Kind20ItemFactoryRules.Create((byte)request.Subtype),
            _ => throw new NotSupportedException("Unrecovered generated item kind.") // recovery-guard: e1-item-factory-dispatch
        };
        ushort handle = items.Allocate(record);
        if (request.Kind is 15 or 16)
            ContainerContentRules.Populate(request.Mode, request.Level, record, definitions, ref random, Create,
                (child, slot, check) => slot == ushort.MaxValue ? items.Append(handle, child, check) : items.Insert(handle, slot, child, check), items.FreeInventory);
        return handle;
    }
}
