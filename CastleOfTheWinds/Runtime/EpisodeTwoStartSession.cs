using System.Buffers.Binary;
using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record EpisodeTwoObjectSnapshot(byte Index, byte[] State);
public sealed record EpisodeTwoStoryView(ushort Page, string Text, bool HasNext);
public sealed record EpisodeTwoSessionSnapshot(ushort Level, short X, short Y, short Health, short MaximumHealth,
    short Mana, short MaximumMana, uint Clock, byte[] Attributes, short Width, short Height, ushort PlayerHandle,
    byte[] Map, EpisodeTwoObjectSnapshot[] Objects, EpisodeTwoStoryView? Story = null, string? DeathReason = null);
public sealed record EpisodeTwoMoveResult(bool Moved, EpisodeTwoSessionSnapshot State, string? Message = null);

public sealed class EpisodeTwoStartSession
{
    readonly NeImage image;
    RecoveredEpisodeTwoStartWorld world;
    readonly byte[] tileDefinitions;
    readonly object gate = new();
    readonly bool importedPartOne;
    byte[]? levelZeroCache;
    byte[]? levelOneCache;
    ushort nextCacheToken = 1;
    ushort storyPage;
    string? storyText;

    internal RecoveredEpisodeTwoStartWorld World => world;
    internal byte[]? LevelZeroCache => levelZeroCache;
    internal byte[]? LevelOneCache => levelOneCache;

    public EpisodeTwoStartSession(NeImage image, ReadOnlySpan<byte> attributes)
        : this(image, EpisodeTwoStartWorldRecovery.Create(image, attributes), false)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world)
        : this(image, world, false)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool showPartOneStory)
    {
        this.image = image;
        this.world = world;
        importedPartOne = showPartOneStory;
        byte[] tiles = image.Data(image.Segments[17]);
        tileDefinitions = Enumerable.Range(0, 256).Select(tile => tiles[0xF6 + tile * 4]).ToArray();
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

    public EpisodeTwoMoveResult Move(ushort action)
    {
        lock (gate)
        {
            byte[] data = world.Player.Data;
            if (data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot move.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before moving.");
            bool keepStory = IsKeepStoryTarget(data, action);
            bool connector = EpisodeTwoLevelTransitionRecovery.IsConnectorEntry(world, action);
            bool returnedDescentStep = EpisodeTwoLevelTransitionRecovery.IsReturnedLevelZeroDescentStep(world, action);
            bool returnedConnector = returnedDescentStep && action == 1;
            bool repeatedLevelOneReturnStep = EpisodeTwoLevelTransitionRecovery.IsReenteredLevelOneReturnStep(world, action);
            bool repeatedReturnStep = EpisodeTwoLevelTransitionRecovery.IsRepeatedReturnDescentStep(world, action);
            bool levelTwoConnector = EpisodeTwoLevelTransitionRecovery.IsLevelTwoConnectorEntry(world, action);
            bool levelOne = Word(data, 0x0096) == 1;
            bool levelOneReturn = EpisodeTwoLevelTransitionRecovery.IsLevelOneReturnEntry(world, action);
            if (EpisodeTwoLevelTransitionRecovery.IsUnrecoveredFourthReturnDescentEntry(world, action))
                throw new NotSupportedException("C2 descent after the fourth level-one return is not recovered.");
            bool importedConnector = connector && importedPartOne && data[0x4FCE] == 1;
            bool importedLevelTwoConnector = levelTwoConnector && importedPartOne && data[0x4FCE] == 1;
            if (levelOne)
            {
                if (data[0x4FCE] == 1)
                {
                    if (!importedPartOne || levelZeroCache is null)
                        throw new NotSupportedException("C2 imported mode1 level-one movement requires its recovered level-zero cache.");
                    EpisodeTwoLevelTransitionRecovery.RequireImportedLevelOneMovementSource(image, world);
                }
                else if (repeatedLevelOneReturnStep) EpisodeTwoLevelTransitionRecovery.RequireReenteredLevelOneReturnSource(image, world);
                else EpisodeTwoLevelTransitionRecovery.RequireLevelOneMovementSource(image, world);
            }
            if ((connector || levelTwoConnector) && data[0x4FCE] == 1 && !importedConnector && !importedLevelTwoConnector)
                throw new NotSupportedException("C2 imported mode1 connector transition requires unrecovered level-cache save/restore.");
            if ((connector || levelTwoConnector) && data[0x4FCE] != 0 && !importedConnector && !importedLevelTwoConnector)
                throw new NotSupportedException("C2 connector transition is recovered only for fresh mode0 sessions.");
            byte[]? importedCache = null;
            byte[]? importedLevelOneCache = null;
            if (connector)
            {
                if (importedConnector)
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
                    EpisodeTwoLevelTransitionRecovery.RequireImportedLevelTwoConnectorSource(image, world);
                    importedLevelOneCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else EpisodeTwoLevelTransitionRecovery.RequireFreshLevelTwoConnectorSource(image, world);
            }
            bool levelTwo = Word(data, 0x0096) == 2;
            bool levelTwoArchway = IsLevelTwoArchwayEntry(data, action, importedPartOne);
            string? pageText = keepStory ? ReadStoryPage(image, 2) : null;
            if (keepStory && !HasFreshKeepStoryState(data))
                throw new NotSupportedException("The keep's repeat-story branch is not recovered.");
            RecoveredEpisodeTwoStartWorld movementWorld = levelTwoConnector || levelTwo ? CloneWorld(world) : world;
            byte[][] movementActors = levelTwo
                ? EpisodeTwoLevelTwoRecovery.RequireSupportedMovementActors(image, movementWorld, action, importedPartOne)
                : [];
            uint previousClock = BinaryPrimitives.ReadUInt32LittleEndian(movementWorld.Player.Data.AsSpan(0x3D0A));
            byte[] movementData = movementWorld.Player.Data;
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
            bool moved = EpisodeTwoPlayerMovementRules.Move(movementWorld.Player.Data, tileDefinitions, action,
                keepStory, connector, levelOne, levelTwoConnector, levelTwo, importedPartOne, returnedDescentStep,
                repeatedLevelOneReturnStep, repeatedReturnStep);
            string? actorMessage = moved && levelTwo
                ? EpisodeTwoLevelTwoRecovery.RunSupportedMovementActors(image, movementWorld, movementActors, action, previousClock, importedPartOne)
                : null;
            if (moved && connector && importedConnector)
            {
                levelZeroCache = importedCache ?? throw new InvalidDataException("The imported level-zero cache was not captured before the connector move.");
                // shortcut: session tokens represent the shimmed GlobalAlloc handles; replace when native cache handles are restored.
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3D9C), nextCacheToken++);
                world = EpisodeTwoLevelTransitionRecovery.EnterImportedLevelOne(image, movementWorld);
            }
            else if (moved && connector) world = EpisodeTwoLevelTransitionRecovery.EnterLevelOne(image, movementWorld);
            else if (moved && levelOneReturn) world = EpisodeTwoLevelTransitionRecovery.ReturnToLevelZero(image, movementWorld);
            else if (moved && returnedConnector) world = EpisodeTwoLevelTransitionRecovery.ReenterLevelOne(image, movementWorld);
            else if (moved && levelTwoConnector && importedLevelTwoConnector)
            {
                levelOneCache = importedLevelOneCache ?? throw new InvalidDataException("The imported level-one cache was not captured before the connector move.");
                BinaryPrimitives.WriteUInt16LittleEndian(movementWorld.Player.Data.AsSpan(0x3DC0), nextCacheToken++);
                world = EpisodeTwoLevelTransitionRecovery.EnterLevelTwo(image, movementWorld);
            }
            else if (moved && levelTwoConnector) world = EpisodeTwoLevelTransitionRecovery.EnterLevelTwo(image, movementWorld);
            else if (moved) world = movementWorld;
            if (moved && keepStory)
            {
                world.Player.Data[0x4E36] = 1;
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x023A), 4);
                storyPage = 2;
                storyText = pageText;
            }
            return new(moved, ReadState(), moved && levelTwoArchway
                ? "You feel a chill run down your spine as you pass under the archway!"
                : actorMessage);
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
        string? deathReason = data[0x4FCE] == 4
            ? Encoding.Latin1.GetString(data.AsSpan(0x4E94, 80)).Split('\0')[0]
            : null;
        return new(Word(data, 0x0096), data[0x4E23], data[0x4E22], SignedWord(data, 0x4E02),
            SignedWord(data, 0x4E04), SignedWord(data, 0x4E06), SignedWord(data, 0x4E08),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), data.AsSpan(0x4DEE, 8).ToArray(),
            world.Width, world.Height, world.Player.PlayerHandle, data.AsSpan(0x0CF2, 0x3000).ToArray(),
            world.MapObjects.OrderBy(item => item.Key).Select(item => new EpisodeTwoObjectSnapshot(item.Key, item.Value.ToArray())).ToArray(),
            storyPage == 0 ? null : new(storyPage, storyText!, storyPage == 2), deathReason);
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

    static bool IsLevelTwoArchwayEntry(ReadOnlySpan<byte> data, ushort action, bool importedPartOne)
    {
        if (action != 1 || Word(data, 0x0096) != 2 || data[0x4E23] != 12 || data[0x4E22] != 24) return false;
        int cell = 0x0CF2 + (23 * 64 + 12) * 3;
        return data[cell] == 0x61 && data[cell + 1] == 7 &&
            (data[cell + 2] == 37 || importedPartOne && data[0x4FCE] == 1 && data[cell + 2] == 2);
    }

    static bool AllZero(ReadOnlySpan<byte> bytes) => bytes.IndexOfAnyExcept((byte)0) < 0;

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
