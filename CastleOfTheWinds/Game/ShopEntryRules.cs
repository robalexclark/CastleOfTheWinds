using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct WindowClosePlan(ReadOnlyMemory<byte> Rows, ushort Count, ushort ActiveIndex);

public static class ShopEntryRules
{
    //1018:0f06 and OBJLISTWNDPROC WM_DESTROY ->1028:03f0.
    // Stage logical rows, including the original inactive-copy tail. Pixel layout
    // belongs to the view; removal never frees inventory or item records.
    public static WindowClosePlan PreflightWindowClose(ReadOnlySpan<byte> data, IReadOnlyDictionary<ushort, byte[]> records, ushort player)
    {
        int count = Word(data, 0x4cbc), remaining = count;
        if (count * 17 > data.Length - 0x4b60)
            throw new NotSupportedException("Native1018:0f06 window-row storage is unresolved."); // recovery-guard: e1-town-merchant-dispatch
        byte[] rows = data.Slice(0x4b60, count * 17).ToArray();
        ushort active = Word(data, 0x4914);
        for (int index = count - 1; index >= 0; index--)
        {
            int row = index * 17;
            ushort owner = Word(rows, row + 15);
            if ((rows[row + 11] & 1) != 0) { Put(rows, row + 15, 0); continue; }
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
            if (owner == player) continue;
            RemoveRow(rows, index, ref remaining, ref active);
        }
        return new(rows, checked((ushort)remaining), active);
    }
    public static void ApplyWindowClose(Span<byte> data, WindowClosePlan plan)
    {
        plan.Rows.Span.CopyTo(data.Slice(0x4b60));
        Put(data, 0x4cbc, plan.Count); Put(data, 0x4914, plan.ActiveIndex);
    }

    // Native1028:03f0, shared by ordinary child close and parent destruction.
    public static void RemoveWindowRow(Span<byte> data, int index)
    {
        int count=Word(data,0x4cbc); ushort active=Word(data,0x4914);
        if ((uint)index >= count) throw new ArgumentOutOfRangeException(nameof(index));
        RemoveRow(data[0x4b60..],index,ref count,ref active);
        Put(data,0x4cbc,(ushort)count); Put(data,0x4914,active);
    }
    // Native1028:09dc closes a container's windows and their descendants.
    public static void CloseContainerWindows(Span<byte> data, IReadOnlyDictionary<ushort, byte[]> records, ushort container)
    {
        for (int index = Word(data, 0x4cbc) - 1; index >= 0; index--)
        {
            ushort owner = Word(data, 0x4b6f + index * 17);
            var visited = new HashSet<ushort>();
            while (owner != 0)
            {
                if (owner == container) { RemoveWindowRow(data, index); break; }
                if (!visited.Add(owner) || !records.TryGetValue(owner, out byte[]? record) || record.Length < 12)
                    throw new NotSupportedException("Native1028:09dc inventory-window owner ancestry is unresolved."); // recovery-guard: e1-container-transfer
                owner = Word(record, 10);
            }
        }
    }
    static void RemoveRow(Span<byte> rows, int index, ref int count, ref ushort active)
    {
        if (index <= unchecked((short)active)) active=unchecked((ushort)(active-1));
        rows.Slice((index+1)*17,(count-index-1)*17).CopyTo(rows[(index*17)..]);
        count--;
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
        Close(data, mapObject, 2);
    }
    internal static void Close(Span<byte> data, Span<byte> restoreStorage, int restoreOffset)
    {
        if (data.Length != 65536 || restoreOffset < 0 || restoreOffset > restoreStorage.Length - 2)
            throw new ArgumentException("Expected complete player data and writable merchant contents word.");
        if (data.Slice(0x4d1c, 4).ContainsAnyInRange((byte)64, byte.MaxValue))
            throw new ArgumentException("Expected bounded current and previous map positions.");
        ushort shop = Word(data, 0x5ae);
        if (shop > 7) throw new InvalidOperationException("No active recovered merchant to close.");
        data.Slice(0x3cfa, 4).CopyTo(data.Slice(0x524 + shop * 14, 4));
        Put(data, 0x5ae, 0xffff);
        Put(restoreStorage, restoreOffset, Word(data, 0x5b0));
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
