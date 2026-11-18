using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record SpellOptionView(int Index, string Name);
public sealed record SpellChoiceView(ushort Level, SpellOptionView[] Choices);
public sealed record StoryView(ushort Id, string Text, string? Title = null);
public sealed record SpellView(int Index, string Name, int ManaCost, bool CanCast = false);
public sealed record SpellPixelView(short X, short Y, string Color);
public sealed record SpellArcView(short X, short Y, int Radius);
public sealed record ProjectileView(int ResourceIndex, short X, short Y);
public sealed record CastingView(Guid Id, string Phase, int Sequence, short X, short Y, SpellPixelView[] Points, string? Title = null, string? Text = null, int SpellIndex = 0, SpellArcView[]? Arcs = null, bool Appearing = false, ProjectileView? Projectile = null, ushort? ItemHandle = null);
public sealed record ItemView(ushort Handle, string Name, uint Price, bool CanEquip = false, bool CanSell = false,
    bool CanUse = false, ushort[]? EquipmentSlots = null, bool CanIdentify = false, uint IdentificationFee = 0, bool CanOpen = false, ushort? InventorySlot = null);
public sealed record ContainerInventoryView(ushort Handle, string Name, ushort? ParentHandle, ItemView[] Items, ushort SlotCount = 0, bool FixedSlots = false);
public sealed record GearView(ushort Slot, string Label, ushort Handle, string Name, bool CanRemove, bool CanOpen = false);
public sealed record MerchantView(ushort Type, string Name, ItemView[] Stock);
public sealed record MerchantIdentificationView(ushort Handle, string Title, string Text, uint Fee);
public sealed record PartOneEndingView(string Phase, string Title, string Text);
public sealed record ChurchServiceView(ushort Id, string Name, uint Price, bool Enabled = true);
public sealed record ChurchConfirmationView(ushort ServiceId, string Text);
public sealed record ChurchView(string Name, ChurchServiceView[] Services, bool SelectingRemoveCurseTarget = false, ItemView[]? RemoveCurseTargets = null, ChurchConfirmationView? Confirmation = null);
public sealed record BankDepositView(string Title, string Text, bool Deposited);
public sealed record UseMenuView(ushort SelectionIndex, ushort Handle, string Name, bool Enabled);
public sealed record QuantitySelectionView(ushort Handle, string Name, uint Maximum, string DefaultText);
public sealed record JunkSaleView(ushort Handle, uint Price, string Title, string Text, bool IdentificationNotice);
public sealed record MerchantPurchaseView(ushort Handle, uint Price, string Title, string Text);
public sealed record ItemSelectionConfirmationView(string Title, string Text);

public sealed record OpeningSnapshot(short X, short Y, short Health, short MaximumHealth, short Mana, short MaximumMana,
    ushort Level, uint Clock, int[] Calendar, int[] Attributes, bool Female, string Message, uint Wallet, uint Bank, MerchantView? Merchant, ItemView[] Bag, SpellView[] Spells, GearView[] Equipment, ushort Area, StoryView? Story, SpellChoiceView? SpellChoice, string? DeathReason, ItemView[] Ground, CastingView? Casting = null, PartOneEndingView? Ending = null, MerchantIdentificationView? Identification = null, ItemView[]? IdentifyTargets = null, ItemView[]? RemoveCurseTargets = null, ChurchView? Church = null, ContainerInventoryView? Container = null, BankDepositView? BankDeposit = null, JunkSaleView? JunkSale = null, UseMenuView[]? UseMenu = null, QuantitySelectionView? QuantitySelection = null, MerchantPurchaseView? Purchase = null, ItemSelectionConfirmationView? SelectionConfirmation = null, DisarmTargetView? Disarm = null);

public sealed partial class OpeningGameSession
{
    readonly LevelWorld levels;
    readonly LiveSceneGraphics liveGraphics;
    RecoveredOpeningGame world => levels.World;
    readonly byte[] definitions, categories, markers, shopDefinitions;
    readonly bool female;
    readonly NeImage image;
    readonly ItemStore items;
    readonly byte[] itemDefinitions;
    readonly byte[] spellDefinitions;
    readonly ushort[] titleIds;
    readonly object gate = new();
    OpeningSnapshot? queuedMovementSnapshot;
    // shortcut: browser shows one story view; show modeless native pages in callback order until stacked windows are represented.
    StoryView? story;
    readonly Queue<StoryView> pendingStories = new();
    readonly TimeProvider timeProvider;
    readonly TimeProvider animationTimeProvider;
    List<int>? animationClockSamples;
    long animationClockSampleStart;
    internal void EnableAnimationClockTrace() { lock (gate) animationClockSamples ??= []; }
    internal object? ReadAnimationClockTrace()
    {
        lock (gate) return animationClockSamples is null ? null : new
        {
            start = animationClockSampleStart,
            end = animationClockSampleStart + animationClockSamples.Count,
            samples = animationClockSamples.ToArray()
        };
    }
    CastingView? casting;
    (ushort Handle, uint Fee)? merchantIdentification;
    string? partOneEndingPhase;
    bool churchOpen;
    ushort? churchEntryBaseCost;
    ushort churchEnabledServices;
    bool churchCurseSelectionOpen;
    ushort churchCursePreviousMode;
    (ushort ServiceId, Func<OpeningSnapshot> Complete)? churchConfirmation;
    (ushort BaseCost, bool Deposited)? bankDeposit;
    (ushort Handle, uint Price, bool IdentificationNotice, bool RemoveOriginal)? junkSale;
    (ushort Stock, ushort Handle, uint Price, bool RemoveOriginal)? purchase;
    (QuantitySelectionView View, Func<ushort, bool, OpeningSnapshot> Complete)? quantitySelection;
    internal (ushort Handle, bool RemoveOriginal)? LastQuantitySelection { get; private set; }
    readonly List<ushort> openContainers = [];
    // Native child windows are siblings; the browser's active ancestry is separate.
    readonly List<NativeInventoryWindow> inventoryWindows = [];
    readonly List<ushort> inventoryWindowIds = [];
    ushort nextInventoryWindowId = 1;
    bool inventoryWindowsBound;
    ushort inventoryWindowWidth, inventoryWindowHeight;
    internal NativeInventoryWindows InventoryWindows => new(inventoryWindowWidth, inventoryWindowHeight, inventoryWindows.ToArray());
    Action? finishCast;
    (Func<string, OpeningSnapshot>? Complete, bool RefreshMenu)? itemSelection;
    bool selectorExitConfirmation;
    bool orderedItemPending;
    OpeningSnapshot? itemAnimationResult;
    Action? itemCommandRollback;
    List<(uint Before, ushort Bound, RandomStep Result)>? itemCommandDraws;
    Action<uint, ushort, RandomStep>? itemCommandTrace;
    sealed record ItemUseProgress(int NextIndex, int Count, byte[] Planned,
        (ushort Count, ushort First)[] Pages, string[] Messages, bool Parchment, bool ImmediateExecuted, bool TargetProduced,
        CastingView? PendingTarget, bool KeepMessages = false);

    sealed record RunCursor(ushort Action, bool AfterDispatch, string[] Messages);
    RunCursor? running;
    sealed record PaintHost(int[] Client, int[][] Dirty, bool VirtualResources);
    PaintHost? paintHost;
    readonly List<object> paintEvents = [];
    internal IReadOnlyList<object> PaintEvents => paintEvents.ToArray();
    internal object PaintPendingRegions => paintHost is { Dirty.Length: > 0 } host
        ? new Dictionary<string,object> { [Word(0x4eae).ToString()] = host.Dirty }
        : new Dictionary<string,object>();
    internal void ConfigurePaintHost(int[] client, int[][] dirty, bool virtualResources = false)
    {
        if (client.Length != 4 || client[0] != 0 || client[1] != 0 || client[2] <= 0 || client[3] <= 0 || client.Any(value=>value is < short.MinValue or > short.MaxValue))
            throw new ArgumentException("Expected an origin-based signed Win16 client rectangle.");
        if (!virtualResources && Word(0x4eae) == 0) throw new ArgumentException("Native UpdateWindow paint context requires a bound non-null main HWND.");
        foreach (int[] rectangle in dirty)
            if (rectangle.Length != 4 || rectangle.Any(value=>value is < short.MinValue or > short.MaxValue)) throw new ArgumentException("Expected signed Win16 dirty rectangles.");
        paintHost = new(client.ToArray(), [], virtualResources);
        foreach (int[] rectangle in dirty) InvalidatePaint(rectangle);
    }
    void InitializePaintHost()
    {
        // Native new-game/load ends with full invalidation; the port owns a logical
        // client matching its declared viewport and two successful software DCs.
        ConfigurePaintHost([0,0,Word(0x495e)*32,Word(0x4d68)*32],[],virtualResources:true);
        InvalidatePaint(null);
    }
    static int[]? ClipPaint(int[] rectangle, int[] client)
    {
        int left=Math.Max(rectangle[0],client[0]),top=Math.Max(rectangle[1],client[1]),right=Math.Min(rectangle[2],client[2]),bottom=Math.Min(rectangle[3],client[3]);
        return left < right && top < bottom ? [left,top,right,bottom] : null;
    }
    void InvalidatePaint(int[]? rectangle)
    {
        if (paintHost is not { } host) return;
        if (ClipPaint(rectangle ?? host.Client,host.Client) is { } clipped)
            paintHost = host with { Dirty = [.. host.Dirty,clipped] };
    }
    void InvalidatePaintTile(MapPosition point)
        => InvalidatePaint([(point.X-Word(0x3d84))*32,(point.Y-Word(0x4be8))*32,(point.X-Word(0x3d84)+1)*32,(point.Y-Word(0x4be8)+1)*32]);
    void ScrollPaint(int dx, int dy)
    {
        if (paintHost is not { } host || dx == 0 && dy == 0) return;
        paintHost = host with { Dirty = [] };
        foreach (int[] r in host.Dirty) InvalidatePaint([r[0]+dx,r[1]+dy,r[2]+dx,r[3]+dy]);
        int[] c=host.Client;
        if (dx > 0) InvalidatePaint([c[0],c[1],Math.Min(c[2],c[0]+dx),c[3]]);
        else if (dx < 0) InvalidatePaint([Math.Max(c[0],c[2]+dx),c[1],c[2],c[3]]);
        if (dy > 0) InvalidatePaint([c[0],c[1],c[2],Math.Min(c[3],c[1]+dy)]);
        else if (dy < 0) InvalidatePaint([c[0],Math.Max(c[1],c[3]+dy),c[2],c[3]]);
    }
    void PaintBeforeRangedAnimation()
    {
        // Original10a0:1cd1/1cdf: animation option then literal UpdateWindow(main HWND).
        // A software production host owns equivalent resources; raw NULL HWND cannot dispatch.
        if (Word(0xb6) != 0 && (paintHost?.VirtualResources == true || Word(0x4eae) != 0)) PaintWindow();
    }
    void PaintWindow()
    {
        if (paintHost is not { } host)
            throw new NotSupportedException("Native10a0:03aa synchronous scrolling paint requires declared host dirty-region provenance."); // recovery-guard: e1-run-scroll-paint
        if (host.Dirty.Length == 0) return;
        if (Data[0x4eb6] != 1)
            throw new NotSupportedException($"Native1000:0d30 synchronous paint for phase{Data[0x4eb6]} requires its phase-specific painter."); // recovery-guard: e1-run-scroll-paint
        if (!host.VirtualResources) LiveSceneGraphics.RequireNativePaintResources(world.Player.Data);
        int[] dirty=[host.Dirty.Min(r=>r[0]),host.Dirty.Min(r=>r[1]),host.Dirty.Max(r=>r[2]),host.Dirty.Max(r=>r[3])];
        paintHost=host with { Dirty=[] }; // BeginPaint validates, then1106 may invalidate anew after EndPaint.
        liveGraphics.ApplyNormalPaintGameplay(world,items,dirty[0],dirty[1],dirty[2],dirty[3],(l,t,r,b)=>InvalidatePaint([l,t,r,b]));
        if (!host.VirtualResources) paintEvents.Add(new { hwnd=Word(0x4eae),dirtyRect=dirty,viewport=new[]{Word(0x3d84),Word(0x4be8)},mode=0 });
    }


    ProjectileAnimation? projectile;
    int animationStart;
    Guid? completedCast;
    int completedSequence;
    Guid? completedTargetCast;
    MapPosition? completedTargetPosition;
    int AnimationClock()
    {
        var now = animationTimeProvider.GetLocalNow();
        return ((now.Hour * 60 + now.Minute) * 60 + now.Second) * 100 + now.Millisecond / 10;
    }
    int EffectAnimationClock()
    {
        int sample = AnimationClock();
        lock (gate) if (animationClockSamples is not null)
        {
            // Diagnostic input history is bounded; replay callers must reject an evicted prefix.
            if (animationClockSamples.Count == 1_000_000)
            {
                animationClockSamples.RemoveRange(0, 500_000);
                animationClockSampleStart += 500_000;
            }
            animationClockSamples.Add(sample);
        }
        return sample;
    }
    void RequireInput()
    {
        if (running is not null) throw new NotSupportedException("Finish the running command before continuing."); // recovery-guard: e1-calendar
        if (partOneEndingPhase is not null) throw new NotSupportedException("Resolve the Part One ending before continuing.");
        if (casting is not null) throw new NotSupportedException("Finish casting before continuing.");
        if (disarming is not null) throw new NotSupportedException("Finish the native1040:0bf2 Disarm target selection before continuing."); // recovery-guard: e1-disarm-trap
        if (world.Player.Data[0x4eb6] == 4) throw new NotSupportedException("This character has died.");
        if (story is not null) throw new NotSupportedException("Close the story window before continuing.");
        if (levels.HasSpellChoice) throw new NotSupportedException("Choose a spell before continuing.");
        if (merchantIdentification is not null) throw new NotSupportedException("Resolve the merchant identification prompt before continuing.");
        if (churchOpen) throw new NotSupportedException("Close the temple before continuing."); // recovery-guard: e1-church-modal-flow
        if (bankDeposit is not null) throw new NotSupportedException("Resolve the bank dialog before continuing."); // recovery-guard: e1-bank-deposit
        if (quantitySelection is not null) throw new NotSupportedException("Resolve the quantity selection before continuing."); // recovery-guard: e1-container-transfer
        if (junkSale is not null) throw new NotSupportedException("Resolve the pending sale before continuing."); // recovery-guard: e1-town-merchant-dispatch
        if (purchase is not null) throw new NotSupportedException("Resolve the native1020:13bf purchase decision before continuing."); // recovery-guard: e1-town-merchant-dispatch
    }
    internal Span<byte> Data => world.Player.Data;
    internal IReadOnlyDictionary<ushort, byte[]> ItemRecords => items.Records;
    internal IReadOnlyDictionary<byte, ushort> ObjectHandles => levels.ObjectHandles;
    internal object? StepCachePayloads => levels.StepCachePayloads;
    internal void RestoreStepCachePayloads(IReadOnlyDictionary<byte, byte[]> memory, IReadOnlyDictionary<ushort, byte[]> disk,
        ushort nextCacheHandle = 0x4000, ushort nextDiskCacheToken = 1) =>
        levels.RestoreStepCachePayloads(memory, disk, nextCacheHandle, nextDiskCacheToken);
    internal byte[] FreeObjectRecord => levels.FreeObjectRecord;
    internal void RestoreFreeObjectRecord(byte[] record) => levels.RestoreFreeObjectRecord(record);
    internal void ConfigureScheduledQueueAllocationOutcome(Func<bool,int,bool> outcome) => items.ScheduledQueueAllocationOutcome = outcome;
    internal ushort NextHandle => items.NextHandle;
    internal IReadOnlyList<(uint Before, ushort Bound, RandomStep Result)> PendingCommandDraws => itemCommandDraws?.ToArray() ?? [];
    internal IReadOnlyList<string> Messages => levels.Messages;
    internal Span<byte> MapObject(byte index) => world.MapObjects[index];
    Span<byte> Map => world.Player.Data.AsSpan(0xce2, world.Height * 64 * 3);
    MapPosition Position => new(world.Player.Data[0x4d1d], world.Player.Data[0x4d1c]);
    ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(Data[offset..]);

    public OpeningGameSession(NeImage image, byte[] attributes, bool female = false, int startingSpell = 0, uint randomSeed = 0, TimeProvider? timeProvider = null,
        StartupTimeZone? startupTimeZone = null, TimeProvider? animationTimeProvider = null)
        : this(image, CreateInitial(image, attributes, startingSpell), female, timeProvider, startupTimeZone, animationTimeProvider: animationTimeProvider)
    {
        InitializePaintHost();
        items.CreditAdmittedQuantity(0, 1500);
        ItemStore.Put32(world.Player.Data, 0x4eb2, randomSeed);
        var learned = StartingSpellRecovery.ReadLearnedSlots(image);
        StartingSpellRules.Learn(world.Player.Data.AsSpan(0x63a, 432), learned, startingSpell, Word(0x4d04));
        for (int i = 0; i < learned.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(world.Player.Data.AsSpan(0x81c + i * 2), learned[i]);
        world.Player.Data[0x4d22] = female ? (byte)1 : (byte)0;
        world.Player.Data[0x4eb6] = 1;
        if (Word(0x3d88) != 0 || Word(0x4eba) != 0 || Word(0x504) != 0 || Word(0x506) != 0)
            throw new InvalidDataException("Opening session requires its recovered empty entity/effect state.");
    }

    internal OpeningGameSession(NeImage image, RecoveredOpeningGame initial, bool female, TimeProvider? timeProvider, StartupTimeZone? startupTimeZone,
        IReadOnlyDictionary<byte, ushort>? objectHandles = null, ushort? nextHandle = null, TimeProvider? animationTimeProvider = null)
    {
        this.image = image; this.timeProvider = timeProvider ?? TimeProvider.System; this.female = female;
        this.animationTimeProvider = animationTimeProvider ?? this.timeProvider;
        items = new(initial, image, nextHandle);
        levels = new(initial, items, image, objectHandles, readLocalClock: () => this.timeProvider.GetLocalNow().DateTime,
            presentStory: PresentStoryWindow, startupTimeZone: startupTimeZone ?? StartupClockRules.CompiledDefault,
            presentMessageBox: PresentMessageBox, beginTargetSpell: BeginWorldEffectTarget, dispatchQueuedMovement: DispatchQueuedMovement,
            readAnimationClock: EffectAnimationClock, finishInventoryHost: FinishInventoryHost, invalidateTile:InvalidatePaintTile, invalidateMap:()=>InvalidatePaint(null), beforeRangedAnimation:PaintBeforeRangedAnimation);
        liveGraphics = new(image);
        itemDefinitions = ItemDataRecovery.ReadBuilderSegment(image); spellDefinitions = StartingSpellRecovery.ReadTable(image); titleIds = ShopDataRecovery.ReadTitleIds(image);
        shopDefinitions = image.Data(image.Segments[17]);
        var graphics = image.Data(image.Segments[20]);
        definitions = Enumerable.Range(0, 256).Select(i => graphics[0x10e + i * 4]).ToArray();
        categories = Enumerable.Range(0, 256).Select(i => graphics[0x10f + i * 4]).ToArray();
        markers = Enumerable.Range(0, 256).Select(i => graphics[0x10d + i * 4]).ToArray();
    }

    static RecoveredOpeningGame CreateInitial(NeImage image, byte[] attributes, int startingSpell)
    {
        if ((uint)startingSpell >= 6) throw new ArgumentOutOfRangeException(nameof(startingSpell));
        return OpeningGameRecovery.Create(image, attributes);
    }

    internal static OpeningGameSession RestoreApplicationSave(NeImage image, ReadOnlySpan<byte> save, uint randomSeed = 0,
        TimeProvider? timeProvider = null, StartupTimeZone? startupTimeZone = null, TimeProvider? animationTimeProvider = null)
    {
        if (save.Length < 136) throw new InvalidDataException("Truncated native application-save attributes.");
        if (BinaryPrimitives.ReadUInt16LittleEndian(save) == 0x7777 && save[2] == 1 && save[3] <= 1)
            throw new NotSupportedException("Episode Two application-save restoration is not connected.");
        // Saved attributes can be permanently reduced below character-creation limits; Decode restores their current values.
        var baseline = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        var restored = NativeApplicationSaveReader.Decode(save, baseline.Player.Data);
        ushort level = ItemStore.Word(restored.Data, 0x96);
        if (level >= 22) throw new NotSupportedException($"Native application save for level{level} is outside the recovered range.");
        if (restored.Data[0x4d22] > 1) throw new NotSupportedException("Native application-save character appearance is not recovered.");
        short width = checked((short)ItemStore.Word(restored.Data, 0x482)), height = checked((short)ItemStore.Word(restored.Data, 0x480));
        var player = new RecoveredStartingPlayer(restored.Data, ItemStore.Word(restored.Data, 0x4dea), restored.Items, Array.Empty<byte>());
        var world = new RecoveredOpeningGame(player, width, height, new Dictionary<byte, byte[]>());
        var session = new OpeningGameSession(image, world, restored.Data[0x4d22] != 0, timeProvider, startupTimeZone,
            animationTimeProvider: animationTimeProvider);
        ItemStore.Put32(session.Data, 0x4eb2, randomSeed);
        if (restored.RandomState is uint savedRandomState) ItemStore.Put32(session.Data, 0x4eb2, savedRandomState);
        if (restored.StoryFlags is byte storyFlags) session.Data[0x4eb7] = storyFlags;
        session.levels.RestoreApplicationSave((byte)level, restored.CachePayloads[(byte)level], restored.MemoryCaches, restored.DiskCaches);
        session.InitializePaintHost();
        session.RestoreInventoryWindows(restored.Windows);
        if (Word(session.Data, 0x32c) == 0x29)
        {
            ushort spell = Word(session.Data, 0x830);
            ItemStore.Put(session.Data, 0x32c, 0);
            ItemStore.Put(session.Data, 0x830, 0xffff);
            _ = session.CastSpell(spell);
        }
        _ = session.Snapshot();
        _ = session.Scene();
        return session;
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    bool TryConnection(MapPosition position, out ushort destination, out ushort entry)
    {
        for (int i = 0; i < 6; i++)
        {
            int offset = 0x3d86 + Word(0x96) * 36 + 12 + i * 4;
            if (Data[offset] == position.Y && Data[offset + 1] == position.X)
            { destination = Data[offset + 2]; entry = Data[offset + 3]; return true; }
        }
        destination = entry = 0; return false;
    }
    // Native1040:0000 actions9/10 read the stair gate from the player's own cell before connection lookup.
    StairEntry EvaluateStair(ushort action)
    {
        int offset = (Position.Y * 64 + Position.X) * 3;
        byte index = Map[offset + 2];
        ushort? occupant = index == 0 ? null : BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]);
        return MovementEntryRules.EvaluateStair(action, Map[offset], Word(0x332), occupant);
    }
    public bool Supports(ushort action) => Supports(action, false);
    bool Supports(ushort action, bool queuedMovement)
    {
        if (partOneEndingPhase is not null || churchOpen || bankDeposit is not null || junkSale is not null || purchase is not null || quantitySelection is not null || !queuedMovement && casting is not null || story is not null && !(queuedMovement && (levels.IsItemCommandInput || running is not null)) || merchantIdentification is not null || levels.HasSpellChoice || world.Player.Data[0x4eb6] == 4 && !(queuedMovement && running is not null) || action is not (>= 1 and <= 10 or >= 43 and <= 50)) return false;
        if (action is 9 or 10)
        {
            var stair = EvaluateStair(action);
            if (stair.Route == MovementEntryRoute.Encounter)
            {
                return true;
            }
            return stair.Route == MovementEntryRoute.Stopped ||
                stair.Route == MovementEntryRoute.Terrain && TryConnection(Position, out ushort stairDestination, out ushort stairEntry) && levels.CanEnterPlayerRoute(stairDestination, stairEntry);
        }
        var target = MovementRules.GetBoundedDestination(action, Position, world.Width, world.Height, 0)!.Value.Position;
        int offset = (target.Y * 64 + target.X) * 3;
        byte index = Map[offset + 2];
        if (index != 0)
        {
            ushort occupant = BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]);
            if (occupant != 0) return true;
        }
        if ((Map[offset + 1] & 1) == 0) return true;
        if (categories[Map[offset]] == 11) return levels.SupportsTrap(index, target);
        if (index != 0 && world.MapObjects[index][5] >> 2 == 7)
            return TryConnection(target, out ushort destination, out ushort entry) && levels.CanEnterPlayerRoute(destination, entry);
        if (index != 0 && world.MapObjects[index][5] >> 2 == 19 && ItemStore.Word(world.MapObjects[index], 6) == 0x36b)
            return TryConnection(target, out ushort destination, out ushort entry) && levels.CanEnterPlayerRoute(destination, entry);
        if (index != 0 && world.MapObjects[index][5] >> 2 == 9 && Word(0x96) == 1 && ItemStore.Word(world.MapObjects[index], 6) == 1) return true;
        byte eventType = index == 0 ? (byte)0 : (byte)(world.MapObjects[index][5] >> 2);
        if (eventType == 5) return true;
        return categories[Map[offset]] != 11 && index != 0 && (eventType is 1 or 2 or 3 or 4 or 6 or 8 or 12 or 13 or 14 or 15 or 16 or 17 or 18);
    }

    Action CapturePresentationRollback()
    {
        StoryView? previousStory = story;
        StoryView[] previousPending = pendingStories.ToArray();
        var previousDisarming = disarming;
        var previousRunning = running;
        var previousPaintHost = paintHost;
        var previousPaintEvents = paintEvents.ToArray();
        var previousCasting = casting; var previousFinishCast = finishCast; var previousProjectile = projectile;
        var previousItemSelection = itemSelection;
        bool previousSelectorExitConfirmation = selectorExitConfirmation;
        ushort[] previousContainers = openContainers.ToArray();
        var previousWindows = inventoryWindows.ToArray();
        var previousWindowIds = inventoryWindowIds.ToArray();
        ushort previousNextWindowId = nextInventoryWindowId;
        bool previousWindowsBound = inventoryWindowsBound;
        ushort previousWindowWidth = inventoryWindowWidth, previousWindowHeight = inventoryWindowHeight;
        var previousIdentification = merchantIdentification; var previousEnding = partOneEndingPhase; bool previousChurch = churchOpen, previousChurchCurseSelection = churchCurseSelectionOpen;
        ushort previousChurchCurseMode = churchCursePreviousMode;
        var previousBankDeposit = bankDeposit;
        var previousChurchEntryBaseCost = churchEntryBaseCost;
        ushort previousChurchEnabledServices = churchEnabledServices;
        var previousChurchConfirmation = churchConfirmation;
        var previousJunkSale = junkSale;
        var previousPurchase = purchase;
        var previousQuantitySelection = quantitySelection;
        var previousQuantityResult = LastQuantitySelection;
        var previousTransferTail = LastTransferTail;
        int previousAnimationStart = animationStart, previousCompletedSequence = completedSequence;
        var previousCompletedCast = completedCast; var previousCompletedTargetCast = completedTargetCast;
        var previousCompletedTargetPosition = completedTargetPosition;
        bool previousOrderedAnimation = orderedItemPending;
        var previousItemAnimationResult = itemAnimationResult;
        var previousItemRollback = itemCommandRollback;
        var previousItemDraws = itemCommandDraws;
        var previousItemTrace = itemCommandTrace;
        return () =>
        {
            story = previousStory;
            pendingStories.Clear();
            foreach (var pending in previousPending) pendingStories.Enqueue(pending);
            disarming = previousDisarming;
            running = previousRunning;
            paintHost = previousPaintHost; paintEvents.Clear(); paintEvents.AddRange(previousPaintEvents);
            casting = previousCasting; finishCast = previousFinishCast; projectile = previousProjectile;
            itemSelection = previousItemSelection;
            selectorExitConfirmation = previousSelectorExitConfirmation;
            openContainers.Clear(); openContainers.AddRange(previousContainers);
            inventoryWindows.Clear(); inventoryWindows.AddRange(previousWindows);
            inventoryWindowIds.Clear(); inventoryWindowIds.AddRange(previousWindowIds); nextInventoryWindowId = previousNextWindowId;
            inventoryWindowsBound = previousWindowsBound;
            inventoryWindowWidth = previousWindowWidth; inventoryWindowHeight = previousWindowHeight;
            merchantIdentification = previousIdentification; partOneEndingPhase = previousEnding;
            churchOpen = previousChurch;
            churchCurseSelectionOpen = previousChurchCurseSelection;
            churchCursePreviousMode = previousChurchCurseMode;
            bankDeposit = previousBankDeposit;
            churchEntryBaseCost = previousChurchEntryBaseCost;
            churchEnabledServices = previousChurchEnabledServices;
            churchConfirmation = previousChurchConfirmation;
            junkSale = previousJunkSale;
            purchase = previousPurchase;
            quantitySelection = previousQuantitySelection;
            LastQuantitySelection = previousQuantityResult;
            LastTransferTail = previousTransferTail;
            animationStart = previousAnimationStart; completedSequence = previousCompletedSequence;
            completedCast = previousCompletedCast; completedTargetCast = previousCompletedTargetCast;
            completedTargetPosition = previousCompletedTargetPosition;
            orderedItemPending = previousOrderedAnimation; itemAnimationResult = previousItemAnimationResult;
            itemCommandRollback = previousItemRollback; itemCommandDraws = previousItemDraws; itemCommandTrace = previousItemTrace;
        };
    }

    OpeningSnapshot AtomicCommand(Func<OpeningSnapshot> operation, bool itemCommand = false, bool itemContinuation = false)
    {
        Action rollbackPresentation = CapturePresentationRollback();
        Action? rollbackCommand = itemContinuation ? itemCommandRollback : null;
        if (itemCommand && rollbackCommand is null)
        {
            Action rollbackWorld = levels.CaptureRollback();
            rollbackCommand = () => { rollbackWorld(); rollbackPresentation(); };
        }
        var trace = OriginalRandomRules.Trace;
        List<(uint Before, ushort Bound, RandomStep Result)>? draws = trace is null ? null : [];
        if (draws is not null) OriginalRandomRules.Trace = (before, bound, result) => draws.Add((before, bound, result));
        try
        {
            var result = levels.RunAtomically(operation);
            if (orderedItemPending || running is not null)
            {
                itemCommandRollback ??= rollbackCommand ?? throw new InvalidOperationException("Suspended command continuation lacks its command checkpoint.");
                if (draws is not null)
                {
                    itemCommandTrace ??= trace;
                    itemCommandDraws = [.. itemCommandDraws ?? [], .. draws];
                }
            }
            else
            {
                var listener = itemCommandTrace ?? trace;
                if (itemCommandDraws is not null) foreach (var draw in itemCommandDraws) listener!(draw.Before, draw.Bound, draw.Result);
                if (draws is not null) foreach (var draw in draws) listener!(draw.Before, draw.Bound, draw.Result);
                itemCommandRollback = null; itemCommandDraws = null; itemCommandTrace = null;
            }
            return result;
        }
        catch (NotSupportedException)
        {
            rollbackPresentation();
            rollbackCommand?.Invoke(); // Command-start restore must run AFTER the nested per-frame rollback.
            throw;
        }
        finally { OriginalRandomRules.Trace = trace; }
    }

    public OpeningSnapshot Run(ushort direction)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                RequireInput();
                if (direction is < 1 or > 8) throw new ArgumentOutOfRangeException(nameof(direction));
                paintEvents.Clear();
                running = new((ushort)(direction + 42), false, []);
                ItemStore.Put(Data, 0x330, 1); ItemStore.Put(Data, 0x332, 1);
                levels.BeginRunningInput();
                return ContinueRunning();
            }, itemCommand: true);
        }
    }
    OpeningSnapshot ContinueRunning()
    {
        while (running is { } cursor)
        {
            if (levels.HasSpellChoice) return SnapshotCore("");
            if (!cursor.AfterDispatch)
            {
                running = cursor with { AfterDispatch = true };
                if (cursor.Action is >= 1 and <= 10 or >= 43 and <= 50) _ = MoveCore(cursor.Action, false);
                else { levels.ClearMessages(); levels.DispatchRunningAction(cursor.Action); }
                if (levels.HasSpellChoice) return SnapshotCore("");
            }
            cursor = running!;
            string[] messages = [.. cursor.Messages, .. levels.Messages];
            ushort action = cursor.Action;
            if (Word(0x330) != 0)
            {
                ItemStore.Put(Data, 0x332, 0);
                if (levels.HasActiveObjectNearby()) ItemStore.Put(Data, 0x330, 0);
            }
            else
            {
                action = Word(0x32c); ItemStore.Put(Data, 0x32c, 0);
            }
            if (action == 0)
            {
                running = null; levels.EndRunningInput(); levels.ClearMessages();
                foreach (string message in messages.Reverse()) levels.PrependMessage(message);
                return SnapshotCore("");
            }
            running = new(action, false, messages);
        }
        return SnapshotCore("");
    }

    internal OpeningSnapshot MovePlayerInput(ushort action)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (action == 40)
            {
                if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before waiting."); // recovery-guard: e1-calendar
                levels.ClearMessages();
                // Native1038:068a passes50 directly; waiting is independent of movement speed.
                levels.AdvanceTurns(50, true);
                return SnapshotCore("");
            }
            if (action == 59)
            {
                if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before resting.");
                levels.ClearMessages(); levels.RestUntilHealed();
                return SnapshotCore("");
            }
            if (action == 80)
            {
                if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before resting.");
                levels.ClearMessages(); Data[0x4eb7] |= 0x40;
                try
                {
                    while (unchecked((short)Word(0x4d00)) < unchecked((short)Word(0x4d02)) && levels.AdvanceTurns(600, true).NativeResult) { }
                    if (unchecked((short)Word(0x4d00)) < unchecked((short)Word(0x4d02))) levels.AppendMessage(0x27f);
                }
                finally { Data[0x4eb7] &= 0xbf; }
                return SnapshotCore("");
            }
            if (action == 42)
            {
                if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before searching.");
                levels.ClearMessages(); levels.SearchNearby(); return SnapshotCore("");
            }
            if (Word(0x5ae) == 0xffff && action is >= 1 and <= 10 or >= 43 and <= 50) RequirePlayerInputRoute(action);
            return Move(action);
            });
        }
    }

    internal OpeningSnapshot RunQueuedMovement(ushort action)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                queuedMovementSnapshot = null;
                levels.QueueMovement(action);
                return queuedMovementSnapshot ?? SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot InteractDoor(ushort action, int x, int y)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                RequireInput();
                if (action is not (11 or 22 or 24)) throw new ArgumentOutOfRangeException(nameof(action));
                if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
                if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before interacting with a door."); // recovery-guard: e1-calendar
                levels.ClearMessages();
                var target = new MapPosition((short)x, (short)y);
                if (action == 24) levels.ToggleDoor(target); else levels.QueueDoorAction(action, target);
                return SnapshotCore("");
            });
        }
    }
    void RequirePlayerInputRoute(ushort action)
    {
        if (action is 9 or 10)
        {
            if (EvaluateStair(action).Route == MovementEntryRoute.Terrain && TryConnection(Position, out ushort destination, out ushort entry))
                levels.RequirePlayerRoute(destination, entry);
            return;
        }
        var target = MovementRules.GetBoundedDestination(action, Position, world.Width, world.Height, 0)!.Value.Position;
        int offset = (target.Y * 64 + target.X) * 3; byte index = Map[offset + 2];
        if (index != 0 && ItemStore.Word(world.MapObjects[index], 0) != 0) return;
        if (categories[Map[offset]] == 11)
        {
            levels.RequirePlayerTrapDestination(index, target); return;
        }
        if (index == 0) return;
        byte eventType = (byte)(world.MapObjects[index][5] >> 2);
        if ((eventType is 7 or 19) && (eventType != 19 || ItemStore.Word(world.MapObjects[index], 6) == 0x36b) &&
            TryConnection(target, out ushort linkedDestination, out ushort linkedEntry))
            levels.RequirePlayerRoute(linkedDestination, linkedEntry);
    }

    // Internal replay entry; the public HTTP player-input path uses MovePlayerInput.
    internal OpeningSnapshot Move(ushort action)
    {
        lock (gate)
        {
            return AtomicCommand(() => MoveCore(action, true));
        }
    }
    void DispatchQueuedMovement(ushort action)
    {
        if (!System.Threading.Monitor.IsEntered(gate)) throw new InvalidOperationException("Queued movement must run inside an opening-session command.");
        queuedMovementSnapshot = MoveCore(action, false);
    }
    OpeningSnapshot MoveCore(ushort action, bool requireInput)
    {
            if (requireInput) RequireInput();
            if (action is not (>= 1 and <= 10 or >= 43 and <= 50)) throw new ArgumentOutOfRangeException(nameof(action));
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before moving.");
            if (action is 9 or 10) return UseStair(action);
            if (!Supports(action, !requireInput))
            {
                var failedTarget = MovementRules.GetBoundedDestination(action, Position, world.Width, world.Height, 0)!.Value.Position;
                int failedOffset = (failedTarget.Y * 64 + failedTarget.X) * 3;
                byte failedIndex = Map[failedOffset + 2];
                if (categories[Map[failedOffset]] == 11)
                    throw new NotSupportedException("This trap or its destination is outside the recovered dungeon route.");
                if (failedIndex != 0 && world.MapObjects[failedIndex][5] >> 2 == 7 && TryConnection(failedTarget, out ushort destination, out ushort entry))
                    levels.RequireCanEnter(destination, entry);
                if (failedIndex != 0 && world.MapObjects[failedIndex][5] >> 2 == 19 && ItemStore.Word(world.MapObjects[failedIndex], 6) == 0x36b &&
                    TryConnection(failedTarget, out ushort highwayDestination, out ushort highwayEntry))
                    levels.RequireCanEnter(highwayDestination, highwayEntry);
                throw new NotSupportedException("This tile's story, shop or encounter interaction is still being reconstructed.");
            }
            levels.ClearMessages();
            var origin = Position;
            ushort originalViewLeft = Word(0x3d84), originalViewTop = Word(0x4be8);
            var target = MovementRules.GetBoundedDestination(action, origin, world.Width, world.Height, 0)!.Value.Position;
            int offset = (target.Y * 64 + target.X) * 3; byte index = Map[offset + 2];
            byte[]? obj = index == 0 ? null : world.MapObjects[index];
            var plan = PlayerStepRules.Evaluate(action, origin, world.Width, world.Height, Map[offset], Map[offset + 1], index,
                obj is null ? null : BinaryPrimitives.ReadUInt16LittleEndian(obj), obj is null ? null : BinaryPrimitives.ReadUInt16LittleEndian(obj.AsSpan(2)),
                Map[(origin.Y * 64 + origin.X) * 3 + 1], running is null ? (ushort)0 : Word(0x330), Word(0x332), Word(0xb2), definitions, categories, Data.Slice(0x4037, 256));
            if (running is not null) ItemStore.Put(Data, 0x330, plan.Repeat);
            if (plan.Route == PlayerStepRoute.Encounter) { levels.BumpAndAdvance(index); return SnapshotCore(""); }
            // SnapshotCore reports the destination's floor pile; reject an unrecovered name before movement or time changes.
            if (plan.Route == PlayerStepRoute.Commit && obj is not null)
            {
                ushort floor = ItemStore.Word(obj, 2);
                if (floor != 0) foreach (ushort handle in items.Contents(floor)) _ = ItemName(handle);
            }
            var movement = PlayerMovementRules.Complete(plan, origin, action, Word(0x4d18), Word(0x4d16), Word(0x4d14));
            Map[offset] = plan.Terrain;
            if (movement.Previous is MapPosition previous)
            {
                levels.CommitOrdinaryPosition(previous, movement.Current);
            }
            string message = requireInput && plan.Route == PlayerStepRoute.Stopped ? "That way is blocked." : "";
            string? merchantNotice = null;
            bool entryQueuesReturn = false, enteredLevel = false;
            bool categoryElevenTrapTypeTwelve = (plan.Flags & 1) != 0 && categories[plan.Terrain] == 11 && obj is not null && (obj[4] & 0x7f) == 12;
            ushort? scheduledElapsed = null;
            foreach (var request in movement.Requests)
            {
                if (request.Kind == MovementRequestKind.RedrawDoor)
                    InvalidatePaint([(target.X-originalViewLeft)*32,(target.Y-originalViewTop)*32,(target.X-originalViewLeft+1)*32,(target.Y-originalViewTop+1)*32]);
                else if (request.Kind == MovementRequestKind.InvalidateMap) InvalidatePaint(null);
                else if (request.Kind == MovementRequestKind.InvalidatePlayerArea)
                {
                    ScrollPaint((originalViewLeft-Word(0x3d84))*32,(originalViewTop-Word(0x4be8))*32);
                    int radius=Word(0x4d20),x=Data[0x4d1d],y=Data[0x4d1c],left=Word(0x3d84),top=Word(0x4be8);
                    InvalidatePaint([(x-radius-left)*32,(y-radius-top)*32,(Math.Min(x+radius,world.Width)+1-left)*32,(Math.Min(y+radius,world.Height)+1-top)*32]);
                }
                else if (request.Kind == MovementRequestKind.RevealRoom) RoomRevealRules.Reveal(Map, world.Width, world.Height, movement.Current, markers, definitions);
                else if (request.Kind == MovementRequestKind.MarkNearby) VisibilityRules.MarkNearby(Map, world.Width, world.Height, movement.Current, Word(0x4d20));
                else if (request.Kind == MovementRequestKind.TileEvent)
                {
                    if (categories[Map[offset]] == 11) message = string.Join("\r\n", levels.TriggerTrap(index));
                    else
                    {
                        BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x330), 0);
                        int eventType = obj![5] >> 2;
                        if (eventType is 1 or 3 or 4 or 6 or 15 or 16 or 17 or 18)
                        {
                            EnterMerchant(obj, eventType switch { 1 => (ushort)2, 3 => (ushort)0, 4 => (ushort)1, 6 => (ushort)3,
                                15 => (ushort)4, 16 => (ushort)5, 17 => (ushort)6, _ => (ushort)7 });
                            if (Word(0x508) != 0) { merchantNotice = levels.Messages[^1]; entryQueuesReturn = true; }
                        }
                        else if (eventType == 12)
                        {
                            // Native non-trap jump-table entry1088:1718+22 is18d5 (no event).
                            // Trap kind12 is dispatched separately by the category-eleven arm.
                        }
                        else if (eventType == 5)
                        {
                            if (Word(0x508) != 0)
                            {
                                entryQueuesReturn = true;
                                merchantNotice = OriginalTextRecovery.Read(image, 0x2b5);
                                ItemStore.Put(Data, 0x32c, ShopEntryRules.ReturnDirection(Data));
                            }
                            else
                            {
                                churchOpen = true;
                                churchEntryBaseCost = checked((ushort)(50 + plan.DoorCost));
                                churchEnabledServices = 0xfff;
                                bool fullHealth = Word(0x4cfc) == Word(0x4cfe);
                                if (fullHealth) churchEnabledServices &= 0xff0;
                                ItemStore.Put(Data, 0xcc2, fullHealth ? (ushort)0xd0 : (ushort)0xcc);
                                for (int attribute = 0; attribute < 4; attribute++)
                                    if (unchecked((sbyte)Data[0x4cf0 + attribute]) >= 0 && unchecked((sbyte)Data[0x4cf4 + attribute]) >= 0)
                                        churchEnabledServices &= unchecked((ushort)~(1 << (7 + attribute)));
                                if (Word(0x4d2a) == 0) churchEnabledServices &= 0x7ff;
                                if (!TimedDamageQueue.ContainsType(Data, items, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32) &&
                                    !TimedDamageQueue.ContainsType(Data, items, TimedDamageQueue.FastPointer, TimedDamageQueue.Damage32))
                                    churchEnabledServices &= 0xfdf;
                            }
                        }
                        else if (eventType == 2)
                        {
                            if (Word(0x508) != 0)
                            {
                                entryQueuesReturn = true;
                                merchantNotice = OriginalTextRecovery.Read(image, 0x2b5);
                                ItemStore.Put(Data, 0x32c, ShopEntryRules.ReturnDirection(Data));
                            }
                            else bankDeposit = (checked((ushort)(50 + plan.DoorCost)), false);
                        }
                        else if (obj[5] >> 2 == 7)
                        {
                            if (!TryConnection(target, out ushort destination, out ushort entry)) throw new InvalidDataException("Unresolved area connection.");
                            levels.RequireCanEnter(destination, entry);
                            levels.Enter(destination, entry); enteredLevel = true;
                        }
                        else if (obj[5] >> 2 == 19)
                        {
                            if (Word(0x96) != 1 || ItemStore.Word(obj, 6) != 0x36b)
                                throw new NotSupportedException("Only the recovered Bjarnarhaven highway event is connected.");
                            if (!TryConnection(target, out ushort destination, out ushort entry)) throw new InvalidDataException("Unresolved highway connection.");
                            levels.RequireCanEnter(destination, entry);
                            ItemStore.Put32(Data, 0x3cfa, unchecked(ItemStore.Read32(Data, 0x3cfa) + 0x000d2f00));
                            Data[0x4c52]++;
                            for (int hour = 0; hour < 24; hour++)
                            {
                                levels.RecoverNegativeAttributes();
                                if (unchecked((short)Word(0x4d00)) < unchecked((short)Word(0x4d02)))
                                    ItemStore.Put(Data, 0x4d00, unchecked((ushort)(Word(0x4d00) + 1)));
                            }
                            ItemStore.Put(Data, 0x4cfc, Word(0x4cfe));
                            levels.Enter(destination, entry); enteredLevel = true;
                            levels.AfterEntry(() => story = new(0x36b, OriginalTextRecovery.Read(image, 0x36b), OriginalTextRecovery.Read(image, 0x157)));
                        }
                        else if (obj[5] >> 2 == 9)
                        {
                            string text = StoryTextRecovery.Read(image, ItemStore.Word(obj, 6), female);
                            ushort id = StoryEventRules.Begin(obj, Map.Slice(offset, 3), world.Player.Data.AsSpan(0x4d2e, 16));
                            story = new(id, text);
                            if (levels.RemoveIfEmpty(index)) Map[offset + 2] = 0;
                        }
                        else if (MapMessageRules.Visit(obj) is ushort text) message = OriginalTextRecovery.Read(image, text);
                    }
                    if (Word(0x32c) == 0x39) levels.AdvanceTurns(0);
                }
                else if (request.Kind == MovementRequestKind.Schedule)
                {
                    if (categoryElevenTrapTypeTwelve) Advance(request.First);
                    else scheduledElapsed = request.First;
                }
            }
            // Original1040:0392: synchronous paint precedes scheduling only after scrolling/no event.
            if ((plan.Flags & 1) == 0 && (Word(0x3d84) != originalViewLeft || Word(0x4be8) != originalViewTop))
                PaintWindow();
            if (bankDeposit is null && !churchOpen && scheduledElapsed is ushort elapsed)
            {
                levels.AfterEntry(() =>
                {
                    if (entryQueuesReturn) { levels.ClearMessages(); levels.AdvanceBeforeQueuedMovement(elapsed); }
                    else if (enteredLevel) levels.AdvanceTurns(elapsed);
                    else Advance(elapsed);
                });
            }
            // The native message window precedes the scheduled return step. Keep its
            // notice when Advance/queued movement starts a new combat message batch.
            if (merchantNotice is not null) levels.PrependMessage(merchantNotice);
            if (Word(0x5ae) != 0xffff) { world.Player.Data[0x4eb6] = 2; }
            // Native1038:04a4 preserves map/trap text before scheduler messages,
            // including when an outer command drains queued movement.
            if (message.Length != 0) levels.PrependMessage(message);
            return SnapshotCore("");
    }

    // Native1040:0000 actions9/10: gate, connection lookup, accompanying-actor detachment, then1050:0494.
    OpeningSnapshot UseStair(ushort action)
    {
        levels.ClearMessages();
        var stair = EvaluateStair(action);
        if (stair.Route == MovementEntryRoute.Stopped)
        {
            if (stair.MessageId == 0) ItemStore.Put(Data, 0x330, 0);
            return SnapshotCore(stair.MessageId == 0 ? "" : OriginalTextRecovery.Read(image, stair.MessageId));
        }
        if (stair.Route == MovementEntryRoute.Encounter)
        {
            levels.BumpAndAdvance(Map[(Position.Y * 64 + Position.X) * 3 + 2]);
            return SnapshotCore("");
        }
        if (!TryConnection(Position, out ushort destination, out ushort entry)) throw new InvalidDataException("Unresolved stair connection.");
        levels.RequireCanEnter(destination, entry);
        ushort companion = levels.DetachStairCompanion(action == 9);
        levels.Enter(destination, entry, companion);
        levels.AfterEntry(() =>
        {
            ushort stairElapsed = ActionCostRules.ScalePercent(50, Word(0x4d18));
            levels.AdvanceTurns(ActionCostRules.ScaleRatio(stairElapsed, Word(0x4d16), Word(0x4d14)));
        });
        return SnapshotCore("");
    }

    void Advance(ushort elapsed)
    {
        levels.ClearMessages(); levels.AdvanceTurns(elapsed);
        // Native0ed0 selection precedes191c/0bb0; normal host exit follows return.
        if (!levels.HasSpellChoice && Data[0x4eb6] == 1) FinishInventoryHost();
    }

    public RecoveredSceneGraphics Scene()
    {
        lock (gate)
        {
            Action restorePresentation=CapturePresentationRollback();
            try
            {
                return levels.RunAtomically(() =>
                {
                    // DUNGEONWNDPROC1000:0d30 dispatches normal03aa only in phase1.
                    // Other phases retain dirty provenance; their projection is read-only.
                    if (Data[0x4eb6] == 1)
                    {
                        if (paintHost is null) InitializePaintHost();
                        InvalidatePaint(null); PaintWindow();
                    }
                    return liveGraphics.Read(world,items,applyGameplay:false);
                });
            }
            catch { restorePresentation(); throw; }
        }
    }
    void EnterMerchant(byte[] mapObject, ushort shop)
    {
        uint random = ItemStore.Read32(Data, 0x4eb2);
        var generatedFactory = shop is 1 or 5 or 6 or 7 ? new GeneratedItemFactory(items, image, world.Player.Data) : null;
        ushort Create(ShopItemRequest request)
        {
            if (generatedFactory is not null) return generatedFactory.Create(request, ref random);
            return items.Allocate(request.Mode == 2
                ? EffectItemFactoryRules.Create(request, itemDefinitions, ref random)
                : PlainItemFactoryRules.Create(request, itemDefinitions, ref random));
        }
        ushort CreateStock(ushort shop) => ShopStockRules.Create(shop, Word(0x96), ShopDataRecovery.ReadCounts(image, shop), ShopDataRecovery.ReadFixedItems(image),
            ref random, items.CreateContainer, Create, handle => items.Record(handle)[9] |= 1, (container, item) => items.Append(container, item));
        void Restock(ushort shop)
        {
            ushort container = Word(0x52e + shop * 14); var stock = items.Contents(container).ToList();
            ShopStockRules.Restock(shop, Word(0x96), ItemStore.Read32(Data, 0x3cfa), ItemStore.Read32(Data, 0x524 + shop * 14), container, stock, ShopDataRecovery.ReadCounts(image, shop),
                ref random, Create, handle => items.Record(handle)[9] |= 1,
                (destination, item) => { if (!items.Append(destination, item)) return false; stock.Add(item); return true; },
                handle => { items.Remove(container, handle); items.Free(handle); });
        }
        ShopEntryRules.Enter(shop, world.Player.Data, mapObject, titleIds, CreateStock, Restock,
            id => items.Allocate(System.Text.Encoding.Latin1.GetBytes(OriginalTextRecovery.Read(image, id) + "\0")),
            levels.AppendMessage, (_, _, _, _) => { });
        ItemStore.Put32(world.Player.Data, 0x4eb2, random);
    }
    uint BuyPrice(ushort handle)
    {
        ushort shop = Word(0x5ae);
        if (shop > 7) throw new InvalidOperationException("No recovered merchant is open.");
        return MerchantPricingRules.Buy(ItemStore.Read32(items.Record(handle), 2),
            unchecked((short)Word(0x528 + shop * 14)), Word(0x4c60), Word(0xaa));
    }
    OpeningSnapshot BeginQuantitySelection(ushort source, ushort handle, Func<ushort, bool, OpeningSnapshot> complete)
    {
        SelectInventorySource(source, handle);
        byte[] item = items.Record(handle);
        if ((item[9] & 8) == 0) return complete(handle, true);
        items.BeginQuantitySelection(source, handle);
        LastQuantitySelection = null;
        uint maximum = ItemStore.Read32(item, 18);
        quantitySelection = (new(handle, ItemName(handle), maximum,
            maximum.ToString(System.Globalization.CultureInfo.InvariantCulture)), complete);
        return SnapshotCore("");
    }
    public OpeningSnapshot ResolveQuantitySelection(string? text)
    {
        lock (gate) return AtomicCommand(() =>
        {
            var pending = quantitySelection ?? throw new ArgumentException("No quantity selection is pending.");
            var selected = items.SelectQuantity(text);
            LastQuantitySelection = selected;
            quantitySelection = null;
            return selected.Handle == 0 ? SnapshotCore("") : pending.Complete(selected.Handle, selected.RemoveOriginal);
        });
    }
    public OpeningSnapshot Buy(ushort handle)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            ushort shop = Word(0x5ae);
            ushort stock = shop <= 7 ? Word(0x52e + shop * 14) : (ushort)0;
            if (stock == 0 || !items.Contents(stock).Contains(handle)) throw new ArgumentException("Select an item currently offered by this merchant.", nameof(handle));
            LastTransferTail = null;
            levels.ClearMessages();
            return BeginQuantitySelection(stock, handle, (selected, removeOriginal) =>
            {
                purchase = (stock, selected, BuyPrice(selected), removeOriginal);
                return SnapshotCore("");
            });
        });
    }
    public OpeningSnapshot ResolvePurchase(bool proceed)
    {
        lock (gate) return AtomicCommand(() =>
        {
            var pending = purchase ?? throw new ArgumentException("No purchase decision is pending.");
            if (!proceed) { purchase = null; return SnapshotCore(""); }
            ushort shop = Word(0x5ae);
            if (shop > 7 || Word(0x52e + shop * 14) != pending.Stock || pending.RemoveOriginal && !items.Contents(pending.Stock).Contains(pending.Handle))
                throw new ArgumentException("The pending item is no longer in this merchant's stock.");
            var wallet = items.Wallet();
            purchase = null;
            if (unchecked(CurrencyRules.WalletTotal(wallet) + wallet.Bank) < pending.Price)
                return SnapshotCore(OriginalTextRecovery.Read(image, 599));
            if (pending.Price != 0 && !CurrencyRules.TryPay(wallet, pending.Price, out _)) throw new InvalidOperationException("Payment preflight disagrees with affordability.");
            if (pending.RemoveOriginal) items.Remove(pending.Stock, pending.Handle);
            List<string> notices = [];
            ushort bag = items.PlayerSlot(13);
            var admission = items.Admission(bag, pending.Handle);
            void Notice(ushort id) => notices.Add(OriginalTextRecovery.Read(image, id) +
                (id is 0x2bd or 0x2be ? ItemName(admission.FailedContainer) : ""));
            bool purchased = items.Append(bag, pending.Handle, message: Notice);
            if (!purchased)
            {
                if (!items.Append(pending.Stock, pending.Handle, false)) throw new InvalidDataException("Original merchant restoration failed.");
            }
            else
            {
                if (pending.Price != 0 && !items.Pay(pending.Price)) throw new InvalidDataException("Admitted purchase lost its funds.");
                MerchantIdentificationRules.Apply(items.Record(pending.Handle), Data, 2);
            }
            PublishTransferTail(new(pending.Handle, "bag", true, pending.Stock, ItemStore.Word(items.Record(pending.Stock), 36), false, false));
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
            if (levels.HasNearbyInterruptEntity()) levels.AppendMessage(0x3f8);
            return SnapshotCore(string.Join("\r\n", notices));
        });
    }
    bool CanSell(ushort handle)
    {
        var item = items.Record(handle);
        ushort shop = Word(0x5ae);
        if (shop > 7 || shop == 2 || item[0] is < 1 or > 20 ||
            MerchantPricingRules.AcceptanceWeight(shop, item[0], shopDefinitions) == 0 ||
            (item[9] & 128) != 0 && !items.IsEmptyForSale(handle)) return false;
        return shop == 3 || (!MerchantIdentificationRules.IsKnown(item, Data)
            ? (Word(0x52a + shop * 14) & 7) < 4
            : (item[9] & 6) != 4 && ItemStore.Read32(item, 2) != 0);
    }
    uint SellPrice(ushort handle) => MerchantPricingRules.Sell(items.Record(handle), itemDefinitions, Data, Word(0x5ae), Word(0x4c60), Word(0xb0));
    bool CanIdentify(ushort handle)
    {
        byte[] item = items.Record(handle);
        return Word(0x5ae) == 2 && item[0] is >= 1 and <= 18 && !MerchantIdentificationRules.IsKnown(item, Data);
    }
    ItemView[] IdentifySpellTargets() => levels.IdentifyChoices().Select(SelectorItemView).ToArray();
    ItemView[] RemoveCurseChoices() => levels.RemoveCurseTargets().Select(SelectorItemView).ToArray();
    ItemView SelectorItemView((ushort Handle, int Slot, ushort Format) choice)
    {
        string label = OriginalTextRecovery.Read(image, choice.Format);
        label = choice.Format == 0x40
            ? label.Replace("%i", OriginalTextRecovery.Read(image, Word(0x1d2 + choice.Slot * 10)))
            : label.Replace("%d", (choice.Slot + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
        return new ItemView(choice.Handle, label.Replace("%s", ItemName(choice.Handle)), 0);
    }
    ItemView[] RemoveCurseSpellTargets() => world.Player.Data[0x63e + 17 * 12] >= 0xfe ? [] : RemoveCurseChoices();
    public OpeningSnapshot Identify(ushort handle)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (Word(0x5ae) != 2 || !items.Contents(items.PlayerSlot(13)).Contains(handle))
                throw new ArgumentException("Select an item in your bag at the identification service.", nameof(handle));
            if (!CanIdentify(handle)) throw new NotSupportedException("This item is already known or has no recovered identification fee.");
            byte[] item = items.Record(handle);
            merchantIdentification = (handle, MerchantPricingRules.IdentificationFee(item[0]));
            uint fee = merchantIdentification.Value.Fee;
            string prompt = string.Concat(OriginalTextRecovery.Read(image, 0x26d), " ", fee, " ", OriginalTextRecovery.Read(image, 0x250));
            return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot ResolveIdentification(bool proceed)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            var pending = merchantIdentification ?? throw new ArgumentException("No merchant identification prompt is open.");
            merchantIdentification = null;
            if (!proceed) return SnapshotCore("");
            var wallet = items.Wallet();
            if (unchecked(CurrencyRules.WalletTotal(wallet) + wallet.Bank) < pending.Fee)
                return SnapshotCore(OriginalTextRecovery.Read(image, 599));
            if (!items.Pay(pending.Fee)) throw new InvalidDataException("Admitted identification payment lost its funds.");
            byte[] item = items.Record(pending.Handle);
            if (MerchantIdentificationRules.Apply(item, Data) != (item[0] <= 4 ? 1 : 0))
                throw new InvalidDataException("Native identification return differs from the recovered item kind.");
            return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot ResolveJunkSale(bool proceed)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (junkSale is not { IdentificationNotice: false } pending)
                throw new ArgumentException("No sale decision is pending.");
            if (!proceed) { junkSale = null; return SnapshotCore(""); }
            byte[] item = items.Record(pending.Handle);
            bool familyCanSkip = item[0] is 1 or 2 || item[0] is 3 or 4 && item[1] == 0;
            if ((item[9] & 1) == 0 && !(familyCanSkip && MerchantIdentificationRules.IsKnown(item, Data)))
            {
                MerchantIdentificationRules.Apply(item, Data);
                junkSale = (pending.Handle, pending.Price, true, pending.RemoveOriginal);
                return SnapshotCore("");
            }
            return CompleteJunkSale(pending.Handle, pending.Price, pending.RemoveOriginal);
        });
    }
    public OpeningSnapshot AcknowledgeJunkSale()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (junkSale is not { IdentificationNotice: true } pending)
                throw new ArgumentException("No sale identification notice is pending.");
            return CompleteJunkSale(pending.Handle, pending.Price, pending.RemoveOriginal);
        });
    }
    OpeningSnapshot CompleteJunkSale(ushort handle, uint price, bool removeOriginal)
    {
        ushort bag = items.PlayerSlot(13);
        if (Word(0x5ae) > 7 || removeOriginal && !items.Contents(bag).Contains(handle))
            throw new ArgumentException("The pending sale item is no longer in your bag.");
        ushort shop = Word(0x5ae);
        byte[] item = items.Record(handle);
        bool discard = shop == 3 || item[1] == 0 || (item[9] & 6) == 4 || ItemStore.Read32(item, 2) == 0;
        if (discard && shop != 3)
        {
            int offset = 0x52a + shop * 14;
            ushort descriptor = Word(offset);
            ItemStore.Put(Data, offset, (ushort)((descriptor & ~7) | ((descriptor + 1) & 7)));
        }
        List<string> notices = [];
        if (shop != 3 && (item[8] & 32) != 0 && (ItemStore.Word(item, 14) & 0xfffc) < 20)
        {
            uint random = ItemStore.Read32(Data, 0x4eb2);
            var charges = OriginalRandomRules.Next(random, item[0] == 3 ? (ushort)8 : (ushort)3);
            var chance = OriginalRandomRules.Next(charges.State, 100);
            ItemStore.Put32(Data, 0x4eb2, chance.State);
            if (!MerchantReconditioningRules.Apply(item, itemDefinitions, (ushort)(charges.Value + 2), chance.Value))
            {
                discard = true;
                notices.Add(OriginalTextRecovery.Read(image, 0x38f));
            }
        }
        int view = openContainers.IndexOf(handle);
        if (view >= 0) openContainers.RemoveRange(view, openContainers.Count - view);
        if (removeOriginal) items.Remove(bag, handle);
        bool sold = discard || items.Append(Word(0x52e + shop * 14), handle, message: id => notices.Add(OriginalTextRecovery.Read(image, id)));
        if (!sold && !items.Append(bag, handle, false)) throw new InvalidDataException("Original sale restoration failed.");
        if (sold) foreach (var credit in CurrencyRules.PlanSaleCredit(price))
        {
            ushort[] ids = items.CreditQuantity(credit.DenominationIndex, credit.Quantity);
            for (int index = 0; index < ids.Length; index++)
            {
                string text = OriginalTextRecovery.Read(image, ids[index]);
                if (ids[index] is 0x2be or 0x2bd) text += index == 0 ? OriginalTextRecovery.Read(image, 0x278) :
                    OriginalTextRecovery.Read(image, 0x42).Replace("%i", OriginalTextRecovery.Read(image, 0x1b1), StringComparison.Ordinal);
                notices.Add(text);
            }
        }
        // Native1020:0ed0 keeps the sold allocation alive through1058:19e0 credit/fallback allocation.
        if (discard) items.FreeInventory(handle);
        junkSale = null;
        Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
        if (levels.HasNearbyInterruptEntity()) levels.AppendMessage(0x3f8);
        return SnapshotCore(string.Join("\r\n", notices));
    }
    public OpeningSnapshot Sell(ushort handle)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            ushort bag = items.PlayerSlot(13);
            if (Word(0x5ae) > 7 || !items.Contents(bag).Contains(handle)) throw new ArgumentException("Select an item in your bag while this merchant is open.", nameof(handle));
            ushort shop = Word(0x5ae);
            return BeginQuantitySelection(bag, handle, (selected, removeOriginal) =>
            {
                byte[] item = items.Record(selected);
                if (shop == 2 || MerchantPricingRules.AcceptanceWeight(shop, item[0], shopDefinitions) == 0)
                    return SnapshotCore(OriginalTextRecovery.Read(image, 0x271));
                if ((item[9] & 128) != 0 && !items.IsEmptyForSale(selected))
                    return SnapshotCore(OriginalTextRecovery.Read(image, 0x371));
                if (shop != 3)
                {
                    if (!MerchantIdentificationRules.IsKnown(item, Data))
                    {
                        if ((Word(0x52a + shop * 14) & 7) >= 4) return SnapshotCore(OriginalTextRecovery.Read(image, 0x3f2));
                    }
                    else if ((item[9] & 6) == 4 || ItemStore.Read32(item, 2) == 0)
                        return SnapshotCore(OriginalTextRecovery.Read(image, 0x277));
                }
                junkSale = (selected, SellPrice(selected), false, removeOriginal);
                return SnapshotCore("");
            });
            });
        }
    }
    static readonly (ushort Slot, string Label)[] GearSlots = [(0, "Armor"), (1, "Bracers"), (2, "Weapon"), (3, "Ring (slot 3)"), (4, "Belt"), (5, "Shield"), (6, "Gauntlets"), (7, "Free hand"), (8, "Ring (slot 8)"), (9, "Boots"), (10, "Amulet"), (11, "Cloak"), (12, "Helmet")];
    static ushort[] GearSlotsFor(byte kind) => kind switch
    {
        5 => [10], 6 => [2], 7 => [0], 8 => [5], 9 => [12], 10 => [1], 11 => [6],
        12 => [11], 13 => [3, 8], 14 => [9], 15 => [4],
        _ => throw new NotSupportedException("This equipment kind is still being reconstructed.") // recovery-guard: e1-equipment
    };
    InventoryEntry CheckPlayerSlot(ushort slot, byte[] item)
    {
        byte[] player = items.Record(items.PlayerHandle);
        int offset = 40 + slot * 5;
        ushort weapon = items.PlayerSlot(2);
        return InventorySlotRules.Check(slot, new(player[offset], player[offset + 2], items.PlayerSlot(slot) != 0),
            item[0], item[1], true, weapon == 0 ? null : items.Record(weapon)[1], items.PlayerSlot(5) != 0, 0);
    }
    ushort[] AvailableEquipmentSlots(ushort handle)
    {
        var item = items.Record(handle);
        if ((item[0] < 5 || item[0] > 12) && item[0] is not (13 or 14 or 15)) return [];
        return GearSlotsFor(item[0]).Where(slot => CheckPlayerSlot(slot, item).Allowed && EquipmentRules.SupportsPlain(slot, item, true, PlayerExpiryQueue.SupportsEquipmentEffect, PlayerExpiryQueue.SupportsEquipmentImmediate)).ToArray();
    }
    public OpeningSnapshot Equip(ushort handle, ushort? requestedSlot = null)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            ushort bag = items.PlayerSlot(13);
            if (!items.Contents(bag).Contains(handle)) throw new ArgumentException("Select equipment currently in your bag.", nameof(handle));
            var item = items.Record(handle); ushort[] slots = GearSlotsFor(item[0]);
            ushort slot = requestedSlot ?? slots.FirstOrDefault(candidate => items.PlayerSlot(candidate) == 0);
            if (!slots.Contains(slot) || items.PlayerSlot(slot) != 0) throw new ArgumentException("Remove the equipped item from that slot first.");
            LastTransferTail = null;
            levels.ClearMessages();
            var eligibility = CheckPlayerSlot(slot, item);
            if (!eligibility.Allowed)
            {
                PublishTransferTail(new(handle, "equipment", false, bag, ItemStore.Word(items.Record(bag), 36), false, false));
                return SnapshotCore(eligibility.Message == 0 ? "" : OriginalTextRecovery.Read(image, eligibility.Message));
            }
            if (!EquipmentRules.SupportsPlain(slot, item, true, PlayerExpiryQueue.SupportsEquipmentEffect, PlayerExpiryQueue.SupportsEquipmentImmediate)) throw new NotSupportedException("This item's additional effects are still being reconstructed."); // recovery-guard: e1-equipment
            SelectInventorySource(bag, handle);
            items.Remove(bag, handle); bool equipped = items.InsertPlayer(slot, handle);
            ushort[] effects = [];
            List<string> resistanceNotices = [];
            if (equipped) effects = EquipmentRules.ApplyPlain(slot, item, world.Player.Data, items.Record(items.PlayerHandle), true,
                PlayerExpiryQueue.SupportsEquipmentEffect, effect => PlayerExpiryQueue.InsertEquipmentEffect(world.Player.Data, items, effect),
                notice => resistanceNotices.Add(PlayerExpiryQueue.FormatNotice(image, notice)), CombatDataRecovery.ReadResistanceMessages(image),
                PlayerExpiryQueue.SupportsEquipmentImmediate, effect => PlayerExpiryQueue.ApplyEquipmentImmediate(world.Player.Data, image, items, effect, resistanceNotices.Add));
            else if (!items.Append(bag, handle, false)) throw new InvalidDataException("Equipment restoration failed.");
            PublishTransferTail(new(handle, "equipment", true, bag, ItemStore.Word(items.Record(bag), 36), false, false), slot);
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
            if (levels.HasNearbyInterruptEntity()) levels.AppendMessage(0x3f8);
            return SnapshotCore(string.Join("\r\n", effects.Select(id => OriginalTextRecovery.Read(image, id)).Concat(resistanceNotices)));
            });
        }
    }
    public OpeningSnapshot Unequip(ushort slot)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (!GearSlots.Any(entry => entry.Slot == slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            ushort handle = items.PlayerSlot(slot);
            if (handle == 0) throw new ArgumentException("That equipment slot is empty.");
            if (slot == 7) return TransferItem(handle, "bag");
            var item = items.Record(handle);
            LastTransferTail = null;
            if (EquipmentRules.CannotRemove(slot, item))
            {
                levels.ClearMessages();
                PublishTransferTail(new(handle, "bag", false, items.PlayerHandle, ItemStore.Word(items.Record(items.PlayerHandle), 36), true, true));
                return SnapshotCore(OriginalTextRecovery.Read(image, 0x28d));
            }
            if (!EquipmentRules.SupportsPlain(slot, item, false, PlayerExpiryQueue.SupportsEquipmentEffect, PlayerExpiryQueue.SupportsEquipmentImmediate)) throw new NotSupportedException("This item's removal effects are still being reconstructed."); // recovery-guard: e1-equipment
            items.Remove(items.PlayerHandle, handle);
            List<string> notices = [];
            ushort bag = items.PlayerSlot(13);
            var admission = items.Admission(bag, handle);
            void Notice(ushort id) => notices.Add(OriginalTextRecovery.Read(image, id) +
                (id is 0x2bd or 0x2be ? ItemName(admission.FailedContainer) : ""));
            bool removed = items.Append(bag, handle, message: Notice);
            ushort[] effects = [];
            List<string> resistanceNotices = [];
            if (removed) effects = EquipmentRules.ApplyPlain(slot, item, world.Player.Data, items.Record(items.PlayerHandle), false,
                PlayerExpiryQueue.SupportsEquipmentEffect, effect => PlayerExpiryQueue.InsertEquipmentEffect(world.Player.Data, items, effect),
                notice => resistanceNotices.Add(PlayerExpiryQueue.FormatNotice(image, notice)), CombatDataRecovery.ReadResistanceMessages(image),
                PlayerExpiryQueue.SupportsEquipmentImmediate, effect => PlayerExpiryQueue.ApplyEquipmentImmediate(world.Player.Data, image, items, effect, resistanceNotices.Add));
            else if (!items.InsertPlayer(slot, handle)) throw new InvalidDataException("Equipment restoration failed.");
            PublishTransferTail(new(handle, "bag", true, items.PlayerHandle, ItemStore.Word(items.Record(items.PlayerHandle), 36), true, true));
            Advance(ActionCostRules.ScaleRatio(50, Word(0x4d16), Word(0x4d14)));
            if (levels.HasNearbyInterruptEntity()) levels.AppendMessage(0x3f8);
            return SnapshotCore(string.Join("\r\n", notices.Concat(effects.Select(id => OriginalTextRecovery.Read(image, id))).Concat(resistanceNotices)));
            });
        }
    }
    bool AccessibleContainer(ushort target)
    {
        var visited = new HashSet<ushort>();
        bool Search(ushort handle)
        {
            if (handle == 0 || !visited.Add(handle)) return false;
            byte[] raw = items.Record(handle);
            if ((raw[9] & 128) == 0) return false;
            if (handle == target) return true;
            return items.Contents(handle).Any(child => child != 0 && Search(child));
        }
        for (int slot = 0; slot < 15; slot++) if (Search(items.PlayerSlot(slot))) return true;
        if (Word(0x5ae) != 0xffff) return false;
        byte index = Map[(Position.Y * 64 + Position.X) * 3 + 2];
        return index != 0 && Search(ItemStore.Word(world.MapObjects[index], 2));
    }
    ushort CurrentGroundContainer()
    {
        byte index = Map[(Position.Y * 64 + Position.X) * 3 + 2];
        return index == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[index], 2);
    }
    void ActivateContainer(ushort handle)
    {
        openContainers.Clear();
        var path = new List<ushort>(); var seen = new HashSet<ushort>();
        ushort player = Word(0x4dea), ground = CurrentGroundContainer();
        while (handle != 0 && handle != player && handle != ground && seen.Add(handle))
        {
            path.Add(handle); handle = ItemStore.Word(items.Record(handle), 10);
        }
        path.Reverse(); openContainers.AddRange(path);
    }
    void ContainerFirstOpen(ushort owner)
    {
        if (owner == 0) return;
        byte[] raw = items.Record(owner);
        if ((raw[8] & 8) != 0) { PresentStoryWindow(1, 6); Data[0x4d34] = 1; raw[8] &= 247; }
    }
    void AppendInventoryWindow(NativeInventoryWindow view)
    {
        if (inventoryWindows.Count == 8) throw new InvalidDataException("The native inventory supports at most eight windows.");
        int row = 0x4b60 + inventoryWindows.Count * 17;
        Data.Slice(row, 17).Clear();
        // Stable browser-local identity, not a native process HWND value.
        ushort id = nextInventoryWindowId;
        while (id == 0 || inventoryWindowIds.Contains(id)) id = unchecked((ushort)(id + 1));
        nextInventoryWindowId = id == ushort.MaxValue ? (ushort)1 : (ushort)(id + 1);
        ItemStore.Put(Data, row, id); inventoryWindowIds.Add(id);
        // Presentation mapping: the browser host has origin0 and no Win16 child
        // chrome. Preserve native saved outer rectangles; cached hit rectangles
        // use that declared client extent. These pixels are not raw HWND geometry.
        ItemStore.Put(Data, row + 2, unchecked((ushort)view.X));
        ItemStore.Put(Data, row + 4, unchecked((ushort)view.Y));
        ItemStore.Put(Data, row + 6, unchecked((ushort)(view.X + view.Width)));
        ItemStore.Put(Data, row + 8, unchecked((ushort)(view.Y + view.Height)));
        Data[row + 10] = unchecked((byte)Math.Max(1, view.Width / 80));
        Data[row + 11] = view.Ground ? (byte)1 : (byte)0;
        ushort owner = view.Ground ? CurrentGroundContainer() : view.Owner;
        // Browser reconstruction includes native inventory refresh followed by normal exit.
        // 1018:0f06 clears only the ground owner on phase1 exit, not its selection.
        ItemStore.Put(Data, row + 15, view.Ground && Data[0x4eb6] == 1 ? (ushort)0 : owner);
        ItemStore.Put(Data, row + 13, owner == 0 || ItemStore.Word(items.Record(owner), 36) == 0 ? ushort.MaxValue : (ushort)0);
        inventoryWindows.Add(view.Ground ? view with { Owner = owner } : view);
        ItemStore.Put(Data, 0x4cbc, checked((ushort)inventoryWindows.Count));
        if (!view.Ground) ContainerFirstOpen(owner);
    }
    void RemoveInventoryWindow(int index)
    {
        int remaining = inventoryWindows.Count - index - 1;
        Data.Slice(0x4b60 + (index + 1) * 17, remaining * 17).CopyTo(Data.Slice(0x4b60 + index * 17));
        inventoryWindows.RemoveAt(index); inventoryWindowIds.RemoveAt(index);
        ItemStore.Put(Data, 0x4cbc, checked((ushort)inventoryWindows.Count));
        short active = unchecked((short)Word(0x4914));
        if (index <= active) ItemStore.Put(Data, 0x4914, unchecked((ushort)(active - 1)));
    }
    void RestoreInventoryWindows(NativeInventoryWindows saved)
    {
        inventoryWindowsBound = true;
        inventoryWindowWidth = saved.Width; inventoryWindowHeight = saved.Height;
        inventoryWindows.Clear(); inventoryWindowIds.Clear(); Data.Slice(0x4b60, 136).Clear(); ItemStore.Put(Data, 0x4cbc, 0);
        ItemStore.Put(Data, 0x4128, saved.Width); ItemStore.Put(Data, 0x412a, saved.Height);
        foreach (var view in saved.Views) AppendInventoryWindow(view);
        // The browser exposes one active pane without converting sibling windows to a stack.
        var active = inventoryWindows.LastOrDefault(view => !view.Ground);
        if (active is not null) ActivateContainer(active.Owner);
    }
    void FinishInventoryHost()
    {
        if (!inventoryWindowsBound) return;
        // Original1000:1e96(1)→1018:0f06: clear the symbolic ground owner and
        // close floor-root child views, retaining carried siblings and all items.
        var plan = ShopEntryRules.PreflightWindowClose(Data, items.Records, items.PlayerHandle);
        ShopEntryRules.ApplyWindowClose(Data, plan);
        ReconcileInventoryWindows();
    }
    void ReconcileInventoryWindows()
    {
        if (!inventoryWindowsBound) return;
        for (int index = inventoryWindows.Count - 1; index >= 0; index--)
        {
            // Existing native transition rules may have destroyed/compacted rows.
            ushort id = inventoryWindowIds[index];
            int rowIndex = Enumerable.Range(0, Word(0x4cbc)).FirstOrDefault(candidate => Word(0x4b60 + candidate * 17) == id, -1);
            if (rowIndex < 0) { inventoryWindows.RemoveAt(index); inventoryWindowIds.RemoveAt(index); continue; }
            var view = inventoryWindows[index]; int row = 0x4b60 + rowIndex * 17;
            ushort owner = view.Ground ? CurrentGroundContainer() : view.Owner;
            if (view.Ground && owner != view.Owner)
            {
                inventoryWindows[index] = view with { Owner = owner };
                ItemStore.Put(Data, row + 13, owner == 0 || ItemStore.Word(items.Record(owner), 36) == 0 ? ushort.MaxValue : (ushort)0);
            }
            ItemStore.Put(Data, row + 15, view.Ground && Data[0x4eb6] == 1 ? (ushort)0 : owner);
        }
        if (openContainers.Count != 0)
        {
            ushort active = openContainers[^1];
            if (AccessibleContainer(active) && inventoryWindows.Any(view => !view.Ground && view.Owner == active)) ActivateContainer(active);
            else openContainers.Clear();
        }
    }
    // Development component boundary used only by TurnStepDriver: the original
    // headless oracle skips0298's HWND/row creation and observes its03bf tail,
    // or binds an already-open source before the composed transfer helpers.
    // Public OpenContainer always uses the real logical-window lifecycle below.
    internal OpeningSnapshot BindContainerComponent(ushort handle, bool firstOpenTail)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            if (!AccessibleContainer(handle)) throw new ArgumentException("Choose an accessible carried or ground container.", nameof(handle));
            ActivateContainer(handle);
            if (firstOpenTail) ContainerFirstOpen(handle);
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot OpenContainer(ushort handle)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            if (!AccessibleContainer(handle)) throw new ArgumentException("Choose an accessible carried or ground container.", nameof(handle));
            //1018:0cbe/1020:061c double-click resolves the selected immediate
            //inventory/object-list child. Ownership alone must not bypass a
            //parent container's opening event.
            ushort bag = items.PlayerSlot(13);
            bool visible = Enumerable.Range(0, 15).Any(slot => items.PlayerSlot(slot) == handle) ||
                bag != 0 && items.Contents(bag).Contains(handle) ||
                openContainers.Count != 0 && AccessibleContainer(openContainers[^1]) &&
                    (openContainers[^1] == handle || items.Contents(openContainers[^1]).Contains(handle));
            if (!visible && Word(0x5ae) == 0xffff)
            {
                byte index = Map[(Position.Y * 64 + Position.X) * 3 + 2];
                ushort floor = index == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[index], 2);
                visible = floor != 0 && items.Contents(floor).Contains(handle);
            }
            if (!visible) throw new ArgumentException("Open the item's parent container first.", nameof(handle));
            if (!inventoryWindowsBound)
            {
                inventoryWindowsBound = true; inventoryWindowWidth = Word(0x4128); inventoryWindowHeight = Word(0x412a);
                short defaultX = unchecked((short)(Word(0x1ce) * 5));
                short defaultWidth = unchecked((short)(inventoryWindowWidth - defaultX));
                AppendInventoryWindow(new(defaultX, 0, defaultWidth, unchecked((short)inventoryWindowHeight), 0, true));
                if (bag != 0) AppendInventoryWindow(new(defaultX, unchecked((short)(inventoryWindowHeight / 2)), defaultWidth,
                    unchecked((short)(inventoryWindowHeight / 2)), bag, false));
                ItemStore.Put(Data, 0x4914, ushort.MaxValue);
            }
            SelectInventorySource(ItemStore.Word(items.Record(handle), 10), handle);
            int window = inventoryWindows.FindIndex(view => !view.Ground && view.Owner == handle);
            if (window < 0)
            {
                // Original1020:06a6/1018:0fe5 checks capacity before0298 and
                // leaves the item's unseen-page flag untouched on the warning.
                if (inventoryWindows.Count == 8) return SnapshotCore(OriginalTextRecovery.Read(image, 0x404));
                short x = unchecked((short)(Word(0x1ce) * 5));
                short height = unchecked((short)(unchecked((short)inventoryWindowHeight) / (inventoryWindows.Count + 1)));
                AppendInventoryWindow(new(x, unchecked((short)(height * inventoryWindows.Count)),
                    unchecked((short)(inventoryWindowWidth - x)), height, handle, false));
            }
            else ItemStore.Put(Data, 0x4914, checked((ushort)window)); // Original087a existing-owner activation only.
            ActivateContainer(handle);
            levels.ClearMessages();
            // Existing-owner activation087a does not re-run0298's first-open event.
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot CloseContainer()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (quantitySelection is not null || purchase is not null) RequireInput();
            if (openContainers.Count != 0)
            {
                ushort active = openContainers[^1]; int index = inventoryWindows.FindIndex(view => !view.Ground && view.Owner == active);
                if (index >= 0)
                {
                    // Closing this pane selects its actual child before03f0,
                    // equivalent to the native focus→WM_CLOSE→WM_DESTROY sequence.
                    ItemStore.Put(Data, 0x4914, checked((ushort)index));
                    RemoveInventoryWindow(index);
                }
            }
            openContainers.Clear(); return SnapshotCore("");
        });
    }
    public OpeningSnapshot BackContainer()
    {
        lock (gate)
        {
            if (quantitySelection is not null || purchase is not null) RequireInput();
            if (openContainers.Count != 0)
            {
                openContainers.RemoveAt(openContainers.Count - 1);
                if (openContainers.Count != 0)
                {
                    int index = inventoryWindows.FindIndex(view => !view.Ground && view.Owner == openContainers[^1]);
                    ItemStore.Put(Data, 0x4914, index < 0 ? ushort.MaxValue : checked((ushort)index));
                }
            }
            return SnapshotCore("");
        }
    }
    public OpeningSnapshot TakeFromContainer(ushort handle)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            if (openContainers.Count == 0 || !AccessibleContainer(openContainers[^1]))
                throw new ArgumentException("Open an accessible container first.");
            ushort source = openContainers[^1], bag = items.PlayerSlot(13);
            if (bag == 0 || source == bag || !items.Contents(source).Contains(handle))
                throw new ArgumentException("Choose a contained item to move into your bag.", nameof(handle));
            byte[] sourceRecord = items.Record(source);
            var visited = new HashSet<ushort>();
            bool ContainsBag(ushort item)
            {
                if (!visited.Add(item)) throw new ArgumentException("Container ownership is cyclic or duplicated.", nameof(handle));
                if (item == bag) return true;
                return (items.Record(item)[9] & 128) != 0 && items.Contents(item).Any(child => child != 0 && ContainsBag(child));
            }
            if (ContainsBag(handle)) throw new ArgumentException("A container cannot be moved inside itself.", nameof(handle));
            int sourceWindow = inventoryWindows.FindIndex(view => !view.Ground && view.Owner == source);
            int targetWindow = inventoryWindows.FindIndex(view => !view.Ground && view.Owner == bag);
            if (sourceWindow >= 0)
            {
                ItemStore.Put(Data, 0x4914, checked((ushort)sourceWindow));
                ItemStore.Put(Data, 0x4b60 + sourceWindow * 17 + 13, checked((ushort)Array.IndexOf(items.Contents(source), handle)));
            }
            return BeginQuantitySelection(source, handle, (selected, removeOriginal) =>
            {
                WorldScheduler.RequireSupported(levels, items);
                int slot = Array.IndexOf(items.Contents(source), handle);
                var messages = new List<string>();
                if (removeOriginal) items.Remove(source, selected);
                var admission = items.Admission(bag, selected);
                void Notice(ushort text) => messages.Add(OriginalTextRecovery.Read(image, text) +
                    (text is 0x2bd or 0x2be ? ItemName(admission.FailedContainer) : ""));
                bool inserted = items.Append(bag, selected, message: Notice);
                if (!inserted)
                {
                    bool restored = (sourceRecord[9] & 64) != 0 ? items.Insert(source, slot, selected, check: false, message: Notice) : items.Append(source, selected, false, Notice);
                    if (!restored && removeOriginal) throw new InvalidDataException("Container transfer could not restore its source item.");
                }
                if (sourceWindow >= 0)
                    InventoryTransferSelectionRules.ApplyPhysicalRows(world.Player.Data, checked((ushort)sourceWindow),
                        targetWindow >= 0 ? checked((ushort)targetWindow) : null, false, ItemStore.Word(items.Record(source), 36), 13);
                Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
                return SnapshotCore(string.Join("\r\n", messages));
            });
        });
    }
    public OpeningSnapshot TakeFloorItemToFreeHand()
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                RequireInput();
                if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before taking a floor item."); // recovery-guard: e1-container-transfer
                if (levels.TakeFloorItemToFreeHand()) { InvalidatePaintTile(Position); _ = ReadUseMenu(writeMapping: true); }
                return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot Pickup()
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before getting floor items.");
            levels.PickupFloor(); FinishInventoryHost(); return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot Drop(ushort handle)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before dropping floor items.");
            ushort bag = items.PlayerSlot(13);
            if (bag == 0 || !items.Contents(bag).Contains(handle)) throw new ArgumentException("Select an item currently in your bag.", nameof(handle));
            WorldScheduler.RequireSupported(levels, items);
            if (!levels.CanDropInventoryItemAtPlayer())
                throw new NotSupportedException("The current floor tile cannot accept a dropped item.");
            return BeginQuantitySelection(bag, handle, (selected, removeOriginal) =>
            {
                if (removeOriginal) items.Remove(bag, selected);
                if (!levels.DropInventoryItemAtPlayer(selected))
                {
                    if (!items.Append(bag, selected, false)) throw new InvalidDataException("Dropped item could not be restored to the bag.");
                    throw new NotSupportedException("The current floor tile cannot accept a dropped item.");
                }
                ApplyInventoryTransferTail(bag, ItemStore.Word(items.Record(bag), 36), false, false,
                    CurrentGroundContainer(), 0, groundTarget: true);
                Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
                return SnapshotCore("");
            });
            });
        }
    }
    // Native fixed inventory sources share the hand-source selection branch.
    internal sealed record TransferTail(ushort Handle, string Destination, bool ReachedUiTail, ushort SourceOwner, ushort SourceCount, bool FromHand, bool TargetIsIcon);
    internal TransferTail? LastTransferTail { get; private set; }
    internal Action<TransferTail>? TransferTailObserver { get; set; }
    int InventoryWindowFor(ushort owner, bool ground = false) => inventoryWindows.FindIndex(view =>
        ground ? view.Ground : !view.Ground && view.Owner == owner);
    void SelectInventorySource(ushort owner, ushort handle)
    {
        if (!inventoryWindowsBound) return;
        int index = InventoryWindowFor(owner);
        if (index < 0 && owner == CurrentGroundContainer()) index = InventoryWindowFor(owner, true);
        if (index < 0) return;
        int slot = Array.IndexOf(items.Contents(owner), handle);
        if (slot < 0) return;
        ItemStore.Put(Data, 0x4914, checked((ushort)index));
        ItemStore.Put(Data, 0x4b60 + index * 17 + 13, checked((ushort)slot));
    }
    void ApplyInventoryTransferTail(ushort sourceOwner, ushort sourceCount, bool fixedSource,
        bool targetIsIcon, ushort targetOwner, ushort fixedSlot, bool groundTarget = false)
    {
        if (!inventoryWindowsBound) return;
        int source = fixedSource ? -1 : InventoryWindowFor(sourceOwner);
        if (!fixedSource && source < 0 && sourceOwner == CurrentGroundContainer()) source = InventoryWindowFor(sourceOwner, true);
        int target = InventoryWindowFor(targetOwner, groundTarget);
        InventoryTransferSelectionRules.ApplyPhysicalRows(world.Player.Data, source < 0 ? null : checked((ushort)source),
            target < 0 || targetIsIcon ? null : checked((ushort)target), targetIsIcon, sourceCount, fixedSlot);
    }
    void PublishTransferTail(TransferTail tail, ushort fixedSlot = 7)
    {
        LastTransferTail = tail;
        if (tail.ReachedUiTail)
        {
            ushort target = tail.Destination switch { "bag" => items.PlayerSlot(13), "belt" => items.PlayerSlot(4), _ => (ushort)0 };
            ApplyInventoryTransferTail(tail.SourceOwner, tail.SourceCount, tail.FromHand, tail.TargetIsIcon, target,
                tail.Destination == "belt" ? (ushort)4 : tail.Destination == "bag" ? (ushort)13 : fixedSlot);
        }
        TransferTailObserver?.Invoke(tail);
    }
    // Original1020:0ed0 ordinary direct bag / free-hand / actual-belt transfer.
    public OpeningSnapshot TransferItem(ushort handle, string destination, ushort? slot = null)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            if (handle == 0) throw new ArgumentException("Select a nonempty carried item.", nameof(handle));
            // destination bag denotes the equipped BAG ICON, not an opened list:
            // native0ed0 gives source inventory/freehand50 here; list targets always100.
            ushort bag = items.PlayerSlot(13), belt = items.PlayerSlot(4), source;
            int sourceSlot;
            bool fromHand = items.PlayerSlot(7) == handle && handle != 0;
            if (fromHand) { source = items.PlayerHandle; sourceSlot = 7; }
            else if (bag != 0 && Array.IndexOf(items.Contents(bag), handle) is int bagIndex && bagIndex >= 0) { source = bag; sourceSlot = bagIndex; }
            else if (belt != 0 && items.Record(belt)[0] == 15 && Array.IndexOf(items.Contents(belt), handle) is int beltIndex && beltIndex >= 0) { source = belt; sourceSlot = beltIndex; }
            else throw new ArgumentException("Select an item in your bag, free hand or actual belt.", nameof(handle));
            OpeningSnapshot Early(string message)
            {
                PublishTransferTail(new(handle, destination, false, source, ItemStore.Word(items.Record(source), 36), fromHand, false));
                return SnapshotCore(message);
            }
            byte[] item = items.Record(handle);
            ushort target; int targetSlot = -1;
            if (destination == "hand")
            {
                if (slot is not null && slot != 7) throw new ArgumentException("The free hand is fixed slot7.", nameof(slot));
                target = items.PlayerHandle; targetSlot = 7;
                if (fromHand) return Early("");
                ushort held = items.PlayerSlot(7);
                if (held != 0)
                {
                    byte[] heldItem = items.Record(held);
                    if ((heldItem[9] & 128) == 0 || heldItem[0] == 15) return Early("");
                    target = held; targetSlot = -1;
                }
                else
                {
                    var eligible = CheckPlayerSlot(7, item);
                    if (!eligible.Allowed) return Early(eligible.Message == 0 ? "" : OriginalTextRecovery.Read(image, eligible.Message));
                }
            }
            else if (destination == "bag")
            {
                if (bag == 0) throw new ArgumentException("No bag is equipped.");
                target = bag;
            }
            else if (destination == "belt")
            {
                if (belt == 0 || items.Record(belt)[0] != 15) throw new ArgumentException("No actual belt is equipped.");
                if (slot is null || slot >= items.Contents(belt).Length) throw new ArgumentException("Select an actual belt slot.", nameof(slot));
                target = belt; targetSlot = slot.Value;
            }
            else throw new ArgumentException("Select hand, bag or belt.", nameof(destination));
            if (source == target && (targetSlot < 0 || targetSlot == sourceSlot)) return Early("");
            if ((item[9] & 128) != 0)
                for (ushort ancestor = target; ancestor != 0; ancestor = ItemStore.Word(items.Record(ancestor), 10))
                    if (ancestor == handle) return Early(OriginalTextRecovery.Read(image, 0x2e4));
            return BeginQuantitySelection(source, handle, (selected, removeOriginal) =>
            {
                List<string> notices = [];
                if (removeOriginal) items.Remove(source, selected);
                var admission = items.Admission(target, selected);
                void Notice(ushort id) => notices.Add(OriginalTextRecovery.Read(image, id) +
                    (id is 0x2bd or 0x2be ? ItemName(admission.FailedContainer) : ""));
                bool moved = targetSlot >= 0 ? items.Insert(target, targetSlot, selected, message: Notice) : items.Append(target, selected, message: Notice);
                if (!moved)
                {
                    bool fixedSource = (items.Record(source)[9] & 64) != 0;
                    bool restored = fixedSource ? items.Insert(source, sourceSlot, selected, false, Notice) : items.Append(source, selected, false, Notice);
                    // Original16a4 reports but ignores failed restoration of a detached split into its occupied fixed slot.
                    if (!restored && removeOriginal) throw new InvalidDataException("Original transfer restoration failed.");
                }
                // Original18ba reads this count before191c can run inventory-changing callbacks.
                PublishTransferTail(new(selected, destination, true, source, ItemStore.Word(items.Record(source), 36), fromHand,
                    destination == "bag" || destination == "hand" && target != items.PlayerHandle));
                Advance(ActionCostRules.ScaleRatio(fromHand && destination == "bag" ? 50u : 100u, Word(0x4d16), Word(0x4d14)));
                if (levels.HasNearbyInterruptEntity()) levels.AppendMessage(0x3f8);
                return SnapshotCore(string.Join("\r\n", notices));
            });
        });
    }

    internal OpeningSnapshot SnapshotBagComposition()
    {
        var snapshot = Snapshot();
        return snapshot with { Bag = snapshot.Bag.Select(item => item with { CanUse = CanUseItem(items.Record(item.Handle)) }).ToArray() };
    }
    internal bool SupportsBagComposition(ushort handle) => CanUseItem(items.Record(handle));

    internal OpeningSnapshot UseBagComposition(ushort handle) => UseItem(() =>
    {
        ushort bag = items.PlayerSlot(13);
        if (!items.Contents(bag).Contains(handle)) throw new ArgumentException("Select an item currently in your bag.", nameof(handle));
        return (bag, handle);
    });

    public OpeningSnapshot Use(ushort handle)
    {
        lock (gate)
        {
            RequireInput();
            if (handle == 0) throw new ArgumentException("Select a nonempty original Use-menu entry.", nameof(handle));
            for (ushort slot = 0; slot < 15; slot++)
                if (items.PlayerSlot(slot) == handle) return UseSelection(slot);
            ushort belt = items.PlayerSlot(4);
            if (belt != 0 && items.Record(belt)[0] == 15)
            {
                int slot = Array.IndexOf(items.Contents(belt), handle);
                if (slot >= 0) return UseSelection((ushort)(15 + slot));
            }
            throw new ArgumentException("Select an item from the original Use menu.", nameof(handle));
        }
    }
    bool UseCooldownReady(byte[] item)
    {
        if (12 + (item[10] & 15) * 10 > item.Length)
            throw new NotSupportedException("Native1028:073e cooldown scanning beyond the logical item allocation requires DS-heap alias recovery."); // recovery-guard: e1-item-record-admission
        for (int offset = 12; offset < 12 + (item[10] & 15) * 10; offset += 10)
            if ((ItemStore.Word(item, offset) & 0x5000) == 0x5000 && ItemStore.Read32(item, offset + 6) > ItemStore.Read32(Data, 0x3cfa)) return false;
        return true;
    }
    UseMenuView[] ReadUseMenu(bool writeMapping = false)
    {
        List<UseMenuView> result = [];
        void Add(ushort selection, ushort handle)
        {
            if (handle == 0) return;
            byte[] item = items.Record(handle);
            if ((item[8] & 4) != 0 || (item[9] & 1) == 0)
            {
                if (writeMapping) ItemStore.Put(Data, 0x4158 + result.Count * 2, selection); // Native1028:055f physical Use-menu mapping.
                result.Add(new(selection, handle, ItemName(handle), UseCooldownReady(item)));
            }
        }
        for (ushort slot = 0; slot < 15; slot++) Add(slot, items.PlayerSlot(slot));
        ushort belt = items.PlayerSlot(4);
        if (belt != 0 && items.Record(belt)[0] == 15)
        {
            ushort[] contents = items.Contents(belt);
            for (ushort slot = 0; slot < contents.Length; slot++) Add((ushort)(15 + slot), contents[slot]);
        }
        return result.ToArray();
    }

    // Original1028:04c4/1068:1522 selects equipment or the actual belt, never a bag alias.
    public OpeningSnapshot UseSelection(ushort selectionIndex) => UseSelectedItem(selectionIndex, true);
    internal OpeningSnapshot UseSelectionDispatch(ushort selectionIndex) => UseSelectedItem(selectionIndex, false);
    OpeningSnapshot UseSelectedItem(ushort selectionIndex, bool wholeCommand) => UseItem(() =>
    {
        ushort parent = items.PlayerHandle;
        int slot = selectionIndex;
        ushort handle;
        if (slot < 15) handle = items.PlayerSlot(slot);
        else
        {
            parent = items.PlayerSlot(4);
            if (parent == 0 || items.Record(parent)[0] != 15)
                throw new ArgumentException("Original item selection requires an actual belt.", nameof(selectionIndex));
            ushort[] contents = items.Contents(parent);
            slot -= 15;
            if (slot >= contents.Length) throw new ArgumentException("Original item selection exceeds belt slots.", nameof(selectionIndex));
            handle = contents[slot];
        }
        if (handle == 0) throw new ArgumentException("Original item selection is empty.", nameof(selectionIndex));
        byte[] item = items.Record(handle);
        if ((item[8] & 4) == 0 && (item[9] & 1) != 0)
            throw new ArgumentException("Original item selection is absent from the Use menu.", nameof(selectionIndex));
        if (!UseCooldownReady(item)) throw new ArgumentException("Original item selection is disabled by its active cooldown.", nameof(selectionIndex));
        if (wholeCommand) _ = ReadUseMenu(writeMapping: true);
        return (parent, handle);
    }, wholeCommand);

    OpeningSnapshot UseOrderedImmediateItem(ushort parent, ushort handle, byte[] item, bool wholeCommand, ItemUseProgress? progress = null)
    {
        ushort customName = ItemStore.Word(item, 6);
        if (customName != 0 && !items.Records.ContainsKey(customName))
            throw new NotSupportedException("Native1078:0a94 custom-name handle outside the logical item store requires DS alias storage before item consumption."); // recovery-guard: e1-item-record-admission
        int count = progress?.Count ?? (item[10] & 15);
        if (!ItemEffectRecordRules.HasLayout(item, item[10] & 15)) throw new InvalidDataException("Invalid native item effect allocation.");
        // Plan against a private copy: callbacks rewrite the FIRST descriptor, while
        // 1522 captures the count once and reads each following descriptor live.
        byte[] planned = progress?.Planned.ToArray() ?? item.ToArray();
        var pages = progress?.Pages.ToList() ?? new List<(ushort Count, ushort First)>();
        var messages = progress?.Messages.ToList() ?? new List<string>();
        bool parchment = progress?.Parchment ?? false;
        bool keepMessages = progress?.KeepMessages ?? false;
        bool immediateExecuted = progress?.ImmediateExecuted ?? false, targetProduced = progress?.TargetProduced ?? false;
        uint now = ItemStore.Read32(Data, 0x3cfa);
        if (progress is null && (planned[8] & 4) == 0) messages.Add(OriginalTextRecovery.Read(image, 0x13c));
        else
        {
            if (progress is null && (planned[8] & 0x20) != 0)
            {
                ushort packed = ItemStore.Word(planned, 14);
                if ((packed & 0xfffc) == 0)
                {
                    planned[9] |= 1;
                    messages.Add(OriginalTextRecovery.Read(image, 0x291));
                    count = 0; // Native zero-charge branch skips the entire descriptor loop.
                }
                else
                {
                    ItemStore.Put(planned, 14, unchecked((ushort)(packed - 4)));
                    // Native1070:2c00 returns without touching value for kinds other than3/4.
                }
            }
            for (int index = progress?.NextIndex ?? 0; index < count; index++)
            {
                int offset = 12 + index * 10;
                ushort word = ItemStore.Word(planned, offset);
                if ((word & 0x1000) == 0) continue;
                if ((word & 0x4000) != 0)
                {
                    if (ItemStore.Read32(planned, offset + 6) >= now)
                    { messages.Add(OriginalTextRecovery.Read(image, 0x323)); continue; }
                    ItemStore.Put32(planned, offset + 6, unchecked(now + (uint)(ItemStore.Word(planned, offset + 2) >> 2) * 36000));
                }
                if ((word & 0x8000) != 0)
                {
                    var scheduled = new TimedEffect((ushort)(ItemStore.Word(planned, offset+2)>>2), (ushort)(word&0x3ff),
                        ItemStore.Word(planned,offset+4),ItemStore.Word(planned,offset+6),ItemStore.Word(planned,offset+8));
                    if (!PlayerExpiryQueue.TryInsertItemEffect(world.Player.Data, items, scheduled,
                        () => messages.Add(System.Text.Encoding.Latin1.GetString(Data.Slice(0x4b6, Data[0x4b6..].IndexOf((byte)0)))))) break;
                    continue;
                }
                ushort effect = (ushort)(word & 0x3ff);
                var callback = new TimedEffect(0, effect, ItemStore.Word(planned, offset + 4), ItemStore.Word(planned, offset + 6), ItemStore.Word(planned, offset + 8));
                if (WorldEffectQueue.TryMapRecoveryProducer(callback, out var recovery)) callback = recovery;
                bool detectionProducer = WorldEffectQueue.TryMapDetectionProducer(callback, out var detection);
                if (detectionProducer) { callback = detection; keepMessages = true; }
                effect = callback.Type;
                if (PlayerExpiryQueue.SupportsScalar(effect) || WorldEffectQueue.IsEpisodeOneNoOp(effect))
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    if (!WorldEffectQueue.IsEpisodeOneNoOp(effect)) PlayerExpiryQueue.ApplyScalar(world.Player.Data, image, items,
                        new TimedEffect(0, effect, callback.Parameter, callback.Arg0, callback.Arg1), messages.Add);
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 104)
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    WorldEffectQueue.LearnSpell(world.Player.Data, image, callback.Parameter, messages.Add);
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 126)
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    WorldEffectQueue.BeginRune(world.Player.Data, items, image, messages.Add);
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 105 && WorldEffectQueue.IsTargetSpell(callback.Parameter))
                {
                    // Original01e0/07b4 RETURNS with globals032a/0830 pending.
                    //1522 keeps executing descriptors, then consumes/stores032e now.
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    levels.BeginChargedTarget(callback.Parameter);
                    targetProduced = true;
                    messages.Add(OriginalTextRecovery.Read(image, 0x206));
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 105 && callback.Parameter == 4)
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    string? Apply() { levels.ApplyPhaseDoorItem(); return null; }
                    if (Word(0xb6) != 0 && Data[0x4eb6] == 1)
                        return AnimateItemCallback(index + 1, Apply, 4);
                    _ = Apply();
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 105 && (callback.Parameter == 5 || callback.Parameter is >= 18 and <= 22))
                {
                    immediateExecuted = true;
                    keepMessages = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    bool shield = callback.Parameter == 5;
                    if (shield && PlayerExpiryQueue.CountShields(world.Player.Data, items) >= 5)
                        messages.Add(OriginalTextRecovery.Read(image, 0x13c));
                    else
                    {
                        string? Apply() => shield
                            ? PlayerExpiryQueue.ApplyShieldSpell(world.Player.Data, items, image, 10)
                            : WorldEffectQueue.ApplyResistanceProducer(world.Player.Data, items, image, callback.Parameter);
                        if (Word(0xb6) != 0 && Data[0x4eb6] == 1)
                            return AnimateItemCallback(index + 1, Apply, shield ? 5 : 0);
                        string? notice = Apply();
                        if (notice is not null) messages.Add(notice);
                    }
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 105 && callback.Parameter is 8 or 11)
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    if (callback.Parameter == 8) keepMessages = true;
                    string? Apply() => WorldEffectQueue.ApplyTimedSpellProducer(world.Player.Data, items, image, callback.Parameter);
                    if (callback.Parameter == 8 && Word(0xb6) != 0 && Data[0x4eb6] == 1)
                        return AnimateItemCallback(index + 1, Apply, 1);
                    string? notice = Apply();
                    if (notice is not null) messages.Add(notice);
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect == 105 && callback.Parameter is 10 or 17)
                {
                    if (pages.Count != 0)
                        throw new NotSupportedException("Native1088:1aee modeless story followed by1030:019c requires its stacked-window modal continuation."); // recovery-guard: e1-hrungnir-amulet-use
                    immediateExecuted = true;
                    planned.CopyTo(items.Record(handle), 0);
                    ItemStore.Put(Data, 0x4c28, handle);
                    var resume = new ItemUseProgress(index + 1, count, planned.ToArray(), pages.ToArray(), messages.ToArray(),
                        parchment, immediateExecuted, targetProduced, casting is { Phase: "target" } target ? target : progress?.PendingTarget, keepMessages);
                    orderedItemPending = true;
                    BeginItemSelection(Guid.NewGuid(), callback.Parameter, notice =>
                    {
                        ItemStore.Put(Data, 0x4c28, 0);
                        casting = resume.PendingTarget;
                        // Both selectors can mutate the source;1522 resumes from its live record.
                        return UseOrderedImmediateItem(parent, handle, items.Record(handle), wholeCommand,
                            resume with { Planned = items.Record(handle).ToArray(), Messages = notice.Length == 0 ? resume.Messages : [.. resume.Messages, notice] });
                    }, refreshMenu: wholeCommand);
                    return SnapshotCore(string.Join("\r\n", messages));
                }
                else if (effect == 105)
                    throw new NotSupportedException($"Native1080:070a/10a8:01e0 non-target producer{callback.Parameter} is not integrated with ordered1068:1522."); // recovery-guard: e1-item-record-admission
                else if (PlayerExpiryQueue.SupportsContextualItem(effect))
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    if (detectionProducer && Word(0xb6) != 0 && Data[0x4eb6] == 1)
                    {
                        void ApplyDetection() => _ = PlayerExpiryQueue.ApplyContextualItem(world.Player.Data, items, image,
                            callback, levels.RevealMap, levels.RevealObjects);
                        return AnimateItem(index + 1, ApplyDetection, OriginalTextRecovery.Read(image, effect == 92 ? (ushort)0x379 : (ushort)0x37a), effect == 92 ? 1 : 9);
                    }
                    string? notice = PlayerExpiryQueue.ApplyContextualItem(world.Player.Data, items, image,
                        callback, levels.RevealMap, levels.RevealObjects);
                    if (notice is not null) messages.Add(notice);
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                else if (effect is 100 or 114 or 120 or 101 or 115 or >= 35 and <= 45 or 60 or 61 or 62 or 63 or 70 or 71 or 72 or 73)
                {
                    immediateExecuted = true;
                    ItemStore.Put(Data, 0x4c28, handle);
                    if (effect == 60) messages.Add(PlayerExpiryQueue.ApplySpeedChange(world.Player.Data,image,
                        new TimedEffect(0,effect,ItemStore.Word(planned,offset+4),0,0),fastness:false));
                    else if (effect == 115)
                    {
                        for (int attribute = 0; attribute < 4; attribute++)
                        {
                            int modifier = unchecked((sbyte)Data[0x4cf4 + attribute]);
                            if (modifier < 0) messages.AddRange(PlayerAttributeEffects.Apply(world.Player.Data, image, attribute,
                                (short)-modifier, flags: 2, items));
                        }
                    }
                    else if (effect is >= 35 and <= 45 or 61 or 62 or 63 or 70 or 71 or 72 or 73)
                    {
                        string? notice = PlayerExpiryQueue.ApplyResistanceChange(world.Player.Data, image,
                            new TimedEffect(0, effect, callback.Parameter, callback.Arg0, callback.Arg1),
                            CombatDataRecovery.ReadResistanceMessages(image));
                        if (notice is not null) messages.Add(notice);
                    }
                    else if (effect == 100)
                    {
                        ushort percent = callback.Parameter, minimum = callback.Arg0;
                        string notice = OriginalTextRecovery.Read(image, 0x69).Replace("%i", OriginalTextRecovery.Read(image, 0x383), StringComparison.Ordinal);
                        void Apply() => ItemStore.Put(Data, 0x4cfc, HealingItemRules.Heal(Word(0x4cfc), Word(0x4cfe), percent, minimum));
                        if (Word(0xb6) != 0 && Data[0x4eb6] == 1) return AnimateItem(index + 1, Apply, notice);
                        Apply(); messages.Add(notice);
                    }
                    else if (effect == 114)
                    {
                        short mana = ManaRestorationItemRules.Restore(unchecked((short)Word(0x4d00)), unchecked((short)Word(0x4d02)),
                            callback.Parameter, callback.Arg0, out bool worked);
                        if (worked)
                        {
                            string notice = OriginalTextRecovery.Read(image, 0x69).Replace("%i", OriginalTextRecovery.Read(image, 0x3c8), StringComparison.Ordinal);
                            void Apply() => ItemStore.Put(Data, 0x4d00, unchecked((ushort)mana));
                            if (Word(0xb6) != 0 && Data[0x4eb6] == 1) return AnimateItem(index + 1, Apply, notice);
                            Apply(); messages.Add(notice);
                        }
                        else messages.Add(OriginalTextRecovery.Read(image, 0x3d4));
                    }
                    else if (effect == 120)
                    {
                        string notice = OriginalTextRecovery.Read(image, 900);
                        if (Word(0xb6) != 0 && Data[0x4eb6] == 1) return AnimateItem(index + 1, () => levels.NeutralizePoison(), notice);
                        levels.NeutralizePoison(); messages.Add(notice);
                    }
                    else ItemStore.Put(Data, 0x4934, 0);
                    ItemStore.Put(Data, 0x4c28, 0);
                    continue;
                }
                if (effect == 0xa6)
                {
                    pages.Add((3, 12));
                    ItemStore.Put(planned, 12, (ushort)((ItemStore.Word(planned, 12) & 0xfc00) | 0x91));
                    ItemStore.Put(planned, 16, 15); ItemStore.Put(planned, 18, 1); ItemStore.Put(planned, 20, 0);
                }
                else if (effect == 0x91)
                {
                    ushort page = ItemStore.Word(planned, offset + 4);
                    if (page == 10) page = 15;
                    ushort pageCount = ItemStore.Word(planned, offset + 6);
                    pages.Add((pageCount, page));
                    if (page == 2) parchment = true;
                    if (page == 15)
                    {
                        planned[8] &= 0xfb;
                        ItemStore.Put(planned, 12, (ushort)(ItemStore.Word(planned, 12) & 0xfc00));
                        ItemStore.Put(planned, 16, 0); ItemStore.Put(planned, 18, 0); ItemStore.Put(planned, 20, 0);
                    }
                }
                else throw new NotSupportedException($"Native1080:070a ordered item immediate effect{effect:x} is not integrated with1068:1522."); // recovery-guard: e1-item-record-admission
                immediateExecuted = true;
            }
        }
        orderedItemPending = false;
        if (pages.Any(page => page.Count == 0 || page.First == 0))
            throw new NotSupportedException("Native1088:1aee zero-count or page0 story-window lifecycle requires its original resource/window continuation."); // recovery-guard: e1-hrungnir-amulet-use
        var sequence = pages.SelectMany(p => Enumerable.Range(p.First, p.Count)).ToArray();
        if (sequence.Any(page => page > 15) || sequence.Take(Math.Max(0, sequence.Length - 1)).Contains(15))
            throw new NotSupportedException("Native story-window ending with later pages requires the multi-window page15 continuation."); // recovery-guard: e1-hrungnir-amulet-use
        bool closeShop = Data[0x4eb6] == 2 && pages.Any(page => page.First == 15);
        WindowClosePlan windowClose = closeShop ? ShopEntryRules.PreflightWindowClose(Data, items.Records, items.PlayerHandle) : default;
        if (Data[0x4eb6] is not (1 or 2))
            throw new NotSupportedException("Native1068:1522 ordered item phase transition requires another1000:1e96 phase continuation."); // recovery-guard: e1-hrungnir-amulet-use
        WorldScheduler.RequireSupported(levels, items);
        if (closeShop)
        {
            Data[0x4eb6] = 1; // Native1e96 changes phase BEFORE0f06/0ab6.
            ShopEntryRules.ApplyWindowClose(Data, windowClose);
            if (Word(0x5ae) != ushort.MaxValue)
            {
                byte index = Map[(Position.Y * 64 + Position.X) * 3 + 2];
                if (index == 0 || !world.MapObjects.TryGetValue(index, out byte[]? merchantObject))
                    throw new NotSupportedException("Native1088:0ab6 item transition requires the active merchant map object."); // recovery-guard: e1-hrungnir-amulet-use
                ShopEntryRules.Close(Data, merchantObject);
            }
        }
        planned.CopyTo(item, 0);
        if (immediateExecuted) ItemStore.Put(Data, 0x4c28, 0);
        foreach (var (pageCount, first) in pages)
        { Data[0x4d2e + first] = 1; PresentStoryWindow(pageCount, first); }
        if (parchment) Data[0x4eb7] |= 8;
        // Native1956(mode2) marks shared subtype knowledge, without marking the record.
        if ((item[8] & 0xc0) == 0x40 && item[0] is 1 or 2)
            Data[(item[0] == 1 ? 0x3d6c : 0x3d7c) + (item[1] >> 3)] |= (byte)(1 << (item[1] & 7));
        bool consumed = (item[8] & 0x10) != 0;
        if (consumed) { items.Remove(parent, handle); items.FreeInventory(handle); }
        if (wholeCommand && (consumed || (item[8] & 0xc0) == 0x40)) _ = ReadUseMenu(writeMapping: true);
        // Remaining phase2 tail08fa/1b56 only invalidates windows and formats
        // captions from live inventory/wealth. Snapshot exposes the same owners
        // and current contents without rewriting native row identity/order/count.
        levels.ClearMessages();
        ushort elapsed = ActionCostRules.ScaleRatio(item[0] == 5 ? 50u : 100u, Word(0x4d16), Word(0x4d14));
        if (Word(0x32a) != 0)
        {
            if (casting is null && progress?.PendingTarget is { } pendingTarget) casting = pendingTarget;
            ItemStore.Put(Data, 0x32e, elapsed);
            if (wholeCommand) levels.FinishItemCommandInput();
            else if (targetProduced) levels.FinishItemTargetInput(); // Existing legacy target-dispatch composition, not a whole caller claim.
        }
        else levels.AdvanceItemCommand(elapsed, wholeCommand);
        if (item[0] is 1 or 2 && !keepMessages) return SnapshotCore(string.Join("\r\n", messages));
        foreach (string message in messages.AsEnumerable().Reverse()) levels.PrependMessage(message);
        return SnapshotCore("");

        OpeningSnapshot AnimateItem(int nextIndex, Action apply, string notice, int spellIndex = 0)
            => AnimateItemCallback(nextIndex, () => { apply(); return notice; }, spellIndex);
        OpeningSnapshot AnimateItemCallback(int nextIndex, Func<string?> apply, int spellIndex)
        {
            planned.CopyTo(items.Record(handle), 0); // Charge/cooldown writes precede native2470/2096 entry.
            var resume = new ItemUseProgress(nextIndex, count, planned.ToArray(), pages.ToArray(), messages.ToArray(), parchment, immediateExecuted, targetProduced,
                casting is { Phase: "target" } target ? target : progress?.PendingTarget, keepMessages);
            orderedItemPending = true;
            void Finish(string? notice)
            {
                ItemStore.Put(Data, 0x4c28, 0); // Original16cf only after the synchronous070a callback returns.
                casting = resume.PendingTarget;
                itemAnimationResult = UseOrderedImmediateItem(parent, handle, items.Record(handle), wholeCommand,
                    resume with { Messages = string.IsNullOrEmpty(notice) ? resume.Messages : [.. resume.Messages, notice] });
            }
            if (spellIndex == 4)
            {
                Guid phase = Guid.NewGuid();
                BeginPhaseAnimation(phase, 4, false, () =>
                {
                    // Native11bc chooses/commits the destination BETWEEN its two3854 calls.
                    string? notice = apply();
                    BeginPhaseAnimation(phase, 4, true, () => Finish(notice));
                });
            }
            else
            {
                finishCast = () => Finish(apply());
                animationStart = spellIndex is 1 or 9 ? AnimationClock() : EffectAnimationClock();
                casting = new(Guid.NewGuid(), "animation", 0, Position.X, Position.Y, [], SpellIndex: spellIndex);
                NextCastingFrame();
            }
            return SnapshotCore(string.Join("\r\n", messages));
        }
    }

    OpeningSnapshot UseItem(Func<(ushort Parent, ushort Handle)> select, bool wholeCommand = false)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            var (parent, handle) = select();
            var item = items.Record(handle);
            if (item[0] == 5 || IsSynchronousConsumable(item)) return UseOrderedImmediateItem(parent, handle, item, wholeCommand);
            void ConsumeUsedItem()
            {
                items.Remove(parent, handle); items.FreeInventory(handle);
                if (wholeCommand) _ = ReadUseMenu(writeMapping: true);
            }
            bool gainLevelPotion = IsGainLevelPotion(item);
            bool charged = ChargedItemUseRules.TryRead(item, itemDefinitions, out var chargedUse);
            if (charged)
            {
                if (!ChargedItemUseRules.IsSupported(item, itemDefinitions))
                    throw new NotSupportedException("This charged-item effect is still being reconstructed.");
                WorldScheduler.RequireSupported(levels, items);
                int knowledgeOffset = chargedUse.KnowledgeOffset;
                void ConsumeCharge()
                {
                    if (!chargedUse.Empty && chargedUse.Charges != 0)
                    {
                        byte[] chargedItem = items.Record(handle);
                        ItemStore.Put32(chargedItem, 2, unchecked(ItemStore.Read32(chargedItem, 2) - chargedUse.PerCharge));
                        ItemStore.Put(chargedItem, 14, unchecked((ushort)(ItemStore.Word(chargedItem, 14) - 4)));
                    }
                }
                void FinishChargedItem(bool deferForTarget = false, bool chargeAlreadyConsumed = false)
                {
                    world.Player.Data[knowledgeOffset] |= chargedUse.KnowledgeBit;
                    if (!chargedUse.Empty)
                    {
                        if (chargedUse.Charges == 0)
                        {
                            items.Record(handle)[9] |= 1;
                        }
                        else
                        {
                            if (!chargeAlreadyConsumed) ConsumeCharge();
                        }
                    }
                    ushort elapsed = ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14));
                    if (deferForTarget) ItemStore.Put(world.Player.Data, 0x32e, elapsed);
                    else Advance(elapsed);
                }
                if (!chargedUse.HasCharges)
                {
                    FinishChargedItem();
                    return SnapshotCore(chargedUse.Empty ? OriginalTextRecovery.Read(image, 0x13c) : OriginalTextRecovery.Read(image, 0x291));
                }
                if (chargedUse.EffectKind == 105 && chargedUse.EffectParameter == 10)
                {
                    // Native1068:1522 consumes the charge before105/10 opens1030:019c;
                    // family knowledge and action100 follow even when selection is cancelled.
                    ConsumeCharge();
                    ItemStore.Put(Data, 0x4c28, handle);
                    BeginItemSelection(Guid.NewGuid(), 10, refreshMenu: wholeCommand);
                    finishCast = () => { ItemStore.Put(Data, 0x4c28, 0); FinishChargedItem(chargeAlreadyConsumed: true); };
                    return SnapshotCore("");
                }
                if (chargedUse.Targeted)
                {
                    int spellIndex = chargedUse.EffectParameter;
                    levels.BeginChargedTarget((ushort)spellIndex);
                    Guid castId = Guid.NewGuid();
                    string pending = OriginalTextRecovery.Read(image, 0x206);
                    FinishChargedItem(deferForTarget: true);
                    casting = new(castId, "target", 0, Position.X, Position.Y, [], Text: pending, SpellIndex: spellIndex);
                    levels.FinishItemTargetInput();
                    return SnapshotCore(pending);
                }
                if (chargedUse.Detection)
                {
                    Guid castId = Guid.NewGuid(); levels.ClearMessages();
                    finishCast = () =>
                    {
                        string? effectMessage = null;
                        if (chargedUse.EffectParameter == 1) levels.RevealObjects();
                        else if (chargedUse.EffectParameter == 9) levels.RevealTraps();
                        else effectMessage = levels.ApplyDetectMonsters(15);
                        FinishChargedItem();
                        if (effectMessage is not null) levels.PrependMessage(effectMessage);
                        else levels.PrependMessage(OriginalTextRecovery.Read(image, chargedUse.EffectParameter == 1 ? (ushort)0x379 : (ushort)0x37a));
                    };
                    animationStart = AnimationClock();
                    casting = new(castId, "animation", 0, Position.X, Position.Y, [], SpellIndex: 1);
                    NextCastingFrame(); return SnapshotCore("");
                }
                if (chargedUse.Immediate)
                {
                    string immediateMessage = levels.ApplyChargedImmediateEffect(chargedUse.EffectKind, chargedUse.EffectParameter);
                    FinishChargedItem();
                    return SnapshotCore(immediateMessage);
                }
                (ushort Minimum, ushort Percent) heal = chargedUse.EffectParameter switch
                {
                    14 => ((ushort)16, (ushort)40), 27 => ((ushort)24, (ushort)60), 30 => ((ushort)32, (ushort)100),
                    _ => throw new NotSupportedException("This charged-item effect is still being reconstructed.")
                };
                ushort healedHealth = SpellCastingRules.HealWounds(Word(0x4cfc), Word(0x4cfe), heal.Minimum, heal.Percent);
                string healedTemplate = OriginalTextRecovery.Read(image, 0x69);
                if (healedTemplate != "You feel %i!") throw new InvalidDataException("Unsupported original healing-item message template.");
                string healedMessage = healedTemplate.Replace("%i", OriginalTextRecovery.Read(image, 0x383), StringComparison.Ordinal);
                ItemStore.Put(world.Player.Data, 0x4cfc, healedHealth);
                FinishChargedItem();
                return SnapshotCore(healedMessage);
            }
            bool fixedRoomParchment = IsFixedRoomParchment(item);
            bool deferItemFinish = false;
            void FinishItemUse()
            {
                string[] progressionMessages = gainLevelPotion ? levels.Messages.ToArray() : [];
                if (!fixedRoomParchment)
                {
                    int knowledgeOffset = (item[0] == 1 ? 0x3d6c : 0x3d7c) + (item[1] >> 3);
                    world.Player.Data[knowledgeOffset] |= (byte)(1 << (item[1] & 7));
                }
                ConsumeUsedItem();
                Advance(ActionCostRules.ScaleRatio(fixedRoomParchment ? 0u : 100u, Word(0x4d16), Word(0x4d14)));
                foreach (string progressionMessage in progressionMessages.Reverse()) levels.PrependMessage(progressionMessage);
            }
            string message;
            if (gainLevelPotion)
            {
                WorldScheduler.RequireSupported(levels, items);
                deferItemFinish = true;
                levels.ClearMessages();
                levels.AwardExperienceToNextLevel(FinishItemUse);
                message = "";
            }
            else if (fixedRoomParchment)
            {
                world.Player.Data[0x4d30] = 1;
                world.Player.Data[0x4eb7] |= 8;
                PresentStoryPage(2);
                message = "";
            }
            else
            {
                throw new NotSupportedException("This item-use effect is still being reconstructed."); // recovery-guard: e1-item-record-admission
            }
            if (!deferItemFinish) FinishItemUse();
            return SnapshotCore(message);
            }, itemCommand: true);
        }
    }
    // Select a recovered operation family by descriptor properties, never price/name/subtype.
    // Once any supported operation is selected, a later unknown executed descriptor must refuse atomically.
    bool IsSynchronousConsumable(ReadOnlySpan<byte> item)
    {
        if (item.Length < 22 || item[0] is not (1 or 2) || !ItemEffectRecordRules.HasLayout(item, item[10] & 15)) return false;
        if ((item[8] & 4) == 0 || (item[10] & 15) == 0) return true;
        bool recovered = false, active = false;
        for (int i = 0; i < (item[10] & 15); i++)
        {
            int offset = 12 + i * 10;
            ushort word = ItemStore.Word(item, offset);
            if ((word & 0x1000) == 0) continue;
            active = true;
            if ((word & 0x4000) != 0 && ItemStore.Read32(item, offset + 6) >= ItemStore.Read32(Data, 0x3cfa))
            { recovered = true; continue; }
            if ((word & 0x9000) == 0x9000)
            {
                if (PlayerExpiryQueue.SupportsItemProducer(new TimedEffect(0,(ushort)(word&0x3ff),0,0,0))) recovered = true;
                continue;
            }
            if ((word & 0x3ff) == 105 && (WorldEffectQueue.IsTargetSpell(ItemStore.Word(item, offset+4)) || ItemStore.Word(item, offset+4) is 1 or 4 or 5 or 8 or 9 or 10 or 11 or 17 or >= 18 and <= 22 ||
                WorldEffectQueue.TryMapRecoveryProducer(new TimedEffect(0,105,ItemStore.Word(item,offset+4),0,0), out _)) || PlayerExpiryQueue.SupportsScalar((ushort)(word & 0x3ff)) || PlayerExpiryQueue.SupportsContextualItem((ushort)(word & 0x3ff)) || WorldEffectQueue.IsEpisodeOneNoOp((ushort)(word & 0x3ff)) || (word & 0x3ff) is 100 or 104 or 126 or 114 or 120 or 101 or 115 or >= 35 and <= 45 or 60 or 61 or 62 or 63 or 70 or 71 or 72 or 73) recovered = true;
        }
        return recovered || !active;
    }
    bool CanUseItem(ReadOnlySpan<byte> item) => IsSynchronousConsumable(item) || IsGainLevelPotion(item) || IsFixedRoomParchment(item) || (item[0] == 5 && ItemEffectRecordRules.HasLayout(item, item[10] & 15)) || ChargedItemUseRules.IsSupported(item, itemDefinitions);
    static bool IsGainLevelPotion(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 1 && item[1] == 42 &&
        item[8] == 0x54 && (item[9] & ~3) == 0 && item[10] == 0x11 && item[11] == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x1067 && BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 1 && BinaryPrimitives.ReadUInt16LittleEndian(item[18..]) == 1 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[20..]) == 0;
    static bool IsFixedRoomParchment(ReadOnlySpan<byte> item) => item.Length >= 22 && item[0] == 20 && item[1] == 1 &&
        (item[8] & 4) != 0 && (item[10] & 15) == 1 && BinaryPrimitives.ReadUInt16LittleEndian(item[12..]) == 0x1091 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[14..]) == 0 && BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) == 2 &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[18..]) == 1 && BinaryPrimitives.ReadUInt16LittleEndian(item[20..]) == 0;
    public OpeningSnapshot DrinkFromFountain()
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before drinking from a fountain.");
            levels.ClearMessages(); var messages = levels.DrinkFromFountain();
            if (levels.HasClairvoyanceTarget)
                casting = new(Guid.NewGuid(), "target", 0, Position.X, Position.Y, [], Text: OriginalTextRecovery.Read(image, 0x206), SpellIndex: 6);
            return SnapshotCore(string.Join("\r\n", messages));
            });
        }
    }
    public OpeningSnapshot CloseMerchant()
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if (Word(0x5ae) > 7) throw new ArgumentException("No supported merchant is open.");
            WindowClosePlan windowClose = ShopEntryRules.PreflightWindowClose(Data, items.Records, items.PlayerHandle);
            byte index = Map[(Position.Y * 64 + Position.X) * 3 + 2];
            world.Player.Data[0x4eb6] = 1;
            ShopEntryRules.ApplyWindowClose(Data, windowClose);
            ShopEntryRules.Close(world.Player.Data, world.MapObjects[index]);
            ushort action = Word(0x32c); ItemStore.Put(world.Player.Data, 0x32c, 0);
            return action is >= 1 and <= 8 ? Move(action) : SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot ResolveBankDeposit(bool proceed)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (bankDeposit is not { Deposited: false } pending)
                throw new ArgumentException("No bank deposit question is open.");
            if (!proceed) return CompleteBankDeposit(pending.BaseCost);
            items.DepositAllCurrency();
            bankDeposit = (pending.BaseCost, true);
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot CloseBankDeposit()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (bankDeposit is not { Deposited: true } pending)
                throw new ArgumentException("No bank deposit receipt is open.");
            // Native02b4 refreshes load only after the receipt's MessageBox closes.
            items.RefreshPlayerLoad();
            return CompleteBankDeposit(pending.BaseCost);
        });
    }
    OpeningSnapshot CompleteBankDeposit(ushort baseCost)
    {
        bankDeposit = null;
        ItemStore.Put(Data, 0x32c, ShopEntryRules.ReturnDirection(Data));
        ushort elapsed = ActionCostRules.ScaleRatio(ActionCostRules.ScalePercent(baseCost, Word(0x4d18)), Word(0x4d16), Word(0x4d14));
        levels.ClearMessages();
        levels.AdvanceBeforeQueuedMovement(elapsed);
        return SnapshotCore("");
    }
    public OpeningSnapshot CloseChurch()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!churchOpen) throw new ArgumentException("No temple dialog is open.");
            if (churchConfirmation is not null) throw new ArgumentException("Answer the temple confirmation before leaving."); // recovery-guard: e1-church-modal-flow
            if (casting is not null) throw new ArgumentException("Finish the temple service animation before leaving."); // recovery-guard: e1-church-modal-flow
            if (churchCurseSelectionOpen) throw new ArgumentException("Choose or cancel the Remove Curse item selection first.");
            churchOpen = false;
            ushort baseCost = churchEntryBaseCost ?? throw new InvalidDataException("Missing temple entry cost.");
            churchEntryBaseCost = null;
            ItemStore.Put(Data, 0x32c, ShopEntryRules.ReturnDirection(Data));
            ushort elapsed = ActionCostRules.ScaleRatio(ActionCostRules.ScalePercent(baseCost, Word(0x4d18)), Word(0x4d16), Word(0x4d14));
            levels.ClearMessages();
            levels.AdvanceBeforeQueuedMovement(elapsed);
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot UseChurchService(ushort id)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                if (!churchOpen) throw new ArgumentException("No temple dialog is open.");
                if (churchConfirmation is not null) throw new ArgumentException("Answer the pending temple confirmation first."); // recovery-guard: e1-church-modal-flow
                if (casting is not null) throw new ArgumentException("Finish the pending temple service animation."); // recovery-guard: e1-church-modal-flow
                if (churchCurseSelectionOpen) throw new ArgumentException("Choose or cancel the pending Remove Curse item selection.");
                if (id is < 0xcc or > 0xd7 || (churchEnabledServices & (1 << (id - 0xcc))) == 0)
                    throw new ArgumentException("Temple service is unavailable."); // recovery-guard: e1-church-modal-flow
                ItemStore.Put(Data, 0xcc2, id);
                int attribute = id is >= 0xd3 and <= 0xd6 ? id - 0xd3 : -1;
                bool healing = id is >= 0xcc and <= 0xcf;
                bool neutralizePoison = id == 0xd1;
                bool restoreDrainedHealth = id == 0xd7;
                (ushort Minimum, ushort Percent, uint Price) service = id switch
                {
                    0xcc => (8, 20, 500), 0xcd => (16, 40, 900),
                    0xce => (24, 60, 1400), 0xcf => (32, 100, 2500),
                    0xd0 => (0, 0, 2500),
                    0xd1 => (0, 0, 1800), 0xd2 => (0, 0, 1000),
                    >= 0xd3 and <= 0xd6 => (0, 0, 3000),
                    0xd7 => (0, 0, 3000),
                    _ => throw new ArgumentOutOfRangeException(nameof(id), "Unknown temple service ID.")
                };
                if (restoreDrainedHealth && Word(0x4d2a) == 0)
                    throw new ArgumentException("Drained hit-point restoration is unavailable without a drain.");
                if (id == 0xd2) PlayerExpiryQueue.RequireSupported(Data.ToArray(), items);
                if (attribute >= 0 && unchecked((sbyte)Data[0x4cf0 + attribute]) >= 0 &&
                    unchecked((sbyte)Data[0x4cf4 + attribute]) >= 0)
                    throw new ArgumentException("Attribute restoration is unavailable.");
                if (attribute >= 0 && Data[0x4cf0 + attribute] == 0)
                {
                    churchConfirmation = (id, CompleteService);
                    return SnapshotCore("");
                }
                return CompleteService();

                OpeningSnapshot CompleteService()
                {
                    var wallet = items.Wallet();
                    if (unchecked(CurrencyRules.WalletTotal(wallet) + wallet.Bank) < service.Price)
                        return SnapshotCore(OriginalTextRecovery.Read(image, 599));
                    if (!items.Pay(service.Price)) throw new InvalidDataException("Admitted temple payment lost its funds.");
                    if (id >= 0xd3) churchEnabledServices &= unchecked((ushort)~(1 << (id - 0xcc)));
                    if (id == 0xd0)
                    {
                        churchCursePreviousMode = Word(0x3d66);
                        ItemStore.Put(Data, 0x3d66, 25);
                        churchCurseSelectionOpen = true;
                        return SnapshotCore("");
                    }
                    if (attribute >= 0)
                    {
                        List<string> messages = [];
                        sbyte modifier4 = unchecked((sbyte)Data[0x4cf0 + attribute]);
                        sbyte modifier2 = unchecked((sbyte)Data[0x4cf4 + attribute]);
                        if (modifier4 < 0) messages.AddRange(PlayerAttributeEffects.Apply(world.Player.Data, image, attribute, (short)-modifier4, flags: 4, items: items));
                        if (modifier2 < 0) messages.AddRange(PlayerAttributeEffects.Apply(world.Player.Data, image, attribute, (short)-modifier2, flags: 2, items: items));
                        return SnapshotCore(string.Join("\r\n", messages));
                    }
                    if (neutralizePoison)
                    {
                        return AnimateService(() =>
                        {
                            levels.NeutralizePoison();
                            return SnapshotCore(OriginalTextRecovery.Read(image, 900));
                        });
                    }
                    if (id == 0xd2)
                    {
                        uint random = ItemStore.Read32(Data, 0x4eb2);
                        string message = OriginalTextRecovery.Read(image, levels.ApplyRuneOfReturnEffect(ref random));
                        ItemStore.Put32(Data, 0x4eb2, random);
                        return SnapshotCore(message);
                    }
                    if (restoreDrainedHealth)
                    {
                        PlayerExpiryQueue.ApplyHealthEffect(world.Player.Data, unchecked((ushort)-Word(0x4d2a)), 5);
                        return SnapshotCore("");
                    }
                    string template = OriginalTextRecovery.Read(image, 0x69);
                    if (template != "You feel %i!") throw new InvalidDataException("Unsupported original healing message template.");
                    string notice = template.Replace("%i", OriginalTextRecovery.Read(image, 0x383), StringComparison.Ordinal);
                    OpeningSnapshot FinishHealing()
                    {
                        ushort health = SpellCastingRules.HealWounds(Word(0x4cfc), Word(0x4cfe), service.Minimum, service.Percent);
                        ItemStore.Put(Data, 0x4cfc, health);
                        return SnapshotCore(notice);
                    }
                    return AnimateService(FinishHealing);
                }

                OpeningSnapshot AnimateService(Func<OpeningSnapshot> finish)
                {
                    if (Word(0xb6) == 0 || Data[0x4eb6] != 1) return finish();
                    // Original070a types100/120 call2470 before their service callback returns.
                    orderedItemPending = true;
                    finishCast = () => { itemAnimationResult = finish(); orderedItemPending = false; };
                    animationStart = EffectAnimationClock();
                    casting = new(Guid.NewGuid(), "animation", 0, Position.X, Position.Y, [], SpellIndex: 0);
                    NextCastingFrame();
                    return SnapshotCore("");
                }
            }, itemCommand: true);
        }
    }
    public OpeningSnapshot ResolveChurchServiceConfirmation(bool proceed)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!churchOpen || churchConfirmation is not { } pending)
                throw new ArgumentException("No temple service confirmation is pending."); // recovery-guard: e1-church-modal-flow
            churchConfirmation = null;
            return proceed ? pending.Complete() : SnapshotCore("");
        }, itemCommand: true);
    }
    public OpeningSnapshot ResolveChurchRemoveCurseTarget(ushort? handle, bool submit = false, bool? proceed = null)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                if (!churchOpen || !churchCurseSelectionOpen) throw new ArgumentException("No temple Remove Curse item selection is open.");
                if (!CompleteItemSelector(handle, submit, proceed)) return SnapshotCore("");
                if (handle is ushort selected)
                {
                    if (!levels.RemoveCurseTargets().Any(choice => choice.Handle == selected))
                        throw new ArgumentException("Choose an eligible carried item for Remove Curse.");
                    levels.ApplyRemoveCurseTarget(selected);
                }
                ItemStore.Put(Data, 0x3d66, churchCursePreviousMode);
                churchCurseSelectionOpen = false;
                return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot CloseStory()
    {
        lock (gate)
        {
            StoryView previousStory = story ?? throw new ArgumentException("No story window is open.");
            bool startEnding = previousStory.Id == 15 && (Data[0x4eb7] & 1) == 0;
            if (startEnding && pendingStories.Count != 0)
                throw new NotSupportedException("Part One completion with another story page queued is not recovered.");
            StoryView? next = pendingStories.TryPeek(out StoryView? queued) ? queued : null;
            byte previousFlags = Data[0x4eb7], previousEndFlags = Data[0x4d1a];
            string? previousEndingPhase = partOneEndingPhase;
            story = next;
            if (startEnding)
            {
                Data[0x4eb7] |= 1;
                Data[0x4d1a] |= 2;
                partOneEndingPhase = "save";
            }
            try
            {
                OpeningSnapshot snapshot = SnapshotCore("");
                if (next is not null) pendingStories.Dequeue();
                return snapshot;
            }
            catch
            {
                story = previousStory;
                Data[0x4eb7] = previousFlags;
                Data[0x4d1a] = previousEndFlags;
                partOneEndingPhase = previousEndingPhase;
                throw;
            }
        }
    }
    public OpeningSnapshot ResolvePartOneEnding(int result)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            if (partOneEndingPhase is null)
            {
                if (Data[0x4eb6] == 4 && (Data[0x4eb7] & 1) != 0) return SnapshotCore("");
                throw new ArgumentException("No Part One ending save or confirmation is pending.");
            }
            if (partOneEndingPhase == "save")
            {
                if (result == 0) partOneEndingPhase = "confirm";
                else if (result == 1) CompletePartOne();
                else throw new ArgumentOutOfRangeException(nameof(result), "Save As must report its native success or failure result.");
            }
            else if (result == 6) CompletePartOne();
            else partOneEndingPhase = "save";
            return SnapshotCore("");
            });
        }
    }
    void CompletePartOne()
    {
        byte[] winner = System.Text.Encoding.Latin1.GetBytes(OriginalTextRecovery.Read(image, 0x2a1));
        if (winner.Length >= 80) throw new InvalidDataException("The recovered Part One completion text exceeds its native buffer.");
        winner.CopyTo(Data[0x4d8e..]); Data[0x4d8e + winner.Length] = 0;
        Data[0x4eb6] = 4;
        partOneEndingPhase = null;
    }
    internal void PresentStoryPage(ushort page) => PresentStoryWindow(1, page);
    internal void PresentStoryWindow(ushort pageCount, ushort firstPage)
    {
        if (pageCount == 0 || firstPage == 0 || firstPage + pageCount > 16)
            throw new NotSupportedException("This original story page sequence is outside the recovered episode-one resources.");
        for (ushort page = firstPage; page < firstPage + pageCount; page++)
            QueueStory(new(page, StoryTextRecovery.Read(image, page, female)));
    }
    void PresentMessageBox(ushort titleId, ushort textId) =>
        QueueStory(new(textId, OriginalTextRecovery.Read(image, textId), OriginalTextRecovery.Read(image, titleId)));
    void BeginWorldEffectTarget(ushort index)
    {
        if (!WorldEffectQueue.IsTargetSpell(index)) throw new NotSupportedException($"World-effect target spell {index} is not recovered."); // recovery-guard: e1-effect-105
        casting = new(Guid.NewGuid(), "target", 0, Position.X, Position.Y, [], Text: OriginalTextRecovery.Read(image, 0x206), SpellIndex: index);
    }
    void QueueStory(StoryView view)
    {
        if (story is null) story = view; else pendingStories.Enqueue(view);
    }
    public OpeningSnapshot ChooseSpell(int index)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            if (story is not null) throw new NotSupportedException("Close the story window before continuing.");
            if (partOneEndingPhase is not null) throw new NotSupportedException("Resolve the Part One ending before continuing.");
            if (!levels.HasSpellChoice) throw new ArgumentException("No spell choice is pending.");
            levels.ChooseLevelUpSpell(index);
            return running is not null && !levels.HasSpellChoice ? ContinueRunning() : SnapshotCore("");
            }, itemContinuation: running is not null);
        }
    }
    public OpeningSnapshot CastSpell(int index, ushort? itemHandle = null)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            RequireInput();
            if ((uint)index >= 36) throw new ArgumentOutOfRangeException(nameof(index));
            if (world.Player.Data[0x63e + index * 12] >= 0xfe) throw new ArgumentException("This spell is not learned.");
            if (index is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19 or 20 or 23 or 24 or 25 or 26 or 27 or 28 or 29 or 30 or 31 or 32 or 33 or 34 or 35)) throw new NotSupportedException("This spell needs additional casting integration."); // recovery-guard: e1-spell-dispatch
            if (index == 10 ? itemHandle is ushort identifyTarget && !IdentifySpellTargets().Any(item => item.Handle == identifyTarget) :
                index == 17 ? itemHandle is ushort curseTarget && !RemoveCurseSpellTargets().Any(item => item.Handle == curseTarget) : itemHandle is not null)
                throw new ArgumentException(index == 10 ? "Choose an eligible Identify item." : index == 17 ? "Choose an identified cursed carried item." : "This spell does not take an item target.", nameof(itemHandle));
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Leave the merchant before casting.");
            Guid castId = Guid.NewGuid();
            if (unchecked((short)Word(0x4d00)) < unchecked((sbyte)world.Player.Data[0x63e + index * 12]))
            {
                casting = new(castId, "confirmation", 0, Position.X, Position.Y, [],
                    OriginalTextRecovery.Read(image, 0x3f4), OriginalTextRecovery.Read(image, 0x3f5), index, ItemHandle: itemHandle);
            }
            else return SnapshotCore(BeginCasting(castId, index, false, itemHandle) ?? "");
            return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot SelectIdentifyItem(Guid castId, ushort? handle, bool submit = false, bool? proceed = null) => SelectItemTarget(castId, handle, 10, submit, proceed);
    public OpeningSnapshot SelectRemoveCurseItem(Guid castId, ushort? handle, bool submit = false, bool? proceed = null) => SelectItemTarget(castId, handle, 17, submit, proceed);
    OpeningSnapshot SelectItemTarget(Guid castId, ushort? handle, int spellIndex, bool submit, bool? proceed)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
                string name = spellIndex == 10 ? "Identify" : "Remove Curse";
                if (casting is not { Phase: "item-selection" } pending || pending.Id != castId || pending.SpellIndex != spellIndex)
                    throw new ArgumentException($"No matching {name} selection is pending.");
                if (!CompleteItemSelector(handle, submit, proceed)) return SnapshotCore("");
                if (handle is ushort selected && !(spellIndex == 10 ? levels.IdentifyTargets().Contains(selected) :
                    levels.RemoveCurseTargets().Any(choice => choice.Handle == selected)))
                    throw new ArgumentException($"Choose an eligible {name} item.", nameof(handle));
                var selection = itemSelection;
                ItemStore.Put(Data, 0x3d66, 0); // Original1030:01f8 clears selector mode before its caller resumes.
                itemSelection = null;
                string message = "";
                if (handle is ushort target)
                {
                    if (spellIndex == 10)
                    {
                        levels.IdentifySelectedItem(target);
                        message = ItemName(target);
                        if (selection?.RefreshMenu == true) _ = ReadUseMenu(writeMapping: true);
                    }
                    else levels.ApplyRemoveCurseTarget(target);
                }
                Action? finish = finishCast;
                casting = null; finishCast = null;
                if (selection?.Complete is { } complete) return complete(message);
                finish?.Invoke();
                return SnapshotCore(message);
            }, itemContinuation: orderedItemPending);
        }
    }
    bool CompleteItemSelector(ushort? handle, bool submit, bool? proceed)
    {
        if (proceed is bool exit)
        {
            if (!selectorExitConfirmation || handle is not null || submit)
                throw new ArgumentException("No matching item selection confirmation is pending."); // recovery-guard: e1-church-modal-flow
            selectorExitConfirmation = false;
            return exit;
        }
        if (selectorExitConfirmation)
            throw new ArgumentException("Choose Yes or No before continuing item selection."); // recovery-guard: e1-church-modal-flow
        if (handle is null && submit)
        {
            selectorExitConfirmation = true;
            return false;
        }
        return true;
    }
    void BeginItemSelection(Guid castId, int spellIndex, Func<string, OpeningSnapshot>? complete = null, bool refreshMenu = false)
    {
        itemSelection = (complete, refreshMenu);
        ItemStore.Put(Data, 0x3d66, spellIndex == 10 ? (ushort)15 : (ushort)25);
        casting = new(castId, "item-selection", 0, Position.X, Position.Y, [], SpellIndex: spellIndex);
    }
    public OpeningSnapshot ConfirmCast(Guid castId, bool proceed)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            if (casting is not { Phase: "confirmation" } pending || pending.Id != castId)
                throw new ArgumentException("No matching casting confirmation is pending.");
            casting = null;
            string? message;
            try { message = BeginCasting(castId, pending.SpellIndex, proceed, pending.ItemHandle); }
            catch { casting = pending; throw; }
            return SnapshotCore(message ?? "");
            });
        }
    }
    string? BeginCasting(Guid castId, int index, bool proceed, ushort? itemHandle = null)
    {
        void Animate(Action finish)
        {
            finishCast = finish; animationStart = index is 1 or 9 ? AnimationClock() : EffectAnimationClock();
            casting = new(castId, "animation", 0, Position.X, Position.Y, [], SpellIndex: index);
            NextCastingFrame();
        }
        if (index == 10)
        {
            if (itemHandle is not ushort handle)
            {
                levels.BeginIdentifySelection(proceed, () =>
                {
                    BeginItemSelection(castId, 10);
                    finishCast = null;
                });
                return null;
            }
            bool known = MerchantIdentificationRules.IsKnown(items.Record(handle), Data);
            levels.BeginIdentifySpell(handle, proceed);
            return !known && MerchantIdentificationRules.IsKnown(items.Record(handle), Data) ? ItemName(handle) : null;
        }
        if (index == 17)
        {
            if (itemHandle is ushort handle) levels.BeginRemoveCurseSpell(handle, proceed);
            else levels.BeginRemoveCurseSelection(proceed, () =>
            {
                BeginItemSelection(castId, 17);
                finishCast = null;
            });
            return null;
        }
        if (index is 2 or 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35)
        {
            if (index is 28 or 29 ? levels.BeginAreaBallSpell(index, proceed) : index == 2 ? levels.BeginLightSpell(proceed) : index == 3 ? levels.BeginMagicArrowSpell(proceed) : index == 6 ? levels.BeginClairvoyanceSpell(proceed) : index == 7 ? levels.BeginColdBoltSpell(proceed) : index == 13 ? levels.BeginColdBallSpell(proceed) : index == 15 ? levels.BeginFireBoltSpell(proceed) : index == 16 ? levels.BeginLightningBoltSpell(proceed) : index == 31 ? levels.BeginTransmogrifySpell(proceed) : index == 35 ? levels.BeginCloneMonsterSpell(proceed) : index == 34 ? levels.BeginTeleportAwaySpell(proceed) : index == 33 ? levels.BeginHasteMonsterSpell(proceed) : index == 24 ? levels.BeginSlowMonsterSpell(proceed) : levels.BeginSleepMonsterSpell(proceed))
                if (Word(0x32a) != 0 && Word(0x830) == index) casting = new(castId, "target", 0, Position.X, Position.Y, [], Text: OriginalTextRecovery.Read(image, 0x206), SpellIndex: index);
        }
        else if (index is 0 or 14 or 27 or 30) levels.BeginHealingSpell(index, proceed, Animate);
        else if (index == 1) levels.BeginDetectSpell(proceed, Animate);
        else if (index == 9) levels.BeginDetectTrapsSpell(proceed, Animate);
        else if (index == 11) levels.BeginLevitationSpell(proceed);
        else if (index == 12) levels.BeginNeutralizePoisonSpell(proceed, Animate);
        else if (index == 26) levels.BeginRuneOfReturnSpell(proceed);
        else if (index == 32) levels.BeginCreateTrapsSpell(proceed);
        else if (index is >= 18 and <= 20) levels.BeginResistanceSpell(index, proceed, Animate);
        else if (index == 25) levels.BeginTeleportSpell(proceed, finish => Phase(false, finish), finish => Phase(true, finish));
        else if (index == 4) levels.BeginPhaseDoorSpell(proceed, finish => Phase(false, finish), finish => Phase(true, finish));
        else if (index == 8) levels.BeginDetectMonstersSpell(proceed);
        else levels.BeginShieldSpell(proceed, Animate);
        return null;
        void Phase(bool appearing, Action finish) => BeginPhaseAnimation(castId, index, appearing, finish);
    }
    void BeginPhaseAnimation(Guid castId, int index, bool appearing, Action finish)
    {
        finishCast = finish;
        casting = new(castId, "animation", appearing ? 16 : 0, Position.X, Position.Y, [], SpellIndex: index, Appearing: appearing);
        NextCastingFrame();
    }
    void NextCastingFrame()
    {
        if (casting!.SpellIndex is 3 or 7 or 13 or 15 or 16 or 28 or 29)
        {
            var pixel = projectile!.Pixels[casting.Sequence];
            casting = casting with { Projectile = new(Images.GroupIconIndex(image, projectile.Icon), pixel.X, pixel.Y) }; return;
        }
        if (casting!.SpellIndex is 4 or 25)
        {
            casting = casting with { Points = PhaseDoorAnimationRules.Batch(casting.Sequence % 16, (short)(Position.X * 32), (short)(Position.Y * 32))
                .Select(point => new SpellPixelView(point.X, point.Y, "")).ToArray() };
            return;
        }
        if (casting!.SpellIndex is 1 or 9)
        {
            casting = casting with { Points = [], Arcs = ObjectDetectionRules.AnimationRadii(casting.Sequence)
                .Select(radius => new SpellArcView(unchecked((short)(Position.X * 32 + 16)), unchecked((short)(Position.Y * 32 + 16)), radius)).ToArray() };
            return;
        }
        uint random = ItemStore.Read32(world.Player.Data, 0x4eb2);
        var points = SpellAnimationRules.Batch(casting!.SpellIndex is 0 or 12 or 14 or 27 or >= 18 and <= 20 or 30,
            unchecked((short)((Position.X - Word(0x3d84)) * 32)), unchecked((short)((Position.Y - Word(0x4be8)) * 32)), ref random);
        byte[] code = image.Data(image.Segments[21]);
        casting = casting! with { Points = points.Select(point =>
        {
            uint color = casting.SpellIndex == 5 ? 0x00ffffff : ItemStore.Read32(code, 0x2641 + point.PaletteIndex * 4);
            return new SpellPixelView(point.X, point.Y, $"#{color & 255:x2}{(color >> 8) & 255:x2}{(color >> 16) & 255:x2}");
        }).ToArray() };
        ItemStore.Put32(world.Player.Data, 0x4eb2, random);
    }
    public OpeningSnapshot TargetSpell(Guid castId, int x, int y)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x), "Choose a tile inside the map.");
            var target = new MapPosition((short)x, (short)y);
            if ((casting is null || casting is { Phase: "animation", SpellIndex: 3 or 7 or 13 or 15 or 16 or 28 or 29 } active && active.Id == castId) && completedTargetCast == castId && completedTargetPosition == target) return SnapshotCore("");
            if (casting is not { Phase: "target", SpellIndex: 2 or 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35 } pending || pending.Id != castId)
                throw new ArgumentException("No matching spell target is pending.");
            if (pending.SpellIndex == 2) { casting = null; levels.CompleteLightTarget(target); }
            else if (pending.SpellIndex == 6) { levels.CompleteClairvoyanceTarget(target); casting = null; }
            else if (pending.SpellIndex is 23 or 24 or 31 or 33 or 34 or 35)
            {
                casting = null;
                try { if (pending.SpellIndex == 31) levels.CompleteTransmogrifyTarget(target); else if (pending.SpellIndex == 35) levels.CompleteCloneMonsterTarget(target); else if (pending.SpellIndex == 34) levels.CompleteTeleportAwayTarget(target); else if (pending.SpellIndex == 33) levels.CompleteHasteMonsterTarget(target); else if (pending.SpellIndex == 24) levels.CompleteSlowMonsterTarget(target); else levels.CompleteSleepMonsterTarget(target); }
                catch { casting = pending; throw; }
            }
            else
            {
                casting = null;
                try
                {
                    Action<ProjectileAnimation, Action> animate = (animation, finish) =>
                    {
                        projectile = animation; finishCast = finish;
                        casting = new(castId, "animation", 0, Position.X, Position.Y, [], SpellIndex: pending.SpellIndex); NextCastingFrame();
                    };
                    if (pending.SpellIndex == 3) levels.CompleteMagicArrowTarget(target, animate);
                    else if (pending.SpellIndex == 7) levels.CompleteColdBoltTarget(target, animate);
                    else if (pending.SpellIndex is 28 or 29) levels.CompleteAreaBallTarget(pending.SpellIndex, target, animate);
                    else if (pending.SpellIndex == 13) levels.CompleteColdBallTarget(target, animate);
                    else if (pending.SpellIndex == 15) levels.CompleteFireBoltTarget(target, animate);
                    else levels.CompleteLightningBoltTarget(target, animate);
                }
                catch { casting = pending; throw; }
            }
            completedTargetCast = castId; completedTargetPosition = target;
            return SnapshotCore("");
            });
        }
    }
    public OpeningSnapshot CancelTarget(Guid castId)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            if (casting is null && completedTargetCast == castId && completedTargetPosition is null) return SnapshotCore("");
            if (casting is not { Phase: "target", SpellIndex: 2 or 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35 } pending || pending.Id != castId)
                throw new ArgumentException("No matching spell target is pending.");
            casting = null;
            try
            {
                if (pending.SpellIndex == 2) levels.CancelLightTarget(); else if (pending.SpellIndex == 6) levels.CancelClairvoyanceTarget(); else if (pending.SpellIndex == 7) levels.CancelColdBoltTarget(); else if (pending.SpellIndex is 28 or 29) levels.CancelAreaBallTarget(pending.SpellIndex); else if (pending.SpellIndex == 13) levels.CancelColdBallTarget(); else if (pending.SpellIndex == 15) levels.CancelFireBoltTarget(); else if (pending.SpellIndex == 16) levels.CancelLightningBoltTarget(); else if (pending.SpellIndex == 31) levels.CancelTransmogrifyTarget(); else if (pending.SpellIndex == 35) levels.CancelCloneMonsterTarget(); else if (pending.SpellIndex == 34) levels.CancelTeleportAwayTarget(); else if (pending.SpellIndex == 33) levels.CancelHasteMonsterTarget(); else if (pending.SpellIndex == 24) levels.CancelSlowMonsterTarget(); else if (pending.SpellIndex == 23) levels.CancelSleepMonsterTarget(); else levels.CancelMagicArrowTarget();
            }
            catch { casting = pending; throw; }
            completedTargetCast = castId; completedTargetPosition = null;
            return SnapshotCore("");
            });
        }
    }
    public async Task<OpeningSnapshot> AdvanceCastAsync(Guid castId, int sequence)
    {
        ushort delay; int waitingFrom = 0;
        lock (gate)
        {
            if (casting is not { Phase: "animation", SpellIndex: 1 or 3 or 4 or 7 or 9 or 13 or 15 or 16 or 25 or 28 or 29 } pending || pending.Id != castId || pending.Sequence != sequence)
                return AdvanceCast(castId, sequence);
            delay = pending.SpellIndex is 3 or 7 or 13 or 15 or 16 or 28 or 29 ? (ushort)10 : pending.SpellIndex is 4 or 25 ? (ushort)1 : ObjectDetectionRules.AnimationWait(animationStart, AnimationClock(), sequence);
            if (delay != 0) waitingFrom = AnimationClock();
        }
        while (delay != 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Min((int)delay, 14) * 10), timeProvider, CancellationToken.None);
            lock (gate) if (!ObjectDetectionRules.Waiting(waitingFrom, AnimationClock(), delay)) break;
        }
        return AdvanceCast(castId, sequence);
    }
    public OpeningSnapshot AdvanceCast(Guid castId, int sequence)
    {
        lock (gate)
        {
            return AtomicCommand(() =>
            {
            if (completedCast == castId && completedSequence == sequence) return SnapshotCore("");
            if (casting is not { Phase: "animation" } pending || pending.Id != castId)
                throw new ArgumentException("No matching spell animation is pending.");
            if (pending.Sequence > 0 && sequence == pending.Sequence - 1) return SnapshotCore("");
            if (sequence != pending.Sequence) throw new ArgumentException("This animation frame is out of order.");
            if (pending.SpellIndex is 3 or 7 or 13 or 15 or 16 or 28 or 29 ? pending.Sequence + 1 < projectile!.Pixels.Length : pending.SpellIndex is 4 or 25 ? pending.Sequence % 16 < 15 : pending.SpellIndex is 1 or 9 ? pending.Sequence < 11 : SpellAnimationRules.Continue(animationStart, EffectAnimationClock()))
            {
                casting = pending with { Sequence = pending.Sequence + 1 }; NextCastingFrame();
            }
            else
            {
                var finish = finishCast!; finishCast = null; casting = null; finish();
                completedCast = castId; completedSequence = sequence;
                if (itemAnimationResult is { } resumed)
                {
                    itemAnimationResult = null;
                    return resumed;
                }
            }
            return SnapshotCore("");
            }, itemContinuation: orderedItemPending);
        }
    }
    public OpeningSnapshot Snapshot() { lock (gate) return SnapshotCore(""); }
    internal byte[] EncodeApplicationSave()
    {
        lock (gate)
        {
            if (running is not null) throw new NotSupportedException("Finish the running command before saving."); // recovery-guard: e1-calendar

            if (partOneEndingPhase == "confirm")
                throw new NotSupportedException("Answer the Part One ending prompt before saving again.");
            if (Data[0x4eb6] != 1)
                throw new NotSupportedException("Native application Save As is available only during game phase 1.");
            if (churchOpen)
                throw new NotSupportedException("Close the temple before saving."); // recovery-guard: e1-church-modal-flow
            if (bankDeposit is not null)
                throw new NotSupportedException("Resolve the bank dialog before saving."); // recovery-guard: e1-bank-deposit
            if (quantitySelection is not null)
                throw new NotSupportedException("Resolve the quantity selection before saving."); // recovery-guard: e1-container-transfer
            if (junkSale is not null)
                throw new NotSupportedException("Resolve the junk-store sale before saving."); // recovery-guard: e1-town-merchant-dispatch
            if (purchase is not null)
                throw new NotSupportedException("Resolve the native1020:13bf purchase decision before saving."); // recovery-guard: e1-town-merchant-dispatch
            if (story is not null || pendingStories.Count != 0)
                throw new NotSupportedException("Saving while a story page is open is not covered by the native window-state fixtures.");
            if (disarming is not null) throw new NotSupportedException("Finish native1040:0bf2 Disarm target selection before saving."); // recovery-guard: e1-disarm-trap
            if (casting is not null || levels.HasSpellChoice)
                throw new NotSupportedException("Saving while a spell interaction is pending is not recovered.");
            Action rollbackWorld = levels.CaptureRollback(), rollbackPresentation = CapturePresentationRollback();
            try
            {
                FinishInventoryHost();
                return levels.EncodeApplicationSave(inventoryWindowsBound ? InventoryWindows : null);
            }
            catch
            {
                // Save-format/cache failures are InvalidDataException as well as
                // unsupported operations; restore both checkpoints for every failure.
                rollbackWorld(); rollbackPresentation(); throw;
            }
        }
    }
    string ItemName(ushort handle) => ItemNameRecovery.Read(image, items.Record(handle), Data, items.Records);
    OpeningSnapshot SnapshotCore(string message)
    {
        message = string.Join("\r\n", (message.Length == 0 ? Array.Empty<string>() : new[] { message }).Concat(levels.Messages));
        string? deathReason = world.Player.Data[0x4eb6] == 4 ? System.Text.Encoding.Latin1.GetString(Data.Slice(0x4d8e, 80)).Split('\0')[0] : null;
        var wallet = items.Wallet();
        // Original fixed-slot/belt Use remains valid when the bag slot is empty.
        ushort bagHandle = items.PlayerSlot(13);
        ushort[] bagItems = bagHandle == 0 ? [] : items.Contents(bagHandle);
        byte floorIndex = Map[(Position.Y * 64 + Position.X) * 3 + 2];
        ushort floor = floorIndex == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[floorIndex], 2);
        var ground = floor == 0 ? Array.Empty<ItemView>() : items.Contents(floor).Where(handle => handle != 0).Select(handle => new ItemView(handle, ItemName(handle), 0, CanOpen: (items.Record(handle)[9] & 128) != 0 && AccessibleContainer(handle))).ToArray();
        ReconcileInventoryWindows();
        if (openContainers.Count != 0 && !AccessibleContainer(openContainers[^1])) openContainers.Clear();
        ContainerInventoryView? container = openContainers.Count == 0 ? null : new(openContainers[^1], ItemName(openContainers[^1]),
            openContainers.Count > 1 ? openContainers[^2] : null, items.Contents(openContainers[^1]).Select((handle, index) => (handle, index)).Where(entry => entry.handle != 0)
                .Select(entry => new ItemView(entry.handle, ItemName(entry.handle), 0, CanOpen: (items.Record(entry.handle)[9] & 128) != 0, InventorySlot: (ushort)entry.index)).ToArray(),
            (ushort)items.Contents(openContainers[^1]).Length, (items.Record(openContainers[^1])[9] & 64) != 0);
        ushort merchantType = Word(0x5ae);
        ushort stockHandle = merchantType <= 7 ? Word(0x52e + merchantType * 14) : (ushort)0;
        MerchantView? merchant = merchantType <= 7 ? new(merchantType, OriginalTextRecovery.Read(image, titleIds[merchantType]),
            stockHandle == 0 ? [] : items.Contents(stockHandle).Select(handle => new ItemView(handle, ItemName(handle), BuyPrice(handle))).ToArray()) : null;
        MerchantIdentificationView? identification = merchantIdentification is { } pending
            ? new(pending.Handle, OriginalTextRecovery.Read(image, 0x24f), string.Concat(OriginalTextRecovery.Read(image, 0x26d), " ", pending.Fee, " ", OriginalTextRecovery.Read(image, 0x250)), pending.Fee)
            : null;
        ItemView[] identifyTargets = IdentifySpellTargets();
        ItemView[] removeCurseTargets = casting is { Phase: "item-selection", SpellIndex: 17 } ? RemoveCurseChoices() : RemoveCurseSpellTargets();
        ChurchServiceView[] churchServices = churchOpen ? [
            new(0xcc, "Heal Minor Wounds", 500, Word(0x4cfc) < Word(0x4cfe)),
            new(0xcd, "Heal Medium Wounds", 900, Word(0x4cfc) < Word(0x4cfe)),
            new(0xce, "Heal Major Wounds", 1400, Word(0x4cfc) < Word(0x4cfe)),
            new(0xcf, "Heal", 2500, Word(0x4cfc) < Word(0x4cfe)),
            new(0xd0, "Remove Curse", 2500),
            new(0xd1, "Neutralize Poison", 1800,
                TimedDamageQueue.ContainsType(Data, items, TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32) ||
                TimedDamageQueue.ContainsType(Data, items, TimedDamageQueue.FastPointer, TimedDamageQueue.Damage32)),
            new(0xd2, "Rune of Return", 1000),
            .. Enumerable.Range(0, 4).Select(attribute => new ChurchServiceView((ushort)(0xd3 + attribute),
                "Restore " + OriginalTextRecovery.Read(image, (ushort)(0x191 + attribute)), 3000,
                unchecked((sbyte)Data[0x4cf0 + attribute]) < 0 || unchecked((sbyte)Data[0x4cf4 + attribute]) < 0)),
            new(0xd7, "Restore Drained Hit Points", 3000, Word(0x4d2a) != 0)
        ] : [];
        if (churchOpen) churchServices = churchServices.Select(service => service with
            { Enabled = (churchEnabledServices & (1 << (service.Id - 0xcc))) != 0 }).ToArray();
        ItemView[] churchCurseTargets = churchCurseSelectionOpen
            ? RemoveCurseChoices()
            : [];
        ChurchConfirmationView? churchQuestion = churchConfirmation is { } confirmation
            ? new(confirmation.ServiceId, OriginalTextRecovery.Read(image, 0x3ff)) : null;
        ChurchView? church = churchOpen ? new("Temple of Odin", churchServices, churchCurseSelectionOpen, churchCurseTargets, churchQuestion) : null;
        return new(Position.X, Position.Y, unchecked((short)Word(0x4cfc)), unchecked((short)Word(0x4cfe)), unchecked((short)Word(0x4d00)), unchecked((short)Word(0x4d02)),
            Word(0x4d04), ItemStore.Read32(Data, 0x3cfa), Data.Slice(0x4c52, 7).ToArray().Select(value => (int)value).ToArray(), Data.Slice(0x4cec, 4).ToArray().Select(value => (int)value).ToArray(), female, message,
            CurrencyRules.WalletTotal(wallet), wallet.Bank, merchant, bagItems.Select(handle =>
            {
                byte[] item = items.Record(handle); bool canIdentify = CanIdentify(handle);
                ushort[] equipmentSlots = AvailableEquipmentSlots(handle);
                return new ItemView(handle, ItemName(handle), merchant is null || !CanSell(handle) ? 0 : SellPrice(handle), equipmentSlots.Length != 0, CanSell(handle), false, equipmentSlots,
                    canIdentify, canIdentify ? MerchantPricingRules.IdentificationFee(item[0]) : 0, (item[9] & 128) != 0);
            }).ToArray(),
            Enumerable.Range(0, 36).Where(index => world.Player.Data[0x63a + index * 12 + 4] is not (254 or 255))
                .Select(index => new SpellView(index, OriginalTextRecovery.Read(image, Word(0x63a + index * 12)), (sbyte)world.Player.Data[0x63a + index * 12 + 4], (index is >= 0 and <= 20 or 23 or 24 or 25 or 26 or 27 or 28 or 29 or 30 or 31 or 32 or 33 or 34 or 35) && casting is null && disarming is null && story is null && bankDeposit is null && partOneEndingPhase is null && !levels.HasSpellChoice && deathReason is null && merchant is null)).ToArray(),
            GearSlots.Select(entry =>
            {
                ushort handle = items.PlayerSlot(entry.Slot);
                return new GearView(entry.Slot, entry.Label, handle, handle == 0 ? "Empty" : ItemName(handle),
                    handle != 0 && (entry.Slot == 7 || !EquipmentRules.CannotRemove(entry.Slot, items.Record(handle)) && EquipmentRules.SupportsPlain(entry.Slot, items.Record(handle), false, PlayerExpiryQueue.SupportsEquipmentEffect, PlayerExpiryQueue.SupportsEquipmentImmediate)), handle != 0 && (items.Record(handle)[9] & 128) != 0);
            }).ToArray(), Word(0x96), story, levels.HasSpellChoice ? new(levels.PendingSpellLevel,
                levels.PendingSpellChoices.Select(index => new SpellOptionView(index, OriginalTextRecovery.Read(image, Word(0x63a + index * 12)))).ToArray()) : null, deathReason, ground, casting,
            partOneEndingPhase is null ? null : new(partOneEndingPhase, OriginalTextRecovery.Read(image, 0x157), OriginalTextRecovery.Read(image, 0x34a)), identification, identifyTargets, removeCurseTargets, church, container,
            bankDeposit is { } pendingBank ? new(OriginalTextRecovery.Read(image, 0x259), OriginalTextRecovery.Read(image, pendingBank.Deposited ? (ushort)0x25b : (ushort)0x25a), pendingBank.Deposited) : null,
            junkSale is { } pendingSale ? new(pendingSale.Handle, pendingSale.Price, OriginalTextRecovery.Read(image, 0x270),
                pendingSale.IdentificationNotice ? ItemName(pendingSale.Handle) : string.Concat(OriginalTextRecovery.Read(image, 0x26e), " ", pendingSale.Price, " ", OriginalTextRecovery.Read(image, 0x272)),
                pendingSale.IdentificationNotice) : null, ReadUseMenu(), quantitySelection?.View,
            purchase is { } pendingPurchase ? new(pendingPurchase.Handle, pendingPurchase.Price, OriginalTextRecovery.Read(image, 0x26f),
                string.Concat(OriginalTextRecovery.Read(image, 0x26d), " ", pendingPurchase.Price, " ", OriginalTextRecovery.Read(image, 0x272))) : null,
            selectorExitConfirmation ? new(System.Text.Encoding.Latin1.GetString(Data.Slice(0xb8, Data[0xb8..].IndexOf((byte)0))), OriginalTextRecovery.Read(image, 0x37b)) : null, disarming);
    }
}
