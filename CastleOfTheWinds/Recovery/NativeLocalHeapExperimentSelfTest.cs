using System.Buffers.Binary;
using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

// Development-only bounded model of KRNL386 1:9291/9355; not a gameplay allocator.
internal sealed class NativeLocalHeapExperimentSelfTest
{
    readonly byte[] data;
    readonly ushort header;

    NativeLocalHeapExperimentSelfTest(byte[] data, ushort header)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected a complete 64K data segment.");
        this.data = data;
        this.header = header;
        if (Get(6) != header) throw new ArgumentException("Heap header does not match DS:0006.");
    }

    internal static object Step(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "size" or "flags")))
            throw new ArgumentException("Expected explicit data, header, size and flags fields.");
        var heap = new NativeLocalHeapExperimentSelfTest(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        ushort size = input.GetProperty("size").GetUInt16();
        ushort flags = input.GetProperty("flags").GetUInt16();
        if (flags is not (0 or 2 or 0x40 or 0x42)) throw new ArgumentOutOfRangeException(nameof(input), "Unsupported allocation flags.");
        bool movable = (flags & 2) != 0;
        ushort pointer = heap.Allocate(size, movable, (flags & 0x40) != 0);
        string allocated = Convert.ToHexStringLower(heap.data);
        heap.Free(checked((ushort)(pointer - (movable ? 6 : 4))));
        return new { pointer, allocated, freed = Convert.ToHexStringLower(heap.data) };
    }

    ushort Get(int offset)
    {
        if ((uint)offset > 65534) throw new InvalidDataException("Heap word is outside the data segment.");
        return BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
    }
    void Put(int offset, int value)
    {
        if ((uint)offset > 65534) throw new InvalidDataException("Heap word is outside the data segment.");
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), unchecked((ushort)value));
    }
    void Remove(int block)
    {
        int previous = Get(block + 6), next = Get(block + 8);
        if (Get(previous + 8) != block || Get(next + 6) != block)
            throw new InvalidDataException("Inconsistent free-list links.");
        Put(previous + 8, next); Put(next + 6, previous);
    }
    void Insert(int block, int previous)
    {
        if (previous == 0)
        {
            previous = Get(header + 6);
            var visited = new HashSet<int>();
            while (block >= Get(previous + 8))
            {
                if (!visited.Add(previous)) throw new InvalidDataException("Invalid free-list ordering.");
                previous = Get(previous + 8);
            }
        }
        int next = Get(previous + 8);
        if (Get(next + 6) != previous) throw new InvalidDataException("Inconsistent free-list links.");
        Put(block + 8, next); Put(previous + 8, block); Put(block + 6, previous); Put(next + 6, block);
        Put(block + 4, Get(block + 2) - block);
    }
    ushort Allocate(ushort size, bool movable, bool zero)
    {
        int overhead = movable ? 6 : 4;
        int needed = Math.Min(0xfffc, (Math.Max(10, Math.Min(0xfffc, size + overhead)) + 3) & ~3);
        int block = Get(header + (movable ? 10 : 6));
        var visited = new HashSet<int> { block };
        while (true)
        {
            int candidate = Get(block + (movable ? 6 : 8));
            if (!visited.Add(candidate))
                throw new NotSupportedException("Native heap compaction or growth is not modelled.");
            block = candidate;
            if ((Get(block) & 1) != 0) continue;
            int next = Get(block + 2), extent = Get(block + 4);
            if (next <= block || extent != next - block)
                throw new InvalidDataException("Invalid free-block extent.");
            if (extent >= needed) break;
        }
        int following = Get(block + 2), remainder = following - block - needed;
        // Native fixed and movable scans treat an exact 16-byte remainder differently.
        if (movable ? remainder >= 16 : remainder > 16)
        {
            int split = movable ? following - needed : block + needed;
            Put(block + 2, split); Put(split, block); Put(split + 2, following);
            Put(following, (Get(following) & 3) | split);
            Put(header + 4, Get(header + 4) + 1);
            Insert(split, block); Put(block + 4, split - block);
            if (movable) block = split;
        }
        Remove(block); Put(block, Get(block) | 1);
        ushort pointer = checked((ushort)(block + overhead));
        if (zero) data.AsSpan(pointer, Get(block + 2) - pointer).Clear();
        return pointer;
    }
    void Join(int right, int left)
    {
        Put(header + 4, Get(header + 4) - 1);
        int next = Get(right + 2);
        Put(next, (Get(next) & 3) | left); Put(left + 2, next);
        if ((Get(right) & 1) == 0) Remove(right);
        if ((Get(left) & 1) == 0) Put(left + 4, next - left);
    }
    void Free(ushort block)
    {
        Insert(block, 0); Put(block, Get(block) & ~3);
        int next = Get(block + 2);
        if ((Get(next) & 1) == 0) Join(next, block);
        int previous = Get(block);
        if ((Get(previous) & 1) == 0) Join(block, previous);
    }
}
