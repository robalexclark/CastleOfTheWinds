using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed class GeneratedItemFactory
{
    readonly ItemStore items;
    readonly byte[] data, definitions;
    readonly ushort[] thresholds;
    readonly NeImage image;
    readonly Action<string>? message;
    public GeneratedItemFactory(ItemStore items, NeImage image, byte[] data, Action<string>? message = null)
    {
        this.items = items; this.data = data; this.image = image; this.message = message;
        definitions = ItemDataRecovery.ReadBuilderSegment(image); thresholds = ItemDataRecovery.ReadCategoryThresholds(image);
    }
    // Native1068:07c2; publish a complete recursive construction or restore its whole checkpoint.
    public ushort Create(ShopItemRequest request, ref uint random)
    {
        var checkpoint = items.Checkpoint(); byte[] savedData = data.ToArray();
        var observer = items.FreeObserver; List<Action> notifications = [];
        uint staged = random; ushort result;
        if (observer is not null) items.FreeObserver = handle => notifications.Add(() => observer(handle));
        try { result = CreateCore(request, ref staged, text => notifications.Add(() => message?.Invoke(text))); }
        catch
        {
            items.Restore(checkpoint); savedData.CopyTo(data, 0); throw;
        }
        finally { items.FreeObserver = observer; }
        random = staged;
        foreach (var notify in notifications) notify();
        return result;
    }
    ushort CreateCore(ShopItemRequest request, ref uint random, Action<string> notice)
    {
        var selected = ItemFactorySelectionRules.Select(request.Kind, request.Subtype, request.Level, thresholds, ref random);
        request = request with { Kind = selected.Kind, Subtype = selected.Subtype };
        ushort handle = 0;
        if (request.Kind is >= 1 and <= 20)
        {
            var initial = new byte[request.Kind is 15 or 16 ? 45 : 22];
            if (request.Kind is 15 or 16)
            {
                initial[9] = 0x80; ItemStore.Put(initial, 38, 1);
                for (int offset = 20; offset < 28; offset += 2) ItemStore.Put(initial, offset, ushort.MaxValue);
            }
            else initial[10] = 0x10;
            handle = items.Allocate(initial);
        }
        void Grow(byte[] current, int size) { current.CopyTo(items.Record(handle), 0); items.Resize(handle, size); }
        byte[] record = request.Kind switch
        {
            1 or 2 => ConsumableItemFactoryRules.Create(request, definitions, data.AsSpan(0x63a, 36 * 12), ref random,
                Grow),
            3 or 4 => ChargedItemFactoryRules.Create(request, definitions, ref random, beforeGrow: Grow),
            5 or >= 7 and <= 14 => EffectItemFactoryRules.Create(request, definitions, ref random, Grow),
            6 => WeaponFactoryRules.Create(request, definitions, ref random, Grow),
            15 or 16 => ContainerFactoryRules.CreateEmpty(request, definitions, ref random, Grow),
            17 or 19 => FixedRecordItemFactoryRules.Create(request.Kind, request.Subtype),
            18 => request.Subtype == 0
                ? CurrencyFactoryRules.CreateRandom(request.Mode, request.Level, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), definitions, ref random)
                : CurrencyFactoryRules.Create(request.Subtype, request.Level, ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), definitions, ref random),
            20 => Kind20ItemFactoryRules.Create(request.Subtype),
            _ => throw new NotSupportedException("Unrecovered generated item kind.") // recovery-guard: e1-item-factory-dispatch
        };
        if (handle == 0) handle = items.Allocate(record);
        else { record.CopyTo(items.Record(handle), 0); record = items.Record(handle); }
        if (request.Kind is 15 or 16)
            ContainerContentRules.Populate(request.Mode, request.Level, record, definitions, ref random,
                (ShopItemRequest child, ref uint state) => CreateCore(child, ref state, notice),
                (child, slot, check) =>
                {
                    void Warn(ushort id)
                    {
                        string text = OriginalTextRecovery.Read(image, id);
                        if (id is 0x2bd or 0x2be) text += TableItemNameRecovery.ReadBaseName(image, items.Record(handle), data);
                        notice(text);
                    }
                    return slot == ushort.MaxValue ? items.Append(handle, child, check, Warn) : items.Insert(handle, slot, child, check, Warn);
                }, items.FreeInventory);
        return handle;
    }
}
