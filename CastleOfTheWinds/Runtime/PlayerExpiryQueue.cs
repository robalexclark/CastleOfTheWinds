using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;
using System.Text;

namespace CastleOfTheWinds.Runtime;

internal static class PlayerExpiryQueue
{
    // Native1080:0000/02e4/0332. Other effect callbacks must be recovered before admitting them here.
    internal static void RequireSupported(byte[] data, ItemStore items, bool canSelectItems = false, bool canPauseExperience = false)
    {
        var (current, pending) = Read(data, items, 0x4e1e, 0x4ce6);
        RequireExperienceOwner(data, current, pending, canPauseExperience);
        if (!canSelectItems && (current.Remaining != 0 && WorldEffectQueue.IsItemSelector(current) || pending.Any(WorldEffectQueue.IsItemSelector)))
            throw new NotSupportedException("Native1080:0332/070a item selection requires its owning player-expiry continuation."); // recovery-guard: e1-effect-105
    }
    static void RequireExperienceOwner(byte[] data, TimedEffect current, List<TimedEffect> pending, bool canPauseExperience)
    {
        int awards = pending.Count(effect => effect.Type == 103) + (current.Remaining != 0 && current.Type == 103 ? 1 : 0);
        if (!canPauseExperience && awards != 0 && !ExperienceRules.CanAwardNextLevelsWithoutSpellChoice(data, awards))
            throw new NotSupportedException("Native1080:0b69 experience requires its owning player-expiry continuation."); // recovery-guard: e1-effect-103
    }
    internal static (TimedEffect Current, List<TimedEffect> Pending) ReadEpisodeTwo(byte[] data, ItemStore items) =>
        Read(data, items, 0x4f1e, 0x4dec, episodeTwo: true);
    internal static void RequireSupportedEpisodeTwo(byte[] data, ItemStore items) => _ = ReadEpisodeTwo(data, items);
    static (TimedEffect Current, List<TimedEffect> Pending) Read(byte[] data, ItemStore items) => Read(data, items, 0x4e1e, 0x4ce6);
    static (TimedEffect Current, List<TimedEffect> Pending) Read(byte[] data, ItemStore items, int currentOffset, int pendingOffset, bool episodeTwo = false)
    {
        var current = Effect(data, currentOffset); List<TimedEffect> pending = [];
        ushort handle = ItemStore.Word(data, pendingOffset);
        if (handle != 0)
        {
            byte[] raw = items.Record(handle);
            if (raw.Length < 4) throw new InvalidDataException("Truncated expiry queue header.");
            ushort count = ItemStore.Word(raw, 0), capacity = ItemStore.Word(raw, 2);
            // E1 load0ba6 reserves14 bytes even when its restored capacity is0; keep C2's existing contract.
            bool paddedEmpty = !episodeTwo && capacity == 0 && raw.Length == 14;
            if (count > capacity || raw.Length != 4 + capacity * 10 && !paddedEmpty) throw new InvalidDataException("Truncated expiry queue.");
            for (int i = 0; i < count; i++) pending.Add(Effect(raw, 4 + i * 10));
        }
        if ((current.Remaining != 0 && !Supported(current, episodeTwo)) || pending.Any(effect => !Supported(effect, episodeTwo)))
            throw new NotSupportedException("This expiry callback needs additional effect integration."); // recovery-guard: e1-player-expiry, e2-player-expiry
        return (current, pending);
    }
    static bool Shield(TimedEffect effect) => effect.Type == 3 && effect.Parameter == 0xfffa && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool DetectObjects(TimedEffect effect) => effect.Type == 92;
    static bool DetectTraps(TimedEffect effect) => effect.Type == 95;
    static bool DetectMonsters(TimedEffect effect, bool episodeTwo = false) => effect.Type == 93 && (!episodeTwo || effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool Levitation(TimedEffect effect, bool episodeTwo = false) => effect.Type == 62 && (!episodeTwo || effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool Resistance(TimedEffect effect, bool episodeTwo) => episodeTwo
        ? (effect.Type is >= 35 and <= 45 && effect.Parameter is 0xffff or 0xfffe or 1 || effect.Type == 61 && effect.Parameter == 0xffff) && effect.Arg0 == 0 && effect.Arg1 == 0
        : effect.Type is >= 35 and <= 39 or >= 61 and <= 63 or >= 70 and <= 73;
    static bool Invisibility(TimedEffect effect, bool episodeTwo = false) => effect.Type == 71 && (!episodeTwo || effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool TrueSight(TimedEffect effect, bool episodeTwo = false) => effect.Type == 73 && (!episodeTwo || effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool Confusion(TimedEffect effect) => effect is { Type: 31, Parameter: 0xffff, Arg0: 0, Arg1: 0 };
    static bool Type102(TimedEffect effect) => effect.Type == 102 && effect.Parameter == 0xffff && effect.Arg0 == 0 && effect.Arg1 == 0;
    static bool Speed(TimedEffect effect, bool episodeTwo = false) => effect.Type == 60 && (!episodeTwo || effect.Parameter == 0xffce && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool Fastness(TimedEffect effect, bool episodeTwo = false) => effect.Type == 64 && (!episodeTwo || effect.Parameter == 0xffce && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool RuneOfReturn(TimedEffect effect, bool episodeTwo = false) => effect.Type == 127 &&
        (!episodeTwo || effect.Parameter == 0 && effect.Arg0 == 0 && effect.Arg1 == 0);
    static bool Supported(TimedEffect effect, bool episodeTwo = false) => Shield(effect) || DetectObjects(effect) || DetectTraps(effect) || DetectMonsters(effect, episodeTwo) || Levitation(effect, episodeTwo) || Resistance(effect, episodeTwo) || Invisibility(effect, episodeTwo) || TrueSight(effect, episodeTwo) || episodeTwo && Confusion(effect) || Type102(effect) || Speed(effect, episodeTwo) || Fastness(effect, episodeTwo) || RuneOfReturn(effect, episodeTwo) || !episodeTwo && (WorldEffectQueue.IsItemSelector(effect) || WorldEffectQueue.IsTeleport(effect) || effect.Type == 105 && WorldEffectQueue.IsTargetSpell(effect.Parameter) || WorldEffectQueue.IsCreateTraps(effect) || WorldEffectQueue.IsRecovery(effect) || SupportsScalar(effect.Type) || effect.Type is 32 or 57 or 58 or 103 or 106 or 143 || WorldEffectQueue.IsEpisodeOneNoOp(effect.Type));
    internal static void RequireSupportedEpisodeTwoEffect(TimedEffect effect)
    {
        if (!Supported(effect, episodeTwo: true)) throw new NotSupportedException($"C2 equipment expiry effect {effect.Type}/{effect.Parameter:x4}/{effect.Arg0:x4}/{effect.Arg1:x4} is not recovered."); // recovery-guard: e2-player-expiry
    }
    static TimedEffect Effect(byte[] raw, int offset) => new(ItemStore.Word(raw, offset), ItemStore.Word(raw, offset + 2),
        ItemStore.Word(raw, offset + 4), ItemStore.Word(raw, offset + 6), ItemStore.Word(raw, offset + 8));
    static void Put(byte[] raw, int offset, TimedEffect effect)
    {
        ushort[] values = [effect.Remaining, effect.Type, effect.Parameter, effect.Arg0, effect.Arg1];
        for (int i = 0; i < values.Length; i++) ItemStore.Put(raw, offset + i * 2, values[i]);
    }
    internal static void ApplyCombatCallback(byte[] data, ushort type, bool remove) => CombatBonusRules.Apply(data, type, remove);
    internal static void ApplyHealthEffect(byte[] data, ushort parameter, ushort flags)
    {
        short delta = unchecked((short)parameter);
        ItemStore.Put(data, 0x4cfc, unchecked((ushort)(ItemStore.Word(data, 0x4cfc) + delta)));
        if ((flags & 1) != 0) ItemStore.Put(data, 0x4cfe, unchecked((ushort)(ItemStore.Word(data, 0x4cfe) + delta)));
        if ((flags & 4) != 0) ItemStore.Put(data, 0x4d2a, unchecked((ushort)(ItemStore.Word(data, 0x4d2a) + delta)));
    }
    internal static int CountShields(byte[] data, ItemStore items)
    {
        return CountShields(data, items, 0x4e1e, 0x4ce6);
    }
    internal static int CountEpisodeTwoShields(byte[] data, ItemStore items) => CountShields(data, items, 0x4f1e, 0x4dec, true);
    static int CountShields(byte[] data, ItemStore items, int currentOffset, int pendingOffset, bool episodeTwo = false)
    {
        var (current, pending) = Read(data, items, currentOffset, pendingOffset, episodeTwo);
        // E1 10a8:0ee9 checks only type/parameter; C2 retains its separately proven predicate.
        bool Counts(TimedEffect effect) => episodeTwo ? Shield(effect) : effect.Type == 3 && effect.Parameter == 0xfffa;
        return pending.Count(Counts) + (current.Remaining != 0 && Counts(current) ? 1 : 0);
    }
    internal static void Insert(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 3, 0xfffa, 0, 0));
    internal static void InsertDetectMonsters(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 93, 0xffff, 0, 0));
    internal static void InsertEpisodeTwoDetectMonsters(byte[] data, ItemStore items, ushort duration) =>
        Insert(data, items, new TimedEffect(duration, 93, 0xffff, 0, 0), 0x4f1e, 0x4dec, true);
    internal static void InsertEpisodeTwoType102(byte[] data, ItemStore items, ushort duration) =>
        Insert(data, items, new TimedEffect(duration, 102, 0xffff, 0, 0), 0x4f1e, 0x4dec, true);
    internal static void InsertEpisodeTwoLevitation(byte[] data, ItemStore items, ushort duration)
    {
        Insert(data, items, new TimedEffect(duration, 62, 0xffff, 0, 0), 0x4f1e, 0x4dec, true);
        ItemStore.Put(data, 0x4a34, checked((ushort)(ItemStore.Word(data, 0x4a34) + 1)));
    }
    internal static void InsertEpisodeTwoShield(byte[] data, ItemStore items, ushort duration) => Insert(data, items, new TimedEffect(duration, 3, 0xfffa, 0, 0), 0x4f1e, 0x4dec, true);
    internal static void InsertEpisodeTwoRuneOfReturn(byte[] data, ItemStore items, ushort duration) =>
        Insert(data, items, new TimedEffect(duration, 127, 0, 0, 0), 0x4f1e, 0x4dec, true);
    internal static void InsertEpisodeTwoEffect(byte[] data, ItemStore items, TimedEffect effect)
    {
        RequireSupportedEpisodeTwoEffect(effect);
        Insert(data, items, effect, 0x4f1e, 0x4dec, true);
    }
    internal static void InsertEpisodeTwoResistance(byte[] data, ItemStore items, ushort duration, ushort type)
    {
        if (type is < 35 or > 45) throw new ArgumentOutOfRangeException(nameof(type));
        Insert(data, items, new TimedEffect(duration, type, 0xffff, 0, 0), 0x4f1e, 0x4dec, true);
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
    internal static void InsertEpisodeTwoFastness(byte[] data, ItemStore items, ushort duration) =>
        Insert(data, items, new TimedEffect(duration, 64, 0xffce, 0, 0), 0x4f1e, 0x4dec, true);
    internal static void InsertRuneOfReturn(byte[] data, ItemStore items, ushort duration)
    {
        if (duration == 0) throw new ArgumentOutOfRangeException(nameof(duration));
        Insert(data, items, new TimedEffect(duration, 127, 0, 0, 0));
    }
    internal static bool PlayerCarries(byte[] data, ItemStore items, byte kind, byte? subtype = null)
    {
        var pending = new Stack<ushort>(); var visited = new HashSet<ushort>(); pending.Push(ItemStore.Word(data, 0x4dea));
        while (pending.TryPop(out ushort container))
        {
            if (!visited.Add(container)) continue;
            foreach (ushort handle in items.Contents(container))
            {
                if (handle == 0) continue;
                byte[] raw = items.Record(handle);
                if (raw.Length < 10) throw new InvalidDataException("Truncated player inventory item record.");
                if (raw[0] == kind && (subtype is null || raw[1] == subtype.Value)) return true;
                if ((raw[9] & 128) != 0) pending.Push(handle);
            }
        }
        return false;
    }
    internal static string? ApplyLevitationSpell(byte[] data, ItemStore items, NeImage image, ushort duration, ushort messageMode = 1)
    {
        var change = ResistanceEffectRules.Change(11, unchecked((short)ItemStore.Word(data, 0x492e)), 1, messageMode,
            CombatDataRecovery.ReadResistanceMessages(image));
        ItemStore.Put(data, 0x492e, unchecked((ushort)change.Value));
        InsertLevitation(data, items, duration);
        return change.Notice.Kind == 2 ? OriginalTextRecovery.Read(image, change.Notice.Message) : null;
    }
    internal static string? ApplyDetectMonsters(byte[] data, ItemStore items, NeImage image, ushort duration)
    {
        var change = ResistanceEffectRules.Change(21, unchecked((short)ItemStore.Word(data, 0x4942)), 1, 1,
            CombatDataRecovery.ReadResistanceMessages(image));
        ItemStore.Put(data, 0x4942, unchecked((ushort)change.Value));
        InsertDetectMonsters(data, items, duration);
        return change.Notice.Kind == 2 ? OriginalTextRecovery.Read(image, change.Notice.Message) : null;
    }
    // Native0e90: animation precedes118e(+6), then0000 publishes the reverse callback.
    internal static string ApplyShieldSpell(byte[] data, ItemStore items, NeImage image, ushort duration)
    {
        string notice = "";
        ApplyScalar(data, image, items, new TimedEffect(0, 3, 6, 0, 0), text => notice = text);
        Insert(data, items, duration);
        return notice;
    }

    internal static string ApplyResistanceSpell(byte[] data, ItemStore items, NeImage image, ushort index, ushort duration, ushort messageMode = 1)
    {
        int offset = 0x4918 + index * 2;
        var change = ResistanceEffectRules.Change(index, unchecked((short)ItemStore.Word(data, offset)), 1, messageMode,
            CombatDataRecovery.ReadResistanceMessages(image));
        ItemStore.Put(data, offset, unchecked((ushort)change.Value));
        InsertResistance(data, items, duration, (ushort)(35 + index));
        return FormatNotice(image, change.Notice);
    }
    internal static ushort BeginRuneOfReturn(byte[] data, ItemStore items, ref uint random)
    {
        if (PlayerCarries(data, items, 9, 8)) return 0x402;
        var roll = OriginalRandomRules.Next(random, 2); random = roll.State;
        InsertRuneOfReturn(data, items, (ushort)(roll.Value + 1));
        ItemStore.Put(data, 0x508, 1);
        return 0x2b3;
    }
    internal static bool SupportsEquipmentEffect(EquipmentEffect effect) =>
        effect.Scheduled && Supported(new TimedEffect(effect.Duration, effect.Kind, effect.Parameter, effect.Arg0, effect.Arg1));
    internal static bool SupportsEquipmentImmediate(EquipmentEffect effect) => !effect.Scheduled && (effect.Kind is >= 1 and <= 7 or 10 or 11 or 12 or 60 or 64);
    internal static void ApplyEquipmentImmediate(byte[] data, NeImage image, ItemStore items, EquipmentEffect effect, Action<string> message)
    {
        if (!SupportsEquipmentImmediate(effect)) throw new NotSupportedException("This immediate equipment callback needs additional effect integration."); // recovery-guard: e1-equipment
        if (effect.Kind is 60 or 64)
        {
            short speedDelta = unchecked((short)(effect.Reverse == 0 ? effect.Parameter : -unchecked((short)effect.Parameter)));
            ItemStore.Put(data, effect.Kind == 60 ? 0x4d14 : 0x4d16,
                unchecked((ushort)(ItemStore.Word(data, effect.Kind == 60 ? 0x4d14 : 0x4d16) + speedDelta)));
            message(OriginalTextRecovery.Read(image, effect.Kind == 60 ? speedDelta > 0 ? (ushort)0x2ba : (ushort)0x2b9 : speedDelta < 0 ? (ushort)0x2ba : (ushort)0x2b9));
            return;
        }
        short delta = unchecked((short)(effect.Reverse == 0 ? effect.Parameter : -unchecked((short)effect.Parameter)));
        if (effect.Kind is 1 or 2)
        {
            int offset = effect.Kind == 1 ? 0x4d10 : 0x4d12;
            ItemStore.Put(data, offset, unchecked((ushort)(ItemStore.Word(data, offset) + delta)));
        }
        else if (effect.Kind == 10)
            ApplyHealthEffect(data, unchecked((ushort)delta), effect.Arg0);
        else if (effect.Kind == 11)
            ItemStore.Put(data, 0x4d04, unchecked((ushort)(ItemStore.Word(data, 0x4d04) + delta)));
        else if (effect.Kind == 12)
        {
            ItemStore.Put(data, 0x4d00, unchecked((ushort)(ItemStore.Word(data, 0x4d00) + delta)));
            if ((effect.Arg0 & 1) != 0) ItemStore.Put(data, 0x4d02, unchecked((ushort)(ItemStore.Word(data, 0x4d02) + delta)));
            message(OriginalTextRecovery.Read(image, delta < 1 ? (ushort)0x28f : (ushort)0x3c7) + " " + OriginalTextRecovery.Read(image, 0x1ad));
        }
        else if (effect.Kind == 3)
        {
            ItemStore.Put(data, 0x4d0e, unchecked((ushort)(ItemStore.Word(data, 0x4d0e) + delta)));
            string template = OriginalTextRecovery.Read(image, 0x69);
            if (template != "You feel %i!") throw new InvalidDataException("Unsupported original defense-effect template.");
            message(template.Replace("%i", OriginalTextRecovery.Read(image, delta < 1 ? (ushort)0x370 : (ushort)0x36f), StringComparison.Ordinal));
        }
        else foreach (string text in PlayerAttributeEffects.Apply(data, image, effect.Kind - 4, delta, effect.Arg0, items)) message(text);
    }
    // Native070a→118e scalar arms. No queue publication or interactive producer.
    internal static bool SupportsScalar(ushort type) => type is >= 1 and <= 7 or 10 or 11 or 12 or 13 or 14 or 25 or 26 or 56 or 64 or 104 or >= 110 and <= 113;
    internal static void ApplyScalar(byte[] data, NeImage image, ItemStore items, TimedEffect effect, Action<string> message)
    {
        ushort type = effect.Type;
        if (type is >= 1 and <= 7 or 10 or 11 or 12 or 64)
            ApplyEquipmentImmediate(data, image, items, new(type, effect.Parameter, effect.Arg0, effect.Arg1, 0, 1, 0, false), message);
        else if (type == 13)
        { ItemStore.Put(data, 0x90, effect.Arg1); ItemStore.Put(data, 0x92, effect.Arg0); ItemStore.Put(data, 0x94, effect.Parameter); }
        else if (type == 14) CombatBonusRules.ApplyCustom(data, effect.Parameter, effect.Arg0, effect.Arg1);
        else if (type is 25 or 26) CombatBonusRules.Apply(data, type, remove: false);
        else if (type == 56) ItemStore.Put(data, 0x4d0e, unchecked((ushort)(ItemStore.Word(data, 0x4d0e) + effect.Parameter)));
        else if (type == 104) WorldEffectQueue.LearnSpell(data, image, effect.Parameter, message);
        else if (type is >= 110 and <= 113)
        {
            int attribute = type - 110;
            foreach (var (offset, flags) in new[] { (0x4cf0, (ushort)4), (0x4cf4, (ushort)2) })
            {
                int modifier = unchecked((sbyte)data[offset + attribute]);
                if (modifier < 0) foreach (string text in PlayerAttributeEffects.Apply(data, image, attribute, (short)-modifier, flags, items)) message(text);
            }
        }
        else throw new ArgumentOutOfRangeException(nameof(effect));
    }
    internal static bool SupportsContextualItem(ushort type) => type is 58 or 92 or 93 or 95;
    // Native070a context callbacks;2096 is presentation-only (no gameplay/RNG writes).
    // The descriptor producer, never this dispatcher, owns timer insertion.
    internal static string? ApplyContextualItem(byte[] data, ItemStore items, NeImage image, TimedEffect effect, Func<bool,string>? revealMap, Action? revealObjects = null, Action? invalidateMap = null)
    {
        if (effect.Type == 92 && revealObjects is not null)
        { revealObjects(); return OriginalTextRecovery.Read(image, 0x379); }
        return effect.Type switch
        {
            58 => revealMap is null ? throw new NotSupportedException("Map reveal callback requires a level handler.") : revealMap(effect.Parameter != 1), // recovery-guard: e1-player-expiry
            92 => RevealObjects(data, items, image),
            93 => ApplyResistanceChange(data, image, effect, CombatDataRecovery.ReadResistanceMessages(image), invalidateMap: invalidateMap),
            95 => RevealTraps(data, image),
            _ => throw new ArgumentOutOfRangeException(nameof(effect))
        };
    }
    internal static bool SupportsItemProducer(TimedEffect effect) => WorldEffectQueue.IsItemSelector(effect) || effect.Type == 105 && WorldEffectQueue.IsTargetSpell(effect.Parameter) || WorldEffectQueue.IsCreateTraps(effect) || WorldEffectQueue.IsRecovery(effect) || SupportsScalar(effect.Type) || SupportsContextualItem(effect.Type) || WorldEffectQueue.IsEpisodeOneNoOp(effect.Type) || effect.Type is 32 or 57 or >= 35 and <= 39 or 60 or 61 or 62 or 63 or 70 or 71 or 72 or 73 or 103 or 106 or 143;
    // Native1080:0000 storage only. Failure after an earlier-head swap keeps that
    // publication but leaves the pending delta bytes untouched.
    internal static bool TryInsertItemEffect(byte[] data, ItemStore items, TimedEffect effect, Action memoryWarning)
    {
        if (!SupportsItemProducer(effect))
            throw new NotSupportedException($"Native1080:0332 item expiry callback{effect.Type:x} requires additional integration."); // recovery-guard: e1-player-expiry
        var (current, pending) = Read(data, items);
        if (current.Remaining == 0) { Put(data, 0x4e1e, effect); return true; }
        if (effect.Remaining < current.Remaining) Put(data, 0x4e1e, effect);
        ushort handle = ItemStore.Word(data, 0x4ce6), capacity;
        if (handle == 0)
        {
            if (!items.TryAllocateScheduledQueue(14, out handle))
            {
                memoryWarning(); items.ClearNativeMessageHistory();
                if (!items.TryAllocateScheduledQueue(14, out handle)) return false;
            }
            ItemStore.Put(data, 0x4ce6, handle); ItemStore.Put(items.Record(handle), 2, 1);
        }
        byte[] raw = items.Record(handle); capacity = ItemStore.Word(raw, 2);
        if (pending.Count == capacity)
        {
            ushort grown = unchecked((ushort)(capacity + 4));
            if (!items.TryResizeScheduledQueue(handle, 4 + grown * 10)) return false;
            raw = items.Record(handle); ItemStore.Put(raw, 2, grown);
        }
        ExpiringEffectRules.Insert(ref current, pending, effect);
        ItemStore.Put(raw, 0, checked((ushort)pending.Count));
        for (int i=0;i<pending.Count;i++) Put(raw, 4+i*10, pending[i]);
        Put(data, 0x4e1e, current); return true;
    }
    internal static void InsertEquipmentEffect(byte[] data, ItemStore items, EquipmentEffect effect)
    {
        if (!SupportsEquipmentEffect(effect)) throw new NotSupportedException("This scheduled equipment effect needs additional expiry integration."); // recovery-guard: e1-player-expiry
        Insert(data, items, new TimedEffect(effect.Duration, effect.Kind, effect.Parameter, effect.Arg0, effect.Arg1));
    }
    static void Insert(byte[] data, ItemStore items, TimedEffect effect) => Insert(data, items, effect, 0x4e1e, 0x4ce6);
    static void Insert(byte[] data, ItemStore items, TimedEffect effect, int currentOffset, int pendingOffset,
        bool episodeTwo = false)
    {
        var (current, pending) = Read(data, items, currentOffset, pendingOffset, episodeTwo);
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
    internal static string[] Advance(byte[] data, ItemStore items, NeImage image, ushort elapsed)
        => AdvanceResumable(data, items, image, elapsed).Messages;

    internal static (string[] Messages, bool Suspended, ushort RemainingElapsed, bool ResumeAfterCallback) AdvanceResumable(
        byte[] data, ItemStore items, NeImage image, ushort elapsed, Action<IReadOnlyList<string>>? expireRuneOfReturn = null,
        Func<bool, string>? revealMap = null, Action? revealObjects = null, Func<bool>? suspendAfterCallback = null, bool resumeAfterCallback = false, Action<ushort>? beginItemSelection = null, Action<IReadOnlyList<string>>? awardNextLevel = null, Action? invalidateMap = null, Action? teleport = null, Func<int>? animationClock = null, Action<MapPosition>? invalidateTile = null, Action<Action<string>>? createTraps = null, Action<ushort>? beginTargetSpell = null, Action<byte>? completeFatalTransition = null)
    {
        var (current, pending) = Read(data, items); int previousCount = pending.Count;
        RequireExperienceOwner(data, current, pending, awardNextLevel is not null && suspendAfterCallback is not null);
        if ((beginItemSelection is null || suspendAfterCallback is null) &&
            (current.Remaining != 0 && WorldEffectQueue.IsItemSelector(current) || pending.Any(WorldEffectQueue.IsItemSelector)))
            throw new NotSupportedException("Native1080:0332/070a item selection requires its owning player-expiry continuation."); // recovery-guard: e1-effect-105
        if (teleport is null && (current.Remaining != 0 && WorldEffectQueue.IsTeleport(current) || pending.Any(WorldEffectQueue.IsTeleport)))
            throw new NotSupportedException("Player-expiry Teleport requires an active level handler."); // recovery-guard: e1-effect-105
        if (createTraps is null && (current.Remaining != 0 && WorldEffectQueue.IsCreateTraps(current) || pending.Any(WorldEffectQueue.IsCreateTraps)))
            throw new NotSupportedException("Player-expiry Create Traps requires an active level handler."); // recovery-guard: e1-effect-105
        bool targetPending = current.Remaining != 0 && current.Type == 105 && WorldEffectQueue.IsTargetSpell(current.Parameter) ||
            pending.Any(effect => effect.Type == 105 && WorldEffectQueue.IsTargetSpell(effect.Parameter));
        if (targetPending && beginTargetSpell is null)
            throw new NotSupportedException("Player-expiry target spell requires its active level handler."); // recovery-guard: e1-effect-105
        if (targetPending && data[0x4eb6] is not (1 or 3) && !(data[0x4eb6] == 2 && ItemStore.Word(data, 0x5ae) <= 7))
            throw new NotSupportedException("Player-expiry target mode transition from the current phase needs recovery."); // recovery-guard: e1-effect-105
        ushort[]? resistanceMessages = null; List<string> messages = [];
        void Apply(TimedEffect effect)
        {
            if (WorldEffectQueue.IsEpisodeOneNoOp(effect.Type)) return;
            if (WorldEffectQueue.IsItemSelector(effect)) beginItemSelection!(effect.Parameter);
            else if (WorldEffectQueue.IsTeleport(effect)) teleport!();
            else if (WorldEffectQueue.IsCreateTraps(effect)) createTraps!(messages.Add);
            else if (effect.Type == 105 && WorldEffectQueue.IsTargetSpell(effect.Parameter))
            { beginTargetSpell!(effect.Parameter); messages.Add(OriginalTextRecovery.Read(image, 0x206)); }
            else if (WorldEffectQueue.IsRecovery(effect)) messages.Add(WorldEffectQueue.ApplyRecovery(data,items,image,effect,animationClock,invalidateTile));
            else if (effect.Type == 32)
            {
                byte previousPhase = data[0x4eb6];
                TimedPoisonDamage.Apply(data, image, effect.Parameter, unchecked((short)ItemStore.Word(data, 0x4cfc)));
                completeFatalTransition?.Invoke(previousPhase);
            }
            else if (SupportsScalar(effect.Type))
            {
                byte previousPhase = data[0x4eb6];
                ApplyScalar(data, image, items, effect, messages.Add);
                completeFatalTransition?.Invoke(previousPhase);
            }
            else if (effect.Type == 103)
            {
                if (awardNextLevel is null)
                    ExperienceRules.AwardToNextLevelWithoutSpellChoice(data, request =>
                    {
                        if (request.Kind is ExperienceCall.LevelMessage or ExperienceCall.LearnMessage)
                            messages.Add(ProgressionTextRecovery.Read(image, request));
                    });
                else { awardNextLevel(messages); messages.Clear(); }
            }
            else if (effect.Type == 106)
            {
                byte previousPhase = data[0x4eb6];
                foreach (ushort level in ExperienceRules.DrainLifeExperienceToThreshold(data))
                    messages.Add(ProgressionTextRecovery.ReadLifeDrainLevelLoss(image, level));
                completeFatalTransition?.Invoke(previousPhase);
            }
            else if (effect.Type == 143)
                WorldEffectQueue.QueueSleep(data, image, effect.Parameter, messages.Add);
            else if (RuneOfReturn(effect))
            {
                if (expireRuneOfReturn is null) throw new NotSupportedException("Rune of Return expiry requires a level-transition handler."); // recovery-guard: e1-player-expiry
                expireRuneOfReturn(messages);
                messages.Clear();
            }
            else if (SupportsContextualItem(effect.Type))
            {
                string? message = ApplyContextualItem(data, items, image, effect, revealMap, revealObjects, invalidateMap);
                if (message is not null) messages.Add(message);
            }
            else if (Speed(effect))
                messages.Add(ApplySpeedChange(data, image, effect, fastness: false));
            else if (effect.Type == 57)
                messages.Add(ChangeInventoryWeight(data, items, image, remove: false));
            else
            {
                resistanceMessages ??= CombatDataRecovery.ReadResistanceMessages(image);
                string? message = ApplyResistanceChange(data, image, effect, resistanceMessages, invalidateMap: invalidateMap);
                if (message is not null) messages.Add(message);
            }
        }
        ExpiringEffectRules.Advance(ref current, pending, elapsed, effect =>
        {
            // Native0309 publishes delay0 before0332 calls070a; callbacks may change the live player queue.
            StoreAdvanced(data, items, current, pending, previousCount, 0x4e1e, 0x4ce6);
            Apply(effect);
            var live = Read(data, items);
            current = live.Current;
            pending.Clear(); pending.AddRange(live.Pending); previousCount = pending.Count;
        }, suspendAfterCallback, resumeAfterCallback, out ushort remaining, out bool suspended, out bool resumeRequired);
        StoreAdvanced(data, items, current, pending, previousCount, 0x4e1e, 0x4ce6);
        return (messages.ToArray(), suspended, remaining, resumeRequired);
    }

    internal static string[] AdvanceEpisodeTwo(byte[] data, ItemStore items, ushort elapsed, bool runeBlockedByHelm = false, Action? returnToKeep = null)
    {
        var (current, pending) = ReadEpisodeTwo(data, items);
        static bool Recovered(TimedEffect effect) => effect.Arg0 == 0 && effect.Arg1 == 0 &&
            (effect.Type == 3 && effect.Parameter == 0xfffa ||
             Resistance(effect, true) || Confusion(effect) ||
             Levitation(effect, true) || Invisibility(effect, true) || TrueSight(effect, true) || DetectMonsters(effect, true) || Type102(effect) || Speed(effect, true) || Fastness(effect, true) || RuneOfReturn(effect, true));
        if (returnToKeep is null && ItemStore.Word(data, 0x0096) != 2 &&
            (current.Remaining != 0 && RuneOfReturn(current, true) || pending.Any(effect => RuneOfReturn(effect, true))))
            throw new NotSupportedException("C2 queued Rune of Return expiry is recovered only on level two."); // recovery-guard: e2-player-expiry
        if (current.Remaining != 0 && !Recovered(current) || pending.Any(effect => !Recovered(effect)) ||
            ItemStore.Word(data, 0x4dec) != 0 && pending.Count == 0)
            throw new NotSupportedException("C2 pending expiry rollover contains an unrecovered callback."); // recovery-guard: e2-player-expiry
        int previousCount = pending.Count;
        List<string> messages = [];
        ExpiringEffectRules.Advance(ref current, pending, elapsed, effect =>
        {
            if (TrueSight(effect, true))
            {
                ItemStore.Put(data, 0x4A46, unchecked((ushort)(ItemStore.Word(data, 0x4A46) - 1)));
                return;
            }
            if (Invisibility(effect, true))
            {
                ItemStore.Put(data, 0x4A42, unchecked((ushort)(ItemStore.Word(data, 0x4A42) - 1)));
                return;
            }
            if (Type102(effect) || Confusion(effect)) return;
            if (Speed(effect, true))
            {
                ItemStore.Put(data, 0x4E1A, unchecked((ushort)(ItemStore.Word(data, 0x4E1A) + unchecked((short)effect.Parameter))));
                messages.Add("You feel slower");
                return;
            }
            if (Fastness(effect, true))
            {
                ItemStore.Put(data, 0x4E1C, unchecked((ushort)(ItemStore.Word(data, 0x4E1C) + effect.Parameter)));
                messages.Add(EpisodeTwoItemUseRules.SlowExpiredMessage);
                return;
            }
            if (RuneOfReturn(effect, true))
            {
                ItemStore.Put(data, 0x0410, 0);
                if (!runeBlockedByHelm)
                {
                    ItemStore.Put(data, 0x023E, 0);
                    if (ItemStore.Word(data, 0x0096) > 2) returnToKeep!();
                }
                messages.Add(runeBlockedByHelm ? EpisodeTwoItemUseRules.RuneOfReturnHelmMessage : EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage);
                return;
            }
            string? message = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, effect.Type, effect.Parameter, effect.Arg0, effect.Arg1, false);
            if (message is not null) messages.Add(message);
        });
        StoreAdvanced(data, items, current, pending, previousCount, 0x4f1e, 0x4dec);
        return messages.ToArray();
    }

    static void StoreAdvanced(byte[] data, ItemStore items, TimedEffect current, List<TimedEffect> pending,
        int previousCount, int currentOffset, int pendingOffset)
    {
        ushort handle = ItemStore.Word(data, pendingOffset);
        if (handle != 0 && previousCount != pending.Count)
        {
            if (pending.Count == 0) { items.Free(handle); ItemStore.Put(data, pendingOffset, 0); }
            else
            {
                byte[] raw = items.Record(handle);
                // Preserve native memmove's stale spare-capacity bytes as well as its live records.
                for (int count = previousCount; count > pending.Count; count--) Array.Copy(raw, 14, raw, 4, (count - 1) * 10);
                ItemStore.Put(raw, 0, checked((ushort)pending.Count));
                for (int i = 0; i < pending.Count; i++) Put(raw, 4 + i * 10, pending[i]);
            }
        }
        Put(data, currentOffset, current);
    }

    static string RevealObjects(byte[] data, ItemStore items, NeImage image)
    {
        ushort[] floorContents = new ushort[256];
        for (int index = 1; index < floorContents.Length; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
            if (handle != 0) floorContents[index] = ItemStore.Word(items.Record(handle), 2);
        }
        int width = ItemStore.Word(data, 0x0480), height = ItemStore.Word(data, 0x0482);
        ObjectDetectionRules.Reveal(data.AsSpan(0x0ce2, checked(height * 64 * 3)), width, height, floorContents);
        return OriginalTextRecovery.Read(image, 0x379);
    }

    internal static string RevealTraps(byte[] data, NeImage image)
    {
        uint random = ObjectDetectionRules.RevealTraps(data.AsSpan(0x0ce2, checked(ItemStore.Word(data, 0x0482) * 64 * 3)),
            ItemStore.Word(data, 0x0480), ItemStore.Word(data, 0x0482), image.Data(image.Segments[20]),
            new(data[0x4d1d], data[0x4d1c]), ItemStore.Read32(data, 0x4eb2));
        ItemStore.Put32(data, 0x4eb2, random);
        return OriginalTextRecovery.Read(image, 0x37a);
    }

    internal static string FormatNotice(NeImage image, ResistanceNotice notice)
    {
        if (notice.Kind == 2) return OriginalTextRecovery.Read(image, notice.Message);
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

    internal static string ChangeInventoryWeight(byte[] data, ItemStore items, NeImage image, bool remove)
    {
        byte[] inventory = items.Record(ItemStore.Word(data, 0x4dea));
        uint delta = remove ? unchecked(0u - 20_000u) : 20_000u;
        ItemStore.Put32(inventory, 12, unchecked(ItemStore.Read32(inventory, 12) + delta));
        return OriginalTextRecovery.Read(image, remove ? (ushort)0x318 : (ushort)0x317);
    }

    internal static string ApplySpeedChange(byte[] data, NeImage image, TimedEffect effect, bool fastness)
    {
        short delta = unchecked((short)effect.Parameter);
        ItemStore.Put(data, fastness ? 0x4d16 : 0x4d14,
            unchecked((ushort)(ItemStore.Word(data, fastness ? 0x4d16 : 0x4d14) + delta)));
        return OriginalTextRecovery.Read(image, fastness ? (delta < 0 ? (ushort)0x2ba : (ushort)0x2b9) :
            (delta > 0 ? (ushort)0x2ba : (ushort)0x2b9));
    }

    internal static string? ApplyResistanceChange(byte[] data, NeImage image, TimedEffect effect, ushort[] messages, ushort messageMode = 1, Action? invalidateMap = null)
    {
        ushort index = DetectMonsters(effect) ? (ushort)21 : Levitation(effect) ? (ushort)11 : Invisibility(effect) ? (ushort)18 : TrueSight(effect) ? (ushort)20 :
            checked((ushort)(effect.Type switch { 61 => 16, 63 => 19, 70 => 15, 72 => 17, _ => effect.Type - 35 }));
        int offset = 0x4918 + index * 2;
        var change = ResistanceEffectRules.Change(index, unchecked((short)ItemStore.Word(data, offset)),
            unchecked((short)effect.Parameter), messageMode, messages);
        ItemStore.Put(data, offset, unchecked((ushort)change.Value));
        if (effect.Type is 73 or 93) invalidateMap?.Invoke();
        return change.Notice.Kind == 0 ? null : FormatNotice(image, change.Notice);
    }
}
