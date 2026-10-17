using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EntityCreationRules
{
    // Episode I 1098:0e20 fixed-species path used by the next area. Default mode0 handler has no further mutations.
    public static ushort Create(ReadOnlySpan<byte> template, ushort group, ushort worldLevel, ushort priceLevel, ushort discount,
        uint clock, ReadOnlySpan<byte> itemDefinitions, ref uint random, Func<byte[], ushort> allocate,
        Func<ushort> createContainer, Func<ushort, ushort, bool> append, Action<ushort> free)
    {
        if (template.Length < 38 || template.Length != 34 + template[18] * 4 || template[1] is not (6 or 7 or 51))
            throw new NotSupportedException("This entity's complete creation/initializer path is still being recovered.");
        if (group > 16) throw new ArgumentOutOfRangeException(nameof(group));
        ushort loot = Word(template, 8);
        if (loot is not (0 or 6)) throw new NotSupportedException("This creature's additional loot factory is still being recovered.");
        if (loot == 6 && itemDefinitions.Length < 0x20ce) throw new ArgumentException("Expected original item tables.", nameof(itemDefinitions));
        ArgumentNullException.ThrowIfNull(allocate); ArgumentNullException.ThrowIfNull(createContainer); ArgumentNullException.ThrowIfNull(append); ArgumentNullException.ThrowIfNull(free);
        var entity = template.ToArray(); ushort handle = allocate(entity); if (handle == 0) return 0;
        Put(entity, 28, handle); BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), clock);
        ushort health = Word(entity, 2), rolls = Word(entity, 4);
        for (int i = 0; i < rolls; i++) health = unchecked((ushort)(health + Next(ref random, 6)));
        Put(entity, 2, health); Put(entity, 4, health);
        if (loot == 0) { Put(entity, 8, 0); return handle; }
        if (Next(ref random, 4) == 0 && group != 16) { Put(entity, 8, 0); return handle; }
        ushort container = createContainer(); Put(entity, 8, container);
        if (container == 0) return handle;
        var coins = new byte[22]; coins[10] = 0x10; ushort item = allocate(coins);
        if (item != 0)
        {
            CurrencyFactoryRules.Create(loot - 5, worldLevel, priceLevel, discount, itemDefinitions, ref random).CopyTo(coins, 0);
            if (!append(container, item)) free(item);
        }
        return handle;
    }
    static ushort Next(ref uint random, ushort bound) { var next = OriginalRandomRules.Next(random, bound); random = next.State; return next.Value; }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
