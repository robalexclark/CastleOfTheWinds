namespace CastleOfTheWinds.Game;

public sealed record ContainerNode(byte Flags, IReadOnlyList<ContainerNode?> Children);

public static class InventoryNestingRules
{
    // Episode I 1068:04d4. shortcut: callers supply resolved acyclic trees; validate native handles when transfers are integrated.
    public static InventoryEntry Check(ReadOnlySpan<byte> destinationFlags, ContainerNode candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        bool scan = destinationFlags.IsEmpty;
        foreach (byte flags in destinationFlags)
            if ((flags & 6) == 2) { scan = true; break; }
        bool blocked = scan && ContainsRestricted(candidate);
        return new(!blocked, blocked ? (ushort)0x428 : (ushort)0);
    }

    static bool ContainsRestricted(ContainerNode node)
    {
        if ((node.Flags & 6) == 2) return true;
        foreach (var child in node.Children)
            if (child is not null && (child.Flags & 0x80) != 0 && ContainsRestricted(child)) return true;
        return false;
    }
}
