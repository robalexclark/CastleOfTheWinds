namespace CastleOfTheWinds.Game;

public readonly record struct ContainerCapacity(ContainerTotals Totals, uint WeightCapacity, uint Word10Capacity);
public readonly record struct InventoryEntry(bool Allowed, ushort Message);

public static class InventoryEntryRules
{
    // Episode I 1068:0326; callers resolve the acyclic inner-to-outer container chain.
    public static InventoryEntry Check(ReadOnlySpan<ContainerCapacity> chain, ItemContribution item, int playerIndex, bool silent)
        => Check(chain, item, playerIndex, silent, out _);

    public static InventoryEntry Check(ReadOnlySpan<ContainerCapacity> chain, ItemContribution item, int playerIndex, bool silent, out int failedIndex)
    {
        failedIndex = -1;
        if (chain.IsEmpty) throw new ArgumentException("Expected at least one container.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        uint weight = item.Weight, other = item.Word10;
        for (int i = 0; i < chain.Length; i++)
        {
            var node = chain[i];
            bool player = i == playerIndex;
            uint limit = player ? unchecked(node.WeightCapacity * 2) : node.WeightCapacity;
            if (unchecked(node.Totals.Weight + weight) > limit)
            {
                failedIndex = i;
                return new(false, silent ? (ushort)0 : player ? (ushort)0x343 : (ushort)0x2be);
            }
            if (unchecked(node.Totals.Word10 + other) > node.Word10Capacity)
            {
                failedIndex = i;
                return new(false, silent ? (ushort)0 : player ? (ushort)0x344 : (ushort)0x2bd);
            }
            if ((node.Totals.Flags & 0x20) != 0) other = 0;
            if ((node.Totals.Flags & 0x10) != 0) weight = 0;
        }
        return new(true, 0);
    }
}
