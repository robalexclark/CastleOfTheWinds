using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class InventoryStorage
{
    // Episode I 10b0:2190/2286: depth-first container/item records and byte-length custom names.
    public static byte[] Encode(ushort root, Func<ushort, byte[]> record)
    {
        ArgumentNullException.ThrowIfNull(record); // recovery-guard: e1-inventory-window-save
        using var output = new MemoryStream(); var owned = new HashSet<ushort>();
        Write(root, true, 0); return output.ToArray();

        void Write(ushort handle, bool container, int depth)
        {
            if (depth > 255 || handle == 0 || !owned.Add(handle)) throw new InvalidDataException("Inventory ownership is cyclic or duplicated."); // recovery-guard: e1-inventory-window-save
            var raw = record(handle);
            if (raw.Length < 22 || ((raw[9] & 128) != 0) != container) throw new InvalidDataException("Invalid inventory record."); // recovery-guard: e1-inventory-window-save
            int count = container ? Word(raw, 36) : raw[10] & 15;
            int size = container ? count > 1 ? (count + 8) * 5 : 45 : count > 1 ? count * 10 + 12 : 22;
            bool zeroSlotContainer = container && raw.Length == 40 && count == 0 && Word(raw, 38) == 0 && raw[0] == 15 && raw[1] == 0;
            if (raw.Length < size && !zeroSlotContainer) throw new InvalidDataException("Truncated inventory record."); // recovery-guard: e1-inventory-window-save
            if (zeroSlotContainer)
            {
                // Native storage writes 45 bytes after this zero-initialized kind-15 allocation shrinks to 40.
                output.Write(raw); output.Write(new byte[5]);
            }
            else output.Write(raw.AsSpan(0, size));
            ushort name = Word(raw, 6);
            if (name != 0)
            {
                var text = record(name); int length = text.AsSpan().IndexOf((byte)0);
                if (length is < 0 or > 255) throw new InvalidDataException("Invalid original custom name."); // recovery-guard: e1-inventory-window-save
                output.WriteByte((byte)length); output.Write(text.AsSpan(0, length));
            }
            if (!container) return;
            for (int slot = 0; slot < count; slot++)
            {
                ushort child = Word(raw, 43 + slot * 5);
                if (child != 0)
                {
                    var item = record(child);
                    if (item.Length < 10) throw new InvalidDataException("Truncated child item."); // recovery-guard: e1-inventory-window-save
                    Write(child, (item[9] & 128) != 0, depth + 1);
                }
            }
        }
    }
    // Parse completely before allocating so malformed input cannot partially replace owned inventory.
    public static ushort Decode(ReadOnlySpan<byte> input, Func<byte[], ushort> allocate, out int consumed,
        Action<int>? validateAllocationCount = null, Action<ushort>? observeNameAllocation = null)
    {
        ArgumentNullException.ThrowIfNull(allocate); // recovery-guard: e1-inventory-window-save
        byte[] bytes = input.ToArray(); int offset = 0, nodes = 0, names = 0;
        var root = Read(true, 0); consumed = offset;
        validateAllocationCount?.Invoke(nodes + names);
        return Create(root, 0);

        StoredItem Read(bool container, int depth)
        {
            if (depth > 255 || ++nodes > 32767) throw new InvalidDataException("Inventory cache exceeds ownership limits."); // recovery-guard: e1-inventory-window-save
            int minimum = container ? 40 : 11;
            if (bytes.Length - offset < minimum || ((bytes[offset + 9] & 128) != 0) != container)
                throw new InvalidDataException("Invalid inventory cache record."); // recovery-guard: e1-inventory-window-save
            int count = container ? Word(bytes, offset + 36) : bytes[offset + 10] & 15;
            int size = container ? count > 1 ? (count + 8) * 5 : 45 : count > 1 ? count * 10 + 12 : 22;
            var raw = Take(size); byte[]? name = null;
            if (Word(raw, 6) != 0)
            {
                names++;
                int length = Take(1)[0]; name = new byte[length + 1]; Take(length).CopyTo(name, 0);
                if (name.AsSpan(0, length).IndexOf((byte)0) >= 0) throw new InvalidDataException("Custom name contains an embedded terminator."); // recovery-guard: e1-inventory-window-save
            }
            var children = new List<(int Slot, StoredItem Item)>();
            if (container) for (int slot = 0; slot < count; slot++)
            {
                if (Word(raw, 43 + slot * 5) == 0) continue;
                if (bytes.Length - offset < 10) throw new InvalidDataException("Truncated child inventory."); // recovery-guard: e1-inventory-window-save
                children.Add((slot, Read((bytes[offset + 9] & 128) != 0, depth + 1)));
            }
            return new(container, raw, name, children);
        }
        byte[] Take(int length)
        {
            if (length < 0 || bytes.Length - offset < length) throw new InvalidDataException("Truncated inventory cache."); // recovery-guard: e1-inventory-window-save
            var result = bytes.AsSpan(offset, length).ToArray(); offset += length; return result;
        }
        ushort Create(StoredItem item, ushort parent)
        {
            byte[] raw = item.Raw; ushort handle = allocate(raw);
            if (handle == 0) throw new InvalidDataException("Inventory allocation returned a null handle."); // recovery-guard: e1-inventory-window-save
            if (item.Container)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(10), parent);
                BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(38), Word(raw, 36));
            }
            else raw[10] = (byte)((raw[10] & 15) * 17);
            if (item.Name is not null)
            {
                ushort name = allocate(item.Name); observeNameAllocation?.Invoke(name);
                BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(6), name);
            }
            foreach (var (slot, child) in item.Children)
                BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(43 + slot * 5), Create(child, handle));
            return handle;
        }
    }
    sealed record StoredItem(bool Container, byte[] Raw, byte[]? Name, List<(int Slot, StoredItem Item)> Children);
    static ushort Word(ReadOnlySpan<byte> raw, int offset)
    {
        if (offset < 0 || raw.Length - offset < 2) throw new InvalidDataException("Truncated inventory field."); // recovery-guard: e1-inventory-window-save
        return BinaryPrimitives.ReadUInt16LittleEndian(raw[offset..]);
    }
}
