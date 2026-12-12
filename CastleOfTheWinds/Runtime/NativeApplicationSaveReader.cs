using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal sealed record NativeApplicationSaveState(byte[] Data, Dictionary<ushort, byte[]> Items,
    Dictionary<byte, byte[]> CachePayloads, Dictionary<byte, byte[]> MemoryCaches, Dictionary<ushort, byte[]> DiskCaches,
    uint? RandomState, byte? StoryFlags, NativeInventoryWindows Windows, HashSet<ushort> NameHandles, int EffectsOffset, int EffectsLength);

internal static class NativeApplicationSaveReader
{
    internal static NativeApplicationSaveState Decode(ReadOnlySpan<byte> input, ReadOnlySpan<byte> initialData)
    {
        if (initialData.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(initialData)); // recovery-guard: e1-inventory-window-save
        byte[] file = input.ToArray(), data = initialData.ToArray();
        if (file.Length < 128 || Word(file, 0) != 0x7776 || file[2] != 1 || file[3] != 1 || file[5] != 0x43 || Word(file, 8) != 128)
            throw new InvalidDataException("Unrecognized native application-save header."); // recovery-guard: e1-inventory-window-save

        int cursor = 128;
        foreach (var (offset, length) in new (int, int)[]
        {
            (0x4ce8, 128), (0x40ae, 80), (0x4918, 64), (0x0090, 6),
            (0x4d70, 24), (0x063a, 480), (0x081c, 20), (0x418e, 80)
        }) Copy(offset, length);

        int stateOffset = Word(file, 12), inventoryEnd = stateOffset - 15;
        if (inventoryEnd < cursor || stateOffset + 64 > file.Length || Word(file, 16) != stateOffset + 64)
            throw new InvalidDataException("Invalid native application-save state offsets."); // recovery-guard: e1-inventory-window-save
        var records = new Dictionary<ushort, byte[]>(); var names = new HashSet<ushort>(); ushort nextHandle = 0x6000;
        ushort Allocate(byte[] record)
        {
            if (nextHandle > ushort.MaxValue - 2) throw new NotSupportedException("Native application-save item handles exceed the recovered range."); // recovery-guard: e1-inventory-window-save
            ushort handle = nextHandle; nextHandle = (ushort)(nextHandle + 2);
            if (!records.TryAdd(handle, record)) throw new InvalidDataException("Duplicate native application-save item handle."); // recovery-guard: e1-inventory-window-save
            return handle;
        }
        ushort inventory = InventoryStorage.Decode(file.AsSpan(cursor, inventoryEnd - cursor), Allocate, out int inventoryBytes, observeNameAllocation: name => names.Add(name));
        if (inventory == 0 || inventoryBytes != inventoryEnd - cursor) throw new InvalidDataException("Invalid native player inventory block."); // recovery-guard: e1-inventory-window-save
        Put(data, 0x4dea, inventory); cursor = inventoryEnd;
        foreach (var (offset, length) in new (int, int)[] { (0x4100, 3), (0x3d7c, 5), (0x3d81, 1), (0x3d6c, 6) }) Copy(offset, length);
        if (cursor != stateOffset) throw new InvalidDataException("Native application-save state block moved."); // recovery-guard: e1-inventory-window-save
        ReadOnlySpan<byte> state = file.AsSpan(cursor, 64);
        foreach (var (target, source) in new (int, int)[]
        {
            (0x4eb6, 0), (0x4c52, 4), (0x4c54, 6), (0x4c56, 8), (0x0096, 15),
            (0x032c, 17), (0x032a, 19), (0x0830, 21), (0x00b2, 23),
            (0x4c62, 25), (0x4c64, 27), (0x0480, 29), (0x0482, 31), (0x4c60, 33)
        }) state.Slice(source, 2).CopyTo(data.AsSpan(target));
        data[0x4c58] = state[10]; state.Slice(11, 4).CopyTo(data.AsSpan(0x3cfa)); cursor += 64;
        Copy(0x4e1e, 10); Copy(0x4ce6, 2);
        if (data[0x4eb6] != 1) throw new NotSupportedException("Native10b0:0ba6 saved-phase continuation other than phase1 is unrecovered."); // recovery-guard: e1-inventory-window-save
        ushort expiryHandle = Word(data, 0x4ce6);
        if (expiryHandle != 0)
        {
            if (file.Length - cursor < 4) throw new InvalidDataException("Truncated native player expiry-list header."); // recovery-guard: e1-inventory-window-save
            int count = Word(file, cursor), capacity = Word(file, cursor + 2);
            if (count > capacity) throw new InvalidDataException("Native player expiry count exceeds its capacity."); // recovery-guard: e1-inventory-window-save
            int length = checked(Math.Max(1, count) * 10 + 4);
            if (file.Length - cursor < length) throw new InvalidDataException("Truncated native player expiry-list entries."); // recovery-guard: e1-inventory-window-save
            byte[] expiry = file.AsSpan(cursor, length).ToArray();
            Put(expiry, 2, (ushort)count);
            Put(data, 0x4ce6, Allocate(expiry));
            cursor += length;
        }

        int shopsOffset = Word(file, 20), shopsEnd = Word(file, 24), cacheTableOffset = Word(file, 28);
        if (shopsOffset != cursor + 256 || shopsEnd < shopsOffset + 140 || cacheTableOffset != shopsEnd + 0xc6 || cacheTableOffset > file.Length)
            throw new InvalidDataException("Invalid native application-save merchant/window offsets."); // recovery-guard: e1-inventory-window-save
        uint? randomState = null; byte? storyFlags = null;
        if (file.AsSpan(cursor, 8).SequenceEqual("COTWCS01"u8))
        {
            randomState = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cursor + 8));
            storyFlags = file[cursor + 12];
        }
        cursor = shopsOffset; Copy(0x522, 140);
        for (int shop = 0; shop < 10; shop++)
        {
            int offset = 0x522 + shop * 14;
            ushort title = Word(data, offset + 10);
            if (title != 0)
            {
                if (cursor >= shopsEnd) throw new InvalidDataException("Truncated native merchant title."); // recovery-guard: e1-inventory-window-save
                int length = file[cursor++];
                if (shopsEnd - cursor < length) throw new InvalidDataException("Truncated native merchant title bytes."); // recovery-guard: e1-inventory-window-save
                var text = new byte[length + 1]; file.AsSpan(cursor, length).CopyTo(text); cursor += length;
                ushort restoredTitle = Allocate(text); names.Add(restoredTitle); Put(data, offset + 10, restoredTitle);
            }
            ushort stock = Word(data, offset + 12);
            if (stock != 0)
            {
                ushort restored = InventoryStorage.Decode(file.AsSpan(cursor, shopsEnd - cursor), Allocate, out int bytes, observeNameAllocation: name => names.Add(name));
                if (restored == 0) throw new InvalidDataException("Native merchant inventory resolved to a null handle."); // recovery-guard: e1-inventory-window-save
                cursor += bytes; Put(data, offset + 12, restored);
            }
        }
        if (cursor != shopsEnd) throw new InvalidDataException("Native merchant tail boundary changed."); // recovery-guard: e1-inventory-window-save
        var windows = NativeInventoryWindowStorage.Decode(file.AsSpan(shopsEnd, 0xc6), inventory,
            handle => records.TryGetValue(handle, out byte[]? raw) ? raw : throw new InvalidDataException("Native inventory window owner is unresolved.")); // recovery-guard: e1-inventory-window-save
        // Fresh-process callers bind logical owners after restoring the active floor.
        // Keep the saved logical host size; browser pixel geometry is independent.
        data.AsSpan(0x4b60, 8 * 17).Clear(); Put(data, 0x4cbc, 0);
        Put(data, 0x4128, windows.Width); Put(data, 0x412a, windows.Height);

        int metadataOffset = cacheTableOffset + 23 * 4, timestampsOffset = metadataOffset + 22 * 36;
        int payloadOffset = timestampsOffset + 22 * 4;
        int effectsOffset = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(32));
        if (payloadOffset > file.Length || effectsOffset < payloadOffset || effectsOffset > file.Length - 4)
            throw new InvalidDataException("Invalid native cache/effect offsets."); // recovery-guard: e1-inventory-window-save
        var offsets = new uint[23];
        for (int i = 0; i < offsets.Length; i++) offsets[i] = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cacheTableOffset + i * 4));
        file.AsSpan(metadataOffset, 22 * 36).CopyTo(data.AsSpan(0x3d86));
        file.AsSpan(timestampsOffset, 22 * 4).CopyTo(data.AsSpan(0x4e48));
        uint firstCache = offsets.Take(22).Where(offset => offset != 0).DefaultIfEmpty(0u).Min();
        if (firstCache < payloadOffset || firstCache == 0 || firstCache > file.Length)
            throw new InvalidDataException("Native application-save has no valid first cache payload."); // recovery-guard: e1-inventory-window-save
        int effectLimit = effectsOffset < firstCache ? checked((int)firstCache) : file.Length;
        int effectCursor = effectsOffset;
        for (int index = 0; index < 2; index++)
        {
            int pointer = 0x504 + index * 2;
            if (effectLimit - effectCursor < 2) throw new InvalidDataException("Truncated native timed-effect pointer."); // recovery-guard: e1-inventory-window-save
            ushort sourceHandle = Word(file, effectCursor); effectCursor += 2;
            if (sourceHandle == 0) { Put(data, pointer, 0); continue; }
            if (effectLimit - effectCursor < 4) throw new InvalidDataException("Truncated native timed-effect list."); // recovery-guard: e1-inventory-window-save
            int count = Word(file, effectCursor), capacity = Word(file, effectCursor + 2), length = checked(Math.Max(1, count) * 10 + 4);
            if (count > capacity || effectLimit - effectCursor < length) throw new InvalidDataException("Invalid native timed-effect list count or length."); // recovery-guard: e1-inventory-window-save
            byte[] effects = file.AsSpan(effectCursor, length).ToArray();
            // Native10b0:0ba6 restores the stored entries and rebuilds the capacity word from their count.
            Put(effects, 2, (ushort)count);
            Put(data, pointer, Allocate(effects)); effectCursor += length;
        }
        // Earlier C# saves above 64 KiB stored effects before the first cache.
        bool effectsBeforeCaches = effectsOffset < firstCache;
        if (effectsBeforeCaches ? effectCursor != firstCache || offsets[22] != file.Length : effectCursor != file.Length || offsets[22] != effectsOffset)
            throw new InvalidDataException("Native application-save cache and timed-effect boundaries are invalid."); // recovery-guard: e1-inventory-window-save
        var caches = new Dictionary<byte, byte[]>(); var memoryCaches = new Dictionary<byte, byte[]>(); var diskCaches = new Dictionary<ushort, byte[]>();
        bool forceDisk = Word(data, 0x4c6e) != 0;
        for (int level = 0; level < 22; level++)
        {
            int descriptor = 0x3d8c + level * 36; ushort memoryHandle = Word(data, descriptor), diskToken = Word(data, descriptor + 2);
            if (memoryHandle != 0 && diskToken != 0 && !forceDisk)
            {
                // Native1329 reconstructs one payload in memory and clears the alternate disk descriptor.
                Put(data, descriptor + 2, 0); diskToken = 0;
            }
            if ((offsets[level] != 0) != (memoryHandle != 0 || diskToken != 0))
                throw new InvalidDataException($"Native level{level} cache descriptor and offset differ."); // recovery-guard: e1-inventory-window-save
            if (offsets[level] == 0) continue;
            int next = level + 1; while (next < offsets.Length && offsets[next] == 0) next++;
            uint start = offsets[level], end = offsets[next];
            if (start < payloadOffset || end <= start || end > file.Length ||
                start < effectCursor && effectsOffset < end)
                throw new InvalidDataException($"Invalid native level{level} cache payload range."); // recovery-guard: e1-inventory-window-save
            byte[] payload = file.AsSpan(checked((int)start), checked((int)(end - start))).ToArray();
            caches.Add((byte)level, payload);
            if (forceDisk)
            {
                // Native138a..139b creates a fresh temporary file for every present payload.
                // Logical tokens are fresh ordinals; Win16 filename identities are host-local.
                memoryHandle = 0; diskToken = checked((ushort)(diskCaches.Count + 1));
                Put(data, descriptor, 0); Put(data, descriptor + 2, diskToken);
            }
            if (memoryHandle != 0) memoryCaches.Add((byte)level, payload);
            else if (!diskCaches.TryAdd(diskToken, payload)) throw new InvalidDataException("Duplicate native disk-cache token."); // recovery-guard: e1-inventory-window-save
        }
        ushort currentLevel = Word(data, 0x96);
        if (currentLevel >= 22 || !caches.ContainsKey((byte)currentLevel))
            throw new NotSupportedException("Native application save has no recovered active-level cache."); // recovery-guard: e1-inventory-window-save

        ushort validationHandle = 1;
        ushort ValidateAllocation(byte[] _)
        {
            if (validationHandle > ushort.MaxValue - 2) throw new InvalidDataException("Too many records in a native level cache."); // recovery-guard: e1-inventory-window-save
            ushort handle = validationHandle; validationHandle = (ushort)(validationHandle + 2); return handle;
        }
        foreach (byte[] cache in caches.Values)
        {
            RestoredLevel level = LevelStorage.Decode(cache, ValidateAllocation, _ => { }, out int consumed);
            if (!LevelStorage.HasValidNativePadding(cache, consumed))
                throw new InvalidDataException("Unexpected data after a native level cache."); // recovery-guard: e1-inventory-window-save
            for (int cell = 0; cell < 4096; cell++)
            {
                byte index = level.Map[cell * 3 + 2];
                if (index != 0 && !level.Objects.ContainsKey(index)) throw new InvalidDataException("Native level cache map refers to a missing object record."); // recovery-guard: e1-inventory-window-save
            }
        }
        return new(data, records, caches, memoryCaches, diskCaches, randomState, storyFlags, windows, names, effectsOffset, effectCursor - effectsOffset);

        void Copy(int target, int length)
        {
            if (length < 0 || cursor > file.Length - length) throw new InvalidDataException("Truncated native application-save block."); // recovery-guard: e1-inventory-window-save
            file.AsSpan(cursor, length).CopyTo(data.AsSpan(target)); cursor += length;
        }
    }

    static ushort Word(byte[] data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
    static void Put(byte[] data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), value);
}
