using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class InventoryRemovalRules
{
    // Episode I 1068:06d4. Slots retain their raw five-byte layout, including unused tail storage after compaction.
    public static bool Remove(Span<byte> slots, ref ushort count, int index, ushort itemHandle, Span<byte> item,
        ReadOnlySpan<byte> tables, Span<ContainerTotals> chain, int playerIndex)
    {
        if (slots.Length < count * 5) throw new ArgumentException("Slot storage is shorter than its count.", nameof(slots));
        if (chain.IsEmpty) throw new ArgumentException("Expected a resolved container chain.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        if (itemHandle == 0) throw new ArgumentOutOfRangeException(nameof(itemHandle));
        if (index == -1)
        {
            for (int i = 0; i < count; i++)
                if (BinaryPrimitives.ReadUInt16LittleEndian(slots[(i * 5 + 3)..]) == itemHandle) { index = i; break; }
            if (index == -1) throw new ArgumentException("Item handle was not found in the active slots.", nameof(itemHandle));
        }
        if ((uint)index >= count) throw new ArgumentOutOfRangeException(nameof(index));
        var contribution = ItemContributionRules.Read(item, tables);
        if ((chain[0].Flags & 0x40) != 0)
            BinaryPrimitives.WriteUInt16LittleEndian(slots[(index * 5 + 3)..], 0);
        else
        {
            slots.Slice((index + 1) * 5, (count - index - 1) * 5).CopyTo(slots[(index * 5)..]);
            count--;
        }
        bool refresh = InventoryTotalRules.Change(chain, contribution.Weight, contribution.Word10, 0, playerIndex);
        if ((item[9] & 0x80) != 0) BinaryPrimitives.WriteUInt16LittleEndian(item[10..], 0);
        return refresh;
    }
}
