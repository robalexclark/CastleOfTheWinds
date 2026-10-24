using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;
using System.Text;

namespace CastleOfTheWinds.Runtime;

internal static class PlayerExpiryQueue
{
    // Native1080:0000/02e4/0332. Other effect callbacks must be recovered before admitting them here.
    internal static void RequireSupported(byte[] data, ItemStore items) => _ = Read(data, items, 0x4e1e, 0x4ce6);
    static (TimedEffect Current, List<TimedEffect> Pending) Read(byte[] data, ItemStore items) => Read(data, items, 0x4e1e, 0x4ce6);
    static (TimedEffect Current, List<TimedEffect> Pending) Read(byte[] data, ItemStore items, int currentOffset, int pendingOffset)
    {
        var current = Effect(data, currentOffset); List<TimedEffect> pending = [];
        ushort handle = ItemStore.Word(data, pendingOffset);
        if (handle != 0)
        {
            byte[] raw = items.Record(handle);
            if (raw.Length < 4) throw new InvalidDataException("Truncated expiry queue header.");
            ushort count = ItemStore.Word(raw, 0), capacity = ItemStore.Word(raw, 2);
            if (count > capacity || raw.Length != 4 + capacity * 10) throw new InvalidDataException("Truncated expiry queue.");
            for (int i = 0; i < count; i++) pending.Add(Effect(raw, 4 + i * 10));
        }
        if ((current.Remaining != 0 && !Supported(current)) || pending.Any(effect => !Supported(effect)))
            throw new NotSupportedException("This expiry callback needs additional effect integration.");
        return (current, pending);
    }
    static bool Shield(TimedEffect effect) => effect.Type == 3 && effect.Parameter == 0xfffa && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool DetectMonsters(TimedEffect effect) => effect.Type == 93 && effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Levitation(TimedEffect effect) => effect.Type == 62 && effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Resistance(TimedEffect effect) => (effect.Type is >= 35 and <= 39 ? effect.Parameter is 0xffff or 0xfffe or 1 : effect.Type == 61 && effect.Parameter == 0xffff) && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Invisibility(TimedEffect effect) => effect.Type == 71 && effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool TrueSight(TimedEffect effect) => effect.Type == 73 && effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Type102(TimedEffect effect) => effect.Type == 102 && effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Speed(TimedEffect effect) => effect.Type == 60 && effect.Parameter == 0xffce && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Fastness(TimedEffect effect) => effect.Type == 64 && effect.Parameter == 0xffce && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool RuneOfReturn(TimedEffect effect) => effect.Type == 127 && effect.Parameter == 0 && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Supported(TimedEffect effect) => Shield(effect) || DetectMonsters(effect) || Levitation(effect) || Resistance(effect) || Invisibility(effect) || TrueSight(effect) || Type102(effect) || Speed(effect) || Fastness(effect) || RuneOfReturn(effect);
    static TimedEffect Effect(byte[] raw, int offset) => new(ItemStore.Word(raw, offset), ItemStore.Word(raw, offset + 2),
        ItemStore.Word(raw, offset + 4), ItemStore.Word(raw, offset + 6), ItemStore.Word(raw, offset + 8));
    static void Put(byte[] raw, int offset, TimedEffect effect)
    {
        ushort[] values = [effect.Remaining, effect.Type, effect.Parameter, effect.Arg0, effect.Arg1];
        for (int i = 0; i < values.Length; i++) ItemStore.Put(raw, offset + i * 2, values[i]);
    }
    internal static int CountShields(byte[] data, ItemStore items)
    {
        return CountShields(data, items, 0x4e1e, 0x4ce6);
    }
    internal static int CountEpisodeTwoShields(byte[] data, ItemStore items) => CountShields(data, items, 0x4f1e, 0x4dec);
    static int CountShields(byte[] data, ItemStore items, int currentOffset, int pendingOffset)
    {
        var (current, pending) = Read(data, items, currentOffset, pendingOffset);
        return pending.Count(Shield) + (current.Remaining != 0 && Shield(current) ? 1 : 0);
    }
    internal static void Insert(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 3, 0xfffa, 0, 0));
    internal static void InsertDetectMonsters(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 93, 0xffff, 0, 0));
    internal static void InsertEpisodeTwoDetectMonsters(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 93, 0xffff, 0, 0), 0x4f1e, 0x4dec);
    internal static void InsertEpisodeTwoLevitation(byte[] data, ItemStore items, ushort duration)
    {
        Insert(data, items, new TimedEffect(duration, 62, 0xffff, 0, 0), 0x4f1e, 0x4dec);
        ItemStore.Put(data, 0x4a34, checked((ushort)(ItemStore.Word(data, 0x4a34) + 1)));
    }
    internal static void InsertEpisodeTwoShield(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 3, 0xfffa, 0, 0), 0x4f1e, 0x4dec);
    internal static void InsertEpisodeTwoRuneOfReturn(byte[] data, ItemStore items, ushort duration) =>
        Insert(data, items, new TimedEffect(duration, 127, 0, 0, 0), 0x4f1e, 0x4dec);
    internal static void InsertEpisodeTwoResistance(byte[] data, ItemStore items, ushort duration, ushort type)
    {
        if (type is < 35 or > 39) throw new ArgumentOutOfRangeException(nameof(type));
        Insert(data, items, new TimedEffect(duration, type, 0xffff, 0, 0), 0x4f1e, 0x4dec);
    }
    internal static void InsertLevitation(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 62, 0xffff, 0, 0));
    internal static void InsertResistance(byte[] data, ItemStore items, ushort duration, ushort type, short delta = 1)
    {
        if (type is not (>= 35 and <= 39) and not 61) throw new ArgumentOutOfRangeException(nameof(type));
        if (type == 61 ? delta != 1 : delta is not (-1 or 1 or 2)) throw new ArgumentOutOfRangeException(nameof(delta));
        Insert(data, items, new TimedEffect(duration, type, unchecked((ushort)-delta), 0, 0));
    }
    internal static void InsertInvisibility(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 71, 0xffff, 0, 0));
    internal static void InsertTrueSight(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 73, 0xffff, 0, 0));
    internal static void InsertType102(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 102, 0xffff, 0, 0));
    internal static void InsertSpeed(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 60, 0xffce, 0, 0));
    internal static void InsertFastness(byte[] data, ItemStore items) => Insert(data, items, new TimedEffect(30, 64, 0xffce, 0, 0));
    internal static void InsertRuneOfReturn(byte[] data, ItemStore items, ushort duration)
    {
        if (duration == 0) throw new ArgumentOutOfRangeException(nameof(duration));
        Insert(data, items, new TimedEffect(duration, 127, 0, 0, 0));
    }
    static void Insert(byte[] data, ItemStore items, TimedEffect effect) => Insert(data, items, effect, 0x4e1e, 0x4ce6);
    static void Insert(byte[] data, ItemStore items, TimedEffect effect, int currentOffset, int pendingOffset)
    {
        var (current, pending) = Read(data, items, currentOffset, pendingOffset);
        ExpiringEffectRules.Insert(ref current, pending, effect);
        ushort handle = ItemStore.Word(data, pendingOffset);
        if (pending.Count != 0)
        {
            if (handle == 0)
            {
                byte[] initial = new byte[14]; ItemStore.Put(initial, 2, 1); handle = items.Allocate(initial); ItemStore.Put(data, pendingOffset, handle);
            }
            byte[] raw = items.Record(handle); ushort capacity = ItemStore.Word(raw, 2);
            if (pending.Count > capacity)
            {
                capacity = checked((ushort)(capacity + 4)); items.Resize(handle, 4 + capacity * 10); raw = items.Record(handle); ItemStore.Put(raw, 2, capacity);
            }
            ItemStore.Put(raw, 0, checked((ushort)pending.Count));
            for (int i = 0; i < pending.Count; i++) Put(raw, 4 + i * 10, pending[i]);
        }
        Put(data, currentOffset, current);
    }
    internal static string[] Advance(byte[] data, ItemStore items, NeImage image, ushort elapsed, Action? expireRuneOfReturn = null)
    {
        var (current, pending) = Read(data, items); int previousCount = pending.Count;
        string? shieldText = null; ushort[]? resistanceMessages = null; List<string> messages = [];
        ExpiringEffectRules.Advance(ref current, pending, elapsed, effect =>
        {
            if (Shield(effect))
            {
                if (shieldText is null)
                {
                    string template = OriginalTextRecovery.Read(image, 0x69);
                    if (template != "You feel %i!") throw new InvalidDataException("Unsupported original Shield expiry template.");
                    shieldText = template.Replace("%i", OriginalTextRecovery.Read(image, 0x370), StringComparison.Ordinal);
                }
                ItemStore.Put(data, 0x4d0e, unchecked((ushort)(ItemStore.Word(data, 0x4d0e) - 6))); messages.Add(shieldText);
            }
            else if (RuneOfReturn(effect))
            {
                if (expireRuneOfReturn is null) throw new NotSupportedException("Rune of Return expiry requires a level-transition handler.");
                expireRuneOfReturn();
            }
            else if (Type102(effect)) { } // Native1080:070a has no 0x66 case.
            else if (Speed(effect))
            {
                short delta = unchecked((short)effect.Parameter);
                ItemStore.Put(data, 0x4d14, unchecked((ushort)(ItemStore.Word(data, 0x4d14) + delta)));
                messages.Add(OriginalTextRecovery.Read(image, delta < 0 ? (ushort)0x2b9 : (ushort)0x2ba));
            }
            else if (Fastness(effect))
            {
                short delta = unchecked((short)effect.Parameter);
                ItemStore.Put(data, 0x4d16, unchecked((ushort)(ItemStore.Word(data, 0x4d16) + delta)));
                messages.Add(OriginalTextRecovery.Read(image, delta < 0 ? (ushort)0x2ba : (ushort)0x2b9));
            }
            else
            {
                resistanceMessages ??= CombatDataRecovery.ReadResistanceMessages(image);
                ushort index = DetectMonsters(effect) ? (ushort)21 : Levitation(effect) ? (ushort)11 : Invisibility(effect) ? (ushort)18 : TrueSight(effect) ? (ushort)20 : effect.Type == 61 ? (ushort)16 : (ushort)(effect.Type - 35);
                int offset = DetectMonsters(effect) ? 0x4942 : Levitation(effect) ? 0x492e : TrueSight(effect) ? 0x4940 : 0x4918 + index * 2;
                var result = ResistanceEffectRules.Change(index, unchecked((short)ItemStore.Word(data, offset)), unchecked((short)effect.Parameter), 1, resistanceMessages);
                ItemStore.Put(data, offset, unchecked((ushort)result.Value));
                if (result.Notice.Kind == 1) messages.Add(FormatNotice(image, result.Notice));
                else if (result.Notice.Kind == 2) messages.Add(OriginalTextRecovery.Read(image, result.Notice.Message));
            }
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

    internal static string FormatNotice(NeImage image, ResistanceNotice notice)
    {
        if (notice.Kind != 1) throw new InvalidDataException("Unsupported original resistance notice.");
        string template = OriginalTextRecovery.Read(image, 0x6a); var text = new StringBuilder(); int offset = 0;
        foreach (ushort id in new[] { notice.Change, notice.State, notice.Subject })
        {
            int marker = template.IndexOf("%i", offset, StringComparison.Ordinal);
            if (marker < 0) throw new InvalidDataException("Unsupported original resistance notice template.");
            text.Append(template.AsSpan(offset, marker - offset)); text.Append(OriginalTextRecovery.Read(image, id)); offset = marker + 2;
        }
        if (template.IndexOf("%i", offset, StringComparison.Ordinal) >= 0) throw new InvalidDataException("Unsupported original resistance notice template.");
        text.Append(template.AsSpan(offset)); return text.ToString();
    }
}
