using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;
using System.Buffers.Binary;

namespace CastleOfTheWinds.Runtime;

// Native1080:03e0/0618 records reached from1090:224c. DS:0504 holds the slow list that1058:0bb0 ticks once per game
// minute and DS:0506 the fast list it ticks once per five seconds; both share the five-word entry layout.
internal static class TimedDamageQueue
{
    internal const ushort SlowPointer = 0x504, FastPointer = 0x506;
    internal const ushort Damage32 = 32;

    internal static bool IsEmpty(byte[] data, ushort pointer) => ItemStore.Word(data, pointer) == 0;

    internal static bool ContainsType(ReadOnlySpan<byte> data, ItemStore items, ushort pointer, ushort type)
    {
        ushort handle = BinaryPrimitives.ReadUInt16LittleEndian(data[pointer..]);
        if (handle == 0) return false;
        if (!items.Records.ContainsKey(handle)) throw new NotSupportedException("This timed effect list is outside the recovered item store."); // recovery-guard: e1-timed-effect-record-validation
        byte[] record = items.Record(handle); int count = ItemStore.Word(record, 0), capacity = ItemStore.Word(record, 2);
        if (count > capacity || record.Length < TimedEffectRules.HeaderBytes + capacity * TimedEffectRules.EntryBytes)
            throw new InvalidDataException("Truncated timed effect record.");
        for (int index = 0; index < count; index++)
            if (ItemStore.Word(record, TimedEffectRules.HeaderBytes + index * TimedEffectRules.EntryBytes + 2) == type) return true;
        return false;
    }

    // Native1080:070a case0x78 repeatedly removes type32 entries from both timed-effect lists.
    internal static bool RemoveType(byte[] data, ItemStore items, ushort pointer, ushort type)
    {
        ushort handle = ItemStore.Word(data, pointer);
        if (handle == 0) return false;
        byte[] record = items.Record(handle);
        int count = ItemStore.Word(record, 0), capacity = ItemStore.Word(record, 2);
        if (count > capacity || record.Length < TimedEffectRules.HeaderBytes + capacity * TimedEffectRules.EntryBytes)
            throw new InvalidDataException("Truncated timed effect record.");
        bool removed = false;
        for (int index = 0; index < count;)
        {
            int offset = TimedEffectRules.HeaderBytes + index * TimedEffectRules.EntryBytes;
            if (ItemStore.Word(record, offset + 2) != type) { index++; continue; }
            record.AsSpan(offset + TimedEffectRules.EntryBytes, (count - index - 1) * TimedEffectRules.EntryBytes).CopyTo(record.AsSpan(offset));
            ItemStore.Put(record, 0, (ushort)--count); removed = true;
            if (count == 0)
            {
                items.Free(handle); ItemStore.Put(data, pointer, 0);
                return true;
            }
        }
        return removed;
    }

    // The type32 body is the only recovered1080:070a callback; anything else must be recovered before admission.
    internal static void RequireSupported(byte[] data, ItemStore items)
        => RequireSupported(data, items, SlowPointer, FastPointer);

    internal static void RequireSupportedEpisodeTwo(byte[] data, ItemStore items, ushort firstPointer, ushort secondPointer)
        => RequireSupported(data, items, firstPointer, secondPointer, episodeTwo: true);

    internal static void RequireSupported(byte[] data, ItemStore items, ushort firstPointer, ushort secondPointer)
        => RequireSupported(data, items, firstPointer, secondPointer, episodeTwo: false);

    static void RequireSupported(byte[] data, ItemStore items, ushort firstPointer, ushort secondPointer, bool episodeTwo)
    {
        foreach (ushort pointer in new[] { firstPointer, secondPointer })
        {
            ushort handle = ItemStore.Word(data, pointer);
            if (handle == 0) continue;
            if (!items.Records.ContainsKey(handle))
            {
                if (episodeTwo) throw new NotSupportedException("This timed effect list is outside the recovered item store."); // recovery-guard: e2-timed-effects
                throw new NotSupportedException("This timed effect list is outside the recovered item store."); // recovery-guard: e1-timed-effect-record-validation
            }
            byte[] record = items.Record(handle); int count = ItemStore.Word(record, 0), capacity = ItemStore.Word(record, 2);
            if (count > capacity || record.Length < TimedEffectRules.HeaderBytes + capacity * TimedEffectRules.EntryBytes)
                throw new InvalidDataException("Truncated timed effect record.");
            foreach (var effect in TimedEffectRules.Read(record))
                if (effect.Type is not (Damage32 or 0x90))
                {
                    if (episodeTwo) throw new NotSupportedException("This timed effect needs additional effect integration."); // recovery-guard: e2-timed-effects
                    throw new NotSupportedException("This timed effect needs additional effect integration."); // recovery-guard: e1-timed-effect-record-validation
                }
        }
    }

    // Native1080:03e0: the list is created on first insertion and the same logical record keeps its handle.
    internal static void Insert(byte[] data, ItemStore items, ushort pointer, TimedEffect effect)
        => Insert(data, items, pointer, effect, episodeTwo: false);

    internal static void InsertEpisodeTwo(byte[] data, ItemStore items, ushort pointer, TimedEffect effect)
        => Insert(data, items, pointer, effect, episodeTwo: true);

    static void Insert(byte[] data, ItemStore items, ushort pointer, TimedEffect effect, bool episodeTwo)
    {
        if (effect.Type is not (Damage32 or 0x90))
        {
            if (episodeTwo) throw new NotSupportedException("This timed effect needs additional effect integration."); // recovery-guard: e2-timed-effects
            throw new NotSupportedException("This timed effect needs additional effect integration."); // recovery-guard: e1-timed-effect-record-validation
        }
        ushort handle = ItemStore.Word(data, pointer);
        if (handle == 0)
        {
            ItemStore.Put(data, pointer, items.Allocate(TimedEffectRules.Insert(TimedEffectRules.Create(), effect)));
            return;
        }
        byte[] updated = TimedEffectRules.Insert(items.Record(handle), effect);
        items.Resize(handle, updated.Length);
        updated.CopyTo(items.Record(handle), 0);
    }

    // Native1080:0618: each step invokes the callback once per record, then decrements it; the list is released and
    // its pointer cleared once the last record expires. The native step count is a signed word, so a carry beyond
    // the positive range performs no ticks at all.
    internal static bool Advance(byte[] data, ItemStore items, ushort pointer, ushort steps, Action<TimedEffect> apply)
    {
        ArgumentNullException.ThrowIfNull(apply);
        ushort handle = ItemStore.Word(data, pointer);
        if (handle == 0) return false;
        byte[] record = items.Record(handle);
        var effects = TimedEffectRules.Read(record);
        ushort capacity = ItemStore.Word(record, 2);
        if (TimedEffectRules.Advance(effects, unchecked((short)steps), apply))
        {
            items.Free(handle);
            ItemStore.Put(data, pointer, 0);
            return true;
        }
        byte[] written = TimedEffectRules.Write(effects, capacity);
        items.Resize(handle, written.Length);
        written.CopyTo(items.Record(handle), 0);
        return false;
    }
}
