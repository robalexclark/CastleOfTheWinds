using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct InventoryInsertion(bool Inserted, bool RecalculateLoad, ushort[] Messages);

public static class InventoryInsertionRules
{
    // Episode I 1068:0162 explicit-slot path; currency-purse destinations use their separate stacking path.
    public static InventoryInsertion InsertChecked(Span<byte> slots, int index, ushort itemHandle, Span<byte> item,
        ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex, byte? slot2ItemSubtype, bool silent, ContainerNode? candidate = null, ushort destinationHandle = 0)
        => Insert(slots, index, itemHandle, item, tables, chain, playerIndex, slot2ItemSubtype, silent, true, candidate, destinationHandle);

    public static InventoryInsertion InsertUnchecked(Span<byte> slots, int index, ushort itemHandle, Span<byte> item,
        ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex, byte? slot2ItemSubtype, bool silent, ContainerNode? candidate = null, ushort destinationHandle = 0)
        => Insert(slots, index, itemHandle, item, tables, chain, playerIndex, slot2ItemSubtype, silent, false, candidate, destinationHandle);

    static InventoryInsertion Insert(Span<byte> slots, int index, ushort itemHandle, Span<byte> item,
        ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex, byte? slot2ItemSubtype, bool silent, bool checkCapacity, ContainerNode? candidate, ushort destinationHandle)
    {
        if (slots.Length % 5 != 0 || (uint)index >= slots.Length / 5) throw new ArgumentOutOfRangeException(nameof(index));
        if (itemHandle == 0) throw new ArgumentOutOfRangeException(nameof(itemHandle));
        if (chain.IsEmpty) throw new ArgumentException("Expected a resolved container chain.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        if (playerIndex == 0 && slots.Length < 30) throw new ArgumentException("Player slot checks require slots 0 through 5.", nameof(slots));
        var contribution = ItemContributionRules.Read(item, tables);
        bool container = (item[9] & 0x80) != 0;
        if (container)
        {
            if (candidate is null) throw new NotSupportedException("Container-item insertion requires a resolved candidate tree.");
            if (candidate.Flags != item[9] || destinationHandle == 0 || destinationHandle == itemHandle)
                throw new ArgumentException("Expected matching container flags and a distinct nonzero destination.", nameof(candidate));
        }
        bool slot2Occupied = playerIndex == 0 && BinaryPrimitives.ReadUInt16LittleEndian(slots[13..]) != 0;
        if (playerIndex == 0 && index == 5 && item[0] == 8 && slot2Occupied && slot2ItemSubtype is null)
            throw new ArgumentException("Resolve the occupied slot-2 item's subtype.", nameof(slot2ItemSubtype));
        if (checkCapacity)
        {
            var admission = InventoryEntryRules.Check(chain, contribution, playerIndex, silent);
            if (!admission.Allowed) return new(false, false, admission.Message == 0 ? [] : [admission.Message]);
        }
        if (container)
        {
            var flags = new byte[chain.Length];
            for (int i = 0; i < chain.Length; i++) flags[i] = chain[i].Totals.Flags;
            var nesting = InventoryNestingRules.Check(flags, candidate!);
            if (!nesting.Allowed) return new(false, false, [nesting.Message]);
        }
        int offset = index * 5;
        var slot = new InventorySlot(slots[offset], slots[offset + 2], BinaryPrimitives.ReadUInt16LittleEndian(slots[(offset + 3)..]) != 0);
        var compatible = InventorySlotRules.Check(index, slot, item[0], item[1], playerIndex == 0,
            slot2Occupied ? slot2ItemSubtype : null, playerIndex == 0 && BinaryPrimitives.ReadUInt16LittleEndian(slots[28..]) != 0, 0);
        if (!compatible.Allowed) return new(false, false, compatible.Message == 0 ? [(ushort)0x268] : [compatible.Message, 0x268]);
        if ((slot.Kind & 0x80) != 0 && (item[9] & 0x40) != 0) return new(false, false, []);
        var totals = new ContainerTotals[chain.Length];
        for (int i = 0; i < chain.Length; i++) totals[i] = chain[i].Totals;
        BinaryPrimitives.WriteUInt16LittleEndian(slots[(offset + 3)..], itemHandle);
        bool refresh = InventoryTotalRules.Change(totals, contribution.Weight, contribution.Word10, 1, playerIndex);
        for (int i = 0; i < chain.Length; i++) chain[i] = chain[i] with { Totals = totals[i] };
        if (container) BinaryPrimitives.WriteUInt16LittleEndian(item[10..], destinationHandle);
        return new(true, refresh, []);
    }
}
