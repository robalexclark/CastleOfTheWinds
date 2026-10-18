using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ChargedItemFactoryRules
{
    // Episode I 1070:212e/1e1e; successful storage, ordinary/dungeon and plain modes.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (request.Kind is not (3 or 4) || request.Mode is not (0 or 32 or 64 or 1 or 65))
            throw new NotSupportedException("Only the recovered charged-item factory modes are supported.");
        int count = request.Kind == 3 ? 20 : 7;
        if (request.Subtype >= count || definitions.Length < 0x23e9) throw new ArgumentException("Invalid subtype or incomplete original definitions.");
        uint state = random;
        ushort subtype = request.Subtype;
        if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(request.Kind == 3 ? 0x180 : 0x2a5, count), ref state);
        if ((request.Mode & 1) != 0) subtype = 0;
        int entry = (request.Kind == 3 ? 0x22d1 : 0x1f77) + subtype * 14;
        ushort kind = Word(definitions, entry);
        if (kind != 0 && Word(definitions, entry + 12) == 0) throw new ArgumentException("Charge divisor must be nonzero.", nameof(definitions));
        var item = new byte[22]; item[0] = (byte)request.Kind; item[1] = (byte)subtype; item[8] = 0x40; item[10] = 0x10;
        definitions.Slice(entry + 4, 4).CopyTo(item.AsSpan(2));
        if (kind != 0)
        {
            int total = request.Kind == 3 ? 50 : 20;
            for (int i = 0; i < (request.Kind == 3 ? 4 : 2); i++)
            {
                var step = OriginalRandomRules.Next(state, request.Kind == 3 ? request.Level : (ushort)(request.Level >> 1)); state = step.State;
                total = unchecked((ushort)(total + step.Value));
            }
            ushort charges = (ushort)(total / Word(definitions, entry + 12));
            uint price = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(item.AsSpan(2)) + BinaryPrimitives.ReadUInt32LittleEndian(definitions[(entry + 8)..]) * charges);
            BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), price); item[8] |= 0x20; item[9] |= 2;
            ItemEffectRecordRules.Append(ref item, charges, 0, 0, 0, 0, 0);
            ushort argument = request.Kind == 3 && subtype == 7 ? ushort.MaxValue : (ushort)0;
            ItemEffectRecordRules.Append(ref item, 0, argument, argument, Word(definitions, entry + 2), kind, 4);
        }
        random = state;
        return item;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
