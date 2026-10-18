using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public delegate ushort CreateThiefContents(ref uint random);

public static class EntityCreationRules
{
    // Episode I 1098:0e20 base initialization; species0 supplies its own mode0 purse path.
    public static ushort Create(ReadOnlySpan<byte> template, ushort group, ushort worldLevel, ushort priceLevel, ushort discount,
        uint clock, ReadOnlySpan<byte> itemDefinitions, ref uint random, Func<byte[], ushort> allocate,
        Func<ushort> createContainer, Func<ushort, ushort, bool> append, Action<ushort> free, CreateGeneratedItem? createGeneratedItem = null,
        CreateThiefContents? createThiefContents = null)
    {
        if (template.Length < 34 || template.Length != 34 + template[18] * 4)
            throw new NotSupportedException("This entity's complete creation/initializer path is still being recovered.");
        if (template[1] == 0 && createThiefContents is null) throw new NotSupportedException("Species0's purse initializer is not connected.");
        if (group > 16) throw new ArgumentOutOfRangeException(nameof(group));
        ushort loot = Word(template, 8);
        if (loot is not (0 or 1 or 6 or 7 or 8 or 9 or 10)) throw new NotSupportedException("This creature's additional loot factory is still being recovered.");
        if (loot == 1 && createGeneratedItem is null) throw new NotSupportedException("This creature's random item loot factory is not connected.");
        if (loot != 0 && itemDefinitions.Length < 0x20ce) throw new ArgumentException("Expected original item tables.", nameof(itemDefinitions));
        ArgumentNullException.ThrowIfNull(allocate); ArgumentNullException.ThrowIfNull(createContainer); ArgumentNullException.ThrowIfNull(append); ArgumentNullException.ThrowIfNull(free);
        var entity = template.ToArray(); ushort handle = allocate(entity); if (handle == 0) return 0;
        Put(entity, 28, handle); BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), clock);
        ushort health = Word(entity, 2), rolls = Word(entity, 4);
        for (int i = 0; i < rolls; i++) health = unchecked((ushort)(health + Next(ref random, 6)));
        Put(entity, 2, health); Put(entity, 4, health);
        if (entity[1] == 0) { Put(entity, 8, createThiefContents!(ref random)); return handle; }
        if (loot == 0) { Put(entity, 8, 0); return handle; }
        if (Next(ref random, 4) == 0 && group != 16) { Put(entity, 8, 0); return handle; }
        ushort container = createContainer(); Put(entity, 8, container);
        if (container == 0) return handle;
        if (loot == 1)
        {
            ushort lootItem = createGeneratedItem!(new(0, 0, 0, worldLevel), ref random);
            if (lootItem != 0 && !append(container, lootItem)) free(lootItem);
            return handle;
        }
        var coins = new byte[22]; coins[10] = 0x10; ushort item = allocate(coins);
        if (item != 0)
        {
            var generated = loot == 10 ? CurrencyFactoryRules.CreateRandom(0, worldLevel, priceLevel, discount, itemDefinitions, ref random)
                : CurrencyFactoryRules.Create(loot - 5, worldLevel, priceLevel, discount, itemDefinitions, ref random);
            generated.CopyTo(coins, 0);
            if (!append(container, item)) free(item);
        }
        return handle;
    }
    static ushort Next(ref uint random, ushort bound) { var next = OriginalRandomRules.Next(random, bound); random = next.State; return next.Value; }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
