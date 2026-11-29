using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class WorldEffectQueue
{
    const int QueuePointer = 0x4154, LocalEffect = 0x4de0, EntityList = 0x4eba;

    // Native1080:1010 queues time; its caller owns the later action dispatch.
    internal static void QueueSleep(byte[] data, NeImage image, ushort duration, Action<string> emit)
    {
        emit(OriginalTextRecovery.Read(image, 0x33c));
        ItemStore.Put(data, 0x32c, 0x39);
        ItemStore.Put(data, 0x32e, duration);
    }

    // Native1080:0b72 calls10a8:0000 with Parameter only; no item/profile or expiry semantics here.
    internal static void LearnSpell(byte[] data, NeImage image, ushort parameter, Action<string> emit)
    {
        if (parameter != ushort.MaxValue && parameter >= 36)
            throw new NotSupportedException("Native10a8:0000 spell index beyond the shipped36-record table requires DS alias storage."); // recovery-guard: e1-item-record-admission
        short[] slots = Enumerable.Range(0, 10).Select(index => unchecked((short)ItemStore.Word(data, 0x81c + index * 2))).ToArray();
        var learning = SpellLearningRules.Learn(data.AsSpan(0x63a, 432), slots, unchecked((short)parameter), ItemStore.Word(data, 0x4d04));
        if (learning.RefreshMenu)
        {
            for (int index = 0; index < slots.Length; index++) ItemStore.Put(data, 0x81c + index * 2, unchecked((ushort)slots[index]));
            ItemStore.Put(data, 0x81a, checked((ushort)(Array.FindLastIndex(slots, slot => slot >= 0) + 1)));
        }
        if (learning.NewlyLearned)
            emit(ProgressionTextRecovery.Read(image, new(ExperienceCall.LearnMessage, learning.NameId)));
        else if (learning.Message != 0)
            emit(OriginalTextRecovery.Read(image, learning.Message));
    }

    // Native070a126 ignores the descriptor tuple and only invokes the shared player-queue producer.
    internal static void BeginRune(byte[] data, ItemStore items, NeImage image, Action<string> emit)
    {
        uint random = ItemStore.Read32(data, 0x4eb2);
        ushort message = PlayerExpiryQueue.BeginRuneOfReturn(data, items, ref random);
        ItemStore.Put32(data, 0x4eb2, random);
        emit(OriginalTextRecovery.Read(image, message));
    }

    internal static void RequireSupported(byte[] data, ItemStore items, NeImage image, bool canPauseExperience = false, bool canSelectItems = false)
    {
        var (current, pending) = Read(data, items, image, canPauseExperience);
        if (!canSelectItems && (current.Remaining != 0 && IsItemSelector(current) || pending.Any(IsItemSelector)))
            throw new NotSupportedException("Native1080:070a/10a8:01e0 item selection requires its owning expiry continuation."); // recovery-guard: e1-effect-105
    }
    internal static bool IsTeleport(TimedEffect effect) => effect.Type == 105 && effect.Parameter == 25;
    internal static bool IsCreateTraps(TimedEffect effect) => effect.Type == 105 && effect.Parameter == 32;
    internal static bool IsRecovery(TimedEffect effect) => effect.Type is 100 or 120 || TryMapRecoveryProducer(effect,out _);
    internal static bool IsItemSelector(TimedEffect effect) => effect.Type == 0x69 && effect.Parameter is 10 or 17;

    // Native 1080:0000 uses the same delta ordering and capacity growth for both queues.
    internal static void Insert(byte[] data, ItemStore items, NeImage image, TimedEffect effect)
    {
        var (current, pending) = Read(data, items, image);
        ExpiringEffectRules.Insert(ref current, pending, effect);
        ushort handle = ItemStore.Word(data, QueuePointer);
        if (pending.Count != 0)
        {
            if (handle == 0)
            {
                byte[] initial = new byte[14]; ItemStore.Put(initial, 2, 1);
                handle = items.Allocate(initial); ItemStore.Put(data, QueuePointer, handle);
            }
            byte[] raw = items.Record(handle); ushort capacity = ItemStore.Word(raw, 2);
            if (pending.Count > capacity)
            {
                capacity = checked((ushort)(capacity + 4)); items.Resize(handle, 4 + capacity * 10);
                raw = items.Record(handle); ItemStore.Put(raw, 2, capacity);
            }
            ItemStore.Put(raw, 0, checked((ushort)pending.Count));
            for (int i = 0; i < pending.Count; i++) Put(raw, 4 + i * 10, pending[i]);
        }
        Put(data, LocalEffect, current);
    }

    internal static bool RequiresPhaseDoor(byte[] data, ItemStore items, NeImage image)
    {
        var (current, pending) = Read(data, items, image);
        return current.Remaining != 0 && current.Type == 0x69 && current.Parameter == 4 ||
            pending.Any(effect => effect.Type == 0x69 && effect.Parameter == 4);
    }

    internal static bool RequiresCreateTraps(byte[] data, ItemStore items, NeImage image)
    {
        var (current, pending) = Read(data, items, image);
        return current.Remaining != 0 && current.Type == 105 && current.Parameter == 32 ||
            pending.Any(effect => effect.Type == 105 && effect.Parameter == 32);
    }

    internal static bool RequiresTeleport(byte[] data, ItemStore items, NeImage image)
    {
        var (current, pending) = Read(data, items, image);
        return current.Remaining != 0 && current.Type == 105 && current.Parameter == 25 ||
            pending.Any(effect => effect.Type == 105 && effect.Parameter == 25);
    }

    static (TimedEffect Current, List<TimedEffect> Pending) Read(byte[] data, ItemStore items, NeImage image, bool canPauseExperience = false)
    {
        if (data.Length < LocalEffect + 10) throw new ArgumentException("Expected the original world-effect state region.", nameof(data));
        TimedEffect current = Effect(data, LocalEffect); List<TimedEffect> pending = [];
        ushort handle = ItemStore.Word(data, QueuePointer);
        if (handle != 0)
        {
            if (!items.Records.ContainsKey(handle)) throw new NotSupportedException("The world-effect queue is outside the recovered item store."); // recovery-guard: e1-world-expiry
            byte[] raw = items.Record(handle); int count = ItemStore.Word(raw, 0), capacity = ItemStore.Word(raw, 2);
            if (count > capacity || raw.Length != Math.Max(14, 4 + capacity * 10)) throw new InvalidDataException("Truncated world-effect queue.");
            for (int i = 0; i < count; i++) pending.Add(Effect(raw, 4 + i * 10));
        }
        HashSet<byte>? templateSpecies = null;
        bool HasSupportedSpeciesSelector(TimedEffect effect)
        {
            if (effect.Type != 0x7c || effect.Parameter == ushort.MaxValue) return true;
            if (effect.Arg0 == ushort.MaxValue) return effect.Parameter <= 16;
            templateSpecies ??= EntityDataRecovery.ReadTemplates(image).Keys.ToHashSet();
            return effect.Arg0 <= byte.MaxValue && templateSpecies.Contains((byte)effect.Arg0);
        }
        if ((current.Remaining != 0 && !HasSupportedSpeciesSelector(current)) || pending.Any(effect => !HasSupportedSpeciesSelector(effect)))
            throw new NotSupportedException("World effect 0x7c has an unrecovered species/group selector."); // recovery-guard: e1-effect-124
        int progressionAwards = (current.Remaining != 0 && current.Type == 0x67 ? 1 : 0) + pending.Count(effect => effect.Type == 0x67);
        if (!canPauseExperience && progressionAwards != 0 && !ExperienceRules.CanAwardNextLevelsWithoutSpellChoice(data, progressionAwards))
            throw new NotSupportedException("World effect 0x67 requires a spell-choice scheduler continuation."); // recovery-guard: e1-effect-103
        if ((current.Remaining != 0 && !Supported(current)) || pending.Any(effect => !Supported(effect)))
            throw new NotSupportedException("This world-effect callback needs additional integration."); // recovery-guard: e1-world-expiry
        if ((current.Remaining != 0 && current.Type == 0x69 && current.Parameter is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 0x0b or 0x0c or 0x0d or 0x0e or 0x0f or 0x10 or 17 or >= 0x12 and <= 0x16 or 0x17 or 0x18 or 0x19 or 0x1a or 0x1b or 0x1c or 0x1d or 0x1e or 0x1f or 0x20 or 0x21 or 0x22 or 0x23)) ||
            pending.Any(effect => effect.Type == 0x69 && effect.Parameter is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 0x0b or 0x0c or 0x0d or 0x0e or 0x0f or 0x10 or 17 or >= 0x12 and <= 0x16 or 0x17 or 0x18 or 0x19 or 0x1a or 0x1b or 0x1c or 0x1d or 0x1e or 0x1f or 0x20 or 0x21 or 0x22 or 0x23)))
            throw new NotSupportedException("World-effect callback 0x69 index needs additional integration."); // recovery-guard: e1-effect-105
        if (data[0x4eb6] is not (1 or 3) && !(data[0x4eb6] == 2 && ItemStore.Word(data, 0x5ae) <= 7) &&
            ((current.Remaining != 0 && current.Type == 0x69 && IsTargetSpell(current.Parameter)) || pending.Any(effect => effect.Type == 0x69 && IsTargetSpell(effect.Parameter))))
            throw new NotSupportedException("World-effect target mode transition from the current phase needs recovery."); // recovery-guard: e1-effect-105
        return (current, pending);
    }

    static bool SupportedSpeciesSelector(TimedEffect effect, NeImage image)
    {
        if (effect.Type != 0x7c || effect.Parameter == ushort.MaxValue) return true;
        return effect.Arg0 == ushort.MaxValue ? effect.Parameter <= 16 : effect.Arg0 <= byte.MaxValue &&
            EntityDataRecovery.ReadTemplates(image).ContainsKey((byte)effect.Arg0);
    }

    // Native144 calls empty1088:24f8 rather than the near jump-table epilogue.
    internal static bool IsEpisodeOneNoOp(ushort type) => type is 0 or 144 || type > 166 || IsNativeNoOp(type);
    internal static bool IsNativeNoOp(ushort type) => type is 8 or 9 or (>= 15 and <= 24) or (>= 27 and <= 31) or
        33 or 34 or (>= 46 and <= 55) or 59 or (>= 65 and <= 69) or (>= 74 and <= 91) or 94 or
        (>= 96 and <= 99) or 102 or (>= 107 and <= 109) or (>= 116 and <= 119) or
        (>= 121 and <= 123) or 128 or 129 or (>= 135 and <= 139) or (>= 146 and <= 165);

    // Original1080:0b7e ->10a8:01e0: nested070a uses only the spell index.
    internal static bool TryMapRecoveryProducer(TimedEffect producer, out TimedEffect callback)
    {
        callback = producer;
        if (producer.Type != 105) return false;
        callback = producer.Parameter switch
        {
            0 => producer with { Type = 100, Parameter = 20, Arg0 = 8, Arg1 = 0 },
            14 => producer with { Type = 100, Parameter = 40, Arg0 = 16, Arg1 = 0 },
            27 => producer with { Type = 100, Parameter = 60, Arg0 = 24, Arg1 = 0 },
            30 => producer with { Type = 100, Parameter = 100, Arg0 = 32, Arg1 = 0 },
            12 => producer with { Type = 120, Parameter = 0, Arg0 = 0, Arg1 = 0 },
            _ => producer
        };
        return callback.Type != producer.Type;
    }

    //01e0:026a/02a8 call the exact0f68/1036 callees used by070a92/95, with no tuple arguments.
    internal static bool TryMapDetectionProducer(TimedEffect producer, out TimedEffect callback)
    {
        callback = producer;
        if (producer.Type != 105 || producer.Parameter is not (1 or 9)) return false;
        callback = producer with { Type = producer.Parameter == 1 ? (ushort)92 : (ushort)95, Parameter = 0, Arg0 = 0, Arg1 = 0 };
        return true;
    }

    //01e0 mode0 selects1112/116a: raise the counter FIRST, then queue its15-minute reverse callback.
    internal static string? ApplyTimedSpellProducer(byte[] data, ItemStore items, NeImage image, ushort producer)
        => producer switch
        {
            8 => PlayerExpiryQueue.ApplyDetectMonsters(data, items, image, 15),
            11 => PlayerExpiryQueue.ApplyLevitationSpell(data, items, image, 15, messageMode: 0),
            _ => throw new ArgumentOutOfRangeException(nameof(producer))
        };

    // Original13a4 always uses level+10, even01e0 mode0; the counter precedes its reverse queue.
    internal static string ApplyResistanceProducer(byte[] data, ItemStore items, NeImage image, ushort producer)
        => PlayerExpiryQueue.ApplyResistanceSpell(data, items, image, (ushort)(producer - 18),
            unchecked((ushort)(ItemStore.Word(data, 0x4d04) + 10)), messageMode: 0);

    static bool ResistanceChange(TimedEffect effect) => effect.Type is >= 0x23 and <= 0x2d or 0x3d or 0x3e or 0x3f or 0x46 or 0x47 or 0x48 or 0x49 or 0x5d;
    static bool Supported(TimedEffect effect) => effect.Type is >= 1 and <= 7 or 10 or 11 or 12 or 0x0d or 0x0e or 0x19 or 0x1a or 0x20 or 0x39 or 0x3a or 0x3c or 0x40 or 0x5c or 0x5f or 0x64 or 0x65 or 0x67 or 0x68 or 0x69 or 0x6a or 0x78 or 0x7c or 0x7d or 0x7e or >= 0x6e and <= 0x72 or 0x73 or 0x8c or 0x8d or 0x8e or 0x8f or 0x90 || ResistanceChange(effect) || IsEpisodeOneNoOp(effect.Type);

    static TimedEffect Effect(byte[] raw, int offset) => new(ItemStore.Word(raw, offset), ItemStore.Word(raw, offset + 2),
        ItemStore.Word(raw, offset + 4), ItemStore.Word(raw, offset + 6), ItemStore.Word(raw, offset + 8));

    static void Put(byte[] raw, int offset, TimedEffect effect)
    {
        ushort[] values = [effect.Remaining, effect.Type, effect.Parameter, effect.Arg0, effect.Arg1];
        for (int i = 0; i < values.Length; i++) ItemStore.Put(raw, offset + i * 2, values[i]);
    }

    internal static (string[] Messages, short Health, bool Suspended, ushort RemainingElapsed, bool ResumeAfterCallback) Advance(byte[] data,
        ItemStore items, NeImage image, ushort elapsed, short health, Func<int>? animationClock = null,
        Action<Action, IReadOnlyList<string>>? awardNextLevel = null, Func<bool>? hasPendingSpellChoice = null, bool resumeAfterCallback = false,
        Func<bool, string>? revealMap = null, Action? revealObjects = null, Action? phaseDoor = null,
        Func<TimedEffect, string?>? summonCreature = null, Action<ushort>? beginTargetSpell = null, Action<ushort>? beginItemSelection = null, Action? invalidateMap = null, Action<MapPosition>? invalidateTile = null, Action? teleport = null, Action<Action<string>>? createTraps = null, Action<byte>? completeFatalTransition = null)
    {
        var (current, pending) = Read(data, items, image, awardNextLevel is not null);
        if (createTraps is null && (current.Remaining != 0 && current.Type == 105 && current.Parameter == 32 ||
            pending.Any(effect => effect.Type == 105 && effect.Parameter == 32)))
            throw new NotSupportedException("World-effect Create Traps requires an active level handler."); // recovery-guard: e1-effect-105
        if ((beginItemSelection is null || hasPendingSpellChoice is null) &&
            (current.Remaining != 0 && IsItemSelector(current) || pending.Any(IsItemSelector)))
            throw new NotSupportedException("Native1080:070a/10a8:01e0 item selection requires its owning expiry continuation."); // recovery-guard: e1-effect-105
        if (resumeAfterCallback && current.Type == 0x69 && current.Parameter is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 0x0b or 0x0c or 0x0d or 0x0e or 0x0f or 0x10 or 17 or >= 0x12 and <= 0x16 or 0x17 or 0x18 or 0x19 or 0x1a or 0x1b or 0x1c or 0x1d or 0x1e or 0x1f or 0x20 or 0x21 or 0x22 or 0x23))
            throw new NotSupportedException("World-effect callback 0x69 index needs additional integration."); // recovery-guard: e1-effect-105
        if ((current.Remaining != 0 && current.Type == 0x69 && IsTargetSpell(current.Parameter) || pending.Any(effect => effect.Type == 0x69 && IsTargetSpell(effect.Parameter))) && beginTargetSpell is null)
            throw new NotSupportedException("World-effect Light targeting requires an active input handler."); // recovery-guard: e1-effect-105
        if (resumeAfterCallback && !SupportedSpeciesSelector(current, image))
            throw new NotSupportedException("World effect 0x7c has an unrecovered species/group selector."); // recovery-guard: e1-effect-124
        if ((current.Remaining != 0 && current.Type == 0x69 && current.Parameter == 4 || pending.Any(effect => effect.Type == 0x69 && effect.Parameter == 4)) && phaseDoor is null)
            throw new NotSupportedException("World-effect Phase Door requires an active level handler."); // recovery-guard: e1-world-expiry
        if ((current.Remaining != 0 && current.Type == 105 && current.Parameter == 25 ||
             pending.Any(effect => effect.Type == 105 && effect.Parameter == 25)) && teleport is null)
            throw new NotSupportedException("World-effect Teleport requires an active level handler."); // recovery-guard: e1-effect-105
        if (revealMap is null && (current.Remaining != 0 && current.Type == 0x3a || pending.Any(effect => effect.Type == 0x3a)))
            throw new NotSupportedException("World map reveal requires an active level handler."); // recovery-guard: e1-world-expiry
        if (revealObjects is null && (current.Remaining != 0 && (current.Type == 0x5c || current.Type == 0x69 && current.Parameter == 1) ||
            pending.Any(effect => effect.Type == 0x5c || effect.Type == 0x69 && effect.Parameter == 1)))
            throw new NotSupportedException("World object reveal requires an active level handler."); // recovery-guard: e1-world-expiry
        if ((current.Remaining != 0 && (current.Type == 0x7e || current.Type == 0x69 && current.Parameter is 8 or 0x0b or 0x1a or >= 0x12 and <= 0x16) ||
             pending.Any(effect => effect.Type == 0x7e || effect.Type == 0x69 && effect.Parameter is 8 or 0x0b or 0x1a or >= 0x12 and <= 0x16)))
            PlayerExpiryQueue.RequireSupported(data, items, canSelectItems: beginItemSelection is not null);
        if ((current.Remaining != 0 && current.Type == 0x69 && current.Parameter == 5 || pending.Any(effect => effect.Type == 0x69 && effect.Parameter == 5)))
            PlayerExpiryQueue.RequireSupported(data, items, canSelectItems: beginItemSelection is not null);
        if ((current.Remaining != 0 && (current.Type == 0x78 || current.Type == 0x69 && current.Parameter == 0x0c) ||
             resumeAfterCallback && current.Type == 0x69 && current.Parameter == 0x0c ||
             pending.Any(effect => effect.Type == 0x78 || effect.Type == 0x69 && effect.Parameter == 0x0c)))
            TimedDamageQueue.RequireSupported(data, items);
        if ((current.Remaining != 0 && current.Type is 0x7c or 0x7d || resumeAfterCallback && current.Type is 0x7c or 0x7d ||
            pending.Any(effect => effect.Type is 0x7c or 0x7d)) && summonCreature is null)
            throw new NotSupportedException("World-effect creature summoning requires the active level handler."); // recovery-guard: e1-world-expiry
        int previousCount = pending.Count; List<string> messages = [];
        byte[] definitions = image.Data(image.Segments[20]);
        Func<int> readAnimationClock = animationClock ?? (() => ClockCentiseconds(DateTime.Now));
        void AnimateRecovery() => WorldEffectQueue.AnimateRecovery(data,readAnimationClock,invalidateTile);
        bool suspended; ushort remainingElapsed; bool resumeAfterCallbackRequired;
        ExpiringEffectRules.Advance(ref current, pending, elapsed, effect =>
        {
            if (effect.Type is 0x7c or 0x7d)
            {
                string? notice = summonCreature!(effect);
                if (notice is not null) messages.Add(notice);
                return;
            }
            if (effect.Type == 0x0d)
            {
                ItemStore.Put(data, 0x90, effect.Arg1);
                ItemStore.Put(data, 0x92, effect.Arg0);
                ItemStore.Put(data, 0x94, effect.Parameter);
                return;
            }
            if (effect.Type == 0x0e)
            {
                CombatBonusRules.ApplyCustom(data, effect.Parameter, effect.Arg0, effect.Arg1);
                return;
            }
            if (effect.Type == 0x19)
            {
                CombatBonusRules.Apply(data, effect.Type, remove: false);
                return;
            }
            if (effect.Type == 0x1a)
            {
                CombatBonusRules.Apply(data, 26, remove: false);
                return;
            }
            if (IsItemSelector(effect))
            {
                beginItemSelection!(effect.Parameter);
                return;
            }
            if (effect.Type == 0x69 && effect.Parameter == 4)
            {
                phaseDoor!();
                return;
            }
            if (effect.Type == 105 && effect.Parameter == 25)
            {
                teleport!();
                return;
            }
            if (effect.Type == 0x69 && effect.Parameter == 5)
            {
                if (PlayerExpiryQueue.CountShields(data, items) >= 5)
                    messages.Add(OriginalTextRecovery.Read(image, 0x13c));
                else
                {
                    if (ItemStore.Word(data, 0xb6) != 0 && data[0x4eb6] == 1)
                    {
                        int start = readAnimationClock(); uint random = ItemStore.Read32(data, 0x4eb2);
                        do
                        {
                            _ = SpellAnimationRules.Batch(false,
                                unchecked((short)((data[0x4d1d] - ItemStore.Word(data, 0x3d84)) * 32)),
                                unchecked((short)((data[0x4d1c] - ItemStore.Word(data, 0x4be8)) * 32)), ref random);
                        } while (SpellAnimationRules.Continue(start, readAnimationClock()));
                        ItemStore.Put32(data, 0x4eb2, random);
                    }
                    messages.Add(PlayerExpiryQueue.ApplyShieldSpell(data, items, image, 10));
                }
                return;
            }
            if (effect.Type == 0x69 && effect.Parameter == 32)
            {
                createTraps!(messages.Add);
                return;
            }
            if (effect.Type == 0x69 && IsTargetSpell(effect.Parameter))
            {
                beginTargetSpell!(effect.Parameter);
                messages.Add(OriginalTextRecovery.Read(image, 0x206));
                return;
            }
            if (effect.Type == 0x69 && effect.Parameter is 8 or 11)
            {
                string? notice = ApplyTimedSpellProducer(data, items, image, effect.Parameter);
                if (notice is not null) messages.Add(notice);
                return;
            }
            if (effect.Type == 0x69 && effect.Parameter is >= 0x12 and <= 0x16)
            {
                AnimateRecovery();
                messages.Add(ApplyResistanceProducer(data, items, image, effect.Parameter));
                return;
            }
            if (TryMapRecoveryProducer(effect, out var recovery)) effect = recovery;
            else if (effect.Type == 0x69)
                effect = effect.Parameter switch
                {
                    1 => effect with { Type = 0x5c },
                    9 => effect with { Type = 0x5f },
                    0x1a => effect with { Type = 0x7e },
                    _ => effect
                };
            if (IsEpisodeOneNoOp(effect.Type)) return;
            if (effect.Type is >= 1 and <= 7 or 10 or 11 or 12)
            {
                byte previousPhase = data[0x4eb6];
                PlayerExpiryQueue.ApplyScalar(data, image, items, effect, messages.Add);
                completeFatalTransition?.Invoke(previousPhase);
                health = unchecked((short)ItemStore.Word(data, 0x4cfc));
                return;
            }
            if (effect.Type == 0x7e)
            {
                BeginRune(data, items, image, messages.Add);
                return;
            }
            if (effect.Type == 0x6a)
            {
                byte previousPhase = data[0x4eb6];
                foreach (ushort level in ExperienceRules.DrainLifeExperienceToThreshold(data))
                    messages.Add(ProgressionTextRecovery.ReadLifeDrainLevelLoss(image, level));
                completeFatalTransition?.Invoke(previousPhase);
                health = unchecked((short)ItemStore.Word(data, 0x4cfc));
                return;
            }
            if (effect.Type == 0x8f)
            {
                QueueSleep(data, image, effect.Parameter, messages.Add);
                return;
            }
            if (effect.Type == TimedDamageQueue.Damage32)
            {
                byte previousPhase = data[0x4eb6];
                health = TimedPoisonDamage.Apply(data, image, effect.Parameter, health);
                completeFatalTransition?.Invoke(previousPhase);
                ItemStore.Put(data, 0x4cfc, unchecked((ushort)health));
                return;
            }
            if (effect.Type == 0x39)
            {
                messages.Add(PlayerExpiryQueue.ChangeInventoryWeight(data, items, image, remove: false));
                return;
            }
            if (effect.Type == 0x3a)
            {
                messages.Add(revealMap!(effect.Parameter != 1));
                return;
            }
            if (effect.Type == 0x5c)
            {
                revealObjects!(); messages.Add(OriginalTextRecovery.Read(image, 0x379));
                return;
            }
            if (effect.Type is 100 or 120)
            {
                ItemStore.Put(data,0x4cfc,unchecked((ushort)health));
                messages.Add(ApplyRecovery(data,items,image,effect,readAnimationClock,invalidateTile));
                health=unchecked((short)ItemStore.Word(data,0x4cfc));
                return;
            }
            if (effect.Type is 0x3c or 0x40)
            {
                messages.Add(PlayerExpiryQueue.ApplySpeedChange(data, image, effect, fastness: effect.Type == 0x40));
                return;
            }
            if (effect.Type == 0x73)
            {
                for (int attribute = 0; attribute < 4; attribute++)
                {
                    int modifier = unchecked((sbyte)data[0x4cf4 + attribute]);
                    if (modifier >= 0) continue;
                    ItemStore.Put(data, 0x4cfc, unchecked((ushort)health));
                    messages.AddRange(PlayerAttributeEffects.Apply(data, image, attribute, (short)-modifier, flags: 2, items));
                    health = unchecked((short)ItemStore.Word(data, 0x4cfc));
                }
                return;
            }
            if (ResistanceChange(effect))
            {
                string? message = PlayerExpiryQueue.ApplyResistanceChange(data, image, effect,
                    CombatDataRecovery.ReadResistanceMessages(image), messageMode: 0x6a, invalidateMap: invalidateMap);
                if (message is not null) messages.Add(message);
                return;
            }
            if (effect.Type == 0x5f)
            {
                messages.Add(PlayerExpiryQueue.RevealTraps(data, image));
                return;
            }
            if (effect.Type == 0x65)
            {
                ItemStore.Put(data, 0x4934, 0);
                return;
            }
            if (effect.Type == 0x68)
            {
                LearnSpell(data, image, effect.Parameter, messages.Add);
                return;
            }
            if (effect.Type == 0x67)
            {
                Action<ExperienceRequest> notify = request =>
                {
                    if (request.Kind is ExperienceCall.LevelMessage or ExperienceCall.LearnMessage)
                        messages.Add(ProgressionTextRecovery.Read(image, request));
                };
                if (awardNextLevel is null) ExperienceRules.AwardToNextLevelWithoutSpellChoice(data, notify);
                else
                {
                    awardNextLevel(() => { }, messages);
                    messages.Clear();
                }
                health = unchecked((short)ItemStore.Word(data, 0x4cfc));
                return;
            }
            if (effect.Type == 0x72)
            {
                short maximum = unchecked((short)ItemStore.Word(data, 0x4d02));
                if (maximum < 0)
                {
                    messages.Add(OriginalTextRecovery.Read(image, 0x3d4));
                    return;
                }
                AnimateRecovery();
                short percentage = unchecked((short)effect.Parameter);
                short amount = unchecked((short)(unchecked((short)(maximum * percentage)) / 100));
                short minimum = unchecked((short)effect.Arg0);
                if (amount < minimum) amount = minimum;
                short mana = unchecked((short)ItemStore.Word(data, 0x4d00));
                if (mana < 0 && percentage == 100) amount = unchecked((short)(maximum - mana));
                short recovered = unchecked((short)(mana + amount));
                if (recovered > maximum) recovered = maximum;
                ItemStore.Put(data, 0x4d00, unchecked((ushort)recovered));
                messages.Add("You feel " + OriginalTextRecovery.Read(image, 0x3c8) + "!");
                return;
            }
            if (effect.Type is >= 0x6e and <= 0x71)
            {
                int attribute = effect.Type - 0x6e;
                for (int index = 0; index < 2; index++)
                {
                    int modifier = unchecked((sbyte)data[(index == 0 ? 0x4cf0 : 0x4cf4) + attribute]);
                    if (modifier >= 0) continue;
                    ItemStore.Put(data, 0x4cfc, unchecked((ushort)health));
                    messages.AddRange(PlayerAttributeEffects.Apply(data, image, attribute, (short)-modifier,
                        flags: index == 0 ? (ushort)4 : (ushort)2, items));
                    health = unchecked((short)ItemStore.Word(data, 0x4cfc));
                }
                return;
            }
            ushort registryHandle = ItemStore.Word(data, EntityList);
            if (registryHandle == 0) return;
            byte[] registry = items.Record(registryHandle); int count = ItemStore.Word(registry, 0), capacity = ItemStore.Word(registry, 2);
            if (count > capacity || registry.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
            bool active = Enumerable.Range(0, count).Any(index => ItemStore.Word(registry, 4 + index * 2) == effect.Parameter);
            if (!active) return;
            byte[] entity = items.Record(effect.Parameter);
            if (effect.Type == 0x8c) entity[11] &= 0xfd;
            else if (effect.Type is 0x8d or 0x8e)
            {
                int attribute = effect.Type == 0x8d ? 7 : 6;
                entity[attribute] = unchecked((byte)(entity[attribute] + unchecked((sbyte)effect.Arg0)));
            }
            else throw new InvalidOperationException("Unclassified world-effect callback reached execution.");
            var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
            var position = new MapPosition(entity[23], entity[22]);
            bool visible = VisibilityRules.HasLineOfSight(position, player,
                point => (definitions[0x10e + data[0xce2 + (point.Y * 64 + point.X) * 3] * 4] & 64) == 0);
            if (visible)
            {
                short delta = unchecked((short)effect.Arg0);
                ushort text = effect.Type switch
                {
                    0x8c => 0x387,
                    0x8d => delta > 0 ? (ushort)0x388 : (ushort)0x389,
                    _ => delta < 0 ? (ushort)0x388 : (ushort)0x389
                };
                string narrative = PlayerAttackTextRecovery.Read(image, 0x71, entity[1], allowRemainingTokens: true);
                int token = narrative.IndexOf("%i", StringComparison.Ordinal);
                if (token < 0 || narrative.IndexOf("%i", token + 2, StringComparison.Ordinal) >= 0)
                    throw new InvalidDataException("Unsupported native creature-effect message template.");
                string phrase = OriginalTextRecovery.Read(image, text);
                messages.Add(narrative[..token] + phrase + narrative[(token + 2)..]);
            }
        }, hasPendingSpellChoice, resumeAfterCallback, out remainingElapsed, out suspended, out resumeAfterCallbackRequired);
        ushort handle = ItemStore.Word(data, QueuePointer);
        if (handle != 0 && previousCount != pending.Count)
        {
            if (pending.Count == 0) { items.Free(handle); ItemStore.Put(data, QueuePointer, 0); }
            else
            {
                byte[] raw = items.Record(handle);
                for (int count = previousCount; count > pending.Count; count--) Array.Copy(raw, 14, raw, 4, (count - 1) * 10);
                ItemStore.Put(raw, 0, checked((ushort)pending.Count));
                for (int i = 0; i < pending.Count; i++) Put(raw, 4 + i * 10, pending[i]);
            }
        }
        Put(data, LocalEffect, current);
        return (messages.ToArray(), health, suspended, remainingElapsed, resumeAfterCallbackRequired);
    }

    internal static string ApplyRecovery(byte[] data, ItemStore items, NeImage image, TimedEffect effect,
        Func<int>? animationClock = null, Action<MapPosition>? invalidateTile = null)
    {
        if (TryMapRecoveryProducer(effect,out var callback)) effect=callback;
        Func<int> clock=animationClock ?? (()=>ClockCentiseconds(DateTime.Now));
        if (effect.Type==120) return CurePoison(data,items,image,clock,invalidateTile);
        AnimateRecovery(data,clock,invalidateTile);
        ItemStore.Put(data,0x4cfc,HealingItemRules.Heal(ItemStore.Word(data,0x4cfc),ItemStore.Word(data,0x4cfe),effect.Parameter,effect.Arg0));
        return "You feel "+OriginalTextRecovery.Read(image,0x383)+"!";
    }

    static void AnimateRecovery(byte[] data, Func<int> readClock, Action<MapPosition>? invalidateTile)
    {
        if (ItemStore.Word(data, 0xb6) != 0 && data[0x4eb6] == 1)
        {
            ItemStore.Put32(data, 0x4eb2, HealingItemAnimationRules.AdvanceRandom(ItemStore.Read32(data, 0x4eb2), readClock));
            invalidateTile?.Invoke(new(data[0x4d1d], data[0x4d1c]));
        }
    }

    internal static string CurePoison(byte[] data, ItemStore items, NeImage image, Func<int> readClock, Action<MapPosition>? invalidateTile = null)
    {
        AnimateRecovery(data,readClock,invalidateTile);
        TimedDamageQueue.RemoveType(data, items, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32);
        TimedDamageQueue.RemoveType(data, items, TimedDamageQueue.FastPointer, TimedDamageQueue.Damage32);
        return OriginalTextRecovery.Read(image, 900);
    }

    internal static bool IsTargetSpell(ushort index) => index is 2 or 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35;

    static int ClockCentiseconds(DateTime now) => ((now.Hour * 60 + now.Minute) * 60 + now.Second) * 100 + now.Millisecond / 10;
}
