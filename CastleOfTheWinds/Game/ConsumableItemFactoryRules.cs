using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ConsumableItemFactoryRules
{
    // Episode I 1070:131e/193e; successful storage and original selection/rejection order.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> spells, ref uint random,
        Action<byte[], int>? beforeGrow = null)
    {
        if (request.Kind is not (1 or 2))
            throw new NotSupportedException("Expected the original consumable item kind."); // recovery-guard: e1-item-factory-dispatch
        if ((request.Mode & 6) != 0 && ((request.Mode & 1) != 0 || request.Kind == 1 && (request.Mode & 8) != 0))
            throw new NotSupportedException("Native1070:131e/193e subtype rejection cannot terminate with these contradictory mode bits."); // recovery-guard: e1-item-factory-dispatch
        int count = request.Kind == 1 ? 43 : 39;
        if (request.Subtype >= count && (request.Mode & 1) == 0 || definitions.Length < 0x1c3c || spells.Length < 32 * 12)
            throw new ArgumentException("Invalid subtype or incomplete original item/spell definitions.");
        uint state = random;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
        ushort subtype = request.Subtype;
        // At depth0,2a26 can only return0 without bit2's remap;131e then rejects it forever.
        if (request.Kind == 1 && request.Level == 0 && (request.Mode & 6) == 4 &&
            Word(definitions, 0x14b8 + subtype * 20) == 0 && Word(definitions, 0x14ba + subtype * 20) == 0)
            throw new NotSupportedException("Native1070:1393 cannot select a valuable potion at depth0 without modebit2."); // recovery-guard: e1-item-factory-dispatch
        if (subtype == 0 && (request.Mode & 64) == 0) subtype = SelectSubtype(request, definitions, ref state);
        while (true)
        {
            if ((request.Mode & 1) != 0) subtype = 0;
            int value = request.Kind == 1 ? 0x14b8 + subtype * 20 : 0x1abc + subtype * 10;
            bool zeroValue = Word(definitions, value) == 0 && Word(definitions, value + 2) == 0;
            if ((!zeroValue || (request.Mode & 6) == 0) &&
                (request.Kind != 1 || zeroValue || (request.Mode & 8) == 0)) break;
            subtype = SelectSubtype(request, definitions, ref state);
        }
        var item = new byte[22]; item[0] = (byte)request.Kind; item[1] = (byte)subtype; item[8] = 0x50; item[10] = 0x10;
        if (request.Kind == 1)
        {
            int entry = 0x14a8 + subtype * 20;
            definitions.Slice(entry + 16, 4).CopyTo(item.AsSpan(2));
            for (int slot = 0; slot < 2; slot++)
            {
                int offset = entry + slot * 8; ushort kind = Word(definitions, offset);
                if (kind == 0) continue;
                ushort parameter = Word(definitions, offset + 2), argument = Word(definitions, offset + 4);
                if (Word(definitions, offset + 6) != 0)
                    ItemEffectRecordRules.Append(ref item, 30, argument, 0, unchecked((ushort)-parameter), kind, 12, beforeGrow);
                ItemEffectRecordRules.Append(ref item, 0, argument, 0, parameter, kind, 4, beforeGrow);
                item[9] = (byte)((item[9] & ~4) | 2);
            }
        }
        else
        {
            int entry = 0x1ab6 + subtype * 10;
            ushort parameter;
            if (subtype == 1)
            {
                int eligible = 0;
                while (eligible < 32 && spells[eligible * 12 + 2] <= (request.Level >> 1) + 1) eligible++;
                bool available = false;
                for (int i = 0; i < eligible; i++) available |= spells[i * 12 + 4] != 0xfe;
                if (!available) throw new ArgumentException("No eligible spell for the original selection loop.", nameof(spells));
                do { parameter = Next((ushort)eligible); } while (spells[parameter * 12 + 4] == 0xfe);
                uint level = spells[parameter * 12 + 2];
                BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), unchecked((ushort)(level * level * 400)));
            }
            else
            {
                parameter = Word(definitions, entry + 2);
                definitions.Slice(entry + 6, 4).CopyTo(item.AsSpan(2));
            }
            ushort kind = Word(definitions, entry);
            if (kind != 0)
            {
                ItemEffectRecordRules.Append(ref item, 0, Word(definitions, entry + 4), 0, parameter, kind, 4, beforeGrow);
                item[9] = (byte)((item[9] & ~4) | 2);
            }
        }
        random = state;
        return item;
    }
    static ushort SelectSubtype(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (request.Kind == 2)
        {
            var step = OriginalRandomRules.Next(random, 5); random = step.State;
            if (step.Value == 0) return 1;
        }
        return LevelSelectionRules.Select(request.Mode, request.Level,
            definitions.Slice(request.Kind == 1 ? 0x19d : 0x1c8, request.Kind == 1 ? 43 : 39), ref random);
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
