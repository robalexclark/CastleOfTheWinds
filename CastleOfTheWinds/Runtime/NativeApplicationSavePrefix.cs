using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class NativeApplicationSavePrefix
{
    static ReadOnlySpan<byte> ManagedStateMagic => "COTWCS01"u8;

    // Episode I 10b0:01fe writes these blocks before its variable level-cache payloads.
    internal static byte[] Encode(ReadOnlySpan<byte> data, Func<ushort, byte[]> record, IReadOnlyDictionary<byte, byte[]> cachePayloads,
        NativeInventoryWindows? windows = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data)); // recovery-guard: e1-inventory-window-save
        ArgumentNullException.ThrowIfNull(record); // recovery-guard: e1-inventory-window-save
        ArgumentNullException.ThrowIfNull(cachePayloads); // recovery-guard: e1-inventory-window-save
        for (int level = 0; level < 22; level++)
        {
            bool cached = Word(data, 0x3d8c + level * 36) != 0 || Word(data, 0x3d8e + level * 36) != 0;
            if (cached != cachePayloads.ContainsKey((byte)level))
                throw new NotSupportedException("Application-save level-cache descriptors and payloads do not match."); // recovery-guard: e1-inventory-window-save
        }
        if (cachePayloads.Keys.Any(level => level >= 22))
            throw new NotSupportedException("Application-save cache slots beyond level21 are not supported."); // recovery-guard: e1-inventory-window-save
        using var output = new MemoryStream();
        output.Write(new byte[128]);
        output.Write(data.Slice(0x4ce8, 128)); output.Write(data.Slice(0x40ae, 80));
        output.Write(data.Slice(0x4918, 64)); output.Write(data.Slice(0x0090, 6));
        output.Write(data.Slice(0x4d70, 24)); output.Write(data.Slice(0x063a, 480));
        output.Write(data.Slice(0x081c, 20)); output.Write(data.Slice(0x418e, 80));
        ushort inventory = Word(data, 0x4dea);
        if (inventory == 0) throw new InvalidDataException("Application save has no player inventory."); // recovery-guard: e1-inventory-window-save
        output.Write(InventoryStorage.Encode(inventory, record));
        output.Write(data.Slice(0x4100, 3)); output.Write(data.Slice(0x3d7c, 5));
        output.Write(data.Slice(0x3d81, 1)); output.Write(data.Slice(0x3d6c, 6));

        ushort stateOffset = checked((ushort)output.Position);
        var state = new byte[64];
        Put(state, 0, Word(data, 0x4eb6)); Put(state, 4, Word(data, 0x4c52));
        Put(state, 6, Word(data, 0x4c54)); Put(state, 8, Word(data, 0x4c56));
        state[10] = data[0x4c58]; data.Slice(0x3cfa, 4).CopyTo(state.AsSpan(11));
        data.Slice(0x0096, 2).CopyTo(state.AsSpan(15));
        Put(state, 17, Word(data, 0x032c)); Put(state, 19, Word(data, 0x032a));
        Put(state, 21, Word(data, 0x0830)); Put(state, 23, Word(data, 0x00b2));
        Put(state, 25, Word(data, 0x4c62)); Put(state, 27, Word(data, 0x4c64));
        Put(state, 29, Word(data, 0x0480)); Put(state, 31, Word(data, 0x0482)); Put(state, 33, Word(data, 0x4c60));
        output.Write(state);
        output.Write(data.Slice(0x4e1e, 10)); output.Write(data.Slice(0x4ce6, 2));
        ushort expiryHandle = Word(data, 0x4ce6);
        if (expiryHandle != 0)
        {
            byte[] expiry = record(expiryHandle);
            if (expiry.Length < 4) throw new InvalidDataException("Application-save player expiry-list header is truncated."); // recovery-guard: e1-inventory-window-save
            int count = Word(expiry, 0), capacity = Word(expiry, 2);
            if (count > capacity || expiry.Length != Math.Max(14, 4 + capacity * 10))
                throw new InvalidDataException("Application-save player expiry-list count or capacity is invalid."); // recovery-guard: e1-inventory-window-save
            int length = checked(Math.Max(1, count) * 10 + 4);
            output.Write(expiry.AsSpan(0, length));
        }

        // Native 10b0:0ba6 skips this block; keep C# continuation state here for fresh-process loads.
        var managedState = new byte[256];
        ManagedStateMagic.CopyTo(managedState);
        BinaryPrimitives.WriteUInt32LittleEndian(managedState.AsSpan(8), BinaryPrimitives.ReadUInt32LittleEndian(data[0x4eb2..]));
        managedState[12] = data[0x4eb7];
        output.Write(managedState);
        ushort shopsOffset = checked((ushort)output.Position);
        output.Write(data.Slice(0x522, 140));
        for (int shop = 0; shop < 10; shop++)
        {
            int offset = 0x522 + shop * 14;
            ushort name = Word(data, offset + 10);
            if (name != 0)
            {
                byte[] raw = record(name);
                int length = Array.IndexOf(raw, (byte)0);
                if (length < 0) throw new InvalidDataException("Application-save merchant name is not null-terminated."); // recovery-guard: e1-inventory-window-save
                if (length > byte.MaxValue) throw new NotSupportedException("Application-save merchant name exceeds the native one-byte length."); // recovery-guard: e1-inventory-window-save
                output.WriteByte((byte)length);
                output.Write(raw.AsSpan(0, length));
            }
            ushort stock = Word(data, offset + 12);
            if (stock != 0) output.Write(InventoryStorage.Encode(stock, record));
        }
        ushort shopsEnd = checked((ushort)output.Position);
        if (windows is null && Word(data, 0x4cbc) != 0)
            throw new InvalidDataException("Application-save window lists require their logical owner and geometry bindings."); // recovery-guard: e1-inventory-window-save
        windows ??= new(Word(data, 0x4128), Word(data, 0x412a), []);
        output.Write(NativeInventoryWindowStorage.Encode(windows, inventory, record));
        ushort cacheTableOffset = checked((ushort)output.Position);
        output.Write(new byte[23 * 4]);
        output.Write(data.Slice(0x3d86, 22 * 36));
        output.Write(data.Slice(0x4e48, 22 * 4));
        using var effectBlock = new MemoryStream();
        foreach (int pointerOffset in new[] { 0x504, 0x506 })
        {
            effectBlock.Write(data.Slice(pointerOffset, 2));
            ushort handle = Word(data, pointerOffset);
            if (handle == 0) continue;
            byte[] effects = record(handle);
            ArgumentNullException.ThrowIfNull(effects); // recovery-guard: e1-inventory-window-save
            if (effects.Length < 4) throw new InvalidDataException("Application-save timed effect-list header is truncated."); // recovery-guard: e1-inventory-window-save
            int count = Word(effects, 0);
            if (count > Word(effects, 2)) throw new InvalidDataException("Application-save timed effect count exceeds its capacity."); // recovery-guard: e1-inventory-window-save
            int length = checked(Math.Max(1, count) * 10 + 4);
            if (effects.Length < length) throw new InvalidDataException("Application-save timed effect-list entries are truncated."); // recovery-guard: e1-inventory-window-save
            effectBlock.Write(effects.AsSpan(0, length));
        }
        byte[] serializedEffects = effectBlock.ToArray();
        bool effectsBeforeCaches = (long)output.Position + cachePayloads.Values.Sum(payload => (long)payload.Length) > ushort.MaxValue;
        ushort effectsOffset = 0;
        if (effectsBeforeCaches)
        {
            effectsOffset = checked((ushort)output.Position);
            output.Write(serializedEffects);
        }
        var cacheOffsets = new uint[23];
        for (byte level = 0; level < 22; level++)
        {
            if (!cachePayloads.TryGetValue(level, out byte[]? payload)) continue;
            ArgumentNullException.ThrowIfNull(payload); // recovery-guard: e1-inventory-window-save
            cacheOffsets[level] = checked((uint)output.Position);
            output.Write(payload);
        }
        cacheOffsets[22] = checked((uint)output.Position);
        if (!effectsBeforeCaches)
        {
            effectsOffset = checked((ushort)output.Position);
            output.Write(serializedEffects);
        }
        output.Position = cacheTableOffset;
        Span<byte> offsetBytes = stackalloc byte[4];
        foreach (uint offset in cacheOffsets)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(offsetBytes, offset);
            output.Write(offsetBytes);
        }

        var header = new byte[128];
        BinaryPrimitives.WriteUInt16LittleEndian(header, 0x7776);
        header[2] = 1; header[3] = 1; header[5] = 0x43;
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(8), 0x80);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12), stateOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(16), checked((ushort)(stateOffset + state.Length)));
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(20), shopsOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(24), shopsEnd);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(28), cacheTableOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(32), effectsOffset);
        output.Position = 0; output.Write(header);
        return output.ToArray();
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
