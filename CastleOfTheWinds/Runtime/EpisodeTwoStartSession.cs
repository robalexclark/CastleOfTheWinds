using System.Buffers.Binary;
using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record EpisodeTwoObjectSnapshot(byte Index, byte[] State);
public sealed record EpisodeTwoSpellView(int Index, string Name, int ManaCost, bool CanCast);
public sealed record EpisodeTwoStoryView(ushort Page, string Text, bool HasNext);
public sealed record EpisodeTwoSessionSnapshot(ushort Level, short X, short Y, short Health, short MaximumHealth,
    short Mana, short MaximumMana, uint Clock, byte[] Attributes, short Width, short Height, ushort PlayerHandle,
    byte[] Map, EpisodeTwoObjectSnapshot[] Objects, ItemView[] Bag, ItemView[] Ground,
    EpisodeTwoSpellView[] Spells, EpisodeTwoStoryView? Story = null, string? DeathReason = null,
    ItemView[]? IdentifyTargets = null, ItemView[]? RemoveCurseTargets = null, string? Targeting = null);
public sealed record EpisodeTwoMoveResult(bool Moved, EpisodeTwoSessionSnapshot State, string? Message = null);
public sealed record EpisodeTwoPickupResult(EpisodeTwoSessionSnapshot State, string[] Messages);
public sealed record EpisodeTwoItemUseResult(EpisodeTwoSessionSnapshot State, string[] Messages)
{
    public string Message => string.Join("\n", Messages);
}
public sealed record EpisodeTwoSpellCastResult(EpisodeTwoSessionSnapshot State, string[] Messages)
{
    public string Message => string.Join("\n", Messages);
}

public sealed class EpisodeTwoStartSession
{
    readonly NeImage image;
    RecoveredEpisodeTwoStartWorld world;
    readonly byte[] tileDefinitions;
    readonly byte[] tileCategories;
    readonly byte[] tileRevealMarkers;
    readonly byte[] terrainDefinitions;
    readonly Func<DateTime> readLocalClock;
    readonly StartupTimeZone startupTimeZone;
    readonly Dictionary<ushort, byte[]> generatedFloorCaches = new();
    readonly object gate = new();
    bool importedPartOne;
    readonly bool movementAllowed;
    bool coldStartConnector;
    bool coldLevelOneMovement;
    byte[]? levelZeroCache;
    byte[]? levelOneCache;
    ushort nextCacheToken = 1;
    ushort nextGeneratedCacheHandle;
    ushort storyPage;
    string? storyText;
    bool pendingClairvoyanceTarget;
    bool pendingClairvoyanceSpellTarget;
    bool pendingLightTarget;
    bool pendingMagicArrowTarget;

    internal RecoveredEpisodeTwoStartWorld World => world;
    internal byte[]? LevelZeroCache => levelZeroCache;
    internal byte[]? LevelOneCache => levelOneCache;

    public EpisodeTwoStartSession(NeImage image, ReadOnlySpan<byte> attributes,
        StartupTimeZone? startupTimeZone = null)
        : this(image, EpisodeTwoStartWorldRecovery.Create(image, attributes), false, false, true, false, null,
            startupTimeZone)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world)
        : this(image, world, false)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool showPartOneStory)
        : this(image, world, showPartOneStory, showPartOneStory)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool importedPartOne, bool showPartOneStory)
        : this(image, world, importedPartOne, showPartOneStory, movementAllowed: true)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool importedPartOne,
        bool showPartOneStory, bool movementAllowed, bool coldStartConnector = false,
        Func<DateTime>? readLocalClock = null, StartupTimeZone? startupTimeZone = null,
        IReadOnlyDictionary<ushort, byte[]>? generatedFloorCaches = null)
    {
        this.image = image;
        this.world = world;
        this.importedPartOne = importedPartOne;
        this.movementAllowed = movementAllowed;
        this.coldStartConnector = coldStartConnector;
        this.readLocalClock = readLocalClock ?? (() => DateTime.Now);
        this.startupTimeZone = startupTimeZone ?? StartupClockRules.ParseTimeZone(Environment.GetEnvironmentVariable("TZ"));
        if (generatedFloorCaches is not null)
            foreach (var pair in generatedFloorCaches) this.generatedFloorCaches.Add(pair.Key, pair.Value.ToArray());
        byte[] tiles = terrainDefinitions = image.Data(image.Segments[17]);
        tileRevealMarkers = Enumerable.Range(0, 256).Select(tile => tiles[0xF5 + tile * 4]).ToArray();
        nextGeneratedCacheHandle = 0xa000;
        for (int level = 0; level < 28; level++)
        {
            ushort handle = Word(world.Player.Data, 0x3d9c + level * 36);
            if (handle >= nextGeneratedCacheHandle && handle < 0xfffe)
                nextGeneratedCacheHandle = (ushort)(handle + 2);
        }
        tileDefinitions = Enumerable.Range(0, 256).Select(tile => tiles[0xF6 + tile * 4]).ToArray();
        tileCategories = Enumerable.Range(0, 256).Select(tile => tiles[0xF7 + tile * 4]).ToArray();
        if (showPartOneStory)
        {
            world.Player.Data[0x4FCE] = 1;
            world.Player.Data[0x4E35] = 1;
            storyPage = 1;
            storyText = ReadStoryPage(image, 1);
        }
    }

    public EpisodeTwoSessionSnapshot Snapshot()
    {
        lock (gate) return ReadState();
    }

    internal byte[] EncodeApplicationSave()
    {
        lock (gate)
        {
            if (storyPage != 0) throw new NotSupportedException("Episode Two saves are unavailable while a story page is open.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Episode Two saves are unavailable while a target is pending.");
            return EpisodeTwoApplicationSavePrefix.Encode(world);
        }
    }

    public EpisodeTwoMoveResult Move(ushort action)
    {
        lock (gate)
        {
            byte[] data = world.Player.Data;
            if (data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot move.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before moving.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            if (!movementAllowed) throw new NotSupportedException("Cold-start Episode Two application-save movement is not yet recovered.");
            if (Word(data, 0x0096) is >= 3 and <= 5) return MoveGeneratedDungeonFloor(action);
            if (Word(data, 0x0096) == 2 && action is 9 or 10)
                throw new NotSupportedException("C2 level-two stair transitions into generated floors are not yet recovered.");
            bool keepStory = IsKeepStoryTarget(data, action);
            bool connector = EpisodeTwoLevelTransitionRecovery.IsConnectorEntry(world, action) ||
                coldStartConnector && action == 1 && data[0x4E23] == 20 && data[0x4E22] == 0 ||
                EpisodeTwoLevelTransitionRecovery.IsColdWalkedConnectorEntry(world, action);
            bool coldConnectorStep = coldStartConnector && EpisodeTwoLevelTransitionRecovery.IsColdStartStep(world, action);
            bool coldWalkedConnector = EpisodeTwoLevelTransitionRecovery.IsColdWalkedConnectorEntry(world, action);
            if (coldStartConnector && !connector && !coldConnectorStep &&
                EpisodeTwoLevelTransitionRecovery.IsColdBlockedStartInput(world, action))
                return new(false, ReadState(), null);
            if (coldStartConnector && !connector && !coldConnectorStep &&
                !(action == 5 && data[0x4E23] == 20 && data[0x4E22] is >= 1 and <= 15))
                throw new NotSupportedException("Cold-start Episode Two supports only captured floor and level-one stair routes.");
            bool returnedDescentStep = EpisodeTwoLevelTransitionRecovery.IsReturnedLevelZeroDescentStep(world, action);
            bool returnedConnector = returnedDescentStep && action == 1;
            bool repeatedLevelOneReturnStep = EpisodeTwoLevelTransitionRecovery.IsReenteredLevelOneReturnStep(world, action);
            bool repeatedReturnStep = EpisodeTwoLevelTransitionRecovery.IsRepeatedReturnDescentStep(world, action);
            bool levelTwoConnector = EpisodeTwoLevelTransitionRecovery.IsLevelTwoConnectorEntry(world, action);
            bool returnedLevelTwoReentry = EpisodeTwoLevelTransitionRecovery.IsReturnedLevelTwoReentry(world, action);
            bool levelTwoReturn = EpisodeTwoLevelTransitionRecovery.IsLevelTwoReturnEntry(world, action);
            bool levelTwoReturnExitStep = EpisodeTwoLevelTransitionRecovery.IsLevelTwoReturnExitStep(world, action);
            bool levelOne = Word(data, 0x0096) == 1;
            bool levelOneReturn = EpisodeTwoLevelTransitionRecovery.IsLevelOneReturnEntry(world, action);
            bool importedConnector = connector && importedPartOne && data[0x4FCE] == 1;
            bool coldConnector = connector && coldStartConnector;
            bool importedLevelTwoConnector = levelTwoConnector && importedPartOne && data[0x4FCE] == 1;
            if (levelOne)
            {
                if (data[0x4FCE] == 1)
                {
                    if (!importedPartOne || levelZeroCache is null)
                        throw new NotSupportedException("C2 imported mode1 level-one movement requires its recovered level-zero cache.");
                    if (coldLevelOneMovement) EpisodeTwoLevelTransitionRecovery.RequireColdLevelOneMovementSource(image, world, action);
                    else EpisodeTwoLevelTransitionRecovery.RequireImportedLevelOneMovementSource(image, world);
                }
                else if (returnedLevelTwoReentry) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelTwoReentrySource(image, world);
                else if (levelTwoReturnExitStep) EpisodeTwoLevelTransitionRecovery.RequireLevelTwoReturnExitSource(image, world);
                else if (repeatedLevelOneReturnStep) EpisodeTwoLevelTransitionRecovery.RequireReenteredLevelOneReturnSource(image, world);
                else EpisodeTwoLevelTransitionRecovery.RequireLevelOneMovementSource(image, world);
            }
            if ((connector || levelTwoConnector) && data[0x4FCE] == 1 && !importedConnector && !importedLevelTwoConnector && !coldConnector)
                throw new NotSupportedException("C2 imported mode1 connector transition requires unrecovered level-cache save/restore.");
            if ((connector || levelTwoConnector) && data[0x4FCE] != 0 && !importedConnector && !importedLevelTwoConnector && !coldConnector)
                throw new NotSupportedException("C2 connector transition is recovered only for fresh mode0 sessions.");
            byte[]? importedCache = null;
            byte[]? importedLevelOneCache = null;
            if (connector)
            {
                if (coldConnector)
                {
                    EpisodeTwoLevelTransitionRecovery.RequireColdConnectorSource(image, world, action);
                    importedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else if (importedConnector)
                {
                    EpisodeTwoLevelTransitionRecovery.RequireImportedConnectorSource(image, world);
                    importedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else EpisodeTwoLevelTransitionRecovery.RequireFreshConnectorSource(image, world);
            }
            if (returnedDescentStep) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelZeroSource(image, world);
            if (levelTwoConnector)
            {
                if (importedLevelTwoConnector)
                {
                    EpisodeTwoLevelTransitionRecovery.RequireImportedLevelTwoConnectorSource(image, world, coldLevelOneMovement);
                    importedLevelOneCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else if (returnedLevelTwoReentry) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelTwoReentrySource(image, world);
                else EpisodeTwoLevelTransitionRecovery.RequireFreshLevelTwoConnectorSource(image, world);
            }
            if (levelTwoReturn) EpisodeTwoLevelTransitionRecovery.RequireLevelTwoReturnSource(image, world);
            bool levelTwo = Word(data, 0x0096) == 2;
            bool returnedLevelTwoArchwayEntry = EpisodeTwoLevelTwoRecovery.IsReturnedLevelTwoArchwayEntry(world, action);
            bool returnedLevelTwoCorridorStep = EpisodeTwoLevelTwoRecovery.IsReturnedLevelTwoCorridorStep(world, action);
            bool levelTwoArchway = IsLevelTwoArchwayEntry(data, action, importedPartOne, returnedLevelTwoArchwayEntry);
            bool levelTwoArchwayReturn = IsLevelTwoArchwayReturn(data, action);
            string? pageText = keepStory ? ReadStoryPage(image, 2) : null;
            if (keepStory && !HasFreshKeepStoryState(data))
                throw new NotSupportedException("The keep's repeat-story branch is not recovered.");
            RecoveredEpisodeTwoStartWorld movementWorld = levelTwoConnector || levelTwo ? CloneWorld(world) : world;
            byte[][] movementActors = levelTwo
                ? EpisodeTwoLevelTwoRecovery.RequireSupportedMovementActors(image, movementWorld, action, importedPartOne)
                : levelTwoReturnExitStep
                    ? EpisodeTwoLevelTwoRecovery.RequireReturnedLevelTwoExitStepActors(image, movementWorld, action,
                        BinaryPrimitives.ReadUInt32LittleEndian(movementWorld.Player.Data.AsSpan(0x3D0A)))
                    : returnedLevelTwoReentry
                        ? EpisodeTwoLevelTwoRecovery.RequireReturnedLevelTwoReentryActors(image, movementWorld)
                    : [];
            byte[] movementData = movementWorld.Player.Data;
            bool startLevelRune = Word(movementData, 0x0096) is 0 or 1 &&
                Word(movementData, 0x4F1E) != 0 && Word(movementData, 0x4F20) == 127;
            bool allowKnownDayEffectTick = (levelTwo || startLevelRune) && movementActors.All(actor => (actor[10] & 1) == 0);
            uint previousClock = BinaryPrimitives.ReadUInt32LittleEndian(movementWorld.Player.Data.AsSpan(0x3D0A));
            bool runeBlockedByHelm = Word(movementData, 0x4F1E) != 0 && Word(movementData, 0x4F20) == 127 &&
                Carries(new ItemStore(movementWorld, image), 9, 8);
            bool playerBumpTarget = levelTwo && action == 7 && movementData[0x4E22] == 15 &&
                (movementData[0x4E23] == 14 && movementData[0x0CF2 + (15 * 64 + 13) * 3 + 2] == 42 ||
                 movementData[0x4E23] == 19 && movementData[0x0CF2 + (15 * 64 + 18) * 3 + 2] == 42) ||
                levelTwo && action == 1 && movementData[0x4E23] == 2 && movementData[0x4E22] == 15 &&
                movementData[0x0CF2 + (14 * 64 + 2) * 3 + 2] == 42;
            bool creeperBumpTarget = levelTwo && action == 7 && movementData[0x4E23] == 23 && movementData[0x4E22] == 12 &&
                movementData[0x0CF2 + (12 * 64 + 22) * 3 + 2] == 44;
            if (creeperBumpTarget)
            {
                string message = EpisodeTwoLevelTwoRecovery.RunCapturedCreeperPlayerMelee(image, movementWorld, movementActors, action, previousClock);
                world = movementWorld;
                return new(false, ReadState(), message);
            }
            if (playerBumpTarget)
            {
                string message = EpisodeTwoLevelTwoRecovery.RunCapturedPlayerMelee(image, movementWorld, movementActors, action, previousClock);
                world = movementWorld;
                return new(false, ReadState(), message);
            }
            string? expiredDayEffectMessage = null;
            bool moved = coldConnector && !coldWalkedConnector || EpisodeTwoPlayerMovementRules.Move(movementWorld.Player.Data, tileDefinitions, action,
                keepStory, connector, levelOne, levelTwoConnector, levelTwo, importedPartOne, returnedDescentStep,
                repeatedLevelOneReturnStep, repeatedReturnStep, coldConnectorStep || coldWalkedConnector, levelTwoReturn,
                levelTwoReturnExitStep, returnedLevelTwoReentry, returnedLevelTwoArchwayEntry || returnedLevelTwoCorridorStep,
                allowKnownDayEffectTick, dayEffectExpired: message => expiredDayEffectMessage = message,
                runeBlockedByHelm: runeBlockedByHelm);
            string? actorMessage = moved && (levelTwo || levelTwoReturnExitStep || returnedLevelTwoReentry)
                ? EpisodeTwoLevelTwoRecovery.RunSupportedMovementActors(image, movementWorld, movementActors, action, previousClock, importedPartOne)
                : null;
            if (moved && connector && importedConnector)
            {
                levelZeroCache = importedCache ?? throw new InvalidDataException("The imported level-zero cache was not captured before the connector move.");
                // shortcut: session tokens represent the shimmed GlobalAlloc handles; replace when native cache handles are restored.
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3D9C), nextCacheToken++);
                world = EpisodeTwoLevelTransitionRecovery.EnterImportedLevelOne(image, movementWorld);
            }
            else if (moved && connector && coldConnector)
            {
                levelZeroCache = importedCache ?? throw new InvalidDataException("The cold level-zero cache was not captured before the connector move.");
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3D9C), 0xA000);
                world = EpisodeTwoLevelTransitionRecovery.EnterImportedLevelOne(image, movementWorld, coldStart: true,
                    coldWalkedConnector: coldWalkedConnector);
                if (!coldWalkedConnector) EpisodeTwoPlayerMovementRules.AdvanceCalendar(world.Player.Data, 25);
                importedPartOne = true;
                coldLevelOneMovement = true;
                coldStartConnector = false;
            }
            else if (moved && connector) world = EpisodeTwoLevelTransitionRecovery.EnterLevelOne(image, movementWorld);
            else if (moved && levelOneReturn) world = EpisodeTwoLevelTransitionRecovery.ReturnToLevelZero(image, movementWorld);
            else if (moved && returnedConnector) world = EpisodeTwoLevelTransitionRecovery.ReenterLevelOne(image, movementWorld);
            else if (moved && levelTwoReturn) world = EpisodeTwoLevelTransitionRecovery.ReturnFromLevelTwo(image, movementWorld);
            else if (moved && levelTwoConnector && importedLevelTwoConnector)
            {
                levelOneCache = importedLevelOneCache ?? throw new InvalidDataException("The imported level-one cache was not captured before the connector move.");
                BinaryPrimitives.WriteUInt16LittleEndian(movementWorld.Player.Data.AsSpan(0x3DC0), coldLevelOneMovement ? (ushort)0xA002 : nextCacheToken++);
                world = EpisodeTwoLevelTransitionRecovery.EnterLevelTwo(image, movementWorld, coldLevelOneMovement, returnedLevelTwoReentry);
                if (coldLevelOneMovement) BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3DC0), 0xA002);
            }
            else if (moved && levelTwoConnector)
            {
                if (coldLevelOneMovement) BinaryPrimitives.WriteUInt16LittleEndian(movementWorld.Player.Data.AsSpan(0x3DC0), 0xA002);
                world = EpisodeTwoLevelTransitionRecovery.EnterLevelTwo(image, movementWorld, coldLevelOneMovement, returnedLevelTwoReentry);
                if (coldLevelOneMovement) BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3DC0), 0xA002);
            }
            else if (moved) world = movementWorld;
            if (moved && keepStory)
            {
                world.Player.Data[0x4E36] = 1;
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x023A), 4);
                storyPage = 2;
                storyText = pageText;
            }
            string? movementMessage = levelTwoArchway
                ? "You feel a chill run down your spine as you pass under the archway!"
                : levelTwoArchwayReturn ? "You feel a sense of relief as you pass under the archway!" : actorMessage;
            if (expiredDayEffectMessage is not null)
                movementMessage = movementMessage is null ? expiredDayEffectMessage : expiredDayEffectMessage + "\n" + movementMessage;
            return new(moved, ReadState(), movementMessage);
        }
    }

    EpisodeTwoMoveResult MoveGeneratedDungeonFloor(ushort action)
    {
        if (action is 9 or 10)
        {
            return MoveGeneratedDungeonStair(action);
        }
        if (action == 42)
            throw new NotSupportedException("C2 generated-floor Search requires the unrecovered 600-tick scheduler path.");
        if (action is < 1 or > 8)
            throw new NotSupportedException("C2 generated-floor actions outside movement, stairs and Search are not recovered.");
        RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
        byte[] data = stagedWorld.Player.Data;
        Span<byte> calendar = stackalloc byte[4];
        data.AsSpan(0x4d5b, 4).CopyTo(calendar);
        var actorTarget = new MapPosition(data[0x4e23], data[0x4e22]);
        MapPosition? destination = action is >= 1 and <= 8
            ? MovementRules.GetBoundedDestination(action, actorTarget, (short)Word(data, 0x038a), (short)Word(data, 0x0388), 0)?.Position
            : null;
        byte trapIndex = 0;
        bool supportedSpikeTrap = false;
        bool randomTrapdoor = false;
        if (destination is { } target)
        {
            int cell = 0x0cf2 + (target.Y * 64 + target.X) * 3;
            if ((data[cell + 1] & 1) != 0)
            {
                supportedSpikeTrap = EpisodeTwoDungeonTrapActions.Supports(data, tileCategories, stagedWorld.MapObjects, target, out trapIndex);
                randomTrapdoor = !supportedSpikeTrap && EpisodeTwoDungeonTrapActions.IsRandomTrapdoor(
                    data, tileCategories, stagedWorld.MapObjects, target);
                if (!supportedSpikeTrap && !randomTrapdoor)
                    throw new NotSupportedException("This C2 generated-floor event or trap type is not recovered.");
            }
        }
        if (!EpisodeTwoPlayerMovementRules.MoveGeneratedDungeonFloorStep(data, tileDefinitions, action,
                supportedSpikeTrap || randomTrapdoor, advanceCalendar: !randomTrapdoor))
            return new(false, ReadState());
        var items = new ItemStore(stagedWorld, image);
        if (randomTrapdoor)
        {
            var transition = EpisodeTwoDungeonTrapActions.TriggerRandomTrapdoor(image, data, stagedWorld.MapObjects,
                stagedWorld.ObjectHandles, items, destination!.Value);
            stagedWorld = stagedWorld with
            {
                Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
            };
            return MoveGeneratedDungeonFloorToLevel(stagedWorld, transition.DestinationLevel, null, null,
                [transition.Message], actionAlreadyAdvanced: false);
        }
        string[] trapMessages = supportedSpikeTrap
            ? EpisodeTwoDungeonTrapActions.Trigger(image, data, stagedWorld.MapObjects, stagedWorld.ObjectHandles, items,
                tileDefinitions, tileCategories, tileRevealMarkers, trapIndex)
            : [];
        var actorMessages = new List<string>();
        byte[][] actors = ReadScheduledActors(data, items);
        if (!RunGeneratedFloorActors(data, stagedWorld, items, actors,
                new(data[0x4e23], data[0x4e22]), actorMessages,
                allowCapturedRandomMoves: Word(data, 0x0096) == 5))
            throw new NotSupportedException("C2 generated-floor movement is recovered only while every actor remains on a clock-only branch.");
        if (data[0x4fce] == 4) calendar.CopyTo(data.AsSpan(0x4d5b));
        world = stagedWorld;
        string message = string.Join("\n", trapMessages.Concat(actorMessages));
        return new(true, ReadState(), message.Length == 0 ? null : message);
    }

    EpisodeTwoMoveResult MoveGeneratedDungeonStair(ushort action)
    {
        EpisodeTwoStairConnection connection = EpisodeTwoGeneratedStairRules.FindConnection(world.Player.Data, action)
            ?? throw new NotSupportedException("C2 generated-level climb actions require the matching recorded stair and connection.");
        if (connection.DestinationLevel is < 3 or > 5)
            throw new NotSupportedException("C2 generated-level stair transitions to levels outside three through five are not recovered.");
        return MoveGeneratedDungeonFloorToLevel(CloneWorld(world), connection.DestinationLevel,
            connection.DestinationEntry, null, [], actionAlreadyAdvanced: false);
    }

    EpisodeTwoMoveResult MoveGeneratedDungeonFloorToLevel(RecoveredEpisodeTwoStartWorld stagedWorld,
        ushort destinationLevel, byte? destinationEntry, uint? generationSeed, string[] messages,
        bool actionAlreadyAdvanced)
    {
        byte[] data = stagedWorld.Player.Data;
        if (data[0x4fce] != 1 || Word(data, 0x3d9c + Word(data, 0x0096) * 36) != 0 ||
            Enumerable.Range(0, 12).Any(index => Word(data, 0x42a + index * 14 + 12) != 0))
            throw new NotSupportedException("C2 generated-floor transition requires an uncached active floor and empty companion-transfer slots.");
        if (nextGeneratedCacheHandle is 0 or > 0xfffc)
            throw new NotSupportedException("C2 generated-floor cache handle space is exhausted.");

        var items = new ItemStore(stagedWorld, image);
        ushort sourceLevel = Word(data, 0x0096), sourceCacheHandle = nextGeneratedCacheHandle;
        byte[] sourceCache = EpisodeTwoLevelCacheRecovery.Save(stagedWorld, sourceCacheHandle);
        int destinationDescriptor = 0x3d9c + destinationLevel * 36;
        ushort destinationCacheHandle = Word(data, destinationDescriptor);
        Dictionary<ushort, byte[]> stagedCaches = generatedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value);
        stagedCaches.Add(sourceCacheHandle, sourceCache);

        stagedWorld = EpisodeTwoLevelCacheRecovery.ClearActiveFloor(stagedWorld, items);
        ItemStore.Put(data, 0x0096, destinationLevel);
        int levelDescriptor = 0x3da0 + destinationLevel * 36;
        ItemStore.Put(data, 0x0388, data[levelDescriptor]);
        ItemStore.Put(data, 0x038a, data[levelDescriptor + 1]);
        if (destinationCacheHandle != 0)
        {
            if (!stagedCaches.Remove(destinationCacheHandle, out byte[]? cache))
                throw new NotSupportedException("C2 generated-level cache handle has no session-owned floor payload.");
            stagedWorld = EpisodeTwoLevelCacheRecovery.Decode(cache, stagedWorld, items, out int consumed);
            if (consumed != cache.Length) throw new InvalidDataException("C2 generated-level cache restore left unread bytes.");
            ItemStore.Put(data, destinationDescriptor, (ushort)0);
        }
        else
        {
            uint seed = generationSeed ?? StartupClockRules.Sample(readLocalClock, startupTimeZone);
            stagedWorld = EpisodeTwoGeneratedLevelBuilder.Create(image, stagedWorld, items, seed);
        }

        byte x, y;
        if (destinationEntry is byte entryIndex)
        {
            int entry = 0x3da2 + destinationLevel * 36 + entryIndex * 4;
            x = data[entry + 1];
            y = data[entry];
        }
        else
        {
            uint random = ItemStore.Read32(data, 0x4fca);
            MapPosition? landing = EpisodeTwoDungeonFloorPlacementRules.Find(data, 1, index =>
            {
                if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record) || record.Length < 8)
                    throw new InvalidDataException("C2 random floor arrival references an unresolved map object.");
                return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                    ItemStore.Word(record, 6));
            }, ref random);
            if (landing is not MapPosition point)
                throw new NotSupportedException("C2 random floor arrival has no available native landing cell.");
            ItemStore.Put32(data, 0x4fca, random);
            x = checked((byte)point.Y);
            y = checked((byte)point.X);
        }
        if (x >= stagedWorld.Width || y >= stagedWorld.Height)
            throw new InvalidDataException("C2 generated-floor stair entry lies outside the loaded map.");
        data[0x4e24] = data[0x4e22]; data[0x4e25] = data[0x4e23];
        data[0x4e23] = x; data[0x4e22] = y;
        VisibilityRules.MarkNearby(data.AsSpan(0x0cf2, stagedWorld.Height * 64 * 3), stagedWorld.Width,
            stagedWorld.Height, new(x, y), Word(data, 0x4e26));
        int cell = 0x0cf2 + (y * 64 + x) * 3;
        if ((data[cell + 1] & 8) != 0)
            RoomRevealRules.Reveal(data.AsSpan(0x0cf2, stagedWorld.Height * 64 * 3), stagedWorld.Width,
                stagedWorld.Height, new(x, y), tileRevealMarkers, tileDefinitions);

        if (destinationCacheHandle != 0) SynchronizeGeneratedFloorActorClocks(data, items);
        if (!actionAlreadyAdvanced)
        {
            ushort elapsed = ActionCostRules.ScaleRatio(
                ActionCostRules.ScalePercent(50, Word(data, 0x4e1e)), Word(data, 0x4e1c), Word(data, 0x4e1a));
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, elapsed);
            if (elapsed != 0) data[0x4e2e] = 0;
        }
        byte[][] actors = ReadScheduledActors(data, items);
        var actorMessages = new List<string>();
        if (!RunGeneratedFloorActors(data, stagedWorld, items, actors, new(x, y), actorMessages,
                allowCapturedRandomMoves: destinationCacheHandle != 0))
            throw new NotSupportedException("C2 generated-floor transition reached an unrecovered actor turn.");

        stagedWorld = stagedWorld with
        {
            Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        world = stagedWorld;
        generatedFloorCaches.Clear();
        foreach (var pair in stagedCaches) generatedFloorCaches.Add(pair.Key, pair.Value);
        nextGeneratedCacheHandle = checked((ushort)(sourceCacheHandle + 2));
        messages = [.. messages, .. actorMessages];
        return new(true, ReadState(), messages.Length == 0 ? null : string.Join("\n", messages));
    }

    bool RunGeneratedFloorActors(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        byte[][] actors, MapPosition actorTarget, List<string> messages, bool allowCapturedRandomMoves = false)
    {
        foreach (byte[] actor in actors)
        {
            uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
            uint due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
            if (allowCapturedRandomMoves && IsCapturedSpecies65ClockOnlyTurn(data, actor, due, now))
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            else if ((actor[10] & 1) != 0 && due < now &&
                (actor[1] is 97 or 115 or >= 35 and <= 58 || allowCapturedRandomMoves &&
                    (IsCapturedGeneratedRandomMove(data, actor) || IsCapturedGeneratedWanderMove(actor))))
            {
                if (!RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages, allowCapturedRandomMoves))
                    throw new NotSupportedException($"C2 generated-floor turn is unrecovered for species {actor[1]} at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
            }
            else if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, [actor], allowActiveDefault: true))
                throw new NotSupportedException($"C2 generated-floor turn is unrecovered for species {actor[1]} at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
            if (data[0x4fce] == 4) break;
        }
        return true;
    }

    static bool IsCapturedSpecies65ClockOnlyTurn(byte[] data, byte[] actor, uint due, uint now)
    {
        if (actor[1] != 65 || actor[10] != 0x05 || due >= now) return false;
        int distance = MovementRules.GetDistance(new(actor[23], actor[22]), new(data[0x4e23], data[0x4e22]));
        return distance >= 2;
    }

    static bool IsCapturedGeneratedRandomMove(byte[] data, byte[] actor)
    {
        if (actor[1] is not (19 or 20 or 31 or 53 or 73 or 83 or 104 or 115) ||
            actor[24] != 0xff || actor[25] != 0xff) return false;
        int cell = 0x0cf2 + (actor[22] * 64 + actor[23]) * 3;
        return actor[21] == 0xff || (data[cell + 1] & 0x20) != 0;
    }

    static bool IsCapturedGeneratedWanderMove(byte[] actor) =>
        (actor[1] is 31 or 53 or 83) && actor[21] <= 7 && actor[24] == 0xff && actor[25] == 0xff;

    static void SynchronizeGeneratedFloorActorClocks(byte[] data, ItemStore items)
    {
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        foreach (byte[] actor in ReadScheduledActors(data, items))
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
    }

    bool RelocateGeneratedActorToEmptyCell(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, byte[] actor, MapPosition destination)
    {
        int width = stagedWorld.Width, height = stagedWorld.Height;
        var indices = new byte[height * 64];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            indices[y * 64 + x] = data[0x0cf4 + (y * 64 + x) * 3];
        var records = new MapObjectRecord?[256];
        foreach (var pair in stagedWorld.MapObjects)
        {
            byte[] raw = pair.Value;
            ushort contents = ItemStore.Word(raw, 2), count = 0;
            if (contents != 0)
            {
                byte[] list = items.Record(contents);
                if (list.Length < 0x26) return false;
                count = ItemStore.Word(list, 0x24);
            }
            if (ItemStore.Word(data, 0x4a66 + pair.Key * 2) != stagedWorld.ObjectHandles[pair.Key]) return false;
            records[pair.Key] = new(ItemStore.Word(raw, 0), contents, raw[4], raw[5],
                ItemStore.Word(raw, 6), count);
        }
        byte[] code = image.Data(image.Segments[15]);
        EntityRelocation relocation = EntityRelocationRules.Commit(
            new MapPosition(actor[23], actor[22]), destination, stagedWorld.Width, stagedWorld.Height,
            ItemStore.Word(actor, 28), actor[21], ItemStore.Read32(actor, 14), actor[7], actor[6],
            indices, records, code.AsSpan(0x0aa7, 49));
        if (!relocation.Success || stagedWorld.ObjectHandles is not Dictionary<byte, ushort> handles ||
            stagedWorld.MapObjects is not Dictionary<byte, byte[]> mapObjects) return false;

        var updatedObjects = new Dictionary<byte, byte[]>();
        for (int slot = 1; slot < records.Length; slot++)
        {
            if (records[slot] is not MapObjectRecord value) continue;
            byte index = checked((byte)slot);
            if (!handles.TryGetValue(index, out ushort handle))
            {
                handle = ItemStore.Word(data, 0x4a66);
                if (handle != 0)
                {
                    if (!items.Records.TryGetValue(handle, out byte[]? freeRecord) || freeRecord.Length != 8 ||
                        freeRecord.AsSpan().ContainsAnyExcept((byte)0)) return false;
                    ItemStore.Put(data, 0x4a66, (ushort)0);
                    freeRecord.AsSpan().Clear();
                }
                else handle = items.Allocate(new byte[8]);
                handles.Add(index, handle);
                ItemStore.Put(data, 0x4a66 + index * 2, handle);
            }
            byte[] record = items.Record(handle);
            ItemStore.Put(record, 0, value.EntityReference);
            ItemStore.Put(record, 2, value.ContentsReference);
            record[4] = value.Flags4; record[5] = value.Flags5;
            ItemStore.Put(record, 6, value.Word6);
            updatedObjects.Add(index, record);
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            data[0x0cf4 + (y * 64 + x) * 3] = indices[y * 64 + x];
        actor[21] = relocation.Direction;
        actor[22] = checked((byte)destination.Y); actor[23] = checked((byte)destination.X);
        ItemStore.Put32(actor, 14, relocation.Clock);
        mapObjects.Clear();
        foreach (var pair in updatedObjects) mapObjects.Add(pair.Key, pair.Value);
        return true;
    }

    bool RunGeneratedDefaultActor(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        byte[] actor, MapPosition actorTarget, uint now, List<string> messages, bool recycleEmptyMapObject = false)
    {
        if ((ItemStore.Word(actor, 10) & 0x202) != 2 || actor[6] == 0 || actor[21] is > 7 and not 0xff ||
            actor[24] == 0xff != (actor[25] == 0xff)) return false;
        if (Enumerable.Range(0, actor[18]).Any(index => (actor[36 + index * 4] & 1) != 0)) return false;
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte[] creatureDefinitions = creatureCode;
        uint random = ItemStore.Read32(data, 0x4fca);
        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(random, bound);
            random = step.State;
            ItemStore.Put32(data, 0x4fca, random);
            return step.Value;
        }
        bool CanEnter(MapPosition point, ushort mode)
        {
            int cell = 0x0cf2 + (point.Y * 64 + point.X) * 3;
            byte index = data[cell + 2];
            ushort? first = null;
            if (index != 0)
            {
                if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record)) return false;
                first = ItemStore.Word(record, 0);
            }
            return EpisodeTwoCreatureMovementRules.CanEnter(creatureDefinitions, terrainDefinitions,
                Word(data, 0x038a), Word(data, 0x0388), actorTarget, point.X, point.Y,
                data[cell], data[0x0cf2 + (actor[22] * 64 + actor[23]) * 3], mode, actor[1], first);
        }
        void Delay()
        {
            uint amount = (uint)Math.Max(1, actor[7] * 50 / actor[6]);
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
                BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + amount));
        }
        bool Relocate(MapPosition destination)
        {
            int oldCell = 0x0cf2 + (actor[22] * 64 + actor[23]) * 3;
            int newCell = 0x0cf2 + (destination.Y * 64 + destination.X) * 3;
            byte sourceIndex = data[oldCell + 2], destinationIndex = data[newCell + 2];
            if (sourceIndex == 0 || !stagedWorld.ObjectHandles.TryGetValue(sourceIndex, out ushort sourceHandle) ||
                !stagedWorld.MapObjects.TryGetValue(sourceIndex, out byte[]? sourceObject) ||
                sourceHandle != ItemStore.Word(data, 0x4a66 + sourceIndex * 2) ||
                ItemStore.Word(sourceObject, 0) != ItemStore.Word(actor, 28)) return false;
            if (destinationIndex == 0)
                return RelocateGeneratedActorToEmptyCell(data, stagedWorld, items, actor, destination);
            if (!stagedWorld.MapObjects.TryGetValue(destinationIndex, out byte[]? destinationObject) ||
                ItemStore.Word(destinationObject, 0) != 0) return false;
            if (Word(sourceObject, 2) == 0)
            {
                if (recycleEmptyMapObject)
                {
                    if (Word(data, 0x4a66) != 0 ||
                        stagedWorld.MapObjects is not Dictionary<byte, byte[]> mapObjects ||
                        stagedWorld.ObjectHandles is not Dictionary<byte, ushort> objectHandles) return false;
                    ItemStore.Put(data, 0x4a66, sourceHandle);
                    ItemStore.Put(data, 0x4a66 + sourceIndex * 2, (ushort)0);
                    mapObjects.Remove(sourceIndex);
                    objectHandles.Remove(sourceIndex);
                }
                data[oldCell + 2] = 0;
            }
            ItemStore.Put(sourceObject, 0, 0);
            ItemStore.Put(destinationObject, 0, ItemStore.Word(actor, 28));
            sourceObject.CopyTo(items.Record(sourceHandle), 0);
            destinationObject.CopyTo(items.Record(stagedWorld.ObjectHandles[destinationIndex]), 0);
            actor[21] = creatureCode[0xaa7 + (destination.Y - actor[22] + 3) * 7 + destination.X - actor[23] + 3];
            actor[22] = checked((byte)destination.Y);
            actor[23] = checked((byte)destination.X);
            Delay();
            return true;
        }

        uint due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
        for (int turn = 0; due < now && turn < 16; turn++)
        {
            actor[26] = 0;
            MapPosition? destination;
            if (actor[1] == 97)
            {
                byte range = creatureCode[0x00bd + actor[1] * 0x12 + 4];
                var origin = new MapPosition(actor[23], actor[22]);
                var player = new MapPosition(data[0x4e23], data[0x4e22]);
                int distance = MovementRules.GetDistance(origin, player);
                if (distance <= 1)
                {
                    bool canSeePlayer = VisibilityRules.HasLineOfSight(origin, player, point =>
                        (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                    if (distance != 1 || !canSeePlayer) return false;
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    EpisodeTwoManticoreAttacks.Run(data, actor, image, messages);
                    due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
                    return due > now;
                }
                bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
                    (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                int playerCell = 0x0cf2 + (player.Y * 64 + player.X) * 3;
                bool targetAvailable = distance < range || (data[playerCell + 1] & 4) != 0;
                if (distance <= 1 || !targetAvailable || !visible) return false;
                actor[24] = data[0x4e22];
                actor[25] = data[0x4e23];
                destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, player,
                    point => CanEnter(point, 0));
            }
            else if (actor[1] is >= 35 and <= 58)
            {
                var origin = new MapPosition(actor[23], actor[22]);
                int distance = MovementRules.GetDistance(origin, actorTarget);
                byte range = creatureCode[0x00bd + actor[1] * 0x12 + 4];
                bool visible = distance < range && VisibilityRules.HasLineOfSight(origin, actorTarget, point =>
                    (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                if (visible && distance < 2) return false;
                bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
                    origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
                    origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
                    origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
                ushort counter = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(30));
                if (visible && (viewport || (actor[10] & 0x80) != 0))
                {
                    if (counter >= 4) BinaryPrimitives.WriteUInt16LittleEndian(actor.AsSpan(30), (ushort)(counter - 1));
                    else if (counter != 0 && Next(4) == 0) return false;
                }
                if (visible)
                {
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, actorTarget,
                        point => CanEnter(point, 0));
                }
                else if (actor[21] == 0xff ||
                    (data[0x0cf2 + (actor[22] * 64 + actor[23]) * 3 + 1] & 0x20) != 0)
                {
                    destination = null;
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        short[] delta = GeneratedDirection(Next(8));
                        var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                        if (!CanEnter(point, 3)) continue;
                        destination = point;
                        break;
                    }
                }
                else
                {
                    destination = GeneratedWanderStep(actor, CanEnter);
                    if (destination is null) actor[21] = 0xff;
                }
            }
            else if (actor[21] == 0xff ||
                (data[0x0cf2 + (actor[22] * 64 + actor[23]) * 3 + 1] & 0x20) != 0)
            {
                destination = null;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    short[] delta = GeneratedDirection(Next(8));
                    var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                    if (!CanEnter(point, 3)) continue;
                    destination = point;
                    break;
                }
            }
            else
            {
                destination = GeneratedWanderStep(actor, CanEnter);
                if (destination is null) actor[21] = 0xff;
            }

            if (destination is { } move && !Relocate(move)) return false;
            if (destination is null) Delay();
            due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
        }
        return due > now;
    }

    static MapPosition? GeneratedWanderStep(byte[] actor, Func<MapPosition, ushort, bool> canEnter)
    {
        for (int turn = 0; turn <= 4; turn++)
        {
            int[] offsets = turn == 0 ? [0] : turn < 4 ? [turn, -turn] : [-4];
            foreach (int offset in offsets)
            {
                int direction = (actor[21] + offset + 8) % 8;
                short[] delta = GeneratedDirection((ushort)direction);
                var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                if (canEnter(point, 2)) return point;
            }
        }
        return null;
    }

    static short[] GeneratedDirection(ushort direction) => direction switch
    {
        0 => [0, -1], 1 => [1, -1], 2 => [1, 0], 3 => [1, 1],
        4 => [0, 1], 5 => [-1, 1], 6 => [-1, 0], 7 => [-1, -1],
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    public EpisodeTwoPickupResult Pickup()
    {
        lock (gate)
        {
            byte[] data = world.Player.Data;
            if (data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot get floor items.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before getting floor items.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            _ = ReadState();
            var items = new ItemStore(world, image);
            var result = EpisodeTwoFloorPickupActions.Run(world, items, image);
            var objectHandles = result.World.ObjectHandles.Values.ToHashSet();
            var playerItems = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            world = result.World with { Player = result.World.Player with { Items = playerItems } };
            return new(ReadState(), result.Messages);
        }
    }

    public EpisodeTwoItemUseResult Use(ushort handle)
    {
        lock (gate)
        {
            if (world.Player.Data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot use items.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before using items.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");

            ItemStore source = new(world, image);
            ushort bag = source.PlayerSlot(13);
            if (bag == 0 || !source.Contents(bag).Contains(handle))
                throw new ArgumentException("The requested item is not in the active Episode Two bag.", nameof(handle));
            bool detectMonsters = EpisodeTwoItemUseRules.IsDetectMonstersPotion(source.Record(handle));
            bool detectMonstersScroll = EpisodeTwoItemUseRules.IsDetectMonstersScroll(source.Record(handle));
            bool detectObjects = EpisodeTwoItemUseRules.IsDetectObjectsPotion(source.Record(handle));
            bool detectObjectsScroll = EpisodeTwoItemUseRules.IsDetectObjectsScroll(source.Record(handle));
            bool detectTrapsScroll = EpisodeTwoItemUseRules.IsDetectTrapsScroll(source.Record(handle));
            bool detectTrapsPotion = EpisodeTwoItemUseRules.IsDetectTrapsPotion(source.Record(handle));
            bool mapQuadrant = EpisodeTwoItemUseRules.IsMapQuadrantScroll(source.Record(handle));
            bool mapLevel = EpisodeTwoItemUseRules.IsMapLevelScroll(source.Record(handle));
            bool spellLearningBook = EpisodeTwoItemUseRules.IsSpellLearningBook(source.Record(handle));
            bool levitationPotion = EpisodeTwoItemUseRules.IsLevitationPotion(source.Record(handle));
            bool levitationScroll = EpisodeTwoItemUseRules.IsLevitationScroll(source.Record(handle));
            bool phaseDoor = EpisodeTwoItemUseRules.IsPhaseDoorScroll(source.Record(handle));
            bool teleportScroll = EpisodeTwoItemUseRules.IsTeleportScroll(source.Record(handle));
            bool distillationOfWater = EpisodeTwoItemUseRules.IsDistillationOfWater(source.Record(handle));
            int restoreAttribute = EpisodeTwoItemUseRules.TryReadRestoreAttributePotion(source.Record(handle), out int attribute) ? attribute : -1;
            bool restoreAttributePotion = restoreAttribute >= 0;
            bool attributeChangePotion = EpisodeTwoItemUseRules.TryReadAttributeChangePotion(source.Record(handle), out int changedAttribute, out bool increaseAttribute);
            bool healingItem = HealingItemRules.TryRead(source.Record(handle), out _, out _);
            bool restoreMana = ManaRestorationItemRules.TryRead(source.Record(handle), out _, out _);
            bool neutralizePoison = EpisodeTwoItemUseRules.IsNeutralizePoisonPotion(source.Record(handle)) ||
                EpisodeTwoItemUseRules.IsNeutralizePoisonScroll(source.Record(handle));
            if (!EpisodeTwoItemUseRules.IsSupported(source.Record(handle)))
                throw new NotSupportedException("C2 item use is not recovered for this item.");
            if (Word(world.Player.Data, 0x0096) != 2 || world.Width != 25 || world.Height != 25 ||
                Word(source.Record(source.PlayerHandle), 0x3F) != bag || world.Player.Data[0x4FCE] != 0)
                throw new NotSupportedException("C2 item use is recovered only for the level-two active bag route.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            var items = new ItemStore(stagedWorld, image);
            byte[] data = stagedWorld.Player.Data;
            string[] restoreAttributeMessages = [];
            string[] attributeChangeMessages = [];
            if (Word(data, 0x4E1A) != 100 || Word(data, 0x4E1C) != 100 ||
                Word(data, 0x4DEC) != 0 || Word(data, 0x425A) != 0 || Word(data, 0x4EE6) != 0 ||
                Word(data, 0x3D98 + 2 * 0x24) != 0)
                throw new NotSupportedException("C2 potion-use time is not recovered with the current effects or level-spawn state.");

            if (teleportScroll)
            {
                EpisodeTwoItemKnowledgeRules.Apply(2, data, items.Record(handle));
                ushort load = Word(data, 0x4D18);
                items.Remove(bag, handle); items.FreeInventory(handle);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4D18), load);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 6);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0x29);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x023C), 100);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 6);
                data[0x4FCE] = 1;
                pendingClairvoyanceTarget = true;
                HashSet<ushort> pendingObjects = stagedWorld.ObjectHandles.Values.ToHashSet();
                world = stagedWorld with { Player = stagedWorld.Player with { Items = items.Records.Where(pair => !pendingObjects.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
                return new(ReadState(), ["Command Pending: Magic Spell..."]);
            }

            if (phaseDoor)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoPhaseDoorRules.Apply(data, tileDefinitions, tileCategories, tileRevealMarkers, stagedWorld.MapObjects, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            if (mapQuadrant || mapLevel)
                MapMappingRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height,
                    new(data[0x4E23], data[0x4E22]), terrainDefinitions, mapLevel);
            bool announceLevitation = true;
            if (levitationPotion || levitationScroll)
                announceLevitation = EpisodeTwoItemUseRules.ApplyLevitation(data, items, levitationScroll);
            if (detectTrapsScroll || detectTrapsPotion)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoTrapDetectionRules.Apply(data, tileCategories, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            if (detectMonsters) EpisodeTwoItemUseRules.ApplyDetectMonstersPotion(data);
            else if (detectMonstersScroll) EpisodeTwoItemUseRules.ApplyDetectMonstersScroll(data);
            if (detectObjects || detectObjectsScroll)
            {
                var floorContents = new ushort[256];
                foreach (var pair in stagedWorld.MapObjects) floorContents[pair.Key] = Word(pair.Value, 2);
                ObjectDetectionRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height, floorContents);
            }
            if (healingItem)
            {
                ushort health = Word(data, 0x4E02), maximumHealth = Word(data, 0x4E04);
                if (maximumHealth == 0 || health > maximumHealth)
                    throw new NotSupportedException("C2 healing-item use requires valid current and maximum health.");
                ushort healed = HealingItemRules.Heal(items.Record(handle), health, maximumHealth);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4E02), healed);
            }
            if (restoreMana)
            {
                byte[] potion = items.Record(handle);
                short maximumMana = SignedWord(data, 0x4E08);
                if (maximumMana < 0)
                    throw new NotSupportedException("C2 mana potion use with negative maximum mana is not recovered.");
                short mana = SignedWord(data, 0x4E06);
                short restored = ManaRestorationItemRules.Restore(potion, mana, maximumMana, out _);
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E06), restored);
            }
            if (restoreAttributePotion) restoreAttributeMessages = EpisodeTwoItemUseRules.ApplyRestoreAttribute(data, restoreAttribute, items);
            if (attributeChangePotion)
                attributeChangeMessages = EpisodeTwoItemUseRules.ApplyAttributeChangePotion(data, changedAttribute, increaseAttribute, items);
            if (neutralizePoison) EpisodeTwoItemUseRules.ApplyNeutralizePoison(data, items);
            string spellMessage = "";
            if (spellLearningBook)
            {
                Span<short> slots = stackalloc short[10];
                for (int i = 0; i < slots.Length; i++) slots[i] = unchecked((short)Word(data, 0x73A + i * 2));
                var learned = SpellLearningRules.Learn(data.AsSpan(0x558, 432), slots,
                    Word(items.Record(handle), 16), Word(data, 0x4E0A));
                for (int i = 0; i < slots.Length; i++)
                    BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x73A + i * 2), slots[i]);
                spellMessage = learned.NewlyLearned
                    ? "You learn the spell of " + EpisodeTwoTableItemNameRecovery.ReadSpellName(image, learned.Index!.Value)
                    : learned.Message switch
                    {
                        0 => "",
                        0x209 => "You already know the spell",
                        _ => throw new NotSupportedException("C2 spell-learning message is not recovered.")
                    };
            }
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 100);
            byte[][] actors = ReadScheduledActors(data, items);
            if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, actors))
                throw new NotSupportedException("C2 potion-use time requires inactive, non-waking default-dispatch creatures.");

            if (detectMonsters || detectMonstersScroll || detectObjects || detectObjectsScroll || detectTrapsScroll || detectTrapsPotion || mapQuadrant || mapLevel || spellLearningBook || levitationPotion || levitationScroll || phaseDoor || distillationOfWater || healingItem || restoreMana || neutralizePoison || restoreAttributePotion || attributeChangePotion)
            {
                if (detectMonstersScroll || detectObjects || detectObjectsScroll || detectTrapsScroll || detectTrapsPotion || mapQuadrant || mapLevel || spellLearningBook || levitationPotion || levitationScroll || phaseDoor || distillationOfWater || healingItem || restoreMana || neutralizePoison || restoreAttributePotion || attributeChangePotion)
                    EpisodeTwoItemKnowledgeRules.Apply(2, data, items.Record(handle));
                items.Remove(bag, handle);
                items.FreeInventory(handle);
            }
            HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
            world = stagedWorld with
            {
                Player = stagedWorld.Player with
                {
                    Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                        .ToDictionary(pair => pair.Key, pair => pair.Value)
                }
            };
            string message = phaseDoor ? "" : spellLearningBook ? spellMessage : levitationPotion || levitationScroll ? announceLevitation ? "You float into the air!" : "" : detectMonsters || detectMonstersScroll ? "You sense monsters" : detectObjects || detectObjectsScroll ? "You sense objects" : detectTrapsScroll || detectTrapsPotion ? "You sense traps" : mapQuadrant || mapLevel ? "You feel knowledgable!" :
                healingItem ? "You feel healthier!" : restoreMana ? "You feel full of mystic power!" : restoreAttributePotion || attributeChangePotion ? "" : neutralizePoison ? EpisodeTwoItemUseRules.NeutralizePoisonMessage :
                EpisodeTwoItemUseRules.NoEffectMessage;
            string[] messages = restoreAttributePotion ? restoreAttributeMessages : attributeChangePotion ? attributeChangeMessages : message.Length == 0 ? [] : [message];
            return new(ReadState(), messages);
        }
    }

    public EpisodeTwoItemUseResult CompleteClairvoyanceTarget(int x, int y)
    {
        lock (gate)
        {
            if (!pendingClairvoyanceTarget || Word(world.Player.Data, 0x0098) != 6 || Word(world.Player.Data, 0x074E) != 6)
                throw new ArgumentException("No Scroll of Teleport target is pending.");
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            EpisodeTwoClairvoyanceRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height,
                new((short)x, (short)y), terrainDefinitions);
            if (!pendingClairvoyanceSpellTarget)
            {
                EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 100);
                var items = new ItemStore(stagedWorld, image);
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("C2 target completion requires inactive, non-waking default-dispatch creatures.");
            }
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingClairvoyanceTarget = false;
            pendingClairvoyanceSpellTarget = false;
            world = stagedWorld;
            return new(ReadState(), ["You feel clairvoyant!"]);
        }
    }

    public EpisodeTwoItemUseResult CancelClairvoyanceTarget()
    {
        lock (gate)
        {
            byte[] data = world.Player.Data;
            if (!pendingClairvoyanceTarget || Word(data, 0x0098) != 6 || Word(data, 0x074E) != 6)
                throw new ArgumentException("No Scroll of Teleport target is pending.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingClairvoyanceTarget = false;
            pendingClairvoyanceSpellTarget = false;
            return new(ReadState(), ["Command Aborted."]);
        }
    }

    public EpisodeTwoSpellCastResult CompleteLightTarget(int x, int y)
    {
        lock (gate)
        {
            byte[] current = world.Player.Data;
            if (!pendingLightTarget || Word(current, 0x0098) != 6 || Word(current, 0x0238) != 0x29 || Word(current, 0x074E) != 2)
                throw new ArgumentException("No Episode Two Light target is pending.");
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
            ushort castingTime = Word(current, 0x023C);
            if (castingTime != 50) throw new NotSupportedException("C2 Light target time is recovered only for 50-unit casts.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
            LightSpellRules.Apply(map.AsSpan(0, world.Height * 192), world.Width, world.Height, new(data[0x4E23], data[0x4E22]),
                new((short)x, (short)y), tileRevealMarkers, tileDefinitions);
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, castingTime);
            var items = new ItemStore(stagedWorld, image);
            if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                throw new NotSupportedException("C2 Light target time requires inactive, non-waking default-dispatch creatures.");
            map.CopyTo(data, 0x0CF2);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingLightTarget = false;
            world = stagedWorld;
            return new(ReadState(), []);
        }
    }

    public EpisodeTwoSpellCastResult CancelLightTarget()
    {
        lock (gate)
        {
            byte[] data = world.Player.Data;
            if (!pendingLightTarget || Word(data, 0x0098) != 6 || Word(data, 0x0238) != 0x29 || Word(data, 0x074E) != 2)
                throw new ArgumentException("No Episode Two Light target is pending.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingLightTarget = false;
            return new(ReadState(), ["Command Aborted."]);
        }
    }

    public EpisodeTwoSpellCastResult CompleteMagicArrowTarget(int x, int y)
    {
        lock (gate)
        {
            byte[] current = world.Player.Data;
            ushort spellIndex = Word(current, 0x074E);
            bool coldBolt = spellIndex == 7;
            bool fireBolt = spellIndex == 15;
            bool lightningBolt = spellIndex == 16;
            bool coldBall = spellIndex == 13;
            bool fireball = spellIndex == 28;
            bool ballLightning = spellIndex == 29;
            bool areaDamage = coldBall || fireball || ballLightning;
            string areaSpellName = coldBall ? "Cold Ball" : fireball ? "Fireball" : "Ball Lightning";
            bool sleepMonster = spellIndex == 23;
            bool slowMonster = spellIndex == 24;
            bool hasteMonster = spellIndex == 33;
            bool teleportAway = spellIndex == 34;
            bool cloneMonster = spellIndex == 35;
            bool transmogrifyMonster = spellIndex == 31;
            bool areaSpellSplash = areaDamage && current[0x4E23] == 2 && current[0x4E22] == 13;
            if (!pendingMagicArrowTarget || Word(current, 0x0098) != 6 || Word(current, 0x0238) != 0x29 || spellIndex is not (3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35))
                throw new ArgumentException("No Episode Two projectile spell target is pending.");
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
            if (Word(current, 0x023C) != 50) throw new NotSupportedException("C2 projectile target time is recovered only for 50-unit casts.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            MapPosition origin = new(data[0x4E23], data[0x4E22]);
            MapPosition target = new((short)x, (short)y);
            byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
            MapPosition point = SpellTargetRules.Clip(origin, target, position =>
            {
                int cell = (position.Y * 64 + position.X) * 3;
                byte objectIndex = map[cell + 2];
                if ((tileDefinitions[map[cell]] & 0x40) != 0) return true;
                if (objectIndex == 0) return false;
                if (!stagedWorld.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject))
                    throw new NotSupportedException("C2 Magic Arrow ray crosses an unresolved map object.");
                return ItemStore.Word(mapObject, 0) != 0;
            });
            int targetCell = (point.Y * 64 + point.X) * 3;
            byte targetObject = map[targetCell + 2];
            if ((slowMonster || hasteMonster) && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException($"C2 {(hasteMonster ? "Haste Monster" : "Slow Monster")} target completion is recovered only for the captured level-two Huge Ogre.");
            if (teleportAway && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Teleport Away target completion is recovered only for the captured level-two Huge Ogre.");
            if (cloneMonster && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Clone Monster target completion is recovered only for the captured level-two Huge Ogre.");
            if (transmogrifyMonster && (x != 1 || y != 13 || origin != new MapPosition(5, 13) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Transmogrify Monster target completion is recovered only for the captured level-two Huge Ogre.");
            if (sleepMonster && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Sleep Monster target completion is recovered only for the captured level-two Huge Ogre.");
            if (areaDamage && (x != 1 || y != 13 || (origin != new MapPosition(3, 14) && origin != new MapPosition(2, 13)) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException($"C2 {areaSpellName} target completion is recovered only for the captured level-two Huge Ogre blast.");
            if ((coldBolt || fireBolt || lightningBolt) && (targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException(coldBolt ? "C2 Cold Bolt target completion is recovered only for the captured adjacent Huge Ogre."
                    : fireBolt ? "C2 Fire Bolt target completion is recovered only for the captured adjacent Huge Ogre."
                    : "C2 Lightning Bolt target completion is recovered only for the captured adjacent Huge Ogre.");
            string? creatureMessage = null;
            byte[]? creature = null;
            if (targetObject != 0)
            {
                if (!stagedWorld.MapObjects.TryGetValue(targetObject, out byte[]? mapObject))
                    throw new NotSupportedException("C2 Magic Arrow target object is unresolved.");
                ushort handle = ItemStore.Word(mapObject, 0);
                if (handle != 0)
                {
                    var targetItems = new ItemStore(stagedWorld, image);
                    creature = targetItems.Record(handle);
                    ushort distance = (ushort)MovementRules.GetDistance(point, origin);
                    uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                    if (sleepMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Sleep Monster effect is recovered only for the captured unslept Huge Ogre and empty effect queue.");
                        ItemStore.Put(creature, 10, 0x020e);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE6), 10);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE8), 0x8c);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEA), handle);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4EEC), 0);
                        creatureMessage = "You see the Huge Ogre fall asleep!";
                    }
                    else if (slowMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            creature[6] != 0x23 || creature[7] != 0x32 ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Slow Monster effect is recovered only for the captured unslowed Huge Ogre and empty effect queue.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        creature[7] = 0x64;
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE6), 10);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE8), 0x8d);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEA), handle);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEC), 0xffce);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEE), 0);
                        creatureMessage = "You see the Huge Ogre slow down!";
                    }
                    else if (hasteMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            creature[6] != 0x23 || creature[7] != 0x32 ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Haste Monster effect is recovered only for the captured unslowed Huge Ogre and empty effect queue.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        creature[6] = 0x55;
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE6), 10);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE8), 0x8e);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEA), handle);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEC), 0xffce);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEE), 0);
                        creatureMessage = "You see the Huge Ogre speed up!";
                    }
                    else if (teleportAway)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            creature[6] != 0x23 || creature[7] != 0x32 ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Teleport Away is recovered only for the captured unslowed Huge Ogre and empty effect queues.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        uint relocationRandom = random;
                        (int destinationX, int destinationY) = EpisodeTwoTeleportRules.FindDestination(data, tileDefinitions,
                            tileCategories, stagedWorld.MapObjects, creature[23], creature[22], ref relocationRandom);
                        int destinationCell = (destinationY * 64 + destinationX) * 3;
                        EpisodeTwoLevelTwoRecovery.RelocateCapturedCreature(image, stagedWorld, creature, creature[23], creature[22],
                            checked((byte)destinationX), checked((byte)destinationY), map[targetCell], map[targetCell + 1],
                            map[destinationCell], map[destinationCell + 1], 0x65a, 0x6a1);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), relocationRandom);
                    }
                    else if (cloneMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Clone Monster is recovered only for the captured dormant Huge Ogre and empty effect queues.");
                        creature[10] = (byte)((creature[10] | 0x85) & 0xf7);
                        creature[26] = unchecked((byte)(creature[26] - 10));
                        creature[24] = data[0x4E22]; creature[25] = data[0x4E23];
                        stagedWorld = CreateCapturedOgreClone(image, stagedWorld, targetItems, creature, ref random);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
                    }
                    else if (transmogrifyMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 4 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            data[0x4E23] != 5 || data[0x4E22] != 13 || data[0x4FCE] != 1 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Transmogrify Monster is recovered only for the captured level-two Huge Ogre at four cells.");
                        if (!stagedWorld.MapObjects.TryGetValue(targetObject, out byte[]? oldMapObject) ||
                            ItemStore.Word(oldMapObject, 0) != ItemStore.Word(creature, 28))
                            throw new NotSupportedException("C2 Transmogrify Monster map object differs from the captured Huge Ogre.");
                        stagedWorld = CreateTransmogrifiedActor(image, stagedWorld, targetItems, creature, targetObject, ref random);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
                    }
                    else if (creature.Length != 38 || creature[1] != 19 || distance != (areaDamage ? (areaSpellSplash ? 1 : 2) : 1) ||
                        !MagicArrowRules.Hits(distance, ref random) || random != BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA)) ||
                        Word(creature, 2) != 31 || Word(creature, 4) != 31 || creature[10] != 0x0e ||
                        BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0)
                        throw new NotSupportedException("C2 projectile creature effects are recovered only for the captured adjacent Huge Ogre.");
                    if (!sleepMonster && !slowMonster && !hasteMonster && !teleportAway && !cloneMonster && !transmogrifyMonster)
                    {
                        byte[] creatureData = image.Data(image.Segments[15]);
                        int speciesOffset = creature[1] * 0x12;
                        ushort traits = ItemStore.Word(creatureData, 0xc7 + speciesOffset);
                        ushort secondaryTraits = ItemStore.Word(creatureData, 0xc9 + speciesOffset);
                        byte attackType = coldBolt || coldBall ? (byte)2 : fireBolt || fireball ? (byte)1 : lightningBolt || ballLightning ? (byte)4 : (byte)19;
                        byte baseDamage = coldBolt ? (byte)8 : coldBall ? (byte)16 : fireball ? (byte)20 : ballLightning ? (byte)18 : fireBolt ? (byte)12 : lightningBolt ? (byte)10 : (byte)6;
                        if (CreatureDamageRules.IsImmune(attackType, traits, secondaryTraits))
                            throw new NotSupportedException("C2 projectile immunity text is not recovered for this creature.");
                        CreatureDamage damage = CreatureDamageRules.Modify(attackType, baseDamage, traits,
                            ItemStore.Word(creatureData, 0xcb + speciesOffset));
                        if (damage.Amount != baseDamage) throw new NotSupportedException("C2 Huge Ogre projectile damage differs from the native trace.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        ItemStore.Put(creature, 2, unchecked((ushort)(Word(creature, 2) - damage.Amount)));
                        creatureMessage = areaDamage ? $"The {areaSpellName} hit the Huge Ogre!" : coldBolt ? EpisodeTwoPlayerAttackTextRecovery.ReadColdBoltHit(image, creature[1]) :
                            fireBolt ? EpisodeTwoPlayerAttackTextRecovery.ReadFireBoltHit(image, creature[1]) :
                            lightningBolt ? EpisodeTwoPlayerAttackTextRecovery.ReadLightningBoltHit(image, creature[1]) :
                            EpisodeTwoPlayerAttackTextRecovery.ReadMagicArrowHit(image, creature[1]);
                    }
                }
            }
            var messages = new List<string>();
            if (!teleportAway && !cloneMonster && !transmogrifyMonster)
            {
                if (creatureMessage is null)
                    messages.Add(map[targetCell] switch
                    {
                        0 => "The Magic Arrow hit the wall!",
                        16 => "The Magic Arrow hits the door!",
                        _ => "The Magic Arrow expodes in midair!"
                    });
                else messages.Add(creatureMessage);
            }
            if (areaSpellSplash)
            {
                if (SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E04) != 100)
                    throw new NotSupportedException($"C2 {areaSpellName} player splash damage is recovered only for the captured 100-health state.");
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), coldBall ? (short)92 : fireball ? (short)90 : (short)91);
                messages.Add($"You were hit by a {areaSpellName}!");
            }

            uint previousClock = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A));
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 50);
            var items = new ItemStore(stagedWorld, image);
            byte[][] scheduledActors = ReadScheduledActors(data, items);
            if (creature is null)
            {
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, scheduledActors))
                    throw new NotSupportedException("C2 Magic Arrow target time requires inactive, non-waking default-dispatch creatures.");
            }
            else if (sleepMonster)
            {
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, scheduledActors))
                    throw new NotSupportedException("C2 Sleep Monster time requires its captured sleeping Huge Ogre and dormant actors.");
            }
            else if (slowMonster) EpisodeTwoLevelTwoRecovery.RunSlowMonsterOgreTurn(image, stagedWorld, scheduledActors);
            else if (hasteMonster) messages.Add(EpisodeTwoLevelTwoRecovery.RunHasteMonsterOgreTurn(image, stagedWorld, scheduledActors));
            else if (teleportAway) EpisodeTwoLevelTwoRecovery.RunTeleportAwayOgreTurn(image, stagedWorld, scheduledActors);
            else if (cloneMonster) EpisodeTwoLevelTwoRecovery.RunCloneMonsterOgreTurn(image, stagedWorld, scheduledActors);
            else if (transmogrifyMonster) EpisodeTwoLevelTwoRecovery.RunTransmogrifyNewActorTurn(image, stagedWorld, scheduledActors);
            else if (areaSpellSplash) messages.Add(EpisodeTwoLevelTwoRecovery.RunMagicArrowOgreRetaliation(image, stagedWorld, scheduledActors, previousClock, fireball ? (ushort)11 : ballLightning ? (ushort)13 : (ushort)15, coldBall ? (short)92 : fireball ? (short)90 : (short)91));
            else if (areaDamage && !areaSpellSplash) EpisodeTwoLevelTwoRecovery.RunColdBallOgrePursuit(image, stagedWorld, scheduledActors, previousClock, fireball ? (ushort)11 : ballLightning ? (ushort)13 : (ushort)15, fireball ? (short)93 : (short)94);
            else messages.Add(EpisodeTwoLevelTwoRecovery.RunMagicArrowOgreRetaliation(image, stagedWorld, scheduledActors,
                previousClock, fireBolt ? (ushort)19 : lightningBolt ? (ushort)21 : coldBolt ? (ushort)23 : (ushort)25));
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingMagicArrowTarget = false;
            HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
            world = stagedWorld with
            {
                Player = stagedWorld.Player with
                {
                    Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                        .ToDictionary(pair => pair.Key, pair => pair.Value)
                }
            };
            return new(ReadState(), messages.ToArray());
        }
    }

    public EpisodeTwoSpellCastResult CancelMagicArrowTarget()
    {
        lock (gate)
        {
            byte[] data = world.Player.Data;
            if (!pendingMagicArrowTarget || Word(data, 0x0098) != 6 || Word(data, 0x0238) != 0x29 || Word(data, 0x074E) is not (3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35))
                throw new ArgumentException("No Episode Two projectile spell target is pending.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingMagicArrowTarget = false;
            return new(ReadState(), ["Command Aborted."]);
        }
    }

    public EpisodeTwoSpellCastResult CastSpell(int index, ushort? targetHandle = null, bool? continueOverdraw = null)
    {
        lock (gate)
        {
            if (storyPage != 0) throw new NotSupportedException("Close the story window before casting.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            if (world.Player.Data[0x4FCE] == 4) throw new NotSupportedException("C2 spell casting after death is not recovered.");
            if ((uint)index >= 36) throw new ArgumentOutOfRangeException(nameof(index));
            if (index is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or >= 18 and <= 24 or 25 or 26 or 27 or 28 or 29 or 30 or 31 or 32 or 33 or 34 or 35)) throw new NotSupportedException("This C2 spell cast effect is not recovered.");
            if (index is 10 or 17 && targetHandle is null || index is not (10 or 17) && targetHandle is not null)
                throw new ArgumentException(index == 10 ? "Choose an unidentified carried item." : index == 17 ? "Choose a cursed carried item." : "This spell does not take an item target.");
            if (index is >= 18 and <= 22 &&
                (Word(world.Player.Data, 0x4F1E) != 0 || Word(world.Player.Data, 0x4DEC) != 0 ||
                 Word(world.Player.Data, 0x4A1E + (index - 18) * 2) != 0))
                throw new NotSupportedException("C2 resistance spell stacking and overlapping timers are not recovered.");
            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            int spell = 0x558 + index * 12;
            if (data[spell + 4] == 0xFF || data[spell + 4] == 0xFE && index is not (21 or 22)) throw new ArgumentException("This spell is not learned.");
            int manaCost = unchecked((sbyte)data[spell + 4]);
            int castingTime = Word(data, spell + 6);
            if (manaCost == 0 || (index is 6 or >= 18 and <= 20 && manaCost != 4) || (index is 21 or 22 && manaCost != -2) || castingTime != (index is 1 or 6 or 8 or 9 ? 300 : index is 10 or 17 ? 600 : 50))
                throw new NotSupportedException("This C2 spell cost or duration is not recovered.");
            if (index == 0 && manaCost != 1)
                throw new NotSupportedException("This C2 Heal Minor Wounds mana cost is not recovered.");
            if (index == 12 && manaCost != 4)
                throw new NotSupportedException("This C2 Neutralize Poison mana cost is not recovered.");
            if (index == 27 && manaCost != 7)
                throw new NotSupportedException("This C2 Heal Major Wounds mana cost is not recovered.");
            if (index == 30 && manaCost != 9)
                throw new NotSupportedException("This C2 Healing mana cost is not recovered.");
            if (index == 9 && manaCost != 3)
                throw new NotSupportedException("This C2 Detect Traps mana cost is not recovered.");
            if (index == 1 && manaCost != 1)
                throw new NotSupportedException("This C2 Detect Objects mana cost is not recovered.");
            if (index is 2 or 3 && manaCost != 1)
                throw new NotSupportedException("This C2 Light and Magic Arrow mana cost is not recovered.");
            if (index == 7 && manaCost != 3)
                throw new NotSupportedException("This C2 Cold Bolt mana cost is not recovered.");
            if (index == 13 && manaCost != 6)
                throw new NotSupportedException("This C2 Cold Ball mana cost is not recovered.");
            if (index == 23 && manaCost != 6)
                throw new NotSupportedException("This C2 Sleep Monster mana cost is not recovered.");
            if (index == 24 && manaCost != 6)
                throw new NotSupportedException("This C2 Slow Monster mana cost is not recovered.");
            if (index == 28 && manaCost != 7)
                throw new NotSupportedException("This C2 Fireball mana cost is not recovered.");
            if (index == 29 && manaCost != 6)
                throw new NotSupportedException("This C2 Ball Lightning mana cost is not recovered.");
            if (index == 33 && manaCost != 9)
                throw new NotSupportedException("This C2 Haste Monster mana cost is not recovered.");
            if (index == 34 && manaCost != 9)
                throw new NotSupportedException("This C2 Teleport Away mana cost is not recovered.");
            if (index == 35 && manaCost != 9)
                throw new NotSupportedException("This C2 Clone Monster mana cost is not recovered.");
            if (index == 15 && manaCost != 4)
                throw new NotSupportedException("This C2 Fire Bolt mana cost is not recovered.");
            if (index == 16 && manaCost != 4)
                throw new NotSupportedException("This C2 Lightning Bolt mana cost is not recovered.");
            if (index == 3 && castingTime != 50)
                throw new NotSupportedException("This C2 Magic Arrow cast time is not recovered.");
            if (index == 6 && manaCost != 4)
                throw new NotSupportedException("This C2 Clairvoyance mana cost is not recovered.");
            if (index == 5 && manaCost != 1)
                throw new NotSupportedException("This C2 Shield mana cost is not recovered.");
            if (index == 8 && manaCost != 3)
                throw new NotSupportedException("This C2 Detect Monsters mana cost is not recovered.");
            if (index == 10 && manaCost != 3)
                throw new NotSupportedException("This C2 Identify mana cost is not recovered.");
            if (index == 17 && manaCost != 4)
                throw new NotSupportedException("This C2 Remove Curse mana cost is not recovered.");
            if (index == 25 && manaCost != 4)
                throw new NotSupportedException("This C2 Teleport mana cost is not recovered.");
            if (index == 26 && manaCost != 4)
                throw new NotSupportedException("This C2 Rune of Return mana cost is not recovered.");
            if (index == 32 && manaCost != 9)
                throw new NotSupportedException("This C2 Create Traps mana cost is not recovered.");
            if (index == 31 && manaCost != 9)
                throw new NotSupportedException("This C2 Transmogrify Monster mana cost is not recovered.");
            short mana = SignedWord(data, 0x4E06);
            if (mana < manaCost && continueOverdraw is null)
                throw new NotSupportedException("C2 spell overdraw requires confirmation.");
            if (mana < manaCost && continueOverdraw == false)
                return new(ReadState(), []);
            if (index is 0 or 14 or 27 or 30)
            {
                short health = SignedWord(data, 0x4E02), maximumHealth = SignedWord(data, 0x4E04);
                if (health < 0 || maximumHealth <= 0 || health > maximumHealth || Word(data, 0x4E2E) != 0)
                    throw new NotSupportedException("This C2 healing spell player state is not recovered.");
            }
            else if (index == 11 && Word(data, 0x4E0A) > 0xFFF0)
                throw new NotSupportedException("C2 Levitation duration is outside the recovered range.");

            ItemStore items = new(stagedWorld, image);
            if (index == 26)
            {
                if (Word(data, 0x0096) > 2)
                    throw new NotSupportedException("C2 Rune of Return casting is recovered only on levels zero through two.");
                if (Word(data, 0x4F1E) != 0 || Word(data, 0x4DEC) != 0)
                    throw new NotSupportedException("C2 Rune of Return with an existing timed effect is not recovered.");
            }
            bool startLevelWithoutRoster = index == 26 && Word(data, 0x0096) is 0 or 1 && Word(data, 0x4FD2) == 0;
            bool runeBlockedByHelm = index == 26 && Carries(items, 9, 8);
            byte[]? identifiedItem = index == 10 ? FindIdentifyTarget(items, data, targetHandle!.Value) : null;
            byte[]? curseItem = index == 17 ? FindRemoveCurseTarget(items, targetHandle!.Value) : null;
            short manaAfter = unchecked((short)(mana - manaCost));
            if (index == 31 && manaAfter < 0)
                throw new NotSupportedException("C2 Transmogrify Monster low-mana overdraw is not recovered.");
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E06), manaAfter);
            List<string> overdrawMessages = [];
            if (manaAfter < 0)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                RandomStep roll = EpisodeTwoRandomRules.Next(random, 100);
                random = roll.State;
                if (roll.Value < unchecked((short)(manaAfter * -20)))
                {
                    roll = EpisodeTwoRandomRules.Next(random, 6);
                    random = roll.State;
                    overdrawMessages.AddRange(EpisodeTwoItemUseRules.ApplySpellConstitutionLoss(data, (ushort)(roll.Value + 5), items));
                }
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            if (index is 2 or 3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35)
            {
                if (data[0x4FCE] == 4)
                    throw new NotSupportedException("C2 targeted spell casting after fatal Constitution loss is not recovered.");
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 6);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0x29);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x023C), checked((uint)castingTime));
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), (ushort)index);
                data[0x4FCE] = 1;
                pendingLightTarget = index == 2;
                pendingMagicArrowTarget = index is 3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35;
                HashSet<ushort> pendingObjects = stagedWorld.ObjectHandles.Values.ToHashSet();
                world = stagedWorld with { Player = stagedWorld.Player with { Items = items.Records.Where(pair => !pendingObjects.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
                return new(ReadState(), overdrawMessages.Concat(["Command Pending: Magic Spell..."]).ToArray());
            }
            if (data[0x4FCE] == 4)
            {
                if (index != 0 || castingTime != 50)
                    throw new NotSupportedException("C2 fatal overdraw time is recovered only for Heal Minor Wounds at 50 units.");
                data[0x4E2E] = 0;
                uint clock = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A));
                if (uint.MaxValue - clock < castingTime)
                    throw new NotSupportedException("C2 spell clock rollover after death is not recovered.");
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3D0A), clock + (uint)castingTime);
                if (!startLevelWithoutRoster &&
                    !EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("C2 fatal spell overdraw requires inactive, non-waking default-dispatch creatures.");
            }
            else
            {
                EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, checked((ushort)castingTime));
                if (!startLevelWithoutRoster &&
                    !EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("C2 spell time requires inactive, non-waking default-dispatch creatures.");
            }
            if (index == 6)
            {
                if (data[0x4FCE] == 4)
                    throw new NotSupportedException("C2 Clairvoyance targeting after fatal Constitution loss is not recovered.");
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 6);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0x29);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 6);
                data[0x4FCE] = 1;
                pendingClairvoyanceTarget = true;
                pendingClairvoyanceSpellTarget = true;
                HashSet<ushort> pendingObjects = stagedWorld.ObjectHandles.Values.ToHashSet();
                world = stagedWorld with { Player = stagedWorld.Player with { Items = items.Records.Where(pair => !pendingObjects.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
                return new(ReadState(), overdrawMessages.Concat(["Command Pending: Magic Spell..."]).ToArray());
            }
            bool detectMonstersNotice = false, shieldApplied = false;
            string? resistanceMessage = null;
            if (index == 0)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)), 8, 20)));
            else if (index == 14)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)), 16, 40)));
            else if (index == 27)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealMajorWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)))));
            else if (index == 30)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)), 100, 100)));
            else if (index == 4)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoPhaseDoorRules.Apply(data, tileDefinitions, tileCategories, tileRevealMarkers, stagedWorld.MapObjects, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            else if (index == 25)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoTeleportRules.Apply(data, tileDefinitions, tileCategories, tileRevealMarkers, stagedWorld.MapObjects, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            else if (index == 26)
            {
                if (!runeBlockedByHelm)
                {
                    uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                    RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
                    random = roll.State;
                    PlayerExpiryQueue.InsertEpisodeTwoRuneOfReturn(data, items, (ushort)(roll.Value + 1));
                    BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
                    BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0410), 1);
                }
            }
            else if (index == 9)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoTrapDetectionRules.Apply(data, tileCategories, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            else if (index == 1)
            {
                var floorContents = new ushort[256];
                foreach (var pair in stagedWorld.MapObjects) floorContents[pair.Key] = Word(pair.Value, 2);
                ObjectDetectionRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height, floorContents);
            }
            else if (index == 8)
                detectMonstersNotice = EpisodeTwoItemUseRules.ApplyDetectMonstersSpell(data, items, Word(data, 0x4E0A));
            else if (index == 5)
                shieldApplied = EpisodeTwoItemUseRules.ApplyShieldSpell(data, items, Word(data, 0x4E0A));
            else if (index is >= 18 and <= 22)
                resistanceMessage = EpisodeTwoItemUseRules.ApplyResistanceSpell(data, items, index);
            else if (index == 12)
                EpisodeTwoItemUseRules.ApplyNeutralizePoison(data, items);
            else if (index == 10)
            {
                EpisodeTwoItemKnowledgeRules.Apply(3, data, identifiedItem!);
                resistanceMessage = EpisodeTwoTableItemNameRecovery.ReadName(image, identifiedItem!, data);
            }
            else if (index == 17)
                curseItem![9] |= 7;
            else if (index == 32)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                CreateTrapPlan plan = EpisodeTwoCreateTrapsRules.Plan(data, world.Width, world.Height,
                    stagedWorld.MapObjects, random);
                int lastHandle = items.NextHandle + (plan.Placements.Length - 1) * 2;
                if (lastHandle > ushort.MaxValue)
                    throw new NotSupportedException("C2 Create Traps logical item handles are exhausted.");
                foreach (CreateTrapPlacement placement in plan.Placements)
                {
                    byte[] record = new byte[8];
                    record[4] = placement.TrapType;
                    ushort handle = items.Allocate(record);
                    ((Dictionary<byte, byte[]>)stagedWorld.MapObjects).Add(placement.ObjectIndex, record);
                    ((Dictionary<byte, ushort>)stagedWorld.ObjectHandles).Add(placement.ObjectIndex, handle);
                    ItemStore.Put(data, 0x4A66 + placement.ObjectIndex * 2, handle);
                    int cell = 0x0CF2 + (placement.Y * 64 + placement.X) * 3;
                    data[cell] = data[cell] == 1 ? (byte)0x22 : (byte)0x3D;
                    data[cell + 1] |= 0x11;
                    data[cell + 2] = placement.ObjectIndex;
                }
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), plan.Random);
            }
            else
                EpisodeTwoItemUseRules.ApplyLevitationSpell(data, Word(data, 0x4E0A));

            HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
            world = stagedWorld with
            {
                Player = stagedWorld.Player with
                {
                    Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                        .ToDictionary(pair => pair.Key, pair => pair.Value)
                }
            };
            return new(ReadState(), overdrawMessages.Concat(index switch
            {
                0 or 14 or 27 or 30 => ["You feel healthier!"],
                4 or 25 => [],
                5 => [shieldApplied ? "You feel protected!" : EpisodeTwoItemUseRules.NoEffectMessage],
                >= 18 and <= 22 => [resistanceMessage ?? throw new InvalidDataException("Missing C2 resistance spell message.")],
                1 => ["You sense objects"],
                8 => detectMonstersNotice ? ["You sense monsters"] : [],
                9 => ["You sense traps"],
                10 => [resistanceMessage ?? throw new InvalidDataException("Missing C2 Identify item name.")],
                17 => [],
                12 => [EpisodeTwoItemUseRules.NeutralizePoisonMessage],
                26 => [runeBlockedByHelm ? EpisodeTwoItemUseRules.RuneOfReturnHelmMessage : EpisodeTwoItemUseRules.RuneOfReturnCastMessage],
                32 => ["You feel endangered!!"],
                _ => ["You float into the air!"]
            }).ToArray());
        }
    }

    public EpisodeTwoSessionSnapshot AdvanceStory()
    {
        lock (gate)
        {
            if (storyPage == 1)
            {
                storyPage = 0;
                storyText = null;
            }
            else if (storyPage == 2)
            {
                storyText = ReadStoryPage(image, 3);
                storyPage = 3;
            }
            else if (storyPage == 3)
            {
                storyPage = 0;
                storyText = null;
            }
            else throw new ArgumentException("No Episode Two story page is open.");
            return ReadState();
        }
    }

    public RecoveredSceneGraphics Scene()
    {
        lock (gate) return EpisodeTwoSceneGraphicsRecovery.Read(image, world);
    }

    EpisodeTwoSessionSnapshot ReadState()
    {
        byte[] data = world.Player.Data;
        byte[] Record(ushort handle)
        {
            if (world.Player.Items.TryGetValue(handle, out byte[]? record)) return record;
            foreach (var pair in world.ObjectHandles)
                if (pair.Value == handle && world.MapObjects.TryGetValue(pair.Key, out record)) return record;
            throw new InvalidDataException("Unresolved Episode Two item handle in snapshot.");
        }
        ushort[] Contents(ushort handle)
        {
            byte[] container = Record(handle);
            if (container.Length < 40) throw new InvalidDataException("Invalid Episode Two item container in snapshot.");
            ushort count = ItemStore.Word(container, 36), capacity = ItemStore.Word(container, 38);
            if (count > capacity || container.Length < 40 + capacity * 5)
                throw new InvalidDataException("Invalid Episode Two item container in snapshot.");
            return Enumerable.Range(0, count).Select(index => ItemStore.Word(container, 43 + index * 5)).ToArray();
        }
        string ItemName(ushort handle)
        {
            byte[] item = Record(handle);
            if (item[0] == 1 && item[1] < 43 && (item[9] & 1) == 0 && !EpisodeTwoItemKnowledgeRules.IsKnown(data, 1, item[1]))
                return "A Potion";
            if (EpisodeTwoItemUseRules.IsSpellLearningBook(item) && (item[9] & 1) == 0 && data[0x55C + Word(item, 16) * 12] == 0xFF)
                return "A Book of Spells";
            return item[0] switch
            {
                7 when item[1] == 5 && item[9] == 0 => "Suit of Chain Mail",
                >= 6 and <= 11 => EquipmentNameRecovery.ReadBaseName(image, item),
                3 or 4 when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                1 or 2 or 5 or 13 or 14 or 15 when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                12 or 16 when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                5 or 1 or 2 or 3 or 4 or (>= 12 and <= 16) => throw new NotSupportedException($"C2 item naming for kind {item[0]} is unrecovered."),
                17 or 19 or 20 => FixedItemNameRecovery.ReadBaseName(image, item),
                18 => EpisodeTwoQuantityNameRecovery.ReadBaseName(image, item),
                _ => throw new NotSupportedException($"Item naming is not recovered for kind {item[0]}.")
            };
        }
        ushort bag = ItemStore.Word(Record(world.Player.PlayerHandle), 43 + 13 * 5);
        ItemView[] inventory = bag == 0 ? [] : Contents(bag).Select(handle =>
            new ItemView(handle, ItemName(handle), 0, CanUse: EpisodeTwoItemUseRules.IsSupported(Record(handle)))).ToArray();
        int cell = 0x0CF2 + (data[0x4E22] * 64 + data[0x4E23]) * 3;
        byte objectIndex = data[cell + 2];
        ushort floor = objectIndex == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[objectIndex], 2);
        ItemView[] ground = floor == 0 ? [] : Contents(floor).Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        ItemStore snapshotItems = new(world, image);
        ushort[] identifyHandles = IdentifyHandles(snapshotItems, data);
        ItemView[] identifyTargets = identifyHandles.Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        ItemView[] curseTargets = RemoveCurseHandles(snapshotItems)
            .Where(handle => IsRemoveCurseTarget(Record(handle)))
            .Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        EpisodeTwoSpellView[] spells = Enumerable.Range(0, 36)
            .Where(index => data[0x55C + index * 12] != 0xFF && (data[0x55C + index * 12] != 0xFE || index is 21 or 22))
            .Select(index => new EpisodeTwoSpellView(index, EpisodeTwoTableItemNameRecovery.ReadSpellName(image, index),
                unchecked((sbyte)data[0x55C + index * 12]), index == 0 && data[0x55C] == 1 && Word(data, 0x55E) == 50 ||
                    index == 5 && data[0x55C + index * 12] == 1 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 11 && unchecked((sbyte)data[0x55C + index * 12]) > 0 && Word(data, 0x55E + index * 12) == 50 &&
                    Word(data, 0x4A34) == 0 && data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0 ||
                    index == 12 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 9 && data[0x55C + index * 12] == 3 && Word(data, 0x55E + index * 12) == 300 ||
                    index == 1 && data[0x55C + index * 12] == 1 && Word(data, 0x55E + index * 12) == 300 ||
                    (index is 3 or 7 or 15 or 16) && data[0x55C + index * 12] == (index == 3 ? 1 : index == 7 ? 3 : 4) && Word(data, 0x55E + index * 12) == 50 ||
                    index == 13 && data[0x55C + index * 12] == 6 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 28 && data[0x55C + index * 12] == 7 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 29 && data[0x55C + index * 12] == 6 && Word(data, 0x55E + index * 12) == 50 ||
                    (index is 31 or 33 or 34 or 35) && data[0x55C + index * 12] == 9 && Word(data, 0x55E + index * 12) == 50 ||
                    index is 23 or 24 && data[0x55C + index * 12] == 6 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 8 && data[0x55C + index * 12] == 3 && Word(data, 0x55E + index * 12) == 300 ||
                    index is >= 18 and <= 22 && unchecked((sbyte)data[0x55C + index * 12]) == (index >= 21 ? -2 : 4) && Word(data, 0x55E + index * 12) == 50 &&
                    Word(data, 0x4F1E) == 0 && Word(data, 0x4DEC) == 0 && Word(data, 0x4A1E + (index - 18) * 2) == 0 ||
                    index is 4 or 14 && unchecked((sbyte)data[0x55C + index * 12]) > 0 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 25 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 26 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 50 &&
                    Word(data, 0x0096) <= 2 && Word(data, 0x4F1E) == 0 && Word(data, 0x4DEC) == 0 ||
                    index == 27 && data[0x55C + index * 12] == 7 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 30 && data[0x55C + index * 12] == 9 && Word(data, 0x55E + index * 12) == 50 &&
                    SignedWord(data, 0x4E02) >= 0 &&
                    SignedWord(data, 0x4E04) > 0 && SignedWord(data, 0x4E02) <= SignedWord(data, 0x4E04) && Word(data, 0x4E2E) == 0 ||
                    index == 32 && data[0x55C + index * 12] == 9 && Word(data, 0x55E + index * 12) == 50 &&
                    Word(data, 0x3D96 + Word(data, 0x0096) * 0x24) == 2 ||
                    index == 17 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 600 &&
                    curseTargets.Length != 0 ||
                    index == 10 && data[0x55C + index * 12] == 3 && Word(data, 0x55E + index * 12) == 600 &&
                    identifyHandles.Length != 0)).ToArray();
        short health = SignedWord(data, 0x4E02), maximumHealth = SignedWord(data, 0x4E04);
        spells = spells.Select(spell => spell with
        {
            CanCast = spell.CanCast && (spell.Index is not (0 or 14 or 27 or 30) ||
                    health >= 0 && maximumHealth > 0 && health <= maximumHealth && Word(data, 0x4E2E) == 0)
        }).ToArray();
        string? deathReason = data[0x4FCE] == 4
            ? Encoding.Latin1.GetString(data.AsSpan(0x4E94, 80)).Split('\0')[0]
            : null;
        return new(Word(data, 0x0096), data[0x4E23], data[0x4E22], SignedWord(data, 0x4E02),
            SignedWord(data, 0x4E04), SignedWord(data, 0x4E06), SignedWord(data, 0x4E08),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), data.AsSpan(0x4DEE, 8).ToArray(),
            world.Width, world.Height, world.Player.PlayerHandle, data.AsSpan(0x0CF2, 0x3000).ToArray(),
            world.MapObjects.OrderBy(item => item.Key).Select(item => new EpisodeTwoObjectSnapshot(item.Key, item.Value.ToArray())).ToArray(),
            inventory, ground, spells, storyPage == 0 ? null : new(storyPage, storyText!, storyPage == 2), deathReason,
            identifyTargets, curseTargets, pendingLightTarget ? "light" : pendingMagicArrowTarget ? Word(data, 0x074E) switch
            {
                7 => "cold-bolt", 13 => "cold-ball", 15 => "fire-bolt", 16 => "lightning-bolt", 23 => "sleep-monster", 24 => "slow-monster", 28 => "fireball", 29 => "ball-lightning", 31 => "transmogrify-monster", 33 => "haste-monster", 34 => "teleport-away", 35 => "clone-monster", _ => "magic-arrow"
            } : pendingClairvoyanceSpellTarget ? "clairvoyance-spell" : pendingClairvoyanceTarget ? "clairvoyance" : null);
    }

    static ushort[] IdentifyHandles(ItemStore items, ReadOnlySpan<byte> data)
    {
        var result = new List<ushort>();
        byte[] currentData = data.ToArray();
        foreach (ushort handle in CarriedHandles(items))
        {
            byte[] item = items.Record(handle);
            if (item.Length < 10) throw new InvalidDataException("Truncated C2 carried item record.");
            // Packs and purses are known by category and are never offered as identification targets.
            if (item[0] is 16) continue;
            if ((item[8] & 0x20) == 0 && (item[9] & 1) == 0)
            {
                byte[] identified = item.ToArray();
                EpisodeTwoItemKnowledgeRules.Apply(3, currentData, identified);
                if (EpisodeTwoTableItemNameRecovery.IsSupported(identified, currentData)) result.Add(handle);
            }
        }
        return result.ToArray();
    }

    static byte[] FindIdentifyTarget(ItemStore items, ReadOnlySpan<byte> data, ushort handle)
    {
        if (!IdentifyHandles(items, data).Contains(handle))
            throw new ArgumentException("Choose an unidentified carried item with a recovered name.");
        return items.Record(handle);
    }

    static ushort[] RemoveCurseHandles(ItemStore items)
        => CarriedHandles(items);

    static bool Carries(ItemStore items, byte kind, byte subtype)
    {
        var pending = new Stack<ushort>();
        var visited = new HashSet<ushort>();
        for (int slot = 0; slot < 15; slot++) pending.Push(items.PlayerSlot(slot));
        while (pending.TryPop(out ushort handle))
        {
            if (handle == 0 || !visited.Add(handle)) continue;
            byte[] item = items.Record(handle);
            if (item.Length < 10) throw new InvalidDataException("Truncated C2 carried item record.");
            if (item[0] == kind && item[1] == subtype) return true;
            if ((item[9] & 128) != 0)
                foreach (ushort child in items.Contents(handle)) pending.Push(child);
        }
        return false;
    }

    static ushort[] CarriedHandles(ItemStore items)
    {
        var result = new List<ushort>();
        var visited = new HashSet<ushort>();
        void Add(ushort handle)
        {
            if (handle != 0 && visited.Add(handle)) result.Add(handle);
        }
        for (int slot = 0; slot < 15; slot++)
        {
            ushort handle = items.PlayerSlot(slot);
            Add(handle);
            if (handle == 0 || slot is not (4 or 13)) continue;
            byte[] item = items.Record(handle);
            if (item.Length < 10) throw new InvalidDataException("Truncated C2 carried item record.");
            byte expectedKind = slot == 4 ? (byte)15 : (byte)16;
            if (item[0] == expectedKind && (item[9] & 128) != 0)
                foreach (ushort child in items.Contents(handle)) Add(child);
        }
        return result.ToArray();
    }

    static bool IsRemoveCurseTarget(ReadOnlySpan<byte> item) => item.Length > 9 &&
        (item[9] & 6) == 4 && (item[9] & 1) != 0;

    static byte[] FindRemoveCurseTarget(ItemStore items, ushort handle)
    {
        if (!RemoveCurseHandles(items).Contains(handle) || !IsRemoveCurseTarget(items.Record(handle)))
            throw new ArgumentException("Choose an identified cursed item from carried inventory.");
        return items.Record(handle);
    }

    bool IsKeepStoryTarget(byte[] data, ushort action)
    {
        if (action != 8 || data[0x4E23] != 28 || data[0x4E22] != 23) return false;
        const int cell = 0x0CF2 + (22 * 64 + 27) * 3;
        return data[cell] == 0x6c && data[cell + 1] == 7 && data[cell + 2] == 31 &&
            world.MapObjects.TryGetValue(31, out byte[]? obj) && obj.AsSpan().SequenceEqual(new byte[] { 0, 0, 0, 0, 0, 0x60, 0, 0 }) &&
            Word(data, 0x4A66 + 31 * 2) == world.ObjectHandles[31];
    }

    static bool HasFreshKeepStoryState(ReadOnlySpan<byte> data) =>
        data[0x4E36] == 0 && AllZero(data.Slice(0x4000, 4)) && AllZero(data.Slice(0x3F28, 4)) &&
        AllZero(data.Slice(0x4E43, 0x0B));

    static bool IsLevelTwoArchwayEntry(ReadOnlySpan<byte> data, ushort action, bool importedPartOne, bool returnedReentry = false)
    {
        if (action != 1 || Word(data, 0x0096) != 2 || data[0x4E23] != 12 || data[0x4E22] != 24) return false;
        int cell = 0x0CF2 + (23 * 64 + 12) * 3;
        return data[cell] == 0x61 && data[cell + 1] == 7 &&
            (data[cell + 2] == 37 || importedPartOne && data[0x4FCE] == 1 && data[cell + 2] == 2 || returnedReentry && data[cell + 2] == 48);
    }

    static bool IsLevelTwoArchwayReturn(ReadOnlySpan<byte> data, ushort action)
    {
        if (action != 5 || Word(data, 0x0096) != 2 || data[0x4E23] != 12 || data[0x4E22] != 22) return false;
        int cell = 0x0CF2 + (23 * 64 + 12) * 3;
        return data[cell] == 0x61 && data[cell + 1] == 7 && data[cell + 2] == 37;
    }

    static bool AllZero(ReadOnlySpan<byte> bytes) => bytes.IndexOfAnyExcept((byte)0) < 0;

    RecoveredEpisodeTwoStartWorld CreateCapturedOgreClone(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, byte[] source, ref uint random)
    {
        byte[] data = world.Player.Data;
        (int X, int Y)[] directions = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];
        (int X, int Y)? destination = null;
        foreach ((int dx, int dy) in directions)
        {
            int x = source[23] + dx, y = source[22] + dy;
            if ((uint)x >= world.Width || (uint)y >= world.Height || (x == data[0x4E23] && y == data[0x4E22])) continue;
            int cell = 0x0CF2 + (y * 64 + x) * 3;
            byte objectIndex = data[cell + 2];
            if (!TerrainRules.CanEnter(2, data[cell], tileDefinitions[data[cell]], tileCategories[data[cell]], objectIndex)) continue;
            if (objectIndex != 0 && (!world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) || ItemStore.Word(mapObject, 0) != 0)) continue;
            destination = (x, y); break;
        }
        if (destination is null) throw new NotSupportedException("C2 Clone Monster has no recovered adjacent clone destination.");

        byte[] templates = image.Data(image.Segments[16]);
        int templateOffset = ItemStore.Word(templates, 0x11b8 + source[1] * 2);
        if (templateOffset == 0 || templateOffset + 34 > templates.Length || templates[templateOffset + 1] != source[1])
            throw new NotSupportedException("C2 Clone Monster Huge Ogre template is not recovered.");
        int templateLength = 34 + templates[templateOffset + 18] * 4;
        if (templateOffset + templateLength > templates.Length) throw new InvalidDataException("C2 creature template is truncated.");
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        ushort actor = EntityCreationRules.Create(templates.AsSpan(templateOffset, templateLength), 0,
            Word(data, 0x3D98 + 2 * 0x24), Word(data, 0x4C60), Word(data, 0x00A8),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), itemDefinitions, ref random,
            items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
            randomStep: EpisodeTwoRandomRules.Next,
            createCurrencyItem: (int denomination, ushort level, ref uint state) =>
                EpisodeTwoCurrencyFactoryRules.Create(denomination, level, data, itemDefinitions, ref state));
        if (actor == 0) throw new NotSupportedException("C2 Clone Monster creature allocation failed.");

        byte[] clone = items.Record(actor);
        clone[10] |= 1;
        clone[21] = 0xff; clone[22] = checked((byte)destination.Value.Y); clone[23] = checked((byte)destination.Value.X);
        clone[24] = data[0x4E22]; clone[25] = data[0x4E23];
        BinaryPrimitives.WriteUInt32LittleEndian(clone.AsSpan(14), 0x6a1);
        var occupied = new bool[256];
        foreach (byte index in world.MapObjects.Keys) occupied[index] = true;
        byte cloneObject = MapObjectAllocation.FindFreeSlot(occupied);
        byte[] mapObjectRecord = new byte[8];
        ushort mapObjectHandle = items.Allocate(mapObjectRecord);
        ItemStore.Put(mapObjectRecord, 0, actor);
        ((Dictionary<byte, byte[]>)world.MapObjects).Add(cloneObject, mapObjectRecord);
        ((Dictionary<byte, ushort>)world.ObjectHandles).Add(cloneObject, mapObjectHandle);
        ItemStore.Put(data, 0x4A66 + cloneObject * 2, mapObjectHandle);
        data[0x0CF2 + (destination.Value.Y * 64 + destination.Value.X) * 3 + 2] = cloneObject;
        items.RegisterEntity(actor);
        HashSet<ushort> objectHandles = world.ObjectHandles.Values.ToHashSet();
        return world with { Player = world.Player with { Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
    }

    static RecoveredEpisodeTwoStartWorld CreateTransmogrifiedActor(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, byte[] oldActor, byte objectIndex, ref uint random)
    {
        byte[] data = world.Player.Data;
        byte[] definitions = image.Data(image.Segments[16]);
        ushort depth = Word(data, 0x3D98 + 2 * 0x24);
        (ushort species, ushort group) = EpisodeTwoTransmogrifyRules.Select(definitions, depth, ref random);
        (int finalX, int finalY, uint finalClock) = species switch
        {
            12 => (2, 13, 0x698u),
            29 => (3, 13, 0x6ACu),
            30 => (2, 13, 0x68Cu),
            93 => (3, 13, 0x68Cu),
            94 => (2, 13, 0x68Cu),
            _ => throw new NotSupportedException("C2 Transmogrify selected an uncaptured replacement species.")
        };
        int oldCell = 0x0CF2 + (13 * 64 + 1) * 3;
        int finalCell = 0x0CF2 + (finalY * 64 + finalX) * 3;
        if (data[finalCell + 2] != 0) throw new NotSupportedException("C2 Transmogrify destination cell is occupied.");
        int templateOffset = ItemStore.Word(definitions, 0x11B8 + species * 2);
        if (templateOffset == 0 || templateOffset + 34 > definitions.Length || definitions[templateOffset + 1] != species)
            throw new NotSupportedException("C2 Transmogrify replacement template is not recovered.");
        int templateLength = 34 + definitions[templateOffset + 18] * 4;
        if (templateOffset + templateLength > definitions.Length) throw new InvalidDataException("C2 Transmogrify template is truncated.");
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        ushort actor = EntityCreationRules.Create(definitions.AsSpan(templateOffset, templateLength), group,
            Word(data, 0x3D98 + 2 * 0x24), Word(data, 0x4C60), Word(data, 0x00A8),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), itemDefinitions, ref random,
            items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
            randomStep: EpisodeTwoRandomRules.Next,
            createCurrencyItem: (int denomination, ushort level, ref uint state) =>
                EpisodeTwoCurrencyFactoryRules.Create(denomination, level, data, itemDefinitions, ref state));
        if (actor == 0) throw new NotSupportedException("C2 Transmogrify replacement allocation failed.");

        byte[] replacement = items.Record(actor);
        ItemStore.Put(replacement, 2, EpisodeTwoTransmogrifyRules.PreserveHealth(Word(oldActor, 2), Word(oldActor, 4), Word(replacement, 4)));
        replacement[10] = (byte)((replacement[10] | 0x85) & 0xF7);
        replacement[22] = 13; replacement[23] = 1;
        replacement[24] = data[0x4E22]; replacement[25] = data[0x4E23];
        replacement[26] = 0;

        ushort mapHandle = world.ObjectHandles[objectIndex];
        if (!world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject)) throw new InvalidDataException("C2 Transmogrify map object is missing.");
        ItemStore.Put(mapObject, 0, actor);
        ItemStore.Put(items.Record(mapHandle), 0, actor);

        items.RegisterEntity(actor);
        ushort oldHandle = ItemStore.Word(oldActor, 28);
        ushort oldInventory = ItemStore.Word(oldActor, 8);
        if (oldInventory != 0) items.FreeInventory(oldInventory);
        RemoveScheduledActor(items, data, oldHandle);
        items.Free(oldHandle);

        data[oldCell + 2] = 0;
        data[finalCell + 2] = objectIndex;
        replacement[21] = 2;
        replacement[22] = checked((byte)finalY); replacement[23] = checked((byte)finalX);
        BinaryPrimitives.WriteUInt32LittleEndian(replacement.AsSpan(14), finalClock);
        HashSet<ushort> objectHandles = world.ObjectHandles.Values.ToHashSet();
        return world with
        {
            Player = world.Player with
            {
                Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                    .ToDictionary(pair => pair.Key, pair => pair.Value)
            }
        };
    }

    static void RemoveScheduledActor(ItemStore items, byte[] data, ushort actor)
    {
        ushort listHandle = Word(data, 0x4FD2);
        byte[] list = items.Record(listHandle);
        int count = Word(list, 0);
        for (int index = 0; index < count; index++)
        {
            if (Word(list, 4 + index * 2) != actor) continue;
            list.AsSpan(6 + index * 2, (count - index - 1) * 2).CopyTo(list.AsSpan(4 + index * 2));
            ItemStore.Put(list, 0, (ushort)(count - 1));
            return;
        }
        throw new InvalidDataException("C2 Transmogrify old actor is absent from the scheduler list.");
    }

    static RecoveredEpisodeTwoStartWorld CloneWorld(RecoveredEpisodeTwoStartWorld source) => source with
    {
        Player = source.Player with
        {
            Data = source.Player.Data.ToArray(),
            Items = source.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
        },
        MapObjects = source.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
        ObjectHandles = source.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
    };

    static byte[][] ReadScheduledActors(byte[] data, ItemStore items)
    {
        ushort listHandle = Word(data, 0x4FD2);
        if (listHandle == 0) throw new NotSupportedException("C2 item-use time has no recovered level-two creature roster.");
        byte[] list = items.Record(listHandle);
        if (list.Length < 4) throw new InvalidDataException("C2 actor list record is truncated.");
        ushort count = Word(list, 0), capacity = Word(list, 2);
        if (count > capacity || list.Length < 4 + count * 2)
            throw new NotSupportedException("C2 item-use time has an invalid level-two creature roster.");
        var actors = new byte[count][];
        for (int index = 0; index < count; index++) actors[index] = items.Record(Word(list, 4 + index * 2));
        return actors;
    }

    static string ReadStoryPage(NeImage image, ushort page)
    {
        var resources = image.Resources.Where(resource => resource.Type == "custom-260" && resource.Name == page.ToString()).ToArray();
        if (resources.Length != 1) throw new NotSupportedException($"C2 custom story page {page} is not uniquely recovered.");
        byte[] raw = image.Data(resources[0]);
        if (raw.Length < 2 || raw[0] != '#')
            throw new NotSupportedException($"C2 custom story page {page} uses an unrecovered native text path.");
        int end = Array.IndexOf(raw, (byte)'#', 1);
        if (end < 0 || raw.AsSpan(1, end - 1).Contains((byte)'%'))
            throw new NotSupportedException($"C2 custom story page {page} uses an unrecovered native text path.");
        var text = new System.Text.StringBuilder(end - 1);
        for (int offset = 1; offset < end;)
        {
            if (raw[offset] == '\r')
            {
                if (offset + 2 < end && raw[offset + 2] == '\r')
                {
                    text.Append((char)raw[offset + 2]);
                    text.Append((char)raw[offset + 3]);
                    offset += 4;
                }
                else
                {
                    text.Append(' ');
                    offset += 2;
                }
            }
            else text.Append((char)raw[offset++]);
        }
        return text.ToString();
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static short SignedWord(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16LittleEndian(data[offset..]);
}
