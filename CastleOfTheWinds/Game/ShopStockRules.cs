namespace CastleOfTheWinds.Game;

public readonly record struct ShopItemRequest(ushort Mode, ushort Subtype, ushort Kind, ushort Level);

public static class ShopStockRules
{
    // Episode I 1088:07ee. Earlier successful appends remain committed if allocation or insertion fails.
    public static ushort Create(ushort shop, ushort level, ReadOnlySpan<byte> counts, ReadOnlySpan<ShopItemRequest> fixedItems,
        ref uint random, Func<ushort> allocate, Func<ShopItemRequest, ushort> create, Action<ushort> identify,
        Func<ushort, ushort, bool> append)
    {
        Validate(shop, counts);
        if (fixedItems.Length != 6) throw new ArgumentException("Expected six original fixed shop items.", nameof(fixedItems));
        ArgumentNullException.ThrowIfNull(allocate); ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(identify); ArgumentNullException.ThrowIfNull(append);
        ushort container = allocate();
        if (container == 0) return 0;
        if (shop == 0)
            foreach (var request in fixedItems)
                if (!Add(container, request, create, identify, append)) return container;
        for (ushort kind = 0; kind < 22; kind++)
            for (int count = 0; count < counts[kind]; count++)
                if (!Add(container, new(shop == 0 ? (ushort)3 : (ushort)2, 0, kind,
                    (ushort)(Next(ref random, level == 0 ? (ushort)3 : (ushort)7) + 1)), create, identify, append)) return container;
        return container;
    }

    // Episode I 1088:090e. Successful append callbacks update stock; timestamp updates belong to the caller.
    // shortcut: callbacks supply item generation/insertion/disposal; integrate their complete native paths before enabling merchant gameplay.
    public static void Restock(ushort shop, ushort level, uint clock, uint lastVisit, ushort container, IList<ushort> stock,
        ReadOnlySpan<byte> counts, ref uint random, Func<ShopItemRequest, ushort> create, Action<ushort> identify,
        Func<ushort, ushort, bool> append, Action<ushort> release)
    {
        Validate(shop, counts);
        ArgumentNullException.ThrowIfNull(stock); ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(identify); ArgumentNullException.ThrowIfNull(append); ArgumentNullException.ThrowIfNull(release);
        if (container == 0 || stock.Count > 255) throw new ArgumentOutOfRangeException(nameof(container));
        // Native division is unsigned, then only AX is used as a signed 16-bit value before clamping.
        short quantity = unchecked((short)(unchecked(clock - lastVisit) / 54000));
        if (quantity > 15) quantity = 15;
        if (quantity == 0) return;
        int remove = Math.Max(0, (int)unchecked((short)(stock.Count + quantity - 15)));
        if (remove > stock.Count)
            throw new NotSupportedException("The original signed stock-count overflow would remove beyond the inventory; state is unchanged.");
        for (int i = 0; i < remove; i++)
        {
            int index = Next(ref random, (ushort)stock.Count); ushort handle = stock[index];
            stock.RemoveAt(index); release(handle);
        }
        ushort total = 0;
        foreach (byte count in counts) total += count;
        for (int i = 0; i < quantity; i++)
        {
            int choice = Next(ref random, total); ushort kind = 0;
            while (kind < 22 && choice >= counts[kind]) choice -= counts[kind++];
            var request = new ShopItemRequest(shop == 0 ? (ushort)3 : (ushort)2, 0, kind,
                (ushort)(Next(ref random, level == 0 ? (ushort)3 : (ushort)7) + 1));
            if (!Add(container, request, create, identify, append)) return;
        }
    }

    static bool Add(ushort container, ShopItemRequest request, Func<ShopItemRequest, ushort> create,
        Action<ushort> identify, Func<ushort, ushort, bool> append)
    {
        ushort item = create(request);
        if (item == 0) return false;
        identify(item);
        return append(container, item);
    }
    static ushort Next(ref uint random, ushort bound)
    {
        var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value;
    }
    static void Validate(ushort shop, ReadOnlySpan<byte> counts)
    {
        if (shop is not (0 or 1 or 4 or 5 or 6 or 7)) throw new ArgumentOutOfRangeException(nameof(shop));
        if (counts.Length != 22 || !counts.ContainsAnyExcept((byte)0)) throw new ArgumentException("Expected a nonempty 22-kind stock table.", nameof(counts));
    }
}
