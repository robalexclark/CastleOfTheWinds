using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct InventoryAppend(bool Inserted, bool RecalculateLoad, ushort Message = 0);

public static class InventoryAppendRules
{
    public static InventoryAppend AppendChecked(ref byte[] slots, ref ushort count, ref ushort capacity,
        ushort itemHandle, ReadOnlySpan<byte> item, ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex, bool silent)
    {
        ArgumentNullException.ThrowIfNull(slots);
        if (count > capacity || slots.Length < capacity * 5) throw new ArgumentException("Invalid slot count/capacity/storage.", nameof(slots));
        if (itemHandle == 0) throw new ArgumentOutOfRangeException(nameof(itemHandle));
        var contribution = ItemContributionRules.Read(item, tables);
        if ((item[9] & 0x80) != 0) throw new NotSupportedException("Container-item append is not yet integrated.");
        var admission = InventoryEntryRules.Check(chain, contribution, playerIndex, silent);
        if (!admission.Allowed) return new(false, false, admission.Message);
        var totals = new ContainerTotals[chain.Length];
        for (int i = 0; i < chain.Length; i++) totals[i] = chain[i].Totals;
        var result = AppendUnchecked(ref slots, ref count, ref capacity, itemHandle, item, tables, totals, playerIndex);
        if (result.Inserted)
            for (int i = 0; i < chain.Length; i++) chain[i] = chain[i] with { Totals = totals[i] };
        return result;
    }

    public static InventoryAppend AppendContainerChecked(ref byte[] slots, ref ushort count, ref ushort capacity,
        ushort itemHandle, Span<byte> item, ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex,
        ushort destinationHandle, ContainerNode candidate, bool silent)
        => AppendContainer(ref slots, ref count, ref capacity, itemHandle, item, tables, chain, playerIndex, destinationHandle, candidate, silent, true);

    public static InventoryAppend AppendContainerUnchecked(ref byte[] slots, ref ushort count, ref ushort capacity,
        ushort itemHandle, Span<byte> item, ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex,
        ushort destinationHandle, ContainerNode candidate, bool silent)
        => AppendContainer(ref slots, ref count, ref capacity, itemHandle, item, tables, chain, playerIndex, destinationHandle, candidate, silent, false);

    static InventoryAppend AppendContainer(ref byte[] slots, ref ushort count, ref ushort capacity,
        ushort itemHandle, Span<byte> item, ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex,
        ushort destinationHandle, ContainerNode candidate, bool silent, bool checkCapacity)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(candidate);
        if (count > capacity || slots.Length < capacity * 5) throw new ArgumentException("Invalid slot count/capacity/storage.", nameof(slots));
        if (chain.IsEmpty) throw new ArgumentException("Expected a resolved container chain.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        if (itemHandle == 0 || destinationHandle == 0 || itemHandle == destinationHandle)
            throw new ArgumentException("Expected distinct nonzero item and destination handles.");
        var contribution = ItemContributionRules.Read(item, tables);
        if ((item[9] & 0x80) == 0 || candidate.Flags != item[9]) throw new ArgumentException("Candidate tree must match the container item's flags.", nameof(candidate));
        if (checkCapacity)
        {
            var admission = InventoryEntryRules.Check(chain, contribution, playerIndex, silent);
            if (!admission.Allowed) return new(false, false, admission.Message);
        }
        var destinationFlags = new byte[chain.Length];
        for (int i = 0; i < chain.Length; i++) destinationFlags[i] = chain[i].Totals.Flags;
        var nesting = InventoryNestingRules.Check(destinationFlags, candidate);
        if (!nesting.Allowed) return new(false, false, nesting.Message);
        var totals = new ContainerTotals[chain.Length];
        for (int i = 0; i < chain.Length; i++) totals[i] = chain[i].Totals;
        var result = Commit(ref slots, ref count, ref capacity, itemHandle, contribution, totals, playerIndex);
        if (result.Inserted)
        {
            for (int i = 0; i < chain.Length; i++) chain[i] = chain[i] with { Totals = totals[i] };
            BinaryPrimitives.WriteUInt16LittleEndian(item[10..], destinationHandle);
        }
        return result;
    }

    // Episode I 1068:0162, ordinary append with capacity-check mode zero; stacking/container-item paths are excluded.
    public static InventoryAppend AppendUnchecked(ref byte[] slots, ref ushort count, ref ushort capacity,
        ushort itemHandle, ReadOnlySpan<byte> item, ReadOnlySpan<byte> tables, Span<ContainerTotals> chain, int playerIndex)
    {
        ArgumentNullException.ThrowIfNull(slots);
        if (count > capacity || slots.Length < capacity * 5) throw new ArgumentException("Invalid slot count/capacity/storage.", nameof(slots));
        if (chain.IsEmpty) throw new ArgumentException("Expected a resolved container chain.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        if (itemHandle == 0) throw new ArgumentOutOfRangeException(nameof(itemHandle));
        var contribution = ItemContributionRules.Read(item, tables);
        if ((item[9] & 0x80) != 0) throw new NotSupportedException("Container-item append is not yet integrated.");
        return Commit(ref slots, ref count, ref capacity, itemHandle, contribution, chain, playerIndex);
    }

    static InventoryAppend Commit(ref byte[] slots, ref ushort count, ref ushort capacity, ushort itemHandle,
        ItemContribution contribution, Span<ContainerTotals> chain, int playerIndex)
    {
        if (count == capacity)
        {
            if ((chain[0].Flags & 0x40) != 0) return new(false, false);
            if (capacity > ushort.MaxValue - 2) throw new ArgumentOutOfRangeException(nameof(capacity));
            ushort grown = (ushort)(capacity + 2);
            if (slots.Length < grown * 5) Array.Resize(ref slots, grown * 5);
            capacity = grown;
        }
        BinaryPrimitives.WriteUInt16LittleEndian(slots.AsSpan(count * 5 + 3), itemHandle);
        count++;
        bool refresh = InventoryTotalRules.Change(chain, contribution.Weight, contribution.Word10, 1, playerIndex);
        return new(true, refresh);
    }
}
