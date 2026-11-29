using System.Buffers.Binary;

namespace CastleOfTheWinds.Runtime;

// Bounded native local-heap operations; callers must retain atomic refusal on unsupported paths.
internal sealed class NativeLocalHeap
{
    internal readonly byte[] data;
    internal readonly ushort header;
    readonly string? compactionCallback;
    // Resize proposals must be side-effect free so an unsupported operation can roll back.
    readonly Func<ushort, ushort?>? resizeProposal;
    internal ushort? SegmentSize { get; private set; }

    // KRNL386 2:28cb derives implicit bounds from GlobalSize and the requested heap size.
    internal static ushort InitializeImplicit(byte[] data, ushort segmentSize, ushort heapSize, ushort callbackSelector)
    {
        if (segmentSize == 0 || heapSize >= segmentSize)
            throw new NotSupportedException("Implicit LocalInit size failure or wrapped bounds are not modelled."); // recovery-guard: e1-name-object
        ushort end = (ushort)(segmentSize - 1);
        return Initialize(data, (ushort)(end - heapSize), end, callbackSelector);
    }

    internal static ushort Initialize(byte[] data, ushort start, ushort end, ushort callbackSelector)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected a complete 64K data segment.");
        int first = (Math.Max((int)start, 10) + 3) & ~3;
        int header = ((first + 10 + 3) & ~3) + 4;
        int free = (Math.Max(header + 0x2a, 10) + 3) & ~3;
        int last = (end - 10) & ~3;
        if (end <= header || last <= free)
            throw new NotSupportedException("Native LocalInit failure and wrapped bounds are not modelled."); // recovery-guard: e1-name-object
        data.AsSpan(header, ((end - header) / 2) * 2).Clear();
        void Put(int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), checked((ushort)value));
        Put(6, header);
        Put(header + 4, 4); Put(header + 6, first); Put(header + 0xa, last);
        Put(header + 0x18, 32); Put(header + 0x1a, 0x8a4f);
        Put(header + 0x1e, 0x8df0); Put(header + 0x20, callbackSelector);
        Put(header + 0x24, 0x200); Put(header + 0x26, last + 10 - first); Put(header + 0x28, 0x484c);
        int metadata = header - 4;
        Put(first, first + 1); Put(first + 2, metadata); Put(first + 4, 10); Put(first + 6, first); Put(first + 8, free);
        Put(metadata, first + 1); Put(metadata + 2, free);
        Put(free, metadata); Put(free + 2, last); Put(free + 4, last - free); Put(free + 6, first); Put(free + 8, last);
        Put(last, free + 1); Put(last + 2, last); Put(last + 4, 10); Put(last + 6, free); Put(last + 8, last);
        return (ushort)(((last + 10 - first) & 0xff00) | 1);
    }

    internal NativeLocalHeap(byte[] data, ushort header, string? compactionCallback = null,
        ushort? segmentSize = null, Func<ushort, ushort?>? resizeProposal = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected a complete 64K data segment.");
        this.data = data;
        this.header = header;
        this.compactionCallback = compactionCallback;
        SegmentSize = segmentSize;
        this.resizeProposal = resizeProposal;
        if (Get(6) != header) throw new ArgumentException("Heap header does not match DS:0006.");
    }

    internal (ushort ax, ushort cx) Handle(string? action, ushort value, ushort cx)
    {
        ushort ax;
        if (action == "acquire")
        {
            ushort handle = Get(header + 0x16);
            if (handle == 0)
            {
                ushort count = Get(header + 0x18);
                if (count == 0) ax = cx = 0;
                else
                {
                    if (Get(header + 0x1a) != 0x8a4f || count > 0x3ffe)
                        throw new NotSupportedException("Native handle-table growth callback or wrapped table size is not modelled."); // recovery-guard: e1-name-object
                    ushort table = Allocate(checked((ushort)((count + 1) * 4)), movable: false, zero: false);
                    ushort previous = Get(header + 0x14);
                    Put(header + 0x14, table);
                    Put(table, count);
                    handle = checked((ushort)(table + 2));
                    for (int index = 0; index < count; index++)
                    {
                        int entry = handle + index * 4;
                        Put(entry, index + 1 == count ? 0 : entry + 4);
                        Put(entry + 2, 0xffff);
                    }
                    Put(handle + count * 4, previous);
                    Put(handle + 2, 0);
                    ushort following = Get(handle);
                    Put(handle, value);
                    Put(header + 0x16, following);
                    ax = cx = handle;
                }
            }
            else
            {
                ValidateHandle(handle);
                if (Get(handle + 2) != 0xffff) throw new InvalidDataException("Free-list head is not a free handle.");
                ushort next = Get(handle);
                if (next != 0)
                {
                    ValidateHandle(next);
                    if (next == handle || Get(next + 2) != 0xffff)
                        throw new InvalidDataException("Invalid next free handle.");
                }
                Put(handle + 2, 0); Put(handle, value); Put(header + 0x16, next);
                ax = cx = handle;
            }
        }
        else if (action == "release")
        {
            ax = 0;
            if (value != 0)
            {
                ValidateHandle(value);
                ushort old = Get(value + 2);
                if (old == 0xffff) ax = 0xffff;
                else
                {
                    ushort previous = Get(header + 0x16);
                    if (previous != 0)
                    {
                        ValidateHandle(previous);
                        if (previous == value || Get(previous + 2) != 0xffff)
                            throw new InvalidDataException("Invalid current free-list head.");
                    }
                    Put(value + 2, 0xffff); Put(header + 0x16, value); Put(value, previous);
                }
            }
        }
        else throw new ArgumentException("Expected acquire or release action.");
        return (ax, cx);

        static void ValidateHandle(ushort handle)
        {
            if ((handle & 3) != 2 || handle > 65530)
                throw new InvalidDataException("Expected an aligned movable-handle entry.");
        }
    }

    T Atomic<T>(Func<T> operation)
    {
        byte[] before = data.ToArray();
        ushort? sizeBefore = SegmentSize;
        try { return operation(); }
        catch { before.CopyTo(data, 0); SegmentSize = sizeBefore; throw; }
    }

    internal ushort AllocateHandle(ushort size, ushort flags) => Atomic(() => AllocateHandleCore(size, flags));

    ushort AllocateHandleCore(ushort size, ushort flags)
    {
        if (Get(header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled."); // recovery-guard: e1-name-object
        if ((flags & 0xff) is not (0 or 2 or 0x40 or 0x42))
            throw new NotSupportedException("These allocation flags are not modelled."); // recovery-guard: e1-name-object
        bool movable = (flags & 2) != 0;
        if (size == 0)
        {
            if (!movable) throw new NotSupportedException("Zero-size fixed allocation failure is not modelled."); // recovery-guard: e1-name-object
            ushort empty = Handle("acquire", 2, 0).ax;
            if (empty == 0) throw new NotSupportedException("Native allocation failure is not modelled."); // recovery-guard: e1-name-object
            Put(empty, 0);
            data[empty + 2] |= 0x40;
            return empty;
        }
        ushort handle = movable ? Handle("acquire", flags, 0).ax : (ushort)0;
        if (movable && handle == 0) throw new NotSupportedException("Native allocation failure is not modelled."); // recovery-guard: e1-name-object
        ushort pointer = Allocate(size, movable, (flags & 0x40) != 0);
        if (movable)
        {
            Put(handle, pointer);
            Put(pointer - 2, handle);
            Put(pointer - 6, Get(pointer - 6) | 2);
            data[handle + 2] = (byte)((flags >> 8) & 0x0f);
        }
        return movable ? handle : pointer;
    }

    internal ushort FreeHandle(ushort handle) => Atomic(() => FreeHandleCore(handle));

    ushort FreeHandleCore(ushort handle)
    {
        if (Get(header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled."); // recovery-guard: e1-name-object
        if (handle == 0) return 0;
        if ((handle & 3) == 2)
        {
            ushort status = Get(handle + 2);
            if (status == 0xffff) return ushort.MaxValue;
            if ((status & 0x40) != 0) return Handle("release", handle, 0).ax;
            ushort pointer = Get(handle);
            if (pointer < 6 || Get(pointer - 2) != handle || (Get(pointer - 6) & 3) != 3)
                throw new InvalidDataException("Movable allocation and handle do not agree.");
            Free((ushort)(pointer - 6));
            return Handle("release", handle, 0).ax;
        }
        if ((handle & 3) != 0 || handle < 4 || (Get(handle - 4) & 3) != 1)
            throw new InvalidDataException("Invalid fixed allocation.");
        Free((ushort)(handle - 4));
        return 0;
    }

    internal ushort PublicFreeHandle(ushort handle)
    {
        ushort Word(int offset) => Get(offset & 0xffff);
        int block = handle;
        if ((handle & 2) != 0)
        {
            int pointer = Word(handle);
            if (pointer == 0)
            {
                if ((data[(handle + 2) & 0xffff] & 0x40) != 0) return FreeHandle(handle);
                return 0;
            }
            if ((Word(pointer - 6) & 2) == 0) return 0;
            block = (pointer - 2) & 0xffff;
        }
        block = (block - 4) & 0xffff;
        ushort previous = Word(block);
        if ((previous & 1) == 0 || Word((previous & 0xfffc) + 2) != block) return 0;
        int next = Word(block + 2);
        if ((Word(next) & 0xfffc) != block) return 0;
        return FreeHandle(handle);
    }

    internal void SplitAllocatedTail(int block, int desired, int next)
    {
        // Native 8c05 retains the whole block if the unused tail is 16 bytes or less.
        if (desired + 16 >= next) return;
        Put(block + 2, desired);
        Put(desired, block);
        Put(next, Get(next) & 3);
        if (Get(next) != 0) Put(header + 4, Get(header + 4) + 1);
        else
        {
            Remove(next);
            next = Get(next + 2);
            Put(next, Get(next) & 3);
        }
        Put(next, Get(next) | desired);
        Put(desired + 2, next);
        Insert(desired, 0);
    }

    internal ushort Get(int offset)
    {
        if ((uint)offset > 65534) throw new InvalidDataException("Heap word is outside the data segment.");
        return BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
    }

    internal void Put(int offset, int value)
    {
        if ((uint)offset > 65534) throw new InvalidDataException("Heap word is outside the data segment.");
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), unchecked((ushort)value));
    }

    internal void Remove(int block)
    {
        int previous = Get(block + 6), next = Get(block + 8);
        if (Get(previous + 8) != block || Get(next + 6) != block)
            throw new InvalidDataException("Inconsistent free-list links.");
        Put(previous + 8, next); Put(next + 6, previous);
    }

    internal void Insert(int block, int previous)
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

    internal ushort Allocate(ushort size, bool movable, bool zero)
    {
        int overhead = movable ? 6 : 4;
        int needed = Math.Min(0xfffc, (Math.Max(10, Math.Min(0xfffc, size + overhead)) + 3) & ~3);
        int block = Get(header + (movable ? 10 : 6));
        var visited = new HashSet<int> { block };
        while (true)
        {
            int candidate = Get(block + (movable ? 6 : 8));
            if (!visited.Add(candidate))
            {
                if (compactionCallback is null)
                    throw new NotSupportedException("Native heap compaction callback is not declared."); // recovery-guard: e1-name-object
                var compacted = Compact((ushort)needed, compactionCallback);
                if (compacted.size < needed)
                {
                    if (Get(header + 0x20) == 0 || compactionCallback != "native-default-code1" || Get(header + 0x1e) != 0x8df0)
                        throw new NotSupportedException("Native allocation failure after an unavailable or unrecovered growth callback is not modelled."); // recovery-guard: e1-name-object
                    if (SegmentSize is null || resizeProposal is null)
                        throw new NotSupportedException("Native heap resize host is not declared."); // recovery-guard: e1-name-object
                    ushort? actualSize = null;
                    bool grew = Grow(SegmentSize.Value, compacted.size, (ushort)needed, amount =>
                    {
                        actualSize = resizeProposal(amount);
                        return actualSize;
                    });
                    if (!grew) throw new NotSupportedException("Native allocation failure continuation is not modelled."); // recovery-guard: e1-name-object
                    SegmentSize = actualSize;
                    block = Get(header + (movable ? 10 : 6));
                    visited.Clear(); visited.Add(block);
                    continue;
                }
                block = compacted.block;
                break;
            }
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

    internal void Join(int right, int left)
    {
        Put(header + 4, Get(header + 4) - 1);
        int next = Get(right + 2);
        Put(next, (Get(next) & 3) | left); Put(left + 2, next);
        if ((Get(right) & 1) == 0) Remove(right);
        if ((Get(left) & 1) == 0) Put(left + 4, next - left);
    }

    internal void Free(ushort block)
    {
        Insert(block, 0); Put(block, Get(block) & ~3);
        int next = Get(block + 2);
        if ((Get(next) & 1) == 0) Join(next, block);
        int previous = Get(block);
        if ((Get(previous) & 1) == 0) Join(block, previous);
    }

    // KRNL386 1:8e74 after the host has successfully expanded the data segment.
    internal void ExtendAfterHostResize(ushort segmentSize) => Atomic(() =>
    {
        int previous = Get(header + 10), last = (segmentSize - 10) & ~3;
        if (segmentSize < 10 || last <= previous + 10)
            throw new ArgumentOutOfRangeException(nameof(segmentSize));
        Put(last + 2, last); Put(last, previous | 1); Put(previous + 2, last);
        int freeBefore = Get(previous + 6);
        Put(last + 6, freeBefore); Put(last + 8, last); Put(last + 4, 10);
        Put(freeBefore + 8, last); Put(header + 10, last); Put(header + 4, Get(header + 4) + 1);
        Free((ushort)previous);
        return 0;
    });

    // KRNL386 1:8e18 calculates the host resize request before GlobalReAlloc.
    internal static ushort? GrowthRequest(ushort currentSize, ushort largestFree, ushort needed, ushort reserve)
    {
        int amount = (ushort)(currentSize - largestFree);
        amount += needed;
        if (amount > ushort.MaxValue) return null;
        amount += 0x18;
        if (amount > ushort.MaxValue) return null;
        amount += reserve + largestFree;
        return (ushort)Math.Min(amount, 0xfff0);
    }

    internal bool Grow(ushort currentSize, ushort largestFree, ushort needed, Func<ushort, ushort?> resize)
    {
        ushort? request = GrowthRequest(currentSize, largestFree, needed, Get(header + 0x24));
        if (request is null) return false;
        ushort? actualSize = resize(request.Value);
        if (actualSize is null) return false;
        ExtendAfterHostResize(actualSize.Value);
        return true;
    }

    // KRNL386 1:8ef0 selects the largest unlocked movable block that fits a free block.
    internal ushort FindMoveCandidate(ushort freeBlock, ushort blocksToInspect)
    {
        if (blocksToInspect == 0 || (Get(freeBlock) & 1) != 0)
            throw new InvalidDataException("Expected a free block and a nonzero scan length.");
        int capacity = Get(freeBlock + 2) - freeBlock;
        if (capacity <= 0) throw new InvalidDataException("Invalid free-block extent.");
        int block = freeBlock, best = 0, bestSize = 0;
        for (int index = 0; index < blocksToInspect; index++)
        {
            int previousAndFlags = Get(block);
            if ((previousAndFlags & 3) == 3)
            {
                int handle = Get(block + 4);
                int size = Get(block + 2) - block;
                if (handle > 65532 || size <= 0) throw new InvalidDataException("Invalid movable block.");
                if (data[handle + 3] == 0 && size <= capacity && size > bestSize)
                {
                    best = block;
                    bestSize = size;
                }
            }
            block = previousAndFlags & 0xfffc;
        }
        return (ushort)best;
    }

    // KRNL386 1:8fc9 slides an unlocked movable block across its adjacent free block.
    internal void MoveIntoAdjacentFree(ushort freeBlock, string? callback) => Atomic(() =>
    {
        int source = Get(freeBlock) & 0xfffc;
        if ((Get(freeBlock) & 1) != 0 || (Get(source) & 3) != 3 || Get(source + 2) != freeBlock)
            throw new InvalidDataException("Expected adjacent movable and free blocks.");
        int handle = Get(source + 4), end = Get(freeBlock + 2), size = freeBlock - source;
        if (handle > 65532 || data[handle + 3] != 0 || end <= freeBlock || size <= 0)
            throw new InvalidDataException("Invalid or locked movable block.");
        if (Get(header + 0x20) == 0 ? callback != "none" :
            callback != "native-default-code1" || Get(header + 0x1e) != 0x8df0)
            throw new NotSupportedException("Compaction move notification callback is not modelled."); // recovery-guard: e1-name-object
        Remove(freeBlock);
        int destination = end - size;
        Array.Copy(data, source, data, destination, size);
        Put(destination, source | 3); Put(destination + 2, end);
        Put(end, (Get(end) & 3) | destination); Put(source + 2, destination);
        Put(source, Get(source) & 0xfffc); Insert(source, 0);
        Put(handle, destination + 6);
        int previous = Get(source);
        if ((Get(previous) & 1) == 0) Join(source, previous);
        return 0;
    });

    // KRNL386 1:9040 moves a selected non-adjacent block into a free block.
    internal void MoveIntoFree(ushort freeBlock, ushort source, string? callback) => Atomic(() =>
    {
        int next = Get(source + 2), end = Get(freeBlock + 2), size = next - source;
        int handle = Get(source + 4);
        if ((Get(freeBlock) & 1) != 0 || (Get(source) & 3) != 3 || next >= freeBlock ||
            size <= 0 || end <= freeBlock || size > end - freeBlock || handle > 65532 || data[handle + 3] != 0)
            throw new InvalidDataException("Expected a fitting, unlocked, non-adjacent movable block.");
        if (Get(header + 0x20) == 0 ? callback != "none" :
            callback != "native-default-code1" || Get(header + 0x1e) != 0x8df0)
            throw new NotSupportedException("Compaction move notification callback is not modelled."); // recovery-guard: e1-name-object
        int preceding = Get(freeBlock);
        Remove(freeBlock);
        int destination = end - size - 16 >= freeBlock ? end - size : freeBlock;
        Array.Copy(data, source, data, destination, size);
        if (destination != freeBlock)
        {
            preceding = freeBlock;
            Put(freeBlock + 2, destination);
        }
        Put(destination, preceding | 3); Put(destination + 2, end);
        Put(end, (Get(end) & 3) | destination);
        if (destination != freeBlock)
        {
            Insert(freeBlock, 0);
            Put(header + 4, Get(header + 4) + 1);
        }
        Put(handle, destination + 6);
        Put(source, Get(source) & ~2);
        Free(source);
        return 0;
    });

    internal (ushort size, ushort block) Compact(ushort needed, string? callback) => Atomic(() =>
    {
        int FindDiscard(int priority)
        {
            var tables = new HashSet<int>();
            for (int table = Get(header + 0x14); table != 0;)
            {
                if (!tables.Add(table)) throw new InvalidDataException("Cyclic local handle tables.");
                int end = table + 2 + Get(table) * 4;
                if (end > 65534) throw new InvalidDataException("Invalid local handle table.");
                for (int entry = table + 2; entry < end; entry += 4)
                {
                    int state = Get(entry + 2);
                    if (state != 0xffff && (state & 0x40) == 0 && (state & 0x0f) == priority && (state & 0xff00) == 0)
                        return entry;
                }
                table = Get(end);
            }
            return 0;
        }
        bool locked = Get(header + 2) != 0;
        int priority = 16;
        while (true)
        {
            Put(header + 0x0e, (priority << 8) | (locked ? 0 : 1));
            int block = Get(header + 10), remaining = Get(header + 4), largest = 0;
            while (remaining > 0)
            {
                int previous = Get(block);
                if ((previous & 1) != 0)
                {
                    block = previous & 0xfffc;
                    remaining--;
                    continue;
                }
                if (!locked)
                {
                    int source = previous;
                    if ((Get(source) & 3) == 3 && data[Get(source + 4) + 3] == 0)
                    {
                        int before = Get(source) & 0xfffc;
                        bool joins = (Get(before) & 1) == 0;
                        int destination = Get(block + 2) - (block - source);
                        MoveIntoAdjacentFree((ushort)block, callback);
                        block = joins ? destination : source;
                        remaining--;
                        continue;
                    }
                    ushort candidate = FindMoveCandidate((ushort)block, checked((ushort)remaining));
                    if (candidate != 0)
                    {
                        int oldCount = Get(header + 4);
                        int end = Get(block + 2), size = Get(candidate + 2) - candidate;
                        int destination = end - size - 16 >= block ? end - size : block;
                        MoveIntoFree((ushort)block, candidate, callback);
                        remaining += Get(header + 4) - oldCount;
                        block = Get(destination) & 0xfffc;
                        remaining--;
                        continue;
                    }
                }
                if (largest == 0 || Get(block + 2) - block > Get(largest + 2) - largest) largest = block;
                block = previous & 0xfffc;
                remaining--;
            }
            int result = largest == 0 ? 0 : Get(largest + 2) - largest;
            if (locked || result >= needed)
            {
                Put(header + 0x0e, (priority << 8) | (locked ? 0xff : 0));
                return ((ushort)result, (ushort)largest);
            }
            bool discarded = false;
            while (!discarded && --priority > 0)
            {
                int handle;
                while ((handle = FindDiscard(priority)) != 0)
                {
                    if (Get(header + 0x20) == 0 ? callback != "none" :
                        callback != "native-default-code1" || Get(header + 0x1e) != 0x8df0)
                        throw new NotSupportedException("Compaction discard notification callback is not modelled."); // recovery-guard: e1-name-object
                    int pointer = Get(handle);
                    if (pointer < 6 || Get(pointer - 2) != handle || (Get(pointer - 6) & 3) != 3)
                        throw new InvalidDataException("Discardable handle does not reference a movable block.");
                    Free((ushort)(pointer - 6));
                    Put(handle, 0);
                    data[handle + 2] |= 0x40;
                    discarded = true;
                }
            }
            if (!discarded)
            {
                Put(header + 0x0e, 0x00ff);
                return ((ushort)result, (ushort)largest);
            }
        }
    });

    internal object[] Reallocate(ushort handle, ushort size, ushort flags, string? callback)
        => Atomic(() => ReallocateCore(handle, size, flags, callback));

    object[] ReallocateCore(ushort handle, ushort size, ushort flags, string? callback)
    {
        if ((handle & 3) != 2 || handle > 65530) throw new InvalidDataException("Expected an aligned movable handle.");
        if (Get(header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled."); // recovery-guard: e1-name-object
        int status = Get(handle + 2);
        if (status == 0xffff) return Array.Empty<object>();
        if ((status & 0x40) != 0)
        {
            if ((flags & 0xef) is not (0 or 2 or 0x40 or 0x42 or 0x80 or 0x82 or 0xc0 or 0xc2))
                throw new NotSupportedException("Native 1:8be5 discarded-handle allocation flags are not modelled."); // recovery-guard: e1-name-object
            Put(header + 0x22, 1);
            if ((flags & 0x10) != 0) Put(header + 2, Get(header + 2) + 1);
            ushort restored = Allocate(size, movable: true, zero: (flags & 0x40) != 0);
            data[handle + 2] ^= 0x40;
            Put(handle, restored); Put(restored - 6, Get(restored - 6) | 2); Put(restored - 2, handle);
            if ((flags & 0x10) != 0) Put(header + 2, Get(header + 2) - 1);
            Put(header + 0x22, 0);
            return Array.Empty<object>();
        }
        if ((flags & 0x80) != 0)
        {
            int pointer = Get(handle);
            if (pointer < 6 || Get(pointer - 2) != handle || (Get(pointer - 6) & 3) != 3)
                throw new InvalidDataException("Movable allocation and handle do not agree.");
            data[handle + 2] = (byte)((status & 0xe0) | ((flags >> 8) & 0x1f));
            return Array.Empty<object>();
        }
        if (flags is not (2 or 0x42)) throw new NotSupportedException("Only movable 0x02/0x42 reallocation flags are modelled."); // recovery-guard: e1-name-object
        ushort source = Get(handle);
        if (source < 6) throw new InvalidDataException("Movable handle has no valid block pointer.");
        int block = source - 6;
        if ((Get(block) & 3) != 3 || Get(source - 2) != handle)
            throw new InvalidDataException("Movable block and handle back-pointer do not agree.");
        int next = Get(block + 2);
        if (next <= source) throw new InvalidDataException("Invalid allocated-block extent.");
        if (size == 0)
        {
            ushort selector = Get(header + 0x20), offset = Get(header + 0x1e);
            if ((status & 0xff00) != 0)
                throw new NotSupportedException("Native 1:8b9f zero-size locked reallocation failure is not modelled."); // recovery-guard: e1-name-object
            if (selector == 0 ? callback != "none" : callback != "native-default-code1" || offset != 0x8df0)
                throw new NotSupportedException("Native 1:8b9f zero-size discard callback failure is not modelled."); // recovery-guard: e1-name-object
            Put(header + 0x22, 1);
            Free((ushort)block);
            Put(handle, 0); data[handle + 2] |= 0x40;
            Put(header + 0x22, 0);
            return selector == 0 ? [] : [new { offset, selector, pointer = 0, handle, code = 2 }];
        }
        int desired = source + Math.Max(10, (int)size);
        if (desired > 0xfffc) throw new NotSupportedException("Wrapped desired block end is not modelled."); // recovery-guard: e1-name-object
        desired = (desired + 3) & ~3;
        ushort callbackOffset = Get(header + 0x1e), callbackSelector = Get(header + 0x20);
        if (callbackSelector == 0 ? callback != "none" :
            callback != "return-zero-no-mutation" && !(callback == "native-default-code1" && callbackOffset == 0x8df0))
            throw new NotSupportedException("Declare the matching no-mutation heap notification host."); // recovery-guard: e1-name-object

        Put(header + 0x22, 1);
        if (desired <= next || ((Get(next) & 1) == 0 && desired <= Get(next + 2)))
        {
            if (desired > next)
            {
                Join(next, block);
                int following = Get(block + 2);
                if ((flags & 0x40) != 0) data.AsSpan(next, following - next).Clear();
                next = following;
            }
            SplitAllocatedTail(block, desired, next);
            Put(header + 0x22, 0);
            return Array.Empty<object>();
        }
        int count = next - source;
        ushort destination = Allocate(size, movable: true, zero: (flags & 0x40) != 0);
        object[] notifications = callbackSelector == 0 ? [] :
            [new { offset = callbackOffset, selector = callbackSelector, pointer = destination, handle, code = 1 }];
        if ((Get(handle + 2) & 0x40) != 0)
            throw new NotSupportedException("Native 1:8c9e reallocation after its source is discarded is not modelled."); // recovery-guard: e1-name-object
        source = Get(handle);
        block = source - 6;
        if (source < 6 || (Get(block) & 3) != 3 || Get(source - 2) != handle)
            throw new InvalidDataException("Compacted movable block and handle no longer agree.");
        if ((count & 1) != 0) throw new InvalidDataException("Movable payload extent is not word aligned.");
        Array.Copy(data, source, data, destination, count);
        Free(checked((ushort)block));
        Put(handle, destination);
        Put(destination - 6, Get(destination - 6) | 2);
        Put(destination - 2, handle);
        Put(header + 0x22, 0);
        return notifications;
    }

    internal ushort Lock(ushort handle, string? action)
    {
        bool movable = (handle & 2) != 0;
        if (movable && handle > 65532) throw new InvalidDataException("Movable handle extends outside the data segment.");
        ushort result;
        if (action == "lock")
        {
            result = handle;
            if (movable)
            {
                if ((data[handle + 2] & 0x40) == 0 && data[handle + 3] != 0xff)
                    data[handle + 3]++;
                result = Get(handle);
            }
        }
        else if (action == "unlock")
        {
            result = 0;
            if (movable && (data[handle + 2] & 0x40) == 0 && data[handle + 3] is > 0 and < 0xff)
                result = unchecked((ushort)(short)(sbyte)(--data[handle + 3]));
        }
        else throw new ArgumentException("Expected lock or unlock action.");
        return result;
    }
}
