using System.Buffers.Binary;

namespace CastleOfTheWinds.Runtime;

// A live logical view. Owner is rebound after inventory decoding; HWNDs are not save data.
internal sealed record NativeInventoryWindow(short X, short Y, short Width, short Height, ushort Owner, bool Ground);

internal sealed record NativeInventoryWindows(ushort Width, ushort Height, IReadOnlyList<NativeInventoryWindow> Views);

internal static class NativeInventoryWindowStorage
{
    internal const int ByteLength = 198;

    // 10b0:06dd..0814: 6-byte header, eight 24-byte rows. Each path has seven
    // ancestor slots at most, followed by FFFF. Unused native stack bytes are not state.
    internal static byte[] Encode(NativeInventoryWindows windows, ushort player, Func<ushort, byte[]> record)
    {
        ArgumentNullException.ThrowIfNull(windows); // recovery-guard: e1-inventory-window-save
        ArgumentNullException.ThrowIfNull(record); // recovery-guard: e1-inventory-window-save
        if (windows.Views.Count > 8) throw new InvalidDataException("Native inventory window count exceeds eight."); // recovery-guard: e1-inventory-window-save
        var bytes = new byte[ByteLength];
        Put(bytes, 0, checked((ushort)windows.Views.Count)); Put(bytes, 2, windows.Width); Put(bytes, 4, windows.Height);
        for (int index = 0; index < windows.Views.Count; index++)
        {
            NativeInventoryWindow view = windows.Views[index];
            int row = 6 + index * 24;
            Put(bytes, row, unchecked((ushort)view.X)); Put(bytes, row + 2, unchecked((ushort)view.Y));
            Put(bytes, row + 4, unchecked((ushort)view.Width)); Put(bytes, row + 6, unchecked((ushort)view.Height));
            Put(bytes, row + 22, ushort.MaxValue); // 10b0:075c always initializes the final path word.
            ushort[] path = view.Ground || view.Owner == player ? [] : Path(view.Owner, player, record);
            // Native first builds backwards from the final sentinel, then memmoves
            // the path to its front. Keep the initialized duplicate suffix as well.
            for (int slot = 0; slot < path.Length; slot++) Put(bytes, row + 8 + (7 - path.Length + slot) * 2, path[slot]);
            bytes.AsSpan(row + 8 + (7 - path.Length) * 2, (path.Length + 1) * 2).CopyTo(bytes.AsSpan(row + 8));
        }
        return bytes;
    }

    // 1018:007a..01ff. The browser adopts the saved logical host size; native
    // callers with a different host size instead get the ground view and carried bag.
    internal static NativeInventoryWindows Decode(ReadOnlySpan<byte> bytes, ushort player, Func<ushort, byte[]> record,
        ushort? hostWidth = null, ushort? hostHeight = null)
    {
        if (bytes.Length != ByteLength) throw new InvalidDataException("Native inventory window block must contain 198 bytes."); // recovery-guard: e1-inventory-window-save
        int count = Word(bytes, 0);
        if (count > 8) throw new InvalidDataException("Native inventory window count exceeds eight."); // recovery-guard: e1-inventory-window-save
        ushort width = hostWidth ?? Word(bytes, 2), height = hostHeight ?? Word(bytes, 4);
        var views = new List<NativeInventoryWindow>();
        if (width != Word(bytes, 2) || height != Word(bytes, 4))
        {
            views.Add(new(0, 0, 0, 0, 0, true));
            byte[] inventory = Container(player, record);
            ushort bag = Word(inventory, 43 + 13 * 5);
            if (bag != 0) { _ = Container(bag, record); views.Add(new(0, 0, 0, 0, bag, false)); }
            return new(width, height, views);
        }
        for (int index = 0; index < count; index++)
        {
            int row = 6 + index * 24, length = 0;
            while (length < 8 && Word(bytes, row + 8 + length * 2) != ushort.MaxValue) length++;
            if (length == 8) throw new InvalidDataException("Native inventory window path has no terminator."); // recovery-guard: e1-inventory-window-save
            ushort owner = player;
            for (int component = 0; component < length; component++)
            {
                byte[] parent = Container(owner, record);
                ushort slot = Word(bytes, row + 8 + component * 2);
                if (slot >= Word(parent, 36)) throw new InvalidDataException("Native inventory window path exceeds its container slots."); // recovery-guard: e1-inventory-window-save
                owner = Word(parent, 43 + slot * 5);
                _ = Container(owner, record);
            }
            views.Add(new(unchecked((short)Word(bytes, row)), unchecked((short)Word(bytes, row + 2)),
                unchecked((short)Word(bytes, row + 4)), unchecked((short)Word(bytes, row + 6)), length == 0 ? (ushort)0 : owner, length == 0));
        }
        return new(width, height, views);
    }

    // Recompute on every save: native item movement can change both parent and slot.
    internal static ushort[] Path(ushort owner, ushort player, Func<ushort, byte[]> record)
    {
        var path = new List<ushort>(); var visited = new HashSet<ushort>();
        while (owner != player)
        {
            if (path.Count == 7 || !visited.Add(owner)) throw new InvalidDataException("Native inventory window ancestry is cyclic or exceeds seven slots."); // recovery-guard: e1-inventory-window-save
            byte[] child = Container(owner, record);
            ushort parentHandle = Word(child, 10);
            byte[] parent = Container(parentHandle, record);
            int count = Word(parent, 36), found = -1;
            for (int slot = 0; slot < count; slot++)
                if (Word(parent, 43 + slot * 5) == owner) { found = slot; break; }
            if (found < 0) throw new InvalidDataException("Native inventory window owner is absent from its parent."); // recovery-guard: e1-inventory-window-save
            path.Add(checked((ushort)found)); owner = parentHandle;
        }
        path.Reverse(); return path.ToArray();
    }

    static byte[] Container(ushort handle, Func<ushort, byte[]> record)
    {
        if (handle == 0) throw new InvalidDataException("Native inventory window has a null container owner."); // recovery-guard: e1-inventory-window-save
        byte[] raw = record(handle);
        if (raw.Length < 40 || (raw[9] & 128) == 0 || raw.Length < 40 + Word(raw, 36) * 5)
            throw new InvalidDataException("Native inventory window owner is not a complete container."); // recovery-guard: e1-inventory-window-save
        return raw;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset)
    {
        if (offset < 0 || data.Length - offset < 2) throw new InvalidDataException("Truncated native inventory window field."); // recovery-guard: e1-inventory-window-save
        return BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    }
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
