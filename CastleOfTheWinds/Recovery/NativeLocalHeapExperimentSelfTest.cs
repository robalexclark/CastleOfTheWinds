using System.Buffers.Binary;
using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

// Development-only bounded model of KRNL386 1:370c/373b, 8b59 and 9291/9355; not a gameplay allocator.
internal sealed class NativeLocalHeapExperimentSelfTest
{
    readonly byte[] data;
    readonly ushort header;

    // KRNL386 2:28b7 with explicit bounds and a declared selector-validation host.
    internal static object InitStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "start" or "end" or "callbackSelector")))
            throw new ArgumentException("Expected data, start, end and callbackSelector.");
        byte[] data = Convert.FromHexString(input.GetProperty("data").GetString()!);
        ushort ax = Initialize(data, input.GetProperty("start").GetUInt16(), input.GetProperty("end").GetUInt16(),
            input.GetProperty("callbackSelector").GetUInt16());
        return new { ax, data = Convert.ToHexStringLower(data) };
    }

    internal static ushort Initialize(byte[] data, ushort start, ushort end, ushort callbackSelector)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected a complete 64K data segment.");
        int first = (Math.Max((int)start, 10) + 3) & ~3;
        int header = ((first + 10 + 3) & ~3) + 4;
        int free = (Math.Max(header + 0x2a, 10) + 3) & ~3;
        int last = (end - 10) & ~3;
        if (end <= header || last <= free)
            throw new NotSupportedException("Native LocalInit failure and wrapped bounds are not modelled.");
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

    internal NativeLocalHeapExperimentSelfTest(byte[] data, ushort header)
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

    internal static object HandleStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "action" or "value" or "cx")))
            throw new ArgumentException("Expected explicit data, header, action, value and cx fields.");
        var heap = new NativeLocalHeapExperimentSelfTest(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        string? action = input.GetProperty("action").GetString();
        ushort value = input.GetProperty("value").GetUInt16(), cx = input.GetProperty("cx").GetUInt16();
        var (ax, resultCx) = heap.Handle(action, value, cx);
        return new { ax, cx = resultCx, data = Convert.ToHexStringLower(heap.data) };
    }

    (ushort ax, ushort cx) Handle(string? action, ushort value, ushort cx)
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
                        throw new NotSupportedException("Native handle-table growth callback or wrapped table size is not modelled.");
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

    internal static object LifecycleStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "action" or "size" or "flags" or "handle")))
            throw new ArgumentException("Expected explicit heap lifecycle fields.");
        var heap = new NativeLocalHeapExperimentSelfTest(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        if (heap.Get(heap.header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled.");
        string? action = input.GetProperty("action").GetString();
        ushort result = action switch
        {
            "allocate" => heap.AllocateHandle(input.GetProperty("size").GetUInt16(), input.GetProperty("flags").GetUInt16()),
            "free" => heap.FreeHandle(input.GetProperty("handle").GetUInt16()),
            "public-free" => heap.PublicFreeHandle(input.GetProperty("handle").GetUInt16()),
            _ => throw new ArgumentException("Expected allocate, free or public-free action.")
        };
        return new { ax = result, data = Convert.ToHexStringLower(heap.data) };
    }

    internal ushort AllocateHandle(ushort size, ushort flags)
    {
        if (Get(header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled.");
        if (size == 0 || flags is not (0 or 2 or 0x40 or 0x42))
            throw new NotSupportedException("Zero-size allocation or these flags are not modelled.");
        bool movable = (flags & 2) != 0;
        ushort handle = movable ? Handle("acquire", flags, 0).ax : (ushort)0;
        if (movable && handle == 0) throw new NotSupportedException("Native allocation failure is not modelled.");
        ushort pointer = Allocate(size, movable, (flags & 0x40) != 0);
        if (movable)
        {
            Put(handle, pointer);
            Put(pointer - 2, handle);
            Put(pointer - 6, Get(pointer - 6) | 2);
        }
        return movable ? handle : pointer;
    }

    internal ushort FreeHandle(ushort handle)
    {
        if (Get(header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled.");
        if (handle == 0) return 0;
        if ((handle & 3) == 2)
        {
            ushort status = Get(handle + 2);
            if (status == 0xffff) return ushort.MaxValue;
            if ((status & 0x40) != 0) throw new NotSupportedException("Discarded handles are not modelled.");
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

    // Native 1:07d7 validates a handle before public LocalFree reaches 1:8cd5.
    internal ushort PublicFreeHandle(ushort handle)
    {
        ushort Word(int offset) => Get(offset & 0xffff);
        int block = handle;
        if ((handle & 2) != 0)
        {
            int pointer = Word(handle);
            if (pointer == 0)
            {
                if ((data[(handle + 2) & 0xffff] & 0x40) != 0)
                    throw new NotSupportedException("Discarded handle release is not modelled.");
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

    internal static object LockStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "handle" or "action")))
            throw new ArgumentException("Expected explicit data, header, handle and action fields.");
        var heap = new NativeLocalHeapExperimentSelfTest(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        ushort handle = input.GetProperty("handle").GetUInt16();
        string? action = input.GetProperty("action").GetString();
        bool movable = (handle & 2) != 0;
        if (movable && handle > 65532) throw new InvalidDataException("Movable handle extends outside the data segment.");
        ushort result;
        if (action == "lock")
        {
            result = handle;
            if (movable)
            {
                if ((heap.data[handle + 2] & 0x40) == 0 && heap.data[handle + 3] != 0xff)
                    heap.data[handle + 3]++;
                result = heap.Get(handle);
            }
        }
        else if (action == "unlock")
        {
            result = 0;
            if (movable && (heap.data[handle + 2] & 0x40) == 0 && heap.data[handle + 3] is > 0 and < 0xff)
                result = unchecked((ushort)(short)(sbyte)(--heap.data[handle + 3]));
        }
        else throw new ArgumentException("Expected lock or unlock action.");
        return new { ax = result, cx = result, data = Convert.ToHexStringLower(heap.data) };
    }

    internal static object ReallocStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "handle" or "size" or "flags" or "callback")))
            throw new ArgumentException("Expected explicit data, header, handle, size, flags and callback fields.");
        var heap = new NativeLocalHeapExperimentSelfTest(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        ushort handle = input.GetProperty("handle").GetUInt16();
        ushort size = input.GetProperty("size").GetUInt16();
        ushort flags = input.GetProperty("flags").GetUInt16();
        string? callback = input.GetProperty("callback").GetString();
        if (flags is not (2 or 0x42)) throw new NotSupportedException("Only movable 0x02/0x42 reallocation flags are modelled.");
        if (size == 0) throw new NotSupportedException("Zero-size reallocation is not modelled.");
        if ((handle & 3) != 2 || handle > 65530) throw new InvalidDataException("Expected an aligned movable handle.");
        if (heap.Get(heap.header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled.");
        if (heap.Get(handle + 2) != 0) throw new NotSupportedException("Locked, discarded or flagged handles are not modelled.");
        ushort source = heap.Get(handle);
        if (source < 6) throw new InvalidDataException("Movable handle has no valid block pointer.");
        int block = source - 6;
        if ((heap.Get(block) & 3) != 3 || heap.Get(source - 2) != handle)
            throw new InvalidDataException("Movable block and handle back-pointer do not agree.");
        int next = heap.Get(block + 2);
        if (next <= source) throw new InvalidDataException("Invalid allocated-block extent.");
        int desired = source + Math.Max(10, (int)size);
        if (desired > 0xfffc) throw new NotSupportedException("Wrapped desired block end is not modelled.");
        desired = (desired + 3) & ~3;
        ushort callbackOffset = heap.Get(heap.header + 0x1e), callbackSelector = heap.Get(heap.header + 0x20);
        if (callbackSelector == 0 ? callback != "none" :
            callback != "return-zero-no-mutation" && !(callback == "native-default-code1" && callbackOffset == 0x8df0))
            throw new NotSupportedException("Declare the matching no-mutation heap notification host.");

        heap.Put(heap.header + 0x22, 1);
        if (desired <= next || ((heap.Get(next) & 1) == 0 && desired <= heap.Get(next + 2)))
        {
            if (desired > next)
            {
                heap.Join(next, block);
                int following = heap.Get(block + 2);
                if ((flags & 0x40) != 0) heap.data.AsSpan(next, following - next).Clear();
                next = following;
            }
            heap.SplitAllocatedTail(block, desired, next);
            heap.Put(heap.header + 0x22, 0);
            return new { ax = handle, cx = handle, data = Convert.ToHexStringLower(heap.data), notifications = Array.Empty<object>() };
        }
        ushort destination = heap.Allocate(size, movable: true, zero: (flags & 0x40) != 0);
        object[] notifications = callbackSelector == 0 ? [] :
            [new { offset = callbackOffset, selector = callbackSelector, pointer = destination, handle, code = 1 }];
        int count = next - source;
        if ((count & 1) != 0) throw new InvalidDataException("Movable payload extent is not word aligned.");
        Array.Copy(heap.data, source, heap.data, destination, count);
        heap.Free(checked((ushort)block));
        heap.Put(handle, destination);
        heap.Put(destination - 6, heap.Get(destination - 6) | 2);
        heap.Put(destination - 2, handle);
        heap.Put(heap.header + 0x22, 0);
        return new { ax = handle, cx = handle, data = Convert.ToHexStringLower(heap.data), notifications };
    }

    void SplitAllocatedTail(int block, int desired, int next)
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
