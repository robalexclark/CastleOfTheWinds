using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class ThiefInventoryFactory
{
    internal static ushort Create(ItemStore items, ReadOnlySpan<byte> definitions, ref uint random)
    {
        ushort inventory = items.CreateContainer();
        var purseRecord = ContainerFactoryRules.CreateEmpty(new(2, 13, 16, 0), definitions, ref random);
        ushort purse = items.Allocate(purseRecord);
        for (int denomination = 1; denomination <= 4; denomination++)
        {
            byte[] coin = QuantityItemRules.Create(denomination, 0); coin[10] = 0x10;
            ItemStore.Put(purseRecord, 43 + (denomination - 1) * 5, items.Allocate(coin));
        }
        if (!items.Append(inventory, purse, false)) throw new InvalidDataException("Native Thief purse insertion failed.");

        byte[] temporaryRecord = QuantityItemRules.Create(1, 0); temporaryRecord[10] = 0x10;
        ushort temporary = items.Allocate(temporaryRecord);
        foreach ((int denomination, ushort bound) in new (int, ushort)[] { (1, 100), (2, 10) })
        {
            var draw = OriginalRandomRules.Next(random, bound); random = draw.State;
            uint quantity = (uint)(draw.Value + 10);
            temporaryRecord = QuantityItemRules.Create(denomination, quantity); temporaryRecord[10] = 0x10;
            temporaryRecord.CopyTo(items.Record(temporary), 0);
            ushort coin = ItemStore.Word(purseRecord, 43 + (denomination - 1) * 5);
            byte[] record = items.Record(coin);
            ItemStore.Put32(record, 18, unchecked(ItemStore.Read32(record, 18) + quantity));
            items.ChangeTotals(purse, true, quantity);
        }
        items.Free(temporary);
        return inventory;
    }
}
