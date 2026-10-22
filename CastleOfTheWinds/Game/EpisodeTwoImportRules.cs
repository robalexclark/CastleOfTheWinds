using System.Buffers.Binary;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Game;

internal static class EpisodeTwoImportRules
{
    // Native CASTLE2 1098:0ba6 reads these seven blocks before the inventory at file offset 1010.
    internal static void ApplyCoreBlocks(byte[] data, ReadOnlySpan<byte> stream)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        if (stream.Length != 754) throw new InvalidDataException("Truncated or oversized Episode Two core import blocks.");
        stream[..80].CopyTo(data.AsSpan(0x41a0));
        stream.Slice(80, 64).CopyTo(data.AsSpan(0x4a1e));
        stream.Slice(144, 6).CopyTo(data.AsSpan(0x90));
        stream.Slice(150, 24).CopyTo(data.AsSpan(0x4e76));
        stream.Slice(174, 480).CopyTo(data.AsSpan(0x558));
        stream.Slice(654, 20).CopyTo(data.AsSpan(0x73a));
        stream.Slice(674, 80).CopyTo(data.AsSpan(0x4294));
    }

    // Native CASTLE2 1098:10bf..1124 copies a different prefix for an Episode II save; both paths then copy the final four words.
    // shortcut: state transfer only; upgrade when the remaining native import path is connected.
    internal static void ApplyStateBlock(byte[] data, ReadOnlySpan<byte> state, bool partOne)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        if (state.Length != 64) throw new ArgumentException("Expected the native 64-byte save state block.", nameof(state));
        if (!partOne)
        {
            state[..2].CopyTo(data.AsSpan(0x4fce));
            state.Slice(4, 7).CopyTo(data.AsSpan(0x4d58));
            state.Slice(11, 2).CopyTo(data.AsSpan(0x3d0a));
            state.Slice(13, 2).CopyTo(data.AsSpan(0x3d0c));
            state.Slice(15, 2).CopyTo(data.AsSpan(0x0096));
            state.Slice(17, 2).CopyTo(data.AsSpan(0x023a));
            state.Slice(19, 2).CopyTo(data.AsSpan(0x0238));
            state.Slice(21, 2).CopyTo(data.AsSpan(0x074e));
            state.Slice(29, 2).CopyTo(data.AsSpan(0x0388));
            state.Slice(31, 2).CopyTo(data.AsSpan(0x038a));
        }
        state.Slice(33, 2).CopyTo(data.AsSpan(0x4d66));
        state.Slice(23, 2).CopyTo(data.AsSpan(0x00b2));
        state.Slice(25, 2).CopyTo(data.AsSpan(0x4d68));
        state.Slice(27, 2).CopyTo(data.AsSpan(0x4d6a));
    }

    // Native CASTLE2 1098:1006 stores the recursive inventory reader's return handle at DS:4ef0.
    internal static int ApplyInventoryBlock(byte[] data, ItemStore items, ReadOnlySpan<byte> stream)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        ushort root = InventoryStorage.Decode(stream, items.Allocate, out int consumed,
            count => EnsureListHandles(items, count));
        ItemStore.Put(data, 0x4ef0, root);
        return consumed;
    }

    // Native CASTLE2 1098:1013..107f copies the 15 bytes between the inventory and state blocks.
    internal static void ApplyFixedFields(byte[] data, ReadOnlySpan<byte> stream)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        if (stream.Length != 15) throw new InvalidDataException("Expected the native 15-byte Episode Two Part One field block.");
        stream[..3].CopyTo(data.AsSpan(0x41f2));
        stream.Slice(3, 5).CopyTo(data.AsSpan(0x3d8c));
        stream.Slice(8, 1).CopyTo(data.AsSpan(0x3d91));
        stream.Slice(9, 6).CopyTo(data.AsSpan(0x3d7c));
    }

    // Native CASTLE2 1098:1141..1209 reads ten bytes to DS:4f1e and an optional LocalAlloc list.
    internal static int ApplyAuxiliaryBlock(byte[] data, ItemStore items, ReadOnlySpan<byte> stream)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        if (stream.Length < 12) throw new InvalidDataException("Truncated Episode Two import auxiliary block.");
        int cursor = 12;
        byte[]? list = ReadLocalList(stream, ref cursor, BinaryPrimitives.ReadUInt16LittleEndian(stream[10..]));
        EnsureListHandles(items, list is null ? 0 : 1);
        ushort handle = list is null ? (ushort)0 : items.Allocate(list);
        stream[..10].CopyTo(data.AsSpan(0x4f1e));
        ItemStore.Put(data, 0x4dec, handle);
        return cursor;
    }

    // Native CASTLE2 1098:1440..15b8 reads two optional LocalAlloc lists after their presence words.
    // Native C2 save imports read these after the Part One path has already branched away.
    internal static int ApplyEpisodeTwoSaveCollections(byte[] data, ItemStore items, ReadOnlySpan<byte> stream)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        if (stream.Length < 4) throw new InvalidDataException("Truncated Episode Two save collection counts.");
        int cursor = 2;
        byte[]? first = ReadLocalList(stream, ref cursor, BinaryPrimitives.ReadUInt16LittleEndian(stream));
        if (stream.Length - cursor < 2) throw new InvalidDataException("Truncated Episode Two save second collection count.");
        ushort secondPresent = BinaryPrimitives.ReadUInt16LittleEndian(stream[cursor..]);
        cursor += 2;
        byte[]? second = ReadLocalList(stream, ref cursor, secondPresent);
        int allocations = (first is null ? 0 : 1) + (second is null ? 0 : 1);
        EnsureListHandles(items, allocations);
        ushort firstHandle = first is null ? (ushort)0 : items.Allocate(first);
        ushort secondHandle = second is null ? (ushort)0 : items.Allocate(second);
        ItemStore.Put(data, 0x40c, firstHandle);
        ItemStore.Put(data, 0x40e, secondHandle);
        return cursor;
    }

    static void EnsureListHandles(ItemStore items, int count)
    {
        if (count == 0) return;
        if (items.NextHandle == 0) throw new NotSupportedException("Episode Two Part One import handles are exhausted.");
        uint last = (uint)items.NextHandle + (uint)(count - 1) * 2;
        if (last > ushort.MaxValue - 2) throw new NotSupportedException("Episode Two Part One import handles are exhausted.");
        for (int i = 0; i < count; i++)
            if (items.Records.ContainsKey((ushort)(items.NextHandle + i * 2)))
                throw new InvalidDataException("Episode Two Part One import handle is already occupied.");
    }

    static byte[]? ReadLocalList(ReadOnlySpan<byte> stream, ref int cursor, ushort present)
    {
        if (present == 0) return null;
        if (stream.Length - cursor < 14) throw new InvalidDataException("Truncated Episode Two save collection header.");
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(stream[cursor..]);
        int length = Math.Max(14, checked(4 + count * 10));
        if (length > ushort.MaxValue) throw new NotSupportedException("Episode Two Part One list exceeds the recovered LocalAlloc size.");
        if (stream.Length - cursor < length) throw new InvalidDataException("Truncated Episode Two Part One list records.");
        byte[] result = stream.Slice(cursor, length).ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(2), count);
        cursor += length;
        return result;
    }
}
