using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct TimedEffect(ushort Remaining, ushort Type, ushort Parameter, ushort Arg0, ushort Arg1);

public static class TimedEffectRules
{
    // Episode I 1080:03e0 record bytes: a count and capacity word followed by five-word entries. The tests compare
    // these bytes against the native heap records, so the layout lives beside the algorithm it belongs to.
    public const int HeaderBytes = 4, EntryBytes = 10;
    // Episode I 1080:03e0: a fresh list carries one entry of capacity with an empty count.
    public static byte[] Create()
    {
        byte[] record = new byte[HeaderBytes + EntryBytes];
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 1);
        return record;
    }
    // Episode I 1080:03e0: equal durations are inserted before existing entries, and a full list grows by four.
    public static byte[] Insert(ReadOnlySpan<byte> record, TimedEffect effect)
    {
        var effects = Read(record);
        int capacity = BinaryPrimitives.ReadUInt16LittleEndian(record[2..]);
        if (effects.Count == capacity) capacity += 4;
        Insert(effects, effect);
        return Write(effects, capacity);
    }

    public static List<TimedEffect> Read(ReadOnlySpan<byte> record)
    {
        int count = BinaryPrimitives.ReadUInt16LittleEndian(record);
        int capacity = BinaryPrimitives.ReadUInt16LittleEndian(record[2..]);
        if (count > capacity || record.Length < HeaderBytes + count * EntryBytes)
            throw new InvalidDataException("Truncated timed effect record.");
        var effects = new List<TimedEffect>(count);
        for (int index = 0; index < count; index++)
        {
            int at = HeaderBytes + index * EntryBytes;
            effects.Add(new(BinaryPrimitives.ReadUInt16LittleEndian(record[at..]),
                BinaryPrimitives.ReadUInt16LittleEndian(record[(at + 2)..]),
                BinaryPrimitives.ReadUInt16LittleEndian(record[(at + 4)..]),
                BinaryPrimitives.ReadUInt16LittleEndian(record[(at + 6)..]),
                BinaryPrimitives.ReadUInt16LittleEndian(record[(at + 8)..])));
        }
        return effects;
    }

    public static byte[] Write(IReadOnlyList<TimedEffect> effects, int capacity)
    {
        ArgumentNullException.ThrowIfNull(effects);
        if (capacity < effects.Count) throw new ArgumentOutOfRangeException(nameof(capacity));
        byte[] record = new byte[HeaderBytes + capacity * EntryBytes];
        BinaryPrimitives.WriteUInt16LittleEndian(record, checked((ushort)effects.Count));
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), checked((ushort)capacity));
        for (int index = 0; index < effects.Count; index++)
        {
            int at = HeaderBytes + index * EntryBytes; var effect = effects[index];
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(at), effect.Remaining);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(at + 2), effect.Type);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(at + 4), effect.Parameter);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(at + 6), effect.Arg0);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(at + 8), effect.Arg1);
        }
        return record;
    }

    // Episode I 1080:03e0: equal durations are inserted before existing entries.
    public static void Insert(List<TimedEffect> effects, TimedEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effects);
        int index = 0;
        while (index < effects.Count && effects[index].Remaining < effect.Remaining) index++;
        effects.Insert(index, effect);
    }

    // Episode I 1080:0618.
    // shortcut: callbacks must not change this list; revisit when implementing queue-changing effects.
    // Returns true when expiration releases the final logical record/list.
    public static bool Advance(List<TimedEffect> effects, short steps, Action<TimedEffect> apply)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(apply);
        for (int step = 0; step < steps; step++)
        {
            int index = 0;
            while (index < effects.Count)
            {
                apply(effects[index]);
                var effect = effects[index] with { Remaining = unchecked((ushort)(effects[index].Remaining - 1)) };
                if (effect.Remaining == 0)
                {
                    effects.RemoveAt(index);
                    if (effects.Count == 0) return true;
                }
                else { effects[index] = effect; index++; }
            }
        }
        return false;
    }
}
