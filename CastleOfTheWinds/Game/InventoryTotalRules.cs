namespace CastleOfTheWinds.Game;

public readonly record struct ContainerTotals(byte Flags, uint Weight, uint Word10);

public static class InventoryTotalRules
{
    // Episode I 1068:044a. The caller resolves a nonempty acyclic chain from inner to outer container.
    public static bool Change(Span<ContainerTotals> chain, uint weight, uint word10, ushort add, int playerIndex)
    {
        if (chain.IsEmpty) throw new ArgumentException("Expected at least one container.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        if (add == 0) { weight = unchecked(0u - weight); word10 = unchecked(0u - word10); }
        for (int i = 0; i < chain.Length; i++)
        {
            var node = chain[i];
            chain[i] = node with { Weight = unchecked(node.Weight + weight), Word10 = unchecked(node.Word10 + word10) };
            if ((node.Flags & 0x20) != 0) word10 = 0;
            if ((node.Flags & 0x10) != 0) weight = 0;
        }
        return playerIndex == chain.Length - 1;
    }
}
