using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ShopStockOwnershipRules
{
    // Episode I 1088:1910/1998: descriptors own stock in town; map objects own it in cached town state.
    public static void Transfer(Span<byte> data, IReadOnlyDictionary<byte, byte[]> objects, bool leaving)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        int first = Word(data, 0x96) == 0 ? 0 : 4, end = first == 0 ? 4 : 10;
        var transfers = new List<(int Descriptor, byte[]? Object)>();
        for (int shop = first; shop < end; shop++)
        {
            int descriptor = 0x522 + shop * 14;
            if (leaving && Word(data, descriptor + 12) == 0) continue;
            byte y = data[descriptor], x = data[descriptor + 1];
            if (x >= 64 || y >= 64) throw new InvalidDataException("Merchant position is outside the map.");
            byte index = data[0xce2 + (y * 64 + x) * 3 + 2];
            // The shipped fourth town descriptor points at a tile with no object; native entry reads its null sentinel.
            if (!leaving && index == 0 && Word(data, 0x4960) == 0) { transfers.Add((descriptor, null)); continue; }
            if (index == 0 || !objects.TryGetValue(index, out var obj) || obj.Length != 8)
                throw new InvalidDataException("Merchant map object is unresolved.");
            transfers.Add((descriptor, obj));
        }
        foreach (var (descriptor, obj) in transfers)
        {
            if (obj is null) { Put(data, descriptor + 12, Word(data, 2)); continue; }
            if (leaving) { Put(obj, 2, Word(data, descriptor + 12)); Put(data, descriptor + 12, 0); }
            else { Put(data, descriptor + 12, Word(obj, 2)); Put(obj, 2, 0); }
        }
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
