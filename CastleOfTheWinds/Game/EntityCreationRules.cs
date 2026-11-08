using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public delegate ushort CreateThiefContents(ref uint random);
public delegate byte[] CreateEntityCurrencyItem(int denomination, ushort level, ref uint random);

public static class EntityCreationRules
{
    // Episode I 1098:0e20 base initialization; species0 supplies its own mode0 purse path.
    public static ushort Create(ReadOnlySpan<byte> template, ushort group, ushort worldLevel, ushort priceLevel, ushort discount,
        uint clock, ReadOnlySpan<byte> itemDefinitions, ref uint random, Func<byte[], ushort> allocate,
        Func<ushort> createContainer, Func<ushort, ushort, bool> append, Action<ushort> free, CreateGeneratedItem? createGeneratedItem = null,
        CreateThiefContents? createThiefContents = null, RandomStepProvider? randomStep = null,
        CreateEntityCurrencyItem? createCurrencyItem = null, bool genericSpeciesZeroLoot = false,
        bool allowUnmappedSummonGroup = false)
    {
        if (template.Length < 34 || template.Length != 34 + template[18] * 4)
            throw new NotSupportedException("This entity's complete creation/initializer path is still being recovered.");
        if (template[1] == 0 && createThiefContents is null && !genericSpeciesZeroLoot) throw new NotSupportedException("Species0's purse initializer is not connected.");
        if (group > 16 && !allowUnmappedSummonGroup) throw new ArgumentOutOfRangeException(nameof(group));
        ushort loot = Word(template, 8);
        if (loot is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11)) throw new NotSupportedException("This creature's additional loot factory is still being recovered.");
        if (loot is >= 1 and <= 5 && createGeneratedItem is null) throw new NotSupportedException("This creature's random item loot factory is not connected.");
        if (loot == 11 && createGeneratedItem is null) throw new NotSupportedException("This creature's rare loot factory is not connected.");
        if (loot != 0 && itemDefinitions.Length < 0x20ce) throw new ArgumentException("Expected original item tables.", nameof(itemDefinitions));
        ArgumentNullException.ThrowIfNull(allocate); ArgumentNullException.ThrowIfNull(createContainer); ArgumentNullException.ThrowIfNull(append); ArgumentNullException.ThrowIfNull(free);
        var entity = template.ToArray(); ushort handle = allocate(entity); if (handle == 0) return 0;
        Put(entity, 28, handle); BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), clock);
        ushort health = Word(entity, 2), rolls = Word(entity, 4);
        for (int i = 0; i < rolls; i++) health = unchecked((ushort)(health + Next(ref random, 6, randomStep)));
        Put(entity, 2, health); Put(entity, 4, health);
        if (entity[1] == 0 && !genericSpeciesZeroLoot) { Put(entity, 8, createThiefContents!(ref random)); return handle; }
        if (loot == 0) { Put(entity, 8, 0); return handle; }
        if (Next(ref random, 4, randomStep) == 0 && group != 16) { Put(entity, 8, 0); return handle; }
        ushort container = createContainer(); Put(entity, 8, container);
        if (container == 0) return handle;
        if (loot is >= 1 and <= 5)
        {
            for (int index = 0; index < loot; index++)
            {
                ushort item = createGeneratedItem!(new(0, 0, 0, worldLevel), ref random);
                if (item != 0 && !append(container, item)) { free(item); return handle; }
            }
            return handle;
        }
        if (loot == 11)
        {
            ushort item = 0;
            if (Next(ref random, 2, randomStep) != 0)
            {
                item = createGeneratedItem!(new(0, 0, 8, worldLevel), ref random);
                if (item != 0 && !append(container, item)) { free(item); return handle; }
            }
            ushort pack = 0;
            if (Next(ref random, 2, randomStep) != 0)
            {
                pack = createGeneratedItem!(new(0x20, 7, 0x10, worldLevel), ref random);
                if (pack != 0 && !append(container, pack)) { free(pack); return handle; }
            }
            for (int index = 0; index < 2; index++)
            {
                item = createGeneratedItem!(new(0, 0, 0, worldLevel), ref random);
                if (item == 0) continue;
                if (!append(pack == 0 ? container : pack, item) && (pack == 0 || !append(container, item))) free(item);
            }
            return handle;
        }
        var coins = new byte[22]; coins[10] = 0x10; ushort coinItem = allocate(coins);
        if (coinItem != 0)
        {
            var generated = createCurrencyItem is null
                ? loot == 10 ? CurrencyFactoryRules.CreateRandom(0, worldLevel, priceLevel, discount, itemDefinitions, ref random)
                    : CurrencyFactoryRules.Create(loot - 5, worldLevel, priceLevel, discount, itemDefinitions, ref random)
                : createCurrencyItem(loot == 10 ? 0 : loot - 5, worldLevel, ref random);
            generated.CopyTo(coins, 0);
            if (!append(container, coinItem)) free(coinItem);
        }
        return handle;
    }
    static ushort Next(ref uint random, ushort bound, RandomStepProvider? randomStep)
    {
        var next = (randomStep ?? OriginalRandomRules.Next)(random, bound); random = next.State; return next.Value;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
