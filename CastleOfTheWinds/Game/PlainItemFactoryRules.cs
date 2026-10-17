using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class PlainItemFactoryRules
{
    // Episode I builders for kinds 6..11, successful logical allocation/reallocation and modes with plain-item bit 1.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (request.Mode is not (1 or 3 or 65 or 67)) throw new NotSupportedException("Only the recovered plain-equipment factory modes are supported.");
        var (count, selection, table, stride) = request.Kind switch
        {
            6 => (18, 0x1ef, 0x24da, 10), 7 => (11, 0x29a, 0x424, 6),
            8 => (14, 0x215, 0x1d4e, 6), 9 => (9, 0x20c, 0x128c, 8),
            10 => (3, 0x19a, 0, 0), 11 => (7, 0x223, 0, 0),
            _ => throw new NotSupportedException("Only equipment kinds 6 through 11 are recovered here.")
        };
        if (definitions.Length < 0x258e || request.Subtype >= count) throw new ArgumentException("Invalid item subtype or incomplete original definitions.");
        if (definitions[selection] == 0) throw new ArgumentException("Subtype selection requires the original nonzero fallback entry.", nameof(definitions));
        ushort subtype = request.Kind == 10 ? (ushort)1 : request.Subtype;
        if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = Select(request.Mode, request.Level, definitions.Slice(selection, count), ref random);
        if (request.Kind == 11) subtype = 1;
        var item = new byte[22]; item[0] = (byte)request.Kind; item[1] = (byte)subtype; item[10] = 0x10;
        if (request.Kind != 9 || subtype != 0) item[8] = 0x80;
        if (subtype == 0) item[9] |= 1;
        int entry = table + subtype * stride;
        if (request.Kind is 10 or 11) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), 100);
        else definitions.Slice(entry + (request.Kind == 9 ? 4 : 2), 4).CopyTo(item.AsSpan(2));
        if (request.Kind == 6)
            ItemEffectRecordRules.Append(ref item, 0, Word(definitions, entry + 6), Word(definitions, entry + 8), Word(definitions, entry), 13, 3);
        else
        {
            ItemEffectRecordRules.Append(ref item, 0, 0, 0, request.Kind == 10 ? (ushort)3 : request.Kind == 11 ? (ushort)5 : Word(definitions, entry), 56, 3);
            if (request.Kind == 9)
            {
                ushort extra = Word(definitions, entry + 2);
                if (extra != 0)
                {
                    ItemEffectRecordRules.Append(ref item, 0, 0, 0, 1, extra, 3);
                    item[9] = (byte)((item[9] & ~4) | 2);
                }
                if (subtype == 8)
                    for (ushort kind = 35; kind <= 37; kind++) ItemEffectRecordRules.Append(ref item, 0, 0, 0, 1, kind, 3);
            }
        }
        return item;
    }
    static ushort Select(ushort mode, ushort level, ReadOnlySpan<byte> thresholds, ref uint random)
    {
        ushort selected;
        do { selected = Next(ref random, (ushort)thresholds.Length); } while (thresholds[selected] == 0);
        while (selected != 0 && level < thresholds[selected])
        {
            ushort bound = selected;
            do { selected = Next(ref random, bound); } while (thresholds[selected] == 0);
        }
        return (mode & 2) != 0 && selected == 0 ? (ushort)1 : selected;
    }
    static ushort Next(ref uint random, ushort bound) { var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value; }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
