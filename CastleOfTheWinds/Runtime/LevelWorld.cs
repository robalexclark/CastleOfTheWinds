using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed partial class LevelWorld
{
    readonly ItemStore items;
    readonly NeImage image;
    readonly Dictionary<ushort, byte[]> cache = new();
    // shortcut: Win16 temporary files are session-local bytes with opaque nonzero tokens; use owned host files if filesystem behavior becomes observable.
    readonly Dictionary<ushort, byte[]> diskCache = new();
    Dictionary<byte, ushort> handles;
    byte[] freeObjectRecord = new byte[8];
    ushort nextCacheHandle = 0x4000;
    ushort nextDiskCacheToken = 1;
    ExperienceProgress? experience;
    Action? finishExperience;
    Action<bool>? finishActionAfterScheduler;
    Action? finishEncounter;
    Action? schedulerContinuation;
    bool effectSelectorPending;
    Action? effectSelectorContinuation;
    internal bool HasEffectSelector => effectSelectorPending;
    internal bool CanSelectEffectItems => beginItemSelection is not null;
    void BeginEffectItemSelection(ushort index)
    {
        if (beginItemSelection is null)
            throw new NotSupportedException("Native1080:070a/10a8:01e0 item selection requires its owning modal continuation."); // recovery-guard: e1-effect-105
        if (effectSelectorPending) throw new NotSupportedException("Native1030:019c reentrant item selection requires its outer modal owner."); // recovery-guard: e1-effect-105
        effectSelectorPending = true;
        beginItemSelection(index, () =>
        {
            effectSelectorPending = false;
            Action? continuation = effectSelectorContinuation; effectSelectorContinuation = null;
            continuation?.Invoke();
        });
    }
    internal void AfterEffectSelector(Action complete)
    {
        if (!effectSelectorPending) { complete(); return; }
        Action? previous = effectSelectorContinuation;
        effectSelectorContinuation = previous is null ? complete : () => { previous(); AfterEffectSelector(complete); };
    }
    sealed record CachedEntry(ushort RemainingTicks, bool ResumeAfterCallback, Action CompleteActors,
        Action? CompleteTransition = null, Action? CompleteCaller = null);
    CachedEntry? cachedEntry;
    sealed record EntryAcknowledgement(Guid Id, Action Resume, Action? CompleteTransition = null, Action? CompleteCaller = null);
    EntryAcknowledgement? entryAcknowledgement;
    internal bool HasCachedEntryContinuation => cachedEntry is not null || entryAcknowledgement is not null;
    internal void AfterEntry(Action complete)
    {
        if (entryAcknowledgement is { } acknowledgement)
        {
            Action? previous = acknowledgement.CompleteCaller;
            entryAcknowledgement = acknowledgement with { CompleteCaller = previous is null ? complete : () => { previous(); complete(); } };
        }
        else if (cachedEntry is null) complete();
        else
        {
            Action? previous = cachedEntry.CompleteCaller;
            cachedEntry = cachedEntry with { CompleteCaller = previous is null ? complete : () => { previous(); complete(); } };
        }
    }
    ushort remainingWorldEffectTicks;
    bool worldEffectSuspended;
    TimedDamageQueue.Cursor? timedEffectContinuation;
    bool resumeWorldEffectAfterCallback;
    bool advancingPlayerExpiry;
    (ushort RemainingTicks, bool ResumeAfterCallback)? playerExpiryContinuation;
    bool? resumedSchedulerResult;
    MapPosition? queuedDoorTarget;
    MapPosition? queuedExamineClient;
    int atomicDepth;
    int deferredQueuedInputDepth;
    bool runningInput;
    internal void BeginRunningInput() => runningInput = true;
    internal void EndRunningInput() => runningInput = false;
    internal bool HasActiveObjectNearby()
    {
        byte[] indices = Enumerable.Range(0, World.Height * 64).Select(i => Data[0xce4 + i * 3]).ToArray();
        var words = new ushort[256];
        foreach (var pair in World.MapObjects) words[pair.Key] = ItemStore.Word(pair.Value, 0);
        return EntityPeriodicRules.HasActiveObject(new(Data[0x4d1d], Data[0x4d1c]), World.Width, World.Height, Word(0x4d20), indices, words);
    }
    internal void DispatchRunningAction(ushort action)
    {
        DispatchQueuedTimeCore(singleAction: true, initialAction: action);
    }
    internal bool IsItemCommandInput => deferredQueuedInputDepth != 0;
    List<string> combatMessages = new();
    internal IReadOnlyList<string> Messages => combatMessages;
    internal void ClearMessages() => combatMessages.Clear();
    internal void PrependMessage(string message) => combatMessages.Insert(0, message);
    internal void AppendMessage(ushort textId) => combatMessages.Add(OriginalTextRecovery.Read(image, textId));
    internal void AppendMessage(string message) => combatMessages.Add(message);
    internal bool HasSpellChoice => experience is not null;
    internal bool? ResumedSchedulerResult => resumedSchedulerResult;
    internal ushort PendingSpellLevel => experience?.Level ?? 0;
    internal IReadOnlyList<int> PendingSpellChoices => experience?.Choices ?? Array.Empty<int>();
    void RequireNoSpellChoice()
    {
        if (HasSpellChoice) throw new NotSupportedException("Choose a spell before continuing."); // recovery-guard: e1-effect-103
        if (HasEffectSelector) throw new NotSupportedException("Finish native1030:019c item selection before continuing."); // recovery-guard: e1-effect-105
    }
    byte[] Data => World.Player.Data;
    ushort Word(int offset) => ItemStore.Word(Data, offset);
    bool HasDescribedLevelCache(ushort level)
    {
        ushort memory = Word(0x3d8c + level * 36), disk = Word(0x3d8e + level * 36);
        if (memory != 0)
        {
            if (!cache.TryGetValue(level, out var stored) || stored.Length < 4) return false; // recovery-guard: e1-level-cache-transition
            if (ItemStore.Read32(stored, 0) != 0) return true;
        }
        // Native2776 returns zero on OPENFILE failure;0494 then constructs without clearing the disk token.
        return disk != 0 ? !diskCache.TryGetValue(disk, out var payload) || payload.Length >= 4 : memory != 0;
    }
    ushort ReserveDiskCacheToken()
    {
        for (int i = 0; i < ushort.MaxValue; i++)
        {
            ushort token = nextDiskCacheToken;
            nextDiskCacheToken = token == ushort.MaxValue ? (ushort)1 : (ushort)(token + 1);
            if (!diskCache.ContainsKey(token)) return token;
        }
        throw new InvalidOperationException("No temporary level-cache tokens are available.");
    }
    (ushort Handle, ushort Next) ReserveMemoryCacheHandle(ReadOnlySpan<byte> data)
    {
        ushort candidate = nextCacheHandle;
        for (int attempt = 0; attempt < 0x6000; attempt++)
        {
            if (candidate < 0x4000) candidate = 0x4000;
            ushort next = candidate >= 0xfffe ? (ushort)0x4000 : (ushort)(candidate + 2);
            bool used = false;
            for (int level = 0; level < 22; level++)
                if (ItemStore.Word(data, 0x3d8c + level * 36) == candidate) { used = true; break; }
            if (!used) return (candidate, next);
            candidate = next;
        }
        throw new NotSupportedException("No native level-cache handles are available.");
    }
    internal byte[] EncodeApplicationSave(NativeInventoryWindows? windows = null)
    {
        ushort current = Word(0x96);
        if (current >= 22) throw new NotSupportedException("Application save does not cover this level index.");
        byte[] currentCache = LevelStorage.Encode(Data, World.MapObjects, index => handles[index], items.Record);
        byte[] saveData = Data.ToArray();
        var allocation = ReserveMemoryCacheHandle(saveData);
        ItemStore.Put(saveData, 0x3d8c + current * 36, allocation.Handle);
        var cachePayloads = new Dictionary<byte, byte[]>();
        for (byte level = 0; level < 22; level++)
        {
            ushort memoryHandle = ItemStore.Word(saveData, 0x3d8c + level * 36);
            ushort diskToken = ItemStore.Word(saveData, 0x3d8e + level * 36);
            if (level == current) { cachePayloads.Add(level, currentCache); continue; }
            if (memoryHandle != 0)
            {
                if (!cache.TryGetValue(level, out byte[]? payload)) throw new InvalidDataException($"Application-save memory cache for level{level} is unresolved.");
                cachePayloads.Add(level, payload);
            }
            else if (diskToken != 0)
            {
                if (!diskCache.TryGetValue(diskToken, out byte[]? payload)) throw new InvalidDataException($"Application-save disk cache for level{level} is unresolved.");
                cachePayloads.Add(level, payload);
            }
        }
        byte[] result = NativeApplicationSavePrefix.Encode(saveData, items.Record, cachePayloads, windows);
        // Native01fe frees both current cache descriptors only after the stream is written successfully.
        cache.Remove(current); diskCache.Remove(Word(0x3d8e + current * 36));
        ItemStore.Put(Data, 0x3d8c + current * 36, 0); ItemStore.Put(Data, 0x3d8e + current * 36, 0);
        nextCacheHandle = allocation.Next;
        return result;
    }
    uint RestoreCachedLevel(byte[] stored)
    {
        ushort displacedFreeObject = Word(0x4960);
        if (displacedFreeObject != 0)
        {
            // Native10b0:1efc overwrites the free-object slot without freeing its allocation.
            items.RetainMapObject(displacedFreeObject, freeObjectRecord);
            freeObjectRecord = new byte[8];
        }
        var restored = LevelStorage.Decode(stored, items.Allocate, items.RegisterEntity, out int used, items.ObserveNameAllocation);
        if (!LevelStorage.HasValidNativePadding(stored, used)) throw new InvalidDataException("Trailing level cache records.");
        // Native loaders overwrite the table without freeing an earlier zero-clock load.
        foreach (var (index, record) in World.MapObjects) items.RetainMapObject(handles[index], record);
        restored.Map.CopyTo(Data, 0xce2); restored.LocalState.CopyTo(Data, 0x4de0);
        ItemStore.Put(Data, 0x4154, restored.EffectQueueHandle);
        handles = restored.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (ushort handle in handles.Values) items.DetachMapObject(handle);
        World = World with { Width = (short)Word(0x482), Height = (short)Word(0x480), MapObjects = restored.Objects };
        WriteObjectTable();
        return restored.SavedClock;
    }
    internal void RestoreApplicationSave(byte level, byte[] activeCache,
        IReadOnlyDictionary<byte, byte[]> memoryCaches, IReadOnlyDictionary<ushort, byte[]> diskCaches)
    {
        foreach (var (cachedLevel, payload) in memoryCaches) cache.Add(cachedLevel, payload);
        foreach (var (token, payload) in diskCaches) diskCache.Add(token, payload);
        Data.AsSpan(0x4960, 512).Clear();
        ItemStore.Put(Data, 0x4eba, 0); ItemStore.Put(Data, 0x4154, 0);
        _ = RestoreCachedLevel(activeCache);
        // Native0ba6 consumes the active cache through1efc/2776 after reconstructing the saved cache table.
        if (Word(0x3d8c + level * 36) != 0)
        { cache.Remove(level); ItemStore.Put(Data, 0x3d8c + level * 36, 0); }
        else
        { diskCache.Remove(Word(0x3d8e + level * 36)); ItemStore.Put(Data, 0x3d8e + level * 36, 0); }
        if (level != Word(0x96) || World.Width is < 1 or > 64 || World.Height is < 1 or > 64)
            throw new InvalidDataException($"Native application-save active map is invalid (expected level{level}, got level{Word(0x96)} at {World.Width}x{World.Height}).");
        var graphics = image.Data(image.Segments[20]);
        int descriptor = ItemStore.Word(graphics, 0xb1 + level * 2);
        if (descriptor < 0 || descriptor > graphics.Length - 48)
            throw new NotSupportedException($"Level{level} graphics are outside the recovered resource segment.");
        if (descriptor != 0)
            for (int i = 0; i < 16; i++) Data[0x409e + i] = graphics[descriptor + i * 3];
        // Native0ba6 retains host geometry and calls0444(1,heroX,heroY).
        var point = new MapPosition(Data[0x4d1d],Data[0x4d1c]);
        var retainedView = new MapView((short)Word(0x3d84),(short)Word(0x4be8),(short)Word(0x495e),(short)Word(0x4d68),
            (short)Word(0x336),(short)Word(0x334),(short)Word(0x33a),(short)Word(0x338));
        byte[] flags = Enumerable.Range(0,World.Height*64).Select(index=>Data[0xce3+index*3]).ToArray();
        var positioned = PositionRules.Commit(point,point,World.Width,World.Height,retainedView,flags,Word(0xb4),1,
            allowInheritedView:true,currentRight:Word(0x4dde),currentBottom:Word(0x3cf6));
        Data[0x4d1e]=Data[0x4d1c]; Data[0x4d1f]=Data[0x4d1d];
        ItemStore.Put(Data,0x3d84,(ushort)positioned.View.Left); ItemStore.Put(Data,0x4be8,(ushort)positioned.View.Top);
        if (positioned.RightRecomputed) ItemStore.Put(Data,0x4dde,(ushort)(positioned.View.Left+positioned.View.Width));
        if (positioned.BottomRecomputed) ItemStore.Put(Data,0x3cf6,(ushort)(positioned.View.Top+positioned.View.Height));
    }
    public RecoveredOpeningGame World { get; private set; }
    internal IReadOnlyDictionary<byte, ushort> ObjectHandles => handles;
    internal object? StepCachePayloads => cache.Count == 0 && diskCache.Count == 0 &&
        nextCacheHandle == 0x4000 && nextDiskCacheToken == 1 ? null : new
    {
        memory = cache.ToDictionary(pair => pair.Key.ToString(), pair => Convert.ToHexStringLower(pair.Value)),
        disk = diskCache.ToDictionary(pair => pair.Key.ToString(), pair => Convert.ToHexStringLower(pair.Value)),
        nextCacheHandle,
        nextDiskCacheToken
    };
    internal void RestoreStepCachePayloads(IReadOnlyDictionary<byte, byte[]> memoryCaches,
        IReadOnlyDictionary<ushort, byte[]> diskCaches, ushort restoredNextCacheHandle = 0x4000,
        ushort restoredNextDiskCacheToken = 1)
    {
        if (restoredNextCacheHandle < 0x4000 || (restoredNextCacheHandle & 1) != 0 || restoredNextDiskCacheToken == 0)
            throw new InvalidDataException("Invalid level-cache allocator cursor.");
        foreach (var (level, payload) in memoryCaches) cache.Add(level, payload);
        foreach (var (token, payload) in diskCaches) diskCache.Add(token, payload);
        nextCacheHandle = restoredNextCacheHandle;
        nextDiskCacheToken = restoredNextDiskCacheToken;
    }
    readonly Func<DateTime> readLocalClock;
    readonly Func<int>? readAnimationClock;
    int AnimationClock()
    {
        if (readAnimationClock is not null) return readAnimationClock();
        var now = readLocalClock();
        return ((now.Hour * 60 + now.Minute) * 60 + now.Second) * 100 + now.Millisecond / 10;
    }
    readonly Action<ushort, ushort>? presentStory;
    readonly List<(ushort Count, ushort Page)> pendingStoryPages = [];
    internal IReadOnlyList<(ushort Count, ushort Page)> PendingStoryPages => pendingStoryPages;
    readonly Action<ushort, ushort, Action>? presentAcknowledgement;
    readonly Action<ushort>? beginTargetSpell;
    readonly Action<ushort, Action>? beginItemSelection;
    readonly Action<ushort>? dispatchQueuedMovement;
    readonly Action? finishQueuedInput;
    readonly Action? clearTargetView;
    readonly Action? finishInventoryHost;
    readonly Action? destroyInventoryHost;
    readonly StartupTimeZone startupTimeZone;
    readonly Action<MapPosition>? invalidateTile;
    readonly Action? invalidateMap;
    readonly Action? beforeRangedAnimation;
    SemanticPaintHost? paintHost;
    internal SemanticPaintHost PaintHost => paintHost ??= new SemanticPaintHost(()=>World,items,image);

    public LevelWorld(RecoveredOpeningGame world, ItemStore items, NeImage image, IReadOnlyDictionary<byte, ushort>? objectHandles = null,
        Func<DateTime>? readLocalClock = null, Action<ushort, ushort>? presentStory = null, StartupTimeZone? startupTimeZone = null,
        Action<ushort, ushort>? presentMessageBox = null, Action<ushort>? beginTargetSpell = null,
        Action<ushort>? dispatchQueuedMovement = null, Func<int>? readAnimationClock = null, Action? finishInventoryHost = null, Action<MapPosition>? invalidateTile = null, Action? invalidateMap = null, Action? beforeRangedAnimation = null, Action? destroyInventoryHost = null, Action? finishQueuedInput = null, Action? clearTargetView = null, Action<ushort, ushort, Action>? presentAcknowledgement = null, Action<ushort, Action>? beginItemSelection = null)
    {
        World = world; this.items = items; this.image = image; this.readLocalClock = readLocalClock ?? (() => DateTime.Now); this.presentStory = presentStory;
        this.startupTimeZone = startupTimeZone ?? StartupClockRules.CompiledDefault; this.beginTargetSpell = beginTargetSpell; this.beginItemSelection = beginItemSelection;
        this.presentAcknowledgement = presentAcknowledgement;
        this.dispatchQueuedMovement = dispatchQueuedMovement; this.finishQueuedInput = finishQueuedInput; this.clearTargetView = clearTargetView;
        this.readAnimationClock = readAnimationClock; this.finishInventoryHost = finishInventoryHost;
        this.destroyInventoryHost = destroyInventoryHost;
        this.invalidateTile=invalidateTile; this.invalidateMap=invalidateMap; this.beforeRangedAnimation=beforeRangedAnimation;
        handles = objectHandles?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? world.MapObjects.Keys.ToDictionary(index => index, index => (ushort)(0x6000 + world.Player.Items.Count * 2 + (index - 1) * 2));
        ushort freeObject = Word(0x4960);
        WriteObjectTable();
        ItemStore.Put(Data, 0x4960, freeObject);
    }
    // Native1050:0694 dispatches metadata type2 to0a3a; 0a3a selects the fixed room table on level20.
    internal bool IsProcedural(ushort level) => Word(0x3d86 + level * 36) == 2;
    internal bool IsFixedCampaignDungeon(ushort level) => Word(0x3d86 + level * 36) is 0 or 1 or 4 or 5 or 6 or 7;
    internal bool IsBurnedTown(ushort level) => Word(0x3d86 + level * 36) == 7;
    internal bool IsSupportedDungeon(ushort level) => IsProcedural(level);
    void WriteObjectTable()
    {
        Data.AsSpan(0x4960, 512).Clear();
        foreach (var pair in handles) ItemStore.Put(Data, 0x4960 + pair.Key * 2, pair.Value);
    }
    internal ushort FreeObjectHandle => Word(0x4960);
    internal byte[] FreeObjectRecord => freeObjectRecord;
    internal void RestoreFreeObjectRecord(byte[] record)
    {
        if (record.Length != 8) throw new InvalidDataException("Expected an eight-byte cached map object.");
        freeObjectRecord = record.ToArray();
    }
    internal (byte[] Storage, int Offset) MerchantContentsDestination()
    {
        byte index = Data[0xce4 + (Data[0x4d1c] * 64 + Data[0x4d1d]) * 3];
        ushort handle = Word(0x4960 + index * 2);
        if (handle == 0)
        {
            ushort offset = unchecked((ushort)(Word(0) + 2));
            if (offset == ushort.MaxValue)
                throw new NotSupportedException("Native1088:0ab6 merchant contents alias crosses the retained DS arena and requires adjacent-segment storage."); // recovery-guard: e1-town-merchant-dispatch
            return (Data, offset);
        }
        // Active map records are owned by World; cache restoration removes them from ItemStore.
        foreach (var pair in handles)
            if (pair.Value == handle && World.MapObjects.TryGetValue(pair.Key, out byte[]? active)) return (active, 2);
        if (handle == FreeObjectHandle) return (freeObjectRecord, 2);
        if (items.Records.TryGetValue(handle, out byte[]? retained) && retained.Length >= 4) return (retained, 2);
        throw new NotSupportedException("Native1088:0ab6 merchant contents handle has no resolved logical record storage."); // recovery-guard: e1-town-merchant-dispatch
    }
    byte[] TakeFreeObject(out ushort handle)
    {
        handle = Word(0x4960);
        if (handle == 0) { handle = items.ReserveHandle(); return new byte[8]; }
        ItemStore.Put(Data, 0x4960, 0);
        byte[] record = freeObjectRecord; freeObjectRecord = new byte[8]; return record;
    }
    // Native1050:09c4 through companion detachment, before0494 owns the destination transition.
    internal ushort DetachStairCompanion(bool up) => ScanStairCompanion(up, detach: true).Actor;
    internal uint? PreviewStairRegenerationClock(bool up) => ScanStairCompanion(up, detach: false).Clock;
    (ushort Actor, uint? Clock) ScanStairCompanion(bool up, bool detach)
    {
        byte[] species = image.Data(image.Segments[18]);
        bool HasLocalEffect(ushort actor)
        {
            if (Word(0x4de0) != 0 && Word(0x4de4) == actor) return true;
            ushort handle = Word(0x4154);
            if (handle == 0) return false;
            byte[] pending = items.Record(handle); int count = ItemStore.Word(pending, 0);
            if (pending.Length < 4 + count * 10) throw new InvalidDataException("Truncated local effect queue.");
            for (int i = 0; i < count; i++)
                if (ItemStore.Word(pending, 8 + i * 10) == actor) return true;
            return false;
        }
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        ushort? high = null;
        ushort lastIndex = 0;
        for (ushort direction = 1; direction <= 8; direction++)
        {
            var point = MovementRules.GetDestination(direction, origin)!.Value;
            int cell = unchecked((ushort)(0xce4 + (point.Y * 64 + point.X) * 3));
            byte index = Data[cell];
            lastIndex = index;
            if (index == 0) continue;
            high = Word(0x4960 + index * 2);
            byte[] obj = World.MapObjects[index]; ushort actor = ItemStore.Word(obj, 0);
            if (actor == 0) continue;
            byte[] entity = items.Record(actor);
            if ((entity[11] & 2) != 0 || HasLocalEffect(actor) ||
                (ItemStore.Word(species, 0xc9 + entity[1] * 18) & (up ? 8 : 16)) == 0) continue;
            if (detach)
            {
                ItemStore.Put(obj, 0, 0);
                if (RemoveIfEmpty(index)) Data[cell] = 0;
                items.UnregisterEntity(actor);
            }
            return (actor, high is ushort known ? ((uint)known << 16) | actor : null);
        }
        return (0, high is ushort last ? ((uint)last << 16) | lastIndex : null);
    }
    internal void SpawnCreature()
    {
        var objects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        uint random = ItemStore.Read32(Data, 0x4eb2);
        DungeonCreaturePopulationBuilder.Populate(image, Data, items, objects, handles, ref random, 1, AppendMessage, invalidateTile);
        World = World with { MapObjects = objects };
    }
    internal void PlaceStairCompanion(ushort actor, MapPosition point)
    {
        var objects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        EntityPlacementBuilder.PlaceUnpositioned(Data, items, objects, handles, actor, point,
            image.Data(image.Segments[18]).AsSpan(0x627, 49), allowNativeCollision: true);
        items.Record(actor)[11] |= 4;
        items.RegisterEntity(actor);
        World = World with { MapObjects = objects };
    }
    public bool RemoveIfEmpty(byte index)
    {
        var obj = World.MapObjects[index]; ushort contents = ItemStore.Word(obj, 2);
        var state = new MapObjectRecord(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6),
            contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
        if (!state.IsDiscardable) return false;
        if (contents != 0) items.FreeInventory(contents);
        ushort handle = handles[index]; handles.Remove(index); ItemStore.Put(Data, 0x4960 + index * 2, 0);
        if (Word(0x4960) == 0) { ItemStore.Put(Data, 0x4960, handle); freeObjectRecord = new byte[8]; }
        else items.ObserveExternalFree(handle);
        World = World with { MapObjects = World.MapObjects.Where(pair => pair.Key != index).ToDictionary(pair => pair.Key, pair => pair.Value) };
        return true;
    }
    internal void ApplyPoisonDamage(ushort amount)
    {
        short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)Word(0x4918 + i * 2))).ToArray();
        short resistance = AttackClassificationRules.MappedResistance(5, mapping, resistances) ?? 0;
        var damage = CombatRules.ApplyTimedDamage32(unchecked((short)Word(0x4cfc)), amount, resistance);
        ItemStore.Put(Data, 0x4cfc, unchecked((ushort)damage.Remaining));
        if (damage.DeathRequested)
        {
            string reason = DeathTextRecovery.ReadReason(image, 0x27d);
            byte[] reasonBytes = System.Text.Encoding.Latin1.GetBytes(reason + "\0");
            if (reasonBytes.Length > 80) throw new InvalidDataException("Poison damage death reason exceeds the native buffer.");
            Data[0x4eb6] = 4; reasonBytes.CopyTo(Data, 0x4d8e);
        }
    }
    internal string[] DrinkFromFountain(Action? animateHealing = null)
    {
        int cell = 0xce2 + (Data[0x4d1c] * 64 + Data[0x4d1d]) * 3;
        byte category = image.Data(image.Segments[20])[0x10f + Data[cell] * 4];
        if (category is not (5 or 9)) return [];
        byte index = Data[cell + 2]; byte[]? obj = null;
        if (index != 0 && !World.MapObjects.TryGetValue(index, out obj))
            throw new InvalidDataException("Fountain map-object index is unresolved.");
        byte subtype = obj is null ? (byte)0 : (byte)(obj[4] & 0x7f);
        int table = category == 5 ? 0x2428 : 0x2335;
        byte[] code = image.Data(image.Segments[17]); int entry = table + subtype * 9;
        if (entry + 9 > code.Length) throw new InvalidDataException("Fountain effect table entry exceeds its original code segment.");
        ReadOnlySpan<byte> effect = code.AsSpan(entry, 9);
        if (FountainDrinkRules.IsProgressionCallback(category, obj, effect) && ItemStore.Word(effect, 0) == 103)
        {
            AwardExperienceToNextLevel(() =>
            {
                uint completionRandom = ItemStore.Read32(Data, 0x4eb2);
                ApplyFountainDepletion(category, cell, index, obj, code.AsSpan(entry, 9), ref completionRandom);
            });
            return [];
        }
        if (Word(0xb6) != 0 && Data[0x4eb6] == 1 &&
            (FountainDrinkRules.IsHealing(category, obj, effect) || FountainDrinkRules.IsPoisonCure(category, obj, effect)))
            animateHealing?.Invoke(); // Legacy body captures omit2470; public session supplies its gameplay RNG.
        uint random = ItemStore.Read32(Data, 0x4eb2);
        bool runeOfReturn = FountainDrinkRules.IsRuneOfReturn(category, obj, effect);
        bool speedIncrease = FountainDrinkRules.IsSpeedIncrease(category, obj, effect);
        bool fastnessIncrease = FountainDrinkRules.IsFastnessIncrease(category, obj, effect);
        bool curePoison = FountainDrinkRules.IsPoisonCure(category, obj, effect);
        bool clairvoyance = FountainDrinkRules.IsClairvoyance(category, obj, effect);
        bool summonThief = FountainDrinkRules.IsThiefSummon(category, obj, effect);
        bool type32Damage = FountainDrinkRules.IsType32Damage(category, obj, effect);
        bool revealTraps = FountainDrinkRules.IsTrapReveal(category, obj, effect);
        bool detectMonsters = FountainDrinkRules.IsMonsterDetection(category, obj, effect);
        string[]? callbackMessages = FountainDrinkRules.IsAttributeChange(category, obj, effect)
            ? PlayerAttributeEffects.Apply(Data, image, ItemStore.Word(effect, 0) - 4,
                unchecked((short)ItemStore.Word(effect, 2)), ItemStore.Word(effect, 4), items) : null;
        if (FountainDrinkRules.IsProgressionCallback(category, obj, effect))
        {
            var notices = new List<string>();
            if (ItemStore.Word(effect, 0) == 104) WorldEffectQueue.LearnSpell(Data, image, ItemStore.Word(effect, 2), notices.Add);
            else foreach (ushort level in ExperienceRules.DrainLifeExperienceToThreshold(Data))
                notices.Add(ProgressionTextRecovery.ReadLifeDrainLevelLoss(image, level));
            callbackMessages = notices.ToArray();
            random = ItemStore.Read32(Data, 0x4eb2);
        }
        ushort runeMessage = 0;
        string? speedMessage = speedIncrease ? ApplySpeedPotion() : null;
        if (fastnessIncrease)
        {
            PlayerExpiryQueue.InsertFastness(Data, items);
            speedMessage = PlayerExpiryQueue.ApplySpeedChange(Data, image, new TimedEffect(0, 64, 50, 0, 0), fastness: true);
        }
        if (runeOfReturn) runeMessage = ApplyRuneOfReturnEffect(ref random);
        if (detectMonsters) PlayerExpiryQueue.RequireSupported(Data, items, canSelectItems: CanSelectEffectItems, canPauseExperience: true);
        if (type32Damage)
            ApplyPoisonDamage(ItemStore.Word(effect, 2));
        string? noSafeSummonMessage = null;
        if (summonThief)
        {
            MapPosition? point = FindFountainSummonPoint(ref random);
            if (point is MapPosition spawn)
            {
                SpawnFountainThief(spawn, ref random);
            }
            else noSafeSummonMessage = OriginalTextRecovery.Read(image, 0x1ea);
        }
        if (curePoison)
        {
            TimedDamageQueue.RequireSupported(Data, items, canSelectItems: CanSelectEffectItems);
            TimedDamageQueue.RemoveType(Data, items, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32);
            TimedDamageQueue.RemoveType(Data, items, TimedDamageQueue.FastPointer, TimedDamageQueue.Damage32);
        }
        if (FountainDrinkRules.IsObjectReveal(category, obj, effect)) RevealObjects();
        if (revealTraps)
        {
            RevealTraps();
            random = ItemStore.Read32(Data, 0x4eb2);
        }
        string? monsterMessage = detectMonsters ? ApplyDetectMonsters(15) : null;
        if (clairvoyance) BeginClairvoyanceTarget();
        var result = ApplyFountainDepletion(category, cell, index, obj, effect, ref random);
        if (!result.Applied) return result.MessageId == 0 ? [] : [OriginalTextRecovery.Read(image, result.MessageId)];
        if (result.CurePoison)
            return [OriginalTextRecovery.Read(image, result.MessageId)];
        if (speedIncrease || fastnessIncrease) return [speedMessage!];
        if (runeOfReturn) return [OriginalTextRecovery.Read(image, runeMessage)];
        if (result.MessageId != 0) return [OriginalTextRecovery.Read(image, result.MessageId)];
        if (detectMonsters) return monsterMessage is null ? [] : [monsterMessage];
        if (type32Damage) return [];
        if (callbackMessages is not null) return callbackMessages;
        if (summonThief) return noSafeSummonMessage is null ? [] : [noSafeSummonMessage];
        string template = OriginalTextRecovery.Read(image, 0x69);
        if (template != "You feel %i!") throw new InvalidDataException("Unsupported original fountain-healing message template.");
        return [template.Replace("%i", OriginalTextRecovery.Read(image, 0x383), StringComparison.Ordinal)];
    }
    FountainDrinkResult ApplyFountainDepletion(byte category, int cell, byte index, byte[]? obj, ReadOnlySpan<byte> effect, ref uint random)
    {
        var result = FountainDrinkRules.Apply(category, Data, obj, effect, ref random);
        if (!result.Applied) return result;
        ItemStore.Put32(Data, 0x4eb2, random);
        if (result.TryRemove && RemoveIfEmpty(index))
        {
            Data[cell + 1] &= 0xfe;
            Data[cell + 2] = 0;
        }
        return result;
    }
    MapPosition? FindFountainSummonPoint(ref uint random)
    {
        byte[] graphics = image.Data(image.Segments[20]);
        var player = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        bool Safe(MapPosition point)
        {
            int offset = FountainCellOffset(point);
            byte terrain = Data[offset], index = Data[unchecked((ushort)(offset + 2))];
            if (!TerrainRules.CanEnter(1, terrain, graphics[0x10e + terrain * 4], Data[0x4037 + terrain], index)) return false;
            if (index != 0)
            {
                if (!World.MapObjects.TryGetValue(index, out var obj)) throw new InvalidDataException("Fountain summon map-object index is unresolved.");
                if (ItemStore.Word(obj, 0) != 0) return false;
            }
            if (point == player) return false;
            if (point.X < 0 || point.X >= World.Width || point.Y < 0 || point.Y >= World.Height)
                throw new NotSupportedException("The native fountain summon selected a cell outside the logical map."); // recovery-guard: e1-effect-124
            return true;
        }

        for (ushort direction = 1; direction <= 8; direction++)
        {
            MapPosition point = MovementRules.GetDestination(direction, player)!.Value;
            if (Safe(point)) return point;
        }
        var row = OriginalRandomRules.Next(random, (ushort)World.Height); random = row.State;
        var column = OriginalRandomRules.Next(random, (ushort)World.Width); random = column.State;
        int x = column.Value, y = row.Value;
        for (int scanned = 0; scanned < World.Width * World.Height; scanned++)
        {
            var point = new MapPosition((short)x, (short)y);
            if (Safe(point)) return point;
            if (++x == World.Width) { x = 0; if (++y == World.Height) y = 0; }
        }
        return null;
    }
    ushort CreateCreature(byte[] template, ushort group, ushort depth, ref uint random)
    {
        byte[] itemDefinitions = ItemDataRecovery.ReadBuilderSegment(image);
        var itemFactory = new GeneratedItemFactory(items, image, Data, AppendMessage);
        ushort actor = EntityCreationRules.Create(template, group, depth, Word(0x4c60), Word(0xa8),
            ItemStore.Read32(Data, 0x3cfa), itemDefinitions, ref random, items.Allocate, items.CreateContainer,
            (container, child) => items.Append(container, child, false), items.Free, itemFactory.Create,
            (ref uint state) => ThiefInventoryFactory.Create(items, itemDefinitions, ref state),
            allowUnmappedSummonGroup: true);
        return actor;
    }
    void SpawnSummonedCreature(MapPosition point, byte[] template, ushort group, ushort depth, ref uint random)
    {
        ushort actor = CreateCreature(template, group, depth, ref random);
        if (actor == 0) return;
        items.Record(actor)[10] |= 1;
        items.Record(actor)[22] = 255;
        byte[] graphics = image.Data(image.Segments[20]);
        byte[] definitions = Enumerable.Range(0, 256).Select(index => graphics[0x10e + index * 4]).ToArray();
        RelocateEntity(actor, null, point, definitions);
        items.RegisterEntity(actor);
    }
    void SpawnFountainThief(MapPosition point, ref uint random)
    {
        var templates = EntityDataRecovery.ReadTemplates(image);
        ushort depth = Word(0x3d88 + Word(0x96) * 36);
        SpawnSummonedCreature(point, templates[0], 0, depth, ref random);
    }
    internal string? SummonCreatureEffect(TimedEffect effect)
    {
        uint random = ItemStore.Read32(Data, 0x4eb2);
        MapPosition? point = FindFountainSummonPoint(ref random);
        if (point is not MapPosition spawn)
        {
            ItemStore.Put32(Data, 0x4eb2, random);
            return OriginalTextRecovery.Read(image, 0x1ea);
        }
        byte[] definitions = EntityDataRecovery.ReadSelectionSegment(image);
        ushort level = Word(0x96), depth = Word(0x3d88 + level * 36);
        ushort selectorSpecies = effect.Type == 0x7d ? ushort.MaxValue : effect.Arg0;
        ushort selectorGroup = effect.Type == 0x7d ? (ushort)9 : effect.Parameter;
        var selection = EntitySpeciesSelectionRules.SelectForSummon(selectorSpecies, selectorGroup, depth,
            definitions, image.Data(image.Segments[18]), ref random);
        if (!EntityDataRecovery.ReadTemplates(image).TryGetValue((byte)selection.Species, out byte[]? template))
        {
            ItemStore.Put32(Data, 0x4eb2, random);
            return null;
        }
        SpawnSummonedCreature(spawn, template, selection.Group, depth, ref random);
        ItemStore.Put32(Data, 0x4eb2, random);
        return null;
    }
    static int FountainCellOffset(MapPosition point)
    {
        ushort cell = unchecked((ushort)(point.Y * 64 + point.X));
        return unchecked((ushort)(0xce2 + cell * 3));
    }
    internal void ReleaseCursorCaptureIfActive()
    {
        if (Word(0x98) == 1) ItemStore.Put(Data, 0x98, 0);
    }
    bool LevitationAvoidsTrap(byte kind) => unchecked((short)Word(0x492e)) > 0 && image.Data(image.Segments[17])[0x18f8 + kind] == 0;
    internal bool SupportsTrap(byte index, MapPosition destination)
    {
        int cell = TrapCell(destination);
        if (index == 0 || !World.MapObjects.TryGetValue(index, out var trap) || Data[cell + 2] != index) return false;
        byte kind = (byte)(trap[4] & 0x7f);
        // Native1088:0b70 dispatches category11 events; the committed tile byte can differ from34 by this recheck.
        if (image.Data(image.Segments[20])[0x10f + Data[cell] * 4] != 11) return false;
        if (LevitationAvoidsTrap(kind)) return true;
        // Native0c66..0c6c uses the common return for0 and24..127;23 owns summon callees.
        if (kind == 23) return false; // recovery-guard: e1-calendar
        if (kind == 22) return CanEnter(unchecked((ushort)(Word(0x96) + 1)), 4);
        if (kind is 14 or 18)
        {
            try { PlayerExpiryQueue.RequireSupported(Data, items, canSelectItems: CanSelectEffectItems, canPauseExperience: true); }
            catch (Exception error) when (error is NotSupportedException or InvalidDataException) { return false; }
        }
        if (kind == 13)
        {
            try { TimedDamageQueue.RequireSupported(Data, items, canSelectItems: CanSelectEffectItems); }
            catch (Exception error) when (error is NotSupportedException or InvalidDataException) { return false; }
        }
        if (kind == 11)
        {
            uint trapdoorRandom = ItemStore.Read32(Data, 0x4eb2);
            return TryTrapdoorDestination(Word(0x96), ref trapdoorRandom, out ushort destinationLevel, OriginalRandomRules.Preview) && CanEnterPlayerRoute(destinationLevel, ushort.MaxValue);
        }
        if (kind == 4 && ItemStore.Read32(items.Record(World.Player.InventoryHandle), 0x14) == 0) return false;
        if (kind != 3) return true;
        for (int offset = 0; offset < World.Height * 192; offset += 3)
            if (Data[0xce2 + offset] is 1 or 2) return true;
        return false;
    }
    internal void RequirePlayerTrapDestination(byte index, MapPosition destination)
    {
        if (index == 0 || !World.MapObjects.TryGetValue(index, out var trap) || (trap[4] & 0x7f) != 11) return;
        if (LevitationAvoidsTrap(11)) return;
        uint random = ItemStore.Read32(Data, 0x4eb2);
        if (TryTrapdoorDestination(Word(0x96), ref random, out ushort level, OriginalRandomRules.Preview)) RequirePlayerRoute(level, ushort.MaxValue);
    }
    internal string[] TriggerTrap(byte index)
    {
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        if (!SupportsTrap(index, origin)) throw new NotSupportedException("Trap dispatch 1088:0b70 needs its effect, storage or destination operation recovered."); // recovery-guard: e1-calendar
        byte[] trap = World.MapObjects[index]; byte kind = (byte)(trap[4] & 0x7f); int cell = TrapCell(origin);
        // Native1088:0bc4 uses signed levitation and returns before mutation.
        if (LevitationAvoidsTrap(kind)) return [];
        byte[] code = image.Data(image.Segments[17]);
        uint random = ItemStore.Read32(Data, 0x4eb2); bool hidden = (Data[cell + 1] & 0x10) != 0;
        ItemStore.Put(Data, 0x330, 0);
        ReleaseCursorCaptureIfActive();
        if (paintHost?.IsConfigured == true) paintHost.Paint();
        Data[cell + 1] &= 0xef;
        int damage = 0; ushort messageId = 0, extraId = 0, directMessageId = 0, followupMessageId = 0; bool resistanceWarning = false, removeTrap = false;
        var messages = new List<string>(4);
        switch (kind)
        {
            default:
                // Native1088:0c6c ->18d5 skips damage/message/removal epilogues after the common prelude.
                return [];
            case 1:
                if (hidden) { messageId = 0x227; damage = Roll(6) + 1; trap[4] |= 0x80; }
                else if (unchecked((uint)(120 - Data[0x4cef])) < (uint)Roll(400)) messageId = 0x2c8;
                else { messageId = 0x2c9; damage = Roll(6) + 1; }
                if (damage != 0) ReduceByResistance();
                break;
            case 2:
                trap[4] |= 0x80; extraId = 0x22a;
                if (Roll(160) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(6) + 1; ReduceByResistance(); }
                break;
            case 3:
                trap[4] |= 0x80;
                if (!TryTrapDestination(origin, ref random, out var destination))
                    throw new NotSupportedException("This teleport trap has no native floor destination.");
                CommitTrapTeleport(origin, destination);
                messageId = 0x255;
                break;
            case 4:
                trap[4] |= 0x80; messageId = 0x22c;
                byte[] player = items.Record(World.Player.InventoryHandle);
                uint capacity = ItemStore.Read32(player, 0x14);
                if (capacity == 0) throw new InvalidDataException("Native trap 4 divides by the player's carry capacity.");
                damage = unchecked((int)((ulong)Roll(4) + (ulong)ItemStore.Read32(player, 0xc) * 8 / capacity));
                break;
            case 5:
                extraId = 0x22b;
                if (Roll(100) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(10) + 1; ReduceByResistance(); }
                trap[4] &= 0x80;
                Data[cell] = Data[cell] switch { 34 => (byte)35, 61 => (byte)62, _ => (byte)0xa2 };
                Data[cell + 1] &= 0xfe;
                break;
            case 6:
                trap[4] |= 0x80; extraId = 0x22f;
                if (Roll(140) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(4) + 1; }
                break;
            case 7:
                trap[4] |= 0x80; extraId = 0x229;
                if (Roll(160) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(10) + 1; ReduceByResistance(); }
                break;
            case 8:
                trap[4] |= 0x80; messageId = 0x228;
                if (IsImmune(1)) resistanceWarning = true; else damage = Roll(10) + 1;
                short physicalResistance = unchecked((short)Word(0x4918));
                if (physicalResistance != 0)
                {
                    resistanceWarning = true;
                    damage >>= (byte)physicalResistance & 0x1f;
                }
                trap[4] &= 0x80;
                Data[cell] = Data[cell] == 0x22 ? (byte)0x24 : (byte)0x3f;
                Data[cell + 1] &= 0xfe;
                removeTrap = true;
                break;
            case 9:
                trap[4] |= 0x80; messageId = 0x22e;
                if (IsImmune(3)) resistanceWarning = true; else damage = Roll(10);
                break;
            case 10:
                trap[4] |= 0x80; messageId = 0x230; damage = Roll(10) + 1;
                short resistance492c = unchecked((short)Word(0x492c));
                if (resistance492c != 0)
                {
                    resistanceWarning = true;
                    damage >>= (byte)resistance492c & 0x1f;
                }
                trap[4] &= 0x80;
                Data[cell] = Data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
                Data[cell + 1] &= 0xfe;
                removeTrap = true;
                break;
            case 11:
                trap[4] |= 0x80;
                if (!TryTrapdoorDestination(Word(0x96), ref random, out ushort level) || !CanEnterPlayerRoute(level, ushort.MaxValue))
                    throw new NotSupportedException("This trapdoor destination is not recovered.");
                ItemStore.Put32(Data, 0x4eb2, random);
                Enter(level, ushort.MaxValue);
                AfterEntry(() => AppendMessage(0x233));
                return [];
            case 22:
                trap[4] |= 0x80;
                Enter(unchecked((ushort)(Word(0x96) + 1)), 4);
                AfterEntry(() => AppendMessage(0x233));
                return [];
            case 12:
                trap[4] |= 0x80; messageId = 0x22d; followupMessageId = 0x33c;
                ItemStore.Put(Data, 0x32c, 0x39); ItemStore.Put(Data, 0x32e, 600);
                break;
            case 13:
                trap[4] |= 0x80; messageId = 0x22d;
                ushort levelClock = Word(0x3d88 + Word(0x96) * 36);
                TimedDamageQueue.Insert(Data, items, TimedDamageQueue.SlowPointer,
                    new TimedEffect(unchecked((ushort)(levelClock * 3)), TimedDamageQueue.Damage32, 1, 0, 0));
                break;
            case 15:
            case 16:
            case 17:
                trap[4] |= 0x80; directMessageId = 0x230; messageId = 0x231;
                extraId = kind == 15 ? (ushort)0x172 : kind == 16 ? (ushort)0x175 : (ushort)0x173;
                if (IsImmune(kind == 15 ? (ushort)1 : kind == 16 ? (ushort)4 : (ushort)2)) resistanceWarning = true;
                else damage = Roll(10);
                short pitResistance = unchecked((short)Word(kind == 15 ? 0x4918 : kind == 16 ? 0x491c : 0x491a));
                if (pitResistance != 0)
                {
                    resistanceWarning = true;
                    damage >>= (byte)pitResistance & 0x1f;
                }
                trap[4] &= 0x80;
                Data[cell] = Data[cell] == 0x22 ? (kind == 15 ? (byte)0x24 : (byte)0x25) : (kind == 15 ? (byte)0x3f : (byte)0x40);
                Data[cell + 1] &= 0xfe;
                removeTrap = true;
                break;
            case 19:
                trap[4] |= 0x80; messageId = 0x230;
                damage = Roll(10) + Roll(10);
                ConsumeHazard();
                break;
            case 20:
                trap[4] |= 0x80; messages.Add(OriginalTextRecovery.Read(image, 0x230));
                short mana = unchecked((short)Word(0x4d00));
                if (mana != 0)
                {
                    ushort amount = unchecked((ushort)(Roll(unchecked((ushort)(mana / 2))) + 1));
                    PlayerExpiryQueue.ApplyEquipmentImmediate(Data, image, items, new(12, amount, 0, 0, 0, 0, 1, false), messages.Add);
                }
                ConsumeHazard();
                break;
            case 21:
                trap[4] |= 0x80;
                ushort attribute = (ushort)Roll(4);
                messages.Add(OriginalTextRecovery.Read(image, 0x230));
                ushort loss = (ushort)(Roll(10) + 10);
                PlayerExpiryQueue.ApplyEquipmentImmediate(Data, image, items, new((ushort)(4 + attribute), loss, 2, 0, 0, 0, 1, false), messages.Add);
                messages.Add(FormatTrapMessage(0x28f, (ushort)(0x191 + attribute), 0x33));
                ConsumeHazard();
                break;
            case 14:
            case 18:
                trap[4] |= 0x80; messageId = kind == 14 ? (ushort)0x22d : (ushort)0x230; followupMessageId = 0x2b9;
                ItemStore.Put(Data, 0x4d16, unchecked((ushort)(Word(0x4d16) + 50)));
                PlayerExpiryQueue.InsertFastness(Data, items);
                if (kind == 14) break;
                removeTrap = true;
                trap[4] &= 0x80;
                Data[cell] = Data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
                Data[cell + 1] &= 0xfe;
                break;
        }
        if (directMessageId != 0) messages.Add(OriginalTextRecovery.Read(image, directMessageId));
        if (messageId != 0) messages.Add(extraId == 0 ? OriginalTextRecovery.Read(image, messageId) : FormatTrapMessage(messageId, extraId));
        if (followupMessageId != 0) messages.Add(OriginalTextRecovery.Read(image, followupMessageId));
        if (resistanceWarning) messages.Add(OriginalTextRecovery.Read(image, 0x159));
        if (damage != 0)
        {
            short remaining = unchecked((short)(Word(0x4cfc) - damage));
            ItemStore.Put(Data, 0x4cfc, unchecked((ushort)remaining));
            if (remaining < 1)
            {
                byte[] reason = System.Text.Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, Word(0x444 + kind * 2)) + "\0");
                if (reason.Length > 80) throw new InvalidDataException("Trap death reason exceeds the native buffer.");
                Data[0x4eb6] = 4; reason.CopyTo(Data, 0x4d8e);
            }
        }
        ItemStore.Put32(Data, 0x4eb2, random);
        if (kind == 5 || removeTrap)
        {
            if (RemoveIfEmpty(index)) Data[cell + 2] = 0;
            paintHost?.InvalidateTile(origin);
        }
        return messages.ToArray();

        int Roll(ushort bound)
        {
            var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value;
        }
        void ConsumeHazard()
        {
            trap[4] &= 0x80;
            Data[cell] = Data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
            Data[cell + 1] &= 0xfe;
            removeTrap = true;
        }
        void ReduceByResistance()
        {
            ushort resistance = Word(0x4926);
            if (resistance == 0) return;
            resistanceWarning = true; damage >>= (byte)resistance & 0x1f;
        }
        bool IsImmune(ushort attackType)
        {
            short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
            short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)Word(0x4918 + i * 2))).ToArray();
            return AttackClassificationRules.IsImmune(attackType, AttackClassificationRules.MappedResistance(attackType, mapping, resistances));
        }
    }
    bool TryTrapDestination(MapPosition origin, ref uint random, out MapPosition destination)
    {
        MapPosition? last = null;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            var point = FloorPlacementRules.Find(Data.AsSpan(0xce2, World.Height * 192), World.Width, World.Height, origin, 13,
                index =>
                {
                    var obj = World.MapObjects[index]; ushort contents = ItemStore.Word(obj, 2);
                    return new(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6),
                        contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
                }, ref random);
            if (point is null)
            {
                point = FloorPlacementRules.Find(Data.AsSpan(0xce2, World.Height * 192), World.Width, World.Height, origin, 0,
                    _ => default, ref random);
                destination = point.GetValueOrDefault(); return point.HasValue;
            }
            last = point;
            if (MovementRules.GetDistance(point.Value, origin) > 10) { destination = point.Value; return true; }
        }
        destination = last.GetValueOrDefault(); return last.HasValue;
    }
    internal static bool TryTrapdoorDestination(ushort level, ref uint random, out ushort destination, RandomStepProvider? next = null)
    {
        next ??= OriginalRandomRules.Next;
        ushort offset = 1;
        if (level is not (5 or 19))
        {
            var first = next(random, 2); random = first.State;
            if (first.Value != 0)
            {
                offset = 2;
                if (level is not (4 or 18))
                {
                    var second = next(random, 2); random = second.State;
                    if (second.Value != 0) offset = 3;
                }
            }
        }
        destination = checked((ushort)(level + offset));
        return true;
    }
    // Native1040:0444, called by ordinary movement before reveal, visibility and scheduling.
    internal void CommitOrdinaryPosition(MapPosition origin, MapPosition destination)
    {
        var view = new MapView((short)Word(0x3d84), (short)Word(0x4be8),
            (short)Math.Min((int)Word(0x495e), 64), (short)Math.Min((int)Word(0x4d68), 64),
            (short)Word(0x336), (short)Word(0x334), (short)Word(0x33a), (short)Word(0x338));
        byte[] flags = new byte[World.Height * 64];
        for (int i = 0; i < flags.Length; i++) flags[i] = Data[0xce3 + i * 3];
        var position = PositionRules.Commit(origin, destination, World.Width, World.Height, view, flags,
            Word(0xb4), 0, allowInheritedView: true, currentRight: Word(0x4dde), currentBottom: Word(0x3cf6));
        Data[0x4d1e] = (byte)position.Previous.Y; Data[0x4d1f] = (byte)position.Previous.X;
        Data[0x4d1c] = (byte)position.Current.Y; Data[0x4d1d] = (byte)position.Current.X;
        ItemStore.Put(Data, 0x3d84, (ushort)position.View.Left); ItemStore.Put(Data, 0x4be8, (ushort)position.View.Top);
        if (position.RightRecomputed) ItemStore.Put(Data, 0x4dde, (ushort)(position.View.Left + position.View.Width));
        if (position.BottomRecomputed) ItemStore.Put(Data, 0x3cf6, (ushort)(position.View.Top + position.View.Height));
    }

    void CommitTrapTeleport(MapPosition origin, MapPosition destination)
    {
        byte[] graphics = image.Data(image.Segments[20]);
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        var view = new MapView((short)Word(0x3d84), (short)Word(0x4be8),
            (short)Math.Min((int)Word(0x495e), 64), (short)Math.Min((int)Word(0x4d68), 64),
            (short)Word(0x336), (short)Word(0x334), (short)Word(0x33a), (short)Word(0x338));
        byte[] flags = new byte[World.Height * 64];
        for (int flagIndex = 0; flagIndex < World.Height * 64; flagIndex++) flags[flagIndex] = map[flagIndex * 3 + 1];
        var position = PositionRules.Commit(origin, destination, World.Width, World.Height, view, flags, Word(0xb4), 1,
            allowInheritedView: true, currentRight: Word(0x4dde), currentBottom: Word(0x3cf6));
        VisibilityRules.MarkNearby(map, World.Width, World.Height, destination, Word(0x4d20));
        int cell = (destination.Y * 64 + destination.X) * 3;
        if ((map[cell + 1] & 8) != 0)
        {
            byte[] markers = Enumerable.Range(0, 256).Select(index => graphics[0x10d + index * 4]).ToArray();
            byte[] definitions = Enumerable.Range(0, 256).Select(index => graphics[0x10e + index * 4]).ToArray();
            RoomRevealRules.Reveal(map, World.Width, World.Height, destination, markers, definitions);
        }
        map.CopyTo(Data, 0xce2);
        Data[0x4d1e] = (byte)position.Previous.Y; Data[0x4d1f] = (byte)position.Previous.X;
        Data[0x4d1c] = (byte)position.Current.Y; Data[0x4d1d] = (byte)position.Current.X;
        ItemStore.Put(Data, 0x3d84, (ushort)position.View.Left); ItemStore.Put(Data, 0x4be8, (ushort)position.View.Top);
        if (position.RightRecomputed) ItemStore.Put(Data, 0x4dde, (ushort)(position.View.Left + position.View.Width)); if (position.BottomRecomputed) ItemStore.Put(Data, 0x3cf6, (ushort)(position.View.Top + position.View.Height));
        if (Word(0xb6) != 0) Data[0x4d1a] &= 0xfe;
    }
    static int TrapCell(MapPosition position) => 0xce2 + (position.Y * 64 + position.X) * 3;
    string FormatTrapMessage(ushort outcome, ushort objectId, ushort templateId = 0x2e)
    {
        string template = OriginalTextRecovery.Read(image, templateId);
        if (template != (templateId == 0x2e ? "You are %i by %i!" : "%i %i")) throw new InvalidDataException("Unsupported native trap-message template.");
        int first = template.IndexOf("%i", StringComparison.Ordinal);
        if (first < 0) throw new InvalidDataException("Trap-message template lost its first item.");
        template = template[..first] + OriginalTextRecovery.Read(image, outcome) + template[(first + 2)..];
        int second = template.IndexOf("%i", StringComparison.Ordinal);
        if (second < 0) throw new InvalidDataException("Trap-message template lost its second item.");
        return template[..second] + OriginalTextRecovery.Read(image, objectId) + template[(second + 2)..];
    }
    internal string[] BumpEntity(byte index)
    {
        RequireNoSpellChoice();
        byte[] targetEntity = items.Record(ItemStore.Word(World.MapObjects[index], 0));
        combatMessages = [];
        Action? afterMode3 = null;
        if (Word(0x96) == 20 && targetEntity[1] != 74)
        {
            afterMode3 = PresentLevel20HrungnirPage7;
        }
        return PlayerMeleeActions.Run(World, items, image, index, killed =>
        {
            ushort actor = ItemStore.Word(World.MapObjects[killed], 0); byte[] entity = items.Record(actor);
            if (entity[1] == 74 && entity[0] == 0x10) RunHrungnirInteraction(actor, 2);
            RemoveKilledEntity(killed);
        }, AwardExperience, combatMessages, DropItemAtPlayer, afterMode3);
    }

    void DropItemAtPlayer(ushort item) => PlaceItemAtPlayer(item, true);

    internal bool CanDropInventoryItemAtPlayer()
    {
        int cell = 0xce2 + (Data[0x4d1c] * 64 + Data[0x4d1d]) * 3;
        byte index = Data[cell + 2];
        int handlesNeeded;
        if (index == 0)
        {
            var occupied = new bool[256]; foreach (byte existing in World.MapObjects.Keys) occupied[existing] = true;
            if (MapObjectAllocation.FindFreeSlot(occupied) == 0) return false;
            handlesNeeded = Word(0x4960) == 0 ? 2 : 1;
        }
        else
        {
            if (!World.MapObjects.TryGetValue(index, out byte[]? mapObject)) throw new InvalidDataException("Player floor-object index is unresolved.");
            if (ItemStore.Word(mapObject, 0) != 0) return false;
            ushort floor = ItemStore.Word(mapObject, 2);
            if (floor != 0) { _ = items.Contents(floor); handlesNeeded = 0; }
            else
            {
                var state = new MapObjectRecord(0, 0, mapObject[4], mapObject[5], ItemStore.Word(mapObject, 6));
                if (!state.IsDiscardable) return false;
                handlesNeeded = 1;
            }
        }
        return handlesNeeded == 0 || items.NextHandle <= ushort.MaxValue - 2 * handlesNeeded;
    }

    internal bool DropInventoryItemAtPlayer(ushort item) => PlaceItemAtPlayer(item, false);

    // Original1020:10dc creates the ground owner before quantity selection118c.
    internal ushort PrepareInventoryDropAtPlayer() => PrepareFloorAtPlayer(out _, out _, out _);

    ushort PrepareFloorAtPlayer(out byte index, out bool createdObject, out bool createdFloor)
    {
        int cell = 0xce2 + (Data[0x4d1c] * 64 + Data[0x4d1d]) * 3;
        index = Data[cell + 2];
        createdObject = createdFloor = false;
        if (index == 0)
        {
            var objects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
            var occupied = new bool[256]; foreach (byte existing in objects.Keys) occupied[existing] = true;
            index = MapObjectAllocation.FindFreeSlot(occupied);
            if (index == 0) return 0;
            byte[] record = TakeFreeObject(out ushort handle);
            objects.Add(index, record); handles.Add(index, handle);
            ItemStore.Put(Data, 0x4960 + index * 2, handle); Data[cell + 2] = index;
            World = World with { MapObjects = objects };
            createdObject = true;
        }
        if (!World.MapObjects.TryGetValue(index, out byte[]? mapObject)) throw new InvalidDataException("Player floor-object index is unresolved.");
        ushort floor = ItemStore.Word(mapObject, 2);
        if (floor == 0) { floor = items.CreateContainer(); ItemStore.Put(mapObject, 2, floor); createdFloor = true; }
        return floor;
    }

    bool PlaceItemAtPlayer(ushort item, bool discardOnFailure)
    {
        void Discard()
        {
            if (items.HasSharedInventoryName(item))
                throw new NotSupportedException("Native1040:17f8/1068:0066 shared name-handle disposal and 10b0:2286 subsequent save require native heap ownership recovery."); // recovery-guard: e1-container-transfer
            items.FreeInventory(item);
        }
        ushort floor = PrepareFloorAtPlayer(out byte index, out bool createdObject, out bool createdFloor);
        if (floor == 0) { if (discardOnFailure) Discard(); return false; }
        if (!items.Append(floor, item, !discardOnFailure))
        {
            if (discardOnFailure) Discard();
            else
            {
                if (createdFloor) { items.Free(floor); ItemStore.Put(World.MapObjects[index], 2, 0); }
                if (createdObject)
                {
                    _ = RemoveIfEmpty(index);
                    Data[0xce4 + (Data[0x4d1c] * 64 + Data[0x4d1d]) * 3] = 0;
                }
            }
            return false;
        }
        return true;
    }

    bool HasVisibleHrungnir()
    {
        ushort listHandle = Word(0x4eba); if (listHandle == 0) return false;
        byte[] list = items.Record(listHandle), graphics = image.Data(image.Segments[20]);
        var player = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        for (int i = 0; i < ItemStore.Word(list, 0); i++)
        {
            byte[] entity = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (entity[1] == 74 && VisibilityRules.HasLineOfSight(new(entity[23], entity[22]), player,
                p => (graphics[0x10e + Data[0xce2 + (p.Y * 64 + p.X) * 3] * 4] & 64) == 0)) return true;
        }
        return false;
    }

    void PresentLevel20HrungnirPage7()
    {
        if (Word(0x96) != 20 || Data[0x4d35] != 0 || !HasVisibleHrungnir()) return;
        PresentHrungnirStoryPage(7);
    }
    void PresentHrungnirStoryPage(ushort page)
    {
        Data[0x4d2e + page] = 1;
        if (presentStory is null) pendingStoryPages.Add((2, page)); else presentStory(2, page);
    }
    internal string[] BumpAndAdvance(byte index)
    {
        RequireNoSpellChoice();
        if (Word(0x330) != 0) { ItemStore.Put(Data, 0x330, 0); return []; }
        // The map cell, rather than its object index, must be reread after creatures move.
        int cell = Enumerable.Range(0, World.Height * 64).Select(i => 0xce2 + i * 3).Single(offset => Data[offset + 2] == index);
        ushort elapsed = ActionCostRules.ScaleRatio(50, Word(0x4d16), Word(0x4d14));
        WorldScheduler.RequireSupported(this, items);
        ushort actor = ItemStore.Word(World.MapObjects[index], 0); byte[] entity = items.Record(actor);
        if (entity[1] == 74 && entity[0] == 0x10 && (entity[10] & 0x80) == 0) RunHrungnirInteraction(actor, 3);
        BumpEntity(index);
        void Cleanup()
        {
            // Native1040:0234 rereads the original target cell only after022f returns.
            byte current = Data[cell + 2];
            if (current != 0 && ItemStore.Word(World.MapObjects[current], 0) == 0 && RemoveIfEmpty(current)) Data[cell + 2] = 0;
            if (!runningInput && deferredQueuedInputDepth == 0) FinishItemCommandInput();
        }
        void Finish()
        {
            AdvanceItemCommand(elapsed, finishInput: false);
            if (schedulerContinuation is not null) finishActionAfterScheduler = _ => Cleanup();
            else Cleanup();
        }
        if (HasEffectSelector) AfterEffectSelector(Finish);
        else if (HasSpellChoice) finishEncounter = Finish;
        else Finish();
        return combatMessages.ToArray();
    }

    internal void ApplyMagicArrow(MapPosition target)
    {
        RequireNoSpellChoice(); combatMessages = [];
        MagicArrowActions.Prepare(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, combatMessages, ProjectileFirstHostility).Apply();
    }
    internal void ApplyFireBolt(MapPosition target)
    {
        RequireNoSpellChoice(); combatMessages = [];
        MagicArrowActions.PrepareFireBolt(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, combatMessages, ProjectileFirstHostility).Apply();
    }
    internal void ApplyLightningBolt(MapPosition target)
    {
        RequireNoSpellChoice(); combatMessages = [];
        MagicArrowActions.PrepareLightningBolt(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, combatMessages, ProjectileFirstHostility).Apply();
    }
    internal void ApplyColdBall(MapPosition target)
    {
        RequireNoSpellChoice(); combatMessages = [];
        MagicArrowActions.PrepareColdBall(World, items, image, target, RemoveProjectileKilledEntity, RemoveColdBallSplashEntity, AwardExperience, combatMessages, ProjectileFirstHostility).Apply();
    }

    bool RemoveColdBallSplashEntity(byte index)
    {
        RemoveProjectileKilledEntity(index);
        return RemoveIfEmpty(index);
    }

    internal bool TakeFloorItemToFreeHand()
    {
        RequireNoSpellChoice();
        var messages = FloorPickupActions.TakeToFreeHand(this, items, image, out bool succeeded);
        combatMessages = messages.ToList(); return succeeded;
    }

    internal string[] PickupFloor()
    {
        RequireNoSpellChoice();
        var messages = FloorPickupActions.Run(this, items, image); combatMessages = messages.ToList(); return messages;
    }

    // The presentation callback must consume the original gated animation batches and publish its RNG state.
    internal bool CastHealingSpell(bool continueOverdraw, Action animate)
        => BeginHealingSpell(continueOverdraw, finish => { animate(); finish(); });

    internal bool BeginHealingSpell(bool continueOverdraw, Action<Action> animate) => BeginHealingSpell(0, continueOverdraw, animate);
    internal bool BeginHealingSpell(int index, bool continueOverdraw, Action<Action> animate)
    {
        if (index is not (0 or 14 or 27 or 30)) throw new NotSupportedException("This healing spell has not been recovered."); // recovery-guard: e1-spell-dispatch
        return BeginImmediateSpell(index, continueOverdraw, animate);
    }
    internal bool BeginShieldSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(5, continueOverdraw, animate);
    internal bool BeginDetectSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(1, continueOverdraw, animate);
    internal bool BeginDetectMonstersSpell(bool continueOverdraw) => BeginImmediateSpell(8, continueOverdraw, null);
    internal bool BeginDetectTrapsSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(9, continueOverdraw, animate);
    internal bool BeginLevitationSpell(bool continueOverdraw) => BeginImmediateSpell(11, continueOverdraw, null);
    internal bool BeginNeutralizePoisonSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(12, continueOverdraw, animate);
    internal bool BeginCreateTrapsSpell(bool continueOverdraw)
    {
        RequireCreateTraps();
        return BeginImmediateSpell(32, continueOverdraw, null);
    }
    void RequireCreateTraps()
    {
        if (Word(0x3d86 + Word(0x96) * 36) == 2 && World.MapObjects.Count == 255)
            foreach (var (dx, dy) in new (int X, int Y)[] { (0,-1), (1,-1), (1,0), (1,1), (0,1), (-1,1), (-1,0), (-1,-1) })
            {
                ushort cell = unchecked((ushort)(0xce2 + ((Data[0x4d1c] + dy) * 64 + Data[0x4d1d] + dx) * 3));
                if (Data[unchecked((ushort)(cell + 2))] == 0 && Data[cell] is 1 or 2)
                    throw new NotSupportedException("Create Traps initial full object table depends on unrecovered native stack provenance."); // recovery-guard: e1-spell-dispatch
            }
    }
    internal string ApplyCreateTrapsItem()
    {
        combatMessages = [];
        RequireCreateTraps(); CreateAdjacentTraps();
        string message = string.Join("\r\n", combatMessages); combatMessages = []; return message;
    }
    void CreateAdjacentTraps(Action<string>? emit = null)
    {
        ushort area = Word(0x96);
        if (Word(0x3d86 + area * 36) != 2)
        {
            (emit ?? combatMessages.Add)("You feel " + OriginalTextRecovery.Read(image, 0x403) + "!"); return;
        }
        var objects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        var occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
        uint random = ItemStore.Read32(Data, 0x4eb2); ushort previousHandle = 0;
        foreach (var (dx, dy) in new (int X, int Y)[] { (0,-1), (1,-1), (1,0), (1,1), (0,1), (-1,1), (-1,0), (-1,-1) })
        {
            ushort cell = unchecked((ushort)(0xce2 + ((Data[0x4d1c] + dy) * 64 + Data[0x4d1d] + dx) * 3));
            int flags = unchecked((ushort)(cell + 1)), objectOffset = unchecked((ushort)(cell + 2));
            if (Data[objectOffset] != 0 || Data[cell] is not (1 or 2)) continue;
            ushort kind = LevelSelectionRules.Select(0, Word(0x3d88 + area * 36), Data.AsSpan(0x50a, 24), ref random);
            if (kind == 11 && area is 6 or 20) kind = 3;
            byte index = MapObjectAllocation.FindFreeSlot(occupied); Data[objectOffset] = index;
            if (index != 0)
            {
                byte[] allocatedRecord = TakeFreeObject(out ushort handle);
                previousHandle = handle; occupied[index] = true; handles.Add(index, handle); objects.Add(index, allocatedRecord);
                ItemStore.Put(Data, 0x4960 + index * 2, handle);
            }
            if (previousHandle == 0)
                throw new NotSupportedException("Create Traps initial full object table depends on unrecovered native stack provenance."); // recovery-guard: e1-spell-dispatch
            Data[cell] = Data[cell] == 1 ? (byte)34 : (byte)61; Data[flags] |= 0x11;
            byte[] record = objects.Single(pair => handles[pair.Key] == previousHandle).Value;
            record[4] = (byte)((record[4] & 128) | kind);
        }
        World = World with { MapObjects = objects }; ItemStore.Put32(Data, 0x4eb2, random);
        (emit ?? combatMessages.Add)("You feel " + OriginalTextRecovery.Read(image, 0x38a) + "!");
    }

    internal bool BeginRuneOfReturnSpell(bool continueOverdraw) => BeginImmediateSpell(26, continueOverdraw, null);
    internal bool BeginResistanceSpell(int index, bool continueOverdraw, Action<Action> animate)
    {
        if (index is < 18 or > 20) throw new NotSupportedException("This resistance spell is not available to learned-spell casting.");
        return BeginImmediateSpell(index, continueOverdraw, animate);
    }
    internal void RevealObjects()
    {
        ObjectDetectionRules.Reveal(Data.AsSpan(0xce2, World.Height * 64 * 3), World.Width, World.Height, World.MapObjects);
    }
    internal void RevealTraps()
    {
        uint random = ObjectDetectionRules.RevealTraps(Data.AsSpan(0xce2, World.Height * 64 * 3), World.Width, World.Height,
            image.Data(image.Segments[20]), new(Data[0x4d1d], Data[0x4d1c]), ItemStore.Read32(Data, 0x4eb2));
        ItemStore.Put32(Data, 0x4eb2, random);
    }
    internal string RevealMap(bool wholeLevel)
    {
        MapMappingRules.Reveal(Data.AsSpan(0xce2, World.Height * 64 * 3), World.Width, World.Height,
            new(Data[0x4d1d], Data[0x4d1c]), image.Data(image.Segments[20]), wholeLevel);
        string template = OriginalTextRecovery.Read(image, 0x69);
        if (template != "You feel %i!") throw new InvalidDataException("Unsupported original map-scroll message template.");
        return template.Replace("%i", OriginalTextRecovery.Read(image, 0x385), StringComparison.Ordinal);
    }
    // Native1068:1522 adds the reverse type93 callback before1080:070a raises DS:4942.
    internal string? ApplyDetectMonsters(ushort duration)
        => PlayerExpiryQueue.ApplyDetectMonsters(Data, items, image, duration);
    internal string? ApplyLevitation(ushort duration)
    {
        PlayerExpiryQueue.InsertLevitation(Data, items, duration);
        var change = ResistanceEffectRules.Change(11, unchecked((short)Word(0x492e)), 1, 1,
            CombatDataRecovery.ReadResistanceMessages(image));
        ItemStore.Put(Data, 0x492e, unchecked((ushort)change.Value));
        return change.Notice.Kind == 2 ? OriginalTextRecovery.Read(image, change.Notice.Message) : null;
    }
    string? ApplyLevitationSpell(ushort duration)
        => PlayerExpiryQueue.ApplyLevitationSpell(Data, items, image, duration);
    internal string ApplyResistancePotion(ushort type)
        => ApplyResistance(type, 1, 30, 1);
    internal string ApplyResistanceScroll(ushort type)
        => ApplyResistance(type, 1, unchecked((ushort)(Word(0x4d04) + 10)), 0);
    internal string ApplyResistanceMixture(ushort strongerType, ushort weakerType) =>
        string.Join("\r\n", ApplyResistancePotion(strongerType, 2), ApplyResistancePotion(weakerType, -1));
    string ApplyResistancePotion(ushort type, short delta)
        => ApplyResistance(type, delta, 30, 1);
    string ApplyResistance(ushort type, short delta, ushort duration, ushort messageMode)
    {
        PlayerExpiryQueue.InsertResistance(Data, items, duration, type, delta);
        ushort index = (ushort)(type - 35); int offset = 0x4918 + index * 2;
        var change = ResistanceEffectRules.Change(index, unchecked((short)Word(offset)), delta, messageMode, CombatDataRecovery.ReadResistanceMessages(image));
        ItemStore.Put(Data, offset, unchecked((ushort)change.Value));
        return PlayerExpiryQueue.FormatNotice(image, change.Notice);
    }
    internal void ApplyHeroismPotion()
    {
        const int offset = 0x4938;
        PlayerExpiryQueue.InsertResistance(Data, items, 30, 61);
        var change = ResistanceEffectRules.Change(16, unchecked((short)Word(offset)), 1, 1, CombatDataRecovery.ReadResistanceMessages(image));
        ItemStore.Put(Data, offset, unchecked((ushort)change.Value));
    }
    internal string ApplySpeedPotion()
    {
        PlayerExpiryQueue.InsertSpeed(Data, items, 30);
        ItemStore.Put(Data, 0x4d14, unchecked((ushort)(Word(0x4d14) + 50)));
        return OriginalTextRecovery.Read(image, 0x2ba);
    }
    string ApplyResistanceSpell(ushort index, ushort duration)
        => PlayerExpiryQueue.ApplyResistanceSpell(Data, items, image, index, duration);
    internal void NeutralizePoison()
    {
        // Native1080:04ec searches by type and preserves every other timed record.
        TimedDamageQueue.RemoveType(Data, items, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32);
        TimedDamageQueue.RemoveType(Data, items, TimedDamageQueue.FastPointer, TimedDamageQueue.Damage32);
    }
    internal void ApplyInvisibilityPotion()
    {
        PlayerExpiryQueue.InsertInvisibility(Data, items, 30);
        ItemStore.Put(Data, 0x493c, unchecked((ushort)(Word(0x493c) + 1)));
    }
    internal void ApplyTrueSightPotion()
    {
        PlayerExpiryQueue.InsertTrueSight(Data, items, 30);
        ItemStore.Put(Data, 0x4940, unchecked((ushort)(Word(0x4940) + 1)));
    }
    internal bool BeginLightSpell(bool continueOverdraw) => BeginImmediateSpell(2, continueOverdraw, null);
    internal bool BeginMagicArrowSpell(bool continueOverdraw) => BeginImmediateSpell(3, continueOverdraw, null);
    internal bool BeginSleepMonsterSpell(bool continueOverdraw) => BeginImmediateSpell(23, continueOverdraw, null);
    internal bool BeginSlowMonsterSpell(bool continueOverdraw) => BeginImmediateSpell(24, continueOverdraw, null);
    internal bool BeginHasteMonsterSpell(bool continueOverdraw) => BeginImmediateSpell(33, continueOverdraw, null);
    internal bool BeginTeleportAwaySpell(bool continueOverdraw) => BeginImmediateSpell(34, continueOverdraw, null);
    internal bool BeginTransmogrifySpell(bool continueOverdraw) => BeginImmediateSpell(31, continueOverdraw, null);
    internal bool BeginCloneMonsterSpell(bool continueOverdraw) => BeginImmediateSpell(35, continueOverdraw, null);
    internal void BeginChargedTarget(ushort spellIndex)
    {
        RequireNoSpellChoice();
        WorldScheduler.RequireSupported(this, items);
        BeginWorldEffectTarget(spellIndex);
    }
    //1000:0ab7 drains the merchant's return command after1522, before the
    // next target click. Target setup itself must retain the pending action.
    internal void FinishItemTargetInput()
    {
        if (Word(0x32c) is >= 1 and <= 10 or >= 43 and <= 50) DispatchQueuedTime();
    }
    internal bool BeginColdBoltSpell(bool continueOverdraw) => BeginImmediateSpell(7, continueOverdraw, null);
    internal bool BeginColdBallSpell(bool continueOverdraw) => BeginImmediateSpell(13, continueOverdraw, null);
    internal bool BeginAreaBallSpell(int index, bool continueOverdraw) => BeginImmediateSpell(index, continueOverdraw, null);
    internal bool BeginFireBoltSpell(bool continueOverdraw) => BeginImmediateSpell(15, continueOverdraw, null);
    internal bool BeginLightningBoltSpell(bool continueOverdraw) => BeginImmediateSpell(16, continueOverdraw, null);
    internal bool BeginClairvoyanceSpell(bool continueOverdraw) => BeginImmediateSpell(6, continueOverdraw, null);
    internal bool BeginIdentifySpell(ushort handle, bool continueOverdraw) => BeginImmediateSpell(10, continueOverdraw, null, itemTarget: handle);
    internal bool BeginIdentifySelection(bool continueOverdraw, Action<Action> select) => BeginImmediateSpell(10, continueOverdraw, null, selectItem: select);
    internal bool BeginRemoveCurseSelection(bool continueOverdraw, Action<Action> select) => BeginImmediateSpell(17, continueOverdraw, null, selectItem: select);
    IEnumerable<(ushort Handle, int Slot, ushort Format)> SelectorCarriedItems()
    {
        for (int slot = 0; slot < 15; slot++)
        {
            ushort handle = items.PlayerSlot(slot);
            if (handle != 0) yield return (handle, slot, 0x40);
        }
        IEnumerable<(ushort Handle, int Slot, ushort Format)> Container(ushort handle, byte kind, bool capacity, ushort format)
        {
            if (handle == 0) yield break;
            byte[] record = items.Record(handle);
            if (record[0] != kind) yield break;
            int count = ItemStore.Word(record, capacity ? 38 : 36);
            for (int index = 0; index < count; index++)
            {
                ushort child = ItemStore.Word(record, 43 + index * 5);
                if (child != 0) yield return (child, index, format);
            }
        }
        foreach (var item in Container(items.PlayerSlot(4), 15, true, 0x41)) yield return item;
        foreach (var item in Container(items.PlayerSlot(13), 16, false, 0x63)) yield return item;
    }
    internal (ushort Handle, int Slot, ushort Format)[] RemoveCurseTargets() => SelectorCarriedItems()
        .Where(choice => ItemSelectionRules.CanRemoveCurse(items.Record(choice.Handle))).ToArray();
    internal ushort[] IdentifyTargets() => IdentifyChoices().Select(choice => choice.Handle).ToArray();
    internal (ushort Handle, int Slot, ushort Format)[] IdentifyChoices()
    {
        var targets = SelectorCarriedItems().Where(choice => ItemSelectionRules.CanIdentify(items.Record(choice.Handle), Data)).ToList();
        int cell = (Data[0x4d1c] * 64 + Data[0x4d1d]) * 3;
        byte mapObject = Data[0xce2 + cell + 2];
        if (mapObject != 0)
        {
            ushort ground = ItemStore.Word(World.MapObjects[mapObject], 2);
            if (ground != 0)
            {
                byte[] record = items.Record(ground);
                for (int index = 0; index < ItemStore.Word(record, 36); index++)
                {
                    ushort handle = ItemStore.Word(record, 43 + index * 5);
                    if (handle != 0 && ItemSelectionRules.CanIdentify(items.Record(handle), Data)) targets.Add((handle, index, 0x4a));
                }
            }
        }
        return targets.ToArray();
    }
    internal void IdentifySelectedItem(ushort handle)
    {
        if (!IdentifyTargets().Contains(handle)) throw new ArgumentException("Choose an eligible Identify item.", nameof(handle));
        MerchantIdentificationRules.Apply(items.Record(handle), Data);
    }
    internal bool BeginRemoveCurseSpell(ushort handle, bool continueOverdraw) => BeginImmediateSpell(17, continueOverdraw, null, itemTarget: handle);
    internal bool ApplyRemoveCurseTarget(ushort handle)
    {
        if (!IsCarried(handle)) throw new ArgumentException("Choose a carried item for Remove Curse.", nameof(handle));
        byte[] item = items.Record(handle);
        if ((item[9] & 6) != 4) return false;
        item[9] |= 7;
        return true;
    }
    internal bool BeginPhaseDoorSpell(bool continueOverdraw, Action<Action> disappear, Action<Action> appear)
        => BeginImmediateSpell(4, continueOverdraw, disappear, appear);
    internal bool BeginTeleportSpell(bool continueOverdraw, Action<Action> disappear, Action<Action> appear)
        => BeginImmediateSpell(25, continueOverdraw, disappear, appear);
    bool BeginImmediateSpell(int index, bool continueOverdraw, Action<Action>? animate, Action<Action>? appear = null, ushort? itemTarget = null, Action<Action>? selectItem = null)
    {
        RequireNoSpellChoice();
        if (Data[0x4eb6] is not (1 or 2))
            throw new NotSupportedException("Native1000:019c casting caller phases outside1/2 require their menu/window continuation."); // recovery-guard: e1-spell-dispatch
        if (Data[0x63e + index * 12] >= 0xfe) throw new ArgumentException("This spell is not learned.");
        short spellTime = unchecked((short)Word(0x640 + index * 12));
        if (index == 10)
        {
            if (selectItem is null && (itemTarget is not ushort handle || !IdentifyTargets().Contains(handle)))
                throw new ArgumentException("Choose an eligible Identify item.", nameof(itemTarget));
        }
        if (index == 17)
        {
            if (selectItem is null && (itemTarget is not ushort handle || !RemoveCurseTargets().Any(choice => choice.Handle == handle)))
                throw new ArgumentException("Choose an eligible carried item for Remove Curse.", nameof(itemTarget));
        }
        uint random = ItemStore.Read32(Data, 0x4eb2);
        var debit = SpellCastingRules.DebitMana(unchecked((short)Word(0x4d00)), unchecked((sbyte)Data[0x63e + index * 12]), continueOverdraw, ref random);
        if (!debit.Accepted) return false;
        if (spellTime != 0 && SpellCastingRules.ScaleDuration(unchecked((ushort)spellTime),Word(0x4d16),Word(0x4d14)) != 0) WorldScheduler.RequireSupported(this, items);
        string applied;
        if (index is 4 or 8 or 10 or 11 or 17 or 25 or 26 or 32 or >= 18 and <= 20) applied = "";
        else if (index == 12) applied = OriginalTextRecovery.Read(image, 900);
        else if (index is 0 or 14 or 27 or 30)
        {
            string template = OriginalTextRecovery.Read(image, 0x69);
            if (template != "You feel %i!") throw new InvalidDataException("Unsupported original spell message template.");
            applied = template.Replace("%i", OriginalTextRecovery.Read(image, 0x383), StringComparison.Ordinal);
        }
        else if (index is 1 or 2 or 3 or 6 or 7 or 9 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35) applied = OriginalTextRecovery.Read(image, index == 1 ? (ushort)0x379 : index == 9 ? (ushort)0x37a : (ushort)0x206);
        else
        {
            string template = OriginalTextRecovery.Read(image, 0x69);
            if (template != "You feel %i!") throw new InvalidDataException("Unsupported original spell message template.");
            applied = template.Replace("%i", OriginalTextRecovery.Read(image, index == 0 ? (ushort)0x383 : (ushort)0x36f), StringComparison.Ordinal);
        }
        string limit = index == 5 ? OriginalTextRecovery.Read(image, 0x13c) : "";
        combatMessages = [];
        ItemStore.Put32(Data, 0x4eb2, random); ItemStore.Put(Data, 0x4d00, unchecked((ushort)debit.Mana));
        if (debit.ConstitutionDrain != 0)
        {
            byte previousPhase = Data[0x4eb6];
            combatMessages.AddRange(PlayerAttributeEffects.Apply(Data, image, 2, unchecked((short)-debit.ConstitutionDrain)));
            CompleteFatalPhaseTransition(previousPhase);
        }
        if (spellTime > 100)
        {
            var advance = AdvanceItemCommand(SpellCastingRules.ScaleDuration(unchecked((ushort)spellTime), Word(0x4d16), Word(0x4d14)), finishInput:false, stopOnActivity:true);
            if (schedulerContinuation is not null)
            {
                finishActionAfterScheduler = completed =>
                {
                    spellTime = 0;
                    CompleteAfterCasting(completed);
                    if (completed && HasTarget(index)) beginTargetSpell?.Invoke((ushort)index);
                };
                return true;
            }
            spellTime = 0;
            return CompleteAfterCasting(advance.NativeResult);
        }
        return CompleteAfterCasting(true);

        bool CompleteAfterCasting(bool completed)
        {
            if (!completed) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x27f)); FinishItemCommandInput(); return true; }
            void FinishTime()
            {
                if (spellTime != 0) AdvanceItemCommand(SpellCastingRules.ScaleDuration(unchecked((ushort)spellTime), Word(0x4d16), Word(0x4d14)), finishInput:false);
                if (HasSpellChoice || HasEffectSelector) finishActionAfterScheduler = _ => FinishItemCommandInput(); else FinishItemCommandInput();
            }
            if (index is 2 or 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35)
            {
                // Native01e0 exits the inventory/merchant before target setup and queued return.
                if (Data[0x4eb6] == 2) BeginWorldEffectTarget((ushort)index);
                Data[0x4eb6] = 1;
                combatMessages.Add(applied);
                ItemStore.Put(Data,0x4eac,Word(0x3d74)); ItemStore.Put(Data,0x32a,0x29);
                ItemStore.Put(Data,0x830,(ushort)index); ItemStore.Put(Data,0x98,6);
                ItemStore.Put(Data,0x32e,unchecked((ushort)spellTime));
                FinishItemCommandInput();
                return true;
            }
            if (index is 4 or 25)
            {
                // Native10a8:11bc/1f96 update before animation and after1040:0780 invalidates.
                if (paintHost?.IsConfigured == true) paintHost.Paint();
                void Relocate()
                {
                    if (index == 4) ApplyPhaseDoorEffect(); else ApplyTeleportEffect();
                    paintHost?.Invalidate(null);
                    if (Word(0xb6) != 0) Data[0x4d1a] |= 1;
                    if (paintHost?.IsConfigured == true) paintHost.Paint();
                    if (Word(0xb6) != 0) Data[0x4d1a] &= 0xfe;
                    if (Word(0xb6) != 0 && Data[0x4eb6] == 1) appear!(FinishTime); else FinishTime();
                }
                if (Word(0xb6) != 0 && Data[0x4eb6] == 1) animate!(Relocate); else Relocate();
                return true;
            }
            if (index is 10 or 17)
            {
                if (selectItem is not null) selectItem(FinishTime);
                else
                {
                    if (index == 10 && itemTarget is ushort handle) IdentifySelectedItem(handle);
                    else ApplyRemoveCurseTarget(itemTarget!.Value);
                    FinishTime();
                }
                return true;
            }
            bool apply = index != 5 || PlayerExpiryQueue.CountShields(Data, items) < 5;
            void Finish()
            {
                if (!apply) combatMessages.Add(limit);
                else
                {
                    if (index == 1)
                        RevealObjects();
                    else if (index == 9) RevealTraps();
                    else if (index is 0 or 14 or 27 or 30)
                    {
                        (ushort Minimum, ushort Percent) heal = index switch { 0 => (8, 20), 14 => (16, 40), 27 => (24, 60), _ => (32, 100) };
                        ItemStore.Put(Data, 0x4cfc, SpellCastingRules.HealWounds(Word(0x4cfc), Word(0x4cfe), heal.Minimum, heal.Percent));
                    }
                    else if (index == 8)
                    {
                        string? notice = ApplyDetectMonsters(unchecked((ushort)(Word(0x4d04) + 15)));
                        if (notice is not null) combatMessages.Add(notice);
                    }
                    else if (index == 11)
                    {
                        string? notice = ApplyLevitationSpell(unchecked((ushort)(Word(0x4d04) + 15)));
                        if (notice is not null) combatMessages.Add(notice);
                    }
                    else if (index is >= 18 and <= 20)
                        combatMessages.Add(ApplyResistanceSpell((ushort)(index - 18), unchecked((ushort)(Word(0x4d04) + 10))));
                    else if (index == 32) CreateAdjacentTraps();
                    else if (index == 12) NeutralizePoison();
                    else if (index == 26)
                    {
                        uint runeRandom = ItemStore.Read32(Data, 0x4eb2);
                        ushort notice = ApplyRuneOfReturnEffect(ref runeRandom);
                        ItemStore.Put32(Data, 0x4eb2, runeRandom);
                        combatMessages.Add(OriginalTextRecovery.Read(image, notice));
                    }
                    else ItemStore.Put(Data, 0x4d0e, unchecked((ushort)(Word(0x4d0e) + 6)));
                    if (applied.Length != 0) combatMessages.Add(applied);
                    if (index == 5) PlayerExpiryQueue.Insert(Data, items, unchecked((ushort)(Word(0x4d04) + 10)));
                }
                // Native casting finishes its effect and time charge even after fatal overdraw.
                FinishTime();
            }
            if (apply && animate is not null && Word(0xb6) != 0 && Data[0x4eb6] == 1) animate(Finish); else Finish();
            return true;
        }
    }

    bool IsCarried(ushort target)
    {
        return SelectorCarriedItems().Any(choice => choice.Handle == target);
    }

    // Native10a8:2006 uses1058:0724, whose terrain predicate differs from trap floor placement.
    MapPosition ChooseTeleportDestination(ref uint random, MapPosition? distanceOrigin = null)
    {
        byte[] graphics = image.Data(image.Segments[20]);
        MapPosition origin = new(Data[0x4d1d], Data[0x4d1c]);
        uint state = random;
        MapPosition? Sample(ushort mode)
        {
            var row = OriginalRandomRules.Next(state, (ushort)World.Height);
            var column = OriginalRandomRules.Next(row.State, (ushort)World.Width); state = column.State;
            int x = column.Value, y = row.Value;
            for (int scanned = 0; scanned < World.Width * World.Height; scanned++)
            {
                int cell = 0xce2 + (y * 64 + x) * 3; byte terrain = Data[cell], index = Data[cell + 2];
                bool allowed = TerrainRules.CanEnter(1, terrain, graphics[0x10e + terrain * 4], Data[0x4037 + terrain], index);
                if (allowed && mode != 0 && index != 0)
                {
                    byte[] obj = World.MapObjects[index];
                    allowed = ((mode & 1) == 0 || ItemStore.Word(obj, 0) == 0) &&
                        ((mode & 2) == 0 || ItemStore.Word(obj, 2) == 0) &&
                        ((mode & 8) == 0 || graphics[0x10f + terrain * 4] != 11);
                }
                if (allowed && ((mode & 4) == 0 || x != origin.X || y != origin.Y)) return new((short)x, (short)y);
                if (++x == World.Width) { x = 0; if (++y == World.Height) y = 0; }
            }
            return null;
        }
        MapPosition? target = null;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            target = Sample(13);
            if (target is null) { target = Sample(0); break; }
            if (MovementRules.GetDistance(distanceOrigin ?? origin, target.Value) > 10) break;
        }
        if (target is not MapPosition destination)
            throw new NotSupportedException("Teleport has no initialized native destination."); // recovery-guard: e1-spell-dispatch
        random = state; return destination;
    }

    (uint Random, PositionUpdate Position, byte[] Map) PlanPhaseDoor(uint random)
    {
        byte[] code = image.Data(image.Segments[20]);
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        var target = PhaseDoorRules.ChooseDestination(World.Width, World.Height, origin,
            point =>
            {
                int offset = 0xce2 + (point.Y * 64 + point.X) * 3; byte tile = Data[offset];
                return TerrainRules.CanEnter(1, tile, code[0x10e + tile * 4], Data[0x4037 + tile], Data[offset + 2]);
            },
            point =>
            {
                int offset = 0xce2 + (point.Y * 64 + point.X) * 3; byte index = Data[offset + 2];
                return index != 0 && (ItemStore.Word(World.MapObjects[index], 0) != 0 || code[0x10f + Data[offset] * 4] == 11);
            }, ref random);
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        var view = new MapView((short)Word(0x3d84), (short)Word(0x4be8),
            (short)Math.Min((int)Word(0x495e), 64), (short)Math.Min((int)Word(0x4d68), 64),
            (short)Word(0x336), (short)Word(0x334), (short)Word(0x33a), (short)Word(0x338));
        byte[] flags = new byte[World.Height * 64];
        for (int flagIndex = 0; flagIndex < World.Height * 64; flagIndex++) flags[flagIndex] = map[flagIndex * 3 + 1];
        var position = PositionRules.Commit(origin, target, World.Width, World.Height, view, flags, Word(0xb4), 1,
            allowInheritedView: true, currentRight: Word(0x4dde), currentBottom: Word(0x3cf6));
        VisibilityRules.MarkNearby(map, World.Width, World.Height, target, Word(0x4d20));
        if ((map[(target.Y * 64 + target.X) * 3 + 1] & 8) != 0)
        {
            byte[] markers = Enumerable.Range(0, 256).Select(index => code[0x10d + index * 4]).ToArray();
            byte[] definitions = Enumerable.Range(0, 256).Select(index => code[0x10e + index * 4]).ToArray();
            RoomRevealRules.Reveal(map, World.Width, World.Height, target, markers, definitions);
        }
        return (random, position, map);
    }

    internal void ApplyPhaseDoorItem()
    {
        WorldScheduler.RequireSupported(this, items);
        ApplyPhaseDoorEffect();
    }

    internal void ApplyTeleportItem()
    {
        WorldScheduler.RequireSupported(this, items);
        ApplyTeleportEffect();
    }
    void ApplyTeleportEffect()
    {
        uint random = ItemStore.Read32(Data, 0x4eb2);
        var target = ChooseTeleportDestination(ref random);
        ItemStore.Put32(Data, 0x4eb2, random);
        CommitTrapTeleport(new(Data[0x4d1d], Data[0x4d1c]), target);
    }

    void ApplyWorldTeleport()
    {
        // Native1f96 updates before relocation and paints the destination with its display bit set.
        if (paintHost?.IsConfigured == true) paintHost.Paint();
        ApplyTeleportEffect();
        paintHost?.Invalidate(null);
        if (Word(0xb6) != 0) Data[0x4d1a] |= 1;
        if (paintHost?.IsConfigured == true) paintHost.Paint();
        if (Word(0xb6) != 0) Data[0x4d1a] &= 254;
    }

    void ApplyPhaseDoorEffect() => ApplyPhaseDoorPlan(PlanPhaseDoor(ItemStore.Read32(Data, 0x4eb2)));

    void ApplyPhaseDoorPlan((uint Random, PositionUpdate Position, byte[] Map) plan)
    {
        var position = plan.Position;
        plan.Map.CopyTo(Data, 0xce2); ItemStore.Put32(Data, 0x4eb2, plan.Random);
        Data[0x4d1e] = (byte)position.Previous.Y; Data[0x4d1f] = (byte)position.Previous.X;
        Data[0x4d1c] = (byte)position.Current.Y; Data[0x4d1d] = (byte)position.Current.X;
        ItemStore.Put(Data, 0x3d84, (ushort)position.View.Left); ItemStore.Put(Data, 0x4be8, (ushort)position.View.Top);
        if (position.RightRecomputed) ItemStore.Put(Data, 0x4dde, (ushort)(position.View.Left + position.View.Width));
        if (position.BottomRecomputed) ItemStore.Put(Data, 0x3cf6, (ushort)(position.View.Top + position.View.Height));
        if (Word(0xb6) != 0) Data[0x4d1a] &= 254;
    }

    // Native1038:0000/081e dispatch pending032a independently of the host capture mode.
    bool HasTarget(int index) => Word(0x830) == index && Word(0x32a) == 0x29;
    internal bool HasLightTarget => HasTarget(2);
    internal bool HasMagicArrowTarget => HasTarget(3);
    internal bool HasColdBoltTarget => HasTarget(7);
    internal bool HasColdBallTarget => HasTarget(13);
    internal bool HasFireBoltTarget => HasTarget(15);
    internal bool HasLightningBoltTarget => HasTarget(16);
    internal bool HasSleepMonsterTarget => HasTarget(23);
    internal bool HasClairvoyanceTarget => HasTarget(6);
    void BeginClairvoyanceTarget()
    {
        ItemStore.Put(Data, 0x4eac, Word(0x3d74)); ItemStore.Put(Data, 0x32a, 0x29);
        ItemStore.Put(Data, 0x830, 6); ItemStore.Put(Data, 0x98, 6);
    }
    internal void CompleteFatalPhaseTransition(byte previousPhase)
    {
        if (previousPhase != 2 || Data[0x4eb6] != 4) return;
        WindowClosePlan windowClose = ShopEntryRules.PreflightWindowClose(Data, items.Records, items.PlayerHandle);
        ushort shop = Word(0x5ae);
        if (shop != ushort.MaxValue && shop > 7)
            throw new NotSupportedException("Native1088:0ab6 merchant descriptor outside the supplied table requires DS alias storage."); // recovery-guard: e1-town-merchant-dispatch
        (byte[] Storage, int Offset)? merchantDestination = shop == ushort.MaxValue ? null : MerchantContentsDestination();
        ShopEntryRules.ApplyWindowClose(Data, windowClose);
        if (merchantDestination is { } target) ShopEntryRules.Close(Data, target.Storage, target.Offset);
        finishInventoryHost?.Invoke();
        invalidateMap?.Invoke(); // Native1000:2080 invalidates the dungeon window after phase2 death.
    }
    void BeginWorldEffectTarget(ushort index)
    {
        if (!WorldEffectQueue.IsTargetSpell(index)) throw new NotSupportedException($"World-effect target spell {index} is not recovered."); // recovery-guard: e1-effect-105
        if (Data[0x4eb6] == 2)
        {
            if (Word(0x5ae) > 7)
                throw new NotSupportedException("Phase-two target transition requires an active merchant."); // recovery-guard: e1-effect-105
            var destination = MerchantContentsDestination();
            WindowClosePlan windowClose = ShopEntryRules.PreflightWindowClose(Data, items.Records, items.PlayerHandle);
            Data[0x4eb6] = 1;
            ShopEntryRules.ApplyWindowClose(Data, windowClose);
            ShopEntryRules.Close(Data, destination.Storage, destination.Offset);
        }
        else if (Data[0x4eb6] == 0)
            throw new NotSupportedException("Phase-zero target transition scheduler phase is not recovered."); // recovery-guard: e1-effect-105
        if (Data[0x4eb6] == 3)
        {
            ItemStore.Put(Data, 0x3d84, Word(0x495a)); ItemStore.Put(Data, 0x4be8, Word(0x4ce2));
            ItemStore.Put(Data, 0x3cf6, unchecked((ushort)(Word(0x4ce2) + Word(0x4d68))));
            ItemStore.Put(Data, 0x4dde, unchecked((ushort)(Word(0x495a) + Word(0x495e))));
        }
        Data[0x4eb6] = 1;
        // Original01e0 target setup exits inventory through1000:1e96(1)
        // before publishing pending032a; no elapsed-time advance is required.
        finishInventoryHost?.Invoke();
        ItemStore.Put(Data, 0x4eac, Word(0x3d74)); ItemStore.Put(Data, 0x32a, 0x29);
        ItemStore.Put(Data, 0x830, index); ItemStore.Put(Data, 0x98, 6);
        beginTargetSpell?.Invoke(index);
    }
    internal void CompleteMagicArrowTarget(MapPosition target, Action<ProjectileAnimation, Action> animate)
        => CompleteProjectileTarget(3, target, animate);
    internal void CompleteColdBoltTarget(MapPosition target, Action<ProjectileAnimation, Action> animate)
        => CompleteProjectileTarget(7, target, animate);
    internal void CompleteColdBallTarget(MapPosition target, Action<ProjectileAnimation, Action> animate)
        => CompleteProjectileTarget(13, target, animate);
    internal void CompleteAreaBallTarget(int index, MapPosition target, Action<ProjectileAnimation, Action> animate)
        => CompleteProjectileTarget(index, target, animate);
    internal void CompleteFireBoltTarget(MapPosition target, Action<ProjectileAnimation, Action> animate)
        => CompleteProjectileTarget(15, target, animate);
    internal void CompleteLightningBoltTarget(MapPosition target, Action<ProjectileAnimation, Action> animate)
        => CompleteProjectileTarget(16, target, animate);
    internal void CompleteSleepMonsterTarget(MapPosition target) => CompleteMonsterStatusTarget(23, target);
    internal void CompleteSlowMonsterTarget(MapPosition target) => CompleteMonsterStatusTarget(24, target);
    internal void CompleteHasteMonsterTarget(MapPosition target) => CompleteMonsterStatusTarget(33, target);
    internal void CompleteTeleportAwayTarget(MapPosition target) => CompleteMonsterStatusTarget(34, target);
    internal void CompleteTransmogrifyTarget(MapPosition target) => CompleteMonsterStatusTarget(31, target);
    internal void CompleteCloneMonsterTarget(MapPosition target) => CompleteMonsterStatusTarget(35, target);
    void FinishTargetCastTime(ushort elapsed)
    {
        void ClearMode() { ItemStore.Put(Data,0x830,0xffff); ItemStore.Put(Data,0x32a,0); FinishItemCommandInput(); }
        if (elapsed != 0) AdvanceItemCommand(SpellCastingRules.ScaleDuration(elapsed,Word(0x4d16),Word(0x4d14)),finishInput:false);
        if (HasSpellChoice || HasEffectSelector) finishEncounter = ClearMode; else ClearMode();
    }
    void CompleteMonsterStatusTarget(int spellIndex, MapPosition target)
    {
        RequireNoSpellChoice();
        ushort elapsed = Word(0x32e);
        if (!HasTarget(spellIndex)) throw new ArgumentException("No matching monster status target is pending.");
        if ((uint)target.X >= World.Width || (uint)target.Y >= World.Height) throw new ArgumentOutOfRangeException(nameof(target));
        if (elapsed != 0 && SpellCastingRules.ScaleDuration(elapsed,Word(0x4d16),Word(0x4d14)) != 0) WorldScheduler.RequireSupported(this, items);
        byte[] graphics = image.Data(image.Segments[20]);
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        var point = SpellTargetRules.Clip(origin, target, p =>
        {
            int cell = 0xce2 + (p.Y * 64 + p.X) * 3; byte index = Data[cell + 2];
            return (graphics[0x10e + Data[cell] * 4] & 64) != 0 || index != 0 && ItemStore.Word(World.MapObjects[index], 0) != 0;
        });
        int offset = 0xce2 + (point.Y * 64 + point.X) * 3; byte objectIndex = Data[offset + 2];
        if (objectIndex != 0 && World.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject))
        {
            ushort actor = ItemStore.Word(mapObject, 0);
            if (actor != 0)
            {
                byte[] entity = items.Record(actor), species = image.Data(image.Segments[18]);
                int speciesOffset = entity[1] * 18;
                bool speedEffect = spellIndex is 24 or 33;
                int attribute = spellIndex == 33 ? 6 : 7;
                if (spellIndex is not (23 or 31))
                {
                    entity[10] = (byte)((entity[10] | 0x85) & 0xf7);
                    entity[26] = unchecked((byte)(entity[26] - 10));
                    entity[24] = Data[0x4d1c]; entity[25] = Data[0x4d1d];
                }
                bool immune = spellIndex == 31 ? entity[0] == 16 || (ItemStore.Word(species, speciesOffset + 0xc9) & 1) != 0 : spellIndex == 35 ? false : spellIndex != 23 ? (ItemStore.Word(species, speciesOffset + 0xc9) & 1) != 0 :
                    (ItemStore.Word(species, speciesOffset + 0xc7) & 0x200) != 0;
                if (immune)
                {
                    combatMessages = [PlayerAttackTextRecovery.Read(image, 0x47, entity[1])];
                    if (spellIndex is 23 or 31 && entity[1] == (byte)'J' && Data[0x4d37] == 0)
                    {
                        Data[0x4d37] = 1;
                        if (presentStory is null) pendingStoryPages.Add((1, 9)); else presentStory(1, 9);
                    }
                }
                else if (spellIndex == 31)
                {
                    EntityEffectCleanup.RequireSupported(Data, items, actor);
                    ushort loot = ItemStore.Word(entity, 8);
                    if (items.HasSharedInventoryName(loot))
                        throw new NotSupportedException("Native10a8:3266/1068:0066 shared name-handle disposal and 10b0:2286 subsequent save require native heap ownership recovery."); // recovery-guard: e1-spell-dispatch
                    uint replacementRandom = ItemStore.Read32(Data, 0x4eb2);
                    ushort depth = Word(0x3d88 + Word(0x96) * 36);
                    var selection = EntitySpeciesSelectionRules.Select(depth, EntityDataRecovery.ReadSelectionSegment(image), ref replacementRandom);
                    ushort replacement = CreateCreature(EntityDataRecovery.ReadTemplates(image)[(byte)selection.Species], selection.Group, depth, ref replacementRandom);
                    if (replacement == 0)
                        throw new NotSupportedException("Transmogrify native1098:0e20 allocation-zero continuation dereferences a null handle and needs recovery."); // recovery-guard: e1-spell-dispatch
                    byte[] created = items.Record(replacement);
                    ushort health = Win16MulDivRules.Evaluate(unchecked((short)ItemStore.Word(created, 4)),
                        unchecked((short)ItemStore.Word(entity, 2)), unchecked((short)ItemStore.Word(entity, 4))).Value;
                    ItemStore.Put(created, 2, health == 0 ? (ushort)1 : health);
                    ItemStore.Put(mapObject, 0, replacement);
                    created[22] = (byte)point.Y; created[23] = (byte)point.X;
                    created[10] = (byte)((created[10] | 0x85) & 0xf7);
                    created[26] = unchecked((byte)(created[26] - 10));
                    created[24] = Data[0x4d1c]; created[25] = Data[0x4d1d];
                    items.RegisterEntity(replacement);
                    if (loot != 0) items.FreeInventory(loot);
                    EntityEffectCleanup.RemoveForActor(Data, items, actor);
                    items.UnregisterEntity(actor); items.Free(actor);
                    ItemStore.Put32(Data, 0x4eb2, replacementRandom);
                    combatMessages = [];
                }
                else if (spellIndex == 35)
                {
                    combatMessages = [];
                    MapPosition? candidate = null;
                    foreach (var (dx, dy) in new (int X, int Y)[] { (0,-1), (1,-1), (1,0), (1,1), (0,1), (-1,1), (-1,0), (-1,-1) })
                    {
                        int x = entity[23] + dx, y = entity[22] + dy;
                        ushort cell = unchecked((ushort)(0xce2 + (y * 64 + x) * 3));
                        byte terrain = Data[cell], neighbor = Data[unchecked((ushort)(cell + 2))];
                        if (!TerrainRules.CanEnter(1, terrain, graphics[0x10e + terrain * 4], Data[0x4037 + terrain], neighbor)) continue;
                        if (neighbor != 0 && ItemStore.Word(World.MapObjects[neighbor], 0) != 0 || x == origin.X && y == origin.Y) continue;
                        candidate = new((short)x, (short)y); break;
                    }
                    if (candidate is MapPosition clonePoint)
                    {
                        if ((uint)clonePoint.X >= World.Width || (uint)clonePoint.Y >= World.Height)
                            throw new NotSupportedException("Clone Monster selected an out-of-map native actor coordinate; placement continuation needs recovery."); // recovery-guard: e1-spell-dispatch
                        uint cloneRandom = ItemStore.Read32(Data, 0x4eb2);
                        SpawnSummonedCreature(clonePoint, EntityDataRecovery.ReadTemplates(image)[entity[1]], entity[0], Word(0x3d88 + Word(0x96) * 36), ref cloneRandom);
                        ItemStore.Put32(Data, 0x4eb2, cloneRandom);
                    }
                }
                else if (spellIndex == 34)
                {
                    MapPosition actorOrigin = new(entity[23], entity[22]);
                    uint teleportRandom = ItemStore.Read32(Data, 0x4eb2);
                    MapPosition destination = ChooseTeleportDestination(ref teleportRandom, actorOrigin);
                    ItemStore.Put32(Data, 0x4eb2, teleportRandom);
                    byte[] definitions = Enumerable.Range(0, 256).Select(index => graphics[0x10e + index * 4]).ToArray();
                    combatMessages = [];
                    RelocateEntity(actor, actorOrigin, destination, definitions, allowNativeFallbackCollision: true);
                    InvalidateEntityMovement(entity, actorOrigin, definitions); // Native10a8:3675 follows relocation with10a0:1418.
                }
                else
                {
                    if (speedEffect && entity[attribute] >= 206) combatMessages = [];
                    else
                    {
                        if (speedEffect)
                        {
                            entity[attribute] = unchecked((byte)(entity[attribute] + 50));
                            WorldEffectQueue.Insert(Data, items, image, new TimedEffect(10, spellIndex == 33 ? (ushort)0x8e : (ushort)0x8d, actor, 0xffce, 0));
                        }
                        else
                        {
                            WorldEffectQueue.Insert(Data, items, image, new TimedEffect(10, 0x8c, actor, 0, 0));
                            entity[10] &= 0xfe; entity[11] |= 2;
                        }
                        if (VisibilityRules.HasLineOfSight(new(entity[23], entity[22]), origin,
                            p => (graphics[0x10e + Data[0xce2 + (p.Y * 64 + p.X) * 3] * 4] & 64) == 0))
                            combatMessages = [$"You see the {EntityDataRecovery.ReadName(image, entity[1])} {OriginalTextRecovery.Read(image, spellIndex == 33 ? (ushort)0x389 : speedEffect ? (ushort)0x388 : (ushort)0x386)}"];
                        else combatMessages = [];
                    }
                }
            }
        }
        else combatMessages = [];
        ItemStore.Put(Data, 0x98, 0); ItemStore.Put(Data, 0x4eac, Word(0x3d72));
        FinishTargetCastTime(elapsed);
    }
    void CompleteProjectileTarget(int index, MapPosition target, Action<ProjectileAnimation, Action> animate)
    {
        RequireNoSpellChoice();
        ushort elapsed = Word(0x32e);
        if (!HasTarget(index)) throw new ArgumentException(index switch { 3 => "No Magic Arrow target is pending.", 7 => "No Cold Bolt target is pending.", 13 => "No Cold Ball target is pending.", 15 => "No Fire Bolt target is pending.", _ => "No Lightning Bolt target is pending." });
        if (elapsed != 0 && SpellCastingRules.ScaleDuration(elapsed,Word(0x4d16),Word(0x4d14)) != 0) WorldScheduler.RequireSupported(this, items);
        var messages = new List<string>();
        var plan = index switch
        {
            3 => MagicArrowActions.Prepare(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, messages, ProjectileFirstHostility),
            7 => MagicArrowActions.PrepareColdBolt(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, messages, ProjectileFirstHostility),
            13 => MagicArrowActions.PrepareColdBall(World, items, image, target, RemoveProjectileKilledEntity, RemoveColdBallSplashEntity, AwardExperience, messages, ProjectileFirstHostility),
            28 or 29 => MagicArrowActions.PrepareAreaBall(World, items, image, target, RemoveProjectileKilledEntity, RemoveColdBallSplashEntity, AwardExperience, messages, index == 28 ? (byte)6 : (byte)5, ProjectileFirstHostility),
            15 => MagicArrowActions.PrepareFireBolt(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, messages, ProjectileFirstHostility),
            16 => MagicArrowActions.PrepareLightningBolt(World, items, image, target, RemoveProjectileKilledEntity, AwardExperience, messages, ProjectileFirstHostility),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        combatMessages = messages;
        ItemStore.Put(Data, 0x98, 0); ItemStore.Put(Data, 0x4eac, Word(0x3d72));
        void FinishTime()
        {
            FinishTargetCastTime(elapsed);
        }
        void FinishEffect()
        {
            plan.Apply();
            if (HasSpellChoice || HasEffectSelector) finishEncounter = FinishTime; else FinishTime();
        }
        if (Word(0xb6) != 0 && plan.Animation.Pixels.Length != 0) animate(plan.Animation, FinishEffect); else FinishEffect();
    }
    internal void CompleteLightTarget(MapPosition target)
    {
        RequireNoSpellChoice();
        ushort elapsed = Word(0x32e);
        if (!HasLightTarget) throw new ArgumentException("No Light target is pending.");
        if ((uint)target.X >= World.Width || (uint)target.Y >= World.Height) throw new ArgumentOutOfRangeException(nameof(target));
        if (elapsed != 0 && SpellCastingRules.ScaleDuration(elapsed,Word(0x4d16),Word(0x4d14)) != 0) WorldScheduler.RequireSupported(this, items);
        byte[] code = image.Data(image.Segments[20]);
        byte[] markers = Enumerable.Range(0, 256).Select(i => code[0x10d + i * 4]).ToArray();
        byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        // Validate the whole map effect before clearing pending input or charging its time.
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        LightSpellRules.Apply(map, World.Width, World.Height, new(Data[0x4d1d], Data[0x4d1c]), target, markers, definitions);
        combatMessages = [];
        ItemStore.Put(Data, 0x98, 0); ItemStore.Put(Data, 0x4eac, Word(0x3d72)); map.CopyTo(Data, 0xce2);
        FinishTargetCastTime(elapsed);
    }
    internal void CompleteClairvoyanceTarget(MapPosition target)
    {
        RequireNoSpellChoice();
        ushort elapsed = Word(0x32e);
        if (!HasClairvoyanceTarget) throw new ArgumentException("No Clairvoyance target is pending.");
        if ((uint)target.X >= World.Width || (uint)target.Y >= World.Height) throw new ArgumentOutOfRangeException(nameof(target));
        if (elapsed != 0 && SpellCastingRules.ScaleDuration(elapsed,Word(0x4d16),Word(0x4d14)) != 0) WorldScheduler.RequireSupported(this, items);
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        EpisodeTwoClairvoyanceRules.Reveal(map, World.Width, World.Height, target, image.Data(image.Segments[20]));
        combatMessages = [OriginalTextRecovery.Read(image, 0x39c)];
        ItemStore.Put(Data, 0x98, 0); ItemStore.Put(Data, 0x4eac, Word(0x3d72)); map.CopyTo(Data, 0xce2);
        FinishTargetCastTime(elapsed);
    }
    internal void CancelLightTarget() => CancelTarget(2);
    internal void CancelMagicArrowTarget() => CancelTarget(3);
    internal void CancelColdBoltTarget() => CancelTarget(7);
    internal void CancelColdBallTarget() => CancelTarget(13);
    internal void CancelAreaBallTarget(int index) => CancelTarget(index);
    internal void CancelFireBoltTarget() => CancelTarget(15);
    internal void CancelLightningBoltTarget() => CancelTarget(16);
    internal void CancelClairvoyanceTarget() => CancelTarget(6);
    internal void CancelSleepMonsterTarget() => CancelTarget(23);
    internal void CancelSlowMonsterTarget() => CancelTarget(24);
    internal void CancelHasteMonsterTarget() => CancelTarget(33);
    internal void CancelTeleportAwayTarget() => CancelTarget(34);
    internal void CancelTransmogrifyTarget() => CancelTarget(31);
    internal void CancelCloneMonsterTarget() => CancelTarget(35);
    void CancelTarget(int index)
    {
        RequireNoSpellChoice();
        if (!HasTarget(index)) throw new ArgumentException("No matching spell target is pending.");
        combatMessages = []; CancelTargetInput(); FinishItemCommandInput();
    }

    internal void AwardExperienceToNextLevel(Action continuation) => AwardExperience(
        unchecked(ExperienceRules.Threshold(Word(0x4d04), Word(0x4c60), Word(0xae)) - ItemStore.Read32(Data, 0x4d06)), continuation);
    void AwardExperience(ushort award, Action continuation) => AwardExperience((uint)award, continuation);
    void AwardExperience(uint award, Action continuation)
    {
        var progress = new ExperienceProgress(Data, award, request =>
        {
            if (request.Kind is ExperienceCall.LevelMessage or ExperienceCall.LearnMessage) combatMessages.Add(ProgressionTextRecovery.Read(image, request));
        });
        if (progress.IsComplete) continuation();
        else { experience = progress; finishExperience = continuation; }
    }
    internal string[] ChooseLevelUpSpell(int choice)
    {
        if (experience is null) throw new InvalidOperationException("No spell choice is pending.");
        experience.Choose(choice);
        if (experience.IsComplete)
        {
            experience = null; var continuation = finishExperience!; finishExperience = null; continuation();
            if (experience is null)
            {
                if (schedulerContinuation is not null) ResumeSchedulerContinuation();
                else FinishEncounterIfReady();
            }
        }
        return combatMessages.ToArray();
    }

    void RemoveKilledEntity(byte index)
    {
        byte[] obj = World.MapObjects[index]; ushort actor = ItemStore.Word(obj, 0); byte[] entity = items.Record(actor);
        EntityEffectCleanup.RemoveForActor(Data, items, actor);
        ushort loot = ItemStore.Word(entity, 8);
        if (loot != 0)
        {
            ushort floor = ItemStore.Word(obj, 2);
            if (floor == 0) ItemStore.Put(obj, 2, loot); else MergeInventories(floor, loot);
            ItemStore.Put(entity, 8, 0);
        }
        invalidateTile?.Invoke(new(entity[23], entity[22]));
        items.UnregisterEntity(actor);
        items.Free(actor); ItemStore.Put(obj, 0, 0);
    }
    void RemoveProjectileKilledEntity(byte index)
    {
        ushort actor = ItemStore.Word(World.MapObjects[index], 0);
        byte[] entity = items.Record(actor);
        if (entity[1] == 74 && entity[0] == 0x10) RunHrungnirInteraction(actor, 2);
        RemoveKilledEntity(index);
    }

    internal bool AdvancePlayerExpiry(ushort elapsed) => AdvancePlayerExpiry(elapsed, false);
    bool AdvancePlayerExpiry(ushort elapsed, bool resumeAfterCallback)
    {
        bool previous = advancingPlayerExpiry; advancingPlayerExpiry = true;
        try
        {
            var result = PlayerExpiryQueue.AdvanceResumable(Data, items, image, elapsed, precedingMessages =>
            {
                combatMessages.AddRange(precedingMessages);
                if (PlayerCarries(9, 8))
                {
                    combatMessages.Add(OriginalTextRecovery.Read(image, 0x402)); ItemStore.Put(Data, 0x508, 0); return;
                }
                ushort destination = RuneReturnDestination();
                combatMessages.Add(OriginalTextRecovery.Read(image, 0x2b4));
                if (Data[0x4eb6] == 2)
                {
                    WindowClosePlan windowClose = ShopEntryRules.PreflightWindowClose(Data, items.Records, items.PlayerHandle);
                    (byte[] Storage, int Offset)? merchantDestination = null;
                    if (Word(0x5ae) != ushort.MaxValue)
                    {
                        if (Word(0x5ae) > 7)
                            throw new NotSupportedException("Native1000:1e96 Rune transition requires an active merchant."); // recovery-guard: e1-player-expiry
                        merchantDestination = MerchantContentsDestination();
                    }
                    Data[0x4eb6] = 1;
                    ShopEntryRules.ApplyWindowClose(Data, windowClose);
                    if (merchantDestination is { } target) ShopEntryRules.Close(Data, target.Storage, target.Offset);
                }
                EnterRuneReturn(destination);
                AfterEntry(() =>
                {
                    ItemStore.Put(Data, 0x508, 0);
                    ItemStore.Put(Data, 0x330, 0);
                    ReleaseCursorCaptureIfActive();
                    if (Word(0xb6) != 0) Data[0x4d1a] |= 1;
                    if (paintHost?.IsConfigured == true) paintHost.Paint(); // Native1080:0e54 UpdateWindow precedes callback return.
                    if (Word(0xb6) != 0) Data[0x4d1a] &= 0xfe;
                });
            }, RevealMap, RevealObjects, () => HasCachedEntryContinuation || HasEffectSelector || HasSpellChoice, resumeAfterCallback,
                CanSelectEffectItems ? BeginEffectItemSelection : null, precedingMessages =>
                {
                    combatMessages.AddRange(precedingMessages);
                    AwardExperienceToNextLevel(() => { });
                }, invalidateMap, ApplyWorldTeleport, AnimationClock, invalidateTile,
                emit => { RequireCreateTraps(); CreateAdjacentTraps(emit); },
                beginTargetSpell is null ? null : BeginWorldEffectTarget, CompleteFatalPhaseTransition);
            combatMessages.AddRange(result.Messages);
            if (result.Suspended)
            {
                playerExpiryContinuation = (result.RemainingElapsed, result.ResumeAfterCallback);
                if (HasCachedEntryContinuation) AfterEntry(ResumePlayerExpiry);
                else if (HasSpellChoice) finishExperience = ResumePlayerExpiry;
                else AfterEffectSelector(ResumePlayerExpiry);
            }
            return result.Suspended;
        }
        finally { advancingPlayerExpiry = previous; }
    }
    void ResumePlayerExpiryCore()
    {
        var pending = playerExpiryContinuation ?? throw new InvalidOperationException("No player expiry callback is suspended.");
        playerExpiryContinuation = null;
        AdvancePlayerExpiry(pending.RemainingTicks, pending.ResumeAfterCallback);
    }
    void ResumePlayerExpiry()
    {
        ResumePlayerExpiryCore();
        if (playerExpiryContinuation is null) ResumeSchedulerContinuation();
    }
    internal void RecoverNegativeAttributes()
    {
        for (int attribute = 0; attribute < 4; attribute++)
        {
            int modifier = unchecked((sbyte)Data[0x4cf4 + attribute]);
            if (modifier < 0)
                combatMessages.AddRange(PlayerAttributeEffects.Apply(Data, image, attribute, (short)Math.Min(-modifier, 5), flags: 2, items));
        }
    }

    // Native1058:0bb0 owns0618 fast/slow callbacks before the corresponding calendar tail.
    internal (short Health, bool Suspended) AdvanceTimedEffects(ushort pointer, ushort steps, short health)
    {
        timedEffectContinuation = TimedDamageQueue.AdvanceOwned(Data, items, pointer, steps, effect =>
        {
            if (WorldEffectQueue.IsItemSelector(effect)) BeginEffectItemSelection(effect.Parameter);
            else if (WorldEffectQueue.IsTeleport(effect)) ApplyWorldTeleport();
            else if (WorldEffectQueue.IsCreateTraps(effect)) { RequireCreateTraps(); CreateAdjacentTraps(); }
            else if (WorldEffectQueue.IsRecovery(effect))
            {
                ItemStore.Put(Data,0x4cfc,unchecked((ushort)health));
                combatMessages.Add(WorldEffectQueue.ApplyRecovery(Data,items,image,effect,AnimationClock,invalidateTile));
                health=unchecked((short)Word(0x4cfc));
            }
            else if (TimedDamageQueue.IsResistanceCallback(effect.Type))
            {
                string? notice = PlayerExpiryQueue.ApplyResistanceChange(Data, image, effect,
                    CombatDataRecovery.ReadResistanceMessages(image), messageMode: 0, invalidateMap: invalidateMap);
                if (notice is not null) combatMessages.Add(notice);
            }
            else if (effect.Type == TimedDamageQueue.Damage32)
            {
                byte previousPhase = Data[0x4eb6];
                health = TimedPoisonDamage.Apply(Data, image, effect.Parameter, health);
                CompleteFatalPhaseTransition(previousPhase);
            }
        }, () => HasEffectSelector, timedEffectContinuation);
        ItemStore.Put(Data, 0x4cfc, unchecked((ushort)health));
        if (timedEffectContinuation is not null) AfterEffectSelector(ResumeSchedulerContinuation);
        return (health, timedEffectContinuation is not null);
    }
    (string[] Messages, short Health, bool Suspended, ushort RemainingElapsed, bool ResumeAfterCallback) RunWorldEffects(
        ushort elapsed, short health, bool resumeAfterCallback = false, bool canPauseExperience = true)
    {
        var result = WorldEffectQueue.Advance(Data, items, image, elapsed, health, AnimationClock,
            (complete, precedingMessages) =>
            {
                combatMessages.AddRange(precedingMessages);
                AwardExperienceToNextLevel(complete);
                if (!canPauseExperience && HasSpellChoice)
                    throw new NotSupportedException("Native1050:0714 interactive entry inside an unowned suspended scheduler requires its outer callback continuation."); // recovery-guard: e1-level-cache-transition
            }, () => HasSpellChoice || HasEffectSelector, resumeAfterCallback, RevealMap, RevealObjects, ApplyPhaseDoorEffect,
            SummonCreatureEffect, beginTargetSpell is null ? null : BeginWorldEffectTarget,
            canPauseExperience && CanSelectEffectItems ? BeginEffectItemSelection : null, invalidateMap, invalidateTile, ApplyWorldTeleport,
            emit => { RequireCreateTraps(); CreateAdjacentTraps(emit); }, CompleteFatalPhaseTransition);
        combatMessages.AddRange(result.Messages);
        return result;
    }
    internal (short Health, bool Suspended) AdvanceWorldEffects(ushort elapsed, short health, bool resumeAfterCallback = false)
    {
        var result = RunWorldEffects(elapsed, health, resumeAfterCallback);
        if (result.Suspended)
        {
            remainingWorldEffectTicks = result.RemainingElapsed; worldEffectSuspended = true;
            resumeWorldEffectAfterCallback = result.ResumeAfterCallback;
            if (HasEffectSelector) AfterEffectSelector(ResumeSchedulerContinuation);
        }
        return (result.Health, result.Suspended);
    }
    void BeginCachedEntry(ushort ticks, Action completeActors, bool canPause)
    {
        var result = ticks == 0 ? default : RunWorldEffects(ticks, unchecked((short)Word(0x4cfc)), canPauseExperience: canPause);
        if (!result.Suspended) { completeActors(); return; }
        cachedEntry = new(result.RemainingElapsed, result.ResumeAfterCallback, completeActors);
        if (HasEffectSelector) AfterEffectSelector(ResumeCachedEntry);
        else finishExperience = ResumeCachedEntry;
    }
    void ResumeCachedEntry()
    {
        var pending = cachedEntry ?? throw new InvalidOperationException("No cached entry is suspended.");
        var result = RunWorldEffects(pending.RemainingTicks, unchecked((short)Word(0x4cfc)), pending.ResumeAfterCallback);
        if (result.Suspended)
        {
            cachedEntry = pending with { RemainingTicks = result.RemainingElapsed, ResumeAfterCallback = result.ResumeAfterCallback };
            if (HasEffectSelector) AfterEffectSelector(ResumeCachedEntry);
            else finishExperience = ResumeCachedEntry;
            return;
        }
        pending.CompleteActors();
        cachedEntry = null;
        pending.CompleteTransition!();
        pending.CompleteCaller?.Invoke();
    }
    void ResumeEntryAcknowledgement(Guid id)
        => RunAtomically(() =>
        {
            var pending = entryAcknowledgement;
            if (pending is null || pending.Id != id) throw new ArgumentException("No matching town-entry acknowledgement is pending.");
            entryAcknowledgement = null;
            pending.Resume();
            // The original0714 continuation can itself pause in02e4 for a spell
            // choice. Transfer0494 and its caller without running either twice.
            if (cachedEntry is { } cached)
                cachedEntry = cached with { CompleteTransition = pending.CompleteTransition, CompleteCaller = pending.CompleteCaller };
            else
            {
                pending.CompleteTransition?.Invoke();
                pending.CompleteCaller?.Invoke();
            }
            return 0;
        });
    internal void SetSchedulerContinuation(Func<bool> resumeCalendar, Action publish, Action? afterResume)
    {
        void Resume()
        {
            if (timedEffectContinuation is { } timed)
                _ = AdvanceTimedEffects(timed.Pointer, 0, unchecked((short)Word(0x4cfc)));
            if (HasEffectSelector || timedEffectContinuation is not null) return;
            if (playerExpiryContinuation is not null) ResumePlayerExpiryCore();
            if (HasSpellChoice || HasEffectSelector || playerExpiryContinuation is not null)
            { if (HasSpellChoice) finishExperience = ResumeSchedulerContinuation; return; }
            if (worldEffectSuspended)
            {
                ushort ticks = remainingWorldEffectTicks; remainingWorldEffectTicks = 0; worldEffectSuspended = false;
                bool resumeCurrent = resumeWorldEffectAfterCallback; resumeWorldEffectAfterCallback = false;
                _ = AdvanceWorldEffects(ticks, unchecked((short)Word(0x4cfc)), resumeCurrent);
            }
            if (HasSpellChoice || HasEffectSelector || worldEffectSuspended) { if (HasSpellChoice) finishExperience = ResumeSchedulerContinuation; return; }
            schedulerContinuation = null;
            bool nativeResult = resumeCalendar();
            if (HasSpellChoice || HasEffectSelector || playerExpiryContinuation is not null || worldEffectSuspended || HasCachedEntryContinuation)
            {
                schedulerContinuation = Resume;
                if (HasSpellChoice && !HasCachedEntryContinuation) finishExperience = ResumeSchedulerContinuation;
                publish(); return;
            }
            // The first completed scheduler owns the observed return, before queued child calls.
            resumedSchedulerResult ??= nativeResult;
            publish(); afterResume?.Invoke();
            if (!HasSpellChoice && !HasEffectSelector && schedulerContinuation is null)
            {
                var finish = finishActionAfterScheduler; finishActionAfterScheduler = null;
                finish?.Invoke(nativeResult);
            }
            FinishEncounterIfReady();
        }
        schedulerContinuation = Resume;
    }
    void ResumeSchedulerContinuation() => schedulerContinuation?.Invoke();
    void FinishEncounterIfReady()
    {
        if (HasSpellChoice || HasEffectSelector || schedulerContinuation is not null) return;
        var encounter = finishEncounter; finishEncounter = null; encounter?.Invoke();
    }
    // shortcut: callers must include their own external presentation state until all command paths use this checkpoint.
    internal Action CaptureRollback()
    {
        var previousWorld = World;
        byte[] data = Data.ToArray();
        var savedItems = items.Checkpoint();
        byte[] savedFreeObjectRecord = freeObjectRecord.ToArray();
        var savedObjects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var savedHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value);
        var savedCache = cache.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var savedDiskCache = diskCache.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort savedNextCache = nextCacheHandle, savedNextDiskCache = nextDiskCacheToken;
        var restorePaint = paintHost?.CaptureRollback();
        var savedExperience = experience; var savedFinishExperience = finishExperience; var savedFinishEncounter = finishEncounter;
        var savedFinishSpell = finishActionAfterScheduler;
        var savedCachedEntry = cachedEntry;
        var savedEntryAcknowledgement = entryAcknowledgement;
        bool savedRunningInput = runningInput;
        int savedDeferredDepth = deferredQueuedInputDepth;
        bool savedAdvancingPlayerExpiry = advancingPlayerExpiry;
        var savedPlayerExpiryContinuation = playerExpiryContinuation;
        var savedSchedulerContinuation = schedulerContinuation;
        bool savedEffectSelectorPending = effectSelectorPending; var savedEffectSelectorContinuation = effectSelectorContinuation;
        ushort savedWorldEffectTicks = remainingWorldEffectTicks;
        bool savedWorldEffectSuspended = worldEffectSuspended;
        var savedTimedEffectContinuation = timedEffectContinuation;
        bool savedResumeWorldEffectAfterCallback = resumeWorldEffectAfterCallback;
        bool? savedResumedSchedulerResult = resumedSchedulerResult;
        MapPosition? savedQueuedDoorTarget = queuedDoorTarget, savedQueuedExamineClient = queuedExamineClient;
        int savedCursorBeeps = CursorBeeps;
        var savedExperienceState = experience?.Checkpoint();
        var previousMessages = combatMessages; string[] savedMessages = combatMessages.ToArray();
        var savedStoryPages = pendingStoryPages.ToArray();
        return () =>
        {
            data.CopyTo(previousWorld.Player.Data, 0);
            items.Restore(savedItems);
            freeObjectRecord = savedFreeObjectRecord;
            foreach (var (index, contents) in savedObjects) contents.CopyTo(previousWorld.MapObjects[index], 0);
            World = previousWorld;
            restorePaint?.Invoke();
            handles = savedHandles;
            cache.Clear(); foreach (var (key, value) in savedCache) cache.Add(key, value);
            diskCache.Clear(); foreach (var (key, value) in savedDiskCache) diskCache.Add(key, value);
            nextCacheHandle = savedNextCache; nextDiskCacheToken = savedNextDiskCache;
            experience = savedExperience; finishExperience = savedFinishExperience; finishEncounter = savedFinishEncounter;
            finishActionAfterScheduler = savedFinishSpell;
            cachedEntry = savedCachedEntry;
            entryAcknowledgement = savedEntryAcknowledgement;
            runningInput = savedRunningInput; deferredQueuedInputDepth = savedDeferredDepth;
            advancingPlayerExpiry = savedAdvancingPlayerExpiry; playerExpiryContinuation = savedPlayerExpiryContinuation;
            effectSelectorPending = savedEffectSelectorPending; effectSelectorContinuation = savedEffectSelectorContinuation;
            schedulerContinuation = savedSchedulerContinuation; remainingWorldEffectTicks = savedWorldEffectTicks;
            worldEffectSuspended = savedWorldEffectSuspended;
            timedEffectContinuation = savedTimedEffectContinuation;
            resumeWorldEffectAfterCallback = savedResumeWorldEffectAfterCallback;
            resumedSchedulerResult = savedResumedSchedulerResult;
            queuedDoorTarget = savedQueuedDoorTarget; queuedExamineClient = savedQueuedExamineClient; CursorBeeps = savedCursorBeeps;
            if (savedExperienceState is { } state) savedExperience!.Restore(state);
            previousMessages.Clear(); previousMessages.AddRange(savedMessages); combatMessages = previousMessages;
            pendingStoryPages.Clear(); pendingStoryPages.AddRange(savedStoryPages);
        };
    }

    internal T RunAtomically<T>(Func<T> operation)
    {
        if (atomicDepth != 0) return operation();
        Action rollback = CaptureRollback();
        var trace = OriginalRandomRules.Trace;
        List<(uint Before, ushort Bound, RandomStep Result)>? draws = trace is null ? null : [];
        var freeObserver = items.FreeObserver;
        List<ushort>? frees = freeObserver is null ? null : [];
        if (draws is not null) OriginalRandomRules.Trace = (before, bound, result) => draws.Add((before, bound, result));
        if (frees is not null) items.FreeObserver = frees.Add;
        atomicDepth++;
        T result;
        try
        {
            result = operation();
        }
        catch
        {
            rollback();
            throw;
        }
        finally { OriginalRandomRules.Trace = trace; items.FreeObserver = freeObserver; atomicDepth--; }
        Exception? observationError = null;
        if (draws is not null) foreach (var draw in draws)
            try { trace!(draw.Before, draw.Bound, draw.Result); } catch (Exception error) { observationError ??= error; }
        if (frees is not null) foreach (ushort handle in frees)
            try { freeObserver!(handle); } catch (Exception error) { observationError ??= error; }
        if (observationError is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(observationError).Throw();
        return result;
    }

    internal SchedulerAdvance AdvanceTurns(ushort elapsed, bool stopOnActivity = false) => RunAtomically(() =>
    {
        resumedSchedulerResult = null;
        DispatchQueuedTime();
        var result = WorldScheduler.Advance(this, items, elapsed, stopOnActivity, DispatchQueuedTime);
        if (schedulerContinuation is null) resumedSchedulerResult = result.NativeResult;
        if (!HasSpellChoice && !HasEffectSelector) DispatchQueuedTime();
        return result;
    });

    // Native1040:03b0 schedules an entry before1020:0800 consumes its queued return.
    internal SchedulerAdvance AdvanceBeforeQueuedMovement(ushort elapsed) => RunAtomically(() =>
    {
        resumedSchedulerResult = null;
        var result = WorldScheduler.Advance(this, items, elapsed, false, DispatchQueuedTime);
        if (!HasSpellChoice && !HasEffectSelector) DispatchQueuedTime();
        return result;
    });

    // Original1522/00e4/0332 schedule before their window caller drains queued input.
    // The latter consumes its own queued chain AFTER each movement's scheduler.
    internal SchedulerAdvance AdvanceItemCommand(ushort elapsed, bool finishInput, bool stopOnActivity = false) => RunAtomically(() =>
    {
        resumedSchedulerResult = null;
        deferredQueuedInputDepth++;
        SchedulerAdvance result;
        try { result = WorldScheduler.Advance(this, items, elapsed, stopOnActivity, finishInput ? FinishItemCommandInput : null); }
        finally { deferredQueuedInputDepth--; }
        if (finishInput && !HasSpellChoice && !HasEffectSelector) FinishItemCommandInput();
        return result;
    });

    internal void FinishItemCommandInput()
    {
        if (Word(0x32c) == 0) return;
        string[] before = combatMessages.ToArray(); combatMessages.Clear();
        deferredQueuedInputDepth++;
        try
        {
            if (finishQueuedInput is not null) finishQueuedInput();
            else DispatchQueuedTimeCore(honorRepeatControl: true);
        }
        finally { deferredQueuedInputDepth--; }
        combatMessages.InsertRange(0, before);
    }

    internal void QueueDoorAction(ushort action, MapPosition target)
    {
        if (action is not (11 or 22)) throw new ArgumentOutOfRangeException(nameof(action));
        if ((uint)target.X >= World.Width || (uint)target.Y >= World.Height) throw new ArgumentOutOfRangeException(nameof(target));
        queuedDoorTarget = target;
        ItemStore.Put(Data, 0x32c, action);
        DispatchQueuedTime();
    }

    internal void QueueMovement(ushort action)
    {
        if (action is not (>= 1 and <= 10 or >= 43 and <= 50)) throw new ArgumentOutOfRangeException(nameof(action));
        if (Word(0x32c) != 0) throw new InvalidOperationException("A queued action is already pending.");
        ItemStore.Put(Data, 0x32c, action);
        DispatchQueuedTime();
    }

    internal void ToggleDoor(MapPosition target)
    {
        if ((uint)target.X >= World.Width || (uint)target.Y >= World.Height) throw new ArgumentOutOfRangeException(nameof(target));
        ApplyDoorAction(24, target);
        DispatchQueuedTime();
    }

    internal void RestUntilHealed(bool finishInput = false, Func<bool>? hasPendingInput = null, Action? onFinished = null) => RestUntilRecovered(mana: false, finishInput, hasPendingInput, onFinished);
    internal void RestUntilMana(bool finishInput = false, Func<bool>? hasPendingInput = null, Action? onFinished = null) => RestUntilRecovered(mana: true, finishInput, hasPendingInput, onFinished);

    void RestUntilRecovered(bool mana, bool finishInput, Func<bool>? hasPendingInput, Action? onFinished)
    {
        if (mana) Data[0x4eb7] |= 0x40;
        bool interrupted = false;
        bool NeedsRecovery() => unchecked((short)Word(mana ? 0x4d00 : 0x4cfc)) < unchecked((short)Word(mana ? 0x4d02 : 0x4cfe));
        bool Continue(bool completed)
        {
            if (!completed) return false;
            if ((!mana && HasNearbyInterruptEntity()) || hasPendingInput?.Invoke() == true)
            { interrupted = true; return false; }
            return true;
        }
        void Finish()
        {
            if (interrupted || NeedsRecovery()) AppendMessage(0x27f);
            if (mana) Data[0x4eb7] &= 0xbf;
            if (finishInput) FinishItemCommandInput();
            onFinished?.Invoke();
        }
        void Rest()
        {
            while (NeedsRecovery())
            {
                var advance = AdvanceItemCommand(mana ? (ushort)600 : (ushort)50, finishInput: false, stopOnActivity: true);
                if (schedulerContinuation is not null)
                {
                    // Native0f85/10f6 observe the scheduler result only after its modal callee returns.
                    finishActionAfterScheduler = completed => { if (Continue(completed)) Rest(); else Finish(); };
                    return;
                }
                if (!Continue(advance.NativeResult)) break;
            }
            Finish();
        }
        Rest();
    }

    // Native1038:1000 is shared by resting and the1020:0ed0 inventory-action continuation.
    internal bool HasNearbyInterruptEntity()
    {
        ushort handle = Word(0x4eba);
        if (handle == 0) return false;
        byte[] list = items.Record(handle);
        int count = ItemStore.Word(list, 0);
        if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
        byte[] graphics = image.Data(image.Segments[20]);
        var player = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        for (int i = 0; i < count; i++)
        {
            byte[] entity = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (entity.Length < 24) throw new InvalidDataException("Truncated creature record.");
            var position = new MapPosition(entity[23], entity[22]);
            if (position.X >= 64 || position.Y >= 64) throw new NotSupportedException("Health-rest creature scan outside the native map is not recovered."); // recovery-guard: e1-creatures
            bool visible = VisibilityRules.HasLineOfSight(position, player,
                point => (graphics[0x10e + Data[0xce2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
            if (!visible) continue;
            int cell = 0xce2 + (position.Y * 64 + position.X) * 3;
            if ((Data[cell + 1] & 4) == 0 &&
                EntityDataRecovery.ReadDisplayRange(image, entity[1]) < MovementRules.GetDistance(position, player)) continue;
            return true;
        }
        return false;
    }

    internal void SearchNearby(bool finishInput = false)
    {
        ushort elapsed = ActionCostRules.ScaleRatio(600, Word(0x4d16), Word(0x4d14));
        var advance = AdvanceItemCommand(elapsed, finishInput: false, stopOnActivity: true);
        void Complete(bool completed)
        {
            if (completed) SearchCurrentNeighborhood(); else AppendMessage(0x27f);
            if (finishInput) FinishItemCommandInput();
        }
        if (schedulerContinuation is not null) finishActionAfterScheduler = Complete;
        else Complete(advance.NativeResult);
    }

    void SearchCurrentNeighborhood()
    {
        int y = Data[0x4d1c], x = Data[0x4d1d];
        int top = y == 0 ? 0 : y - 1, left = x == 0 ? 0 : x - 1;
        int rows = y == 0 || y >= World.Height - 1 ? 2 : 3;
        int columns = x == 0 || x >= World.Width - 1 ? 2 : 3;
        ushort chance = unchecked((ushort)(unchecked((sbyte)Data[0x4ced]) / 2 + 40));
        byte[] categories = image.Data(image.Segments[20]);
        bool found = false;
        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            int tile = top + row, cell = 0xce2 + (tile * 64 + left + column) * 3;
            bool hiddenCategory = categories[0x10f + Data[cell] * 4] == 11 && (Data[cell + 1] & 0x10) != 0;
            if (!hiddenCategory && Data[cell] != 0x19) continue;
            var roll = OriginalRandomRules.Next(ItemStore.Read32(Data, 0x4eb2), 100);
            ItemStore.Put32(Data, 0x4eb2, roll.State);
            if (roll.Value >= chance) continue;
            if (hiddenCategory) { Data[cell + 1] &= 0xef; combatMessages.Add(OriginalTextRecovery.Read(image, 0x23b)); }
            else { Data[cell] = 0x10; combatMessages.Add(OriginalTextRecovery.Read(image, 0x23c)); }
            invalidateTile?.Invoke(new((short)(left + column), (short)tile)); found = true;
        }
        if (found && paintHost?.IsConfigured == true) paintHost.Paint();
    }

    // Native1000:019c dispatches the delayed0x39 action after its preceding event; native1038:04a4 advances the
    // queued duration under DS:4944 so Globs cannot enqueue the same paralysis while that time elapses.
    void DispatchQueuedTime()
    {
        if (deferredQueuedInputDepth != 0 || runningInput || HasEffectSelector || HasCachedEntryContinuation || schedulerContinuation is not null) return;
        DispatchQueuedTimeCore();
    }
    internal void ClearCursorClientInput() { queuedExamineClient = null; CursorBeeps = 0; }
    internal MapPosition? CursorClient => queuedExamineClient;
    internal int CursorBeeps { get; private set; }
    internal void SetExamineClientInput(MapPosition client) { queuedExamineClient = client; CursorBeeps = 0; }
    MapPosition? ReadCursorTile()
    {
        MapPosition client = queuedExamineClient ?? throw new NotSupportedException("Native1058:0066 requires the current host client pointer."); // recovery-guard: e1-examine
        return CursorProjectionRules.FromClient(client.X, client.Y, Word(0x412c), Word(0x412e), Word(0x3d84), Word(0x4be8));
    }

    void DispatchQueuedTimeCore(bool honorRepeatControl = false, bool singleAction = false, ushort? initialAction = null)
    {
        void RequireRepeatControl()
        {
            if (honorRepeatControl && Word(0x330) != 0)
                throw new NotSupportedException("Native1038:04a4 inherited repeat requires its caller-loop continuation around1058:0ff6."); // recovery-guard: e1-hrungnir-amulet-use
        }
        while ((initialAction ?? Word(0x32c)) != 0 && !HasSpellChoice && !HasEffectSelector)
        {
            ushort action = initialAction ?? Word(0x32c);
            if (action == 0x28 && Word(0x330) != 0)
                throw new NotSupportedException("Native1038:04a4 nonmovement Wait repeat requires its potentially unbounded caller continuation around1058:0ff6."); // recovery-guard: e1-calendar
            if (initialAction is null) ItemStore.Put(Data, 0x32c, 0);
            initialAction = null;
            if (action == 0x19) BeginExamine();
            else if (action == 0x1a)
            {
                if (ReadCursorTile() is { } point) _ = Examine(point);
                else CursorBeeps++;
            }
            else if (action is 0x0c or 0x17)
            {
                AppendMessage(action == 0x0c ? (ushort)0x136 : (ushort)0x137);
                SetExamineClientInput(CursorProjectionRules.ToClient(new(Data[0x4d1d], Data[0x4d1c]),
                    Word(0x3d84), Word(0x4be8), Word(0x495e), Word(0x4d68)));
                ItemStore.Put(Data, 0x4eac, Word(0x3d74));
                ItemStore.Put(Data, 0x32a, action == 0x0c ? (ushort)11 : (ushort)22);
                ItemStore.Put(Data, 0x98, 6);
            }
            else if (action is >= 0x0d and <= 0x14 or 0x1b)
            {
                MapPosition client = queuedExamineClient ?? throw new NotSupportedException("Native1040:0eb2 requires the current host client pointer."); // recovery-guard: e1-sort-pack
                var moved = CursorProjectionRules.Move(action, client, new(Data[0x4d1d], Data[0x4d1c]),
                    Word(0x412c), Word(0x412e), Word(0x3d84), Word(0x4be8), Word(0x495e), Word(0x4d68));
                if (moved is { } position)
                {
                    queuedExamineClient = position;
                    if (Word(0x32a) is 11 or 22) ItemStore.Put(Data, 0x32c, Word(0x32a));
                }
                else CursorBeeps++;
            }
            else if (action == 0x15)
            {
                CancelTargetInput(); clearTargetView?.Invoke();
            }
            else if (action is 11 or 22)
            {
                MapPosition? target = queuedDoorTarget ?? ReadCursorTile();
                queuedDoorTarget = null;
                if (target is { } point) ApplyDoorAction(action, point);
                else CursorBeeps++;
            }
            else if (action is >= 1 and <= 10 or >= 43 and <= 50)
            {
                if (dispatchQueuedMovement is null) throw new NotSupportedException($"Merchant-return movement {action} requires an active opening session."); // recovery-guard: e1-calendar
                dispatchQueuedMovement(action);
            }
            else if (action == 0x28)
            {
                WorldScheduler.Advance(this, items, 50, true, DispatchQueuedTime);
            }
            else if (action == 0x29)
            {
                if (ReadCursorTile() is null) CursorBeeps++;
                else throw new NotSupportedException("Native10a8:0332 queued target resolution requires its owning cast continuation for a valid client pointer."); // recovery-guard: e1-spell-dispatch
            }
            else if (action == 0x39)
            {
                ushort elapsed = Word(0x32e);
                if (HasSpellChoice) throw new NotSupportedException("Choose a spell before advancing time."); // recovery-guard: e1-calendar
                if (elapsed != 0) WorldScheduler.RequireSupported(this, items);
                ItemStore.Put(Data, 0x32e, 0); ItemStore.Put(Data, 0x4944, 1);
                void CompleteDelay() { ItemStore.Put(Data, 0x4944, 0); DispatchQueuedTime(); }
                try { WorldScheduler.Advance(this, items, elapsed, false, CompleteDelay); }
                finally { if (schedulerContinuation is null) ItemStore.Put(Data, 0x4944, 0); }
            }
            else throw new NotSupportedException($"Queued action {action:#06x} continuation is still being recovered."); // recovery-guard: e1-calendar
            RequireRepeatControl();
            if (singleAction) return;
        }
    }

    void ApplyDoorAction(ushort action, MapPosition target)
    {
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        ItemStore.Put(Data, 0x98, 0);
        PlayerDoorResult change;
        if (action == 22 && target == origin) change = new(0, 0x1d3, 0);
        else if (MovementRules.GetDistance(origin, target) >= 2) change = new(0, 0x1d1, 0);
        else
        {
            int cell = 0xce2 + (target.Y * 64 + target.X) * 3;
            byte objectIndex = Data[cell + 2];
            byte[]? mapObject = objectIndex == 0 ? null : World.MapObjects.TryGetValue(objectIndex, out var found)
                ? found : throw new InvalidDataException("Door target has an unresolved map object.");
            change = PlayerDoorRules.Apply(action, origin, target, Data[cell], categoriesForDoor(Data[cell]),
                mapObject is null ? (ushort)0 : ItemStore.Word(mapObject, 0),
                mapObject is null ? (ushort)0 : ItemStore.Word(mapObject, 2));
            if (Data[cell] != change.Terrain) { Data[cell] = change.Terrain; invalidateTile?.Invoke(target); }
        }
        if (change.Message is ushort message) combatMessages.Add(OriginalTextRecovery.Read(image, message));
        combatMessages.Add(OriginalTextRecovery.Read(image, 0x154));
        ItemStore.Put(Data, 0x4eac, Word(0x3d72));
        ItemStore.Put(Data, 0x32a, 0);
        if (change.Elapsed == 0) return;
        ushort doorElapsed = ActionCostRules.ScaleRatio(change.Elapsed, Word(0x4d16), Word(0x4d14));
        WorldScheduler.RequireSupported(this, items);
        WorldScheduler.Advance(this, items, doorElapsed, false, DispatchQueuedTime);
    }

    byte categoriesForDoor(byte terrain) => image.Data(image.Segments[20])[0x10f + terrain * 4];

    internal NeImage Image => image;
    internal bool UsesSupportedEntityHandler(byte species) => EntityDataRecovery.UsesDefaultHandler(image, species) || species is 0 or 17 or 36 or 54 or 55 or 74;
    internal void RunHrungnirInteraction(ushort actor, ushort mode)
    {
        byte[] entity = items.Record(actor);
        EntityHandlerRules.RunInteraction(Data, entity, mode, image, combatMessages.Add,
            () => _ = RunEntityTurn(actor),
            target => EntityHostilityActions.Alert(World, items, image, target),
            (_, page) => PresentHrungnirStoryPage(page), PresentLevel20HrungnirPage7);
    }
    void ProjectileFirstHostility(ushort actor) => RunHrungnirInteraction(actor, 3);
    internal void RequireEntityMeleeSupported(byte[] entity) => EntityMeleeActions.RequireSupported(Data, entity, image);
    internal bool RunEntityTurn(ushort actor)
    {
        RequireNoSpellChoice();
        byte[] entity = items.Record(actor);
        byte[] code = image.Data(image.Segments[20]);
        byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        ushort Random(ushort bound)
        {
            var next = OriginalRandomRules.Next(ItemStore.Read32(Data, 0x4eb2), bound); ItemStore.Put32(Data, 0x4eb2, next.State); return next.Value;
        }
        void InvalidateHeading()
        {
            var position = new MapPosition(entity[23],entity[22]);
            if (EntityGraphicsRules.IsVisible(Data,position,EntityDataRecovery.ReadDisplayRange(image,entity[1]),definitions)) invalidateTile?.Invoke(position);
        }
        ThiefTurnActions? thiefActions = entity[1] == 0
            ? new(() => StealFromThiefTarget(entity, Random), item => KeepThiefItem(entity, item),
                () => EscapeThief(actor, entity, definitions, Random), () => EmptyThiefInventory(entity),
                id => combatMessages.Add(OriginalTextRecovery.Read(image, id)))
            : null;
        return EntityHandlerRules.Run(Data, entity, EntityDataRecovery.ReadAwarenessRange(image, entity[1]), definitions, Random,
            routine =>
            {
                if (routine == EntityActionRoutine.AdjacentAction) EntityMeleeActions.Run(Data, items, entity, image, combatMessages, InvalidateHeading);
                else if (routine == EntityActionRoutine.Routine1e62) EntityMeleeActions.RunSpecial(Data, items, entity, image, combatMessages, beforeRangedAnimation, InvalidateHeading);
                else MoveEntity(actor, routine, definitions, Random);
            }, origin => InvalidateEntityMovement(entity, origin, definitions),
            (descriptor, charge) => EntityMeleeActions.Execute(Data, items, entity, image, combatMessages, descriptor, charge, headingChanged: InvalidateHeading), AbsorbGlobFloorItems, thiefActions, beforeRangedAnimation);
    }

    void InvalidateEntityMovement(byte[] entity, MapPosition origin, byte[] definitions)
    {
        // Original10a0:1418 only invalidates changed position/visibility; it does not set seen.
        var current = new MapPosition(entity[23],entity[22]);
        bool seen=(entity[11]&1)!=0;
        bool visible=EntityGraphicsRules.IsVisible(Data,current,EntityDataRecovery.ReadDisplayRange(image,entity[1]),definitions);
        bool InView(MapPosition p)=>p.X>=Word(0x3d84)&&p.X<=Word(0x4dde)&&p.Y>=Word(0x4be8)&&p.Y<=Word(0x3cf6);
        if (origin != current || seen != visible)
        {
            if (seen && InView(origin)) invalidateTile?.Invoke(origin);
            if (visible && InView(current)) invalidateTile?.Invoke(current);
        }
    }

    ushort StealFromThiefTarget(byte[] entity, Func<ushort, ushort> random)
    {
        if (random(2) == 0)
        {
            ushort item = items.PlayerSlot(4);
            if (item == 0) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4)); return 0; }
            byte[] record = items.Record(item);
            if (record[0] == 15)
            {
                ushort[] contents = items.Contents(item).Where(child => child != 0).ToArray();
                if (contents.Length == 0) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4)); return 0; }
                item = contents[random((ushort)contents.Length)];
                items.Remove(items.PlayerSlot(4), item);
            }
            else items.Remove(items.PlayerHandle, item);
            combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d3));
            if ((items.Record(item)[9] & 0x80) != 0)
                ShopEntryRules.CloseContainerWindows(Data, items.Records, item);
            return item;
        }

        ushort wallet = items.PlayerSlot(14);
        if (wallet == 0) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4)); return 0; }
        ushort threshold = unchecked((ushort)(((ushort)(sbyte)Data[0x4cef] >> 2) + ItemStore.Word(Data, 0x4d04) + 0x1e));
        if (threshold < random(100))
        {
            byte[] walletRecord = items.Record(wallet);
            if (walletRecord[0] != 16 || walletRecord[1] != 13)
                throw new NotSupportedException("The player currency destination is not the native subtype13 purse."); // recovery-guard: e1-thief
            ushort[] coins = items.Contents(wallet);
            if (coins.Length != 4) throw new InvalidDataException("The Thief requires the native four-denomination purse.");
            for (int index = 0; index < coins.Length; index++)
            {
                byte[] coin = items.Record(coins[index]);
                if (coin[0] != 18 || coin[1] != index + 1)
                    throw new InvalidDataException("The Thief player purse has a non-native denomination slot.");
            }
            ushort inventory = ItemStore.Word(entity, 8);
            if (inventory == 0) throw new NotSupportedException("The Thief currency destination purse is not initialized."); // recovery-guard: e1-thief
            ushort purse = items.Contents(inventory).FirstOrDefault();
            if (purse == 0 || items.Record(purse)[0] != 16 || items.Record(purse)[1] != 13 || items.Contents(purse).Length != 4)
                throw new NotSupportedException("The Thief currency destination purse is not initialized."); // recovery-guard: e1-thief
            bool stole = false;
            for (int index = 0; index < coins.Length; index++)
            {
                byte[] coin = items.Record(coins[index]); uint quantity = ItemStore.Read32(coin, 18);
                if (quantity == 0) continue;
                stole = true;
                uint share = Math.Min(200, Math.Max(1, quantity / 10));
                ushort temporary = items.CreateThiefCoin((byte)(index + 1), share);
                items.DebitThiefCoin(wallet, coins[index], share);
                if (!items.StackThiefCoin(purse, temporary, PurseAdmissionWarning(purse)))
                    items.StackThiefCoin(wallet, temporary, PurseAdmissionWarning(wallet));
                items.Free(temporary);
            }
            if (stole)
            {
                combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d2));
                return 1;
            }
        }
        combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4));
        return 0;
    }

    void KeepThiefItem(byte[] entity, ushort item)
    {
        ushort inventory = ItemStore.Word(entity, 8);
        if (inventory == 0) { inventory = items.CreateContainer(); ItemStore.Put(entity, 8, inventory); }
        _ = items.Append(inventory, item, false);
    }

    void EmptyThiefInventory(byte[] entity)
    {
        ushort inventory = ItemStore.Word(entity, 8);
        if (inventory == 0) throw new InvalidDataException("The Thief cooldown inventory is missing.");
        if (items.Contents(inventory).Skip(1).Any(items.HasSharedInventoryName))
            throw new NotSupportedException("Native1090:1140/1068:0066 shared name-handle disposal and 10b0:2286 subsequent save require native heap ownership recovery."); // recovery-guard: e1-thief
        foreach (ushort child in items.Contents(inventory).Skip(1))
        {
            if (child == 0) continue;
            items.Remove(inventory, child);
            items.FreeInventory(child);
        }
    }

    void EscapeThief(ushort actor, byte[] entity, byte[] definitions, Func<ushort, ushort> random)
    {
        MapPosition origin = new(entity[23], entity[22]), player = new(Data[0x4d1d], Data[0x4d1c]);
        MapPosition? Sample(byte mode)
        {
            ushort y = random((ushort)World.Height), x = random((ushort)World.Width);
            for (int scanned = 0; scanned < World.Width * World.Height; scanned++)
            {
                var point = new MapPosition((short)x, (short)y);
                int cell = 0xce2 + (y * 64 + x) * 3; byte terrain = Data[cell], index = Data[cell + 2];
                if (TerrainRules.CanEnter(1, terrain, definitions[terrain], Data[0x4037 + terrain], index))
                {
                    bool allowed = true;
                    if ((mode & 1) != 0 && index != 0)
                    {
                        if (!World.MapObjects.TryGetValue(index, out byte[]? obj)) throw new InvalidDataException("Thief escape object index is unresolved.");
                        if (ItemStore.Word(obj, 0) != 0) allowed = false;
                    }
                    if ((mode & 8) != 0 && index != 0 && image.Data(image.Segments[20])[0x10f + terrain * 4] == 11) allowed = false;
                    if ((mode & 4) != 0 && point == player) allowed = false;
                    if (allowed) return point;
                }
                if (++x == World.Width) { x = 0; if (++y == World.Height) y = 0; }
            }
            return null;
        }

        MapPosition? destination = null;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            destination = Sample(13);
            if (destination is null) { destination = Sample(0); break; }
            if (MovementRules.GetDistance(origin, destination.Value) > 10) break;
        }
        if (destination is not MapPosition target) throw new NotSupportedException("The Thief escape destination has no initialized native candidate."); // recovery-guard: e1-thief
        byte targetIndex = Data[0xce4 + (target.Y * 64 + target.X) * 3];
        if (targetIndex != 0)
        {
            if (!World.MapObjects.ContainsKey(targetIndex)) throw new InvalidDataException("Thief escape destination object index is unresolved.");
        }
        RelocateEntity(actor, origin, target, definitions, allowNativeFallbackCollision: true);
        InvalidateEntityMovement(entity, origin, definitions); // Native1090:28cd calls10a0:1418 after escape.
    }

    void AbsorbGlobFloorItems(byte[] entity)
    {
        int cell = 0xce2 + (entity[22] * 64 + entity[23]) * 3;
        byte index = Data[cell + 2];
        if (index == 0) return;
        if (!handles.TryGetValue(index, out ushort handle) || ItemStore.Word(Data, 0x4960 + index * 2) != handle || !World.MapObjects.TryGetValue(index, out byte[]? obj))
            throw new InvalidDataException("Glob floor-item object handle is unresolved.");
        ushort floor = ItemStore.Word(obj, 2);
        if (floor == 0) return;
        ushort loot = ItemStore.Word(entity, 8);
        if (loot == 0) ItemStore.Put(entity, 8, floor); else MergeInventories(loot, floor);
        ItemStore.Put(obj, 2, 0);
    }

    Action<ushort>? PurseAdmissionWarning(ushort handle)
    {
        byte[] purse = items.Record(handle);
        return purse[0] == 16 && purse[1] == 13 ? id =>
        {
            string text = OriginalTextRecovery.Read(image, id);
            if (id is 0x2bd or 0x2be)
            {
                ushort customName = ItemStore.Word(purse, 6);
                if (customName == 0) text += TableItemNameRecovery.ReadBaseName(image, purse, Data);
                else
                {
                    byte[] name = items.Record(customName); int end = Array.IndexOf(name, (byte)0);
                    if (end < 0) throw new InvalidDataException("Unterminated purse name.");
                    text += Encoding.Latin1.GetString(name, 0, end);
                }
            }
            combatMessages.Add(text);
        } : null;
    }

    void MergeInventories(ushort destination, ushort source) =>
        _ = items.MergeOrdinaryInventories(destination, source, (id, failedContainer) =>
        {
            string text = OriginalTextRecovery.Read(image, id);
            if (id is 0x2bd or 0x2be) text += ItemNameRecovery.Read(image, items.Record(failedContainer), Data, items.Records);
            combatMessages.Add(text);
        });

    void MoveEntity(ushort actor, EntityActionRoutine routine, byte[] definitions, Func<ushort, ushort> random)
    {
        byte[] entity = items.Record(actor); MapPosition origin = new(entity[23], entity[22]);
        ushort cost = ActionCostRules.ScaleEntity(50, entity[7], entity[6]);
        void Delay() => ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + cost));
        if (routine == EntityActionRoutine.Hold) { ItemStore.Put32(entity, 14, ItemStore.Read32(Data, 0x3cfa)); return; }
        byte[] traitsCode = image.Data(image.Segments[18]); ushort traits = ItemStore.Word(traitsCode, 0xc9 + entity[1] * 18);
        byte Terrain(MapPosition p) => Data[0xce2 + (p.Y * 64 + p.X) * 3];
        bool CanEnter(MapPosition p, ushort mode)
        {
            if (p.X < 0 || p.X >= World.Width || p.Y < 0 || p.Y >= World.Height) return false;
            byte index = Data[0xce4 + (p.Y * 64 + p.X) * 3];
            return EntityMovementRules.CanEnter(p, World.Width, World.Height, new(Data[0x4d1d], Data[0x4d1c]), Terrain(p), definitions[Terrain(p)],
                index == 0 ? null : ItemStore.Word(World.MapObjects[index], 0), traits, Terrain(origin), mode);
        }
        MapPosition? destination = null;
        if (routine == EntityActionRoutine.RandomStep)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var p = MovementRules.GetDestination((ushort)(random(8) + 1), origin)!.Value;
                if (CanEnter(p, 3)) { destination = p; break; }
            }
        }
        else if (routine == EntityActionRoutine.Routine17c6)
        {
            destination = EntityMovementRules.FollowDirection(origin, entity[21], p => CanEnter(p, 2));
            if (destination is null) entity[21] = 255;
        }
        else if (routine is EntityActionRoutine.PursuePlayer or EntityActionRoutine.PursueStoredPosition)
        {
            var target = routine == EntityActionRoutine.PursuePlayer ? new MapPosition(Data[0x4d1d], Data[0x4d1c]) : new MapPosition(entity[25], entity[24]);
            var pursuit = EntityMovementRules.ChooseStep(origin, target, entity[24], p => CanEnter(p, routine == EntityActionRoutine.PursuePlayer ? (ushort)0 : (ushort)1));
            entity[24] = pursuit.RememberedY; destination = pursuit.Destination;
        }
        else throw new InvalidDataException($"Unknown creature action routine {routine}.");
        if (destination is not MapPosition targetPosition) { Delay(); return; }
        RelocateEntity(actor, origin, targetPosition, definitions, routine);
    }

    void RelocateEntity(ushort actor, MapPosition? origin, MapPosition targetPosition, byte[] definitions, EntityActionRoutine? routine = null,
        bool allowNativeFallbackCollision = false)
    {
        byte[] entity = items.Record(actor), traitsCode = image.Data(image.Segments[18]);
        ushort traits = ItemStore.Word(traitsCode, 0xc9 + entity[1] * 18);
        byte Terrain(MapPosition p) => Data[0xce2 + (p.Y * 64 + p.X) * 3];
        if (Terrain(targetPosition) == 16)
        {
            int cell = 0xce2 + (targetPosition.Y * 64 + targetPosition.X) * 3;
            bool visible = VisibilityRules.HasLineOfSight(new(Data[0x4d1d], Data[0x4d1c]), targetPosition, p => (definitions[Terrain(p)] & 64) == 0);
            var door = EntityMovementRules.ChangeClosedDoor(Data[cell + 1], Data[cell + 2], traits, ItemStore.Read32(entity, 14), entity[7], entity[6], visible);
            Data[cell] = door.Terrain; Data[cell + 1] = door.Flags; ItemStore.Put32(entity, 14, door.Clock);
            invalidateTile?.Invoke(targetPosition); // Native1090:1971 redraws the opened door regardless of actor visibility.
            if (door.Message is ushort message) combatMessages.Add(OriginalTextRecovery.Read(image, message));
            return;
        }
        var indices = Enumerable.Range(0, World.Height * 64).Select(i => Data[0xce4 + i * 3]).ToArray();
        var objects = new MapObjectRecord?[256];
        foreach (var pair in World.MapObjects)
        {
            byte[] obj = pair.Value; ushort contents = ItemStore.Word(obj, 2);
            objects[pair.Key] = new(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6), contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
        }
        var relocation = EntityRelocationRules.Commit(origin, targetPosition, World.Width, World.Height, actor, entity[21], ItemStore.Read32(entity, 14), entity[7], entity[6], indices, objects,
            traitsCode.AsSpan(0x627, 49), allowNativeFallbackCollision);
        var nextObjects = new Dictionary<byte, byte[]>();
        for (int index = 1; index < 256; index++)
        {
            if (objects[index] is not MapObjectRecord obj)
            {
                if (handles.Remove((byte)index, out ushort freed))
                {
                    byte[] removed = World.MapObjects[(byte)index];
                    ushort contents = ItemStore.Word(removed, 2); if (contents != 0) items.FreeInventory(contents);
                    Array.Clear(removed);
                    if (Word(0x4960) == 0)
                    {
                        ItemStore.Put(Data, 0x4960, freed); freeObjectRecord = removed;
                        if (origin == targetPosition) ItemStore.Put(freeObjectRecord, 0, actor);
                    }
                    else items.ObserveExternalFree(freed);
                }
                continue;
            }
            if (!handles.ContainsKey((byte)index))
            {
                _ = TakeFreeObject(out ushort handle);
                handles.Add((byte)index, handle);
            }
            // Native relocation updates retained heap records in place. Callers such as
            // fountain drinking can still hold that record while a summon is placed.
            byte[] raw = World.MapObjects.TryGetValue((byte)index, out var retained) ? retained : new byte[8];
            ItemStore.Put(raw, 0, obj.EntityReference); ItemStore.Put(raw, 2, obj.ContentsReference); raw[4] = obj.Flags4; raw[5] = obj.Flags5; ItemStore.Put(raw, 6, obj.Word6);
            nextObjects.Add((byte)index, raw);
        }
        for (int i = 0; i < indices.Length; i++) Data[0xce4 + i * 3] = indices[i];
        ushort freeObject = Word(0x4960); WriteObjectTable(); ItemStore.Put(Data, 0x4960, freeObject);
        World = World with { MapObjects = nextObjects };
        if (relocation.Success)
        {
            entity[22] = (byte)targetPosition.Y; entity[23] = (byte)targetPosition.X; entity[21] = relocation.Direction; ItemStore.Put32(entity, 14, relocation.Clock);
            if (routine == EntityActionRoutine.PursueStoredPosition && entity[22] == entity[24] && entity[23] == entity[25]) entity[24] = 255;
        }
    }

    internal bool PlayerCarries(byte kind, byte? subtype = null) => PlayerExpiryQueue.PlayerCarries(Data, items, kind, subtype);

    internal ushort ApplyRuneOfReturnEffect(ref uint random) => PlayerExpiryQueue.BeginRuneOfReturn(Data, items, ref random);

    internal ushort RuneReturnDestination()
    {
        ushort current = Word(0x96); int destination = current;
        if (current < 3)
        {
            for (int floor = 3; floor <= 6; floor++)
                if (Word(0x3d8c + floor * 36) != 0 || Word(0x3d8e + floor * 36) != 0) destination = floor;
        }
        else if (current < 7) destination = 2;
        else if (current < 10)
        {
            for (int floor = 10; floor <= 20; floor++)
                if (Word(0x3d8c + floor * 36) != 0 || Word(0x3d8e + floor * 36) != 0) destination = floor;
        }
        else if (current < 21) destination = 9;
        else if (current != 21) throw new NotSupportedException("Rune of Return is outside the recovered level range."); // recovery-guard: e1-player-expiry
        return (ushort)destination;
    }

    // Validate without changing item, RNG, expiry or level state; return the native cached-entry mode.
    internal bool RequireRuneReturnDestination(ushort destination)
    {
        if (destination != RuneReturnDestination()) throw new InvalidDataException("Rune of Return destination changed before transition.");
        ushort current = Word(0x96);
        if (destination == current) return false;
        bool cachedDungeonReturn = current <= 2 && destination is >= 3 and <= 6 ||
            current is >= 7 and <= 9 && destination is >= 10 and <= 20 ||
            current is >= 10 and <= 20 && destination == 9;
        if (cachedDungeonReturn)
        {
            if (!HasDescribedLevelCache(destination) && !(current is >= 10 and <= 20 && destination == 9 && IsFixedCampaignDungeon(9) &&
                Word(0x3d8c + 9 * 36) == 0 && Word(0x3d8e + 9 * 36) == 0))
                throw new NotSupportedException("Rune of Return selected a floor without a resolved cache payload."); // recovery-guard: e1-player-expiry
            if (!CanEnter(destination, 0))
                throw new NotSupportedException("Rune of Return cached-floor transition requires additional world-state integration."); // recovery-guard: e1-player-expiry
        }
        else RequireCanEnter(destination, 0);
        return cachedDungeonReturn;
    }
    internal void EnterRuneReturn(ushort destination)
    {
        bool cachedDungeonReturn = RequireRuneReturnDestination(destination);
        if (destination != Word(0x96)) Enter(destination, 0, 0, runeReturn: cachedDungeonReturn);
    }

    bool IsProceduralRandomEntry(ushort level, ushort entry) => entry == ushort.MaxValue && IsNormalProceduralEntry(level, entry);
    byte[]? DescribedLevelCache(ushort level)
    {
        ushort memory = Word(0x3d8c + level * 36), disk = Word(0x3d8e + level * 36);
        return memory != 0 ? cache.GetValueOrDefault(level) : disk != 0 ? diskCache.GetValueOrDefault(disk) : null;
    }
    bool IsNormalProceduralEntry(ushort level, ushort entry)
    {
        return (entry <= 5 || entry == ushort.MaxValue) && IsProcedural(level) && Word(0x486) == 0 && HasSupportedLevelCache(level);
    }
    bool HasSupportedLevelCache(ushort level)
    {
        ushort memory = Word(0x3d8c + level * 36), disk = Word(0x3d8e + level * 36);
        byte[]? described = DescribedLevelCache(level);
        if (described is not null && described.Length < 4) return false; // recovery-guard: e1-level-cache-transition
        // Native0494 tries the described memory cache, then disk, and constructs
        // after zero clocks or a missing disk file. A dangling memory handle remains unresolved.
        if (memory != 0 && !cache.ContainsKey(level)) return false; // recovery-guard: e1-level-cache-transition
        if (memory == 0 || ItemStore.Read32(cache[level], 0) == 0)
            return disk != 0 ? !diskCache.TryGetValue(disk, out var payload) || payload.Length >= 4 : memory != 0 || !cache.ContainsKey(level); // recovery-guard: e1-level-cache-transition
        return true;
    }
    bool HasPlayerConnection(ushort level, ushort entry)
    {
        if (entry > 5 || Word(0x96) > 21) return false;
        int metadata = 0x3d92 + Word(0x96) * 36;
        for (int index = 0; index < 6; index++)
            if (Data[metadata + index * 4 + 2] == level && Data[metadata + index * 4 + 3] == entry) return true;
        return false;
    }
    // Native097a resolves the current connection record;0494 owns destination capability.
    // The public caller additionally verifies the actual stair/event tile and its coordinates.
    internal bool CanEnterPlayerRoute(ushort level, ushort entry) =>
        (entry == ushort.MaxValue || HasPlayerConnection(level, entry)) && CanEnter(level, entry);
    internal bool CanEnterPlayerStair(ushort level, ushort entry, bool up) =>
        HasPlayerConnection(level, entry) && CanEnter(level, entry, StairRegenerationClock(level, up));
    uint? StairRegenerationClock(ushort level, bool up) =>
        level <= 21 && IsProcedural(level) && Word(0x486) != 0 ? PreviewStairRegenerationClock(up) : null;
    internal void RequirePlayerStair(ushort level, ushort entry, bool up)
    {
        if (!HasPlayerConnection(level, entry))
            throw new NotSupportedException("Native1050:097a player transition requires a current metadata connection to the requested destination and entry."); // recovery-guard: e1-public-stair-transition
        RequireCanEnter(level, entry, StairRegenerationClock(level, up));
    }
    internal void RequirePlayerRoute(ushort level, ushort entry)
    {
        if (entry != ushort.MaxValue && !HasPlayerConnection(level, entry))
            throw new NotSupportedException("Native1050:097a player transition requires a current metadata connection to the requested destination and entry."); // recovery-guard: e1-public-stair-transition
        RequireCanEnter(level, entry);
    }

    bool CanReleaseSourceWorld()
    {
        // Native1050:1b22/1088:0196 serialize and release records, not species handlers.
        // Preflight those shared operations before the first cache or world mutation.
        try
        {
            _ = LevelStorage.Encode(Data, World.MapObjects, index => handles[index], items.Record);
            ushort registry = Word(0x4eba);
            if (registry != 0)
            {
                byte[] list = items.Record(registry);
                if (list.Length < 4 || ItemStore.Word(list, 0) > ItemStore.Word(list, 2) || list.Length < 4 + ItemStore.Word(list, 0) * 2) return false; // recovery-guard: e1-level-cache-transition
                // Unpositioned registered actors survive native1b22; validate references
                // without treating the registry as an additional actor-freeing list.
                for (int index = 0; index < ItemStore.Word(list, 0); index++)
                    _ = items.Record(ItemStore.Word(list, 4 + index * 2));
            }
            return true;
        }
        catch (Exception error) when (error is InvalidDataException or NotSupportedException or ArgumentException or KeyNotFoundException) { return false; } // recovery-guard: e1-level-cache-transition
    }
    bool HasRecoveredLevelConstructor(ushort level) => IsProcedural(level) || IsFixedCampaignDungeon(level) ||
        Word(0x3d86 + level * 36) == 3;
    public bool CanEnter(ushort level, ushort entry) => CanEnter(level, entry, null);
    bool CanEnter(ushort level, ushort entry, uint? regenerationClock)
    {
        if (level > 21 || entry > 5 && entry != ushort.MaxValue) return false;
        if (entry == ushort.MaxValue && !IsProcedural(level)) return false; // recovery-guard: e1-level-cache-transition
        bool regenerate = IsProcedural(level) && Word(0x486) != 0;
        if (!HasRecoveredLevelConstructor(level) || (regenerate ? !HasDiscardableLevelCache(level) : !HasSupportedLevelCache(level))) return false; // recovery-guard: e1-level-cache-transition
        if (IsProcedural(level) && (regenerate ? regenerationClock is null : !IsNormalProceduralEntry(level, entry))) return false; // recovery-guard: e1-level-cache-transition
        byte storyFlags = Data[0x4eb7];
        bool parchmentPromptUnavailable = Word(0x3d86 + level * 36) == 1 && (storyFlags & 8) == 0 &&
            PlayerCarries(20, 1) && (presentAcknowledgement is null || presentStory is null);
        bool storyUnavailable = IsBurnedTown(level) && (storyFlags & 16) == 0 && presentStory is null;
        if (HasSpellChoice || HasEffectSelector || parchmentPromptUnavailable || storyUnavailable || !CanReleaseSourceWorld()) return false;
        // Native0494 destination/cache operations do not depend on an approved source-floor pair.
        try { WorldEffectQueue.RequireSupported(Data, items, image, canPauseExperience: true, canSelectItems: CanSelectEffectItems); PlayerExpiryQueue.RequireSupported(Data, items, canSelectItems: CanSelectEffectItems, canPauseExperience: true); TimedDamageQueue.RequireSupported(Data, items, canSelectItems: CanSelectEffectItems); return true; }
        catch (Exception error) when (error is NotSupportedException or InvalidDataException) { return false; }
    }

    bool HasDiscardableLevelCache(ushort level)
    {
        ushort memory = Word(0x3d8c + level * 36);
        return memory != 0 ? cache.ContainsKey(level) : !cache.ContainsKey(level);
    }

    internal void RequireCanEnter(ushort level, ushort entry, uint? regenerationClock = null)
    {
        if (IsProcedural(level))
        {
            if (entry > 5 && entry != ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(entry));
            if (Word(0x486) != 0 && regenerationClock is null) throw new NotSupportedException("Native1050:0494 regeneration requires the inherited USER stack clock."); // recovery-guard: e1-level-cache-transition
            if (Word(0x486) == 0 && !IsNormalProceduralEntry(level, entry)) throw new NotSupportedException("Native1050:0494 procedural entry requires the described level-cache payload before loading."); // recovery-guard: e1-level-cache-transition
            if (!CanEnter(level, entry, regenerationClock)) throw new NotSupportedException("Procedural entry requires described cache ownership and additional effect or scheduler integration."); // recovery-guard: e1-level-cache-transition
            return;
        }
        if (level > 21) throw new NotSupportedException("Other campaign areas remain outside the connected route.");
        if (entry == ushort.MaxValue && !IsProcedural(level))
            throw new NotSupportedException("Native1058:04f4 fixed-map arrival failure requires1050:0494 output-local stack provenance."); // recovery-guard: e1-level-cache-transition
        if (!HasRecoveredLevelConstructor(level)) throw new NotSupportedException("Native1050:0694 destination constructor for this metadata layout is not recovered."); // recovery-guard: e1-level-cache-transition
        if (!HasSupportedLevelCache(level)) throw new NotSupportedException("Native1050:0494 destination cache requires its represented memory/disk payload operation."); // recovery-guard: e1-level-cache-transition
        if (Word(0x3d86 + level * 36) == 1 && (Data[0x4eb7] & 8) == 0 && PlayerCarries(20, 1) &&
            (presentAcknowledgement is null || presentStory is null))
            throw new NotSupportedException("Town entry with the kind20/subtype1 parchment requires its native prompt and page2 presentation.");
        if (IsBurnedTown(level) && (Data[0x4eb7] & 16) == 0 && presentStory is null)
            throw new NotSupportedException("Burned-town story page3 presentation is not connected here.");
        if (!CanEnter(level, entry)) throw new NotSupportedException("This transition requires additional story, entity or effect state.");
    }

    public void Enter(ushort level, ushort entry, ushort companion = 0) => Enter(level, entry, companion, runeReturn: false);
    internal void EnterStair(ushort level, ushort entry, ushort companion, uint? regenerationClock)
        => Enter(level, entry, companion, runeReturn: false, regenerationClock: regenerationClock);
    void Enter(ushort level, ushort entry, ushort companion, bool runeReturn, bool allowInteractiveEntry = true, uint? regenerationClock = null)
        => RunAtomically(() => { EnterCore(level, entry, companion, runeReturn, allowInteractiveEntry, regenerationClock); return 0; });
    void EnterCore(ushort level, ushort entry, ushort companion, bool runeReturn, bool allowInteractiveEntry, uint? regenerationClock)
    {
        if (runeReturn)
        {
            if (!CanEnter(level, entry)) throw new NotSupportedException("Rune of Return cached-floor transition requires additional world-state integration."); // recovery-guard: e1-player-expiry
        }
        else RequireCanEnter(level, entry, regenerationClock);
        if (Data[0x4eb6] == 1)
        {
            foreach (byte[] mapObject in World.MapObjects.Values)
            {
                ushort actor = ItemStore.Word(mapObject, 0);
                if (items.HasSharedInventoryName(ItemStore.Word(mapObject, 2)) ||
                    actor != 0 && items.HasSharedInventoryName(ItemStore.Word(items.Record(actor), 8)))
                    throw new NotSupportedException("Native1050:1b22/1088:0196 shared name-handle disposal and 10b0:2286 subsequent save require native heap ownership recovery. Save and reload the game, then retry moving."); // recovery-guard: e1-level-cache-transition
            }
        }
        Action? completeTransition = LevelTransitionRules.Enter(Data, level, entry, request =>
        {
            switch (request.Kind)
            {
                case LevelTransitionCall.LeaveStory:
                    if (Word(0x3d86 + Word(0x96) * 36) is 0 or 4)
                        ShopStockOwnershipRules.Transfer(Data, World.MapObjects, true);
                    break;
                case LevelTransitionCall.SaveMemory:
                    ushort oldLevel = Word(0x96);
                    byte[] currentCacheStored = LevelStorage.Encode(Data, World.MapObjects, index => handles[index], items.Record);
                    var allocation = ReserveMemoryCacheHandle(Data);
                    cache[oldLevel] = currentCacheStored;
                    ItemStore.Put(Data, 0x3d8c + oldLevel * 36, allocation.Handle); nextCacheHandle = allocation.Next; return 1;
                case LevelTransitionCall.SaveDisk:
                {
                    ushort diskLevel = Word(0x96), token = ReserveDiskCacheToken();
                    diskCache.Add(token, LevelStorage.Encode(Data, World.MapObjects, index => handles[index], items.Record));
                    ItemStore.Put(Data, 0x3d8e + diskLevel * 36, token);
                    return 1;
                }
                case LevelTransitionCall.FreeWorld:
                    // A public nonmodal inventory host must exit while old-floor
                    // owner records still exist. Detached native component callers
                    // do not supply a host callback.
                    finishInventoryHost?.Invoke();
                    ReleaseSourceWorldRecords(); break;
                case LevelTransitionCall.ClearMap:
                    World = World with { MapObjects = new Dictionary<byte, byte[]>() }; handles.Clear(); break;
                case LevelTransitionCall.LoadGraphics:
                    var graphics = image.Data(image.Segments[20]); int descriptor = ItemStore.Word(graphics, 0xb1 + level * 2);
                    if (descriptor == 0) break; // Native10a0:2149/214b preserves inherited graphics for null descriptors.
                    for (int i = 0; i < 16; i++) Data[0x409e + i] = graphics[descriptor + i * 3];
                    break;
                case LevelTransitionCall.LoadMemory:
                {
                    int cacheOffset = 0x3d8c + level * 36; ushort handle = Word(cacheOffset);
                    if (handle == 0) return 0;
                    if (!cache.TryGetValue(level, out var memoryStored)) throw new InvalidDataException("Memory level-cache handle has no session payload.");
                    uint memoryClock = RestoreCachedLevel(memoryStored);
                    cache.Remove(level); ItemStore.Put(Data, cacheOffset, 0); return memoryClock;
                }
                case LevelTransitionCall.LoadDisk:
                {
                    int cacheOffset = 0x3d8e + level * 36; ushort token = Word(cacheOffset);
                    if (token == 0) return 0;
                    if (!diskCache.TryGetValue(token, out var diskStored)) return 0; // Native OPENFILE=-1 leaves the token for constructor fallback.
                    uint diskClock = RestoreCachedLevel(diskStored);
                    diskCache.Remove(token); ItemStore.Put(Data, cacheOffset, 0); return diskClock;
                }
                case LevelTransitionCall.DiscardMemory:
                    if (!cache.Remove(level)) throw new InvalidDataException("Regeneration memory cache handle has no session payload.");
                    break;
                case LevelTransitionCall.DiscardDisk:
                    if (!diskCache.Remove(request.B))
                    {
                        // Native1010:09dc/115e records DOS file-not-found in CRT error state.
                        ItemStore.Put(Data, 0x896, 2); Data[0x8a4] = 2;
                    }
                    break;
                case LevelTransitionCall.Construct:
                    if (IsProcedural(level))
                    {
                        var dungeon = DungeonLevelBuilder.Create(image, World, items, readLocalClock, startupTimeZone, AppendMessage);
                        World = dungeon.World; handles = dungeon.Handles.ToDictionary(pair => pair.Key, pair => pair.Value); break;
                    }
                    if (IsFixedCampaignDungeon(level))
                    {
                        var dungeon = FixedCampaignDungeonBuilder.Create(image, World, items, AppendMessage);
                        World = dungeon.World; handles = dungeon.Handles.ToDictionary(pair => pair.Key, pair => pair.Value); break;
                    }
                    if (Word(0x3d86 + level * 36) == 3)
                    {
                        uint random = ItemStore.Read32(Data, 0x4eb2);
                        var encounter = SecondAreaBuilder.Create(image, World, items, ref random);
                        World = encounter.World; handles = encounter.Handles.ToDictionary(pair => pair.Key, pair => pair.Value); break;
                    }
                    throw new InvalidDataException("Unknown native1050:0694 level constructor."); // recovery-guard: e1-level-cache-transition
                case LevelTransitionCall.Position:
                    Data.AsSpan(0x4d1c, 2).CopyTo(Data.AsSpan(0x4d1e)); Data[0x4d1d] = (byte)request.A; Data[0x4d1c] = (byte)request.B;
                    var entryPoint = new MapPosition((short)request.A, (short)request.B);
                    short mapWidth = (short)Word(0x482), mapHeight = (short)Word(0x480);
                    ushort clientWidth = Word(0x495e), clientHeight = Word(0x4d68);
                    short viewWidth = (short)Math.Min((int)clientWidth, 64);
                    short viewHeight = (short)Math.Min((int)clientHeight, 64);
                    // Native 0444 keeps the inherited viewport until a margin test requests recentering.
                    short viewLeft = (short)Word(0x3d84), viewTop = (short)Word(0x4be8);
                    var mapView = new MapView(viewLeft, viewTop, viewWidth, viewHeight, (short)Word(0x336), (short)Word(0x334),
                        (short)Word(0x33a), (short)Word(0x338));
                    byte[] viewMap = Data.AsSpan(0xce2, mapHeight * 64 * 3).ToArray();
                    byte[] viewFlags = Enumerable.Range(0, mapHeight * 64).Select(index => viewMap[index * 3 + 1]).ToArray();
                    var position = PositionRules.Commit(entryPoint, entryPoint, mapWidth, mapHeight, mapView, viewFlags, Word(0xb4), 1,
                        allowInheritedView: true, currentRight: Word(0x4dde), currentBottom: Word(0x3cf6));
                    var entryMap = Data.AsSpan(0xce2, mapHeight * 64 * 3);
                    foreach (var (offset, value) in new (int, ushort)[] {
                        (0x495e, clientWidth), (0x4d68, clientHeight),
                        (0x3d84, (ushort)position.View.Left), (0x4be8, (ushort)position.View.Top) }) ItemStore.Put(Data, offset, value);
                    if (position.RightRecomputed) ItemStore.Put(Data, 0x4dde, (ushort)(position.View.Left + position.View.Width));
                    if (position.BottomRecomputed) ItemStore.Put(Data, 0x3cf6, (ushort)(position.View.Top + position.View.Height));
                    VisibilityRules.MarkNearby(entryMap, mapWidth, mapHeight, entryPoint, Word(0x4d20));
                    int entryCell = (entryPoint.Y * 64 + entryPoint.X) * 3;
                    if ((entryMap[entryCell + 1] & 8) != 0)
                    {
                        byte[] roomGraphics = image.Data(image.Segments[20]);
                        byte[] markers = Enumerable.Range(0, 256).Select(index => roomGraphics[0x10d + index * 4]).ToArray();
                        byte[] definitions = Enumerable.Range(0, 256).Select(index => roomGraphics[0x10e + index * 4]).ToArray();
                        RoomRevealRules.Reveal(entryMap, mapWidth, mapHeight, entryPoint, markers, definitions);
                    }
                    invalidateMap?.Invoke();
                    break;
                case LevelTransitionCall.EnterStory:
                    bool canPauseEntry = allowInteractiveEntry && (advancingPlayerExpiry || !runeReturn && schedulerContinuation is null);
                    uint entryNow = ItemStore.Read32(Data, 0x3cfa);
                    ushort entryTicks = request.Value == 0 ? (ushort)0 : unchecked((ushort)((entryNow - Math.Min(request.Value, entryNow)) / 600));
                    // Validate restored callbacks before publishing their modal continuation.
                    if (entryTicks != 0 && (!IsProcedural(level) || Word(0x4de0) != 0))
                    {
                        try { WorldEffectQueue.RequireSupported(Data, items, image, canPauseExperience: canPauseEntry, canSelectItems: canPauseEntry && CanSelectEffectItems); }
                        catch (NotSupportedException error)
                        {
                            string operation = canPauseEntry ? "Native1050:0714 cached effect continuation: " :
                                "Native1050:0714 cached effect entry requires its outer callback continuation: ";
                            throw new NotSupportedException(operation + error.Message, error); // recovery-guard: e1-level-cache-transition
                        }
                    }
                    ItemStore.Put(Data, 0x484, 1); Data[0x4eb7] |= 128;
                    if (Word(0x3d86 + level * 36) is 0 or 4)
                        ShopStockOwnershipRules.Transfer(Data, World.MapObjects, false);
                    ApplyCampaignEntryStory(level, () => CompleteCampaignEntry(level, request.Value, canPauseEntry));
                    break;
                case LevelTransitionCall.PlaceCompanion:
                    PlaceStairCompanion(checked((ushort)request.Value), new((short)request.A, (short)request.B)); break;
                case LevelTransitionCall.FindRandomEntry:
                    uint entryRandom = ItemStore.Read32(Data, 0x4eb2);
                    var entry = FloorPlacementRules.Find(Data.AsSpan(0xce2, World.Height * 192), World.Width, World.Height,
                        new(Data[0x4d1d], Data[0x4d1c]), request.A, index =>
                        {
                            byte[] obj = World.MapObjects[index]; ushort contents = ItemStore.Word(obj, 2);
                            return new(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6),
                                contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
                        }, ref entryRandom);
                    if (entry is null) throw new NotSupportedException("The fixed dungeon has no valid random arrival tile.");
                    ItemStore.Put32(Data, 0x4eb2, entryRandom);
                    return ((uint)(ushort)entry.Value.X) | ((uint)(ushort)entry.Value.Y << 16);
            }
            return 0;
        }, companion, () => HasCachedEntryContinuation, regenerationClock);
        if (completeTransition is not null)
        {
            if (entryAcknowledgement is { } acknowledgement)
                entryAcknowledgement = acknowledgement with { CompleteTransition = completeTransition };
            else cachedEntry = cachedEntry! with { CompleteTransition = completeTransition };
        }
    }

    void CompleteCampaignEntry(ushort level, uint savedClock, bool canPauseEntry)
    {
        // Original1050:082b onward runs only after its modal0714 story prefix returns.
        if (IsProcedural(level))
        {
            var resumed = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
            var resume = DungeonLevelResumeBuilder.Begin(image, Data, items, resumed, handles, savedClock, AppendMessage);
            World = World with { MapObjects = resumed };
            BeginCachedEntry(resume.EffectTicks, resume.Complete, canPauseEntry);
        }
        else
        {
            uint now = ItemStore.Read32(Data, 0x3cfa);
            ushort ticks = savedClock == 0 ? (ushort)0 : unchecked((ushort)((now - Math.Min(savedClock, now)) / 600));
            void CompleteActors()
            {
                ushort registry = Word(0x4eba);
                if (savedClock != 0 && registry != 0)
                {
                    byte[] actors = items.Record(registry);
                    for (int index = 0; index < ItemStore.Word(actors, 0); index++)
                        LevelResumeRules.ResumeEntity(items.Record(ItemStore.Word(actors, 4 + index * 2)), savedClock, now);
                }
                Data[0x4eb7] &= 127; ItemStore.Put(Data, 0x484, 0);
            }
            BeginCachedEntry(ticks, CompleteActors, canPauseEntry);
        }
    }

    void ApplyCampaignEntryStory(ushort level, Action complete)
    {
        if (Word(0x3d86 + level * 36) == 1)
        {
            // Original0765 consumes the first match before076e tests the story flag.
            bool consumed = items.ConsumeFirst(20, 1);
            if (consumed) _ = items.UseMenuEntries(writeMapping: true); //1058:1bae ->1028:04c4, before the modal.
            if (consumed && (Data[0x4eb7] & 8) == 0)
            {
                if (presentAcknowledgement is null || presentStory is null)
                    throw new NotSupportedException("Native1050:0784 town entry requires its modal acknowledgement continuation and page2 presenter."); // recovery-guard: e1-level-cache-transition
                Guid id = Guid.NewGuid();
                entryAcknowledgement = new(id, () =>
                {
                    Data[0x4eb7] |= 8;
                    Data[0x4d30] = 1;
                    presentStory(1, 2);
                    ApplyTownStoryReturn();
                    complete();
                });
                presentAcknowledgement(0x157, 0x36a, () => ResumeEntryAcknowledgement(id));
                return;
            }
            ApplyTownStoryReturn();
        }
        else if (IsBurnedTown(level) && (Data[0x4eb7] & 16) == 0)
        {
            if (presentStory is null) throw new NotSupportedException("Burned-town story page3 presentation is not connected here.");
            Data[0x4d31] = 1;
            presentStory(2, 3);
            Data[0x4eb7] |= 16;
        }
        complete();
    }
    void ApplyTownStoryReturn()
    {
        if ((Data[0x4eb7] & 16) != 0)
        {
            byte[] indices = [Data[0x1d64], Data[0x1e24]];
            if (indices.Any(index => index == 0 || !World.MapObjects.ContainsKey(index)))
                throw new InvalidDataException("Native burned-town event object indices do not resolve in the first area.");
            foreach (byte index in indices)
            {
                byte[] mapObject = World.MapObjects[index];
                mapObject[5] = (byte)((mapObject[5] & 3) | 0x4c);
                ItemStore.Put(mapObject, 6, 0x36b);
            }
        }
        else if ((Data[0x4eb7] & 8) != 0) Data[0x3d94 + Word(0x96) * 36] = 21;
    }
}
