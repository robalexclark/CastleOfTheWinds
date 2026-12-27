using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoPlayerMovementRules
{
    internal static bool MoveGeneratedDungeonFloorStep(Span<byte> data, ReadOnlySpan<byte> tileDefinitions,
        ReadOnlySpan<byte> tileRevealMarkers, ushort action,
        bool allowSpikeTrap = false, bool allowFloorObject = false, bool allowStoryPageTwelve = false,
        bool allowCapturedRouteDoor = false,
        bool allowCapturedLevelThirteenMove = false, bool allowCapturedLevelNineteenMove = false,
        bool allowCapturedLevelTwentyMove = false, bool allowCapturedLevelFourteenMove = false,
        bool advanceCalendar = true, bool coldLoad = false, bool allowValidatedEvent = false,
        Action<string>? dayEffectExpired = null, Action<ushort>? advanceTimedEffects = null, Action? advanceMonth = null,
        Action<ushort>? advanceDayList = null, Action? advanceYear = null)
    {
        if (data.Length < 0x5000 || tileDefinitions.Length < 256 || action is < 1 or > 8)
            throw new ArgumentException("Expected a C2 world, tile definitions and a direction action.");
        ushort level = Word(data, 0x0096);
        int size = level switch { 2 when data[0x4fce] == 0 && Word(data, 0x3d9c + 3 * 36) != 0 => 25,
            3 => 48, 4 => 56, 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 => 64,
            >= 14 and <= 27 when data[0x4fce] == 0 => 64,
            >= 14 and <= 27 when coldLoad => 64,
            13 when allowCapturedLevelThirteenMove => 64, 14 when allowCapturedLevelFourteenMove => 64,
            19 when allowCapturedLevelNineteenMove => 64,
            20 when allowCapturedLevelTwentyMove => 64, _ => 0 };
        if (size == 0 || Word(data, 0x0388) != size || Word(data, 0x038A) != size)
            throw new NotSupportedException("C2 generated-floor movement is recovered only for 48, 56 and 64 tile levels.");
        if (data[0x4FCE] > 1 || data[0x023E] != 0)
            throw new NotSupportedException("C2 generated-floor movement with imported mode or pending state is not recovered.");
        int viewX = Word(data, 0x3D92), viewY = Word(data, 0x4CEE);
        int viewWidth = Word(data, 0x4A64), viewHeight = Word(data, 0x4E6E);
        bool viewportUninitialized = viewWidth == 0 && viewHeight == 0 && viewX == 0 && viewY == 0 &&
            Word(data, 0x4EE4) == 0 && Word(data, 0x3D06) == 0;
        if (!viewportUninitialized && (viewWidth == 0 || viewHeight == 0 || viewWidth > size || viewHeight > size ||
                 viewX + viewWidth > size || viewY + viewHeight > size ||
                 Word(data, 0x4EE4) != viewX + viewWidth || Word(data, 0x3D06) != viewY + viewHeight))
            throw new NotSupportedException("C2 generated-floor viewport bounds are inconsistent with the map.");

        int x = data[0x4E23], y = data[0x4E22];
        MapPosition? destination = MovementRules.GetBoundedDestination(action, new((short)x, (short)y), (short)size, (short)size, 0)?.Position;
        if (destination is null) throw new NotSupportedException("C2 generated-floor movement at a map boundary is not recovered.");
        int cell = 0x0CF2 + (destination.Value.Y * 64 + destination.Value.X) * 3;
        byte tile = data[cell], flags = data[cell + 1];
        bool capturedRouteDoor = (level is >= 3 and <= 5 || allowCapturedRouteDoor && level == 12 || allowCapturedLevelNineteenMove && level == 19) &&
            (tile == 1 || allowCapturedLevelNineteenMove && level == 19 && tile == 31) &&
            (flags == 0x2e || level == 3 && data[0x4fce] == 0 && flags == 0x3e) && data[cell + 2] == 0;
        // The threshold and occupied loot squares retain the room reveal bit.
        bool enteringRoom = (level == 27 || level == 20 && data[0x4fce] == 1 && allowFloorObject ||
            level == 6 && data[0x4fce] == 0 && allowFloorObject && data[0x0cf2 + (64 * y + x) * 3] == 1 ||
            data[cell + 2] == 0 && (level is 6 or 14 or 18 or 19 && data[0x4fce] == 0 || level is 7 or 8 or 10 or 26 && data[0x4fce] is 0 or 1)) &&
            !allowSpikeTrap && tile == 1 && flags == 0x2e && (allowFloorObject ||
            data[cell + 2] == 0 && data[0x0cf2 + (64 * y + x) * 3] == 0x11 ||
            level is 10 or 26 && data[0x4fce] is 0 or 1 && data[0x0cf2 + (64 * y + x) * 3] == 1);
        enteringRoom |= data[0x4fce] == 0 && !allowSpikeTrap && (level is 6 or 7 or 8 or 12 or 20 or 21 or 23 && tile == 1 || level == 19 && tile is 1 or 31 || level is 18 or 27 && tile is 1 or 33) &&
            flags == 0x2e && data[cell + 2] == 0 &&
            (data[0x0cf2 + (64 * y + x) * 3] == 1 || level == 6 && data[0x0cf2 + (64 * y + x) * 3] == 19 || level == 21 && data[0x0cf2 + (64 * y + x) * 3] == 0x25);
        enteringRoom |= level == 5 && data[0x4fce] == 0 && !allowSpikeTrap && tile == 18 && flags == 0x2e && data[cell + 2] == 0;
        bool markedRoom = allowFloorObject && (level is 18 or 27 && tile == 0x3b && flags == 0x27 ||
            level == 4 && data[0x4fce] == 0 && tile == 2 && flags == 0x37 ||
            level == 10 && data[0x4fce] == 0 && (tile, flags) is (1, 0x37) or (0x1d, 0x23));
        bool returnArch = level == 2 && tile == 0x61 && flags == 7 && destination.Value.X == 12 &&
            destination.Value.Y is 23 or 24 && data[cell + 2] == 25 - destination.Value.Y;
        if (!enteringRoom && !markedRoom && !returnArch && !allowValidatedEvent)
        {
            if ((!allowSpikeTrap && !capturedRouteDoor && (data[cell + 2] != 0 && !allowFloorObject || (flags & 0x09) != 0 && flags != 0x2c)) ||
                (allowSpikeTrap && (tile != 0x22 && !(level is 3 or 4 or 18 or 27 && tile == 0x3d) || data[cell + 2] == 0 || (flags & 1) == 0)) ||
                (tile == 0x0D && !allowStoryPageTwelve))
                throw new NotSupportedException("C2 generated-floor movement through objects, events or traps is not recovered.");
        }
        if (tile != 0x10 && !TerrainRules.CanEnter(2, tile, tileDefinitions[tile], data[0x411F + tile], 0)) return false;
        ushort actionTime = tile == 0x10 ? (ushort)100 : (ushort)50;
        ushort elapsed = ActionCostRules.ScaleRatio(
            ActionCostRules.ScalePercent(actionTime, Word(data, 0x4E1E)), Word(data, 0x4E1C), Word(data, 0x4E1A));
        if (advanceCalendar)
        {
            AdvanceCalendar(data, elapsed, dayEffectExpired: dayEffectExpired,
                advanceTimedEffects: advanceTimedEffects, advanceMonth: advanceMonth, advanceDayList: advanceDayList, advanceYear: advanceYear);
            if (elapsed != 0) data[0x4E2E] = 0;
        }
        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)destination.Value.Y); data[0x4E23] = checked((byte)destination.Value.X);
        EpisodeTwoPhaseDoorRules.UpdateViewport(data, destination.Value.X, destination.Value.Y, size, size);
        if (tile == 0x10) data[cell] = 0x11;
        if ((flags & 8) != 0 || capturedRouteDoor)
            RoomRevealRules.Reveal(data.Slice(0x0CF2, size * 64 * 3), size, size, destination.Value,
                tileRevealMarkers, tileDefinitions);
        VisibilityRules.MarkNearby(data.Slice(0x0CF2, size * 64 * 3), size, size, destination.Value, Word(data, 0x4E26));
        return true;
    }

    internal static int MarketShop(ReadOnlySpan<byte> data, int cell, IReadOnlyDictionary<byte, byte[]>? objects)
    {
        if (Word(data, 0x96) != 0 || data[0x4fce] > 1 ||
            data[cell + 1] != 7 || objects is null || !objects.TryGetValue(data[cell + 2], out var door) ||
            door is not [0, 0, 0, 0, 0, var action, 0, 0] || action % 4 != 0) return -1;
        // The junk store entrance is one row above its descriptor. The sage has a separate action.
        if (action == 0x38 && data[cell] == 0x67 && cell == 0xcf2 + (2 * 64 + 19) * 3) return 11;
        if (action == 4 && data[cell] == 0x6a && cell == 0xcf2 + (12 * 64 + 18) * 3) return 5;
        if (data[cell] is < 0x6d or > 0x76) return -1;
        int shop = action / 4 - 3;
        if (shop is < 0 or 5 or > 10) return -1;
        int descriptor = 0x42a + shop * 14;
        return cell == 0xcf2 + (data[descriptor] * 64 + data[descriptor + 1]) * 3 ? shop : -1;
    }

    internal static bool IsKeepGate(ReadOnlySpan<byte> data, MapPosition point)
    {
        if (Word(data, 0x96) != 0 || point.X != 27 || point.Y is not (22 or 23)) return false;
        int cell = Cell(point);
        // Town objects are appended on return. Both gates follow the north connector.
        int connector = data[0x0cf4 + 20 * 3];
        return connector != 0 && data[cell] == 0x6c && data[cell + 1] == 7 &&
            data[cell + 2] == connector + (point.Y == 22 ? 2 : 3);
    }

    internal static ushort TownSignTextId(byte tile, byte index, IReadOnlyDictionary<byte, byte[]>? objects) =>
        tile is 0x56 or 0x5c && index != 0 && objects is not null && objects.TryGetValue(index, out var sign) &&
        sign is [0, 0, 0, 0, 0, 0x4c, _, _] ? Word(sign, 6) : (ushort)0;

    // Every fresh town round trip retains 33 town objects and two stair objects.
    internal static bool IsFreshLowerStair(byte index) => index % 35 == 34;

    internal static bool HasFreshArchway(ReadOnlySpan<byte> data)
    {
        const int arch = 0xcf2 + (23 * 64 + 12) * 3;
        int index = data[arch + 2];
        return data[0x4fce] == 0 && index >= 37 && index % 35 == 2 && data[arch + 64 * 3 + 2] == index - 1;
    }

    public static bool Move(Span<byte> data, ReadOnlySpan<byte> tileDefinitions, ushort action, bool allowKeepStory,
        bool allowConnector = false, bool allowLevelOne = false, bool allowLevelTwoConnector = false,
        bool allowLevelTwoMovement = false, bool allowImportedPartOne = false, bool allowReturnedDescent = false,
        bool allowRepeatedLevelOneReturn = false, bool allowColdConnectorStep = false,
        bool allowLevelTwoReturn = false, bool allowLevelTwoReturnExitStep = false,
        bool allowReturnedLevelTwoReentry = false, bool allowReturnedLevelTwoArchwayEntry = false,
        bool allowKnownDayEffectTick = false, Action<string>? dayEffectExpired = null,
        bool runeBlockedByHelm = false, bool allowLevelTwoShadeStory = false,
        Action<ushort>? advancePlayerExpiry = null, Action? beforePlayerPositionUpdate = null,
        IReadOnlyDictionary<byte, byte[]>? mapObjects = null, Action<ushort>? advanceTimedEffects = null)
    {
        if (data.Length < 0x5000 || tileDefinitions.Length < 256) throw new ArgumentException("Expected a C2 level-zero world and all tile definitions.");
        if (action is < 1 or > 8) throw new ArgumentOutOfRangeException(nameof(action));
        ushort level = Word(data, 0x0096);
        bool levelZero = level == 0 && Word(data, 0x0388) == 48 && Word(data, 0x038A) == 48;
        bool levelOne = allowLevelOne && level == 1 && Word(data, 0x0388) == 40 && Word(data, 0x038A) == 64;
        bool levelTwo = allowLevelTwoMovement && level == 2 && Word(data, 0x0388) == 25 && Word(data, 0x038A) == 25;
        if (!levelZero && !levelOne && !levelTwo)
            throw new NotSupportedException("C2 player movement is recovered only in level zero, the level-one corridor, and captured level-two corridor, hallway and east-room routes.");
        if ((!levelTwo && !allowLevelTwoReturnExitStep && !allowReturnedLevelTwoReentry && Word(data, 0x4FD2) != 0) || data[0x4FCE] > 1)
            throw new NotSupportedException("C2 movement with a pending world scheduler or unsupported mode is not recovered.");
        if (Word(data, 0x023E) != 0 || Word(data, 0x3D92) != 0 || Word(data, 0x4CEE) != 0 ||
            Word(data, 0x4EE4) != 0 || Word(data, 0x3D06) != 0)
            throw new NotSupportedException("C2 movement outside the captured start-area viewport state is not recovered.");

        var origin = new MapPosition(data[0x4E23], data[0x4E22]);
        int width = Word(data, 0x038A), height = Word(data, 0x0388);
        if (origin.X >= width || origin.Y >= height)
            throw new NotSupportedException("C2 movement from outside the recovered start area is not supported.");
        int originCell = Cell(origin);
        byte originTile = data[originCell];
        bool importedModeOne = allowImportedPartOne && data[0x4FCE] == 1;
        bool levelTwoReturnEntry = allowLevelTwoReturn && levelTwo && action == 5 && origin.X == 12 && origin.Y == 23 &&
            originTile == 0x61 && data[originCell + 1] == 7 && data[originCell + 2] == 37;
        bool levelTwoReturnExitStep = allowLevelTwoReturnExitStep && levelOne && action == 5 && origin.X == 12 && origin.Y == 0 &&
            originTile == 0x8e && data[originCell + 1] == 7 && data[originCell + 2] == 45;
        bool levelOneStart = levelOne && origin.X == 51 && origin.Y == 39 && originTile == 0x8C &&
            data[originCell + 1] == 7 && (data[originCell + 2] is 2 or 35 || allowRepeatedLevelOneReturn && data[originCell + 2] is 70 or 105 or 140 or 175 or 210 or 245);
        bool repeatedLevelOneReturn = allowRepeatedLevelOneReturn && levelOne && action == 5 && origin.X == 51 && origin.Y == 39 &&
            originTile == 0x8C && data[originCell + 1] == 7 && data[originCell + 2] is 105 or 140 or 175 or 210 or 245;
        bool returnedDescentStart = levelZero && action == 5 && origin.X == 20 && origin.Y == 0 &&
            originTile == 0x8C && data[originCell + 1] == 7 && (allowReturnedDescent && data[originCell + 2] is 64 or 99 or 134 or 169 or 204 or 239 ||
                data[0x4fce] == 0 && data[originCell + 2] == 29 && Word(data, 0x3dc0) != 0);
        bool coldConnectorStep = allowColdConnectorStep && levelZero &&
            ((action is 4 or 5 or 6) && origin.X == 20 && origin.Y == 0 &&
                originTile == 0x8C && data[originCell + 1] == 7 && data[originCell + 2] == 62 ||
             action == 8 && origin.X == 21 && origin.Y == 1 && originTile == 0x56 && data[originCell + 1] == 6 && data[originCell + 2] == 63 &&
                data[0x4E24] == 0 && data[0x4E25] == 20 && data.Slice(0x3D0A, 4).SequenceEqual(new byte[] { 0x19, 0, 0, 0 }) ||
             action == 2 && origin.X == 19 && origin.Y == 1 && originTile == 0x56 && data[originCell + 1] == 6 && data[originCell + 2] == 59 &&
                data[0x4E24] == 0 && data[0x4E25] == 20 && data.Slice(0x3D0A, 4).SequenceEqual(new byte[] { 0x19, 0, 0, 0 }));
        bool repeatedDescentEntry = allowReturnedDescent && levelZero && action == 1 && origin.X == 20 && origin.Y == 0 &&
            originTile == 0x8C && data[originCell + 1] == 7 && data[originCell + 2] is 134 or 169 or 204 or 239;
        bool levelTwoStart = levelTwo && origin.X == 12 && origin.Y == 24 && originTile == 0x61 &&
            data[originCell + 1] == 7 && (HasFreshArchway(data) || importedModeOne && data[originCell + 2] == 1 ||
                allowReturnedLevelTwoArchwayEntry && data[originCell + 2] == 47);
        bool levelTwoArchway = levelTwo && origin.X == 12 && origin.Y == 23 && originTile == 0x61 &&
            data[originCell + 1] == 7 && (HasFreshArchway(data) || importedModeOne && data[originCell + 2] == 2 ||
                allowReturnedLevelTwoArchwayEntry && data[originCell + 2] == 48);
        bool levelTwoCorridor = levelTwo && origin.X == 12 && data[originCell + 2] == 0 &&
            ((origin.Y is >= 5 and <= 17 && originTile == 0x01 && data[originCell + 1] == 2) ||
             (origin.Y == 18 && originTile == 0x11 && data[originCell + 1] == 6) ||
             (origin.Y is >= 19 and <= 22 && originTile == 0x08 && data[originCell + 1] == 6));
        bool levelTwoSouthCorridor = levelTwo && action == 5 && origin.X == 12 && origin.Y is >= 5 and <= 22 &&
            data[originCell + 2] == 0 &&
            ((origin.Y is >= 5 and <= 17 && originTile == 0x01 && data[originCell + 1] == 2) ||
             (origin.Y == 18 && originTile == 0x11 && data[originCell + 1] == 6) ||
             (origin.Y is >= 19 and <= 22 && originTile == 0x08 && data[originCell + 1] == 6));
        bool levelTwoImportedSouth = importedModeOne && origin.X == 12 && origin.Y is >= 5 and < 15 && action == 5 &&
            originTile == 0x01 && data[originCell + 1] == 2 && data[originCell + 2] == 0;
        bool levelTwoImportedOgreRoomEntry = importedModeOne && origin.X == 3 && origin.Y == 10 && action == 3 &&
            originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoImportedOgreRoomSouth = importedModeOne && origin.X == 4 && origin.Y is >= 10 and < 15 && action == 5 &&
            originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoImportedNorthWallStop = importedModeOne && origin.X == 23 && origin.Y == 9 && action == 1 &&
            originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoHallway = levelTwo && origin.Y == 15 && origin.X is >= 5 and <= 23 && data[originCell + 2] == 0 &&
            (((origin.X is 5 or 18) && originTile == 0x11 && data[originCell + 1] == 2) ||
             (origin.X is >= 6 and <= 17 && originTile == 0x01 && data[originCell + 1] == 2) ||
             (origin.X is >= 19 and <= 23 && originTile == 0x0a && data[originCell + 1] == 0x22));
        bool levelTwoEastRoom = levelTwo && origin.X == 23 && (origin.Y is 10 or 11 or 12 or 13 or 14 or 15) && originTile == 0x0a &&
            (data[originCell + 1] is 0x20 or 0x22) && data[originCell + 2] == 0;
        bool levelTwoEastRoomWestStart = levelTwo && origin.X == 23 && origin.Y == 9 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomWestDue = levelTwo && origin.X == 22 && origin.Y == 9 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomWestWait = levelTwo && origin.X == 21 && origin.Y == 9 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomWestPursuit = levelTwo && origin.X == 20 && origin.Y == 9 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomSouth = levelTwo && origin.X == 19 && origin.Y is >= 9 and <= 11 && action == 5 &&
            originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomEast = levelTwo && origin.Y == 12 && origin.X is >= 19 and <= 21 && action == 3 &&
            (originTile is 0x0a or 0x2e) && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomNorthStart = levelTwo && origin.X == 22 && origin.Y == 12 && action == 1 &&
            originTile == 0x2e && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomNorthWait = levelTwo && origin.X == 22 && origin.Y == 11 && action == 1 &&
            originTile == 0x2e && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomNorthDue = levelTwo && origin.X == 22 && origin.Y == 10 && action == 1 &&
            originTile == 0x2e && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomNorthWallStop = levelTwo && origin.X == 22 && origin.Y == 9 && action == 1 &&
            originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomEastEdge = levelTwo && origin.X == 22 && origin.Y == 12 && action == 3 &&
            (originTile is 0x0a or 0x2e) && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomEastWallStop = levelTwo && origin.X == 23 && origin.Y == 12 && action == 3 &&
            originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoEastRoomSouthExit = levelTwoEastRoom && origin.Y is >= 12 and <= 14 && action == 5;
        bool levelTwoEastRoomSouthWallStop = levelTwoEastRoom && origin.Y == 15 && action == 5;
        bool levelTwoWakeHallway = levelTwo && origin.Y == 15 && origin.X is >= 2 and <= 4 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoOgreApproach = levelTwo && origin.X == 3 && origin.Y is >= 10 and <= 15 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoWestRoomSouthEast = levelTwo && origin.X == 4 && origin.Y == 14 && action == 4 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool splashRetreat = levelTwo && originTile == 0x0a && data[originCell + 2] == 0 &&
            (origin.X, origin.Y, action, data[originCell + 1]) is (2, 13, 2 or 3 or 4, 0x20) or
                (>= 1 and <= 4, >= 10 and <= 15, >= 1 and <= 8, 0x22) &&
            (BinaryPrimitives.ReadUInt32LittleEndian(data[0x4FCA..]) == 0x478b4167);
        bool levelTwoOgreRetreat = levelTwo && origin.X == 2 && origin.Y is >= 10 and <= 14 && originTile == 0x0a &&
            data[originCell + 1] == 0x22 && data[originCell + 2] == 0;
        bool levelTwoWandApproach = levelTwo && data[0x4FCE] == 0 && action == 3 && origin.Y == 21 &&
            origin.X is >= 12 and <= 16 &&
            originTile == (origin.X < 15 ? (byte)0x08 : origin.X == 15 ? (byte)0x11 : (byte)0x0a) &&
            data[originCell + 1] == (origin.X < 15 ? (byte)6 : origin.X == 15 ? (byte)6 : (byte)0x22) && data[originCell + 2] == 0 &&
            data[Cell(new MapPosition((short)(origin.X + 1), origin.Y))] == (origin.X < 14 ? (byte)0x08 : origin.X == 14 ? (byte)0x10 : (byte)0x0a) &&
            data[Cell(new MapPosition((short)(origin.X + 1), origin.Y)) + 1] == (origin.X < 14 ? (byte)6 : origin.X == 14 ? (byte)6 : (byte)0x22) &&
            data[Cell(new MapPosition((short)(origin.X + 1), origin.Y)) + 2] == (origin.X == 16 ? (byte)41 : (byte)0);
        bool levelTwoWandPursuitContinuation = levelTwo && data[0x4FCE] == 0 && action == 7 && origin.Y == 21 &&
            (origin.X == 16 && BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(0x3D0A)) == 0x722 ||
             origin.X == 15 && BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(0x3D0A)) == 0x73b ||
             origin.X == 14 && BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(0x3D0A)) == 0x754 ||
             origin.X == 13 && BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(0x3D0A)) == 0x76d) &&
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(0x4FCA)) == 0x86e68001 &&
            (origin.X == 16 ? originTile == 0x0a && data[originCell + 1] == 0x22 && data[originCell + 2] == 0 :
                origin.X == 15 ? originTile == 0x11 && data[originCell + 1] == 6 && data[originCell + 2] == 0 :
                    originTile == 0x08 && data[originCell + 1] == 6 && data[originCell + 2] == 0);
        int levelTwoLinkCell = 0x0cf2 + (14 * 64 + 9) * 3;
        bool levelTwoLinkBlockedApproach = levelTwo && action == 1 && origin.X == 9 && origin.Y == 15 &&
            originTile == 1 && data[originCell + 1] == 0 && data[originCell + 2] == 0 &&
            data[levelTwoLinkCell] == 0x14 && data[levelTwoLinkCell + 1] == 0 && data[levelTwoLinkCell + 2] == 0;
        bool levelTwoShadeStoryMove = allowLevelTwoShadeStory && levelTwo && action == 7 && origin.X == 4 && origin.Y == 5 &&
            originTile == 0x0b && data[originCell + 1] == 0x26 && data[originCell + 2] == 0;
        bool levelTwoShadeStoryReturnMove = allowLevelTwoShadeStory && levelTwo && action == 3 && origin.Y == 5 &&
            origin.X is >= 3 and <= 11 && data[0x4e37] == 1 &&
            (origin.X == 3 ? originTile == 0x0b && data[originCell + 1] == 0x27 && data[originCell + 2] != 0 :
             origin.X == 11 ? originTile == 1 && data[originCell + 1] == 2 && data[originCell + 2] == 0 :
                originTile == 0x0b && data[originCell + 1] == 0x26 && data[originCell + 2] == 0);
        bool levelTwoShadeStoryStairMove = allowLevelTwoShadeStory && levelTwo && action == 1 && origin.X == 9 && origin.Y == 15 &&
            originTile == 1 && data[originCell + 1] == 2 && data[originCell + 2] == 0 && data[0x4e37] == 1;
        bool levelTwoShadeApproach = levelTwo && action == 7 && origin.Y == 5 && origin.X is >= 5 and <= 12 &&
            (origin.X >= 11 ? originTile == 1 && data[originCell + 1] is 0 or 2 && data[originCell + 2] == 0 :
                originTile == 0x0b && data[originCell + 1] is 0x26 or 0x2c or 0x2d &&
                data[originCell + 2] == 0);
        bool TownSign(byte tileId, byte index) => levelZero && TownSignTextId(tileId, index, mapObjects) != 0;
        bool TownPile(byte index) => levelZero && index != 0 && mapObjects != null &&
            mapObjects.TryGetValue(index, out var obj) && obj is [0, 0, _, _, 0, 0, 0, 0] && Word(obj, 2) != 0;
        bool leavingKeep = IsKeepGate(data, origin);
        if (!leavingKeep && MarketShop(data, originCell, mapObjects) < 0 && !TownSign(originTile, data[originCell + 2]) && !levelOneStart && !returnedDescentStart && !coldConnectorStep && !repeatedDescentEntry && !levelTwoStart && !levelTwoArchway && !levelTwoReturnEntry && !levelTwoReturnExitStep && !levelTwoCorridor && !levelTwoImportedSouth && !levelTwoImportedOgreRoomEntry && !levelTwoImportedOgreRoomSouth &&
            !levelTwoHallway && !levelTwoEastRoom && !levelTwoEastRoomWestStart && !levelTwoEastRoomWestDue &&
            !levelTwoEastRoomWestWait && !levelTwoEastRoomWestPursuit && !levelTwoEastRoomSouth && !levelTwoEastRoomEast &&
            !levelTwoEastRoomNorthStart && !levelTwoEastRoomNorthWait && !levelTwoEastRoomNorthDue && !levelTwoEastRoomNorthWallStop &&
            !levelTwoEastRoomEastEdge && !levelTwoEastRoomEastWallStop && !levelTwoEastRoomSouthExit && !levelTwoEastRoomSouthWallStop &&
            !levelTwoWakeHallway && !levelTwoOgreApproach && !levelTwoWestRoomSouthEast && !splashRetreat && !levelTwoOgreRetreat && !levelTwoImportedNorthWallStop && !levelTwoWandApproach && !levelTwoWandPursuitContinuation &&
            (!levelTwoLinkBlockedApproach && !levelTwoShadeStoryMove && !levelTwoShadeStoryReturnMove && !levelTwoShadeStoryStairMove && !levelTwoShadeApproach && (data[originCell + 1] != 6 || data[originCell + 2] != 0 && !TownPile(data[originCell + 2]) || originTile is 13 or 16 ||
            !TerrainRules.CanEnter(2, originTile, tileDefinitions[originTile], data[0x411F + originTile], 0))))
            throw new NotSupportedException("C2 movement from blocked or special terrain, or an object event, is not recovered.");

        bool levelTwoNorthMove = levelTwo && action == 1 && origin.X == 12 && origin.Y is >= 5 and <= 24;
        bool levelTwoSouthMove = levelTwoSouthCorridor;
        bool levelTwoImportedSouthMove = levelTwoImportedSouth;
        bool levelTwoOgreNorthMove = levelTwo && action == 1 && origin.X == 3 && origin.Y is >= 10 and <= 15;
        bool levelTwoOgreWestMove = levelTwo && action == 7 && origin.X == 3 && origin.Y == 10;
        bool levelTwoOgreSouthMove = levelTwo && action == 5 && origin.X == 2 && origin.Y is >= 10 and <= 14;
        bool levelTwoHallwayMove = levelTwo && origin.Y == 15 && origin.X is >= 5 and <= 23 && action is (3 or 7);
        bool levelTwoEastRoomMove = levelTwoEastRoom && action == 1;
        bool levelTwoEastRoomWestMove = levelTwoEastRoomWestStart && action == 7;
        bool levelTwoEastRoomWestDueMove = levelTwoEastRoomWestDue && action == 7;
        bool levelTwoEastRoomWestWaitMove = levelTwoEastRoomWestWait && action == 7;
        bool levelTwoEastRoomWestPursuitMove = levelTwoEastRoomWestPursuit && action == 7;
        bool levelTwoEastRoomSouthMove = levelTwoEastRoomSouth;
        bool levelTwoEastRoomEastMove = levelTwoEastRoomEast;
        bool levelTwoEastRoomNorthMove = levelTwoEastRoomNorthStart || levelTwoEastRoomNorthWait || levelTwoEastRoomNorthDue || levelTwoEastRoomNorthWallStop;
        bool levelTwoEastRoomEastEdgeMove = levelTwoEastRoomEastEdge || levelTwoEastRoomEastWallStop;
        bool levelTwoEastRoomSouthExitMove = levelTwoEastRoomSouthExit || levelTwoEastRoomSouthWallStop;
        bool levelTwoImportedNorthWallMove = levelTwoImportedNorthWallStop;
        bool levelTwoWakeWestMove = levelTwo && origin.Y == 15 && action == 7 && origin.X is >= 3 and <= 5;
        bool levelTwoOgreMissEastMove = levelTwo && origin.Y == 15 && origin.X is >= 2 and <= 4 && action == 3;
        bool levelTwoWestRoomEastMove = levelTwo && origin.X == 3 && origin.Y == 14 && action == 3;
        bool levelTwoWestRoomSouthEastMove = levelTwoWestRoomSouthEast;
        if (levelTwo && !levelTwoNorthMove && !levelTwoSouthMove && !levelTwoImportedSouthMove && !levelTwoReturnEntry && !levelTwoImportedOgreRoomEntry && !levelTwoImportedOgreRoomSouth && !levelTwoOgreNorthMove && !levelTwoOgreWestMove && !levelTwoOgreSouthMove &&
            !levelTwoHallwayMove && !levelTwoEastRoomMove && !levelTwoEastRoomWestMove && !levelTwoEastRoomWestDueMove &&
            !levelTwoEastRoomWestWaitMove && !levelTwoEastRoomWestPursuitMove && !levelTwoEastRoomSouthMove && !levelTwoEastRoomEastMove &&
            !levelTwoEastRoomNorthMove && !levelTwoEastRoomEastEdgeMove && !levelTwoEastRoomSouthExitMove &&
            !levelTwoWakeWestMove && !levelTwoOgreMissEastMove && !splashRetreat && !levelTwoWestRoomEastMove && !levelTwoWestRoomSouthEastMove && !levelTwoImportedNorthWallMove && !levelTwoWandApproach && !levelTwoWandPursuitContinuation && !levelTwoLinkBlockedApproach && !levelTwoShadeStoryMove && !levelTwoShadeStoryReturnMove && !levelTwoShadeStoryStairMove && !levelTwoShadeApproach)
            throw new NotSupportedException("C2 level-two movement is recovered only on the captured corridor, hallway, east-room, Huge Ogre and Carrion Creeper routes.");

        MapPosition? destination = levelTwoShadeApproach
            ? new MapPosition((short)(origin.X - 1), origin.Y)
            : MovementRules.GetBoundedDestination(action, origin, (short)width, (short)height, 0)?.Position;
        if (destination is null && repeatedLevelOneReturn) destination = origin;
        if (destination is null || destination.Value == origin && !repeatedLevelOneReturn && !repeatedDescentEntry)
            throw new NotSupportedException("C2 movement at a map boundary is not recovered.");
        int targetCell = Cell(destination.Value);
        byte tile = data[targetCell], flags = data[targetCell + 1], objectIndex = data[targetCell + 2];
        bool levelTwoShadeStoryTile = levelTwoShadeStoryMove && destination.Value.X == 3 && destination.Value.Y == 5 &&
            tile == 0x0b && flags == 0x27 && objectIndex != 0;
        bool levelTwoShadeStoryReturnTile = levelTwoShadeStoryReturnMove && destination.Value.X == origin.X + 1 && destination.Value.Y == 5 &&
            (destination.Value.X is 11 or 12 ? tile == 1 && flags == 2 && objectIndex == 0 :
                tile == 0x0b && flags == 0x26 && objectIndex == 0);
        bool levelTwoShadeStoryStairTile = levelTwoShadeStoryStairMove && destination.Value.X == 9 && destination.Value.Y == 14 &&
            tile == 0x13 && flags == 2 && objectIndex == 0;
        bool levelTwoShadeApproachTile = levelTwoShadeApproach && destination.Value.Y == 5 && destination.Value.X == origin.X - 1 &&
            (destination.Value.X == 11 ? tile == 1 && flags is 0 or 2 && objectIndex == 0 :
             destination.Value.X == 10 ? tile == 0x0b && flags == 0x2f && objectIndex != 0 :
                tile == 0x0b && flags == 0x26 && objectIndex == 0);
        if (levelTwoLinkBlockedApproach && tile == 0x14 && flags == 0 && objectIndex == 0) return false;
        bool keepStory = allowKeepStory && IsKeepGate(data, destination.Value);
        bool connector = allowConnector && destination.Value.X == 20 && destination.Value.Y == 0 && tile == 0x8c && flags == 7 &&
            (objectIndex == 29 || data[0x4FCE] == 1 && objectIndex == 62);
        bool returnedConnector = repeatedDescentEntry || allowReturnedDescent && action == 1 && origin.X == 20 && origin.Y == 1 &&
            destination.Value.X == 20 && destination.Value.Y == 0 && tile == 0x8c && flags == 7 &&
            objectIndex is 64 or 99 or 134 or 169 or 204 or 239;
        bool levelTwoConnector = allowLevelTwoConnector && levelOne && action == 1 && origin.X == 12 && origin.Y == 1 &&
            destination.Value.X == 12 && destination.Value.Y == 0 && tile == 0x8e && flags == 7 &&
            (IsFreshLowerStair(objectIndex) || data[0x4FCE] == 1 && objectIndex == 1 || allowReturnedLevelTwoReentry && objectIndex == 45);
        bool levelTwoArchwayEntry = levelTwo && action == 1 && origin.X == 12 && origin.Y == 24 &&
            destination.Value.X == 12 && destination.Value.Y == 23 && tile == 0x61 && flags == 7 &&
            (HasFreshArchway(data) || importedModeOne && objectIndex == 2 || allowReturnedLevelTwoArchwayEntry && objectIndex == 48);
        bool levelOneReturnEntry = levelOne && data[0x4FCE] == 0 && action == 5 && origin.X == 51 && origin.Y == 38 &&
            destination.Value.X == 51 && destination.Value.Y == 39 && tile == 0x8c && flags == 7 &&
            (objectIndex == 35 || allowRepeatedLevelOneReturn && objectIndex is 70 or 105 or 140 or 175 or 210 or 245) || repeatedLevelOneReturn;
        bool coldStartFloorObjectStep = coldConnectorStep && tile == 0x56 && flags == 6 &&
            (action == 4 && destination.Value.X == 21 && destination.Value.Y == 1 && objectIndex == 63 ||
             action == 6 && destination.Value.X == 19 && destination.Value.Y == 1 && objectIndex == 59);
        bool levelTwoCorridorTile = levelTwo && action == 1 && destination.Value.X == 12 && objectIndex == 0 &&
            ((destination.Value.Y is >= 19 and <= 22 && tile == 0x08 && flags == 6) ||
             (destination.Value.Y == 18 && tile == 0x10 && flags == 6) ||
             (destination.Value.Y is >= 5 and <= 17 && tile == 0x01 && flags is 0 or 2));
        bool levelTwoSouthCorridorTile = levelTwoSouthCorridor && destination.Value.X == 12 &&
            ((destination.Value.Y is >= 6 and <= 17 && tile == 0x01 && flags is 0 or 2 && objectIndex == 0) ||
             (destination.Value.Y == 18 && tile == 0x10 && flags == 6 && objectIndex == 0) ||
             (destination.Value.Y is >= 19 and <= 22 && tile == 0x08 && flags == 6 && objectIndex == 0) ||
             (destination.Value.Y == 23 && tile == 0x61 && flags == 7 && objectIndex == 37));
        bool levelTwoImportedSouthTile = levelTwoImportedSouthMove && destination.Value.X == 12 &&
            destination.Value.Y is >= 6 and <= 15 && tile == 0x01 && flags is 0 or 2 && objectIndex == 0;
        bool levelTwoImportedOgreRoomEntryTile = levelTwoImportedOgreRoomEntry && destination.Value.X == 4 && destination.Value.Y == 10 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoImportedOgreRoomSouthTile = levelTwoImportedOgreRoomSouth && destination.Value.X == 4 && destination.Value.Y is >= 11 and <= 15 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoImportedNorthWallTile = levelTwoImportedNorthWallMove && destination.Value.X == 23 && destination.Value.Y == 8 &&
            tile == 0 && flags == 2 && objectIndex == 0;
        bool levelTwoHallwayTile = levelTwoHallwayMove && destination.Value.Y == 15 && objectIndex == 0 &&
            (((destination.Value.X is 5 or 18) && tile == 0x10 && flags is (0 or 2)) ||
             (destination.Value.X is >= 6 and <= 17 && tile == 0x01 && flags is (0 or 2)) ||
             (destination.Value.X is >= 19 and <= 23 && tile == 0x0a && flags is (0x20 or 0x22)));
        bool levelTwoWandApproachTile = levelTwoWandApproach && destination.Value.X == origin.X + 1 && destination.Value.Y == 21 &&
            tile == (origin.X < 14 ? (byte)0x08 : origin.X == 14 ? (byte)0x10 : (byte)0x0a) &&
            flags == (origin.X < 15 ? (byte)6 : (byte)0x22) && objectIndex == (origin.X == 16 ? (byte)41 : (byte)0);
        bool levelTwoWandPursuitContinuationTile = levelTwoWandPursuitContinuation &&
            (origin.X == 16 ? destination.Value.X == 15 && tile == 0x11 && flags == 6 && objectIndex == 0 :
                destination.Value.X == origin.X - 1 && tile == 0x08 && flags == 6 && objectIndex == 0);
        bool levelTwoEastRoomTile = levelTwoEastRoomMove && destination.Value.X == 23 && (destination.Value.Y is 9 or 10 or 11 or 12 or 13 or 14) &&
            tile == 0x0a && (flags is 0x20 or 0x22) && objectIndex == 0;
        bool levelTwoEastRoomWestTile = levelTwoEastRoomWestMove && destination.Value.X == 22 && destination.Value.Y == 9 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomWestPursuitTile = levelTwoEastRoomWestDueMove && destination.Value.X == 21 && destination.Value.Y == 9 &&
            tile == 0x0a && flags is 0x20 or 0x22 && objectIndex == 0;
        bool levelTwoEastRoomWestWaitTile = levelTwoEastRoomWestWaitMove && destination.Value.X == 20 && destination.Value.Y == 9 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomWestPursuitNextTile = levelTwoEastRoomWestPursuitMove && destination.Value.X == 19 && destination.Value.Y == 9 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomSouthTile = levelTwoEastRoomSouthMove && destination.Value.X == 19 &&
            destination.Value.Y is >= 10 and <= 12 && tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomEastTile = levelTwoEastRoomEastMove && destination.Value.Y == 12 &&
            destination.Value.X is >= 20 and <= 22 && (tile is 0x0a or 0x2e) && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomNorthStartTile = levelTwoEastRoomNorthStart && destination.Value.X == 22 && destination.Value.Y == 11 &&
            tile == 0x2e && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomNorthWaitTile = levelTwoEastRoomNorthWait && destination.Value.X == 22 && destination.Value.Y == 10 &&
            tile == 0x2e && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomNorthDueTile = levelTwoEastRoomNorthDue && destination.Value.X == 22 && destination.Value.Y == 9 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomNorthWallTile = levelTwoEastRoomNorthWallStop && destination.Value.X == 22 && destination.Value.Y == 8 &&
            tile == 0 && flags == 2 && objectIndex == 0;
        bool levelTwoEastRoomEastEdgeTile = levelTwoEastRoomEastEdge && destination.Value.X == 23 && destination.Value.Y == 12 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoEastRoomEastWallTile = levelTwoEastRoomEastWallStop && destination.Value.X == 24 && destination.Value.Y == 12 &&
            tile == 0 && flags == 2 && objectIndex == 0;
        bool levelTwoEastRoomSouthExitTile = levelTwoEastRoomSouthExitMove && destination.Value.X == 23 &&
            destination.Value.Y is >= 13 and <= 15 && tile == 0x0a && flags is 0x20 or 0x22 && objectIndex == 0;
        bool levelTwoEastRoomSouthWallTile = levelTwoEastRoomSouthWallStop && destination.Value.X == 23 && destination.Value.Y == 16 &&
            tile == 0 && flags == 2 && objectIndex == 0;
        bool levelTwoHallwayRepeatSlowTile = levelTwoHallwayMove && action == 3 && origin.X == 17 &&
            destination.Value.X == 18 && destination.Value.Y == 15 && tile == 0x11 && flags == 2 && objectIndex == 0;
        bool levelTwoImportedWestSlowTile = importedModeOne && levelTwoHallwayMove && action == 7 && origin.X == 6 &&
            destination.Value.X == 5 && destination.Value.Y == 15 && tile == 0x11 && flags == 2 && objectIndex == 0;
        bool levelTwoHallwayReturnTile = levelTwoHallwayMove && action == 7 && origin.X == 19 && destination.Value.X == 18 &&
            destination.Value.Y == 15 && tile == 0x11 && flags == 2 && objectIndex == 0;
        bool levelTwoWakeWestTile = levelTwoWakeWestMove && destination.Value.Y == 15 && destination.Value.X is >= 2 and <= 4 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoOgreMissEastTile = levelTwoOgreMissEastMove && destination.Value.Y == 15 && objectIndex == 0 &&
            ((destination.Value.X is 3 or 4 && tile == 0x0a && flags == 0x22) ||
             (destination.Value.X == 5 && tile == 0x11 && flags == 2));
        if (splashRetreat && tile == 0 && flags == 2 && objectIndex == 0) return false;
        bool splashRetreatTile = splashRetreat && tile == 0x0a && flags == data[originCell + 1] && objectIndex == 0;
        bool levelTwoOgreApproachTile = levelTwoOgreNorthMove && destination.Value.X == 3 &&
            destination.Value.Y is >= 10 and <= 14 && tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoOgreSideTile = (levelTwoOgreWestMove && destination.Value.X == 2 && destination.Value.Y == 10 ||
            levelTwoOgreSouthMove && destination.Value.X == 2 && destination.Value.Y is >= 11 and <= 15) &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoOgreWallStop = levelTwoOgreNorthMove && origin.Y == 10 && destination.Value.X == 3 &&
            destination.Value.Y == 9 && tile == 0 && flags == 2 && objectIndex == 0;
        bool levelTwoWestRoomEastTile = levelTwoWestRoomEastMove && destination.Value.X == 4 && destination.Value.Y == 14 &&
            tile == 0x0a && flags == 0x22 && objectIndex == 0;
        bool levelTwoWestRoomSouthEastTile = levelTwoWestRoomSouthEastMove && destination.Value.X == 5 && destination.Value.Y == 15 &&
            tile == 0x11 && flags == 2 && objectIndex == 0;
        bool levelTwoWallStop = levelTwo && action == 1 && origin.X == 12 && origin.Y == 5 &&
            destination.Value.X == 12 && destination.Value.Y == 4 && tile == 0 && flags == 2 && objectIndex == 0;
        bool levelTwoHallwayWallStop = levelTwo && action == 3 && origin.X == 23 && origin.Y == 15 &&
            destination.Value.X == 24 && destination.Value.Y == 15 && tile == 0 && flags == 2 && objectIndex == 0;
        bool market = MarketShop(data, targetCell, mapObjects) >= 0;
        bool townSign = TownSign(tile, objectIndex);
        if (objectIndex != 0 && !TownPile(objectIndex) && !market && !townSign && !coldStartFloorObjectStep && !keepStory && !connector && !returnedConnector && !levelTwoConnector && !levelTwoArchwayEntry && !levelTwoReturnEntry && !levelTwoSouthCorridorTile && !levelOneReturnEntry && !levelTwoWandApproachTile && !levelTwoWandPursuitContinuationTile && !levelTwoShadeStoryTile && !levelTwoShadeApproachTile)
            throw new NotSupportedException("C2 tile-object interactions are not recovered.");
        // Other object events, type16 mutation, and type13 pages are not recovered.
        if (!market && !keepStory && !levelTwoShadeStoryTile && !levelTwoShadeStoryReturnTile && !levelTwoShadeStoryStairTile && !levelTwoShadeApproachTile && !connector && !returnedConnector && !levelTwoConnector && !levelTwoArchwayEntry && !levelTwoReturnEntry && !levelTwoSouthCorridorTile && !levelOneReturnEntry && !levelTwoCorridorTile && !levelTwoImportedSouthTile && !levelTwoImportedOgreRoomEntryTile && !levelTwoImportedOgreRoomSouthTile && !levelTwoHallwayTile && !levelTwoEastRoomTile && !levelTwoEastRoomWestTile && !levelTwoEastRoomWestPursuitTile && !levelTwoEastRoomWestWaitTile && !levelTwoEastRoomWestPursuitNextTile && !levelTwoEastRoomSouthTile && !levelTwoEastRoomEastTile && !levelTwoEastRoomNorthStartTile && !levelTwoEastRoomNorthWaitTile && !levelTwoEastRoomNorthDueTile && !levelTwoEastRoomNorthWallTile && !levelTwoEastRoomEastEdgeTile && !levelTwoEastRoomEastWallTile && !levelTwoEastRoomSouthExitTile && !levelTwoEastRoomSouthWallTile && !levelTwoHallwayReturnTile && !levelTwoHallwayRepeatSlowTile && !levelTwoImportedWestSlowTile &&
            !levelTwoWakeWestTile && !levelTwoOgreMissEastTile && !splashRetreatTile && !levelTwoOgreApproachTile && !levelTwoWandApproachTile && !levelTwoWandPursuitContinuationTile && !levelTwoWestRoomEastTile && !levelTwoWestRoomSouthEastTile && !levelTwoOgreSideTile &&
            !levelTwoOgreWallStop && !levelTwoWallStop && !levelTwoHallwayWallStop && !levelTwoImportedNorthWallTile &&
            (tile is 13 or 16 || flags != 6))
            throw new NotSupportedException($"C2 movement to tile 0x{tile:x2} with flags 0x{flags:x2} at ({destination.Value.X},{destination.Value.Y}) is not recovered.");
        if (levelTwoOgreWallStop || levelTwoHallwayWallStop || levelTwoEastRoomNorthWallTile || levelTwoEastRoomEastWallTile || levelTwoEastRoomSouthWallTile || levelTwoImportedNorthWallTile) return false;
        if (!keepStory && !levelTwoShadeStoryTile && !connector && !returnedConnector && !levelTwoConnector && !levelTwoArchwayEntry && !levelTwoReturnEntry && !levelTwoSouthCorridorTile && !levelOneReturnEntry && !levelTwoCorridorTile && !levelTwoImportedSouthTile && !levelTwoImportedOgreRoomEntryTile && !levelTwoImportedOgreRoomSouthTile && !levelTwoHallwayTile && !levelTwoEastRoomTile && !levelTwoEastRoomWestTile && !levelTwoEastRoomWestPursuitTile && !levelTwoEastRoomWestWaitTile && !levelTwoEastRoomWestPursuitNextTile && !levelTwoEastRoomSouthTile && !levelTwoEastRoomEastTile && !levelTwoEastRoomNorthStartTile && !levelTwoEastRoomNorthWaitTile && !levelTwoEastRoomNorthDueTile && !levelTwoEastRoomNorthWallTile && !levelTwoEastRoomEastEdgeTile && !levelTwoEastRoomEastWallTile && !levelTwoEastRoomSouthExitTile && !levelTwoEastRoomSouthWallTile && !levelTwoHallwayReturnTile && !levelTwoHallwayRepeatSlowTile && !levelTwoImportedWestSlowTile &&
            !levelTwoWakeWestTile && !levelTwoOgreMissEastTile && !splashRetreatTile && !levelTwoOgreApproachTile && !levelTwoWandApproachTile && !levelTwoWandPursuitContinuationTile && !levelTwoWestRoomEastTile && !levelTwoWestRoomSouthEastTile && !levelTwoOgreSideTile &&
            !market && !townSign && !coldStartFloorObjectStep && !levelTwoShadeApproachTile && !levelTwoShadeStoryReturnTile && !levelTwoShadeStoryStairTile && !TerrainRules.CanEnter(2, tile, tileDefinitions[tile], data[0x411F + tile], objectIndex)) return false;

        ushort actionTime = levelTwo && (action != 5 || importedModeOne) && (destination.Value.Y == 18 || tile == 0x10) ? (ushort)100 : (ushort)50;
        ushort elapsed = ActionCostRules.ScaleRatio(
            ActionCostRules.ScalePercent(actionTime, Word(data, 0x4E1E)), Word(data, 0x4E1C), Word(data, 0x4E1A));
        AdvanceCalendar(data, elapsed, allowKnownDayEffectTick, dayEffectExpired, runeBlockedByHelm,
            advancePlayerExpiry: advancePlayerExpiry, advanceTimedEffects: advanceTimedEffects,
            // Monthly creature healing has no recipients in the empty return town.
            advanceMonth: levelZero && Word(data, 0x3dc0) != 0 && Word(data, 0x4fd2) == 0 ? static () => { } : null);
        beforePlayerPositionUpdate?.Invoke();

        if (elapsed != 0) data[0x4E2E] = 0;
        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)destination.Value.Y); data[0x4E23] = checked((byte)destination.Value.X);
        if (levelTwo && (destination.Value.Y == 18 || (levelTwoHallwayTile || levelTwoOgreMissEastTile || levelTwoWandApproachTile) && tile == 0x10)) data[targetCell] = 0x11;
        if (levelTwo)
        {
            int radius = Word(data, 0x4E26);
            for (int y = Math.Max(0, destination.Value.Y - radius); y <= Math.Min(height - 1, destination.Value.Y + radius); y++)
            for (int x = Math.Max(0, destination.Value.X - radius); x <= Math.Min(width - 1, destination.Value.X + radius); x++)
                data[Cell(new((byte)x, (byte)y)) + 1] |= 2;
        }
        return true;
    }

    internal static void AdvanceCalendar(Span<byte> data, ushort elapsed, bool allowKnownDayEffectTick = false,
        Action<string>? dayEffectExpired = null, bool runeBlockedByHelm = false, Action<ushort>? advancePlayerExpiry = null,
        Action<ushort>? advanceDayList = null, Action? advanceMonth = null, Action<ushort>? advanceTimedEffects = null, Action? advanceYear = null,
        bool handlesHourlyEffects = false)
    {
        uint clock = BinaryPrimitives.ReadUInt32LittleEndian(data[0x3D0A..]);
        if (uint.MaxValue - clock < elapsed) throw new NotSupportedException("C2 movement clock rollover is not recovered.");

        ushort level = Word(data, 0x0096);
        int units = data[0x4D5E] + elapsed;
        int tens = data[0x4D5D] + units / 10;
        int hours = data[0x4D5C] + tens / 5;
        int days = hours / 12;
        int day = data[0x4D5B] + days;
        int monthCarry = day / 10;
        int month = data[0x4D5A] + monthCarry;
        int years = month / 6;
        if (data[0x4D5E] > 9 || data[0x4D5D] > 4 || data[0x4D5C] > 11 || data[0x4D59] >= 24 || data[0x4D5A] >= 6 ||
            data[0x4D5B] > 9 || years != 0 && advanceYear is null || monthCarry != 0 && advanceMonth is null)
            throw new NotSupportedException("C2 movement into a later calendar month is not recovered.");
        ushort remainingEffect = Word(data, 0x4F1E);
        ushort effectType = Word(data, 0x4F20);
        int counterOffset = effectType == 62 ? 0x4A34 : effectType == 93 ? 0x4A48 :
            effectType is >= 35 and <= 39 ? 0x4A1E + (effectType - 35) * 2 : -1;
        bool shieldCallback = effectType == 3 && Word(data, 0x4F22) == 0xFFFA &&
            Word(data, 0x4F24) == 0 && Word(data, 0x4F26) == 0 && Word(data, 0x4E14) == 6;
        bool fastnessCallback = effectType == 64 && Word(data, 0x4F22) == 0xFFCE &&
            Word(data, 0x4F24) == 0 && Word(data, 0x4F26) == 0;
        bool capturedLevelSevenBaseRoomEffect = level == 7 && days == 1 &&
            data.Slice(0x4EE6, 10).SequenceEqual(new byte[] { 1, 0, 0x90, 0, 0, 0, 0, 0, 0, 0 });
        bool runeCallback = effectType == 127 && Word(data, 0x4F22) == 0 &&
            Word(data, 0x4F24) == 0 && Word(data, 0x4F26) == 0;
        if (runeCallback && remainingEffect != 0 && level > 2 && !runeBlockedByHelm && advancePlayerExpiry is null)
            throw new NotSupportedException("C2 Rune of Return expiry is recovered only on levels zero through two.");
        bool singleKnownDayEffect = advancePlayerExpiry is null && remainingEffect != 0 && Word(data, 0x4DEC) == 0 &&
            (fastnessCallback || allowKnownDayEffectTick &&
             (shieldCallback || runeCallback || counterOffset >= 0 && Word(data, 0x4F22) == 0xFFFF &&
              Word(data, 0x4F24) == 0 && Word(data, 0x4F26) == 0 && Word(data, counterOffset) == 1));
        if (days != 0 && runeCallback && remainingEffect != 0 && dayEffectExpired is null)
            throw new NotSupportedException("C2 Rune of Return expiry requires its level-transition handler.");
        if (days >= remainingEffect && fastnessCallback && remainingEffect != 0 && dayEffectExpired is null)
            throw new NotSupportedException("C2 Slow expiry requires the player-effect message continuation.");
        if (days != 0 &&
            (Word(data, 0x040C) != 0 && advanceTimedEffects is null || Word(data, 0x040E) != 0 && !handlesHourlyEffects ||
             Word(data, 0x4EE6) != 0 && !capturedLevelSevenBaseRoomEffect && advanceDayList is null ||
             advancePlayerExpiry is null && (Word(data, 0x4DEC) != 0 || remainingEffect != 0 && !singleKnownDayEffect) || Word(data, 0x425A) != 0))
            throw new NotSupportedException("C2 movement day rollover with active time effects or level spawning is not recovered.");

        bool expiredDayEffect = days >= remainingEffect && singleKnownDayEffect;

        if (elapsed != 0) data[0x4E2E] = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x3D0A..], clock + elapsed);
        if (days != 0)
        {
            advancePlayerExpiry?.Invoke(checked((ushort)days));
            // A lethal scheduled attack ends the turn before poison, regeneration and date changes.
            if (advancePlayerExpiry is not null && data[0x4fce] == 4) return;
            advanceTimedEffects?.Invoke(checked((ushort)days));
            if (capturedLevelSevenBaseRoomEffect) BinaryPrimitives.WriteUInt16LittleEndian(data[0x4EE6..], 0);
            else advanceDayList?.Invoke(checked((ushort)days));
            if (singleKnownDayEffect)
            {
                if (expiredDayEffect)
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(data[0x4F1E..], 0);
                    if (counterOffset >= 0) BinaryPrimitives.WriteUInt16LittleEndian(data[counterOffset..], 0);
                    if (shieldCallback) BinaryPrimitives.WriteUInt16LittleEndian(data[0x4E14..], 0);
                    if (fastnessCallback)
                    {
                        short delta = BinaryPrimitives.ReadInt16LittleEndian(data[0x4F22..]);
                        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4E1C..], unchecked((ushort)(Word(data, 0x4E1C) + delta)));
                    }
                    if (runeCallback)
                    {
                        BinaryPrimitives.WriteUInt16LittleEndian(data[0x0410..], 0);
                        if (!runeBlockedByHelm) BinaryPrimitives.WriteUInt16LittleEndian(data[0x023E..], 0);
                    }
                }
                else BinaryPrimitives.WriteUInt16LittleEndian(data[0x4F1E..], (ushort)(remainingEffect - days));
            }
            data[0x4D5B] = checked((byte)(day % 10));
            int health = SignedWord(data, 0x4E02), maxHealth = SignedWord(data, 0x4E04);
            if (health < maxHealth)
                BinaryPrimitives.WriteInt16LittleEndian(data[0x4E02..], checked((short)Math.Min(health + days, maxHealth)));
            if (expiredDayEffect) dayEffectExpired?.Invoke(effectType switch
            {
                3 => EpisodeTwoItemUseRules.ShieldExpiredMessage,
                64 => EpisodeTwoItemUseRules.SlowExpiredMessage,
                62 => EpisodeTwoItemUseRules.LevitationExpiredMessage,
                35 => EpisodeTwoItemUseRules.FireResistanceExpiredMessage,
                36 => EpisodeTwoItemUseRules.ColdResistanceExpiredMessage,
                37 => EpisodeTwoItemUseRules.LightningResistanceExpiredMessage,
                38 => EpisodeTwoItemUseRules.AcidResistanceExpiredMessage,
                39 => EpisodeTwoItemUseRules.FearResistanceExpiredMessage,
                127 => runeBlockedByHelm ? EpisodeTwoItemUseRules.RuneOfReturnHelmMessage : EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
                _ => EpisodeTwoItemUseRules.DetectMonstersExpiredMessage
            });
        }
        if (monthCarry != 0)
        {
            advanceMonth!();
            data[0x4D5A] = (byte)(month % 6);
            if (years != 0)
            {
                advanceYear!();
                int year = data[0x4D59] + years;
                data[0x4D59] = (byte)(year % 24);
                data[0x4D58] = unchecked((byte)(data[0x4D58] + year / 24));
            }
        }
        data[0x4D5E] = (byte)(units % 10);
        data[0x4D5D] = (byte)(tens % 5);
        data[0x4D5C] = (byte)(hours % 12);
    }

    static int Cell(MapPosition position) => 0x0CF2 + (position.Y * 64 + position.X) * 3;
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static short SignedWord(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16LittleEndian(data[offset..]);
}
