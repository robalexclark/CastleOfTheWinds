using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ConsumableItemFactoryRules
{
    // Episode I 1070:131e/193e; successful storage in ordinary/dungeon and plain modes.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> spells, ref uint random)
    {
        if (request.Kind is not (1 or 2) || request.Mode is not (0 or 2 or 32 or 64 or 1 or 65 or 162))
            throw new NotSupportedException("Only the recovered consumable-item factory modes are supported."); // recovery-guard: e1-item-factory-dispatch
        int count = request.Kind == 1 ? 43 : 39;
        if (request.Subtype >= count || definitions.Length < 0x1c3c || spells.Length < 32 * 12)
            throw new ArgumentException("Invalid subtype or incomplete original item/spell definitions.");
        uint state = random;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
        ushort subtype = request.Subtype;
        if (request.Kind == 2 && request.Mode is 2 or 162)
        {
            // Native1070:193e retries choices whose two subtype definition words are both zero.
            while (subtype == 0 || Word(definitions, 0x1ab6 + subtype * 10 + 6) == 0 && Word(definitions, 0x1ab6 + subtype * 10 + 8) == 0)
                subtype = Next(5) == 0 ? (ushort)1 : LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(0x1c8, count), ref state);
        }
        else if (request.Kind == 1 && request.Mode == 2)
        {
            do { subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(0x19d, count), ref state); }
            while (Word(definitions, 0x14a8 + subtype * 20 + 16) == 0 && Word(definitions, 0x14a8 + subtype * 20 + 18) == 0);
        }
        else if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = request.Kind == 2 && Next(5) == 0 ? (ushort)1 : LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(request.Kind == 1 ? 0x19d : 0x1c8, count), ref state);
        if ((request.Mode & 1) != 0) subtype = 0;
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
                    ItemEffectRecordRules.Append(ref item, 30, argument, 0, unchecked((ushort)-parameter), kind, 12);
                ItemEffectRecordRules.Append(ref item, 0, argument, 0, parameter, kind, 4);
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
                ItemEffectRecordRules.Append(ref item, 0, Word(definitions, entry + 4), 0, parameter, kind, 4);
                item[9] = (byte)((item[9] & ~4) | 2);
            }
        }
        random = state;
        return item;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
