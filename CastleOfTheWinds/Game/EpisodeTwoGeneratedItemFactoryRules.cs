using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoGeneratedItemFactoryRules
{
    public static ushort CreateTemplate(ReadOnlySpan<byte> itemSegment, byte template,
        ushort gameTimeLow, ushort gameTimeHigh, ReadOnlySpan<byte> data, ReadOnlySpan<byte> definitions,
        ref uint random, Func<byte[], ushort> allocate, Func<ushort> createContainer,
        Func<ushort, ushort, bool> append, Action<ushort> free,
        Func<uint, (ushort Handle, uint Random)>? createRandomItem = null,
        Func<byte, ushort, uint, uint>? initializeModeZero = null,
        Func<ushort, ushort, ushort, ushort, uint, (ushort Handle, uint Random)>? createRandomItemWithParameters = null,
        Func<ushort, ushort, ushort, bool>? appendWithMode = null)
    {
        ArgumentNullException.ThrowIfNull(allocate);
        ArgumentNullException.ThrowIfNull(createContainer);
        ArgumentNullException.ThrowIfNull(append);
        ArgumentNullException.ThrowIfNull(free);
        int tableEntry = 0x11B8 + template * 2;
        if (tableEntry + 2 > itemSegment.Length) throw new ArgumentException("C2 item-template table is truncated.", nameof(itemSegment));
        int source = BinaryPrimitives.ReadUInt16LittleEndian(itemSegment[tableEntry..]);
        if (source == 0 || source + 0x14 > itemSegment.Length)
            throw new NotSupportedException("C2 generated-item template is absent or truncated.");
        int length = itemSegment[source + 0x12] * 4 + 0x22;
        if (source + length > itemSegment.Length || length < 0x1E)
            throw new InvalidDataException("C2 generated-item template length is invalid.");
        ushort contents = Word(itemSegment, source + 8);
        if (contents > 11)
            throw new NotSupportedException($"C2 generated-item template {template} has unrecovered nested loot code {contents}.");
        if (contents is >= 1 and <= 5 && createRandomItem is null)
            throw new NotSupportedException("C2 generated-item nested random loot requires the native item factory.");
        if (contents >= 6 && (data.Length < 0x4D68 || definitions.Length < 0x20A0))
            throw new ArgumentException("Expected complete C2 data and currency tables before creating nested loot.");

        byte[] record = itemSegment.Slice(source, length).ToArray();
        ushort handle = allocate(record);
        if (handle == 0) return 0;
        Put(record, 0x0E, gameTimeLow);
        Put(record, 0x10, gameTimeHigh);
        Put(record, 0x1C, handle);
        ushort amount = Word(record, 2);
        for (int i = Word(record, 4); i != 0; i--)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(random, 6);
            random = draw.State;
            amount = unchecked((ushort)(amount + draw.Value));
        }
        Put(record, 2, amount);
        Put(record, 4, amount);
        if (contents == 0) { Put(record, 8, 0); return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero); }
        RandomStep contentsDraw = EpisodeTwoRandomRules.Next(random, 4);
        random = contentsDraw.State;
        if (contentsDraw.Value == 0) { Put(record, 8, 0); return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero); }

        ushort container = createContainer();
        Put(record, 8, container);
        if (container == 0) return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero);
        if (contents <= 5)
        {
            for (int i = 0; i < contents; i++)
            {
                (ushort child, uint childRandom) = createRandomItem!(random);
                random = childRandom;
                if (child != 0 && !append(container, child))
                {
                    free(child);
                    break;
                }
            }
            return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero);
        }
        if (contents == 11)
        {
            if (createRandomItemWithParameters is null || appendWithMode is null)
                throw new NotSupportedException("C2 generated-item loot code 11 requires the native parameterized item factory and mode-aware append.");
            int nestedLevelOffset = 0x3d98 + Word(data, 0x0096) * 0x24;
            if (nestedLevelOffset + 2 > data.Length)
                throw new ArgumentException("C2 level record is truncated.", nameof(data));
            ushort depth = Word(data, nestedLevelOffset);
            RandomStep firstChance = EpisodeTwoRandomRules.Next(random, 2);
            random = firstChance.State;
            bool fallback = firstChance.Value == 0;
            if (!fallback)
            {
                (ushort child, uint childRandom) = createRandomItemWithParameters(0, 0, 8,
                    depth, random);
                random = childRandom;
                if (child == 0) fallback = true;
                else
                {
                    fallback = Append(container, child, 0);
                    if (!fallback) free(child);
                }
            }
            ushort special = 0;
            if (fallback)
            {
                RandomStep secondChance = EpisodeTwoRandomRules.Next(random, 2);
                random = secondChance.State;
                if (secondChance.Value != 0)
                {
                    (special, random) = createRandomItemWithParameters(0x20, 7, 16,
                        depth, random);
                    if (special != 0 && !Append(container, special, 0))
                    {
                        free(special);
                        return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero);
                    }
                }

                for (int i = 0; i < 2; i++)
                {
                    (ushort child, uint childRandom) = createRandomItemWithParameters(0, 0, 0,
                        depth, random);
                    random = childRandom;
                    if (child == 0) continue;
                    ushort target = special == 0 ? container : special;
                    if (Append(target, child, 0)) continue;
                    if (special == 0) continue;
                    if (Append(container, child, 1)) continue;
                    free(child);
                    break;
                }
            }
            return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero);

            bool Append(ushort parent, ushort child, ushort mode)
                => appendWithMode(parent, child, mode);
        }
        var emptyCurrency = new byte[22];
        emptyCurrency[10] = 0x10;
        ushort currencyHandle = allocate(emptyCurrency);
        if (currencyHandle == 0) return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero);
        ushort level = Word(data, 0x0096);
        int levelRecord = 0x3D98 + level * 0x24;
        if (levelRecord + 2 > data.Length) throw new ArgumentException("C2 level record is truncated.", nameof(data));
        int denomination = contents == 10 ? 0 : contents - 5;
        byte[] currency = EpisodeTwoCurrencyFactoryRules.Create(denomination, Word(data, levelRecord), data,
            definitions, ref random);
        currency.CopyTo(emptyCurrency, 0);
        if (!append(container, currencyHandle)) free(currencyHandle);
        return Finish(handle, itemSegment[source + 1], template, ref random, initializeModeZero);
    }

    static ushort Finish(ushort handle, byte actionClass, byte template, ref uint random,
        Func<byte, ushort, uint, uint>? initializeModeZero)
    {
        if (actionClass == 1)
        {
            if (initializeModeZero is null)
                throw new NotSupportedException($"C2 generated-item template {template} requires native 1078:2206 mode-0 initialization.");
            random = initializeModeZero(template, handle, random);
        }
        return handle;
    }

    public static uint InitializeActionClassOne(byte template, ushort handle, ReadOnlySpan<byte> definitions,
        ReadOnlySpan<byte> data, ReadOnlySpan<byte> spellPrices, ReadOnlySpan<byte> randomKindThresholds,
        uint random, Func<byte[], ushort> allocate, Func<ushort, byte[]> resolve,
        Func<ushort> createContainer, Func<ushort, ushort, bool> append,
        Func<ushort, ushort, bool> stackCoin, Action<ushort> free)
    {
        ArgumentNullException.ThrowIfNull(allocate);
        ArgumentNullException.ThrowIfNull(resolve);
        ArgumentNullException.ThrowIfNull(createContainer);
        ArgumentNullException.ThrowIfNull(append);
        ArgumentNullException.ThrowIfNull(stackCoin);
        ArgumentNullException.ThrowIfNull(free);
        if (template != 1 || definitions.Length < 0xe98 || data.Length < 0x4e21 ||
            spellPrices.Length < 0x362 || randomKindThresholds.Length < 42)
            throw new NotSupportedException($"C2 generated-item template {template} requires unrecovered 1078:2206 mode-0 initialization.");

        byte[] item = resolve(handle);
        ushort container = createContainer();
        Put(item, 8, container);
        if (container == 0) return random;

        ushort purse = EpisodeTwoRandomItemFactoryRules.CreateKindSixteen(2, 0, 13, definitions, data,
            spellPrices, randomKindThresholds, ref random, allocate, append, free);
        byte[] purseRecord = resolve(purse);
        for (int slot = 0; slot < 4; slot++)
        {
            byte[] coin = new byte[22];
            coin[0] = 18; coin[1] = checked((byte)(slot + 1)); coin[9] = 9; coin[10] = 0x10;
            ushort coinHandle = allocate(coin);
            Put(purseRecord, 43 + slot * 5, coinHandle);
        }
        if (!append(container, purse))
        {
            free(purse);
            return random;
        }

        byte[] temporaryCoin = new byte[22];
        temporaryCoin[10] = 0x10;
        ushort temporaryHandle = allocate(temporaryCoin);
        for (byte subtype = 1; subtype <= 2; subtype++)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(random, subtype == 1 ? (ushort)100 : (ushort)10);
            random = draw.State;
            temporaryCoin[0] = 18; temporaryCoin[1] = subtype; temporaryCoin[9] |= 9;
            Put(temporaryCoin, 0x12, checked((ushort)(draw.Value + 10)));
            _ = stackCoin(purse, temporaryHandle);
        }
        free(temporaryHandle);
        return random;
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset)
        => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    static void Put(Span<byte> data, int offset, ushort value)
        => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
