using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ShopEntryRules
{
    //1018:0f06: stage all logical owner clears before publishing any of them.
    // Player-owned windows survive; nonplayer-root destruction also invokes its
    // window procedure and remains a separate unrecovered lifecycle.
    public static int[] PreflightWindowClose(ReadOnlySpan<byte> data, IReadOnlyDictionary<ushort, byte[]> records, ushort player)
    {
        var clear = new List<int>();
        for (int index = Word(data, 0x4cbc) - 1; index >= 0; index--)
        {
            int row = 0x4b60 + index * 17;
            if (row + 17 > data.Length)
                throw new NotSupportedException("Native1018:0f06 window-row storage is unresolved."); // recovery-guard: e1-town-merchant-dispatch
            ushort owner = Word(data, row + 15);
            if ((data[row + 11] & 1) != 0) { clear.Add(row + 15); continue; }
            if (owner == 0) continue;
            var seen = new HashSet<ushort>();
            while (true)
            {
                if (!seen.Add(owner) || !records.TryGetValue(owner, out byte[]? record) || record.Length < 12)
                    throw new NotSupportedException("Native1018:0f06 inventory-window owner ancestry is unresolved."); // recovery-guard: e1-town-merchant-dispatch
                ushort parent = Word(record, 10);
                if (parent == 0) break;
                owner = parent;
            }
            if (owner != player)
                throw new NotSupportedException("Native1018:0f06 closing inventory windows requires nonplayer-root window destruction."); // recovery-guard: e1-town-merchant-dispatch
        }
        return clear.ToArray();
    }
    public static void ApplyWindowClose(Span<byte> data, IReadOnlyList<int> ownerOffsets)
    {
        foreach (int offset in ownerOffsets) Put(data, offset, 0);
    }

    // Episode I 1088:0704. mapObject is the resolved object under the player; callbacks execute original call boundaries in order.
    public static void Enter(ushort shop, Span<byte> data, Span<byte> mapObject, ReadOnlySpan<ushort> titleIds,
        Func<ushort, ushort> createStock, Action<ushort> restock, Func<ushort, ushort> allocateTitle,
        Action<ushort> message, Action<ushort, ushort, ushort, uint> post)
    {
        Validate(data, mapObject);
        if (shop > 7 || titleIds.Length != 8) throw new ArgumentOutOfRangeException(nameof(shop));
        ArgumentNullException.ThrowIfNull(createStock); ArgumentNullException.ThrowIfNull(restock);
        ArgumentNullException.ThrowIfNull(allocateTitle); ArgumentNullException.ThrowIfNull(message); ArgumentNullException.ThrowIfNull(post);
        if (Word(data, 0x508) != 0)
        {
            message(0x2b5);
            Put(data, 0x32c, ReturnDirection(data));
            return;
        }
        int descriptor = 0x522 + shop * 14;
        if (shop is not (2 or 3))
        {
            if (Word(data, descriptor + 12) == 0) Put(data, descriptor + 12, createStock(shop));
            else restock(shop);
        }
        if (Word(data, descriptor + 10) == 0) Put(data, descriptor + 10, allocateTitle(titleIds[shop]));
        Put(data, 0x5b0, Word(mapObject, 2));
        Put(mapObject, 2, Word(data, descriptor + 12));
        Put(data, 0x5ae, shop);
        post(Word(data, 0x4cc0), 0x111, 0x68, 0);
    }

    // Episode I 1088:0ab6. Closing records the current clock, restores the prior object link and queues the step back.
    public static void Close(Span<byte> data, Span<byte> mapObject)
    {
        Validate(data, mapObject);
        ushort shop = Word(data, 0x5ae);
        if (shop > 7) throw new InvalidOperationException("No active recovered merchant to close.");
        data.Slice(0x3cfa, 4).CopyTo(data.Slice(0x524 + shop * 14, 4));
        Put(data, 0x5ae, 0xffff);
        Put(mapObject, 2, Word(data, 0x5b0));
        Put(data, 0x32c, ReturnDirection(data));
    }
    internal static ushort ReturnDirection(ReadOnlySpan<byte> data)
    {
        int y = Math.Sign(data[0x4d1e] - data[0x4d1c]) + 1, x = Math.Sign(data[0x4d1f] - data[0x4d1d]) + 1;
        return Word(data, 0x354 + (y * 3 + x) * 2);
    }
    static void Validate(ReadOnlySpan<byte> data, ReadOnlySpan<byte> mapObject)
    {
        if (data.Length != 65536 || mapObject.Length < 8) throw new ArgumentException("Expected complete player data and resolved map object.");
        if (data.Slice(0x4d1c, 4).ContainsAnyInRange((byte)64, byte.MaxValue)) throw new ArgumentException("Expected bounded current and previous map positions.");
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
