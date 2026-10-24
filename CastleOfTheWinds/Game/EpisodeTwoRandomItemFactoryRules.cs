using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoRandomItemFactoryRules
{
    public delegate ushort NestedRandomItemFactory(ushort kind, ushort mode, ushort level, ref uint random);

    // Episode II 1058:0e92 category 17.
    public static byte[] CreateKindSeventeen(ushort subtype)
    {
        var item = new byte[22];
        item[0] = 17;
        item[1] = (byte)subtype;
        item[9] = 1;
        item[10] = 0x10;
        Put(item, 2, 10);
        return item;
    }

    // Episode II 1058:12d4 category 19.
    public static byte[] CreateKindNineteen(ushort subtype)
    {
        var item = new byte[22];
        item[0] = 19;
        item[1] = (byte)subtype;
        item[8] = 0x20;
        item[10] = 0x10;
        if (!EpisodeTwoItemPropertyRules.Append(ref item, 4, 0, 0, 0, 0, 0) ||
            !EpisodeTwoItemPropertyRules.Append(ref item, 0, 0x6d, 0, 0x0d, 0x7c, 4))
            throw new InvalidDataException("C2 kind-nineteen property allocation failed.");
        return item;
    }

    // Episode II 1058:0470 category 15.
    public static ushort CreateKindFifteen(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> spellPrices, ReadOnlySpan<byte> contributionTables, ref uint random,
        Func<byte[], ushort> allocate, Func<ushort, ushort, ushort, bool> append, Action<ushort> free)
    {
        ArgumentNullException.ThrowIfNull(allocate);
        ArgumentNullException.ThrowIfNull(append);
        ArgumentNullException.ThrowIfNull(free);
        if (definitions.Length < 0x69a || spellPrices.Length < 0x362 || contributionTables.Length < 0x7d0)
            throw new ArgumentException("C2 kind-fifteen item tables are truncated.");
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x194, 6), level, ref state);
        subtype = (byte)subtype;
        if (subtype > 5)
            throw new NotSupportedException($"C2 kind-fifteen subtype {subtype} is outside the recovered six-entry table.");
        int row = 0x635 + subtype * 14;
        int slots = Word(definitions, row);
        var parent = new byte[40 + slots * 5];
        parent[0] = 15;
        parent[1] = (byte)subtype;
        parent[9] = 0xc1;
        Put(parent, 2, Word(definitions, row + 2));
        Put(parent, 4, Word(definitions, row + 4));
        Put(parent, 0x0c, 300);
        Put(parent, 0x10, 300);
        Put(parent, 0x14, Word(definitions, row + 6));
        Put(parent, 0x18, Word(definitions, row + 10));
        Put(parent, 0x26, (ushort)slots);
        Put(parent, 0x24, (ushort)slots);
        if (subtype == 4)
            for (int slot = 0; slot < slots - 2; slot++)
                parent[0x32 + slot * 5] = (byte)((parent[0x32 + slot * 5] & (slot % 2 == 0 ? 0x81 : 0x82)) | (slot % 2 == 0 ? 1 : 2));
        else if (subtype == 5)
            for (int slot = 0; slot < slots - 2; slot++)
                parent[0x32 + slot * 5] = (byte)((parent[0x32 + slot * 5] & 0x83) | 3);

        ushort handle = allocate(parent);
        if (handle == 0) { random = state; return 0; }
        if (subtype != 0 && (mode & 0x20) != 0)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                if ((mode & 0x80) == 0)
                {
                    RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                    state = chance.State;
                    if (chance.Value >= 0x22) continue;
                }
                ushort childKind = (ushort)(slot + 1);
                byte[] childRecord = childKind switch
                {
                    1 => CreateKindOne(mode, level, 0, definitions, ref state),
                    2 => CreateKindTwo(mode, level, 0, definitions, spellPrices, ref state),
                    _ => throw new NotSupportedException($"C2 kind-fifteen nested item category {childKind} is not recovered.")
                };
                ushort child = allocate(childRecord);
                if (child != 0 && append(handle, child, (ushort)slot)) continue;
                if (child != 0) free(child);
            }
        }
        random = state;
        return handle;
    }

    // Episode II 1058:0a58 random category 16 and nested-item construction.
    public static ushort CreateKindSixteen(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> data, ReadOnlySpan<byte> spellPrices,
        ReadOnlySpan<byte> randomKindThresholds,
        ref uint random, Func<byte[], ushort> allocate, Func<ushort, ushort, bool> append, Action<ushort> free,
        NestedRandomItemFactory? nestedFactory = null)
    {
        ArgumentNullException.ThrowIfNull(allocate);
        ArgumentNullException.ThrowIfNull(append);
        ArgumentNullException.ThrowIfNull(free);
        if (definitions.Length < 0xe98 || data.Length < 0x4e21 || spellPrices.Length < 0x362 ||
            randomKindThresholds.Length < 42)
            throw new ArgumentException("C2 kind-sixteen item tables are truncated.");

        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x22a, 14), level, ref state);
        while (((mode & 4) != 0 && subtype < 10) || ((mode & 1) != 0 && subtype is 10 or 11))
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x22a, 14), level, ref state);
        subtype = (byte)subtype;
        int row = 0xc82 + subtype * 0x26;
        // Native 1050:00a8 starts these containers at 0x2d; appends grow them in five-byte slots.
        var parent = new byte[subtype == 13 ? 0x41 : 0x2d];
        parent[0] = 16;
        parent[1] = (byte)subtype;
        parent[9] = 0x80;
        Put(parent, 0x14, ushort.MaxValue);
        Put(parent, 0x16, ushort.MaxValue);
        Put(parent, 0x18, ushort.MaxValue);
        Put(parent, 0x1a, ushort.MaxValue);
        Put(parent, 0x26, 1);
        Put(parent, 2, Word(definitions, row));
        Put(parent, 4, Word(definitions, row + 2));
        for (int offset = 0; offset < 12; offset++)
            Put(parent, 0x0c + offset * 2, Word(definitions, row + 4 + offset * 2));
        parent[9] = (byte)(((parent[9] & ~0x30) | ((definitions[subtype * 0x26 + 0xc7e] & 1) << 4) |
            ((definitions[subtype * 0x26 + 0xc80] & 1) << 5) | 1));
        if (subtype is >= 10 and <= 12) Put(parent, 8, (ushort)((Word(parent, 8) & 0xfbff) | 0x200));
        if (subtype == 13)
        {
            // Native 1058:0a58 resizes this subtype and initializes four purse slots.
            parent[9] |= 0x40;
            Put(parent, 0x24, 4);
            Put(parent, 0x26, 4);
            for (int offset = 0x28; offset < 0x3c; offset += 5)
            {
                uint value = BinaryPrimitives.ReadUInt32LittleEndian(parent.AsSpan(offset));
                BinaryPrimitives.WriteUInt32LittleEndian(parent.AsSpan(offset), (value & 0xff92) | 0x12);
            }
        }

        ushort handle = allocate(parent);
        if (handle == 0)
        {
            random = state;
            return 0;
        }
        if (subtype != 0 && (mode & 0x20) != 0)
        {
            for (int slot = 0; slot < 3; slot++)
            {
                ushort childKind = Word(definitions, row + 0x1c + slot * 2);
                if (childKind == 0) continue;
                if ((mode & 0x80) == 0)
                {
                    RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                    state = chance.State;
                    if (chance.Value > 49) continue;
                }
                if (childKind == 0x15)
                    childKind = EpisodeTwoRandomItemKindRules.Select(randomKindThresholds, 0, level, ref state);
                ushort child;
                if (childKind is 15 or 16)
                    child = (nestedFactory ?? throw new NotSupportedException(
                        $"C2 kind-sixteen nested category {childKind} requires the heap-backed item dispatcher."))
                        (childKind, mode, level, ref state);
                else
                    child = allocate(CreateNestedItem(childKind, mode, level, definitions, data, spellPrices, ref state));
                if (child != 0 && !append(handle, child)) free(child);
            }
        }
        random = state;
        return handle;
    }

    static byte[] CreateNestedItem(ushort kind, ushort mode, ushort level, ReadOnlySpan<byte> definitions,
        ReadOnlySpan<byte> data, ReadOnlySpan<byte> spellPrices, ref uint random) => kind switch
    {
        1 => CreateKindOne(mode, level, 0, definitions, ref random),
        2 => CreateKindTwo(mode, level, 0, definitions, spellPrices, ref random),
        3 => CreateKindThree(mode, level, 0, definitions, ref random),
        4 => CreateKindFour(mode, level, 0, definitions, ref random),
        5 => CreateKindFive(mode, level, 0, definitions, ref random),
        6 => CreateKindSix(mode, level, 0, definitions, data, ref random),
        7 => CreateKindSeven(mode, level, 0, definitions, data, ref random),
        8 => CreateKindEight(mode, level, 0, definitions, ref random),
        9 => CreateKindNine(mode, level, 0, definitions, ref random),
        10 => CreateKindTen(mode, level, 0, definitions, ref random),
        11 => CreateKindEleven(mode, level, 0, definitions, ref random),
        12 => CreateKindTwelve(mode, level, 0, definitions, ref random),
        13 => CreateKindThirteen(mode, level, 0, definitions, ref random),
        14 => CreateKindFourteen(mode, level, 0, definitions, ref random),
        18 => EpisodeTwoCurrencyFactoryRules.Create(0, level, data, definitions, ref random),
        _ => throw new NotSupportedException($"C2 kind-sixteen nested item category {kind} is not recovered.")
    };

    // Episode II 1058:23bc and its 1058:2658 effect-stack helper.
    public static byte[] CreateKindSix(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> data, ref uint random)
    {
        if (definitions.Length < 0x29b3 || data.Length < 0x4e21)
            throw new ArgumentException("C2 kind-six item tables are truncated.");
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x1ef, 18), level, ref state);

        int entry = 0x24ac + subtype * 10;
        var item = new byte[22];
        item[0] = 6;
        item[1] = (byte)subtype;
        item[8] = 0x80;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 2));
        Put(item, 4, Word(definitions, entry + 4));
        if (subtype == 0) item[9] |= 1;

        if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, Word(definitions, entry + 6),
                Word(definitions, entry + 8), Word(definitions, entry), 0x0d, 3))
            throw new InvalidDataException("C2 kind-six base property allocation failed.");
        if (subtype != 0 && (mode & 1) == 0)
        {
            bool apply = (mode & 0x0c) != 0;
            if (!apply)
            {
                RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                state = chance.State;
                apply = chance.Value < (level + 10) * 2;
            }
            if (apply)
            {
                RandomStep stack = EpisodeTwoRandomRules.Next(state, level);
                state = stack.State;
                ApplyKindSixEffects(mode, (ushort)(stack.Value + 1), definitions, data, ref item, ref state);
            }
        }

        random = state;
        return item;
    }

    // Episode II 1058:1838 category 13.
    public static byte[] CreateKindThirteen(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x1972) throw new ArgumentException("C2 kind-thirteen item tables are truncated.", nameof(definitions));
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x179, 7), level, ref state);
        while (true)
        {
            if ((mode & 1) != 0) subtype = 0;
            if ((mode & 0x0c) == 0 || subtype != 3) break;
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x179, 7), level, ref state);
        }

        int entry = 0x1948 + subtype * 6;
        var item = new byte[22];
        item[0] = 13;
        item[1] = (byte)subtype;
        item[8] = 0x80;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 2));
        Put(item, 4, Word(definitions, entry + 4));
        int modifier = 1;
        ushort offset = 0;
        if (subtype != 0 && subtype != 6)
        {
            modifier = ApplyNativeModifier(mode, 16, level, item, ref state) * 5;
            if (subtype != 1) offset = 8;
        }
        ushort property = Word(definitions, entry);
        if (property != 0 && !EpisodeTwoItemPropertyRules.Append(ref item, 0, offset, 0,
                unchecked((ushort)modifier), property, 3))
            throw new InvalidDataException("C2 kind-thirteen property allocation failed.");
        random = state;
        return item;
    }

    // Episode II 1058:02ac category 7.
    public static byte[] CreateKindSeven(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> data, ref uint random)
    {
        if (definitions.Length < 0x46c || data.Length < 0x4e22)
            throw new ArgumentException("C2 kind-seven item tables are truncated.");
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x29a, 11), level, ref state);

        int entry = 0x424 + subtype * 6;
        var item = new byte[22];
        item[0] = 7;
        item[1] = (byte)subtype;
        item[8] = 0x80;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 2));
        Put(item, 4, Word(definitions, entry + 4));
        int modifier = 0;
        if (subtype == 0) item[9] |= 1;
        else if ((mode & 1) == 0)
        {
            bool apply = (mode & 0x0c) != 0;
            if (!apply)
            {
                RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                state = chance.State;
                apply = chance.Value < (level + 10) * 2;
            }
            if (apply) modifier = ApplyNativeModifier(mode, 15, level, item, ref state);
        }

        if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, Word(definitions, entry), 0x38, 3))
            throw new InvalidDataException("C2 kind-seven base property allocation failed.");
        if (modifier != 0 && !EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0,
                unchecked((ushort)(modifier * 5)), 3, 3))
            throw new InvalidDataException("C2 kind-seven modifier property allocation failed.");
        if (modifier != 0)
        {
            bool addEffect = (mode & 0x10) != 0;
            if (!addEffect)
            {
                RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                state = chance.State;
                addEffect = chance.Value < level * 3;
            }
            if (addEffect)
            {
                RandomStep effect = EpisodeTwoRandomRules.Next(state, 5);
                state = effect.State;
                ushort adjustment = modifier < 0 ? ushort.MaxValue : (ushort)1;
                if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, adjustment,
                        Word(definitions, 0x466 + effect.Value * 2), 3))
                    throw new InvalidDataException("C2 kind-seven effect property allocation failed.");
                if (modifier > 0)
                {
                    uint value = ((uint)Word(item, 4) << 16) | Word(item, 2);
                    // Native1058:0408 adds an immediate here, not the contents of DS:4e20.
                    value = unchecked(value + 0x4e20);
                    Put(item, 2, (ushort)value);
                    Put(item, 4, (ushort)(value >> 16));
                }
            }
        }
        random = state;
        return item;
    }

    // Episode II 1058:2100 category 3.
    public static byte[] CreateKindThree(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x23a) throw new ArgumentException("C2 kind-three item tables are truncated.", nameof(definitions));
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x180, 20), level, ref state);
        while (true)
        {
            if ((mode & 1) != 0) subtype = 0;
            if ((mode & 0x0e) == 0) break;
            ushort restricted = subtype is 0 or 6 or 7 or 12 or 15 ? (ushort)(mode & 6) : (ushort)(mode & 8);
            if (restricted == 0) break;
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x180, 20), level, ref state);
        }

        int entry = 0x22a3 + subtype * 14;
        var item = new byte[22];
        item[0] = 3;
        item[1] = (byte)subtype;
        item[8] = 0x40;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 4));
        Put(item, 4, Word(definitions, entry + 6));
        ushort property = Word(definitions, entry);
        if (property != 0)
        {
            uint total = 50;
            for (int i = 0; i < 4; i++)
            {
                RandomStep draw = EpisodeTwoRandomRules.Next(state, level);
                state = draw.State;
                total += draw.Value;
            }
            ushort divisor = Word(definitions, entry + 12);
            if (divisor == 0) throw new NotSupportedException("C2 kind-three property has a zero native divisor.");
            ushort magnitude = (ushort)(total / divisor);
            item[8] |= 0x20;
            uint multiplier = ((uint)Word(definitions, entry + 10) << 16) | Word(definitions, entry + 8);
            uint value = unchecked(multiplier * magnitude);
            value = unchecked(value + (((uint)Word(item, 4) << 16) | Word(item, 2)));
            Put(item, 2, (ushort)value);
            Put(item, 4, (ushort)(value >> 16));
            Put(item, 8, (ushort)(Word(item, 8) | 0x0200));
            if (!EpisodeTwoItemPropertyRules.Append(ref item, magnitude, 0, 0, 0, 0, 0))
                throw new InvalidDataException("C2 kind-three value property allocation failed.");
            ushort adjustment = subtype == 7 ? ushort.MaxValue : (ushort)0;
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, adjustment, (ushort)(short)(sbyte)(adjustment >> 8),
                    Word(definitions, entry + 2), property, 4))
                throw new InvalidDataException("C2 kind-three effect property allocation failed.");
        }
        random = state;
        return item;
    }

    // Episode II 1058:1df0 kind4; the selector and subtype rows are in CS.
    public static byte[] CreateKindFour(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x1fab) throw new ArgumentException("C2 kind-four item tables are truncated.", nameof(definitions));
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x2a5, 7), level, ref state);
        while (true)
        {
            if ((mode & 1) != 0) { subtype = 0; break; }
            if ((mode & 8) != 0) { subtype = 3; break; }
            if ((mode & 6) == 0 || subtype != 3) break;
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x2a5, 7), level, ref state);
        }

        int entry = 0x1f49 + subtype * 14;
        var item = new byte[22];
        item[0] = 4;
        item[1] = checked((byte)subtype);
        item[8] = 0x40;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 4));
        Put(item, 4, Word(definitions, entry + 6));
        if (Word(definitions, entry) != 0)
        {
            RandomStep first = EpisodeTwoRandomRules.Next(state, (ushort)(level >> 1));
            RandomStep second = EpisodeTwoRandomRules.Next(first.State, (ushort)(level >> 1));
            state = second.State;
            ushort quantity = (ushort)((first.Value + second.Value + 20) / Word(definitions, entry + 12));
            item[8] |= 0x20;
            uint multiplier = (uint)Word(definitions, entry + 8) | (uint)Word(definitions, entry + 10) << 16;
            uint value = unchecked((((uint)Word(item, 4) << 16) | Word(item, 2)) + multiplier * quantity);
            Put(item, 2, (ushort)value);
            Put(item, 4, (ushort)(value >> 16));
            Put(item, 8, (ushort)((Word(item, 8) & 0xfbff) | 0x200));
            if (!EpisodeTwoItemPropertyRules.Append(ref item, quantity, 0, 0, 0, 0, 0) ||
                !EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, Word(definitions, entry + 2),
                    Word(definitions, entry), 4))
                throw new InvalidDataException("C2 kind-four item property allocation failed.");
        }
        random = state;
        return item;
    }

    // Episode II 1058:0eda category 11.
    public static byte[] CreateKindEleven(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x22a) throw new ArgumentException("C2 kind-eleven item tables are truncated.", nameof(definitions));
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x223, 7), level, ref state);
        if ((mode & 1) != 0) subtype = 1;

        var item = new byte[22];
        item[0] = 11;
        item[1] = (byte)subtype;
        item[8] = 0x80;
        item[10] = 0x10;
        ushort baseProperty = 0;
        ushort baseModifier = 0;
        ushort extraProperty = 0;
        ushort extraOffset = 0;
        int extraModifier = 0;
        switch (subtype)
        {
            case 0:
                item[9] |= 1;
                random = state;
                return item;
            case 1:
                Put(item, 2, 100);
                baseProperty = 0x38;
                baseModifier = 5;
                break;
            case 2:
                Put(item, 2, 1000);
                baseProperty = 0x38;
                baseModifier = 5;
                extraProperty = 3;
                extraModifier = ApplyNativeModifier(mode, 12, level, item, ref state) * 5;
                break;
            case 3:
            case 4:
                Put(item, 2, 1500);
                baseProperty = 0x38;
                baseModifier = 5;
                extraProperty = subtype == 3 ? (ushort)7 : (ushort)4;
                extraOffset = 8;
                extraModifier = ApplyNativeModifier(mode, subtype == 3 ? (ushort)14 : (ushort)13,
                    level, item, ref state) * 5;
                break;
            case 5:
                Put(item, 2, 2000);
                baseProperty = 1;
                extraProperty = 2;
                extraModifier = ApplyNativeModifier(mode, 15, level, item, ref state);
                baseModifier = unchecked((ushort)(extraModifier * 5));
                break;
            case 6:
                Put(item, 2, 15000);
                baseProperty = 4;
                baseModifier = 0x14;
                break;
            default:
                throw new NotSupportedException($"C2 kind-eleven subtype {subtype} is outside the recovered table.");
        }

        if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, baseModifier, baseProperty, 3))
            throw new InvalidDataException("C2 kind-eleven base property allocation failed.");
        if (extraProperty != 0 && !EpisodeTwoItemPropertyRules.Append(ref item, 0, extraOffset, 0,
                unchecked((ushort)extraModifier), extraProperty, 3))
            throw new InvalidDataException("C2 kind-eleven modifier property allocation failed.");
        random = state;
        return item;
    }

    // Episode II 1058:1c70 for the native generated-level call range.
    public static byte[] CreateKindEight(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x1dd6) throw new ArgumentException("C2 kind-eight item tables are truncated.", nameof(definitions));
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x215, 14), level, ref state);

        int entry = 0x1d82 + subtype * 6;
        var item = new byte[22];
        item[0] = 8;
        item[1] = (byte)subtype;
        item[8] = 0x80;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 2));
        Put(item, 4, Word(definitions, entry + 4));

        int modifier = 0;
        if (subtype == 0) item[9] |= 1;
        else if ((mode & 1) == 0)
        {
            bool apply = (mode & 0x0c) != 0;
            if (!apply)
            {
                RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                state = chance.State;
                apply = chance.Value < (level + 10) * 2;
            }
            if (apply)
                modifier = ApplyNativeModifier(mode, 15, level, item, ref state) * 5;
        }

        if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, Word(definitions, entry), 0x38, 3))
            throw new InvalidDataException("C2 kind-eight base property allocation failed.");
        if (modifier != 0 && !EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0,
                unchecked((ushort)modifier), 3, 3))
            throw new InvalidDataException("C2 kind-eight modifier property allocation failed.");

        random = state;
        return item;
    }

    // Episode II 1058:10e4 category 9.
    public static byte[] CreateKindNine(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x12d4) throw new ArgumentException("C2 kind-nine item tables are truncated.", nameof(definitions));
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x20c, 9), level, ref state);
        if (subtype > 8) throw new NotSupportedException($"C2 kind-nine subtype {subtype} is outside the recovered table.");

        int entry = 0x128c + subtype * 8;
        var item = new byte[22];
        item[0] = 9;
        item[1] = (byte)subtype;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 4));
        Put(item, 4, Word(definitions, entry + 6));
        int modifier = 0;
        if (subtype == 0) item[9] |= 1;
        else
        {
            Put(item, 8, (ushort)((Word(item, 8) & 0xffbf) | 0x80));
            if (Word(definitions, entry + 2) == 0 && (mode & 1) == 0)
            {
                bool apply = (mode & 0x0c) != 0;
                if (!apply)
                {
                    RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
                    state = chance.State;
                    apply = chance.Value <= (level + 10) * 2 - 1;
                }
                if (apply) modifier = ApplyNativeModifier(mode, 15, level, item, ref state) * 5;
            }
        }

        if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0,
                Word(definitions, entry), 0x38, 3))
            throw new InvalidDataException("C2 kind-nine base property allocation failed.");
        if (modifier != 0 && !EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0,
                unchecked((ushort)modifier), 3, 3))
            throw new InvalidDataException("C2 kind-nine modifier property allocation failed.");
        ushort effect = Word(definitions, entry + 2);
        if (effect != 0)
        {
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, 1, effect, 3))
                throw new InvalidDataException("C2 kind-nine table effect allocation failed.");
            Put(item, 8, (ushort)((Word(item, 8) & 0xfbff) | 0x200));
        }
        if (subtype == 8)
            foreach (ushort kind in new ushort[] { 0x23, 0x24, 0x25 })
                if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, 1, kind, 3))
                    throw new InvalidDataException("C2 kind-nine subtype-eight effect allocation failed.");

        random = state;
        return item;
    }

    // Episode II 1058:0900 category 12.
    public static byte[] CreateKindTwelve(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0xa37) throw new ArgumentException("C2 kind-twelve item tables are truncated.", nameof(definitions));
        uint state = random;
        if ((mode & 1) != 0) subtype = 1;
        else if ((mode & 8) != 0) subtype = 2;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x171, 8), level, ref state);
        while ((mode & 4) != 0 && subtype < 2)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x171, 8), level, ref state);
        if (subtype > 2) throw new NotSupportedException($"C2 kind-twelve subtype {subtype} is outside the recovered table.");

        int entry = 0xa27 + subtype * 6;
        var item = new byte[22];
        item[0] = 12;
        item[1] = (byte)subtype;
        item[10] = 0x10;
        Put(item, 2, Word(definitions, entry + 2));
        Put(item, 4, Word(definitions, entry + 4));
        Put(item, 8, (ushort)((Word(item, 8) & 0xffbf) | 0x80));
        int modifier = 1;
        if (subtype == 2)
        {
            modifier = ApplyNativeModifier(mode, 12, level, item, ref state) * 5;
            Put(item, 8, (ushort)((Word(item, 8) & 0xffbf) | 0x80));
        }
        else if (subtype == 0) item[9] |= 1;

        ushort property = Word(definitions, entry);
        if (property != 0)
        {
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0,
                    unchecked((ushort)modifier), property, 3))
                throw new InvalidDataException("C2 kind-twelve property allocation failed.");
            if (subtype is not (1 or 2))
                Put(item, 8, (ushort)((Word(item, 8) & 0xfbff) | 0x200));
        }
        random = state;
        return item;
    }

    // Episode II 1058:07ea kind10 constructor.
    public static byte[] CreateKindTen(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x19d) throw new ArgumentException("C2 kind-ten item tables are truncated.", nameof(definitions));
        uint state = random;
        if ((mode & 1) != 0) subtype = 1;
        else if ((mode & 0x0c) != 0) subtype = 2;
        else if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x19a, 3), level, ref state);

        if (subtype == 1)
        {
            var subtypeOne = new byte[22];
            subtypeOne[0] = 10;
            subtypeOne[1] = 1;
            subtypeOne[2] = 100;
            subtypeOne[8] = 0x80;
            subtypeOne[10] = 0x10;
            if (!EpisodeTwoItemPropertyRules.Append(ref subtypeOne, 0, 0, 0, 3, 0x38, 3))
                throw new InvalidDataException("C2 kind-ten subtype-one property append failed.");
            random = state;
            return subtypeOne;
        }
        if (subtype == 2)
        {
            var subtypeTwo = new byte[22];
            subtypeTwo[0] = 10;
            subtypeTwo[1] = 2;
            Put(subtypeTwo, 2, 200);
            Put(subtypeTwo, 8, 0x80);
            subtypeTwo[10] = 0x10;
            int modifier = ApplyNativeModifier(mode, 15, level, subtypeTwo, ref state) * 5;
            if (!EpisodeTwoItemPropertyRules.Append(ref subtypeTwo, 0, 0, 0, 3, 0x38, 3))
                throw new InvalidDataException("C2 kind-ten subtype-two base property append failed.");
            if (modifier != 0 && !EpisodeTwoItemPropertyRules.Append(ref subtypeTwo, 0, 0, 0,
                    unchecked((ushort)modifier), 3, 3))
                throw new InvalidDataException("C2 kind-ten subtype-two modifier property append failed.");
            random = state;
            return subtypeTwo;
        }
        if (subtype != 0)
            throw new NotSupportedException($"C2 kind-ten subtype {subtype} is outside the recovered 1058:07ea branches.");

        var item = new byte[22];
        item[0] = 10;
        item[8] = 0x80;
        item[9] = 1;
        item[10] = 0x10;
        random = state;
        return item;
    }

    // Episode II 1050:07c0 kind1 dispatches here after allocating its 22-byte record.
    public static byte[] CreateKindOne(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x1a38) throw new ArgumentException("C2 kind-one item tables are truncated.", nameof(definitions));
        var item = new byte[22];
        item[10] = 0x10;
        item[8] = 0x50;
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x19d, 0x2b), level, ref state);
        while (true)
        {
            if ((mode & 1) != 0) subtype = 0;
            int entry = 0x14dc + subtype * 20;
            ushort firstKind = Word(definitions, entry), secondKind = Word(definitions, entry + 8);
            bool hasEffect = Word(definitions, entry + 0x10) != 0 || Word(definitions, entry + 0x12) != 0;
            if ((hasEffect || (mode & 6) == 0) && (!hasEffect || (mode & 8) == 0))
            {
                item[0] = 1;
                item[1] = (byte)subtype;
                Put(item, 2, Word(definitions, entry + 0x10));
                Put(item, 4, Word(definitions, entry + 0x12));
                if (firstKind != 0)
                {
                    ushort p2 = Word(definitions, entry + 4), p4 = Word(definitions, entry + 2);
                    if (Word(definitions, entry + 6) != 0 &&
                        !EpisodeTwoItemPropertyRules.Append(ref item, 30, p2, 0, unchecked((ushort)-p4), firstKind, 12))
                        throw new InvalidDataException("C2 kind-one item property allocation failed.");
                    if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, p2, 0, p4, firstKind, 4))
                        throw new InvalidDataException("C2 kind-one item property allocation failed.");
                    item[9] |= 2;
                }
                if (secondKind != 0)
                {
                    ushort p2 = Word(definitions, entry + 0x0c), p4 = Word(definitions, entry + 0x0a);
                    if (Word(definitions, entry + 0x0e) != 0 &&
                        !EpisodeTwoItemPropertyRules.Append(ref item, 30, p2, 0, unchecked((ushort)-p4), secondKind, 12))
                        throw new InvalidDataException("C2 kind-one item property allocation failed.");
                    if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, p2, 0, p4, secondKind, 4))
                        throw new InvalidDataException("C2 kind-one item property allocation failed.");
                    item[9] |= 2;
                }
                random = state;
                return item;
            }
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x19d, 0x2b), level, ref state);
        }
    }

    // Episode II 1050:07c0 kind2 dispatches here after allocating its 22-byte record.
    public static byte[] CreateKindTwo(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> spellPrices, ref uint random)
    {
        if (definitions.Length < 0x1c70 || spellPrices.Length < 0x6da)
            throw new ArgumentException("C2 kind-two item tables are truncated.");
        var item = new byte[22];
        item[10] = 0x10;
        item[8] = 0x50;
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = SelectSubtype(mode, level, definitions, ref state);
        while (true)
        {
            if ((mode & 1) != 0) subtype = 0;
            if (Word(definitions, 0x1aea + subtype * 10 + 6) != 0 ||
                Word(definitions, 0x1aea + subtype * 10 + 8) != 0 || (mode & 6) == 0) break;
            subtype = SelectSubtype(mode, level, definitions, ref state);
        }

        int entry = 0x1aea + subtype * 10;
        int modifier;
        if (subtype == 1)
        {
            int eligible = 0;
            int limit = (level >> 1) + 1;
            for (int offset = 0x55a; offset < 0x6da && spellPrices[offset] <= limit; offset += 12)
                eligible++;
            if (eligible == 0) throw new NotSupportedException("C2 kind-two subtype one has no depth-eligible price row.");
            RandomStep price;
            do
            {
                price = EpisodeTwoRandomRules.Next(state, (ushort)eligible);
                state = price.State;
            }
            while (spellPrices[0x55c + price.Value * 12] == 0xfe);
            modifier = price.Value;
            uint value = (uint)spellPrices[0x55a + price.Value * 12];
            Put(item, 2, unchecked((ushort)(value * value * 400)));
            Put(item, 4, 0);
        }
        else
        {
            modifier = Word(definitions, entry + 2);
            Put(item, 2, Word(definitions, entry + 6));
            Put(item, 4, Word(definitions, entry + 8));
        }
        item[0] = 2;
        item[1] = (byte)subtype;
        if (Word(definitions, entry) != 0)
        {
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, Word(definitions, entry + 4), 0,
                    (ushort)modifier, Word(definitions, entry), 4))
                throw new InvalidDataException("C2 kind-two item property allocation failed.");
            item[9] |= 2;
        }
        random = state;
        return item;
    }

    // Episode II 1050:07c0 kind14 dispatches here after allocating its 22-byte record.
    public static byte[] CreateKindFourteen(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x7d2) throw new ArgumentException("C2 kind-fourteen item tables are truncated.", nameof(definitions));
        var item = new byte[22];
        item[10] = 0x10;
        uint state = random;
        if ((mode & 8) != 0) subtype = 5;
        if ((mode & 1) != 0) subtype = 1;
        if (subtype == 0 && (mode & 0x40) == 0 || (mode & 2) != 0 && subtype == 5)
        {
            do
                subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x290, 10), level, ref state);
            while ((mode & 2) != 0 && subtype == 5);
        }

        int entry = 0x79a + subtype * 8;
        item[0] = 14;
        item[1] = (byte)subtype;
        item[8] = (byte)((item[8] & 0xbf) | 0x80);
        Put(item, 2, Word(definitions, entry + 4));
        Put(item, 4, Word(definitions, entry + 6));
        if (subtype == 0) item[9] |= 1;
        if (Word(definitions, entry) != 0 || Word(definitions, entry + 2) != 0)
        {
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0,
                    Word(definitions, entry + 2), Word(definitions, entry), 3))
                throw new InvalidDataException("C2 kind-fourteen item property allocation failed.");
            if (subtype == 1) item[9] &= 0xf9;
            else item[9] = (byte)((item[9] & 0xf9) | (subtype == 5 ? 4 : 2));
        }
        random = state;
        return item;
    }

    // Episode II 1050:07c0 kind5 dispatches here after allocating its 22-byte record.
    public static byte[] CreateKindFive(ushort mode, ushort level, ushort subtype,
        ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (definitions.Length < 0x290) throw new ArgumentException("C2 kind-five item tables are truncated.", nameof(definitions));
        if ((mode & 2) != 0) level = Math.Max(level, (ushort)4);
        uint state = random;
        if (subtype == 0 && (mode & 0x40) == 0)
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x201, 0x0b), level, ref state);
        while (true)
        {
            if ((mode & 1) != 0) { subtype = 0; break; }
            if ((mode & 8) != 0) { subtype = 3; break; }
            if ((mode & 6) == 0 || subtype != 3) break;
            subtype = EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x201, 0x0b), level, ref state);
        }

        var item = new byte[22];
        item[10] = 0x10;
        item[0] = 5;
        item[1] = (byte)subtype;
        item[8] = (byte)((item[8] & 0xbf) | 0x80);
        int entry = 0x238 + subtype * 8;
        Put(item, 2, Word(definitions, entry + 4));
        Put(item, 4, Word(definitions, entry + 6));
        if (subtype == 0) { random = state; return item; }

        ushort modifier;
        if (subtype == 1 || (mode & 8) != 0)
            modifier = ushort.MaxValue;
        else if ((mode & 3) == 0)
        {
            RandomStep chance = EpisodeTwoRandomRules.Next(state, 100);
            state = chance.State;
            modifier = chance.Value < 0x37 ? ushort.MaxValue : (ushort)1;
        }
        else modifier = 1;

        if (modifier == ushort.MaxValue)
        {
            item[9] = (byte)((item[9] & 0xfd) | 4);
            Put(item, 2, 0);
            Put(item, 4, 0);
        }
        else item[9] |= 2;

        if (Word(definitions, entry) != 0 &&
            !EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, modifier,
                Word(definitions, entry), (byte)Word(definitions, entry + 2)))
            throw new InvalidDataException("C2 kind-five item property allocation failed.");
        if (subtype == 10)
        {
            item[9] |= 1;
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, 1, 0x28, 3))
                throw new InvalidDataException("C2 kind-five subtype-ten property allocation failed.");
        }
        random = state;
        return item;
    }

    static ushort SelectSubtype(ushort mode, ushort level, ReadOnlySpan<byte> definitions, ref uint random)
    {
        RandomStep special = EpisodeTwoRandomRules.Next(random, 5);
        random = special.State;
        return special.Value == 0 ? (ushort)1 :
            EpisodeTwoLevelSelectionRules.Select(mode, definitions.Slice(0x1c8, 0x27), level, ref random);
    }

    static ushort Word(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
    static void Put(Span<byte> bytes, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes[offset..], value);

    static int ApplyNativeModifier(ushort mode, ushort range, ushort level, Span<byte> item, ref uint random)
    {
        int step = 0;
        if ((mode & 1) == 0)
        {
            int midpoint = range >> 1;
            int width = level < range ? level < midpoint ? 1 : 2 : 3;
            RandomStep draw = EpisodeTwoRandomRules.Next(random, (ushort)(width * 2 + 1));
            random = draw.State;
            step = draw.Value - width;
            if (step == 0) step = 1;
            if ((mode & 6) != 0 && step < 0) step = -step;
            if ((mode & 8) != 0 && step > 0) step = -step;
        }

        ushort flags = Word(item, 8);
        if (step < 0)
        {
            Put(item, 2, 0);
            Put(item, 4, 0);
            Put(item, 8, (ushort)((flags & 0xfdff) | 0x0400));
        }
        else if (step > 0)
        {
            uint value = ((uint)Word(item, 4) << 16) | Word(item, 2);
            uint unit = value / 10;
            if (unit < 500) unit = 500;
            for (int remaining = step * 2; remaining > 0; remaining--)
                value = unchecked(value + (uint)remaining * unit);
            Put(item, 2, (ushort)value);
            Put(item, 4, (ushort)(value >> 16));
            Put(item, 8, (ushort)((flags & 0xfbff) | 0x0200));
        }
        return step;
    }

    static void ApplyKindSixEffects(ushort mode, ushort amount, ReadOnlySpan<byte> definitions,
        ReadOnlySpan<byte> data, ref byte[] item, ref uint random)
    {
        amount = Math.Min(amount, (ushort)24);
        bool negative = false;
        int amountSign = 1;
        ushort flags = Word(item, 8);
        if ((mode & 6) == 0)
        {
            bool makeNegative = (mode & 8) != 0;
            if (!makeNegative)
            {
                RandomStep polarity = EpisodeTwoRandomRules.Next(random, 100);
                random = polarity.State;
                makeNegative = polarity.Value < 56;
            }
            if (makeNegative)
            {
                negative = true;
                amountSign = -1;
                Put(item, 8, (ushort)((flags & 0xfdff) | 0x0400));
            }
            else Put(item, 8, (ushort)((flags & 0xfbff) | 0x0200));
        }
        else Put(item, 8, (ushort)((flags & 0xfbff) | 0x0200));

        bool addRareEffect = false, addExpensiveEffect = false;
        int effectPoints;
        int effectCount;
        Span<ushort> effects = stackalloc ushort[6];
        Span<ushort> levels = stackalloc ushort[6];
        if (amount < 5)
        {
            if (amount == 1) amount = 2;
            effects[0] = 0; levels[0] = 1;
            effects[1] = 1; levels[1] = 1;
            effectCount = 2;
            effectPoints = amount - 2;
        }
        else
        {
            if (amount < 15)
            {
                if (amount > 9)
                    addRareEffect = true;
                else if (amount > 7)
                {
                    RandomStep chance = EpisodeTwoRandomRules.Next(random, 100);
                    random = chance.State;
                    addRareEffect = chance.Value < 25;
                }
            }
            else if (!negative)
            {
                addExpensiveEffect = true;
                amount -= 10;
            }
            else { amount = 14; addRareEffect = true; }

            if (addRareEffect) amount -= 5;
            effectCount = 1;
            if (amount > 6)
                effectCount = 2;
            else if (amount > 2)
            {
                RandomStep chance = EpisodeTwoRandomRules.Next(random, 100);
                random = chance.State;
                if (chance.Value < 50) effectCount = 2;
            }
            if (amount > 3)
                effectCount++;
            else if (amount > 1)
            {
                RandomStep chance = EpisodeTwoRandomRules.Next(random, 100);
                random = chance.State;
                if (chance.Value < 50) effectCount++;
            }

            effectPoints = amount;
            for (int slot = 0; slot < effectCount; slot++)
            {
                ushort effect;
                int attempts = 0;
                while (true)
                {
                    if (attempts++ == 256)
                        throw new NotSupportedException("C2 kind-six effect selection did not find an available native effect.");
                    RandomStep split = EpisodeTwoRandomRules.Next(random, 2);
                    random = split.State;
                    ushort bound = split.Value == 0 ? (ushort)7 : (ushort)2;
                    RandomStep draw = EpisodeTwoRandomRules.Next(random, bound);
                    random = draw.State;
                    effect = draw.Value;
                    if (!effects[..slot].Contains(effect)) break;
                }
                effects[slot] = effect;
                levels[slot] = 1;
                effectPoints--;
            }
        }

        while (effectPoints > 0)
        {
            bool canAdd = false;
            for (int i = 0; i < effectCount; i++) canAdd |= levels[i] < 3;
            if (!canAdd) throw new NotSupportedException($"C2 kind-six effect levels reached their native per-effect cap: amount={amount}, effects={effectCount}, remaining={effectPoints}, levels={string.Join(',', levels[..effectCount].ToArray())}, RNG={random:x8}.");
            RandomStep selected = EpisodeTwoRandomRules.Next(random, (ushort)effectCount);
            random = selected.State;
            if (levels[selected.Value] < 3)
            {
                levels[selected.Value]++;
                effectPoints--;
            }
        }

        for (int i = 0; i < effectCount; i++)
        {
            int row = 0x2937 + effects[i] * 8;
            int propertyValue = unchecked((short)Word(definitions, row + 2)) * (int)levels[i] * amountSign;
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, Word(definitions, row + 4),
                    Word(definitions, row + 6), unchecked((ushort)propertyValue), Word(definitions, row), 3))
                throw new InvalidDataException("C2 kind-six generated effect allocation failed.");
            AddItemValue(item, unchecked((uint)(EpisodeTwoPointSum(levels[i]) * 2000)));
        }

        if (addRareEffect)
        {
            ushort bound = (ushort)(negative ? 6 : 13);
            RandomStep draw = EpisodeTwoRandomRules.Next(random, bound);
            random = draw.State;
            if (!EpisodeTwoItemPropertyRules.Append(ref item, 0, 0, 0, (ushort)amountSign,
                    Word(definitions, 0x2917 + draw.Value * 2), 3))
                throw new InvalidDataException("C2 kind-six rare effect allocation failed.");
            AddItemValue(item, data[0x4e20]);
        }
        if (addExpensiveEffect)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(random, 2);
            random = draw.State;
            int row = 0x296f + draw.Value * 12;
            if (!EpisodeTwoItemPropertyRules.Append(ref item, Word(definitions, row + 8),
                    Word(definitions, row + 4), Word(definitions, row + 6), Word(definitions, row + 2),
                    Word(definitions, row), (byte)Word(definitions, row + 10)))
                throw new InvalidDataException("C2 kind-six expensive effect allocation failed.");
            AddItemValue(item, 40000);
        }
        if (negative) { Put(item, 2, 0); Put(item, 4, 0); }
    }

    static uint EpisodeTwoPointSum(int amount) => (uint)(amount * (amount + 1) / 2);

    static void AddItemValue(Span<byte> item, uint amount)
    {
        uint value = ((uint)Word(item, 4) << 16) | Word(item, 2);
        value = unchecked(value + amount);
        Put(item, 2, (ushort)value);
        Put(item, 4, (ushort)(value >> 16));
    }

}
