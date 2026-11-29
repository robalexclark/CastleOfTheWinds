using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

// Development-only JSON adapter for the bounded native heap model.
internal static class NativeLocalHeapExperimentSelfTest
{
    internal static object InitStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "start" or "end" or "callbackSelector" or "segmentSize" or "heapSize")))
            throw new ArgumentException("Expected data, explicit bounds or implicit sizes, and callbackSelector.");
        byte[] data = Convert.FromHexString(input.GetProperty("data").GetString()!);
        ushort selector = input.GetProperty("callbackSelector").GetUInt16();
        ushort ax = input.TryGetProperty("segmentSize", out var segmentSize)
            ? NativeLocalHeap.InitializeImplicit(data, segmentSize.GetUInt16(), input.GetProperty("heapSize").GetUInt16(), selector)
            : NativeLocalHeap.Initialize(data, input.GetProperty("start").GetUInt16(), input.GetProperty("end").GetUInt16(), selector);
        return new { ax, data = Convert.ToHexStringLower(data) };
    }

    internal static object Step(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "size" or "flags")))
            throw new ArgumentException("Expected explicit data, header, size and flags fields.");
        var heap = new NativeLocalHeap(Convert.FromHexString(input.GetProperty("data").GetString()!),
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
        var heap = new NativeLocalHeap(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        string? action = input.GetProperty("action").GetString();
        ushort value = input.GetProperty("value").GetUInt16(), cx = input.GetProperty("cx").GetUInt16();
        var (ax, resultCx) = heap.Handle(action, value, cx);
        return new { ax, cx = resultCx, data = Convert.ToHexStringLower(heap.data) };
    }

    internal static object LifecycleStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "action" or "size" or "flags" or "handle" or "reserve" or "success" or "actualSize" or "callback" or "segmentSize")))
            throw new ArgumentException("Expected explicit heap lifecycle fields.");
        bool hasHost = input.TryGetProperty("segmentSize", out var segmentSize);
        var heap = new NativeLocalHeap(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16(), input.TryGetProperty("callback", out var callback) ? callback.GetString() : null,
            hasHost ? segmentSize.GetUInt16() : null,
            hasHost ? amount => input.GetProperty("success").GetBoolean() ? amount : null : null);
        if (heap.Get(heap.header + 0x22) != 0) throw new NotSupportedException("Reentrant heap entry is not modelled.");
        string? action = input.GetProperty("action").GetString();
        if (action == "compact")
        {
            var compacted = heap.Compact(input.GetProperty("size").GetUInt16(), input.GetProperty("callback").GetString());
            return new { ax = compacted.size, bx = compacted.block, data = Convert.ToHexStringLower(heap.data) };
        }
        if (action == "move-adjacent")
        {
            heap.MoveIntoAdjacentFree(input.GetProperty("size").GetUInt16(), input.GetProperty("callback").GetString());
            return new { data = Convert.ToHexStringLower(heap.data) };
        }
        if (action == "move-free")
        {
            heap.MoveIntoFree(input.GetProperty("size").GetUInt16(), input.GetProperty("handle").GetUInt16(),
                input.GetProperty("callback").GetString());
            return new { data = Convert.ToHexStringLower(heap.data) };
        }
        if (action == "find-move")
            return new { candidate = heap.FindMoveCandidate(input.GetProperty("size").GetUInt16(), input.GetProperty("flags").GetUInt16()),
                data = Convert.ToHexStringLower(heap.data) };
        if (action == "growth-request")
            return new { request = NativeLocalHeap.GrowthRequest(input.GetProperty("size").GetUInt16(),
                input.GetProperty("flags").GetUInt16(), input.GetProperty("handle").GetUInt16(), input.GetProperty("reserve").GetUInt16()) };
        if (action == "grow")
        {
            ushort? requested = null;
            bool grew = heap.Grow(input.GetProperty("size").GetUInt16(), input.GetProperty("flags").GetUInt16(),
                input.GetProperty("handle").GetUInt16(), amount =>
                {
                    requested = amount;
                    return input.GetProperty("success").GetBoolean()
                        ? input.TryGetProperty("actualSize", out var size) ? size.GetUInt16() : amount
                        : null;
                });
            return new { ax = grew ? 1 : 0, request = requested, data = Convert.ToHexStringLower(heap.data) };
        }
        if (action == "extend")
        {
            heap.ExtendAfterHostResize(input.GetProperty("size").GetUInt16());
            return new { ax = 1, data = Convert.ToHexStringLower(heap.data) };
        }
        ushort result = action switch
        {
            "allocate" => heap.AllocateHandle(input.GetProperty("size").GetUInt16(), input.GetProperty("flags").GetUInt16()),
            "free" => heap.FreeHandle(input.GetProperty("handle").GetUInt16()),
            "public-free" => heap.PublicFreeHandle(input.GetProperty("handle").GetUInt16()),
            _ => throw new ArgumentException("Expected allocate, free or public-free action.")
        };
        return new { ax = result, segmentSize = heap.SegmentSize, data = Convert.ToHexStringLower(heap.data) };
    }

    internal static object LockStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "handle" or "action")))
            throw new ArgumentException("Expected explicit data, header, handle and action fields.");
        var heap = new NativeLocalHeap(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16());
        ushort handle = input.GetProperty("handle").GetUInt16();
        string? action = input.GetProperty("action").GetString();
        ushort result = heap.Lock(handle, action);
        return new { ax = result, cx = result, data = Convert.ToHexStringLower(heap.data) };
    }

    internal static object ReallocStep(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object || input.EnumerateObject().Any(p =>
                p.Name is not ("data" or "header" or "handle" or "size" or "flags" or "callback" or "segmentSize" or "success")))
            throw new ArgumentException("Expected explicit data, header, handle, size, flags and callback fields.");
        bool hasHost = input.TryGetProperty("segmentSize", out var segmentSize);
        var heap = new NativeLocalHeap(Convert.FromHexString(input.GetProperty("data").GetString()!),
            input.GetProperty("header").GetUInt16(), input.GetProperty("callback").GetString(),
            hasHost ? segmentSize.GetUInt16() : null,
            hasHost ? amount => input.GetProperty("success").GetBoolean() ? amount : null : null);
        ushort handle = input.GetProperty("handle").GetUInt16();
        ushort size = input.GetProperty("size").GetUInt16();
        ushort flags = input.GetProperty("flags").GetUInt16();
        string? callback = input.GetProperty("callback").GetString();
        object[] notifications = heap.Reallocate(handle, size, flags, callback);
        return new { ax = handle, cx = handle, segmentSize = heap.SegmentSize, data = Convert.ToHexStringLower(heap.data), notifications };
    }
}
