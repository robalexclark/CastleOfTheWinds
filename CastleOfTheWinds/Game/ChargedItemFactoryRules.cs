using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ChargedItemFactoryRules
{
    // Episode I 1070:212e/1e1e; successful storage and original mode/subtype dispatch.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random,
        int kindThreeTableOffset = 0x22d1, RandomStepProvider? randomStep = null, Action<byte[], int>? beforeGrow = null)
    {
        if (request.Kind is not (3 or 4))
            throw new NotSupportedException("Expected the original charged item kind."); // recovery-guard: e1-item-factory-dispatch
        if (request.Kind == 3 && (request.Mode & 6) != 0 && (request.Mode & 9) != 0)
            throw new NotSupportedException("Native1070:212e subtype rejection cannot terminate with these contradictory mode bits."); // recovery-guard: e1-item-factory-dispatch
        int count = request.Kind == 3 ? 20 : 7;
        if (request.Subtype >= count && (request.Mode & 9) == 0 || definitions.Length < 0x23e9) throw new ArgumentException("Invalid subtype or incomplete original definitions.");
        uint state = random;
        ushort subtype = request.Subtype;
        // At depth0,2a26 returns0 without bit2's remap;212e then rejects it forever.
        if (request.Kind == 3 && request.Level == 0 && (request.Mode & 6) == 4 && subtype is 0 or 6 or 7 or 12 or 15)
            throw new NotSupportedException("Native1070:21a8 cannot leave the rejected subtype group at depth0 without modebit2."); // recovery-guard: e1-item-factory-dispatch
        if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(request.Kind == 3 ? 0x180 : 0x2a5, count), ref state);
        if (request.Kind == 4)
        {
            if ((request.Mode & 1) != 0) subtype = 0;
            else if ((request.Mode & 8) != 0) subtype = 3;
            else while ((request.Mode & 6) != 0 && subtype == 3)
                subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(0x2a5, count), ref state);
        }
        else
        {
            while (true)
            {
                if ((request.Mode & 1) != 0) subtype = 0;
                bool retry = subtype is 0 or 6 or 7 or 12 or 15 ? (request.Mode & 6) != 0 : (request.Mode & 8) != 0;
                if (!retry) break;
                subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(0x180, count), ref state);
            }
        }
        int entry = (request.Kind == 3 ? kindThreeTableOffset : 0x1f77) + subtype * 14;
        ushort kind = Word(definitions, entry);
        if (kind != 0 && Word(definitions, entry + 12) == 0) throw new ArgumentException("Charge divisor must be nonzero.", nameof(definitions));
        var item = new byte[22]; item[0] = (byte)request.Kind; item[1] = (byte)subtype; item[8] = 0x40; item[10] = 0x10;
        definitions.Slice(entry + 4, 4).CopyTo(item.AsSpan(2));
        if (kind != 0)
        {
            int total = request.Kind == 3 ? 50 : 20;
            for (int i = 0; i < (request.Kind == 3 ? 4 : 2); i++)
            {
                var step = (randomStep ?? OriginalRandomRules.Next)(state,
                    request.Kind == 3 ? request.Level : (ushort)(request.Level >> 1)); state = step.State;
                total = unchecked((ushort)(total + step.Value));
            }
            ushort charges = (ushort)(total / Word(definitions, entry + 12));
            uint price = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(item.AsSpan(2)) + BinaryPrimitives.ReadUInt32LittleEndian(definitions[(entry + 8)..]) * charges);
            BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), price); item[8] |= 0x20; item[9] |= 2;
            ItemEffectRecordRules.Append(ref item, charges, 0, 0, 0, 0, 0, beforeGrow);
            ushort argument = request.Kind == 3 && subtype == 7 ? ushort.MaxValue : (ushort)0;
            ItemEffectRecordRules.Append(ref item, 0, argument, argument, Word(definitions, entry + 2), kind, 4, beforeGrow);
        }
        random = state;
        return item;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
