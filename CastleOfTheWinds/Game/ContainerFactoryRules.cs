using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ContainerFactoryRules
{
    // Episode I 1070:0470/0a58 through the contents branch; recursive creation belongs to the caller.
    public static byte[] CreateEmpty(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random, Action<byte[], int>? beforeResize = null)
    {
        if (request.Kind is not (15 or 16))
            throw new NotSupportedException("Expected the original container kind."); // recovery-guard: e1-item-factory-dispatch
        int count = request.Kind == 15 ? 6 : 14;
        if (request.Subtype >= count || definitions.Length < 0xe92) throw new ArgumentException("Invalid subtype or incomplete original definitions.");
        uint state = random; ushort subtype = request.Subtype;
        int selection = request.Kind == 15 ? 0x194 : 0x22a;
        if (request.Kind == 16 && (request.Mode & 4) != 0 && RejectsSubtype(request.Mode, subtype))
        {
            bool reachable = false;
            for (ushort candidate = 10; candidate < count; candidate++)
                if (!RejectsSubtype(request.Mode, candidate) && definitions[selection + candidate] != 0 && request.Level >= definitions[selection + candidate])
                    reachable = true;
            if (!reachable)
                throw new NotSupportedException("Native1070:0a9d cannot reach a subtype accepted by the requested container filters."); // recovery-guard: e1-item-factory-dispatch
        }
        if (subtype == 0 && (request.Mode & 64) == 0)
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(selection, count), ref state);
        while (request.Kind == 16 && RejectsSubtype(request.Mode, subtype))
            subtype = LevelSelectionRules.Select(request.Mode, request.Level, definitions.Slice(selection, count), ref state);
        var item = new byte[45]; item[0] = (byte)request.Kind; item[1] = (byte)subtype; item[9] = 0x80;
        Put(item, 38, 1);
        if (request.Kind == 15)
        {
            int entry = 0x635 + subtype * 14; ushort slots = Word(definitions, entry);
            int size = (slots + 8) * 5;
            if (size < 40 || size > ushort.MaxValue || (subtype == 4 && size < 90) || (subtype == 5 && size < 70))
                throw new ArgumentException("Invalid native container slot table.", nameof(definitions));
            item[9] |= 0x41;
            definitions.Slice(entry + 2, 4).CopyTo(item.AsSpan(2));
            Put32(item, 12, 300); Put32(item, 16, 300);
            definitions.Slice(entry + 6, 8).CopyTo(item.AsSpan(20));
            beforeResize?.Invoke(item, size); Array.Resize(ref item, size); Put(item, 36, slots); Put(item, 38, slots);
            if (subtype == 4)
                for (int offset = 50; offset < 90; offset += 10) { item[offset] = 1; item[offset + 5] = 2; }
            if (subtype == 5)
                for (int offset = 50; offset < 70; offset += 5) item[offset] = 3;
        }
        else
        {
            int entry = 0xc7e + subtype * 38;
            definitions.Slice(entry + 4, 4).CopyTo(item.AsSpan(2));
            definitions.Slice(entry + 8, 24).CopyTo(item.AsSpan(12));
            item[9] |= (byte)(1 | ((definitions[entry] & 1) << 4) | ((definitions[entry + 2] & 1) << 5));
            if (subtype is >= 10 and <= 12) item[9] |= 2;
            if (subtype == 13)
            {
                beforeResize?.Invoke(item, 65); Array.Resize(ref item, 65); item[9] |= 0x40; Put(item, 36, 4); Put(item, 38, 4);
                for (int offset = 40; offset < 60; offset += 5) item[offset] = 0x12;
            }
        }
        random = state;
        return item;
    }
    static bool RejectsSubtype(ushort mode, ushort subtype) =>
        (mode & 4) != 0 && subtype < 10 || (mode & 1) != 0 && subtype is 10 or 11;
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
    static void Put32(Span<byte> data, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(data[offset..], value);
}
