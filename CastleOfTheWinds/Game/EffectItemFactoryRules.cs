using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EffectItemFactoryRules
{
    // Episode I builders for kinds 5 and 7..14, with successful logical heap imports.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random, Action<byte[], int>? beforeGrow = null)
    {
        if (request.Kind != 5 && request.Kind is < 7 or > 14)
            throw new NotSupportedException("Expected the original effect-item kind."); // recovery-guard: e1-item-factory-dispatch
        int count = request.Kind switch { 5 or 7 => 11, 8 => 14, 9 => 9, 10 => 3, 12 => 8, 14 => 10, _ => 7 };
        int selection = request.Kind switch { 5 => 0x201, 7 => 0x29a, 8 => 0x215, 9 => 0x20c, 10 => 0x19a, 11 => 0x223, 12 => 0x171, 14 => 0x290, _ => 0x179 };
        bool acceptsFullSubtype = request.Kind is 10 or 11 ||
            (request.Kind is 5 or 13 && (request.Mode & 1) != 0) ||
            (request.Kind is 12 or 14 && (request.Mode & 9) != 0);
        if (request.Subtype >= count && !acceptsFullSubtype || definitions.Length < 0x1da2)
            throw new ArgumentException("Invalid subtype or incomplete original item definitions.");
        if (request.Kind == 13 && (request.Mode & 1) != 0 && (request.Mode & 12) != 0)
            throw new NotSupportedException("Native1070:1804 cannot terminate when plain reset is combined with subtype0 rejection."); // recovery-guard: e1-item-factory-dispatch
        if (request.Kind == 13 && request.Level == 0 && (request.Mode & 12) != 0 && (request.Mode & 2) == 0 && request.Subtype == 0)
            throw new NotSupportedException("Native1070:184d cannot select a nonzero subtype at depth0 without modebit2."); // recovery-guard: e1-item-factory-dispatch
        ushort subtype = request.Subtype;
        if (request.Kind is 10 or 12 or 14 && (request.Mode & 1) != 0) subtype = 1;
        else if (request.Kind == 10 && (request.Mode & 12) != 0 || request.Kind == 12 && (request.Mode & 8) != 0) subtype = 2;
        else if (request.Kind == 14 && (request.Mode & 8) != 0) subtype = 5;
        // The0900 overrides occur once; its depth0 selector cannot reach subtype2.
        if (request.Kind == 12 && request.Level == 0 && (request.Mode & 4) != 0 && subtype < 2)
            throw new NotSupportedException("Native1070:094f cannot select subtype2 at depth0 for the requested post-override subtype."); // recovery-guard: e1-item-factory-dispatch
        if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Kind == 5 && (request.Mode & 2) != 0 ? (ushort)Math.Max((int)request.Level, 4) : request.Level, definitions.Slice(selection, count), ref random);
        if (request.Kind == 5 && (request.Mode & 1) != 0) subtype = 0;
        while (request.Kind == 5 && (request.Mode & 1) == 0 && (request.Mode & 2) != 0 && subtype <= 1)
            subtype = LevelSelectionRules.Select(request.Mode, (ushort)Math.Max((int)request.Level, 4), definitions.Slice(selection, count), ref random);
        if (request.Kind == 11 && (request.Mode & 1) != 0) subtype = 1;
        while (request.Kind == 12 && subtype < 2 && (request.Mode & 4) != 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(selection, count), ref random);
        if (request.Kind == 13)
        {
            while (true)
            {
                if ((request.Mode & 1) != 0) subtype = 0;
                if (subtype != 0 || (request.Mode & 12) == 0) break;
                subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(selection, count), ref random);
            }
        }
        while (request.Kind == 14 && subtype == 5 && (request.Mode & 2) != 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(selection, count), ref random);
        var item = new byte[22]; item[0] = (byte)request.Kind; item[1] = unchecked((byte)subtype); item[8] = 0x80; item[10] = 0x10;
        if (request.Kind == 5)
        {
            int offset = 0x238 + subtype * 8;
            definitions.Slice(offset + 4, 4).CopyTo(item.AsSpan(2));
            if (subtype == 0) return item;
            bool cursed = subtype == 1 || (request.Mode & 8) != 0;
            if (!cursed && (request.Mode & 3) == 0)
            {
                var step = OriginalRandomRules.Next(random, 100); random = step.State; cursed = step.Value < 55;
            }
            item[9] = cursed ? (byte)4 : (byte)2;
            if (cursed) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), 0);
            ushort effectKind = Word(definitions, offset);
            if (effectKind != 0) ItemEffectRecordRules.Append(ref item, 0, 0, 0, cursed ? ushort.MaxValue : (ushort)1, effectKind, (byte)Word(definitions, offset + 2), beforeGrow);
            if (subtype == 10) { item[9] |= 1; ItemEffectRecordRules.Append(ref item, 0, 0, 0, 1, 40, 3, beforeGrow); }
            return item;
        }
        if (request.Kind is 12 or 14)
        {
            int offset = request.Kind == 12 ? 0xa27 + subtype * 6 : 0x79a + subtype * 8;
            definitions.Slice(offset + (request.Kind == 12 ? 2 : 4), 4).CopyTo(item.AsSpan(2));
            ushort parameter = request.Kind == 14 ? Word(definitions, offset + 2) : (ushort)1;
            if (request.Kind == 12 && subtype == 2)
                parameter = unchecked((ushort)(ItemEnchantmentRules.Apply(request.Mode, 12, request.Level, item, ref random) * 5));
            if (subtype == 0) item[9] |= 1;
            ushort effectKind = Word(definitions, offset);
            if (effectKind != 0)
            {
                ItemEffectRecordRules.Append(ref item, 0, 0, 0, parameter, effectKind, 3, beforeGrow);
                if (request.Kind == 12 && subtype is not (1 or 2)) item[9] = (byte)((item[9] & ~4) | 2);
                if (request.Kind == 14) item[9] = (byte)((item[9] & ~6) | (subtype == 1 ? 0 : subtype == 5 ? 4 : 2));
            }
            return item;
        }
        if (request.Kind is 7 or 8 or 9)
        {
            int table = request.Kind switch { 7 => 0x424, 8 => 0x1d4e, _ => 0x128c };
            int offset = table + subtype * (request.Kind == 9 ? 8 : 6);
            definitions.Slice(offset + (request.Kind == 9 ? 4 : 2), 4).CopyTo(item.AsSpan(2));
            ushort extra = request.Kind == 9 ? Word(definitions, offset + 2) : (ushort)0;
            if (subtype == 0) { item[9] |= 1; if (request.Kind == 9) item[8] = 0; }
            short bonus = 0;
            if (subtype != 0 && extra == 0 && (request.Mode & 1) == 0 &&
                ((request.Mode & 12) != 0 || Next(ref random, 100) < unchecked((ushort)((request.Level + 10) * 2))))
                bonus = ItemEnchantmentRules.Apply(request.Mode, 15, request.Level, item, ref random);
            ItemEffectRecordRules.Append(ref item, 0, 0, 0, Word(definitions, offset), 56, 3, beforeGrow);
            if (bonus != 0) ItemEffectRecordRules.Append(ref item, 0, 0, 0, unchecked((ushort)(bonus * 5)), 3, 3, beforeGrow);
            if (request.Kind == 7 && bonus != 0 &&
                ((request.Mode & 16) != 0 || Next(ref random, 100) < unchecked((ushort)(request.Level * 3))))
            {
                ushort selected = Next(ref random, 5);
                ItemEffectRecordRules.Append(ref item, 0, 0, 0, bonus > 0 ? (ushort)1 : ushort.MaxValue, Word(definitions, 0x466 + selected * 2), 3, beforeGrow);
                if (bonus > 0) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), unchecked(BinaryPrimitives.ReadUInt32LittleEndian(item.AsSpan(2)) + 20000));
            }
            if (extra != 0)
            {
                ItemEffectRecordRules.Append(ref item, 0, 0, 0, 1, extra, 3, beforeGrow);
                item[9] = (byte)((item[9] & ~4) | 2);
            }
            if (request.Kind == 9 && subtype == 8)
                for (ushort effectKind = 35; effectKind <= 37; effectKind++) ItemEffectRecordRules.Append(ref item, 0, 0, 0, 1, effectKind, 3, beforeGrow);
            return item;
        }
        if (request.Kind is 10 or 11)
        {
            if (subtype == 0) { item[9] |= 1; return item; }
            if (request.Kind == 10)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), subtype switch { 1 => 100u, 2 => 200u, _ => 0u });
                short bonus = subtype == 2 ? (short)(ItemEnchantmentRules.Apply(request.Mode, 15, request.Level, item, ref random) * 5) : (short)0;
                ItemEffectRecordRules.Append(ref item, 0, 0, 0, 3, 56, 3, beforeGrow);
                if (bonus != 0) ItemEffectRecordRules.Append(ref item, 0, 0, 0, unchecked((ushort)bonus), 3, 3, beforeGrow);
            }
            else
            {
                uint value = subtype switch { 1 => 100u, 2 => 1000u, 3 or 4 => 1500u, 5 => 2000u, 6 => 15000u, _ => 0u };
                BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), value);
                short bonus = subtype is >= 2 and <= 5
                    ? ItemEnchantmentRules.Apply(request.Mode, subtype switch { 2 => (ushort)12, 3 => (ushort)14, 4 => (ushort)13, _ => (ushort)15 }, request.Level, item, ref random) : (short)0;
                ushort firstKind = subtype switch { >= 1 and <= 4 => 56, 5 => 1, 6 => 4, _ => 0 };
                short firstParameter = subtype switch { >= 1 and <= 4 => 5, 5 => (short)(bonus * 5), 6 => 20, _ => 0 };
                ItemEffectRecordRules.Append(ref item, 0, 0, 0, unchecked((ushort)firstParameter), firstKind, 3, beforeGrow);
                ushort secondKind = subtype switch { 2 => 3, 3 => 7, 4 => 4, 5 => 2, _ => 0 };
                if (secondKind != 0) ItemEffectRecordRules.Append(ref item, 0, subtype is 3 or 4 ? (ushort)8 : (ushort)0, 0,
                    unchecked((ushort)(subtype == 5 ? bonus : bonus * 5)), secondKind, 3, beforeGrow);
            }
            return item;
        }
        int entry = 0x1914 + subtype * 6;
        definitions.Slice(entry + 2, 4).CopyTo(item.AsSpan(2));
        short strength = 1; ushort argument = 0;
        if (subtype is not (0 or 6))
        {
            strength = (short)(ItemEnchantmentRules.Apply(request.Mode, 16, request.Level, item, ref random) * 5);
            if (subtype != 1) argument = 8;
        }
        ushort effect = BinaryPrimitives.ReadUInt16LittleEndian(definitions[entry..]);
        if (effect != 0) ItemEffectRecordRules.Append(ref item, 0, argument, 0, unchecked((ushort)strength), effect, 3, beforeGrow);
        return item;
    }
    static ushort Next(ref uint random, ushort bound)
    {
        var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
