using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class ShieldExpiryQueue
{
    // Native1080:0000/02e4/0332. Other effect callbacks must be recovered before admitting them here.
    internal static void RequireSupported(byte[] data, ItemStore items) => _ = Read(data, items);
    static (TimedEffect Current, List<TimedEffect> Pending) Read(byte[] data, ItemStore items)
    {
        var current = Effect(data, 0x4e1e); List<TimedEffect> pending = [];
        ushort handle = ItemStore.Word(data, 0x4ce6);
        if (handle != 0)
        {
            byte[] raw = items.Record(handle);
            if (raw.Length < 4) throw new InvalidDataException("Truncated expiry queue header.");
            ushort count = ItemStore.Word(raw, 0), capacity = ItemStore.Word(raw, 2);
            if (count > capacity || raw.Length != 4 + capacity * 10) throw new InvalidDataException("Truncated expiry queue.");
            for (int i = 0; i < count; i++) pending.Add(Effect(raw, 4 + i * 10));
        }
        if ((current.Remaining != 0 && !Shield(current)) || pending.Any(effect => !Shield(effect)))
            throw new NotSupportedException("This expiry callback needs additional effect integration.");
        return (current, pending);
    }
    static bool Shield(TimedEffect effect) => effect.Type == 3 && effect.Parameter == 0xfffa && effect.Arg0 == 0 && effect.Arg1 == 0;
    static TimedEffect Effect(byte[] raw, int offset) => new(ItemStore.Word(raw, offset), ItemStore.Word(raw, offset + 2),
        ItemStore.Word(raw, offset + 4), ItemStore.Word(raw, offset + 6), ItemStore.Word(raw, offset + 8));
    static void Put(byte[] raw, int offset, TimedEffect effect)
    {
        ushort[] values = [effect.Remaining, effect.Type, effect.Parameter, effect.Arg0, effect.Arg1];
        for (int i = 0; i < values.Length; i++) ItemStore.Put(raw, offset + i * 2, values[i]);
    }
    internal static int Count(byte[] data, ItemStore items)
    {
        var (current, pending) = Read(data, items);
        return pending.Count + (current.Remaining != 0 ? 1 : 0);
    }
    internal static void Insert(byte[] data, ItemStore items, ushort duration)
    {
        var (current, pending) = Read(data, items);
        ExpiringEffectRules.Insert(ref current, pending, new(duration, 3, 0xfffa, 0, 0));
        ushort handle = ItemStore.Word(data, 0x4ce6);
        if (pending.Count != 0)
        {
            if (handle == 0)
            {
                byte[] initial = new byte[14]; ItemStore.Put(initial, 2, 1); handle = items.Allocate(initial); ItemStore.Put(data, 0x4ce6, handle);
            }
            byte[] raw = items.Record(handle); ushort capacity = ItemStore.Word(raw, 2);
            if (pending.Count > capacity)
            {
                capacity = checked((ushort)(capacity + 4)); items.Resize(handle, 4 + capacity * 10); raw = items.Record(handle); ItemStore.Put(raw, 2, capacity);
            }
            ItemStore.Put(raw, 0, checked((ushort)pending.Count));
            for (int i = 0; i < pending.Count; i++) Put(raw, 4 + i * 10, pending[i]);
        }
        Put(data, 0x4e1e, current);
    }
    internal static string[] Advance(byte[] data, ItemStore items, NeImage image, ushort elapsed)
    {
        var (current, pending) = Read(data, items); int previousCount = pending.Count;
        string template = OriginalTextRecovery.Read(image, 0x69);
        if (template != "You feel %i!") throw new InvalidDataException("Unsupported original Shield expiry template.");
        string text = template.Replace("%i", OriginalTextRecovery.Read(image, 0x370), StringComparison.Ordinal); List<string> messages = [];
        ExpiringEffectRules.Advance(ref current, pending, elapsed, effect =>
        {
            ItemStore.Put(data, 0x4d0e, unchecked((ushort)(ItemStore.Word(data, 0x4d0e) - 6))); messages.Add(text);
        });
        ushort handle = ItemStore.Word(data, 0x4ce6);
        if (handle != 0 && previousCount != pending.Count)
        {
            if (pending.Count == 0) { items.Free(handle); ItemStore.Put(data, 0x4ce6, 0); }
            else
            {
                byte[] raw = items.Record(handle);
                // Preserve native memmove's stale spare-capacity bytes as well as its live records.
                for (int count = previousCount; count > pending.Count; count--) Array.Copy(raw, 14, raw, 4, (count - 1) * 10);
                ItemStore.Put(raw, 0, checked((ushort)pending.Count));
                for (int i = 0; i < pending.Count; i++) Put(raw, 4 + i * 10, pending[i]);
            }
        }
        Put(data, 0x4e1e, current); return messages.ToArray();
    }
}
