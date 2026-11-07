namespace CastleOfTheWinds.Runtime;

internal static class EntityEffectCleanup
{
    const int QueuePointer = 0x4154, LocalEffect = 0x4de0, HeaderBytes = 4, EntryBytes = 10;

    internal static void RequireSupported(byte[] data, ItemStore items, ushort actor)
    {
        if (data.Length < LocalEffect + EntryBytes) throw new ArgumentException("Expected the original effect state region.", nameof(data));
        ushort handle = ItemStore.Word(data, QueuePointer);
        if (handle == 0) return;
        if (!items.Records.ContainsKey(handle)) throw new NotSupportedException("The active effect queue is outside the recovered item store."); // recovery-guard: e1-entity-cleanup
        byte[] queue = items.Record(handle); int count = ItemStore.Word(queue, 0), capacity = ItemStore.Word(queue, 2);
        if (count > capacity || queue.Length < HeaderBytes + capacity * EntryBytes)
            throw new InvalidDataException("Truncated active effect queue.");
        for (int index = 0; index < count; index++)
        {
            int offset = HeaderBytes + index * EntryBytes;
            if (ItemStore.Word(queue, offset + 2) == 0x90 && ItemStore.Word(queue, offset + 4) == actor)
                throw new NotSupportedException("Native kill cleanup stalls on a queued type 0x90 effect for this creature."); // recovery-guard: e1-entity-cleanup
        }
        if (ItemStore.Word(data, LocalEffect) != 0 && ItemStore.Word(data, LocalEffect + 4) == actor && count == 0)
            throw new InvalidDataException("The active effect has no queued successor record.");
    }

    internal static void RemoveForActor(byte[] data, ItemStore items, ushort actor)
    {
        RequireSupported(data, items, actor);
        ushort handle = ItemStore.Word(data, QueuePointer);
        if (handle != 0)
        {
            byte[] queue = items.Record(handle); int count = ItemStore.Word(queue, 0);
            for (int index = 0; index < count;)
            {
                int offset = HeaderBytes + index * EntryBytes;
                if (ItemStore.Word(queue, offset + 4) != actor || ItemStore.Word(queue, offset + 2) == 0x90) { index++; continue; }
                ushort remaining = ItemStore.Word(queue, offset);
                if (--count == 0)
                {
                    items.Free(handle); ItemStore.Put(data, QueuePointer, 0); handle = 0; break;
                }
                // Native leaves its end pointer unchanged for the last entry and repeatedly removes it.
                if (index == count)
                {
                    items.Free(handle); ItemStore.Put(data, QueuePointer, 0); handle = 0; break;
                }
                if (index < count)
                {
                    ItemStore.Put(queue, offset + EntryBytes, unchecked((ushort)(ItemStore.Word(queue, offset + EntryBytes) + remaining)));
                    queue.AsSpan(offset + EntryBytes, (count - index) * EntryBytes).CopyTo(queue.AsSpan(offset));
                }
                ItemStore.Put(queue, 0, (ushort)count);
            }
        }

        if (ItemStore.Word(data, LocalEffect) == 0 || ItemStore.Word(data, LocalEffect + 4) != actor) return;
        if (handle == 0) { ItemStore.Put(data, LocalEffect, 0); return; }
        byte[] pending = items.Record(handle); int pendingCount = ItemStore.Word(pending, 0);
        int first = HeaderBytes;
        ItemStore.Put(data, LocalEffect, unchecked((ushort)(ItemStore.Word(data, LocalEffect) + ItemStore.Word(pending, first))));
        for (int word = 1; word < 5; word++) ItemStore.Put(data, LocalEffect + word * 2, ItemStore.Word(pending, first + word * 2));
        if (--pendingCount == 0)
        {
            items.Free(handle); ItemStore.Put(data, QueuePointer, 0); return;
        }
        pending.AsSpan(first + EntryBytes, pendingCount * EntryBytes).CopyTo(pending.AsSpan(first));
        ItemStore.Put(pending, 0, (ushort)pendingCount);
    }
}
