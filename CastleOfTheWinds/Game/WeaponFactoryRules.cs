using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class WeaponFactoryRules
{
    // Episode I 1070:23ea and 2686, with successful logical effect storage growth.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random, Action<byte[], int>? beforeGrow = null)
    {
        if (request.Kind != 6) throw new NotSupportedException("Expected the weapon item kind."); // recovery-guard: e1-item-factory-dispatch
        if (request.Subtype >= 18 || definitions.Length < 0x29b5) throw new ArgumentException("Invalid weapon subtype or incomplete original definitions.");
        ushort subtype = request.Subtype;
        if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(0x1ef, 18), ref random);
        var item = new byte[22]; item[0] = 6; item[1] = (byte)subtype; item[8] = 0x80; item[10] = 0x10;
        if (subtype == 0) item[9] |= 1;
        int entry = 0x24da + subtype * 10;
        definitions.Slice(entry + 2, 4).CopyTo(item.AsSpan(2));
        ItemEffectRecordRules.Append(ref item, 0, Word(definitions, entry + 6), Word(definitions, entry + 8), Word(definitions, entry), 13, 3, beforeGrow);
        uint state = random;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(state, bound); state = step.State; return step.Value; }
        if (subtype != 0 && (request.Mode & 1) == 0 && ((request.Mode & 12) != 0 ||
            (request.Level != 0 && Next(100) < unchecked((ushort)((request.Level + 10) * 2)))))
        {
            int points = Math.Min((int)Next(request.Level) + 1, 24);
            bool cursed = (request.Mode & 6) == 0 && ((request.Mode & 8) != 0 || Next(100) < 56);
            item[9] = cursed ? (byte)((item[9] & ~2) | 4) : (byte)((item[9] & ~4) | 2);
            int sign = cursed ? -1 : 1;
            bool special = false, additional = false;
            var kinds = new ushort[3]; var strengths = new ushort[3]; int count;
            if (points < 5)
            {
                if (points == 1) points = 2;
                kinds[0] = 0; kinds[1] = 1; strengths[0] = strengths[1] = 1; count = 2; points -= 2;
            }
            else
            {
                if (points >= 15)
                {
                    if (cursed) { points = 14; special = true; points -= 5; }
                    else { additional = true; points -= 10; }
                }
                if (!special && (points > 9 || (points > 7 && Next(100) < 25))) { special = true; points -= 5; }
                count = points > 6 || (points > 2 && Next(100) < 50) ? 2 : 1;
                if (points > 3 || (points > 1 && Next(100) < 50)) count++;
                for (int i = 0; i < count; i++)
                {
                    ushort kind;
                    do { kind = Next(Next(2) == 0 ? (ushort)7 : (ushort)2); } while (Array.IndexOf(kinds, kind, 0, i) >= 0);
                    kinds[i] = kind; strengths[i] = 1; points--;
                }
            }
            while (points-- > 0)
            {
                int selected; do { selected = Next((ushort)count); } while (strengths[selected] > 2);
                strengths[selected]++;
            }
            for (int i = 0; i < count; i++)
            {
                int offset = 0x2965 + kinds[i] * 8;
                ItemEffectRecordRules.Append(ref item, 0, Word(definitions, offset + 4), Word(definitions, offset + 6),
                    unchecked((ushort)(Word(definitions, offset + 2) * strengths[i] * sign)), Word(definitions, offset), 3, beforeGrow);
                AddValue(item, unchecked((ushort)(strengths[i] * (strengths[i] + 1) / 2 * 2000)));
            }
            if (special)
            {
                ItemEffectRecordRules.Append(ref item, 0, 0, 0, unchecked((ushort)sign), Word(definitions, 0x2945 + Next(cursed ? (ushort)6 : (ushort)13) * 2), 3, beforeGrow);
                AddValue(item, 20000);
            }
            if (additional)
            {
                int offset = 0x299d + Next(2) * 12;
                ItemEffectRecordRules.Append(ref item, Word(definitions, offset + 8), Word(definitions, offset + 4), Word(definitions, offset + 6),
                    Word(definitions, offset + 2), Word(definitions, offset), (byte)Word(definitions, offset + 10), beforeGrow);
                AddValue(item, 40000);
            }
            if (cursed) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), 0);
        }
        random = state;
        return item;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void AddValue(Span<byte> item, uint increment) => BinaryPrimitives.WriteUInt32LittleEndian(item[2..], unchecked(BinaryPrimitives.ReadUInt32LittleEndian(item[2..]) + increment));
}
