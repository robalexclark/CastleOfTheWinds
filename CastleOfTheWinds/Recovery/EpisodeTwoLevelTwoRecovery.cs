using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoLevelTwoRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string LevelOneMapHash = "93d91fc5efcdd90b1f76ad9f7014268ef597877ab378da1141fe79df7b67a3bf";
    static readonly byte[] ItemDescriptors = [0x07, 0x05, 0x01, 0x0e, 0x01, 0x03, 0x05, 0x00, 0x15, 0x11];
    static readonly byte[] CreatureDescriptors = [0x02, 0x13, 0x0d, 0x01, 0x01, 0x0d, 0x16, 0x12, 0x0a, 0x5f, 0x0b, 0x15];
    static readonly uint[] WestReturnClocks = [0xba0, 0xbb9, 0xbd2, 0xbeb, 0xc04, 0xc1d, 0xc36, 0xc4f, 0xc68, 0xc81, 0xc9a, 0xcb3, 0xccc, 0xce5, 0xcfe, 0xd17, 0xd30, 0xd49, 0xd7b, 0xd94, 0xdad];
    static readonly (byte X, byte Y, byte Heading, byte TargetX, byte TargetY, uint Clock)[] WestReturnCreeper =
    [
        (23, 14, 3, 23, 15, 0xbb9), (23, 14, 3, 22, 15, 0xbb9),
        (22, 15, 5, 21, 15, 0xbeb), (22, 15, 5, 20, 15, 0xbeb),
        (21, 15, 6, 19, 15, 0xc1d), (21, 15, 6, 18, 15, 0xc1d),
        (20, 15, 6, 18, 15, 0xc4f), (20, 15, 6, 18, 15, 0xc4f),
        (19, 15, 6, 18, 15, 0xc81), (19, 15, 6, 18, 15, 0xc81),
        (18, 15, 6, 18, 0xff, 0xcb3), (18, 15, 6, 18, 0xff, 0xcb3),
        (17, 15, 6, 18, 0xff, 0xce5), (17, 15, 6, 18, 0xff, 0xce5),
        (16, 15, 6, 18, 0xff, 0xd17), (16, 15, 6, 18, 0xff, 0xd17),
        (15, 15, 6, 18, 0xff, 0xd49), (15, 15, 6, 18, 0xff, 0xd49),
        (14, 15, 6, 18, 0xff, 0xd7b), (13, 15, 6, 18, 0xff, 0xdad),
    ];
    static readonly (uint PlayerClock, byte X, byte Y, uint OgreClock, byte Heading)[] ImportedModeOneOgrePursuit =
    [
        (0xdf7, 4, 14, 0xe2e, 3), (0xe42, 5, 15, 0xe75, 3),
        (0xe8d, 6, 15, 0xebc, 2), (0xebf, 7, 15, 0xf03, 2),
        (0xf0a, 8, 15, 0xf4a, 2), (0xf55, 9, 15, 0xf91, 2),
        (0xfa0, 10, 15, 0xfd8, 2), (0xfeb, 11, 15, 0x101f, 2),
        (0x1036, 12, 15, 0x1066, 2), (0x1068, 13, 15, 0x10ad, 2),
    ];
    static readonly uint[] ImportedModeOneNorthRandomInput =
        [0xf18af3aa, 0x6e4ec123, 0x16027008, 0x2fac1e69, 0x08c8af16, 0xe8ae529f, 0xe8ae529f];
    static readonly uint[] ImportedModeOneNorthRandomOutput =
        [0x6e4ec123, 0x16027008, 0x2fac1e69, 0x08c8af16, 0xe8ae529f, 0xe8ae529f];
    static readonly string[] ReturnedNorthCorridorMapHashes =
    [
        "882a6ab66d109fb6df07d3456336741e87bdf254df61d24a188c35f1c0c126cf",
        "a78d7b49244f56d94308d82419a1a9edc726db1fac5bdf75c6882fb95d9e5b63",
        "d6ebcfef87546bb4135fa06532b1c7b8bc59e0087148942edcacd7062f9427c3",
        "76cf389341ce1a3d5b0af3f4c373433feff7cc6925b2c2ea8c8dc014f51a7885",
        "a99f7070f2a92b5e9db6a7d83b83a8a74975809d773b0e4583be56067c71a11c",
        "31662473de22fb5dd9465fb7e5e0931698fb7381946bbdb845a8c6365338cc82",
        "dc3f93f18a17d0afc750ba4cae5d634a7bb90c3ac6c8f448beb46eab98e46ed4",
        "be76c3d1b382d4dab5c4b40030b2f8d22ba23a2a80f5a7da526d6394640796ed",
        "09c90464cef00c35e29bfbfb0a90bbbedd7b827067f84fe5deb770a4552ed6e5",
        "23bec8904aa676af2452b294b28b85b3fc2f1f2652c37de0ef4505d9900657a6",
        "821547c6c7123e0b1996d78f5180de8fb56565714bf432b1fb33c70b06fe9717",
        "380a5743aa3379fadc1cf9c1f9d5c2f6cbe00553e5948f39321f06aaacbd34cb",
        "c05aac11cfc97e595fe84b9857610bc5d76b71c4f8bc196da37c433773691e28",
        "24bf89ac5fd234c19fbef6f765017f063dd286420b1ec2f66bafc3e70eb763a5",
    ];

    // shortcut: only captured species19 wake/attack/pursuit and east-room species95 states, expand when other C2 turns have native fixtures.
    public static bool IsReturnedLevelTwoArchwayEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        int archway = Cell(12, 23);
        return action == 1 && Word(data, 0x0096) == 2 && data[0x4FCE] == 0 &&
            world.Width == 25 && world.Height == 25 && world.MapObjects.Count == 52 && world.ObjectHandles.Count == 52 &&
            data[0x4E23] == 12 && data[0x4E22] == 24 && Read32(data, 0x3D0A) == 0xd17 &&
            Read32(data, 0x4FCA) == 0xff8a6f42 && data[archway] == 0x61 && data[archway + 1] == 7 &&
            data[archway + 2] == 48 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) ==
                "4435129b9c574b343a0eaba00a44f3d8648ad6e30ea0d31c76aaf12941295a4b";
    }

    public static bool IsReturnedLevelTwoCorridorStep(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        int archway = Cell(12, 23);
        return action == 1 && Word(data, 0x0096) == 2 && data[0x4FCE] == 0 &&
            world.Width == 25 && world.Height == 25 && world.MapObjects.Count == 52 && world.ObjectHandles.Count == 52 &&
            data[0x4E23] == 12 && data[0x4E22] == 23 && data[0x4E24] == 24 && data[0x4E25] == 12 &&
            Read32(data, 0x3D0A) == 0xd30 && Read32(data, 0x4FCA) == 0xff8a6f42 &&
            data[archway] == 0x61 && data[archway + 1] == 7 && data[archway + 2] == 48 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) ==
                "4435129b9c574b343a0eaba00a44f3d8648ad6e30ea0d31c76aaf12941295a4b";
    }

    public static byte[][] RequireSupportedMovementActors(NeImage image, RecoveredEpisodeTwoStartWorld world, ushort action,
        bool importedPartOne = false)
    {
        byte[] data = world.Player.Data;
        uint clock = Read32(data, 0x3D0A);
        uint random = Read32(data, 0x4FCA);
        if (image.Sha256 == SourceHash && !importedPartOne && Word(data, 0x0096) == 2 && random == 0x478b4167 &&
            (clock, data[0x4E23], data[0x4E22], action) is (0x68c, 2, 13, 2 or 3 or 4) or
                (0x6a5, 3, >= 12 and <= 14, >= 1 and <= 6 or 8) or
                (0x6be, >= 2 and <= 4, >= 11 and <= 15, >= 1 and <= 8) or
                (0x6d7, >= 1 and <= 4, >= 10 and <= 15, >= 1 and <= 8))
            return RequireFreshLevelTwoActors(world, clock, splash: true);
        if (image.Sha256 == SourceHash && Word(data, 0x0096) == 2 && data[0x4FCE] == 0 && action == 7 &&
            (data[0x4E23], data[0x4E22], clock, random) is (16, 21, 0x722, 0x86e68001) or (15, 21, 0x73b, 0x86e68001) or (14, 21, 0x754, 0x86e68001) or (13, 21, 0x76d, 0x86e68001))
            return RequireFreshWandRatManPursuitActors(world, clock);
        if (Word(data, 0x0096) == 2 && data[0x4FCE] == 0 && data[0x4E23] == 15 && data[0x4E22] == 21 && action == 3 && random != 0x22dc176b)
        {
            if (IsFreshWandRatManPursuitStart(image, data, action, clock, random))
                return RequireFreshLevelTwoActors(world, clock);
            throw new NotSupportedException("C2 Rat-Man pursuit requires its captured seeded source state and sleeping actors.");
        }
        if (data[0x4E23] == 16 && data[0x4E22] == 21 && action == 3)
        {
            if (IsFreshWandRatManApproach(image, world, action, clock, random))
                return RequireFreshLevelTwoActors(world, clock);
            throw new NotSupportedException("C2 Rat-Man approach requires the captured wake RNG, clock and sleeping actor state.");
        }
        if (TryReadClockOnlyDefaultActors(image, world, out byte[][] clockOnlyActors)) return clockOnlyActors;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        bool returnedNorthCorridor = image.Sha256 == SourceHash && action == 1 && Word(data, 0x0096) == 2 &&
            data[0x4FCE] == 0 && data[0x4E23] == 12 && data[0x4E22] is >= 5 and <= 24 &&
            clock == 0xd17u + (uint)(24 - data[0x4E22]) * 25u + (data[0x4E22] <= 18 ? 25u : 0u) && random == 0xff8a6f42u &&
            world.Width == 25 && world.Height == 25 && world.MapObjects.Count == 52 && world.ObjectHandles.Count == 52 &&
            mapHash == (data[0x4E22] >= 19 ?
                "4435129b9c574b343a0eaba00a44f3d8648ad6e30ea0d31c76aaf12941295a4b" :
                ReturnedNorthCorridorMapHashes[data[0x4E22] - 5]);
        if (returnedNorthCorridor)
        {
            ushort returnedListHandle = Word(data, 0x4FD2);
            if (world.MapObjects.Count != 52 || !world.Player.Items.TryGetValue(returnedListHandle, out byte[]? returnedList) ||
                returnedList.Length != 18 || Word(returnedList, 0) != 6 || Word(returnedList, 2) != 7)
                throw new NotSupportedException("C2 re-entered level-two movement requires the captured six-creature scheduler list.");
            ReadOnlySpan<byte> returnedSpecies = [19, 13, 95, 19, 13, 95];
            ReadOnlySpan<byte> returnedXs = [1, 18, 21, 1, 18, 21], returnedYs = [13, 22, 11, 13, 22, 11];
            byte[][] returnedActors = new byte[6][];
            for (int i = 0; i < returnedActors.Length; i++)
            {
                if (!world.Player.Items.TryGetValue(Word(returnedList, 4 + i * 2), out byte[]? actor) || actor.Length != 38 ||
                    actor[1] != returnedSpecies[i] || actor[10] != 0x0e || actor[22] != returnedYs[i] || actor[23] != returnedXs[i] ||
                    Read32(actor, 14) != clock)
                    throw new NotSupportedException("C2 re-entered level-two creatures differ from the captured sleeping roster.");
                returnedActors[i] = actor;
            }
            return returnedActors;
        }
        if (importedPartOne && data[0x4FCE] == 1 && IsImportedModeOneEncounterStep(data, action, clock, random))
            return RequireImportedModeOneMovementActors(image, world, clock);
        int westReturnIndex = 23 - data[0x4E23];
        bool westReturn = action == 7 && data[0x4E22] == 15 && westReturnIndex is >= 0 and < 20 &&
            clock == WestReturnClocks[westReturnIndex] && random == (westReturnIndex == 19 ? 0x68a99345u : 0x80693c54u);
        bool westHallwayApproach = (data[0x4E23], data[0x4E22], action, clock, random) == (3, 15, 7, 0xdadu, 0xff8a6f42u);
        bool westRoomNorth = (data[0x4E23], data[0x4E22], action, clock, random) == (3, 15, 1, 0xdadu, 0xff8a6f42u);
        bool westRoomEastStep = (data[0x4E23], data[0x4E22], action, clock, random) == (3, 14, 3, 0xdc6u, 0xff8a6f42u);
        bool westRoomSouthEastStep = (data[0x4E23], data[0x4E22], action, clock, random) == (4, 14, 4, 0xddfu, 0xff8a6f42u);
        bool northEastFirst = (data[0x4E23], data[0x4E22], action, clock, random) == (5, 15, 3, 0xdf8u, 0xff8a6f42u);
        bool northEastSecond = (data[0x4E23], data[0x4E22], action, clock, random) == (6, 15, 3, 0xe11u, 0xff8a6f42u);
        bool northEastThird = (data[0x4E23], data[0x4E22], action, clock, random) == (7, 15, 3, 0xe2au, 0xff8a6f42u);
        bool northEastAttack = (data[0x4E23], data[0x4E22], action, clock, random) == (8, 15, 3, 0xe43u, 0xff8a6f42u);
        bool westHallwayMelee = (data[0x4E23], data[0x4E22], action, clock, random) == (2, 15, 1, 0xdc6u, 0xff8a6f42u);
        bool corridor = action == 1 && data[0x4E23] == 12 && data[0x4E22] is >= 5 and <= 24;
        bool hallway = data[0x4E22] == 15 && data[0x4E23] is >= 5 and <= 23 && action is 3 or 7;
        bool importedModeOneHallway = data[0x4FCE] == 1 && data[0x4E22] == 15 && data[0x4E23] is >= 5 and <= 18 &&
            action is 3 or 7 && (action == 3 ? data[0x4E23] < 18 : data[0x4E23] > 5);
        bool importedModeOneMovement = importedPartOne && data[0x4FCE] == 1 && random == 0x22dc176b &&
            (corridor || importedModeOneHallway);
        bool easternRoomApproach = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 15, 1, 0x880u, 0x22dc176bu);
        bool easternRoomWake = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 14, 1, 0x899u, 0x2eda2fb0u);
        bool easternRoomQuiet = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 13, 1, 0x8b2u, 0xc8d41ff1u);
        bool easternRoomAttack = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 12, 1, 0x8cbu, 0xc8d41ff1u);
        bool creeperPlayerMeleeCandidate = ((data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 12, 7, 0x8cbu, 0xc8d41ff1u) || (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 12, 7, 0x8cbu, 1u)) && data[Cell(22, 12) + 2] == 44;
        bool southCorridorReturn = action == 5 && data[0x4E23] == 12 && data[0x4E22] is >= 5 and <= 22 &&
            random == 0x22dc176b && clock == 0xb0au + (uint)(data[0x4E22] - 5) * 25;
        bool levelTwoExitReturn = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (12, 23, 5, 0xcccu, 0x22dc176bu);
        bool easternRoomCooldown = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 11, 1, 0x8e4u, 0x80693c54u);
        bool easternRoomPursuit = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 10, 1, 0x8fdu, 0x80693c54u);
        bool easternRoomWestStart = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 9, 7, 0x916u, 0x80693c54u);
        bool easternRoomWestDue = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 9, 7, 0x92fu, 0x80693c54u);
        bool easternRoomWestWait = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (21, 9, 7, 0x948u, 0x80693c54u);
        bool easternRoomWestPursuitNext = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (20, 9, 7, 0x961u, 0x80693c54u);
        bool easternRoomSouthStart = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 9, 5, 0x97au, 0x80693c54u);
        bool easternRoomSouthPursuit = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 10, 5, 0x993u, 0x80693c54u);
        bool easternRoomSouthWait = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 11, 5, 0x9acu, 0x80693c54u);
        bool easternRoomEastStart = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 12, 3, 0x9c5u, 0x80693c54u);
        bool easternRoomEastWait = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (20, 12, 3, 0x9deu, 0x80693c54u);
        bool easternRoomEastPursuitNext = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (21, 12, 3, 0x9f7u, 0x80693c54u);
        bool easternRoomNorthStart = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 12, 1, 0xa10u, 0x80693c54u);
        bool easternRoomNorthWait = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 11, 1, 0xa29u, 0x80693c54u);
        bool easternRoomNorthTargetRefresh = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 10, 1, 0xa42u, 0x80693c54u);
        bool easternRoomNorthWallStop = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 9, 1, 0xa5bu, 0x80693c54u);
        bool easternRoomWestAfterWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 9, 7, 0xa5bu, 0x80693c54u);
        bool easternRoomSouthWaitAfterWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 9, 5, 0xaa6u, 0x80693c54u);
        bool easternRoomSouthPursuitAfterWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 10, 5, 0xabfu, 0x80693c54u);
        bool easternRoomWestWaitAfterWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (21, 9, 7, 0xa74u, 0x80693c54u);
        bool easternRoomWestPursuitAfterWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (20, 9, 7, 0xa8du, 0x80693c54u);
        bool easternRoomSouthBoundaryWait = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 11, 5, 0xad8u, 0x80693c54u);
        bool easternRoomEastPursuitAfterSouth = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (19, 12, 3, 0xaf1u, 0x80693c54u);
        bool easternRoomEastBoundaryWaitAfterSouth = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (20, 12, 3, 0xb0au, 0x80693c54u);
        bool easternRoomEastPursuitAgainAfterSouth = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (21, 12, 3, 0xb23u, 0x80693c54u);
        bool easternRoomEastEdge = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (22, 12, 3, 0xb3cu, 0x80693c54u);
        bool easternRoomEastWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 12, 3, 0xb55u, 0x80693c54u);
        bool easternRoomSouthExitStart = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 12, 5, 0xb55u, 0x80693c54u);
        bool easternRoomSouthExitWait = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 13, 5, 0xb6eu, 0x80693c54u);
        bool easternRoomSouthExitPursuit = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 14, 5, 0xb87u, 0x80693c54u);
        bool easternRoomSouthWall = (data[0x4E23], data[0x4E22], action, clock, random) ==
            (23, 15, 5, 0xba0u, 0x80693c54u);
        bool easternRoomSouthContinuation = easternRoomSouthExitWait || easternRoomSouthExitPursuit || easternRoomSouthWall;
        bool playerMeleeCandidate = data[0x4E23] == 14 && data[0x4E22] == 15 && action == 7 && data[Cell(13, 15) + 2] == 42;
        bool postMeleeWestwardBump = data[0x4E23] == 19 && data[0x4E22] == 15 && action == 7 && clock == 0xddf &&
            random is 1 or 0x16027008;
        bool postMeleeWestwardRepeat = data[0x4E23] == 19 && data[0x4E22] == 15 && action == 7 &&
            clock == 0xe11 && random == 0xe723057a;
        bool postMeleeWestwardDue = data[0x4E23] == 19 && data[0x4E22] == 15 && action == 7 &&
            clock == 0xe43 && random == 0x63132a58;
        bool postMeleeWestwardNext = data[0x4E23] == 19 && data[0x4E22] == 15 && action == 7 &&
            clock == 0xe75 && random == 0x22dc176b && SignedWord(data, 0x4E02) == 2;
        bool afterPlayerMelee = data[0x4E23] == 14 && data[0x4E22] == 15 && action == 3 && clock == 0xc9a && random == 0x16027008;
        bool postMeleePursuit = random == 0x16027008 && (data[0x4E23], data[0x4E22], action, clock) is
            (15, 15, 3, 0xcb3) or (16, 15, 3, 0xccc) or (17, 15, 3, 0xce5) or
            (18, 15, 3, 0xcfe) or (19, 15, 3, 0xd17) or (20, 15, 3, 0xd30) or
            (21, 15, 3, 0xd49) or (22, 15, 3, 0xd62) or (23, 15, 3, 0xd7b);
        bool postMeleeWestwardPursuit = random == 0x16027008 && (data[0x4E23], data[0x4E22], action, clock) is
            (23, 15, 7, 0xd7b) or (22, 15, 7, 0xd94) or (21, 15, 7, 0xdad) or (20, 15, 7, 0xdc6);
        bool wake = data[0x4E23] == 4 && data[0x4E22] == 15 && action == 7 && random == 0x2eda2fb0;
        bool earlyWake = importedPartOne && data[0x4FCE] == 1 && data[0x4E23] == 4 && data[0x4E22] == 15 && action == 7 && random == 0xc8d41ff1;
        bool activeFirst = data[0x4E23] == 3 && data[0x4E22] == 15 && action == 1 && random == 0xc8d41ff1;
        bool loadedMelee = importedPartOne && data[0x4FCE] == 1 && action == 5 &&
            data[0x4E23] == 2 && data[0x4E22] == 11 && data[Cell(2, 12) + 2] != 0;
        bool loadedHit = importedPartOne && data[0x4FCE] == 1 && random == 0x64dc014d &&
            data[0x4E23] == 3 && data[0x4E22] is >= 12 and <= 14 && action == 1;
        bool loadedChase = importedPartOne && data[0x4FCE] == 1 && random == 0x64dc014d &&
            (data[0x4E23], data[0x4E22], action) is (3, 11, 1) or (3, 10, 7) or (2, 10, 5);
        bool loadedEncounter = data[0x4FCE] == 1 && importedPartOne && (earlyWake || activeFirst || loadedHit || loadedChase || loadedMelee);
        bool activeSecond = data[0x4E23] == 3 && data[0x4E22] == 14 && action == 1 && random == 0xc8d41ff1;
        bool afterAttack = data[0x4E23] == 3 && data[0x4E22] == 13 && action == 1 && clock == 0x880 && random == 0x64dc014d;
        bool cooldownStep = data[0x4E23] == 3 && data[0x4E22] == 12 && action == 1 && clock == 0x899 && random == 0x64dc014d;
        bool cooldownStepTwo = data[0x4E23] == 3 && data[0x4E22] == 11 && action == 1 && clock == 0x8b2 && random == 0x64dc014d;
        bool afterChase = data[0x4E23] == 3 && data[0x4E22] == 10 && action == 1 && clock == 0x8cb && random == 0x64dc014d;
        bool westFromChase = data[0x4E23] == 3 && data[0x4E22] == 10 && action == 7 && clock == 0x8cb && random == 0x64dc014d;
        bool southStep = data[0x4E23] == 2 && data[0x4E22] == 10 && action == 5 && clock == 0x8e4 && random == 0x64dc014d;
        bool southStepTwo = data[0x4E23] == 2 && data[0x4E22] == 11 && action == 5 && clock == 0x8fd && random == 0x64dc014d;
        bool postMiss = random == 0xf18af3aa && (data[0x4E23], data[0x4E22], action, clock) is
            (2, 12, 5, 0x916) or (2, 13, 5, 0x92f) or (2, 14, 5, 0x948) or
            (2, 15, 3, 0x961) or (3, 15, 3, 0x97a) or (4, 15, 3, 0x993) or
            (5, 15, 3, 0x9ac) or (6, 15, 3, 0x9c5) or (7, 15, 3, 0x9de) or
            (8, 15, 3, 0x9f7) or (9, 15, 3, 0xa10);
        bool easternPursuit = random == 0xf18af3aa && (data[0x4E23], data[0x4E22], action, clock) is
            (10, 15, 3, 0xa29) or (11, 15, 3, 0xa42) or (12, 15, 3, 0xa5b) or
            (13, 15, 3, 0xa74) or (14, 15, 3, 0xa8d) or (15, 15, 3, 0xaa6) or
            (16, 15, 3, 0xabf) or (17, 15, 3, 0xad8) or (18, 15, 3, 0xb0a) or
            (19, 15, 3, 0xb23) or (20, 15, 3, 0xb3c) or (21, 15, 3, 0xb55) or
            (22, 15, 3, 0xb6e) or (23, 15, 3, 0xb87);
        bool westernPursuit = random == 0xf18af3aa && (data[0x4E23], data[0x4E22], action, clock) is
            (23, 15, 7, 0xb87) or (22, 15, 7, 0xba0) or (21, 15, 7, 0xbb9) or
            (20, 15, 7, 0xbd2) or (19, 15, 7, 0xbeb) or (18, 15, 7, 0xc04) or
            (17, 15, 7, 0xc1d) or (16, 15, 7, 0xc36) or (15, 15, 7, 0xc4f);
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 || Word(data, 0x0096) != 2 ||
                (data[0x4FCE] != 0 && !importedModeOneMovement && !loadedEncounter) || !(corridor || hallway || westReturn || westHallwayApproach || westRoomNorth || westRoomEastStep || westRoomSouthEastStep || northEastFirst || northEastSecond || northEastThird || northEastAttack || westHallwayMelee || easternRoomApproach || easternRoomWake || easternRoomQuiet || easternRoomAttack || creeperPlayerMeleeCandidate || easternRoomCooldown || easternRoomPursuit || easternRoomWestStart || easternRoomWestDue || easternRoomWestWait || easternRoomWestPursuitNext || easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall || easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth || easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth || easternRoomEastEdge || easternRoomEastWall || easternRoomSouthExitStart || easternRoomSouthContinuation || easternRoomSouthStart || easternRoomSouthPursuit || easternRoomSouthWait || easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall || easternRoomEastStart || easternRoomEastWait || easternRoomEastPursuitNext || easternRoomNorthStart || easternRoomNorthWait || easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall || playerMeleeCandidate || postMeleeWestwardBump || postMeleeWestwardRepeat || postMeleeWestwardDue || postMeleeWestwardNext || afterPlayerMelee || postMeleePursuit || postMeleeWestwardPursuit || wake || loadedEncounter || activeFirst || activeSecond || afterAttack || cooldownStep ||
                cooldownStepTwo || afterChase || westFromChase || southStep || southStepTwo || postMiss || easternPursuit || westernPursuit || southCorridorReturn || levelTwoExitReturn))
            throw new NotSupportedException("C2 level-two movement is recovered only on its captured corridor, east-room route through the west-hallway return, and captured Huge Ogre and Carrion Creeper encounter routes.");

        ushort listHandle = Word(data, 0x4FD2);
        if (listHandle == 0 || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) ||
            list.Length != 10 || Word(list, 0) != 3)
            throw new NotSupportedException("C2 level-two creature turns are recovered only for the three native sleeping creatures on the captured corridor and hallway.");

        ReadOnlySpan<byte> species = [19, 13, 95];
        ReadOnlySpan<byte> ys = [13, 22, 11];
        ReadOnlySpan<byte> xs = [1, 18, 21];
        byte[][] actors = new byte[3][];
        (byte X, byte Y) pursuitPosition = clock switch
        {
            0x916 or 0x92f or 0x948 => (3, 13),
            0x961 or 0x97a or 0x993 => (2, 14),
            0x9ac or 0x9c5 or 0x9de => (3, 15),
            0x9f7 or 0xa10 => (4, 15),
            _ => (0, 0),
        };
        (byte X, byte Y) easternPursuitPosition = clock switch
        {
            0xa29 or 0xa42 or 0xa5b => (5, 15),
            0xa74 or 0xa8d or 0xaa6 => (6, 15),
            0xabf or 0xad8 => (7, 15),
            0xb0a or 0xb23 or 0xb3c => (8, 15),
            0xb55 or 0xb6e or 0xb87 => (9, 15),
            _ => (0, 0),
        };
        (byte X, byte Y) westernPursuitPosition = clock switch
        {
            0xb87 => (9, 15),
            0xba0 or 0xbb9 => (10, 15),
            0xbd2 or 0xbeb or 0xc04 => (11, 15),
            0xc1d or 0xc36 or 0xc4f => (12, 15),
            _ => (0, 0),
        };
        (byte X, byte Y) postMeleeOgrePosition = clock switch
        {
            0xdc6 => (18, 15),
            0xcb3 or 0xccc or 0xce5 => (14, 15),
            0xcfe or 0xd17 or 0xd30 => (15, 15),
            0xd49 or 0xd62 => (16, 15),
            0xd7b or 0xd94 or 0xdad => (17, 15),
            _ => (0, 0),
        };
        for (int i = 0; i < actors.Length; i++)
        {
            ushort handle = Word(list, 4 + i * 2);
            bool chased = loadedChase || afterChase || westFromChase || southStep || southStepTwo;
            byte expectedX = i == 2 && (easternRoomNorthStart || easternRoomNorthWait) ? (byte)21 : i == 2 && (easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall) ? (byte)20 : i == 2 && (easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth) ? (byte)19 : i == 2 && (easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth) ? (byte)20 : i == 2 && (easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall) ? (byte)21 : i == 2 && (easternRoomEastStart || easternRoomEastWait || easternRoomEastPursuitNext) ? (byte)20 : i == 2 && (easternRoomSouthStart || easternRoomSouthPursuit) ? (byte)21 : i == 2 && easternRoomSouthWait ? (byte)20 : i == 2 && (easternRoomWestWait || easternRoomWestPursuitNext) ? (byte)22 : i == 2 && (easternRoomWestStart || easternRoomWestDue) ? (byte)23 : i == 2 && (easternRoomQuiet || easternRoomAttack || creeperPlayerMeleeCandidate || easternRoomCooldown || easternRoomPursuit) ? (byte)22 : i == 0 && westRoomSouthEastStep ? (byte)3 : i == 0 && (westHallwayApproach || westRoomNorth || westRoomEastStep || westHallwayMelee) ? (byte)2 : i == 0 && (postMeleePursuit || postMeleeWestwardPursuit) ? postMeleeOgrePosition.X : i == 0 && (postMeleeWestwardBump || postMeleeWestwardRepeat || postMeleeWestwardDue || postMeleeWestwardNext) ? (byte)18 : i == 0 && (playerMeleeCandidate || afterPlayerMelee) ? (byte)13 : i == 0 && westernPursuit ? westernPursuitPosition.X : i == 0 && easternPursuit ? easternPursuitPosition.X : i == 0 && postMiss ? pursuitPosition.X : i == 0 && chased ? (byte)3 :
                i == 0 && (loadedHit || earlyWake || activeFirst || activeSecond || afterAttack || cooldownStep || cooldownStepTwo) ? (byte)2 : xs[i];
            byte expectedY = i == 2 && (easternRoomNorthStart || easternRoomNorthWait) ? (byte)12 : i == 2 && (easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall) ? (byte)9 : i == 2 && (easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth) ? (byte)10 : i == 2 && (easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth) ? (byte)11 : i == 2 && (easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall) ? (byte)10 : i == 2 && easternRoomEastStart ? (byte)10 : i == 2 && (easternRoomEastWait || easternRoomEastPursuitNext) ? (byte)11 : i == 2 && (easternRoomSouthStart || easternRoomSouthPursuit) ? (byte)9 : i == 2 && easternRoomSouthWait ? (byte)10 : i == 2 && (easternRoomWestWait || easternRoomWestPursuitNext) ? (byte)10 : i == 2 && (easternRoomWestStart || easternRoomWestDue) ? (byte)11 : i == 2 && (easternRoomQuiet || easternRoomAttack || creeperPlayerMeleeCandidate || easternRoomCooldown || easternRoomPursuit) ? (byte)12 : i == 0 && (westRoomSouthEastStep || westHallwayApproach || westRoomNorth || westRoomEastStep || westHallwayMelee) ? (byte)14 : i == 0 && (postMeleePursuit || postMeleeWestwardPursuit) ? postMeleeOgrePosition.Y : i == 0 && (postMeleeWestwardBump || postMeleeWestwardRepeat || postMeleeWestwardDue || postMeleeWestwardNext) ? (byte)15 : i == 0 && (playerMeleeCandidate || afterPlayerMelee) ? (byte)15 : i == 0 && westernPursuit ? westernPursuitPosition.Y : i == 0 && easternPursuit ? easternPursuitPosition.Y : i == 0 && postMiss ? pursuitPosition.Y : i == 0 && chased ? (byte)13 :
                i == 0 && (loadedHit || earlyWake || activeFirst || activeSecond || afterAttack || cooldownStep || cooldownStepTwo) ? (byte)14 : ys[i];
            if (i == 0 && loadedMelee) (expectedX, expectedY) = (2, 12);
            if (i == 2 && westReturn) (expectedX, expectedY) = (WestReturnCreeper[westReturnIndex].X, WestReturnCreeper[westReturnIndex].Y);
            if (i == 2 && (westHallwayApproach || westRoomNorth)) (expectedX, expectedY) = (13, 15);
            if (i == 2 && (westRoomEastStep || westRoomSouthEastStep)) (expectedX, expectedY) = (12, 15);
            if (i == 0 && (northEastFirst || northEastSecond || northEastThird || northEastAttack))
                (expectedX, expectedY) = (northEastThird || northEastAttack ? (byte)4 : (byte)3,
                    northEastThird || northEastAttack ? (byte)15 : (byte)14);
            if (i == 2 && (northEastFirst || northEastSecond || northEastThird || northEastAttack))
                (expectedX, expectedY) = (northEastThird || northEastAttack ? (byte)10 : (byte)11, (byte)15);
            if (i == 2 && westHallwayMelee) (expectedX, expectedY) = (12, 15);
            if (i == 2 && (easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall)) { expectedX = 22; expectedY = 11; }
            if (i == 2 && (easternRoomEastEdge || easternRoomEastWall || easternRoomSouthExitStart)) { expectedX = 21; expectedY = 12; }
            if (i == 2 && (easternRoomSouthExitWait || easternRoomSouthExitPursuit)) { expectedX = 22; expectedY = 13; }
            if (i == 2 && easternRoomSouthWall) { expectedX = 23; expectedY = 14; }
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor) || actor.Length != 38 ||
                actor[1] != species[i] || actor[22] != expectedY || actor[23] != expectedX)
                throw new NotSupportedException("C2 level-two creature turns are recovered only for the three native creatures in their captured positions.");
            actors[i] = actor;
        }
        if (southCorridorReturn && (data[0x4FCE] != 0 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != clock) ||
                !actors[0].AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                !actors[2].AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 })))
            throw new NotSupportedException("C2 south-corridor return differs from its captured sleeping-creature state.");
        if (levelTwoExitReturn && (data[0x4FCE] != 0 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != clock) ||
                !actors[0].AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                !actors[2].AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 })))
            throw new NotSupportedException("C2 level-two archway return differs from its captured sleeping-creature state.");
        if (westReturn)
        {
            var expected = WestReturnCreeper[westReturnIndex];
            byte[] creeper = actors[2];
            if (SignedWord(data, 0x4E02) != (westReturnIndex == 0 ? 5 : 6) || data[0x4E2E] != 0 || data[0x4E2F] != 0 ||
                actors[0][10] != 0x0e || actors[1][10] != 0x0e || Read32(actors[0], 14) != clock || Read32(actors[1], 14) != clock ||
                creeper[10] != 0x0f || creeper[21] != expected.Heading || creeper[22] != expected.Y || creeper[23] != expected.X ||
                creeper[24] != expected.TargetY || creeper[25] != expected.TargetX || Read32(creeper, 14) != expected.Clock ||
                !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }))
                throw new NotSupportedException("C2 west-hallway return differs from its captured three-creature state.");
        }
        if (westHallwayApproach || westRoomNorth || westHallwayMelee)
        {
            byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
            uint trollClock = westHallwayMelee ? 0xdc6u : 0xdadu;
            uint creeperClock = westHallwayMelee ? 0xddfu : 0xdadu;
            byte playerX = westHallwayMelee ? (byte)2 : (byte)3;
            if (SignedWord(data, 0x4e02) != 6 || actors.Length != 3 || data[0x4e2e] != 0 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
                ogre[24] != 15 || ogre[25] != playerX || Read32(ogre, 14) != 0xddb ||
                Word(ogre, 2) != 31 || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != trollClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 6 || creeper[22] != 15 ||
                creeper[23] != (westHallwayMelee ? 12 : 13) || creeper[24] != 0xff || creeper[25] != 18 ||
                Read32(creeper, 14) != creeperClock || !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }) ||
                data[Cell(2, 14) + 2] != 42)
                throw new NotSupportedException("C2 west-hallway Huge Ogre interaction requires its captured adjacent actors and RNG state.");
            return actors;
        }
        if (westRoomEastStep || westRoomSouthEastStep)
        {
            byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
            byte ogreX = westRoomEastStep ? (byte)2 : (byte)3;
            byte playerX = westRoomEastStep ? (byte)3 : (byte)4;
            uint sourceClock = westRoomEastStep ? 0xdc6u : 0xddfu;
            if (SignedWord(data, 0x4e02) != 6 || data[0x4e2e] != 0 || actors.Length != 3 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[21] != (westRoomEastStep ? 3 : 2) ||
                ogre[22] != 14 || ogre[23] != ogreX || ogre[24] != 14 || ogre[25] != playerX ||
                Read32(ogre, 14) != (westRoomEastStep ? 0xddbu : 0xe22u) ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != sourceClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 6 || creeper[22] != 15 || creeper[23] != 12 ||
                creeper[24] != 0xff || creeper[25] != 18 || Read32(creeper, 14) != 0xddf ||
                data[Cell(ogreX, 14)] != 0x0a || data[Cell(ogreX, 14) + 1] != 0x22 || data[Cell(ogreX, 14) + 2] != 42 ||
                data[Cell((byte)(ogreX + 1), 14)] != 0x0a || data[Cell((byte)(ogreX + 1), 14) + 1] != 0x22 || data[Cell((byte)(ogreX + 1), 14) + 2] != 0 ||
                data[Cell(12, 15)] != 0x01 || data[Cell(12, 15) + 1] != 0x02 || data[Cell(12, 15) + 2] != 44 ||
                data[Cell(11, 15)] != 0x01 || data[Cell(11, 15) + 1] != 0x02 || data[Cell(11, 15) + 2] != 0)
                throw new NotSupportedException("C2 eastward west-room movement differs from its captured actors, cells or RNG state.");
            return actors;
        }
        if (northEastFirst || northEastSecond || northEastThird || northEastAttack)
        {
            int step = northEastFirst ? 0 : northEastSecond ? 1 : northEastThird ? 2 : 3;
            byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
            byte ogreX = step < 2 ? (byte)3 : (byte)4;
            byte ogreY = step < 2 ? (byte)14 : (byte)15;
            byte ogreHeading = step < 2 ? (byte)2 : (byte)3;
            byte ogreTargetX = step == 0 ? (byte)5 : (byte)6;
            uint ogreClock = step < 2 ? 0xe22u : 0xe69u;
            byte creeperX = step < 2 ? (byte)11 : (byte)10;
            uint creeperClock = step < 2 ? 0xe11u : 0xe43u;
            byte creeperTargetX = step == 3 ? (byte)8 : (byte)18;
            byte creeperTargetY = step == 3 ? (byte)15 : (byte)0xff;
            byte[] descriptor = [0x02, 0, 0, 0x26];
            if (image.Sha256 != SourceHash || random != 0xff8a6f42 || SignedWord(data, 0x4e02) != (step == 0 ? 6 : 7) ||
                data[0x4e2e] != 0 || data[0x4e2f] != 0 || data[0x4fce] != 0 ||
                ogre[1] != 19 || Word(ogre, 2) != 31 || Word(ogre, 4) != 31 || ogre[10] != 0x0f ||
                ogre[21] != ogreHeading || ogre[22] != ogreY || ogre[23] != ogreX || ogre[24] != 15 ||
                ogre[25] != ogreTargetX || Read32(ogre, 14) != ogreClock ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != clock ||
                creeper[1] != 95 || Word(creeper, 2) != 18 || creeper[10] != 0x0f || creeper[21] != 6 ||
                creeper[22] != 15 || creeper[23] != creeperX || creeper[24] != creeperTargetY || creeper[25] != creeperTargetX ||
                Read32(creeper, 14) != creeperClock || !creeper.AsSpan(34, 4).SequenceEqual(descriptor) ||
                data[Cell(ogreX, ogreY) + 2] != 42 || data[Cell(creeperX, 15) + 2] != 44)
                throw new NotSupportedException("C2 west-room eastward continuation differs from its captured actors, clocks, health or RNG state.");
        }
        if (easternRoomEastEdge || easternRoomEastWall || easternRoomSouthExitStart)
        {
            byte[] creeper = actors[2];
            uint expectedPlayerClock = easternRoomEastEdge ? 0xb3cu : 0xb55u;
            byte expectedTargetX = easternRoomEastEdge ? (byte)22 : (byte)23;
            if (SignedWord(data, 0x4E02) != 5 || Read32(data, 0x4FCA) != 0x80693c54 || data[0x4E2E] != 0 ||
                creeper[10] != 0x0f || creeper[21] != 3 || creeper[22] != 12 || creeper[23] != 21 ||
                creeper[24] != 12 || creeper[25] != expectedTargetX || Read32(creeper, 14) != 0xb55 ||
                !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }) ||
                actors[0][10] != 0x0e || actors[1][10] != 0x0e ||
                Read32(actors[0], 14) != expectedPlayerClock || Read32(actors[1], 14) != expectedPlayerClock)
                throw new NotSupportedException("C2 east-room east-edge movement requires its captured Carrion Creeper state.");
            return actors;
        }
        if (easternRoomQuiet || easternRoomAttack || creeperPlayerMeleeCandidate || easternRoomCooldown || easternRoomPursuit || easternRoomWestStart || easternRoomWestDue || easternRoomWestWait || easternRoomWestPursuitNext || easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall || easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth || easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth || easternRoomSouthStart || easternRoomSouthPursuit || easternRoomSouthWait || easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall || easternRoomEastStart || easternRoomEastWait || easternRoomEastPursuitNext || easternRoomNorthStart || easternRoomNorthWait || easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall || easternRoomSouthContinuation)
        {
            byte[] creeper = actors[2];
            byte targetY = easternRoomSouthExitWait ? (byte)13 : easternRoomSouthExitPursuit ? (byte)14 : easternRoomSouthWall ? (byte)15 : easternRoomSouthBoundaryWait ? (byte)11 : easternRoomEastPursuitAfterSouth || easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth ? (byte)12 : easternRoomSouthPursuitAfterWall ? (byte)10 : easternRoomSouthWaitAfterWall ? (byte)9 : easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall ? (byte)9 : easternRoomNorthWallStop || easternRoomWestAfterWall ? (byte)9 : easternRoomNorthTargetRefresh ? (byte)10 : easternRoomNorthWait ? (byte)11 : easternRoomNorthStart || easternRoomEastStart || easternRoomEastWait || easternRoomEastPursuitNext ? (byte)12 : easternRoomSouthStart ? (byte)9 : easternRoomSouthPursuit ? (byte)10 : easternRoomSouthWait ? (byte)11 : easternRoomQuiet ? (byte)13 : (easternRoomAttack || creeperPlayerMeleeCandidate) ? (byte)12 : easternRoomCooldown ? (byte)11 : easternRoomWestStart || easternRoomWestDue || easternRoomWestWait || easternRoomWestPursuitNext ? (byte)9 : (byte)10;
            byte heading = easternRoomSouthContinuation ? (byte)3 : easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth ? (byte)5 : easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth ? (byte)3 : easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall ? (byte)1 : easternRoomNorthStart || easternRoomNorthWait ? (byte)3 : easternRoomEastStart ? (byte)5 : easternRoomEastWait || easternRoomEastPursuitNext ? (byte)4 : easternRoomSouthWait ? (byte)5 : easternRoomSouthStart || easternRoomSouthPursuit || easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall || easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall ? (byte)7 : easternRoomWestWait || easternRoomWestPursuitNext ? (byte)7 : easternRoomCooldown || easternRoomPursuit || easternRoomWestStart || easternRoomWestDue ? (byte)1 : (byte)3;
            uint expectedRandom = creeperPlayerMeleeCandidate ? random :
                easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall || easternRoomCooldown || easternRoomPursuit || easternRoomWestStart || easternRoomWestDue || easternRoomWestWait || easternRoomWestPursuitNext || easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall || easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth || easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth || easternRoomSouthStart || easternRoomSouthPursuit || easternRoomSouthWait || easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall || easternRoomEastStart || easternRoomEastWait || easternRoomEastPursuitNext || easternRoomNorthStart || easternRoomNorthWait || easternRoomSouthContinuation ? 0x80693c54u : 0xc8d41ff1u;
            short playerHealth = easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall || easternRoomWestPursuitNext || easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall || easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth || easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth || easternRoomSouthStart || easternRoomSouthPursuit || easternRoomSouthWait || easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall || easternRoomEastStart || easternRoomEastWait || easternRoomEastPursuitNext || easternRoomNorthStart || easternRoomNorthWait || easternRoomSouthContinuation ? (short)5 : easternRoomCooldown || easternRoomPursuit || easternRoomWestStart || easternRoomWestDue || easternRoomWestWait ? (short)4 : (short)10;
            byte combatModifier = easternRoomCooldown ? (byte)0xf6 : (byte)0;
            byte targetX = easternRoomSouthContinuation ? (byte)23 : easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth ? (byte)19 : easternRoomEastBoundaryWaitAfterSouth ? (byte)20 : easternRoomEastPursuitAgainAfterSouth ? (byte)21 : easternRoomWestWaitAfterWall ? (byte)21 : easternRoomWestPursuitAfterWall ? (byte)20 : easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall ? (byte)19 : easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall || easternRoomNorthStart || easternRoomNorthWait ? (byte)22 : easternRoomEastStart ? (byte)19 : easternRoomEastWait ? (byte)20 : easternRoomEastPursuitNext ? (byte)21 : easternRoomSouthStart || easternRoomSouthPursuit || easternRoomSouthWait ? (byte)19 : easternRoomWestDue ? (byte)22 : easternRoomWestWait ? (byte)21 : easternRoomWestPursuitNext ? (byte)20 : (byte)23;
            uint expectedCreeperClock = easternRoomSouthWall ? 0xbb9u : easternRoomSouthExitWait || easternRoomSouthExitPursuit ? 0xb87u : easternRoomSouthBoundaryWait || easternRoomEastPursuitAfterSouth ? 0xaf1u : easternRoomEastBoundaryWaitAfterSouth || easternRoomEastPursuitAgainAfterSouth ? 0xb23u : easternRoomSouthWaitAfterWall || easternRoomSouthPursuitAfterWall ? 0xabfu : easternRoomWestWaitAfterWall || easternRoomWestPursuitAfterWall ? 0xa8du : easternRoomNorthTargetRefresh || easternRoomNorthWallStop || easternRoomWestAfterWall ? 0xa5bu : easternRoomNorthStart || easternRoomNorthWait ? 0xa29u : easternRoomEastStart ? 0x9c5u : easternRoomEastWait || easternRoomEastPursuitNext ? 0x9f7u : easternRoomSouthStart || easternRoomSouthPursuit ? 0x993u : easternRoomSouthWait ? 0x9c5u : easternRoomCooldown || easternRoomPursuit ? 0x8fdu : easternRoomWestStart || easternRoomWestDue ? 0x92fu : easternRoomWestWait || easternRoomWestPursuitNext ? 0x961u : 0x8cbu;
            if (creeper[10] != 0x0f || creeper[18] != 1 || creeper[19] != 0 || creeper[20] != 1 ||
                creeper[21] != heading || creeper[24] != targetY || creeper[25] != targetX || creeper[26] != 0 ||
                Word(creeper, 2) != 18 || Word(creeper, 4) != 18 || Read32(creeper, 14) != expectedCreeperClock ||
                !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0x00, 0x00, 0x26 }) ||
                random != expectedRandom || SignedWord(data, 0x4e02) != playerHealth || data[0x4e2e] != combatModifier ||
                actors[0][10] != 0x0e || actors[1][10] != 0x0e ||
                Read32(actors[0], 14) != clock || Read32(actors[1], 14) != clock)
                throw new NotSupportedException("C2 Carrion Creeper east-room turn differs from the captured adjacent state.");
        }

        if (loadedMelee) return actors;
        if (earlyWake || activeFirst || activeSecond)
        {
            byte[] ogre = actors[0];
            // The wake move schedules the Ogre from the start of that turn.
            uint elapsed = unchecked(clock - Read32(ogre, 14) + (uint)EntityDelay(ogre, 50));
            bool timingMatches = elapsed == (earlyWake || activeFirst && !loadedEncounter ? 25u : 50u);
            byte expectedMemoryY = data[0x4E22];
            if (ogre[10] != 0x0f || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 3 ||
                ogre[24] != expectedMemoryY || ogre[25] != data[0x4E23] || !timingMatches ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                Read32(data, 0x4FCA) != 0xc8d41ff1 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre state differs from the captured first encounter.");
        }
        else if (loadedHit || afterAttack || cooldownStep || cooldownStepTwo)
        {
            byte memoryY = data[0x4E22];
            int turnsSinceHit = (loadedHit ? 14 : 13) - memoryY;
            uint due = unchecked(clock + 67 - (uint)turnsSinceHit * 25);
            byte expectedCombatModifier = turnsSinceHit == 0 ? (byte)0xf6 : (byte)0;
            byte[] ogre = actors[0];
            if (ogre[10] != 0x0f || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != (loadedHit ? 2 : 1) || EntityDelay(ogre, 50) != 71 ||
                ogre[24] != memoryY || ogre[25] != 3 || Read32(ogre, 14) != due ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                random != 0x64dc014d || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 3 ||
                data[0x4e2e] != expectedCombatModifier || data[0x4e2f] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre retreat is recovered only after the captured first hit and cooldown state.");
        }
        else if (loadedChase || afterChase || westFromChase || southStep || southStepTwo)
        {
            byte memoryX = data[0x4E23];
            uint due = loadedChase ? clock + (memoryX == 2 ? 13u : data[0x4E22] == 10 ? 38u : 63u) : 0x90au;
            byte memoryY = loadedChase ? data[0x4E22] : afterChase || westFromChase ? (byte)11 : southStep ? (byte)10 : (byte)11;
            byte[] ogre = actors[0];
            if (ogre[10] != 0x0f || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 1 ||
                ogre[24] != memoryY || ogre[25] != memoryX || Read32(ogre, 14) != due || EntityDelay(ogre, 50) != 71 ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                random != 0x64dc014d || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 3 ||
                data[0x4e2e] != 0 || data[0x4e2f] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre post-chase movement is recovered only in its captured delayed state.");
        }
        else if (postMiss)
        {
            (byte Heading, uint ActorClock, byte MemoryX, byte MemoryY, short Health, byte Modifier) expected = clock switch
            {
                0x916 => (7, 0x951, 2, 12, 3, 0xf6),
                0x92f => (7, 0x951, 2, 13, 3, 0),
                0x948 => (7, 0x951, 2, 14, 3, 0),
                0x961 => (5, 0x998, 2, 15, 4, 0),
                0x97a => (5, 0x998, 3, 15, 4, 0),
                0x993 => (5, 0x998, 4, 15, 4, 0),
                0x9ac => (3, 0x9df, 5, 15, 4, 0),
                0x9c5 or 0x9de => (3, 0x9df, 6, 15, 4, 0),
                0x9f7 or 0xa10 => (2, 0xa26, 6, 15, 4, 0),
                _ => throw new InvalidOperationException("Unsupported post-miss pursuit clock."),
            };
            byte[] ogre = actors[0];
            if (ogre[10] != 0x0f || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 ||
                ogre[21] != expected.Heading || ogre[24] != expected.MemoryY || ogre[25] != expected.MemoryX ||
                Read32(ogre, 14) != expected.ActorClock || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                random != 0xf18af3aa || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != expected.Health ||
                data[0x4e2e] != expected.Modifier || data[0x4e2f] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre pursuit after its captured second miss is recovered only for the seeded route.");
        }
        else if (easternPursuit)
        {
            (byte Heading, uint ActorClock, byte MemoryX, byte MemoryY) expected = clock switch
            {
                0xa29 or 0xa42 or 0xa5b => (2, 0xa6d, 6, 15),
                0xa74 or 0xa8d or 0xaa6 => (2, 0xab4, 6, 0xff),
                0xabf or 0xad8 => (2, 0xafb, 6, 0xff),
                0xb0a or 0xb23 or 0xb3c => (2, 0xb42, 6, 0xff),
                0xb55 or 0xb6e or 0xb87 => (2, 0xb89, 6, 0xff),
                _ => throw new InvalidOperationException("Unsupported eastern pursuit clock."),
            };
            byte[] ogre = actors[0];
            if (ogre[10] != 0x0f || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 ||
                ogre[21] != expected.Heading || ogre[24] != expected.MemoryY || ogre[25] != expected.MemoryX ||
                Read32(ogre, 14) != expected.ActorClock || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                random != 0xf18af3aa || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 4 ||
                data[0x4e2e] != 0 || data[0x4e2f] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre eastern pursuit is recovered only for the captured hallway state.");
        }
        else if (westernPursuit)
        {
            (byte Heading, uint ActorClock, byte MemoryX, byte MemoryY) expected = clock switch
            {
                0xb87 => (2, 0xb89, 6, 0xff),
                0xba0 or 0xbb9 => (2, 0xbd0, 6, 0xff),
                0xbd2 or 0xbeb or 0xc04 => (2, 0xc17, 6, 0xff),
                0xc1d or 0xc36 => (2, 0xc5e, 6, 0xff),
                0xc4f => (2, 0xc5e, 15, 15),
                _ => throw new InvalidOperationException("Unsupported western pursuit clock."),
            };
            byte[] ogre = actors[0];
            short expectedHealth = clock < 0xbb9 ? (short)4 : (short)5;
            if (ogre[10] != 0x0f || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 ||
                ogre[21] != expected.Heading || ogre[24] != expected.MemoryY || ogre[25] != expected.MemoryX ||
                Read32(ogre, 14) != expected.ActorClock || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                random != 0xf18af3aa || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != expectedHealth ||
                data[0x4e2e] != 0 || data[0x4e2f] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre western pursuit is recovered only for the captured hallway state.");
        }
        else if (afterPlayerMelee)
        {
            byte[] ogre = actors[0];
            if (ogre[10] != 0x87 || ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 2 ||
                ogre[24] != 15 || ogre[25] != 14 || ogre[26] != 0xf6 || Read32(ogre, 14) != 0xca5 ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0x00, 0x00, 0x41 }) ||
                random != 0x16027008 || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 5 ||
                actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre follow-up movement requires the captured post-melee state.");
        }
        else if (postMeleeWestwardBump)
        {
            byte[] ogre = actors[0];
            if (ogre[1] != 19 || Word(ogre, 2) != 31 || Word(ogre, 4) != 31 || ogre[10] != 0x87 ||
                ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 2 ||
                ogre[23] != 18 || ogre[22] != 15 || ogre[25] != 19 || ogre[24] != 15 || ogre[26] != 0 ||
                Read32(ogre, 14) != 0xe08 || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                SignedWord(data, 0x4e02) != 5 || data[0x4d5b] != 5 || data[0x4d5c] != 11 ||
                data[0x4d5d] != 0 || data[0x4d5e] != 0 || data[0x4e2e] != 0 || data[0x4e2f] != 0 ||
                actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 seeded westward Huge Ogre melee is recovered only from its captured level-two state.");
        }
        else if (postMeleeWestwardRepeat)
        {
            byte[] ogre = actors[0];
            if (ogre[1] != 19 || Word(ogre, 2) != 30 || Word(ogre, 4) != 31 || ogre[10] != 0x87 ||
                ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 2 || ogre[23] != 18 || ogre[22] != 15 ||
                ogre[25] != 19 || ogre[24] != 15 || ogre[26] != 0 || Read32(ogre, 14) != 0xe4f ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                SignedWord(data, 0x4e02) != 6 || data[0x4d5b] != 6 || data[0x4d5c] != 0 ||
                data[0x4d5d] != 0 || data[0x4d5e] != 0 || data[0x4e2e] != 0xf6 || data[0x4e2f] != 0 ||
                Read32(data, 0x4fca) != 0xe723057a || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 repeated Huge Ogre melee is recovered only after the captured seed1 counter-miss.");
        }
        else if (postMeleeWestwardDue)
        {
            byte[] ogre = actors[0];
            if (ogre[1] != 19 || Word(ogre, 2) != 30 || Word(ogre, 4) != 31 || ogre[10] != 0x87 ||
                ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 2 || ogre[23] != 18 || ogre[22] != 15 ||
                ogre[25] != 19 || ogre[24] != 15 || ogre[26] != 0xf6 || Read32(ogre, 14) != 0xe4f ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                SignedWord(data, 0x4e02) != 6 || data[0x4d5b] != 6 || data[0x4d5c] != 1 ||
                data[0x4d5d] != 0 || data[0x4d5e] != 0 || data[0x4e2e] != 0 || data[0x4e2f] != 0 ||
                Read32(data, 0x4fca) != 0x63132a58 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 due Huge Ogre melee is recovered only from the captured post-repeat state.");
        }
        else if (postMeleeWestwardNext)
        {
            byte[] ogre = actors[0];
            if (ogre[1] != 19 || Word(ogre, 2) != 30 || Word(ogre, 4) != 31 || ogre[10] != 0x87 ||
                ogre[18] != 1 || ogre[19] != 0 || ogre[20] != 1 || ogre[21] != 2 || ogre[23] != 18 || ogre[22] != 15 ||
                ogre[25] != 19 || ogre[24] != 15 || ogre[26] != 0 || Read32(ogre, 14) != 0xe96 ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                data[0x4D5B] != 6 || data[0x4D5C] != 2 || data[0x4D5D] != 0 || data[0x4D5E] != 0 ||
                data[0x4E2E] != 0xf6 || data[0x4E2F] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 lethal Huge Ogre counterattack is recovered only from its captured post-hit state.");
        }
        else if (postMeleePursuit || postMeleeWestwardPursuit)
        {
            (byte X, uint ActorClock, byte TargetX, byte TargetY) expected = clock switch
            {
                0xcb3 => (14, 0xcec, 15, 15),
                0xccc => (14, 0xcec, 16, 15),
                0xce5 => (14, 0xcec, 17, 15),
                0xcfe or 0xd17 or 0xd30 => (15, 0xd33, 17, 15),
                0xd49 or 0xd62 => (16, 0xd7a, 17, 15),
                0xd7b => (17, 0xdc1, 17, 0xff),
                0xd94 or 0xdad => (17, 0xdc1, 17, 0xff),
                0xdc6 => (18, 0xe08, 20, 15),
                _ => throw new InvalidOperationException("Unsupported post-melee pursuit clock."),
            };
            byte[] ogre = actors[0];
            if (ogre[10] != 0x87 || ogre[21] != 2 || ogre[23] != expected.X || ogre[22] != 15 ||
                ogre[25] != expected.TargetX || ogre[24] != expected.TargetY || ogre[26] != 0 ||
                Read32(ogre, 14) != expected.ActorClock || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                random != 0x16027008 || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 5 ||
                actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre post-melee pursuit requires the captured player, actor and clock state.");
        }
        else if (!westReturn && !northEastFirst && !northEastSecond && !northEastThird && !northEastAttack && !easternRoomQuiet && !easternRoomAttack && !creeperPlayerMeleeCandidate && !easternRoomCooldown && !easternRoomPursuit && !easternRoomWestStart && !easternRoomWestDue && !easternRoomWestWait && !easternRoomWestPursuitNext && !easternRoomWestWaitAfterWall && !easternRoomWestPursuitAfterWall && !easternRoomSouthBoundaryWait && !easternRoomEastPursuitAfterSouth && !easternRoomEastBoundaryWaitAfterSouth && !easternRoomEastPursuitAgainAfterSouth && !easternRoomSouthStart && !easternRoomSouthPursuit && !easternRoomSouthWait && !easternRoomSouthWaitAfterWall && !easternRoomSouthPursuitAfterWall && !easternRoomEastStart && !easternRoomEastWait && !easternRoomEastPursuitNext && !easternRoomNorthStart && !easternRoomNorthWait && !easternRoomNorthTargetRefresh && !easternRoomNorthWallStop && !easternRoomWestAfterWall && !easternRoomSouthExitStart && !easternRoomSouthContinuation && !playerMeleeCandidate && !postMeleeWestwardRepeat && !postMeleeWestwardDue && !postMeleeWestwardNext && actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != clock))
            throw new NotSupportedException("C2 level-two movement is recovered only while the native creatures are asleep or entering the captured wake.");
        if (easternRoomApproach || easternRoomWake)
        {
            byte[] creature = actors[2];
            if (creature[10] != 0x0e || creature[21] != 0xff || creature[22] != 11 || creature[23] != 21 ||
                creature[24] != 0xff || creature[25] != 0xff ||
                !creature.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0x00, 0x00, 0x26 }) ||
                Read32(creature, 14) != clock)
                throw new NotSupportedException("C2 species95 east-room wake requires its captured sleeping record and clock.");
        }
        return actors;
    }

    public static byte[][] RequireReturnedLevelTwoExitStepActors(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ushort action, uint previousClock)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash || action != 5 || world.Width != 64 || world.Height != 40 ||
            Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || data[0x4E23] != 12 || data[0x4E22] != 0 ||
            previousClock != 0x0ce5 || Read32(data, 0x3D0A) != previousClock || Read32(data, 0x4FCA) != 0x22dc176b)
            throw new NotSupportedException("C2 post-return creature clocks are recovered only for the captured first southward step.");
        ushort listHandle = Word(data, 0x4FD2);
        if (!world.Player.Items.TryGetValue(listHandle, out byte[]? list) || list.Length != 10 || Word(list, 0) != 3)
            throw new NotSupportedException("C2 post-return creature clocks require the captured three-creature list.");
        ReadOnlySpan<byte> species = [19, 13, 95], xs = [1, 18, 21], ys = [13, 22, 11];
        byte[][] actors = new byte[3][];
        for (int i = 0; i < actors.Length; i++)
        {
            ushort handle = Word(list, 4 + i * 2);
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor) || actor.Length != 38 || actor[1] != species[i] ||
                actor[10] != 0x0e || actor[22] != ys[i] || actor[23] != xs[i] || Read32(actor, 14) != previousClock)
                throw new NotSupportedException("C2 post-return creature records differ from the captured sleeping roster.");
            actors[i] = actor;
        }
        return actors;
    }

    public static byte[][] RequireReturnedLevelTwoReentryActors(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelTwoReentrySource(image, world);
        byte[] list = world.Player.Items[Word(world.Player.Data, 0x4FD2)];
        ReadOnlySpan<byte> species = [19, 13, 95], xs = [1, 18, 21], ys = [13, 22, 11];
        byte[][] actors = new byte[3][];
        for (int i = 0; i < actors.Length; i++)
        {
            if (!world.Player.Items.TryGetValue(Word(list, 4 + i * 2), out byte[]? actor) || actor.Length != 38 ||
                actor[1] != species[i] || actor[10] != 0x0e || actor[22] != ys[i] || actor[23] != xs[i] ||
                Read32(actor, 14) != 0x0cfe)
                throw new NotSupportedException("C2 stair re-entry requires the captured three sleeping creatures and their retained list.");
            actors[i] = actor;
        }
        return actors;
    }


    static bool IsImportedModeOneEncounterStep(ReadOnlySpan<byte> data, ushort action, uint clock, uint random)
    {
        byte x = data[0x4E23], y = data[0x4E22];
        bool south = x == 12 && y is >= 5 and <= 14 && action == 5 && random == 0x22dc176b &&
            clock == 0xb09u + (uint)(y - 5) * 0x19;
        bool west = y == 15 && x is >= 5 and <= 12 && action == 7 && random == 0x22dc176b &&
            clock == 0xc03u + (uint)(12 - x) * 0x19;
        bool tailSouth = x == 4 && y is 13 or 14 && action == 5 && random == 0xf18af3aa &&
            clock == (y == 13 ? 0xdc5u : 0xddeu);
        bool tailEast = y == 15 && action == 3 && random == 0xf18af3aa &&
            (x == 4 ? clock == 0xdf7u : x is >= 5 and <= 23 && clock == 0xe10u + (uint)(x - 5) * 0x19);
        bool tailNorth = x == 23 && y is >= 9 and <= 15 && action == 1 &&
            clock == 0xfd2u + (uint)(15 - y) * 0x19 && random == ImportedModeOneNorthRandomInput[15 - y];
        return south || west || tailSouth || tailEast || tailNorth ||
            (x, y, action, clock, random) is
            (4, 15, 7, 0xccbu, 0x2eda2fb0u) or
            (3, 15, 1, 0xce4u, 0xc8d41ff1u) or
            (3, 14, 1, 0xcfdu, 0xc8d41ff1u) or
            (3, 13, 1, 0xd16u, 0x64dc014du) or
            (3, 12, 1, 0xd2fu, 0x64dc014du) or
            (3, 11, 1, 0xd48u, 0x64dc014du) or
            (3, 10, 1, 0xd61u, 0x64dc014du) or
            (3, 10, 3, 0xd61u, 0x64dc014du) or
            (4, 10, 5, 0xd7au, 0x64dc014du) or
            (4, 11, 5, 0xd93u, 0x64dc014du) or
            (4, 12, 5, 0xdacu, 0xf18af3aau) or
            (23, 9, 7, 0x1068u, 0xe8ae529fu);
    }

    static bool IsImportedModeOneTailState(byte x, byte y, uint clock) =>
        (x, y, clock) is (4, 14, 0xddeu) or (4, 15, 0xdf7u) ||
        y == 15 && x is >= 5 and <= 23 && clock == 0xe10u + (uint)(x - 5) * 0x19 ||
        x == 23 && y is >= 9 and <= 14 && clock == 0xfd2u + (uint)(15 - y) * 0x19;

    static void RequireImportedModeOneTailActors(NeImage image, byte[] data, byte[][] actors,
        byte x, byte y, uint clock)
    {
        var pursuit = ImportedModeOneOgrePursuit.LastOrDefault(turn => turn.PlayerClock <= clock);
        byte ogreX = pursuit.PlayerClock == 0 ? (byte)3 : pursuit.X;
        byte ogreY = pursuit.PlayerClock == 0 ? (byte)13 : pursuit.Y;
        byte ogreHeading = pursuit.PlayerClock == 0 ? (byte)1 : pursuit.Heading;
        uint ogreClock = pursuit.PlayerClock == 0 ? 0xde7u : pursuit.OgreClock;
        byte targetX = x <= 6 ? x : x == 7 ? (byte)6 : (byte)8;
        byte targetY = x == 4 && y == 14 ? (byte)14 : y == 15 && x < 15 ? (byte)15 : (byte)0xff;
        byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
        bool creeperAwake = clock >= 0x104fu;
        short health = clock < 0xe10u ? (short)3 : clock < 0x1068u ? (short)4 : (short)5;
        if (image.Sha256 != SourceHash || data[0x4FCE] != 1 || actors.Length != 3 ||
            ogre[1] != 19 || Word(ogre, 2) != 31 || ogre[10] != 0x0f || ogre[21] != ogreHeading ||
            ogre[22] != ogreY || ogre[23] != ogreX || ogre[24] != targetY || ogre[25] != targetX || ogre[26] != 0 ||
            Read32(ogre, 14) != ogreClock || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
            troll[10] != 0x0e || troll[21] != 0xff || troll[22] != 22 || troll[23] != 18 ||
            troll[24] != 0xff || troll[25] != 0xff || Read32(troll, 14) != clock ||
            !troll.AsSpan(34, 4).SequenceEqual(new byte[] { 0x04, 0, 0, 0x51 }) ||
            SignedWord(data, 0x4E02) != health || data[0x4E2E] != 0 || data[0x4E2F] != 0)
            throw new NotSupportedException("Imported mode1 hallway pursuit differs from the captured Ogre, player and companion state.");

        if (creeperAwake)
        {
            byte creeperTargetY = y == 9 ? (byte)9 : (byte)10;
            if (creeper[10] != 0x0f || creeper[21] != 1 || creeper[22] != 10 || creeper[23] != 22 ||
                creeper[24] != creeperTargetY || creeper[25] != 23 || Read32(creeper, 14) != 0x1068)
                throw new NotSupportedException("Imported mode1 Carrion Creeper wake differs from its captured east-room state.");
        }
        else if (creeper[10] != 0x0e || creeper[21] != 0xff || creeper[22] != 11 || creeper[23] != 21 ||
            creeper[24] != 0xff || creeper[25] != 0xff || Read32(creeper, 14) != clock)
            throw new NotSupportedException("Imported mode1 Carrion Creeper sleep state differs from its captured east-room approach.");
        if (!creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }))
            throw new NotSupportedException("Imported mode1 Carrion Creeper descriptor differs from its native template.");
    }

    static byte[][] RequireImportedModeOneMovementActors(NeImage image, RecoveredEpisodeTwoStartWorld world, uint clock)
    {
        byte[] data = world.Player.Data;
        ushort listHandle = Word(data, 0x4FD2);
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 || Word(data, 0x0096) != 2 ||
            listHandle == 0 || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) ||
            list.Length != 10 || Word(list, 0) != 3)
            throw new NotSupportedException("Imported mode1 level-two turns are recovered only on the captured Ogre route through the east-room Carrion Creeper wake.");

        ReadOnlySpan<byte> species = [19, 13, 95];
        ReadOnlySpan<byte> xs = [1, 18, 21];
        ReadOnlySpan<byte> ys = [13, 22, 11];
        byte[][] actors = new byte[3][];
        for (int i = 0; i < actors.Length; i++)
        {
            ushort handle = Word(list, 4 + i * 2);
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor) || actor.Length != 38 ||
                actor[1] != species[i])
                throw new NotSupportedException("Imported mode1 movement requires the three captured level-two creatures.");
            actors[i] = actor;
        }

        byte x = data[0x4E23], y = data[0x4E22];
        if (IsImportedModeOneTailState(x, y, clock))
        {
            RequireImportedModeOneTailActors(image, data, actors, x, y, clock);
            return actors;
        }
        bool awake = x == 3 && y is >= 10 and <= 15 || x == 4 && y is >= 10 and <= 13;
        byte[] ogre = actors[0];
        if (data[0x4FCE] != 1 ||
            actors[1][10] != 0x0e || actors[1][22] != ys[1] || actors[1][23] != xs[1] || Read32(actors[1], 14) != clock ||
            actors[2][10] != 0x0e || actors[2][22] != ys[2] || actors[2][23] != xs[2] || Read32(actors[2], 14) != clock ||
            !actors[1].AsSpan(34, 4).SequenceEqual(new byte[] { 0x04, 0, 0, 0x51 }) ||
            !actors[2].AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }))
            throw new NotSupportedException("Imported mode1 Ogre route differs from its captured sleeping companions.");

        if (!awake)
        {
            if (ogre[10] != 0x0e || ogre[22] != ys[0] || ogre[23] != xs[0] || Read32(ogre, 14) != clock ||
                ogre[24] != 0xff || ogre[25] != 0xff || !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                SignedWord(data, 0x4E02) != 10 || data[0x4E2E] != 0 || data[0x4E2F] != 0)
                throw new NotSupportedException("Imported mode1 Ogre wake requires the captured sleeping actor and player state.");
            return actors;
        }

        if (x == 4)
        {
            uint expectedPlayerClock = y switch { 10 => 0xd7a, 11 => 0xd93, 12 => 0xdac, 13 => 0xdc5, _ => 0 };
            uint roomOgreClock = y is 10 or 11 ? 0xda0u : 0xde7u;
            uint roomRandom = y is 10 or 11 ? 0x64dc014du : 0xf18af3aau;
            byte roomModifier = y == 12 ? (byte)0xf6 : (byte)0;
            if (clock != expectedPlayerClock || ogre[1] != 19 || Word(ogre, 2) != 31 || ogre[10] != 0x0f ||
                ogre[21] != 1 || ogre[22] != 13 || ogre[23] != 3 || ogre[24] != y || ogre[25] != 4 || ogre[26] != 0 ||
                Read32(ogre, 14) != roomOgreClock ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                SignedWord(data, 0x4E02) != 3 || Read32(data, 0x4FCA) != roomRandom ||
                data[0x4E2E] != roomModifier || data[0x4E2F] != 0)
                throw new NotSupportedException("Imported mode1 Ogre room route differs from its captured actor, attack and clock state.");
            return actors;
        }

        byte expectedOgreX = 2, expectedOgreY = 14;
        byte expectedMemoryY = y;
        uint expectedOgreClock = 0xd12;
        byte expectedHeading = 3;
        short expectedHealth = 10;
        uint expectedRandom = 0xc8d41ff1;
        byte expectedModifier = 0;
        if (y <= 13)
        {
            expectedOgreClock = 0xd59;
            expectedHeading = 1;
            expectedHealth = 3;
            expectedRandom = 0x64dc014d;
            if (y == 13) expectedModifier = 0xf6;
        }
        if (y == 10)
        {
            expectedOgreX = 3;
            expectedOgreY = 13;
            expectedOgreClock = 0xda0;
            expectedMemoryY = 11;
        }
        if (ogre[10] != 0x0f || ogre[22] != expectedOgreY || ogre[23] != expectedOgreX || ogre[21] != expectedHeading ||
            ogre[24] != expectedMemoryY || ogre[25] != 3 || Read32(ogre, 14) != expectedOgreClock ||
            !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
            SignedWord(data, 0x4E02) != expectedHealth || Read32(data, 0x4FCA) != expectedRandom ||
            data[0x4E2E] != expectedModifier || data[0x4E2F] != 0)
            throw new NotSupportedException("Imported mode1 Ogre approach differs from the captured wake and first-hit state.");
        return actors;
    }

    // shortcut: only the captured miss and seed-1 hit, expand when other native seeds and damage states are captured.
    public static string RunCapturedCreeperPlayerMelee(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock)
    {
        byte[] data = world.Player.Data;
        uint initialRandom = Read32(data, 0x4FCA);
        bool capturedMiss = initialRandom == 0xC8D41FF1;
        bool capturedHit = initialRandom == 1;
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 || action != 7 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 23 || data[0x4E22] != 12 ||
            previousClock != 0x8cbu || Read32(data, 0x3D0A) != 0x8cbu || SignedWord(data, 0x4E02) != 10 ||
            !data.AsSpan(0x4D58, 8).SequenceEqual(new byte[] { 0, 0, 0, 3, 9, 0, 0, 0 }) ||
            (!capturedMiss && !capturedHit))
            throw new NotSupportedException("C2 Carrion Creeper player melee is recovered only for its captured east-room miss and seed-1 hit states.");

        byte[] creeper = actors.Length == 3 ? actors[2] : [];
        const byte objectIndex = 44;
        ushort listHandle = Word(data, 0x4FD2);
        int targetCell = Cell(22, 12);
        if (actors.Length != 3 || actors[0][1] != 19 || actors[0][10] != 0x0e ||
            actors[1][1] != 13 || actors[1][10] != 0x0e ||
            creeper.Length != 38 || creeper[1] != 95 || Word(creeper, 2) != 18 || Word(creeper, 4) != 18 ||
            creeper[10] != 0x0f || creeper[18] != 1 || creeper[19] != 0 || creeper[20] != 1 ||
            creeper[21] != 3 || creeper[22] != 12 || creeper[23] != 22 || creeper[24] != 12 || creeper[25] != 23 ||
            creeper[26] != 0 || Read32(creeper, 14) != previousClock ||
            !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }) ||
            data[targetCell + 2] != objectIndex || !world.ObjectHandles.TryGetValue(objectIndex, out ushort objectHandle) ||
            objectHandle != Word(data, 0x4A66 + objectIndex * 2) || !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) ||
            Word(mapObject, 0) != Word(creeper, 28) || !world.Player.Items.TryGetValue(Word(mapObject, 0), out byte[]? linkedCreeper) ||
            !ReferenceEquals(linkedCreeper, creeper) || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) ||
            Word(list, 0) != 3 || Word(list, 4) != Word(actors[0], 28) ||
            Word(list, 6) != Word(actors[1], 28) || Word(list, 8) != Word(creeper, 28) ||
            Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
            throw new NotSupportedException("C2 Carrion Creeper bump target or captured actor records differ from the native fixture.");

        byte[] code = image.Data(image.Segments[15]);
        int speciesOffset = 95 * 0x12;
        int defense = Word(code, 0x00BF + speciesOffset);
        int threshold = ((Word(data, 0x4E0A) - defense + 9) * 5 - unchecked((sbyte)creeper[0x1a]) +
            Word(data, 0x4E16) + (1 - Word(data, 0x4D66)) * Word(data, 0x00A6));
        if (threshold < 1) threshold = 1;
        RandomStep hitRoll = EpisodeTwoRandomRules.Next(initialRandom, 100);
        if (threshold != 15 || (capturedMiss && (hitRoll.Value != 71 || hitRoll.State != 0xb76dd0fe || hitRoll.Value < threshold)) ||
            (capturedHit && (hitRoll.Value != 0 || hitRoll.State != 0x00010dceu || hitRoll.Value >= threshold)))
            throw new NotSupportedException("C2 Carrion Creeper melee hit roll differs from its captured native seed.");

        uint random = hitRoll.State;
        AttackNarrative narrative;
        string playerMessage;
        if (capturedHit)
        {
            ushort playerHandle = Word(data, 0x4EF0);
            if (Word(data, 0x0090) != 2 || Word(data, 0x0092) != 1 || Word(data, 0x0094) != 0 ||
                Word(data, 0x4E18) != 0 || playerHandle == 0 ||
                !world.Player.Items.TryGetValue(playerHandle, out byte[]? player) || player.Length <= 0x35 || Word(player, 0x35) != 0)
                throw new NotSupportedException("C2 Carrion Creeper damage is recovered only for the captured unarmed starter attack.");
            short damage = unchecked((short)(Word(data, 0x0092) + Word(data, 0x0094)));
            for (int die = 0; die < Word(data, 0x0092); die++)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(random, Word(data, 0x0090));
                random = roll.State;
                damage = unchecked((short)(damage + roll.Value));
            }
            damage = unchecked((short)(damage + Word(data, 0x4E18)));
            if (damage < 1) damage = 1;
            ushort traits = Word(code, 0x00C7 + speciesOffset), vulnerabilityTraits = Word(code, 0x00C9 + speciesOffset);
            if (CreatureDamageRules.IsImmune(0, traits, vulnerabilityTraits))
                throw new NotSupportedException("C2 Carrion Creeper physical immunity differs from the captured native hit.");
            CreatureDamage modified = CreatureDamageRules.Modify(0, unchecked((ushort)damage), traits, vulnerabilityTraits);
            short remaining = unchecked((short)(Word(creeper, 2) - modified.Amount));
            if (damage != 1 || modified.Amount != 1 || modified.Halved || remaining != 17)
                throw new NotSupportedException("C2 Carrion Creeper damage or nonlethal hit differs from the captured native state.");
            Put(creeper, 2, unchecked((ushort)remaining));
            narrative = PlayerAttackNarrativeRules.Choose(true, false, damage, 2,
                Word(code, 0x00CD + speciesOffset), code.AsSpan(0x5815, 40 * 5), random, EpisodeTwoRandomRules.Next);
            if (narrative.Message != 0x77 || narrative.RandomState != 0x2e130a5d)
                throw new NotSupportedException("C2 Carrion Creeper hit narrative differs from the captured native seed.");
            random = narrative.RandomState;
            playerMessage = EpisodeTwoPlayerAttackTextRecovery.ReadCarrionCreeperHit(image, narrative.Message);
        }
        else
        {
            narrative = PlayerAttackNarrativeRules.Choose(false, false, 0, 2,
                Word(code, 0x00CD + speciesOffset), code.AsSpan(0x5766, 35 * 5), random, EpisodeTwoRandomRules.Next);
            if (narrative.Message != 0x1f || narrative.RandomState != 0x478b4167)
                throw new NotSupportedException("C2 Carrion Creeper miss narrative differs from the native fixture.");
            random = narrative.RandomState;
            playerMessage = "You missed the Carrion Creeper!";
        }

        EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 50);
        Put32(data, 0x4FCA, random);
        creeper[10] = (byte)((creeper[10] & 0xf7) | (capturedHit ? 0x85 : 0x84));
        if (capturedHit) creeper[11] &= 0xfd;
        creeper[26] = unchecked((byte)(creeper[26] - 10));
        string creatureMessage = ExecuteCapturedCreeperAttack(image, data, creeper, previousClock);
        creeper[24] = data[0x4E22];
        creeper[25] = data[0x4E23];
        Put32(actors[0], 14, Read32(data, 0x3D0A));
        Put32(actors[1], 14, Read32(data, 0x3D0A));
        if (Read32(creeper, 14) != 0x8fdu || creeper[10] != 0x87 || creeper[21] != 2 ||
            creeper[22] != 12 || creeper[23] != 22 || creeper[24] != 12 || creeper[25] != 23 ||
            SignedWord(data, 0x4E02) != (capturedHit ? 2 : 3) ||
            Read32(data, 0x4FCA) != (capturedHit ? 0xc8d41ff1u : 0xff8a6f42u))
            throw new NotSupportedException("C2 Carrion Creeper player attack and counterattack differ from the complete native result.");
        return playerMessage + "\n" + creatureMessage;
    }

    public static string RunCapturedPlayerMelee(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock)
    {
        byte[] data = world.Player.Data;
        bool south = data[0x4FCE] == 1 && action == 5 && data[0x4E23] == 2 && data[0x4E22] == 11;
        short health = SignedWord(data, 0x4E02);
        ushort modifier = Word(data, 0x4E2E);
        bool initialMelee = data[0x4E23] == 14 && previousClock == 0xc68 && Read32(data, 0x3D0A) == 0xc68 &&
            data[0x4D5B] == 5 && data[0x4D5C] == 3 && data[0x4D5D] == 2 && data[0x4D5E] == 5;
        bool westwardMelee = data[0x4E23] == 19 && previousClock == 0xddf && Read32(data, 0x3D0A) == 0xddf &&
            Read32(data, 0x4FCA) == 1 && data[0x4D5B] == 5 && data[0x4D5C] == 11 &&
            data[0x4D5D] == 0 && data[0x4D5E] == 0;
        bool repeatWestwardMelee = data[0x4E23] == 19 && previousClock == 0xe11 && Read32(data, 0x3D0A) == 0xe11 &&
            Read32(data, 0x4FCA) == 0xe723057a && data[0x4D5B] == 6 && data[0x4D5C] == 0 &&
            data[0x4D5D] == 0 && data[0x4D5E] == 0;
        bool dueWestwardMelee = data[0x4E23] == 19 && previousClock == 0xe43 && Read32(data, 0x3D0A) == 0xe43 &&
            Read32(data, 0x4FCA) == 0x63132a58 && data[0x4D5B] == 6 && data[0x4D5C] == 1 &&
            data[0x4D5D] == 0 && data[0x4D5E] == 0;
        bool postDueLethalMelee = data[0x4E23] == 19 && previousClock == 0xe75 && Read32(data, 0x3D0A) == 0xe75 &&
            Read32(data, 0x4FCA) == 0x22dc176b && data[0x4D5B] == 6 && data[0x4D5C] == 2 &&
            data[0x4D5D] == 0 && data[0x4D5E] == 0;
        bool lethalWestwardMelee = data[0x4E23] == 19 && previousClock == 0xddf && Read32(data, 0x3D0A) == 0xddf &&
            Read32(data, 0x4FCA) == 0x16027008 && data[0x4D5B] == 5 && data[0x4D5C] == 11 &&
            data[0x4D5D] == 0 && data[0x4D5E] == 0;
        bool westHallwayMelee = data[0x4E23] == 2 && data[0x4E22] == 15 && action == 1 &&
            previousClock == 0xdc6 && Read32(data, 0x3D0A) == 0xdc6 && Read32(data, 0x4FCA) == 0xff8a6f42 &&
            data[0x4D5B] == 5 && data[0x4D5C] == 10 && data[0x4D5D] == 2 && data[0x4D5E] == 5;
        bool repeated = repeatWestwardMelee || dueWestwardMelee || postDueLethalMelee;
        if (image.Sha256 != SourceHash || action != (south ? 5 : westHallwayMelee ? 1 : 7) || world.Width != 25 || world.Height != 25 ||
            Word(data, 0x0096) != 2 || south && (health <= 0 || health > SignedWord(data, 0x4E04) ||
            modifier is not (0 or 0xf6) || Read32(data, 0x3D0A) != previousClock) ||
            !south && (data[0x4E22] != 15 || !(initialMelee || westwardMelee || lethalWestwardMelee || repeatWestwardMelee || dueWestwardMelee || postDueLethalMelee || westHallwayMelee) || data[0x4FCE] != 0) ||
            Word(data, 0x4E0A) != 1 || Word(data, 0x4E16) != 0 || Word(data, 0x4E2C) != 0 ||
            Word(data, 0x4D66) != 0 || Word(data, 0x00A6) != 0 || Word(data, 0x4E18) != 0 ||
            Word(data, 0x4E14) != 0 || !south && (modifier != (repeatWestwardMelee || postDueLethalMelee ? 0x00f6 : 0) ||
                health != (postDueLethalMelee ? 2 : repeated || westHallwayMelee ? 6 : 5)) ||
            actors.Length != 3)
            throw new NotSupportedException("C2 player-initiated Huge Ogre melee is recovered only from its captured adjacent level-two state.");

        byte[] ogre = actors[0], sleepingTroll = actors[1], thirdCreature = actors[2];
        int targetCell = south ? Cell(2, 12) : westHallwayMelee ? Cell(data[0x4E23], checked((byte)(data[0x4E22] - 1))) :
            Cell(checked((byte)(data[0x4E23] - 1)), data[0x4E22]);
        byte objectIndex = data[targetCell + 2];
        byte[] code = image.Data(image.Segments[15]);
        int speciesOffset = 19 * 0x12;
        ushort defense = Word(code, 0x00BF + speciesOffset);
        ushort listHandle = Word(data, 0x4FD2);
        int expectedHealth = south ? Word(ogre, 2) : repeated ? 30 : 31;
        bool firstSouth = south && ogre[10] == 0x0f;
        uint expectedDue = south ? Read32(ogre, 14) :
            westHallwayMelee ? 0xddbu : initialMelee ? 0xca5u : postDueLethalMelee ? 0xe96u : repeated ? 0xe4fu : 0xe08u;
        if (south && (expectedHealth is < 1 or > 29 || expectedDue < previousClock || expectedDue - previousClock > 71 ||
                ogre[21] is not (0 or 7) || ogre[26] is not (0 or 0xf6) || EntityDelay(ogre, 50) != 71) ||
            objectIndex == 0 || !world.ObjectHandles.TryGetValue(objectIndex, out ushort objectHandle) ||
            objectHandle != Word(data, 0x4A66 + objectIndex * 2) || !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) ||
            Word(mapObject, 0) != Word(ogre, 28) || !world.Player.Items.TryGetValue(Word(mapObject, 0), out byte[]? linkedOgre) ||
            !ReferenceEquals(linkedOgre, ogre) || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) ||
            Word(list, 0) != 3 || Word(list, 4) != Word(ogre, 28) || Word(list, 6) != Word(sleepingTroll, 28) ||
            Word(list, 8) != Word(thirdCreature, 28) ||
            ogre.Length != 38 || ogre[1] != 19 || Word(ogre, 2) != expectedHealth || Word(ogre, 4) != (south ? 29 : 31) ||
            ogre[10] != (initialMelee || westHallwayMelee || firstSouth ? 0x0f : 0x87) || !south && ogre[21] != (westHallwayMelee ? 3 : 2) ||
            ogre[22] != (south ? 12 : westHallwayMelee ? 14 : 15) || ogre[23] != (south || westHallwayMelee ? (byte)2 : (byte)(data[0x4E23] - 1)) ||
            !south && ogre[26] != (dueWestwardMelee ? 0xf6 : 0) ||
            Read32(ogre, 14) != expectedDue ||
            (!initialMelee && (ogre[25] != (south || westHallwayMelee ? 2 : 19) || ogre[24] != (south ? 11 : 15))) ||
            !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
            sleepingTroll.Length != 38 || sleepingTroll[1] != 13 || sleepingTroll[10] != 0x0e || Read32(sleepingTroll, 14) != previousClock ||
            thirdCreature.Length != 38 || thirdCreature[1] != 95 ||
            (westHallwayMelee ? thirdCreature[10] != 0x0f || thirdCreature[22] != 15 || thirdCreature[23] != 12 || Read32(thirdCreature, 14) != 0xddf :
                thirdCreature[10] != 0x0e || Read32(thirdCreature, 14) != previousClock) ||
            defense != 5)
            throw new NotSupportedException("C2 Huge Ogre melee target or captured creature state differs from the native fixture.");

        int threshold = ((Word(data, 0x4E0A) - defense + 9) * 5 - unchecked((sbyte)ogre[0x1a]) +
            Word(data, 0x4E16) + (1 - Word(data, 0x4D66)) * Word(data, 0x00A6));
        if (threshold < 1) threshold = 1;
        uint initialRandom = Read32(data, 0x4FCA);
        RandomStep hit = EpisodeTwoRandomRules.Next(initialRandom, 100);
        if (threshold != (ogre[26] == 0xf6 ? 35 : 25))
            throw new NotSupportedException("C2 Huge Ogre hit chance outside the captured unarmed player state is not recovered.");
        ushort traits = Word(code, 0xCD + speciesOffset);
        ushort name = (ushort)(Word(code, 0xC32 + 19 * 2) & 0x3fff);
        if (name != 504)
            throw new NotSupportedException("C2 Huge Ogre name lookup differs from the captured native formatter call.");
        uint random = hit.State;
        string message;
        short damage = 0;
        if (hit.Value >= threshold)
        {
            var narrative = PlayerAttackNarrativeRules.Choose(false, false, 0, 2, traits,
                code.AsSpan(0x5766, 35 * 5), random, EpisodeTwoRandomRules.Next);
            message = EpisodeTwoPlayerAttackTextRecovery.ReadHugeOgreMiss(image, narrative.Message);
            random = narrative.RandomState;
        }
        else
        {
            if (Word(data, 0x0090) != (south ? 4 : 2) || Word(data, 0x0092) != 1 || Word(data, 0x0094) != 0)
                throw new NotSupportedException("C2 player damage dice are recovered only for the captured unarmed starter attack.");
            damage = unchecked((short)(Word(data, 0x0092) + Word(data, 0x0094)));
            for (int die = 0; die < Word(data, 0x0092); die++)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(random, Word(data, 0x0090));
                random = roll.State;
                damage = unchecked((short)(damage + roll.Value));
            }
            damage = unchecked((short)(damage + Word(data, 0x4E18)));
            if (damage < 1) damage = 1;

            ushort speciesFlags = Word(code, 0xC7 + speciesOffset);
            ushort playerHandle = Word(data, 0x4EF0);
            if ((speciesFlags & (0x10 | 0x4000)) != 0 || Word(ogre, 2) <= damage || Word(ogre, 2) != expectedHealth ||
                playerHandle == 0 || !world.Player.Items.TryGetValue(playerHandle, out byte[]? player) ||
                player.Length < 0x37 || (south
                    ? !world.Player.Items.TryGetValue(Word(player, 0x35), out var equipped) ||
                      equipped.Length != 22 || equipped[0] != 6 || equipped[1] != 2 || Word(equipped, 18) != 1 || Word(equipped, 20) != 4
                    : Word(player, 0x35) != 0))
                throw new NotSupportedException("C2 Huge Ogre immunity, mitigation, lethal damage or equipped-weapon behavior is not recovered.");

            var narrative = PlayerAttackNarrativeRules.Choose(true, false, damage, 2, traits,
                code.AsSpan(0x5815, 40 * 5), random, EpisodeTwoRandomRules.Next);
            message = EpisodeTwoPlayerAttackTextRecovery.ReadHugeOgreHit(image, narrative.Message);
            random = narrative.RandomState;
        }

        // Native 1028:127e advances by 50 ticks, independent of movement cost scaling.
        const uint elapsed = 50;
        if (lethalWestwardMelee || postDueLethalMelee || westHallwayMelee)
        {
            // Resolve the counterattack before day recovery. Death skips the calendar and later actors.
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3D0A), checked(previousClock + elapsed));
            data[0x4E2E] = 0;
        }
        else if (south) data[0x4E2E] = 0;
        else EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, checked((ushort)elapsed));
        Put32(data, 0x4FCA, random);
        ogre[10] = (byte)((ogre[10] & 0xf7) | 0x84);
        ogre[26] = unchecked((byte)(ogre[26] - 10));
        if (damage != 0) Put(ogre, 2, unchecked((ushort)(Word(ogre, 2) - damage)));
        if (south)
        {
            if (expectedDue - previousClock < elapsed)
            {
                ogre[26] = 0;
                message += "\n" + ResolveOgreAttack(image, data, ogre, southCounter: true);
                if (data[0x4FCE] == 4)
                {
                    Put32(data, 0x3D0A, checked(previousClock + elapsed));
                    return message;
                }
            }
            byte attackModifier = data[0x4E2E];
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, (ushort)elapsed);
            data[0x4E2E] = attackModifier;
        }
        if (!lethalWestwardMelee && !postDueLethalMelee && !westHallwayMelee)
        {
            Put32(sleepingTroll, 14, previousClock + elapsed);
            Put32(thirdCreature, 14, previousClock + elapsed);
        }
        if (westwardMelee || dueWestwardMelee || lethalWestwardMelee || postDueLethalMelee || westHallwayMelee)
        {
            ogre[26] = 0;
            string counterattack = ResolveOgreAttack(image, data, ogre);
            if (westwardMelee && (SignedWord(data, 0x4E02) != 6 || Word(ogre, 2) != 30 || ogre[10] != 0x87 ||
                Read32(ogre, 14) != 0xe4f || ogre[26] != 0 || Read32(data, 0x4FCA) != 0xe723057a ||
                data[0x4e2e] != 0xf6 || Read32(sleepingTroll, 14) != previousClock + elapsed ||
                Read32(thirdCreature, 14) != previousClock + elapsed))
                throw new NotSupportedException("C2 seeded westward Huge Ogre hit and counter-miss differ from the captured native state.");
            if (dueWestwardMelee && (SignedWord(data, 0x4E02) != 2 || Word(ogre, 2) != 30 || ogre[10] != 0x87 ||
                Read32(ogre, 14) != 0xe96 || ogre[26] != 0 || Read32(data, 0x4FCA) != 0x22dc176b ||
                data[0x4e2e] != 0xf6 || data[0x4d5b] != 6 || data[0x4d5c] != 2 ||
                Read32(sleepingTroll, 14) != previousClock + elapsed || Read32(thirdCreature, 14) != previousClock + elapsed))
                throw new NotSupportedException("C2 due Huge Ogre hit differs from the captured post-repeat native state.");
            if (postDueLethalMelee && (SignedWord(data, 0x4E02) != -6 || Word(ogre, 2) != 28 || ogre[10] != 0x87 ||
                Read32(ogre, 14) != 0xedd || ogre[26] != 0 || Read32(data, 0x4FCA) != 0x6e4ec123 ||
                data[0x4e2e] != 0xf6 || data[0x4d5b] != 6 || data[0x4d5c] != 2 || data[0x4FCE] != 4 ||
                !data.AsSpan(0x4E94, 80).StartsWith("Killed by a Huge Ogre\0"u8) ||
                data.AsSpan(0x4E94 + "Killed by a Huge Ogre\0"u8.Length, 80 - "Killed by a Huge Ogre\0"u8.Length).IndexOfAnyExcept((byte)0) >= 0 ||
                Read32(sleepingTroll, 14) != previousClock || Read32(thirdCreature, 14) != previousClock))
                throw new NotSupportedException("C2 Huge Ogre death differs from the captured native damage and phase result.");
            if (lethalWestwardMelee && (SignedWord(data, 0x4E02) != -1 || Word(ogre, 2) != 30 || ogre[10] != 0x87 ||
                Read32(ogre, 14) != 0xe4f || ogre[26] != 0 || Read32(data, 0x4FCA) != 0x33254b60 ||
                data[0x4e2e] != 0xf6 || data[0x4d5b] != 5 || data[0x4d5c] != 11 || data[0x4d5d] != 0 ||
                data[0x4d5e] != 0 || data[0x4FCE] != 4 ||
                !data.AsSpan(0x4E94, 80).StartsWith("Killed by a Huge Ogre\0"u8) ||
                data.AsSpan(0x4E94 + "Killed by a Huge Ogre\0"u8.Length, 80 - "Killed by a Huge Ogre\0"u8.Length).IndexOfAnyExcept((byte)0) >= 0 ||
                Read32(sleepingTroll, 14) != previousClock || Read32(thirdCreature, 14) != previousClock))
                throw new NotSupportedException("C2 default-route Huge Ogre death differs from the captured native damage and phase result.");
            if (westHallwayMelee && (SignedWord(data, 0x4E02) != 0 || Word(ogre, 2) != 30 || ogre[10] != 0x87 ||
                Read32(ogre, 14) != 0xe22 || ogre[26] != 0 || Read32(data, 0x4FCA) != 0x54d3b43d ||
                data[0x4e2e] != 0xf6 || data[0x4d5b] != 5 || data[0x4d5c] != 10 || data[0x4d5d] != 2 || data[0x4d5e] != 5 ||
                data[0x4FCE] != 4 || !data.AsSpan(0x4E94, 80).StartsWith("Killed by a Huge Ogre\0"u8) ||
                data.AsSpan(0x4E94 + "Killed by a Huge Ogre\0"u8.Length, 80 - "Killed by a Huge Ogre\0"u8.Length).IndexOfAnyExcept((byte)0) >= 0 ||
                Read32(sleepingTroll, 14) != previousClock || Read32(thirdCreature, 14) != 0xddf))
                throw new NotSupportedException("C2 west-hallway Huge Ogre counterattack differs from the captured lethal exchange.");
            message += "\n" + counterattack;
        }
        return message;
    }

    public static string? RunSupportedMovementActors(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock, bool importedPartOne = false)
    {
        byte[] data = world.Player.Data;
        uint clock = Read32(data, 0x3D0A);
        uint gameRandom = Read32(data, 0x4FCA);
        if (gameRandom == 0x478b4167 && (previousClock, clock) is (0x68c, 0x6a5) or (0x6a5, 0x6be) or (0x6be, 0x6d7) or (0x6d7, 0x6f0))
        {
            byte[] pursuer = actors[0];
            pursuer[24] = data[0x4E22];
            pursuer[25] = data[0x4E23];
            Put32(actors[1], 14, clock);
            Put32(actors[2], 14, clock);
            if (Read32(pursuer, 14) >= clock) return null;
            var origin = new MapPosition(pursuer[23], pursuer[22]);
            var player = new MapPosition(pursuer[25], pursuer[24]);
            if (MovementRules.GetDistance(origin, player) == 1)
                return ResolveOgreAttack(image, data, pursuer);
            var step = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, player, point =>
            {
                int cell = Cell((byte)point.X, (byte)point.Y);
                return data[cell] == 0x0a && (data[cell + 2] == 0 ||
                    world.MapObjects.TryGetValue(data[cell + 2], out var obj) && Word(obj, 0) == 0);
            }) ?? throw new InvalidDataException("No open floor for the pursuing Huge Ogre.");
            if (data[Cell((byte)step.X, (byte)step.Y) + 2] != 0)
            {
                MoveOntoPile(image, world, pursuer, (byte)step.X, (byte)step.Y);
                return null;
            }
            RelocateOnTerrain(image, world, pursuer, pursuer[23], pursuer[22], (byte)step.X, (byte)step.Y,
                0x0a, previousClock == 0x68c ? (byte)0x20 : (byte)0x22, 0x0a, 0x22);
            return null;
        }
        if (image.Sha256 == SourceHash && action == 7 && gameRandom == 0x86e68001 &&
            ((data[0x4E23], data[0x4E22], previousClock, clock) is (15, 21, 0x722, 0x73b) or
                (14, 21, 0x73b, 0x754) or (13, 21, 0x754, 0x76d) or (12, 21, 0x76d, 0x786)))
            return RunFreshWandRatManPursuitContinuation(image, world, actors, action, previousClock, clock, gameRandom);
        bool ratManPursuit = IsFreshWandRatManPursuit(image, data, action, previousClock, clock, gameRandom);
        string? wandApproachMessage = RunFreshWandRatManApproach(image, world, actors, action, previousClock, clock, gameRandom);
        if (wandApproachMessage is not null || ratManPursuit || IsFreshWandRatManQuietApproach(image, data, action, previousClock, clock, gameRandom))
            return wandApproachMessage;
        if (TryRunClockOnlyDefaultActors(image, data, actors)) return null;
        if (action == 1 && data[0x4E23] == 12 && data[0x4E22] is >= 5 and <= 23 &&
            previousClock == 0xd17u + (uint)(23 - data[0x4E22]) * 25u + (data[0x4E22] <= 17 ? 25u : 0u) &&
            clock == previousClock + (data[0x4E22] == 18 ? 50u : 25u) && gameRandom == 0xff8a6f42u)
        {
            if (actors.Length != 6 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock))
                throw new NotSupportedException("C2 re-entered level-two creature clocks differ from the captured archway step.");
            foreach (byte[] actor in actors) Put32(actor, 14, clock);
            return null;
        }
        if (importedPartOne && data[0x4FCE] == 1 &&
            IsImportedModeOneEncounterResult(data, action, previousClock, clock, gameRandom))
            return RunImportedModeOneEncounterResult(image, world, actors, action, previousClock, clock, gameRandom);
        byte[] ogre = actors[0];
        byte[] eastRoomCreature = actors[2];
        int westReturnIndex = 22 - data[0x4E23];
        bool westReturn = action == 7 && data[0x4E22] == 15 && westReturnIndex is >= 0 and < 20 &&
            previousClock == WestReturnClocks[westReturnIndex] && clock == WestReturnClocks[westReturnIndex + 1];
        bool westHallwayApproach = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (2, 15, 7, 0xdadu, 0xdc6u);
        bool westRoomNorth = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (3, 14, 1, 0xdadu, 0xdc6u);
        bool westRoomEastStep = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (4, 14, 3, 0xdc6u, 0xddfu);
        bool westRoomSouthEastStep = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (5, 15, 4, 0xddfu, 0xdf8u);
        bool northEastFirst = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (6, 15, 3, 0xdf8u, 0xe11u);
        bool northEastSecond = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (7, 15, 3, 0xe11u, 0xe2au);
        bool northEastThird = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (8, 15, 3, 0xe2au, 0xe43u);
        bool northEastAttack = (data[0x4E23], data[0x4E22], action, previousClock, clock) == (9, 15, 3, 0xe43u, 0xe5cu);
        bool southCorridorReturn = action == 5 && data[0x4E23] == 12 && data[0x4E22] is >= 6 and <= 23 &&
            previousClock == 0xb0au + (uint)(data[0x4E22] - 6) * 25 && clock == previousClock + 25 &&
            gameRandom == 0x22dc176b;
        bool levelTwoExitReturn = (data[0x4E23], data[0x4E22], action, previousClock, clock, gameRandom) ==
            (12, 24, 5, 0xcccu, 0xce5u, 0x22dc176bu);
        bool returnedLevelTwoExitStep = (data[0x4E23], data[0x4E22], action, previousClock, clock, gameRandom) ==
            (12, 1, 5, 0xce5u, 0xfe0cu, 0x22dc176bu);
        if (returnedLevelTwoExitStep)
        {
            if (actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock))
                throw new NotSupportedException("C2 post-return creature clocks differ from the captured first southward step.");
            foreach (byte[] actor in actors) Put32(actor, 14, clock);
            return null;
        }
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock, gameRandom) ==
            (12, 0, (ushort)1, 0xcfeu, 0xd17u, 0x22dc176bu))
        {
            if (actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock))
                throw new NotSupportedException("C2 returned level-two creature clocks differ from the captured stair re-entry.");
            foreach (byte[] actor in actors) Put32(actor, 14, clock);
            return null;
        }
        if (levelTwoExitReturn)
        {
            if (actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock))
                throw new NotSupportedException("C2 level-two archway return actor clocks differ from the captured native turn.");
            foreach (byte[] actor in actors) Put32(actor, 14, clock);
            return null;
        }
        if (southCorridorReturn)
        {
            if (actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock) ||
                !actors[0].AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                !actors[2].AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }))
                throw new NotSupportedException("C2 south-corridor return actor clocks differ from the captured native turn.");
            foreach (byte[] actor in actors) Put32(actor, 14, clock);
            return data[0x4E22] == 23 ? "You feel a sense of relief as you pass under the archway!" : null;
        }
        if (westReturn)
        {
            var expected = WestReturnCreeper[westReturnIndex];
            byte[] creeper = eastRoomCreature;
            uint random = Read32(data, 0x4FCA);
            uint expectedRandom = westReturnIndex == 19 ? 0x68a99345u : 0x80693c54u;
            if (image.Sha256 != SourceHash || random != expectedRandom || SignedWord(data, 0x4E02) != 6 ||
                data[0x4E2E] != 0 || data[0x4E2F] != 0 || ogre[1] != 19 || ogre[10] != 0x0e ||
                ogre[22] != 13 || ogre[23] != 1 || Read32(ogre, 14) != previousClock ||
                actors[1][1] != 13 || actors[1][10] != 0x0e || actors[1][22] != 22 || actors[1][23] != 18 ||
                Read32(actors[1], 14) != previousClock || creeper[1] != 95 || creeper[10] != 0x0f ||
                creeper[21] != expected.Heading || creeper[22] != expected.Y || creeper[23] != expected.X ||
                creeper[24] != expected.TargetY || creeper[25] != expected.TargetX || Read32(creeper, 14) != expected.Clock ||
                !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }))
                throw new NotSupportedException("C2 west-hallway return differs from its captured native actor, clock or RNG state.");

            if (westReturnIndex != 19) Put32(ogre, 14, clock);
            Put32(actors[1], 14, clock);
            var next = WestReturnCreeper[Math.Min(westReturnIndex + 1, WestReturnCreeper.Length - 1)];
            creeper[24] = next.TargetY; creeper[25] = next.TargetX;
            if (Read32(creeper, 14) == previousClock)
            {
                (byte FromX, byte FromY, byte ToX, byte ToY, byte FromTile, byte FromFlags, byte Tile, byte Flags) move = data[0x4E23] switch
                {
                    21 => (23, 14, 22, 15, 0x0a, 0x22, 0x0a, 0x22),
                    19 => (22, 15, 21, 15, 0x0a, 0x22, 0x0a, 0x22),
                    17 => (21, 15, 20, 15, 0x0a, 0x22, 0x0a, 0x22),
                    15 => (20, 15, 19, 15, 0x0a, 0x22, 0x0a, 0x22),
                    13 => (19, 15, 18, 15, 0x0a, 0x22, 0x11, 0x02),
                    11 => (18, 15, 17, 15, 0x11, 0x02, 0x01, 0x02),
                    9 => (17, 15, 16, 15, 0x01, 0x02, 0x01, 0x02),
                    7 => (16, 15, 15, 15, 0x01, 0x02, 0x01, 0x02),
                    5 => (15, 15, 14, 15, 0x01, 0x02, 0x01, 0x02),
                    4 => (14, 15, 13, 15, 0x01, 0x02, 0x01, 0x02),
                    _ => throw new NotSupportedException("C2 west-hallway Creeper relocation is outside its captured route."),
                };
                RelocateCapturedCreature(image, world, creeper, move.FromX, move.FromY, move.ToX, move.ToY,
                    move.FromTile, move.FromFlags, move.Tile, move.Flags, expected.Clock,
                    unchecked(expected.Clock + (uint)EntityDelay(creeper, 50)));
            }

            if (westReturnIndex is 18 or 19)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
                ushort expectedValue = westReturnIndex == 18 ? (ushort)0 : (ushort)1;
                uint expectedState = westReturnIndex == 18 ? 0x68a99345u : 0xff8a6f42u;
                if (roll.Value != expectedValue || roll.State != expectedState)
                    throw new NotSupportedException("C2 west-hallway species19 wake RNG differs from the captured native draw.");
                Put32(data, 0x4FCA, roll.State);
            }

            if (westReturnIndex == 19)
            {
                if (ogre[10] != 0x0e || Read32(ogre, 14) != previousClock ||
                    !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }))
                    throw new NotSupportedException("C2 west-hallway species19 wake differs from its sleeping native record.");
                ogre[10] |= 1;
                ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
                RelocateCapturedCreature(image, world, ogre, 1, 13, 2, 14, 0x0a, 0x20, 0x0a, 0x22,
                    previousClock, 0xddb);
                if (ogre[10] != 0x0f || ogre[21] != 3 || ogre[24] != 15 || ogre[25] != 3 ||
                    Read32(ogre, 14) != 0xddb || Read32(data, 0x4FCA) != 0xff8a6f42)
                    throw new NotSupportedException("C2 west-hallway species19 wake result differs from the native actor record.");
            }

            var actual = westReturnIndex == 19 ? WestReturnCreeper[westReturnIndex] : next;
            if (creeper[21] != actual.Heading || creeper[22] != actual.Y || creeper[23] != actual.X ||
                creeper[24] != actual.TargetY || creeper[25] != actual.TargetX || Read32(creeper, 14) != actual.Clock ||
                Read32(actors[1], 14) != clock || Read32(data, 0x4FCA) != (westReturnIndex >= 18 ?
                    (westReturnIndex == 18 ? 0x68a99345u : 0xff8a6f42u) : 0x80693c54u))
                throw new NotSupportedException("C2 west-hallway return result differs from the captured native records.");
            return null;
        }
        if (westHallwayApproach)
        {
            byte[] troll = actors[1], creeper = eastRoomCreature;
            if (image.Sha256 != SourceHash || Read32(data, 0x4FCA) != 0xff8a6f42 || SignedWord(data, 0x4E02) != 6 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
                ogre[24] != 15 || ogre[25] != 3 || Read32(ogre, 14) != 0xddb ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != previousClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 6 || creeper[22] != 15 || creeper[23] != 13 ||
                creeper[24] != 0xff || creeper[25] != 18 || Read32(creeper, 14) != previousClock ||
                data[Cell(13, 15)] != 0x01 || data[Cell(13, 15) + 1] != 0x02 || data[Cell(12, 15)] != 0x01 ||
                data[Cell(12, 15) + 1] != 0x02 || data[Cell(12, 15) + 2] != 0)
                throw new NotSupportedException("C2 post-wake westward movement differs from its captured actor and cell state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock);
            RelocateCapturedCreature(image, world, creeper, 13, 15, 12, 15, 0x01, 0x02, 0x01, 0x02,
                previousClock, 0xddf);
            if (ogre[24] != 15 || ogre[25] != 2 || Read32(ogre, 14) != 0xddb ||
                Read32(troll, 14) != clock || creeper[22] != 15 || creeper[23] != 12 ||
                creeper[21] != 6 || Read32(creeper, 14) != 0xddf || Read32(data, 0x4FCA) != 0xff8a6f42)
                throw new NotSupportedException("C2 post-wake westward movement result differs from its native capture.");
            return null;
        }
        if (westRoomNorth)
        {
            byte[] troll = actors[1], creeper = eastRoomCreature;
            if (image.Sha256 != SourceHash || Read32(data, 0x4FCA) != 0xff8a6f42 || SignedWord(data, 0x4E02) != 6 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
                ogre[24] != 15 || ogre[25] != 3 || Read32(ogre, 14) != 0xddb ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != previousClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 6 || creeper[22] != 15 || creeper[23] != 13 ||
                creeper[24] != 0xff || creeper[25] != 18 || Read32(creeper, 14) != previousClock ||
                data[Cell(13, 15)] != 0x01 || data[Cell(13, 15) + 1] != 0x02 || data[Cell(12, 15)] != 0x01 ||
                data[Cell(12, 15) + 1] != 0x02 || data[Cell(12, 15) + 2] != 0)
                throw new NotSupportedException("C2 northward west-room movement differs from its captured actors, cells or RNG state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock);
            RelocateCapturedCreature(image, world, creeper, 13, 15, 12, 15, 0x01, 0x02, 0x01, 0x02,
                previousClock, 0xddf);
            if (ogre[24] != 14 || ogre[25] != 3 || Read32(ogre, 14) != 0xddb || Read32(troll, 14) != clock ||
                creeper[22] != 15 || creeper[23] != 12 || creeper[21] != 6 || Read32(creeper, 14) != 0xddf ||
                Read32(data, 0x4FCA) != 0xff8a6f42)
                throw new NotSupportedException("C2 northward west-room movement result differs from its native capture.");
            return null;
        }
        if (westRoomEastStep)
        {
            byte[] troll = actors[1], creeper = eastRoomCreature;
            if (image.Sha256 != SourceHash || Read32(data, 0x4FCA) != 0xff8a6f42 || SignedWord(data, 0x4E02) != 6 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
                ogre[24] != 14 || ogre[25] != 3 || Read32(ogre, 14) != 0xddb ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != previousClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 6 || creeper[22] != 15 || creeper[23] != 12 ||
                creeper[24] != 0xff || creeper[25] != 18 || Read32(creeper, 14) != clock ||
                data[Cell(2, 14)] != 0x0a || data[Cell(2, 14) + 1] != 0x22 || data[Cell(2, 14) + 2] != 42 ||
                data[Cell(3, 14)] != 0x0a || data[Cell(3, 14) + 1] != 0x22 || data[Cell(3, 14) + 2] != 0 ||
                data[Cell(12, 15)] != 0x01 || data[Cell(12, 15) + 1] != 0x02 || data[Cell(12, 15) + 2] != 44)
                throw new NotSupportedException("C2 eastward Ogre-room movement differs from its captured actors, cells or RNG state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            RelocateCapturedCreature(image, world, ogre, 2, 14, 3, 14, 0x0a, 0x22, 0x0a, 0x22,
                0xddbu, 0xe22);
            Put32(troll, 14, clock);
            if (ogre[21] != 2 || ogre[24] != 14 || ogre[25] != 4 || Read32(ogre, 14) != 0xe22 ||
                Read32(troll, 14) != clock || creeper[23] != 12 || Read32(creeper, 14) != 0xddf ||
                Read32(data, 0x4FCA) != 0xff8a6f42)
                throw new NotSupportedException("C2 eastward Ogre-room movement result differs from its native capture.");
            return null;
        }
        if (westRoomSouthEastStep)
        {
            byte[] troll = actors[1], creeper = eastRoomCreature;
            if (image.Sha256 != SourceHash || Read32(data, 0x4FCA) != 0xff8a6f42 || SignedWord(data, 0x4E02) != 6 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[21] != 2 || ogre[22] != 14 || ogre[23] != 3 ||
                ogre[24] != 14 || ogre[25] != 4 || Read32(ogre, 14) != 0xe22 ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != previousClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 6 || creeper[22] != 15 || creeper[23] != 12 ||
                creeper[24] != 0xff || creeper[25] != 18 || Read32(creeper, 14) != previousClock ||
                data[Cell(12, 15)] != 0x01 || data[Cell(12, 15) + 1] != 0x02 || data[Cell(12, 15) + 2] != 44 ||
                data[Cell(11, 15)] != 0x01 || data[Cell(11, 15) + 1] != 0x02 || data[Cell(11, 15) + 2] != 0)
                throw new NotSupportedException("C2 southeast Ogre-room movement differs from its captured actors, cells or RNG state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock);
            RelocateCapturedCreature(image, world, creeper, 12, 15, 11, 15, 0x01, 0x02, 0x01, 0x02,
                previousClock, 0xe11);
            if (ogre[24] != 15 || ogre[25] != 5 || Read32(ogre, 14) != 0xe22 || Read32(troll, 14) != clock ||
                creeper[22] != 15 || creeper[23] != 11 || creeper[21] != 6 || Read32(creeper, 14) != 0xe11 ||
                Read32(data, 0x4FCA) != 0xff8a6f42)
                throw new NotSupportedException("C2 southeast Ogre-room movement result differs from its native capture.");
            return null;
        }
        if (northEastFirst || northEastSecond || northEastThird || northEastAttack)
        {
            byte[] troll = actors[1], creeper = eastRoomCreature;
            if (image.Sha256 != SourceHash || Read32(data, 0x4FCA) != 0xff8a6f42 ||
                SignedWord(data, 0x4E02) != 7 || data[0x4E2E] != 0 || data[0x4E2F] != 0 || data[0x4FCE] != 0 ||
                ogre[1] != 19 || ogre[10] != 0x0f || ogre[22] != (northEastFirst || northEastSecond ? 14 : 15) ||
                ogre[23] != (northEastFirst || northEastSecond ? 3 : 4) || ogre[24] != 15 ||
                ogre[25] != (northEastFirst ? 5 : 6) || Read32(ogre, 14) != (northEastFirst || northEastSecond ? 0xe22u : 0xe69u) ||
                troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 || Read32(troll, 14) != previousClock ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[22] != 15 ||
                creeper[23] != (northEastFirst || northEastSecond ? 11 : 10) ||
                Read32(creeper, 14) != (northEastFirst || northEastSecond ? 0xe11u : 0xe43u))
                throw new NotSupportedException("C2 west-room eastward continuation differs from its captured player, actor, clock or RNG state.");

            string? message = null;
            if (northEastFirst)
            {
                ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            }
            else if (northEastSecond)
            {
                RelocateCapturedCreature(image, world, ogre, 3, 14, 4, 15, 0x0a, 0x22, 0x0a, 0x22,
                    0xe22, 0xe69);
                RelocateCapturedCreature(image, world, creeper, 11, 15, 10, 15, 0x01, 0x02, 0x01, 0x02,
                    0xe11, 0xe43);
            }
            else if (northEastThird)
            {
                creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            }
            else
            {
                message = ExecuteCapturedCreeperAttack(image, data, creeper, previousClock);
                creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
                if (data[0x4D5B] != 6 || data[0x4D5C] != 1 || data[0x4D5D] != 2 || data[0x4D5E] != 5)
                    throw new NotSupportedException("C2 Carrion Creeper death differs from its captured pre-death calendar state.");
                data[0x4D5D] = data[0x4D5E] = 0;
            }

            Put32(troll, 14, clock);
            byte expectedOgreX = northEastFirst ? (byte)3 : (byte)4;
            byte expectedOgreY = northEastFirst ? (byte)14 : (byte)15;
            byte expectedCreeperX = northEastFirst ? (byte)11 : (byte)10;
            byte expectedCreeperTargetX = northEastFirst || northEastSecond ? (byte)18 : northEastThird ? (byte)8 : (byte)9;
            byte expectedCreeperTargetY = northEastFirst || northEastSecond ? (byte)0xff : (byte)15;
            uint expectedCreeperClock = northEastFirst ? 0xe11u : northEastAttack ? 0xe75u : 0xe43u;
            if (ogre[22] != expectedOgreY || ogre[23] != expectedOgreX || ogre[24] != 15 || ogre[25] != 6 ||
                Read32(ogre, 14) != (northEastFirst ? 0xe22u : 0xe69u) ||
                Read32(troll, 14) != clock || creeper[22] != 15 || creeper[23] != expectedCreeperX ||
                creeper[24] != expectedCreeperTargetY || creeper[25] != expectedCreeperTargetX ||
                Read32(creeper, 14) != expectedCreeperClock ||
                Read32(data, 0x4FCA) != (northEastAttack ? 0xce4821b8u : 0xff8a6f42u) ||
                SignedWord(data, 0x4E02) != (northEastAttack ? -1 : 7) || data[0x4E2E] != (northEastAttack ? 0xf6 : 0) ||
                data[0x4FCE] != (northEastAttack ? 4 : 0) ||
                (northEastAttack && !data.AsSpan(0x4E94, 80).StartsWith("Killed by a Carrion Creeper\0"u8)))
                throw new NotSupportedException("C2 west-room eastward continuation result differs from its native actor, health, RNG or death state.");
            return message;
        }
        bool easternRoomEastEdge = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 12, 3, 0xb3cu, 0xb55u);
        bool easternRoomSouthExitPursuitStart = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 13, 5, 0xb55u, 0xb6eu);
        bool easternRoomSouthExitWait = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 14, 5, 0xb6eu, 0xb87u);
        bool easternRoomSouthExitPursuit = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 15, 5, 0xb87u, 0xba0u);
        if (easternRoomEastEdge)
        {
            byte[] creeper = eastRoomCreature;
            if (Read32(data, 0x4FCA) != 0x80693c54 || SignedWord(data, 0x4E02) != 5 || data[0x4E2E] != 0 ||
                creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 || creeper[22] != 12 || creeper[23] != 21 ||
                creeper[24] != 12 || creeper[25] != 22 || Read32(creeper, 14) != clock ||
                !creeper.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }) ||
                actors[0][10] != 0x0e || actors[1][10] != 0x0e ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 east-room edge turn differs from its captured native state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[24] != 12 || creeper[25] != 23 || Read32(creeper, 14) != clock ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 east-room edge turn differs from the native target refresh.");
            return null;
        }
        if (easternRoomSouthExitPursuitStart)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 12 || creeper[23] != 21 || creeper[24] != 12 || creeper[25] != 23 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward exit differs from its captured due state.");
            RelocateCapturedCreature(image, world, creeper, 21, 12, 22, 13,
                0x0a, 0x22, 0x2e, 0x22, previousClock, 0xb87);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[21] != 3 || creeper[22] != 13 || creeper[23] != 22 ||
                creeper[24] != 13 || creeper[25] != 23 || Read32(creeper, 14) != 0xb87 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward exit differs from its captured pursuit result.");
            return null;
        }
        if (easternRoomSouthExitWait)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 13 || creeper[23] != 22 || creeper[24] != 13 || creeper[25] != 23 ||
                Read32(creeper, 14) != clock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward exit wait differs from its captured state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 13 || creeper[23] != 22 || creeper[24] != 14 || creeper[25] != 23 ||
                Read32(creeper, 14) != clock || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward exit wait differs from its target refresh.");
            return null;
        }
        if (easternRoomSouthExitPursuit)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 13 || creeper[23] != 22 || creeper[24] != 14 || creeper[25] != 23 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward exit pursuit differs from its captured due state.");
            RelocateCapturedCreature(image, world, creeper, 22, 13, 23, 14,
                0x2e, 0x22, 0x0a, 0x22, previousClock, 0xbb9);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[21] != 3 || creeper[22] != 14 || creeper[23] != 23 ||
                creeper[24] != 15 || creeper[25] != 23 || Read32(creeper, 14) != 0xbb9 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward exit pursuit differs from its native record.");
            return null;
        }
        bool easternRoomApproach = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 14, 1, 0x880u, 0x899u);
        bool easternRoomWake = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 13, 1, 0x899u, 0x8b2u);
        bool easternRoomQuiet = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 12, 1, 0x8b2u, 0x8cbu);
        bool easternRoomAttack = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 11, 1, 0x8cbu, 0x8e4u);
        bool easternRoomCooldown = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 10, 1, 0x8e4u, 0x8fdu);
        bool easternRoomPursuit = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (23, 9, 1, 0x8fdu, 0x916u);
        bool easternRoomWestMove = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (22, 9, 7, 0x916u, 0x92fu);
        bool easternRoomWestPursuit = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (21, 9, 7, 0x92fu, 0x948u);
        bool easternRoomWestWait = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (20, 9, 7, 0x948u, 0x961u);
        bool easternRoomWestPursuitNext = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 9, 7, 0x961u, 0x97au);
        bool easternRoomSouthWait = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 10, 5, 0x97au, 0x993u);
        bool easternRoomSouthPursuit = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 11, 5, 0x993u, 0x9acu);
        bool easternRoomSouthCooldown = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 12, 5, 0x9acu, 0x9c5u);
        bool easternRoomEastPursuit = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (20, 12, 3, 0x9c5u, 0x9deu);
        bool easternRoomEastWait = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (21, 12, 3, 0x9deu, 0x9f7u);
        bool easternRoomEastPursuitNext = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (22, 12, 3, 0x9f7u, 0xa10u);
        bool easternRoomNorthWait = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (22, 11, 1, 0xa10u, 0xa29u);
        bool easternRoomNorthPursuit = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (22, 10, 1, 0xa29u, 0xa42u);
        bool easternRoomNorthTargetRefresh = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (22, 9, 1, 0xa42u, 0xa5bu);
        bool easternRoomWestAfterWall = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (21, 9, 7, 0xa5bu, 0xa74u);
        bool easternRoomSouthWaitAfterWall = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 10, 5, 0xaa6u, 0xabfu);
        bool easternRoomSouthPursuitAfterWall = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 11, 5, 0xabfu, 0xad8u);
        bool easternRoomWestWaitAfterWall = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (20, 9, 7, 0xa74u, 0xa8du);
        bool easternRoomWestPursuitAfterWall = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 9, 7, 0xa8du, 0xaa6u);
        bool easternRoomSouthBoundaryWait = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (19, 12, 5, 0xad8u, 0xaf1u);
        bool easternRoomEastPursuitAfterSouth = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (20, 12, 3, 0xaf1u, 0xb0au);
        bool easternRoomEastBoundaryWaitAfterSouth = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (21, 12, 3, 0xb0au, 0xb23u);
        bool easternRoomEastPursuitAgainAfterSouth = (data[0x4E23], data[0x4E22], action, previousClock, clock) ==
            (22, 12, 3, 0xb23u, 0xb3cu);
        if (easternRoomApproach || easternRoomWake)
        {
            uint random = Read32(data, 0x4FCA);
            RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
            uint expectedRandom = easternRoomApproach ? 0x22dc176bu : 0x2eda2fb0u;
            ushort expectedValue = easternRoomApproach ? (ushort)0 : (ushort)1;
            if (image.Sha256 != SourceHash || random != expectedRandom || roll.Value != expectedValue ||
                roll.State != (easternRoomApproach ? 0x2eda2fb0u : 0xc8d41ff1u) ||
                eastRoomCreature[1] != 95 || eastRoomCreature[10] != 0x0e || eastRoomCreature[21] != 0xff ||
                eastRoomCreature[22] != 11 || eastRoomCreature[23] != 21 || eastRoomCreature[24] != 0xff ||
                eastRoomCreature[25] != 0xff || !eastRoomCreature.AsSpan(34, 4).SequenceEqual(new byte[] { 0x02, 0, 0, 0x26 }) ||
                Read32(eastRoomCreature, 14) != previousClock)
                throw new NotSupportedException("C2 species95 east-room wake differs from the captured native RNG or sleeping record.");

            Put32(ogre, 14, clock);
            Put32(actors[1], 14, clock);
            Put32(data, 0x4FCA, roll.State);
            if (easternRoomApproach)
            {
                Put32(eastRoomCreature, 14, clock);
                return null;
            }

            eastRoomCreature[10] |= 1;
            eastRoomCreature[24] = data[0x4E22];
            eastRoomCreature[25] = data[0x4E23];
            RelocateCapturedCreature(image, world, eastRoomCreature, 21, 11, 22, 12,
                0x0a, 0x20, 0x2e, 0x22, previousClock, 0x8cb);
            if (eastRoomCreature[10] != 0x0f || eastRoomCreature[21] != 3 ||
                eastRoomCreature[24] != 13 || eastRoomCreature[25] != 23 ||
                Read32(data, 0x4FCA) != 0xc8d41ff1 || Read32(eastRoomCreature, 14) != 0x8cb)
                throw new NotSupportedException("C2 species95 wake result differs from the native east-room trace.");
            return null;
        }
        if (easternRoomQuiet || easternRoomAttack || easternRoomCooldown)
        {
            byte[] creeper = actors[2];
            byte targetY = easternRoomQuiet ? (byte)13 : easternRoomAttack ? (byte)12 : (byte)11;
            byte heading = easternRoomCooldown ? (byte)1 : (byte)3;
            uint expectedRandom = easternRoomCooldown ? 0x80693c54u : 0xc8d41ff1u;
            short playerHealth = easternRoomCooldown ? (short)4 : (short)10;
            uint expectedCreeperClock = easternRoomCooldown ? 0x8fdu : 0x8cbu;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != heading ||
                creeper[24] != targetY || creeper[25] != 23 || Read32(creeper, 14) != expectedCreeperClock ||
                Read32(data, 0x4FCA) != expectedRandom || SignedWord(data, 0x4E02) != playerHealth ||
                data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper east-room turn differs from the captured adjacent state.");
            string? message = null;
            if (easternRoomAttack) message = ExecuteCapturedCreeperAttack(image, data, creeper, previousClock);
            creeper[24] = data[0x4E22];
            creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock);
            Put32(actors[1], 14, clock);
            if (!easternRoomAttack && Read32(data, 0x4FCA) != expectedRandom)
                throw new NotSupportedException("C2 Carrion Creeper quiet turn changed the native RNG state.");
            return message;
        }
        if (easternRoomPursuit)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 1 ||
                creeper[24] != 10 || creeper[25] != 23 || Read32(creeper, 14) != previousClock ||
                Read32(data, 0x4FCA) != 0x80693c54 || SignedWord(data, 0x4E02) != 4 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper pursuit differs from the captured east-room state.");
            RelocateCapturedCreature(image, world, creeper, 22, 12, 23, 11,
                0x2e, 0x22, 0x0a, 0x22, previousClock, 0x92f);
            creeper[24] = data[0x4E22];
            creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock);
            Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 1 || creeper[22] != 11 || creeper[23] != 23 ||
                creeper[24] != 9 || creeper[25] != 23 || Read32(creeper, 14) != 0x92f ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper pursuit result differs from the native east-room trace.");
            return null;
        }
        if (easternRoomWestAfterWall)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 1 ||
                creeper[22] != 11 || creeper[23] != 22 || creeper[24] != 9 || creeper[25] != 22 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper westward turn after the north wall differs from its captured native state.");
            RelocateCapturedCreature(image, world, creeper, 22, 11, 21, 10,
                0x2e, 0x22, 0x0a, 0x22, previousClock, 0xa8d);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 7 || creeper[22] != 10 || creeper[23] != 21 ||
                creeper[24] != 9 || creeper[25] != 21 || Read32(creeper, 14) != 0xa8d ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper westward turn after the north wall differs from its native record.");
            return null;
        }
        if (easternRoomWestWaitAfterWall)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 10 || creeper[23] != 21 || creeper[24] != 9 || creeper[25] != 21 ||
                Read32(creeper, 14) != 0xa8d || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper westward wait after the north wall differs from its captured native state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 10 || creeper[23] != 21 || creeper[24] != 9 || creeper[25] != 20 ||
                Read32(creeper, 14) != 0xa8d || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper westward wait after the north wall differs from its native record.");
            return null;
        }
        if (easternRoomWestPursuitAfterWall)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 10 || creeper[23] != 21 || creeper[24] != 9 || creeper[25] != 20 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper westward pursuit after the north wall differs from its captured native state.");
            RelocateCapturedCreature(image, world, creeper, 21, 10, 20, 9,
                0x0a, 0x22, 0x0a, 0x22, previousClock, 0xabf);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 7 || creeper[22] != 9 || creeper[23] != 20 ||
                creeper[24] != 9 || creeper[25] != 19 || Read32(creeper, 14) != 0xabf ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper westward pursuit after the north wall differs from its native record.");
            return null;
        }
        if (easternRoomSouthWaitAfterWall)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 9 || creeper[23] != 20 || creeper[24] != 9 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0xabf || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward wait after the north wall differs from its captured native state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 9 || creeper[23] != 20 || creeper[24] != 10 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0xabf || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward wait after the north wall differs from its native record.");
            return null;
        }
        if (easternRoomSouthPursuitAfterWall)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 9 || creeper[23] != 20 || creeper[24] != 10 || creeper[25] != 19 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward pursuit after the north wall differs from its captured native state.");
            RelocateCapturedCreature(image, world, creeper, 20, 9, 19, 10,
                0x0a, 0x22, 0x0a, 0x22, previousClock, 0xaf1);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 5 || creeper[22] != 10 || creeper[23] != 19 ||
                creeper[24] != 11 || creeper[25] != 19 || Read32(creeper, 14) != 0xaf1 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward pursuit after the north wall differs from its native record.");
            return null;
        }
        if (easternRoomSouthBoundaryWait)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 5 ||
                creeper[22] != 10 || creeper[23] != 19 || creeper[24] != 11 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0xaf1 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward wait after the north wall differs from its captured native state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 10 || creeper[23] != 19 || creeper[24] != 12 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0xaf1 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward wait after the north wall differs from its native record.");
            return null;
        }
        if (easternRoomEastPursuitAfterSouth)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 5 ||
                creeper[22] != 10 || creeper[23] != 19 || creeper[24] != 12 || creeper[25] != 19 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper eastward pursuit after the south wall differs from its captured native state.");
            RelocateCapturedCreature(image, world, creeper, 19, 10, 20, 11,
                0x0a, 0x22, 0x2e, 0x22, previousClock, 0xb23);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 3 || creeper[22] != 11 || creeper[23] != 20 ||
                creeper[24] != 12 || creeper[25] != 20 || Read32(creeper, 14) != 0xb23 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper eastward pursuit after the south wall differs from its native record.");
            return null;
        }
        if (easternRoomEastBoundaryWaitAfterSouth)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 11 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 20 ||
                Read32(creeper, 14) != 0xb23 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper eastward wait after the south wall differs from its captured native state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 11 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 21 ||
                Read32(creeper, 14) != 0xb23 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper eastward wait after the south wall differs from its native record.");
            return null;
        }
        if (easternRoomEastPursuitAgainAfterSouth)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 11 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 21 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper eastward pursuit after the south wall differs from its captured native state.");
            RelocateCapturedCreature(image, world, creeper, 20, 11, 21, 12,
                0x2e, 0x22, 0x0a, 0x22, previousClock, 0xb55);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 3 || creeper[22] != 12 || creeper[23] != 21 ||
                creeper[24] != 12 || creeper[25] != 22 || Read32(creeper, 14) != 0xb55 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper eastward pursuit after the south wall differs from its native record.");
            return null;
        }
        if (easternRoomWestMove)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 1 ||
                creeper[22] != 11 || creeper[23] != 23 || creeper[24] != 9 || creeper[25] != 23 ||
                Read32(creeper, 14) != 0x92f || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 4 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper westward turn differs from its captured wait state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 11 || creeper[23] != 23 || creeper[24] != 9 || creeper[25] != 22 ||
                Read32(creeper, 14) != 0x92f || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper westward wait result differs from the native east-room trace.");
            return null;
        }
        if (easternRoomWestPursuit)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 1 ||
                creeper[22] != 11 || creeper[23] != 23 || creeper[24] != 9 || creeper[25] != 22 ||
                Read32(creeper, 14) != 0x92f || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 4 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper due westward turn differs from its captured route state.");
            RelocateCapturedCreature(image, world, creeper, 23, 11, 22, 10,
                0x0a, 0x22, 0x2e, 0x22, previousClock, 0x961);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 7 || creeper[22] != 10 || creeper[23] != 22 ||
                creeper[24] != 9 || creeper[25] != 21 || Read32(creeper, 14) != 0x961 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper due westward pursuit differs from its native record.");
            return null;
        }
        if (easternRoomWestWait)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 10 || creeper[23] != 22 || creeper[24] != 9 || creeper[25] != 21 ||
                Read32(creeper, 14) != clock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper westward wait differs from its captured native route state.");
            creeper[24] = data[0x4E22];
            creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock);
            Put32(actors[1], 14, clock);
            if (creeper[22] != 10 || creeper[23] != 22 || creeper[24] != 9 || creeper[25] != 20 ||
                Read32(creeper, 14) != 0x961 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper westward wait result differs from the native route.");
            return null;
        }
        if (easternRoomWestPursuitNext)
        {
            byte[] creeper = actors[2];
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 10 || creeper[23] != 22 || creeper[24] != 9 || creeper[25] != 20 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper due westward pursuit differs from its captured follow-up state.");
            RelocateCapturedCreature(image, world, creeper, 22, 10, 21, 9,
                0x2e, 0x22, 0x0a, 0x22, previousClock, 0x993);
            creeper[24] = data[0x4E22];
            creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock);
            Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 7 || creeper[22] != 9 || creeper[23] != 21 ||
                creeper[24] != 9 || creeper[25] != 19 || Read32(creeper, 14) != 0x993 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper due westward pursuit result differs from its native record.");
            return null;
        }
        if (easternRoomSouthWait)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 9 || creeper[23] != 21 || creeper[24] != 9 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0x993 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward wait differs from its captured route state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 9 || creeper[23] != 21 || creeper[24] != 10 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0x993 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward wait result differs from the native route.");
            return null;
        }
        if (easternRoomSouthPursuit)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 7 ||
                creeper[22] != 9 || creeper[23] != 21 || creeper[24] != 10 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0x993 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper due southward pursuit differs from its captured state.");
            RelocateCapturedCreature(image, world, creeper, 21, 9, 20, 10,
                0x0a, 0x22, 0x2e, 0x22, previousClock, 0x9c5);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 5 || creeper[22] != 10 || creeper[23] != 20 ||
                creeper[24] != 11 || creeper[25] != 19 || Read32(creeper, 14) != 0x9c5 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward pursuit result differs from native.");
            return null;
        }
        if (easternRoomSouthCooldown)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 5 ||
                creeper[22] != 10 || creeper[23] != 20 || creeper[24] != 11 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0x9c5 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper southward cooldown differs from its captured route state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 10 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0x9c5 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper southward cooldown result differs from the native route.");
            return null;
        }
        if (easternRoomEastPursuit)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 5 ||
                creeper[22] != 10 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 19 ||
                Read32(creeper, 14) != 0x9c5 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper eastward pursuit differs from its captured route state.");
            RelocateCapturedCreature(image, world, creeper, 20, 10, 20, 11,
                0x2e, 0x22, 0x2e, 0x22, previousClock, 0x9f7);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 4 || creeper[22] != 11 || creeper[23] != 20 ||
                creeper[24] != 12 || creeper[25] != 20 || Read32(creeper, 14) != 0x9f7 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper eastward pursuit result differs from native.");
            return null;
        }
        if (easternRoomEastWait)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 4 ||
                creeper[22] != 11 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 20 ||
                Read32(creeper, 14) != 0x9f7 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper eastward wait differs from its captured route state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 11 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 21 ||
                Read32(creeper, 14) != 0x9f7 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper eastward wait result differs from the native route.");
            return null;
        }
        if (easternRoomEastPursuitNext)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 4 ||
                creeper[22] != 11 || creeper[23] != 20 || creeper[24] != 12 || creeper[25] != 21 ||
                Read32(creeper, 14) != 0x9f7 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper next eastward pursuit differs from its captured route state.");
            RelocateCapturedCreature(image, world, creeper, 20, 11, 21, 12,
                0x2e, 0x22, 0x0a, 0x22, previousClock, 0xa29);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 3 || creeper[22] != 12 || creeper[23] != 21 ||
                creeper[24] != 12 || creeper[25] != 22 || Read32(creeper, 14) != 0xa29 ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper next eastward pursuit result differs from native.");
            return null;
        }
        if (easternRoomNorthWait)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 12 || creeper[23] != 21 || creeper[24] != 12 || creeper[25] != 22 ||
                Read32(creeper, 14) != 0xa29 || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper northward wait differs from its captured route state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 12 || creeper[23] != 21 || creeper[24] != 11 || creeper[25] != 22 ||
                Read32(creeper, 14) != 0xa29 || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper northward wait result differs from the native route.");
            return null;
        }
        if (easternRoomNorthPursuit)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 3 ||
                creeper[22] != 12 || creeper[23] != 21 || creeper[24] != 11 || creeper[25] != 22 ||
                Read32(creeper, 14) != previousClock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper northward pursuit differs from its captured route state.");
            RelocateCapturedCreature(image, world, creeper, 21, 12, 22, 11,
                0x0a, 0x22, 0x2e, 0x22, previousClock, 0xa5b);
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[10] != 0x0f || creeper[21] != 1 || creeper[22] != 11 || creeper[23] != 22 ||
                creeper[24] != 10 || creeper[25] != 22 || Read32(creeper, 14) != 0xa5b ||
                Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper northward pursuit result differs from the native route.");
            return null;
        }
        if (easternRoomNorthTargetRefresh)
        {
            byte[] creeper = eastRoomCreature;
            if (creeper[1] != 95 || creeper[10] != 0x0f || creeper[21] != 1 ||
                creeper[22] != 11 || creeper[23] != 22 || creeper[24] != 10 || creeper[25] != 22 ||
                Read32(creeper, 14) != clock || Read32(data, 0x4FCA) != 0x80693c54 ||
                SignedWord(data, 0x4E02) != 5 || data[0x4e2e] != 0 ||
                Read32(actors[0], 14) != previousClock || Read32(actors[1], 14) != previousClock)
                throw new NotSupportedException("C2 Carrion Creeper northward target refresh differs from its captured route state.");
            creeper[24] = data[0x4E22]; creeper[25] = data[0x4E23];
            Put32(actors[0], 14, clock); Put32(actors[1], 14, clock);
            if (creeper[22] != 11 || creeper[23] != 22 || creeper[24] != 9 || creeper[25] != 22 ||
                Read32(creeper, 14) != 0xa5b || Read32(data, 0x4FCA) != 0x80693c54)
                throw new NotSupportedException("C2 Carrion Creeper northward target refresh result differs from the native route.");
            return null;
        }
        foreach (byte[] actor in actors.Skip(1)) Put32(actor, 14, clock);
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock) is (19, 15, 7, 0xdc6, 0xddf))
        {
            if (Read32(data, 0x4FCA) != 0x16027008 || SignedWord(data, 0x4E02) != 5 ||
                ogre[10] != 0x87 || ogre[23] != 18 || ogre[22] != 15 || ogre[21] != 2 ||
                ogre[25] != 20 || ogre[24] != 15 || ogre[26] != 0 || Read32(ogre, 14) != 0xe08 ||
                !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
                actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre westward approach differs from the captured x20 to x19 state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            return null;
        }
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock) is
            (16, 15, 3, 0xcb3, 0xccc) or (17, 15, 3, 0xccc, 0xce5) or
            (18, 15, 3, 0xce5, 0xcfe) or (19, 15, 3, 0xcfe, 0xd17) or
            (20, 15, 3, 0xd17, 0xd30) or (21, 15, 3, 0xd30, 0xd49) or
            (22, 15, 3, 0xd49, 0xd62) or (23, 15, 3, 0xd62, 0xd7b))
        {
            if (Read32(data, 0x4FCA) != 0x16027008 || SignedWord(data, 0x4E02) != 5 ||
                data[0x4E2E] != 0 || data[0x4E2F] != 0 || ogre[10] != 0x87 || ogre[21] != 2 || ogre[26] != 0)
                throw new NotSupportedException("C2 Huge Ogre post-melee pursuit differs from the captured route state.");
            if (clock is 0xccc or 0xce5)
            {
                if (ogre[23] != 14 || ogre[22] != 15 || Read32(ogre, 14) != 0xcec)
                    throw new NotSupportedException("C2 Huge Ogre target update is recovered only before its captured pursuit move.");
                ogre[24] = 15; ogre[25] = data[0x4E23];
            }
            else if (clock is 0xcfe or 0xd49 or 0xd7b)
            {
                (byte FromX, uint Before, uint After) move = clock switch
                {
                    0xcfe => (14, 0xcec, 0xd33),
                    0xd49 => (15, 0xd33, 0xd7a),
                    0xd7b => (16, 0xd7a, 0xdc1),
                    _ => throw new InvalidOperationException("Unsupported post-melee pursuit move."),
                };
                RelocateCapturedCreature(image, world, ogre, move.FromX, 15, (byte)(move.FromX + 1), 15,
                    0x01, 0x02, 0x01, 0x02, move.Before, move.After);
                if (clock == 0xd7b) ogre[24] = 0xff;
            }
            (byte X, uint ActorClock, byte TargetX, byte TargetY) expected = clock switch
            {
                0xccc => (14, 0xcec, 16, 15),
                0xce5 => (14, 0xcec, 17, 15),
                0xcfe or 0xd17 or 0xd30 => (15, 0xd33, 17, 15),
                0xd49 or 0xd62 => (16, 0xd7a, 17, 15),
                0xd7b => (17, 0xdc1, 17, 0xff),
                0xdc6 => (18, 0xe08, 20, 15),
                _ => throw new InvalidOperationException("Unsupported post-melee pursuit result clock."),
            };
            if (ogre[23] != expected.X || ogre[22] != 15 || ogre[21] != 2 ||
                Read32(ogre, 14) != expected.ActorClock || ogre[25] != expected.TargetX || ogre[24] != expected.TargetY ||
                Read32(data, 0x4FCA) != 0x16027008 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre post-melee pursuit result differs from the native route.");
            return null;
        }
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock) is
            (22, 15, 7, 0xd7b, 0xd94) or (21, 15, 7, 0xd94, 0xdad) or (20, 15, 7, 0xdad, 0xdc6))
        {
            if (Read32(data, 0x4FCA) != 0x16027008 || SignedWord(data, 0x4E02) != 5 ||
                data[0x4E2E] != 0 || data[0x4E2F] != 0 || ogre[10] != 0x87 || ogre[21] != 2 || ogre[26] != 0)
                throw new NotSupportedException("C2 Huge Ogre westward pursuit requires the captured post-melee route state.");
            if (clock == 0xdc6)
            {
                RelocateCapturedCreature(image, world, ogre, 17, 15, 18, 15, 0x01, 0x02, 0x11, 0x02, 0xdc1, 0xe08);
                ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            }
            (byte X, uint ActorClock, byte TargetX, byte TargetY) expected = clock switch
            {
                0xd94 or 0xdad => (17, 0xdc1, 17, 0xff),
                0xdc6 => (18, 0xe08, 20, 15),
                _ => throw new InvalidOperationException("Unsupported post-melee westward pursuit clock."),
            };
            if (ogre[23] != expected.X || ogre[22] != 15 || ogre[21] != 2 ||
                Read32(ogre, 14) != expected.ActorClock || ogre[25] != expected.TargetX || ogre[24] != expected.TargetY ||
                Read32(data, 0x4FCA) != 0x16027008 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre westward pursuit result differs from the captured native trace.");
            return null;
        }
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock) is
            (2, 13, 5, 0x916, 0x92f) or (2, 14, 5, 0x92f, 0x948) or (2, 15, 5, 0x948, 0x961) or
            (3, 15, 3, 0x961, 0x97a) or (4, 15, 3, 0x97a, 0x993) or (5, 15, 3, 0x993, 0x9ac) or
            (6, 15, 3, 0x9ac, 0x9c5) or (7, 15, 3, 0x9c5, 0x9de) or (8, 15, 3, 0x9de, 0x9f7) or
            (9, 15, 3, 0x9f7, 0xa10) or (10, 15, 3, 0xa10, 0xa29))
        {
            if (data[0x4E23] <= 6) { ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23]; }
            (byte FromX, byte FromY, byte ToX, byte ToY, byte FromTile, byte FromFlags, byte Tile, byte Flags, uint Before, uint After)? relocation = clock switch
            {
                0x961 => (3, 13, 2, 14, 0x0a, 0x22, 0x0a, 0x22, 0x951, 0x998),
                0x9ac => (2, 14, 3, 15, 0x0a, 0x22, 0x0a, 0x22, 0x998, 0x9df),
                0x9f7 => (3, 15, 4, 15, 0x0a, 0x22, 0x0a, 0x22, 0x9df, 0xa26),
                0xa29 => (4, 15, 5, 15, 0x0a, 0x22, 0x11, 0x02, 0xa26, 0xa6d),
                _ => null,
            };
            if (relocation is { } move)
                RelocateCapturedCreature(image, world, ogre, move.FromX, move.FromY, move.ToX, move.ToY,
                    move.FromTile, move.FromFlags, move.Tile, move.Flags, move.Before, move.After);
            (byte X, byte Y, byte Heading, uint ActorClock, byte MemoryX, byte MemoryY, short Health) expected = clock switch
            {
                0x92f => (3, 13, 7, 0x951, 2, 13, 3),
                0x948 => (3, 13, 7, 0x951, 2, 14, 3),
                0x961 => (2, 14, 5, 0x998, 2, 15, 4),
                0x97a => (2, 14, 5, 0x998, 3, 15, 4),
                0x993 => (2, 14, 5, 0x998, 4, 15, 4),
                0x9ac => (3, 15, 3, 0x9df, 5, 15, 4),
                0x9c5 or 0x9de => (3, 15, 3, 0x9df, 6, 15, 4),
                0x9f7 or 0xa10 => (4, 15, 2, 0xa26, 6, 15, 4),
                0xa29 => (5, 15, 2, 0xa6d, 6, 15, 4),
                _ => throw new NotSupportedException("C2 Huge Ogre post-miss pursuit clock is not recovered."),
            };
            if (ogre[23] != expected.X || ogre[22] != expected.Y || ogre[21] != expected.Heading ||
                Read32(ogre, 14) != expected.ActorClock || ogre[25] != expected.MemoryX || ogre[24] != expected.MemoryY ||
                Read32(data, 0x4FCA) != 0xf18af3aa || SignedWord(data, 0x4E02) != expected.Health ||
                data[0x4E2E] != 0 || data[0x4E2F] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre pursuit after its captured second miss differs from the native route.");
            return null;
        }
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock) is
            (11, 15, 3, 0xa29, 0xa42) or (12, 15, 3, 0xa42, 0xa5b) or (13, 15, 3, 0xa5b, 0xa74) or
            (14, 15, 3, 0xa74, 0xa8d) or (15, 15, 3, 0xa8d, 0xaa6) or (16, 15, 3, 0xaa6, 0xabf) or
            (17, 15, 3, 0xabf, 0xad8) or (18, 15, 3, 0xad8, 0xb0a) or (19, 15, 3, 0xb0a, 0xb23) or
            (20, 15, 3, 0xb23, 0xb3c) or (21, 15, 3, 0xb3c, 0xb55) or (22, 15, 3, 0xb55, 0xb6e) or
            (23, 15, 3, 0xb6e, 0xb87))
        {
            if (data[0x4E23] >= 13) ogre[24] = 0xff;
            (byte FromX, byte ToX, byte FromTile, byte ToTile, uint Before, uint After)? relocation = clock switch
            {
                0xa74 => (5, 6, 0x11, 0x01, 0xa6d, 0xab4),
                0xabf => (6, 7, 0x01, 0x01, 0xab4, 0xafb),
                0xb0a => (7, 8, 0x01, 0x01, 0xafb, 0xb42),
                0xb55 => (8, 9, 0x01, 0x01, 0xb42, 0xb89),
                _ => null,
            };
            if (relocation is { } move)
                RelocateCapturedCreature(image, world, ogre, move.FromX, 15, move.ToX, 15,
                    move.FromTile, 2, move.ToTile, 2, move.Before, move.After);
            (byte X, byte Heading, uint ActorClock, byte MemoryY) expected = clock switch
            {
                0xa42 or 0xa5b => (5, 2, 0xa6d, 15),
                0xa74 or 0xa8d or 0xaa6 => (6, 2, 0xab4, 0xff),
                0xabf or 0xad8 => (7, 2, 0xafb, 0xff),
                0xb0a or 0xb23 or 0xb3c => (8, 2, 0xb42, 0xff),
                0xb55 or 0xb6e or 0xb87 => (9, 2, 0xb89, 0xff),
                _ => throw new NotSupportedException("C2 Huge Ogre eastern pursuit clock is not recovered."),
            };
            if (ogre[23] != expected.X || ogre[22] != 15 || ogre[21] != expected.Heading ||
                Read32(ogre, 14) != expected.ActorClock || ogre[25] != 6 || ogre[24] != expected.MemoryY ||
                Read32(data, 0x4FCA) != 0xf18af3aa || SignedWord(data, 0x4E02) != 4 ||
                data[0x4E2E] != 0 || data[0x4E2F] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre eastern pursuit differs from the captured native hallway turn.");
            return null;
        }
        if ((data[0x4E23], data[0x4E22], action, previousClock, clock) is
            (22, 15, 7, 0xb87, 0xba0) or (21, 15, 7, 0xba0, 0xbb9) or (20, 15, 7, 0xbb9, 0xbd2) or
            (19, 15, 7, 0xbd2, 0xbeb) or (18, 15, 7, 0xbeb, 0xc04) or (17, 15, 7, 0xc04, 0xc1d) or
            (16, 15, 7, 0xc1d, 0xc36) or (15, 15, 7, 0xc36, 0xc4f) or (14, 15, 7, 0xc4f, 0xc68))
        {
            if (data[0x4E23] <= 15) { ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23]; }
            (byte FromX, byte ToX, uint Before, uint After)? relocation = clock switch
            {
                0xba0 => (9, 10, 0xb89, 0xbd0),
                0xbd2 => (10, 11, 0xbd0, 0xc17),
                0xc1d => (11, 12, 0xc17, 0xc5e),
                0xc68 => (12, 13, 0xc5e, 0xca5),
                _ => null,
            };
            if (relocation is { } move)
                RelocateCapturedCreature(image, world, ogre, move.FromX, 15, move.ToX, 15,
                    0x01, 2, 0x01, 2, move.Before, move.After);
            (byte X, uint ActorClock, byte MemoryX, byte MemoryY, short Health) expected = clock switch
            {
                0xba0 => (10, 0xbd0, 6, 0xff, 4),
                0xbb9 => (10, 0xbd0, 6, 0xff, 5),
                0xbd2 or 0xbeb or 0xc04 => (11, 0xc17, 6, 0xff, 5),
                0xc1d or 0xc36 => (12, 0xc5e, 6, 0xff, 5),
                0xc4f => (12, 0xc5e, 15, 15, 5),
                0xc68 => (13, 0xca5, 14, 15, 5),
                _ => throw new NotSupportedException("C2 Huge Ogre western pursuit clock is not recovered."),
            };
            if (ogre[23] != expected.X || ogre[22] != 15 || ogre[21] != 2 ||
                Read32(ogre, 14) != expected.ActorClock || ogre[25] != expected.MemoryX || ogre[24] != expected.MemoryY ||
                Read32(data, 0x4FCA) != 0xf18af3aa || SignedWord(data, 0x4E02) != expected.Health ||
                data[0x4E2E] != 0 || data[0x4E2F] != 0 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                throw new NotSupportedException("C2 Huge Ogre western pursuit differs from the captured native hallway turn.");
            return null;
        }
        if (importedPartOne && data[0x4FCE] == 1 && gameRandom == 0x64dc014d &&
            (data[0x4E23], data[0x4E22], action) is (3, >= 10 and <= 13, 1) or (2, 10, 7) or (2, 11, 5) &&
            clock == previousClock + 25 && ogre[10] == 0x0f && SignedWord(data, 0x4e02) == 3)
        {
            ogre[24] = data[0x4E22];
            ogre[25] = data[0x4E23];
            uint due = Read32(ogre, 14);
            if (due < clock)
            {
                RelocateOnTerrain(image, world, ogre, ogre[23], ogre[22], ogre[25],
                    (byte)(ogre[22] - 1), 0x0a, 0x22, 0x0a, 0x22);
            }
            return null;
        }
        bool earlyWake = importedPartOne && data[0x4FCE] == 1 && data[0x4E23] == 4 && gameRandom == 0x2eda2fb0;
        if ((data[0x4E23] == 3 || earlyWake) && data[0x4E22] == 15 && (ogre[10] & 1) == 0)
        {
            uint random = Read32(data, 0x4FCA);
            RandomStep wakeRoll = EpisodeTwoRandomRules.Next(random, 2);
            if (action != 7 || random != 0x2eda2fb0 || wakeRoll.Value != 1 || wakeRoll.State != 0xc8d41ff1 ||
                clock != previousClock + 25 || Read32(ogre, 14) != previousClock ||
                ogre[22] != 13 || ogre[23] != 1 || ogre[10] != 0x0e)
                throw new NotSupportedException("C2 Huge Ogre wake outside its captured RNG and movement state is not recovered.");
            Put32(data, 0x4FCA, wakeRoll.State);
            int oldCell = Cell(ogre[23], ogre[22]), newCell = Cell(2, 14);
            byte objectIndex = data[oldCell + 2];
            ushort objectHandle = Word(data, 0x4A66 + objectIndex * 2);
            if (objectIndex == 0 || data[newCell + 2] != 0 || !world.ObjectHandles.TryGetValue(objectIndex, out ushort mappedHandle) ||
                mappedHandle != objectHandle || !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) ||
                Word(mapObject, 0) != Word(ogre, 28))
                throw new NotSupportedException("C2 Huge Ogre wake relocation is recovered only for its captured empty destination cell.");
            data[oldCell + 2] = 0; data[newCell + 2] = objectIndex;
            ogre[10] |= 1; ogre[21] = Heading(image, 2, 14, ogre[23], ogre[22]);
            ogre[22] = 14; ogre[23] = 2; ogre[24] = 15; ogre[25] = data[0x4E23];
            Put32(ogre, 14, unchecked(Read32(ogre, 14) + (uint)EntityDelay(ogre, 50)));
            if (ogre[10] != 0x0f || ogre[21] != 3 || Read32(ogre, 14) != previousClock + 71 ||
                ogre[22] != 14 || ogre[23] != 2 || ogre[24] != 15 || ogre[25] != data[0x4E23] ||
                Read32(data, 0x4FCA) != 0xc8d41ff1)
                throw new NotSupportedException("C2 Huge Ogre wake result differs from the native capture.");
            return null;
        }
        if ((ogre[10] & 1) != 0)
        {
            if (data[0x4E23] == 15 && data[0x4E22] == 15 && action == 3 &&
                previousClock == 0xc9a && clock == 0xcb3)
            {
                if (Read32(data, 0x4FCA) != 0x16027008 || BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 5 ||
                    ogre[10] != 0x87 || ogre[23] != 13 || ogre[22] != 15 || Read32(ogre, 14) != 0xca5)
                    throw new NotSupportedException("C2 Huge Ogre movement after the captured player melee differs from the native state.");
                RelocateCapturedCreature(image, world, ogre, 13, 15, 14, 15, 0x01, 0x02, 0x01, 0x02, 0xca5, 0x0cec);
                ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23]; ogre[26] = 0;
                if (ogre[10] != 0x87 || ogre[21] != 2 || ogre[22] != 15 || ogre[23] != 14 ||
                    ogre[24] != 15 || ogre[25] != 15 || ogre[26] != 0 || Read32(ogre, 14) != 0x0cec ||
                    Read32(data, 0x4FCA) != 0x16027008 || actors[1][10] != 0x0e || actors[2][10] != 0x0e ||
                    Read32(actors[1], 14) != clock || Read32(actors[2], 14) != clock)
                    throw new NotSupportedException("C2 Huge Ogre follow-up movement result differs from the native trace.");
                return null;
            }
            if (data[0x4E23] == 3 && data[0x4E22] == 10)
            {
                if (action != 1 || previousClock != 0x8b2 || clock != 0x8cb ||
                    Read32(data, 0x4FCA) != 0x64dc014d || ogre[22] != 14 || ogre[23] != 2 ||
                    ogre[24] != 11 || ogre[25] != 3 || Read32(ogre, 14) != 0x8c3 ||
                    data[0x4E24] != 11 || data[0x4E25] != 3 ||
                    BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 3 || data[0x4e2e] != 0 || data[0x4e2f] != 0)
                    throw new NotSupportedException("C2 Huge Ogre chase outside its captured target, clock and post-hit state is not recovered.");

                int oldCell = Cell(ogre[23], ogre[22]), newCell = Cell(3, 13);
                byte objectIndex = data[oldCell + 2];
                ushort objectHandle = Word(data, 0x4a66 + objectIndex * 2);
                if (objectIndex == 0 || data[newCell + 2] != 0 || data[newCell] != 0x0a || data[newCell + 1] != 0x22 ||
                    !world.ObjectHandles.TryGetValue(objectIndex, out ushort mappedHandle) || mappedHandle != objectHandle ||
                    !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) || Word(mapObject, 0) != Word(ogre, 28))
                    throw new NotSupportedException("C2 Huge Ogre chase relocation is recovered only for its captured empty destination cell.");

                data[oldCell + 2] = 0; data[newCell + 2] = objectIndex;
                ogre[22] = 13; ogre[23] = 3;
                ogre[21] = Heading(image, 3, 13, 2, 14);
                ogre[24] = data[0x4e24]; ogre[25] = data[0x4e25];
                Put32(ogre, 14, unchecked(Read32(ogre, 14) + (uint)EntityDelay(ogre, 50)));
                if (ogre[21] != 1 || ogre[24] != 11 || ogre[25] != 3 || Read32(ogre, 14) != 0x90a ||
                    Read32(data, 0x4FCA) != 0x64dc014d)
                    throw new NotSupportedException("C2 Huge Ogre chase differs from the captured native relocation.");
                return null;
            }

            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            if (data[0x4E23] == 3 && data[0x4E22] is 14 or 15 && Read32(ogre, 14) >= clock)
            {
                if (action != (data[0x4E22] == 15 ? 7 : 1) || clock != previousClock + 25 || Read32(ogre, 14) != clock + 21 || Read32(data, 0x4FCA) != 0xc8d41ff1 ||
                    ogre[24] != data[0x4E22] || ogre[25] != 3)
                    throw new NotSupportedException("C2 Huge Ogre approach action is not recovered.");
                return null;
            }
            if (data[0x4E23] == 3 && data[0x4E22] is 13 or 14 && Read32(ogre, 14) < clock)
            {
                if (action != 1 || clock != previousClock + 25 || Read32(ogre, 14) != clock - 4 || Read32(data, 0x4FCA) != 0xc8d41ff1 ||
                    ogre[24] != data[0x4E22] || ogre[25] != 3)
                    throw new NotSupportedException("C2 Huge Ogre attack action is not recovered.");
                string message = ResolveOgreAttack(image, data, ogre);
                if (Read32(data, 0x4FCA) != 0x64dc014d || SignedWord(data, 0x4E02) != 3 ||
                    data[0x4E2E] != 0xf6 || data[0x4E2F] != 0 || Read32(ogre, 14) != clock + 67 ||
                    ogre[21] != (data[0x4E22] == 14 ? 2 : 1) || ogre[24] != data[0x4E22] || ogre[25] != 3)
                    throw new NotSupportedException("C2 Huge Ogre attack result differs from the native capture.");
                return message;
            }
            if (data[0x4E23] == 2 && data[0x4E22] == 12 && Read32(ogre, 14) < clock)
            {
                if (action != 5 || previousClock != 0x8fd || clock != 0x916 ||
                    Read32(data, 0x4FCA) != 0x64dc014d || ogre[22] != 13 || ogre[23] != 3 ||
                    ogre[24] != 12 || ogre[25] != 2 || Read32(ogre, 14) != 0x90a ||
                    data[0x4E24] != 11 || data[0x4E25] != 2 ||
                    BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 3 || data[0x4e2e] != 0 || data[0x4e2f] != 0)
                    throw new NotSupportedException("C2 Huge Ogre's second attack is recovered only for the captured southward approach and RNG state.");
                string message = ResolveOgreAttack(image, data, ogre);
                if (Read32(data, 0x4FCA) != 0xf18af3aa || SignedWord(data, 0x4E02) != 3 ||
                    data[0x4e2e] != 0xf6 || data[0x4e2f] != 0 || Read32(ogre, 14) != 0x951 ||
                    ogre[21] != 7 || ogre[24] != 12 || ogre[25] != 2)
                    throw new NotSupportedException("C2 Huge Ogre miss differs from the captured native attack result.");
                return message;
            }
            if (data[0x4E23] == 3 && data[0x4E22] is 11 or 12)
            {
                uint expectedPrevious = data[0x4E22] == 12 ? 0x880u : 0x899u;
                uint expectedClock = data[0x4E22] == 12 ? 0x899u : 0x8b2u;
                if (action != 1 || previousClock != expectedPrevious || clock != expectedClock ||
                    Read32(data, 0x4FCA) != 0x64dc014d || ogre[22] != 14 || ogre[23] != 2 ||
                    Read32(ogre, 14) != 0x8c3 || ogre[24] != data[0x4E22] || ogre[25] != 3 ||
                    BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 3 || data[0x4e2e] != 0 || data[0x4e2f] != 0)
                    throw new NotSupportedException("C2 Huge Ogre retreat is recovered only for the two captured cooldown steps.");
                return null;
            }
            if (data[0x4E23] == 2 && data[0x4E22] is 10 or 11)
            {
                uint expectedPrevious = data[0x4E22] == 10 ? 0x8cbu : 0x8e4u;
                uint expectedClock = data[0x4E22] == 10 ? 0x8e4u : 0x8fdu;
                ushort expectedAction = data[0x4E22] == 10 ? (ushort)7 : (ushort)5;
                if (action != expectedAction || previousClock != expectedPrevious || clock != expectedClock ||
                    Read32(data, 0x4FCA) != 0x64dc014d || ogre[22] != 13 || ogre[23] != 3 ||
                    Read32(ogre, 14) != 0x90a || ogre[24] != data[0x4E22] || ogre[25] != 2 ||
                    BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x4e02)) != 3 || data[0x4e2e] != 0 || data[0x4e2f] != 0)
                    throw new NotSupportedException("C2 Huge Ogre retreat is recovered only for its captured west/south movement steps.");
                return null;
            }
            throw new NotSupportedException("C2 Huge Ogre turn outside the captured attacks and movement steps is not recovered.");
        }
        Put32(ogre, 14, clock);
        if (data[0x4E23] == 4 && data[0x4E22] == 15)
        {
            uint random = Read32(data, 0x4FCA);
            RandomStep wakeRoll = EpisodeTwoRandomRules.Next(random, 2);
            if (action != 7 || clock != previousClock + 25 || random != 0x22dc176b ||
                wakeRoll.Value != 0 || wakeRoll.State != 0x2eda2fb0 || ogre[10] != 0x0e ||
                ogre[22] != 13 || ogre[23] != 1 || Read32(ogre, 14) != clock ||
                ogre[24] != 0xff || ogre[25] != 0xff)
                throw new NotSupportedException("C2 Huge Ogre wake approach differs from the native capture.");
            Put32(data, 0x4FCA, wakeRoll.State);
        }
        return null;
    }

    internal static bool TryRunClockOnlyDefaultActors(NeImage image, byte[] data, byte[][] actors, bool allowActiveDefault = false)
    {
        if (image.Sha256 != SourceHash || !CanRunClockOnlyDefaultActors(image, data, actors, allowActiveDefault)) return false;
        uint clock = Read32(data, 0x3D0A);
        uint random = Read32(data, 0x4FCA);
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte[] tileData = image.Data(image.Segments[17]);
        foreach (byte[] actor in actors)
        {
            if (actor[1] == 97)
            {
                uint due = Read32(actor, 14);
                if (due < clock && (actor[10] & 1) == 0) Put32(actor, 14, clock);
                else if (!EpisodeTwoCreatureMovementRules.TryRunSpecies97NoDueTurn(data, actor, creatureCode, tileData))
                    throw new InvalidDataException("C2 species97 actor left the verified no-due turn branch.");
                random = Read32(data, 0x4FCA);
            }
            else if (actor[1] is >= 35 and <= 58)
            {
                if (!EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(data, actor, creatureCode, tileData, ref random))
                    throw new InvalidDataException("C2 common actor left the verified no-wake clock-sync branch.");
            }
            else if (actor[1] is 1 or 66)
            {
                if (!EpisodeTwoCreatureMovementRules.TryRunCustomClockOnlyTurn(data, actor, creatureCode, tileData, ref random))
                    throw new InvalidDataException($"C2 species{actor[1]} actor left the verified no-due clock-sync branch.");
            }
            else if ((actor[10] & 1) == 0) Put32(actor, 14, clock);
            if (data[0x4FCE] == 4) break;
        }
        Put32(data, 0x4FCA, random);
        return true;
    }

    internal static string RunMagicArrowOgreRetaliation(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, uint previousClock, ushort ogreHealth = 25, short playerHealth = 10)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash)
            throw new InvalidDataException("C2 Magic Arrow actor recovery requires the supplied episode-two executable.");
        if (world.Width != 25 || world.Height != 25)
            throw new NotSupportedException("C2 Magic Arrow actor time requires the captured 25-by-25 level-two map.");
        if (world.MapObjects.Count != 44 || world.ObjectHandles.Count != 44)
            throw new NotSupportedException("C2 Magic Arrow actor time requires the captured level-two map objects.");
        if (actors.Length != 3)
            throw new NotSupportedException($"C2 Magic Arrow actor time requires the captured three-creature roster, got {actors.Length}.");
        if (Word(data, 0x0096) != 2 || data[0x4E23] != 2 || data[0x4E22] != 13 || previousClock != 0x65a)
            throw new NotSupportedException("C2 Magic Arrow actor time requires the captured level-two player position and clock source.");
        if (SignedWord(data, 0x4E02) != playerHealth || data[0x4FCE] != 1)
            throw new NotSupportedException("C2 Magic Arrow actor time requires the captured player health and pending-cast phase.");
        if (Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) !=
            "071499e51c5d52e0ac2b6305e09051883f15923257321d025dbc40b397d2313a")
            throw new NotSupportedException("C2 Magic Arrow actor time is recovered only for its captured adjacent Huge Ogre encounter.");
        if (Read32(data, 0x3D0A) != 0x68c || Read32(data, 0x4FCA) != 0x22dc176b)
            throw new NotSupportedException("C2 Magic Arrow clock or RNG differs from the captured adjacent Huge Ogre encounter.");

        byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
        if (ogre.Length != 38 || ogre[1] != 19 || Word(ogre, 2) != ogreHealth || Word(ogre, 4) != 31 ||
            ogre[10] != 0x87 || Read32(ogre, 14) != previousClock || ogre[19] != 0 || ogre[21] != 0xff ||
            ogre[22] != 13 || ogre[23] != 1 || ogre[24] != 13 || ogre[25] != 2 || ogre[26] != 0xf6 ||
            !ogre.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
            troll.Length != 38 || troll[1] != 13 || troll[10] != 0x0e || Read32(troll, 14) != previousClock ||
            creeper.Length != 38 || creeper[1] != 95 || creeper[10] != 0x0e || Read32(creeper, 14) != previousClock ||
            (ogre[27] & 3) != 0 || actors.Skip(1).Any(actor => actor[0] == ogre[0] && actor[1] == ogre[1]))
            throw new NotSupportedException("C2 Magic Arrow Huge Ogre or linked-actor state differs from the captured native trace.");

        ogre[26] = 0;
        string message = ResolveOgreAttack(image, data, ogre);
        if (SignedWord(data, 0x4E02) != playerHealth - 9 || Read32(data, 0x4FCA) != 0x478b4167 ||
            Word(ogre, 2) != ogreHealth || Read32(ogre, 14) != 0x6a1 || ogre[21] != 2 || ogre[26] != 0)
            throw new NotSupportedException("C2 Magic Arrow Huge Ogre retaliation differs from the captured native attack.");
        if (data[0x4FCE] == 4) return message;
        Put32(troll, 14, 0x68c);
        Put32(creeper, 14, 0x68c);
        return message;
    }

    internal static void RunColdBallOgrePursuit(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[][] actors, uint previousClock, ushort ogreHealth = 15, short manaAfter = 94)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 ||
            world.MapObjects.Count != 44 || world.ObjectHandles.Count != 44 || actors.Length != 3 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 3 || data[0x4E22] != 14 || previousClock != 0x65a ||
            Read32(data, 0x3D0A) != 0x68c || Read32(data, 0x4FCA) != 0x22dc176b ||
            SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E06) != manaAfter || data[0x4FCE] != 1 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) !=
                "071499e51c5d52e0ac2b6305e09051883f15923257321d025dbc40b397d2313a")
            throw new NotSupportedException("C2 area-spell actor time is recovered only for the captured level-two Huge Ogre blast.");

        byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
        if (ogre.Length != 38 || ogre[1] != 19 || Word(ogre, 2) != ogreHealth || Word(ogre, 4) != 31 ||
            ogre[10] != 0x87 || Read32(ogre, 14) != previousClock || ogre[21] != 0xff ||
            ogre[22] != 13 || ogre[23] != 1 || ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0xf6 ||
            troll.Length != 38 || troll[1] != 13 || troll[10] != 0x0e || Read32(troll, 14) != previousClock ||
            creeper.Length != 38 || creeper[1] != 95 || creeper[10] != 0x0e || Read32(creeper, 14) != previousClock)
            throw new NotSupportedException("C2 area-spell Huge Ogre or linked-actor state differs from the captured native trace.");

        ogre[26] = 0;
        ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
        RelocateCapturedCreature(image, world, ogre, 1, 13, 2, 14, 0x0a, 0x20, 0x0a, 0x20,
            previousClock, 0x6a1);
        Put32(troll, 14, 0x68c); Put32(creeper, 14, 0x68c);
        if (ogre[10] != 0x87 || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
            ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0 || Read32(ogre, 14) != 0x6a1 ||
            Read32(data, 0x4FCA) != 0x22dc176b)
            throw new NotSupportedException("C2 area-spell Huge Ogre pursuit differs from the captured native result.");
    }

    internal static void RunSlowMonsterOgreTurn(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[][] actors)
    {
        byte[] data = world.Player.Data;
        if (actors.Length != 3 || actors.Any(actor => actor.Length < 2))
            throw new NotSupportedException("C2 Slow Monster actor roster differs from the captured level-two Huge Ogre spell.");
        byte[] ogre = actors.SingleOrDefault(actor => actor[1] == 19) ?? [];
        byte[] troll = actors.SingleOrDefault(actor => actor[1] == 13) ?? [];
        byte[] creeper = actors.SingleOrDefault(actor => actor[1] == 95) ?? [];
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 ||
            world.MapObjects.Count != 44 || world.ObjectHandles.Count != 44 || ogre.Length != 38 || troll.Length != 38 || creeper.Length != 38 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 3 || data[0x4E22] != 14 ||
            Read32(data, 0x3D0A) != 0x68c || Read32(data, 0x4FCA) != 0x22dc176b ||
            SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E06) != 94 || data[0x4FCE] != 1 ||
            Word(data, 0x425a) != 0 || Word(data, 0x4ee6) != 10 || Word(data, 0x4ee8) != 0x8d ||
            Word(data, 0x4eea) != Word(ogre, 28) || Word(data, 0x4eec) != 0xffce || Word(data, 0x4eee) != 0 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) !=
                "071499e51c5d52e0ac2b6305e09051883f15923257321d025dbc40b397d2313a")
            throw new NotSupportedException("C2 Slow Monster actor time is recovered only for the captured level-two Huge Ogre spell.");

        if (Word(ogre, 2) != 31 || Word(ogre, 4) != 31 || ogre[6] != 0x23 || ogre[7] != 0x64 ||
            Word(ogre, 10) != 0x87 || Read32(ogre, 14) != 0x65a || ogre[21] != 0xff || ogre[22] != 13 || ogre[23] != 1 ||
            ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0xf6 || troll[10] != 0x0e || Read32(troll, 14) != 0x65a ||
            creeper[10] != 0x0e || Read32(creeper, 14) != 0x65a)
            throw new NotSupportedException("C2 Slow Monster Ogre or linked-actor state differs from the captured native trace.");

        ogre[26] = 0;
        RelocateCapturedCreature(image, world, ogre, 1, 13, 2, 14, 0x0a, 0x20, 0x0a, 0x20, 0x65a, 0x6e8);
        Put32(troll, 14, 0x68c); Put32(creeper, 14, 0x68c);
        if (ogre[10] != 0x87 || ogre[7] != 0x64 || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
            ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0 || Read32(ogre, 14) != 0x6e8 ||
            Read32(data, 0x4FCA) != 0x22dc176b)
            throw new NotSupportedException("C2 Slow Monster Huge Ogre pursuit differs from the captured native result.");
    }

    internal static string RunHasteMonsterOgreTurn(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[][] actors)
    {
        byte[] data = world.Player.Data;
        if (actors.Length != 3 || actors.Any(actor => actor.Length < 2))
            throw new NotSupportedException("C2 Haste Monster actor roster differs from the captured level-two Huge Ogre spell.");
        byte[] ogre = actors.SingleOrDefault(actor => actor[1] == 19) ?? [];
        byte[] troll = actors.SingleOrDefault(actor => actor[1] == 13) ?? [];
        byte[] creeper = actors.SingleOrDefault(actor => actor[1] == 95) ?? [];
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 ||
            world.MapObjects.Count != 44 || world.ObjectHandles.Count != 44 || ogre.Length != 38 || troll.Length != 38 || creeper.Length != 38 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 3 || data[0x4E22] != 14 ||
            Read32(data, 0x3D0A) != 0x68c || Read32(data, 0x4FCA) != 0x22dc176b ||
            SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E06) != 91 || data[0x4FCE] != 1 ||
            Word(data, 0x425a) != 0 || Word(data, 0x4ee6) != 10 || Word(data, 0x4ee8) != 0x8e ||
            Word(data, 0x4eea) != Word(ogre, 28) || Word(data, 0x4eec) != 0xffce || Word(data, 0x4eee) != 0 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) !=
                "071499e51c5d52e0ac2b6305e09051883f15923257321d025dbc40b397d2313a")
            throw new NotSupportedException("C2 Haste Monster actor time is recovered only for the captured level-two Huge Ogre spell.");

        if (Word(ogre, 2) != 31 || Word(ogre, 4) != 31 || ogre[6] != 0x55 || ogre[7] != 0x32 ||
            Word(ogre, 10) != 0x87 || Read32(ogre, 14) != 0x65a || ogre[21] != 0xff || ogre[22] != 13 || ogre[23] != 1 ||
            ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0xf6 || troll[10] != 0x0e || Read32(troll, 14) != 0x65a ||
            creeper[10] != 0x0e || Read32(creeper, 14) != 0x65a)
            throw new NotSupportedException("C2 Haste Monster Ogre or linked-actor state differs from the captured native trace.");

        RelocateCapturedCreature(image, world, ogre, 1, 13, 2, 14, 0x0a, 0x20, 0x0a, 0x20, 0x65a, 0x677);
        ogre[26] = 0;
        string message = ResolveOgreAttack(image, data, ogre);
        Put32(troll, 14, 0x68c); Put32(creeper, 14, 0x68c);
        if (SignedWord(data, 0x4E02) != 91 || Read32(data, 0x4FCA) != 0x478b4167 ||
            Word(ogre, 2) != 31 || ogre[6] != 0x55 || ogre[21] != 2 || ogre[22] != 14 || ogre[23] != 2 ||
            ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0 || Read32(ogre, 14) != 0x694)
            throw new NotSupportedException("C2 Haste Monster Huge Ogre double turn differs from the captured native result.");
        return message;
    }

    internal static void RunTeleportAwayOgreTurn(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[][] actors)
    {
        byte[] data = world.Player.Data;
        if (actors.Length != 3 || actors.Any(actor => actor.Length < 2))
            throw new NotSupportedException("C2 Teleport Away actor roster differs from the captured level-two Huge Ogre spell.");
        byte[] ogre = actors.SingleOrDefault(actor => actor[1] == 19) ?? [];
        byte[] troll = actors.SingleOrDefault(actor => actor[1] == 13) ?? [];
        byte[] creeper = actors.SingleOrDefault(actor => actor[1] == 95) ?? [];
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 ||
            world.MapObjects.Count != 44 || world.ObjectHandles.Count != 44 || ogre.Length != 38 || troll.Length != 38 || creeper.Length != 38 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 3 || data[0x4E22] != 14 ||
            Read32(data, 0x3D0A) != 0x68c || SignedWord(data, 0x4E02) != 100 ||
            SignedWord(data, 0x4E06) != 91 || data[0x4FCE] != 1)
            throw new NotSupportedException("C2 Teleport Away actor time is recovered only for the captured level-two Huge Ogre spell.");
        if (Word(ogre, 2) != 31 || Word(ogre, 4) != 31 || ogre[6] != 0x23 || ogre[7] != 0x32 ||
            Word(ogre, 10) != 0x87 || Read32(ogre, 14) != 0x6a1 ||
            ogre[24] != 14 || ogre[25] != 3 || ogre[26] != 0xf6 || troll[10] != 0x0e || Read32(troll, 14) != 0x65a ||
            creeper[10] != 0x0e || Read32(creeper, 14) != 0x65a || ogre[23] >= world.Width || ogre[22] >= world.Height ||
            ogre[21] != Heading(image, ogre[23], ogre[22], 1, 13) || data[Cell(1, 13) + 2] != 0 ||
            data[Cell(ogre[23], ogre[22]) + 2] == 0 ||
            !world.MapObjects.TryGetValue(data[Cell(ogre[23], ogre[22]) + 2], out byte[]? mapObject) ||
            Word(mapObject, 0) != Word(ogre, 28))
            throw new NotSupportedException("C2 Teleport Away Huge Ogre or linked-actor state differs from the captured native trace.");
        Put32(troll, 14, 0x68c);
        Put32(creeper, 14, 0x68c);
    }

    internal static void RunTransmogrifyNewActorTurn(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[][] actors)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash || world.Width != 25 || world.Height != 25 || actors.Length != 3 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 5 || data[0x4E22] != 13 ||
            Read32(data, 0x3D0A) != 0x68C || SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E06) != 91 ||
            data[0x4FCE] != 1)
            throw new NotSupportedException("C2 Transmogrify actor time is recovered only for the captured level-two Huge Ogre spell.");

        byte[] replacement = actors.SingleOrDefault(actor => actor.Length is 38 or 42 && actor[10] == 0x87) ?? [];
        if (replacement.Length is not (38 or 42) || replacement[1] is not (12 or 29 or 30 or 93 or 94) ||
            replacement[22] != 13 || replacement[23] is not (2 or 3) || replacement[21] != 2 ||
            replacement[24] != 13 || replacement[25] != 5 || replacement[26] != 0 ||
            actors.Count(actor => actor.Length is 38 or 42 && actor[10] == 0x87) != 1 ||
            actors.Any(actor => actor != replacement && (actor.Length != 38 || actor[10] != 0x0e)))
            throw new NotSupportedException("C2 Transmogrify replacement or linked-actor state differs from the captured native trace.");
        uint expectedClock = replacement[1] switch { 12 => 0x698u, 29 => 0x6ACu, _ => 0x68Cu };
        int expectedX = replacement[1] is 29 or 93 ? 3 : 2;
        if (Read32(replacement, 14) != expectedClock || replacement[23] != expectedX ||
            data[0x0CF2 + (13 * 64 + replacement[23]) * 3 + 2] == 0 ||
            data[0x0CF2 + (13 * 64 + 1) * 3 + 2] != 0)
            throw new NotSupportedException("C2 Transmogrify movement or map-object placement differs from the captured native trace.");
        foreach (byte[] actor in actors)
            if (actor != replacement) Put32(actor, 14, 0x68C);
    }

    internal static void RunCloneMonsterOgreTurn(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[][] actors)
    {
        byte[] data = world.Player.Data;
        if (actors.Length != 4 || world.Width != 25 || world.Height != 25 ||
            world.MapObjects.Count != 45 || world.ObjectHandles.Count != 45 ||
            Word(data, 0x0096) != 2 || data[0x4E23] != 3 || data[0x4E22] != 14 ||
            Read32(data, 0x3D0A) != 0x68c || SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E06) != 91 || data[0x4FCE] != 1)
            throw new NotSupportedException("C2 Clone Monster actor time is recovered only for the captured level-two Huge Ogre spell.");
        byte[] ogre = actors.SingleOrDefault(actor => actor.Length == 38 && actor[1] == 19 && actor[23] == 1 && actor[22] == 13) ?? [];
        byte[] clone = actors.SingleOrDefault(actor => actor.Length == 38 && actor[1] == 19 && actor[23] == 1 && actor[22] == 12) ?? [];
        byte[] troll = actors.SingleOrDefault(actor => actor.Length == 38 && actor[1] == 13) ?? [];
        byte[] creeper = actors.SingleOrDefault(actor => actor.Length == 38 && actor[1] == 95) ?? [];
        if (ogre.Length != 38 || clone.Length != 38 || troll.Length != 38 || creeper.Length != 38 ||
            Word(ogre, 2) != 31 || Word(ogre, 4) != 31 || Word(ogre, 10) != 0x87 || Read32(ogre, 14) != 0x65a ||
            ogre[24] != 14 || ogre[25] != 3 || clone[10] != 0x0f || Read32(clone, 14) != 0x6a1 ||
            !clone.AsSpan(34, 4).SequenceEqual(new byte[] { 0x06, 0, 0, 0x41 }) ||
            troll[10] != 0x0e || Read32(troll, 14) != 0x65a || creeper[10] != 0x0e || Read32(creeper, 14) != 0x65a ||
            data[Cell(1, 13) + 2] == 0 || data[Cell(1, 12) + 2] == 0 ||
            !world.MapObjects.TryGetValue(data[Cell(1, 12) + 2], out byte[]? cloneMapObject) || Word(cloneMapObject, 0) != Word(clone, 28))
            throw new NotSupportedException("C2 Clone Monster actor roster differs from the captured Huge Ogre and clone records.");

        ogre[26] = 0;
        RelocateCapturedCreature(image, world, ogre, 1, 13, 2, 14, 0x0a, 0x20, 0x0a, 0x20, 0x65a, 0x6a1);
        Put32(troll, 14, 0x68c); Put32(creeper, 14, 0x68c);
    }

    static bool TryReadClockOnlyDefaultActors(NeImage image, RecoveredEpisodeTwoStartWorld world, out byte[][] actors)
    {
        actors = [];
        if (image.Sha256 != SourceHash) return false;
        ushort listHandle = Word(world.Player.Data, 0x4FD2);
        if (listHandle == 0 || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) || list.Length < 4) return false;
        ushort count = Word(list, 0), capacity = Word(list, 2);
        if (count == 0 || count > capacity || list.Length < 4 + count * 2) return false;
        var found = new byte[count][];
        for (int index = 0; index < count; index++)
        {
            ushort handle = Word(list, 4 + index * 2);
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor)) return false;
            found[index] = actor;
        }
        if (!CanRunClockOnlyDefaultActors(image, world.Player.Data, found)) return false;
        actors = found;
        return true;
    }

    static bool CanRunClockOnlyDefaultActors(NeImage image, byte[] data, byte[][] actors, bool allowActiveDefault = false)
    {
        if (actors.Length == 0 || data.Length != 65536) return false;
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte[] tileData = image.Data(image.Segments[17]);
        int playerX = data[0x4E23], playerY = data[0x4E22];
        if (playerX >= 64 || playerY >= 64) return false;
        var player = new MapPosition((short)playerX, (short)playerY);
        uint random = Read32(data, 0x4FCA);
        foreach (byte[] actor in actors)
        {
            if (actor.Length < 38 || actor[1] is 0 or 5 or 22 or 23 or 24 or
                96 or >= 118 and <= 121 or 131 or 132 or 134 or 135 or 136 || (actor[1] == 21 && !allowActiveDefault)) return false;

            if (actor[1] is >= 35 and <= 58)
            {
                byte[] copy = actor.ToArray();
                if (!EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(data, copy, creatureCode, tileData, ref random)) return false;
                continue;
            }
            if (actor[1] is 1 or 66)
            {
                byte[] copy = actor.ToArray();
                if (!EpisodeTwoCreatureMovementRules.TryRunCustomClockOnlyTurn(data, copy, creatureCode, tileData, ref random)) return false;
                continue;
            }
            ushort flags = Word(actor, 10);
            bool active = (flags & 1) != 0;
            if (actor[1] == 133 && (actor.Length != 42 || flags != 0x0e &&
                !(flags == 0x10e && Word(data, 0x96) == 20 && data[0x4fce] == 0) || actor[18] != 2 ||
                !actor.AsSpan(34, 8).SequenceEqual(new byte[] { 0x0a, 0, 0, 0x61, 0x06, 0x3b, 0, 0xc1 }))) return false;
            if (actor[1] == 97)
            {
                if (!allowActiveDefault || active && Read32(actor, 14) < Read32(data, 0x3D0A)) return false;
                if (!active && Read32(actor, 14) < Read32(data, 0x3D0A))
                {
                    var dormantPosition = new MapPosition(actor[23], actor[22]);
                    byte awareness = creatureCode[0x00BD + actor[1] * 0x12 + 4];
                    bool canWake = (flags & 0x201) == 0 && MovementRules.GetDistance(dormantPosition, player) < awareness &&
                        VisibilityRules.HasLineOfSight(dormantPosition, player, point =>
                        {
                            int cell = 0x0CF2 + (point.Y * 64 + point.X) * 3;
                            return (tileData[0xF6 + data[cell] * 4] & 0x40) == 0;
                        });
                    if (canWake) return false;
                }
                continue;
            }
            if (actor[1] == 20 && (!allowActiveDefault || !active)) return false;
            if (active && !allowActiveDefault) return false;
            if (active && (flags & 0x200) != 0) return false;
            if ((flags & 0x200) != 0) continue;
            var origin = new MapPosition(actor[23], actor[22]);
            if (origin.X >= 64 || origin.Y >= 64) return false;
            byte range = creatureCode[0x00BD + actor[1] * 0x12 + 4];
            int distance = MovementRules.GetDistance(origin, player);
            bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
                {
                    int cell = 0x0CF2 + (point.Y * 64 + point.X) * 3;
                    byte tile = data[cell];
                    return (tileData[0xF6 + tile * 4] & 0x40) == 0;
                });
            bool canAcquire = distance < range && visible && (!allowActiveDefault ||
                (data[0x0CF2 + (player.Y * 64 + player.X) * 3 + 1] & 4) != 0);
            if ((!active && canAcquire) || active && Read32(actor, 14) < Read32(data, 0x3D0A)) return false;
        }
        return true;
    }

    static bool IsFreshWandRatManApproach(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ushort action, uint clock, uint random)
    {
        byte[] data = world.Player.Data;
        return image.Sha256 == SourceHash && action == 3 && Word(data, 0x0096) == 2 && data[0x4FCE] == 0 &&
            data[0x4E23] == 16 && data[0x4E22] == 21 && clock == 0x722 && random == 0x2eda2fb0;
    }

    static bool IsFreshWandRatManPursuitStart(NeImage image, byte[] data, ushort action, uint clock, uint random) =>
        image.Sha256 == SourceHash && action == 3 && Word(data, 0x0096) == 2 && data[0x4FCE] == 0 &&
        data[0x4E23] == 15 && data[0x4E22] == 21 && clock == 0x709 && random == 0x8000 &&
        SignedWord(data, 0x4E02) == 10 && data[0x4E2E] == 0 && data[0x4E2F] == 0 &&
        Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) ==
            "7a701857acd1d5915973d6bf2b6f4eaf1e4469531a033a2a405cba150da76d09";

    static bool IsFreshWandRatManPursuit(NeImage image, byte[] data, ushort action, uint previousClock, uint clock, uint random) =>
        image.Sha256 == SourceHash && action == 3 && data[0x4E23] == 16 && data[0x4E22] == 21 &&
        previousClock == 0x709 && clock == 0x722 && random == 0x8000;

    static bool IsFreshWandRatManQuietApproach(NeImage image, byte[] data, ushort action, uint previousClock, uint clock, uint random) =>
        image.Sha256 == SourceHash && action == 3 && data[0x4E23] == 16 && data[0x4E22] == 21 &&
        previousClock == 0x709 && clock == 0x722 && random == 0x22dc176b;

    static byte[][] RequireFreshLevelTwoActors(RecoveredEpisodeTwoStartWorld world, uint clock, bool splash = false)
    {
        byte[] data = world.Player.Data;
        ushort listHandle = Word(data, 0x4FD2);
        if (listHandle == 0 || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) ||
            list.Length != 10 || Word(list, 0) != 3 || Word(list, 2) != 3)
            throw new NotSupportedException("C2 Rat-Man approach requires the captured three-creature level-two scheduler list.");
        ReadOnlySpan<byte> species = [19, 13, 95];
        bool pursued = splash && clock >= 0x6a5;
        byte pursuitRow = clock == 0x6be ? data[0x4E24] : data[0x4E22];
        ReadOnlySpan<byte> xs = [(byte)(pursued ? 2 : 1), 18, 21], ys = [pursued ? pursuitRow : (byte)13, 22, 11];
        ReadOnlySpan<byte> descriptor0 = [0x06, 0, 0, 0x41];
        ReadOnlySpan<byte> descriptor1 = [0x04, 0, 0, 0x51];
        ReadOnlySpan<byte> descriptor2 = [0x02, 0, 0, 0x26];
        byte[][] actors = new byte[3][];
        for (int i = 0; i < actors.Length; i++)
        {
            if (!world.Player.Items.TryGetValue(Word(list, 4 + i * 2), out byte[]? actor) || actor.Length != 38 ||
                actor[1] != species[i] || actor[23] != xs[i] || actor[19] != 0 || actor[20] != 1 ||
                (splash && i == 0 && clock == 0x6d7
                    ? actor[21] is < 1 or > 3 || actor[22] != 11 + actor[21]
                    : actor[22] != ys[i]) ||
                (splash && i == 0
                    ? actor[10] != 0x87 || EntityDelay(actor, 50) != 71 || Read32(actor, 14) != (pursued ? 0x6e8 : 0x6a1) ||
                        actor[24] != data[0x4E22] || actor[25] != data[0x4E23] ||
                        (Word(actor, 2), Word(data, 0x4E02), Word(data, 0x4E06)) is not ((15, 19, 15) or (11, 17, 14) or (13, 18, 15))
                    : actor[10] != 0x0e || Read32(actor, 14) != clock || actor[24] != 0xff || actor[25] != 0xff) ||
                !(i == 0 ? actor.AsSpan(34, 4).SequenceEqual(descriptor0) :
                    i == 1 ? actor.AsSpan(34, 4).SequenceEqual(descriptor1) : actor.AsSpan(34, 4).SequenceEqual(descriptor2)))
                throw new NotSupportedException("C2 Rat-Man approach requires the captured sleeping creature records and descriptors.");
            actors[i] = actor;
        }
        return actors;
    }

    static byte[][] RequireFreshWandRatManPursuitActors(RecoveredEpisodeTwoStartWorld world, uint clock)
    {
        byte[] data = world.Player.Data;
        if (world.Width != 25 || world.Height != 25 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) !=
                (clock < 0x754 ? "955811505fe10201b1cc283be0181a7ae7f4026324a861a0c7f6baf0e89612d4" :
                    "e76281e4a1283c6bdbd0f4e0403ac6677b8590e3cdd0f7821fd32832850e278c"))
            throw new NotSupportedException("C2 Rat-Man pursuit continuation requires its captured map state.");
        ushort listHandle = Word(data, 0x4FD2);
        if (listHandle == 0 || !world.Player.Items.TryGetValue(listHandle, out byte[]? list) ||
            list.Length != 10 || Word(list, 0) != 3 || Word(list, 2) != 3)
            throw new NotSupportedException("C2 Rat-Man pursuit continuation requires the captured scheduler list.");
        byte[][] actors = new byte[3][];
        ReadOnlySpan<byte> species = [19, 13, 95];
        byte ratX = data[0x4E23] >= 15 ? (byte)17 : (byte)16;
        ReadOnlySpan<byte> xs = [1, ratX, 21], ys = [13, 21, 11];
        ReadOnlySpan<byte> descriptor0 = [0x06, 0, 0, 0x41];
        ReadOnlySpan<byte> descriptor1 = [0x04, 0, 0, 0x51];
        ReadOnlySpan<byte> descriptor2 = [0x02, 0, 0, 0x26];
        for (int i = 0; i < actors.Length; i++)
        {
            if (!world.Player.Items.TryGetValue(Word(list, 4 + i * 2), out byte[]? actor) || actor.Length != 38 ||
                actor[1] != species[i] || actor[22] != ys[i] || actor[23] != xs[i] ||
                (i == 1 ? actor[24] != data[0x4E22] || actor[25] != data[0x4E23] : actor[24] != 0xff || actor[25] != 0xff) ||
                actor[19] != 0 || actor[20] != 1 ||
                !(i == 0 ? actor.AsSpan(34, 4).SequenceEqual(descriptor0) :
                    i == 1 ? actor.AsSpan(34, 4).SequenceEqual(descriptor1) : actor.AsSpan(34, 4).SequenceEqual(descriptor2)) ||
                Read32(actor, 14) != (i == 1 ? clock < 0x754 ? 0x73bu : 0x76du : clock) ||
                (i == 1 && actor[21] != (ratX == 17 ? (byte)7 : (byte)6)) ||
                actor[10] != (i == 1 ? 0x0f : 0x0e))
                throw new NotSupportedException("C2 Rat-Man pursuit continuation requires the captured actor records.");
            actors[i] = actor;
        }
        return actors;
    }

    static string? RunFreshWandRatManPursuitContinuation(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock, uint clock, uint random)
    {
        byte[] data = world.Player.Data;
        bool refresh = image.Sha256 == SourceHash && action == 7 && data[0x4E22] == 21 && random == 0x86e68001 &&
            ((data[0x4E23] == 15 && previousClock == 0x722 && clock == 0x73b) ||
             (data[0x4E23] == 13 && previousClock == 0x754 && clock == 0x76d));
        bool firstFollow = image.Sha256 == SourceHash && action == 7 && data[0x4E23] == 14 && data[0x4E22] == 21 &&
            previousClock == 0x73b && clock == 0x754 && random == 0x86e68001;
        bool secondFollow = image.Sha256 == SourceHash && action == 7 && data[0x4E23] == 12 && data[0x4E22] == 21 &&
            previousClock == 0x76d && clock == 0x786 && random == 0x86e68001;
        if (!refresh && !firstFollow && !secondFollow)
        {
            if (action == 7 && data[0x4E22] == 21 && data[0x4E23] is >= 12 and <= 16 && random == 0x86e68001)
                throw new NotSupportedException("C2 Rat-Man pursuit continuation differs from the captured player clock or route state.");
            return null;
        }
        if (actors.Length != 3) throw new NotSupportedException("C2 Rat-Man pursuit continuation requires its captured three actors.");
        byte[] ratMan = actors[1];
        if (refresh)
        {
            uint expectedRatClock = data[0x4E23] == 15 ? 0x73bu : 0x76du;
            uint expectedOtherClock = data[0x4E23] == 15 ? 0x722u : 0x754u;
            if (ratMan[10] != 0x0f || ratMan[22] != 21 || ratMan[23] != (data[0x4E23] == 15 ? 17 : 16) || Read32(ratMan, 14) != expectedRatClock ||
                actors.Where((_, i) => i != 1).Any(actor => actor[10] != 0x0e || Read32(actor, 14) != expectedOtherClock))
                throw new NotSupportedException("C2 Rat-Man target refresh differs from its captured due actor state.");
            ratMan[24] = data[0x4E22]; ratMan[25] = data[0x4E23];
            foreach (byte[] actor in actors.Where(actor => actor != ratMan)) Put32(actor, 14, clock);
            return null;
        }

        byte fromX = firstFollow ? (byte)17 : (byte)16, toX = firstFollow ? (byte)16 : (byte)15;
        uint beforeActorClock = firstFollow ? 0x73bu : 0x76du, afterActorClock = firstFollow ? 0x76du : 0x79fu;
        byte fromIndex = firstFollow ? (byte)41 : (byte)43, toIndex = 43;
        int oldCell = Cell(fromX, 21), newCell = Cell(toX, 21);
        byte objectIndex = data[oldCell + 2], destinationIndex = data[newCell + 2];
        ushort oldHandle = Word(data, 0x4a66 + objectIndex * 2);
        ushort actorHandle = Word(ratMan, 28);
        if (ratMan[10] != 0x0f || ratMan[22] != 21 || ratMan[23] != fromX || Read32(ratMan, 14) != beforeActorClock ||
            actors.Where((_, i) => i != 1).Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock) ||
            objectIndex != fromIndex || destinationIndex != 0 || data[oldCell] != 0x0a || data[oldCell + 1] != 0x22 ||
            data[newCell] != (firstFollow ? (byte)0x0a : (byte)0x11) || data[newCell + 1] != (firstFollow ? (byte)0x22 : (byte)6) ||
            Word(data, 0x4a66 + 43 * 2) != (firstFollow ? (ushort)0 : oldHandle) ||
            !world.ObjectHandles.TryGetValue(objectIndex, out ushort mappedOld) || mappedOld != oldHandle ||
            !world.MapObjects.TryGetValue(objectIndex, out byte[]? oldObject) || Word(oldObject, 0) != actorHandle ||
            world.MapObjects is not Dictionary<byte, byte[]> mapObjects || world.ObjectHandles is not Dictionary<byte, ushort> objectHandles ||
            world.Player.Items is not Dictionary<ushort, byte[]> items)
            throw new NotSupportedException("C2 Rat-Man follow step requires its captured occupied source and empty destination.");
        if (firstFollow)
        {
            const ushort newHandle = 0x607a;
            if (!items.TryGetValue(newHandle, out byte[]? newObject) || newObject.Length != 8 ||
                newObject.AsSpan().IndexOfAnyExcept((byte)0) >= 0)
                throw new NotSupportedException("C2 Rat-Man follow step requires its captured map-object free-list record.");
            BinaryPrimitives.WriteUInt16LittleEndian(newObject, actorHandle);
            oldObject.AsSpan(0, 2).Clear();
            ItemStore.Put(data, 0x4a66, 0);
            ItemStore.Put(data, 0x4a66 + 43 * 2, newHandle);
            mapObjects[43] = newObject; objectHandles[43] = newHandle;
        }
        if (secondFollow) data[oldCell + 2] = 0;
        data[newCell + 2] = toIndex;
        ratMan[22] = 21; ratMan[23] = toX; ratMan[21] = 6; ratMan[24] = data[0x4E22]; ratMan[25] = data[0x4E23];
        Put32(ratMan, 14, afterActorClock);
        foreach (byte[] actor in actors.Where(actor => actor != ratMan)) Put32(actor, 14, clock);
        return null;
    }

    static string? RunFreshWandRatManApproach(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock, uint clock, uint random)
    {
        byte[] data = world.Player.Data;
        if (IsFreshWandRatManPursuit(image, data, action, previousClock, clock, random))
        {
            byte[] pursuitRatMan = actors.Length == 3 ? actors[1] : [];
            if (actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock) ||
                pursuitRatMan.Length != 38 || pursuitRatMan[1] != 13 || pursuitRatMan[22] != 22 || pursuitRatMan[23] != 18 ||
                pursuitRatMan[10] != 0x0e || !pursuitRatMan.AsSpan(34, 4).SequenceEqual(new byte[] { 0x04, 0, 0, 0x51 }))
                throw new NotSupportedException("C2 Rat-Man pursuit differs from its captured sleeping actor state.");
            RandomStep wake = EpisodeTwoRandomRules.Next(random, 2);
            if (wake.Value != 1 || wake.State != 0x86e68001)
                throw new NotSupportedException("C2 Rat-Man pursuit differs from its captured native wake roll.");

            int oldCell = Cell(18, 22), newCell = Cell(17, 21);
            byte objectIndex = data[oldCell + 2];
            byte destinationIndex = data[newCell + 2];
            ushort oldObjectHandle = Word(data, 0x4a66 + objectIndex * 2);
            ushort destinationObjectHandle = Word(data, 0x4a66 + destinationIndex * 2);
            world.MapObjects.TryGetValue(objectIndex, out byte[]? oldObject);
            world.MapObjects.TryGetValue(destinationIndex, out byte[]? destinationObject);
            if (objectIndex != 43 || destinationIndex != 41 || data[oldCell] != 0x0a || data[oldCell + 1] != 0x20 ||
                data[newCell] != 0x0a || data[newCell + 1] != 0x22 ||
                !world.ObjectHandles.TryGetValue(objectIndex, out ushort mappedOld) || mappedOld != oldObjectHandle ||
                !world.ObjectHandles.TryGetValue(destinationIndex, out ushort mappedDestination) || mappedDestination != destinationObjectHandle ||
                oldObject is not { Length: 8 } || destinationObject is not { Length: 8 } ||
                Word(oldObject, 0) != Word(pursuitRatMan, 28) || Word(destinationObject, 0) != 0 ||
                Word(destinationObject, 2) != 0x6066 ||
                world.MapObjects is not Dictionary<byte, byte[]> mapObjects ||
                world.ObjectHandles is not Dictionary<byte, ushort> objectHandles ||
                world.Player.Items is not Dictionary<ushort, byte[]> items)
                throw new NotSupportedException("C2 Rat-Man pursuit requires the captured map-object slots and open destination.");

            Put32(data, 0x4FCA, wake.State);
            pursuitRatMan[10] |= 1;
            pursuitRatMan[24] = data[0x4E22];
            pursuitRatMan[25] = data[0x4E23];
            MoveOntoPile(image, world, pursuitRatMan, 17, 21);
            foreach (byte[] actor in actors.Where(actor => actor != pursuitRatMan)) Put32(actor, 14, clock);
            if (data[oldCell + 2] != 0 || data[newCell + 2] != destinationIndex || data[newCell + 1] != 0x22 ||
                pursuitRatMan[10] != 0x0f || pursuitRatMan[21] != 7 || Read32(pursuitRatMan, 14) != 0x73b ||
                Read32(data, 0x4FCA) != 0x86e68001 || Word(destinationObject, 0) != Word(pursuitRatMan, 28) ||
                oldObject.AsSpan().IndexOfAnyExcept((byte)0) >= 0)
                throw new NotSupportedException("C2 Rat-Man pursuit differs from the captured native movement result.");
            return null;
        }

        if (IsFreshWandRatManQuietApproach(image, data, action, previousClock, clock, random))
        {
            if (actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock))
                throw new NotSupportedException("C2 Rat-Man wake roll differs from the captured sleeping actor records.");
            RandomStep wake = EpisodeTwoRandomRules.Next(random, 2);
            if (wake.Value != 0 || wake.State != 0x2eda2fb0)
                throw new NotSupportedException("C2 Rat-Man quiet approach differs from its captured native RNG draw.");
            Put32(data, 0x4FCA, wake.State);
            foreach (byte[] actor in actors) Put32(actor, 14, clock);
            return null;
        }

        if (data[0x4E23] == 16 && data[0x4E22] == 21 && action == 3)
            throw new NotSupportedException("C2 Rat-Man quiet approach requires its captured bound-2 RNG result.");

        bool attack = image.Sha256 == SourceHash && action == 3 && data[0x4E23] == 17 && data[0x4E22] == 21 &&
            previousClock == 0x722 && clock == 0x73b && random == 0x2eda2fb0 && Word(data, 0x0096) == 2 &&
            data[0x4FCE] == 0;
        if (!attack && data[0x4E23] == 17 && data[0x4E22] == 21 && action == 3 &&
            actors.Any(actor => actor.Length >= 24 && actor[1] == 13 && actor[23] == 18 && actor[22] == 22))
            throw new NotSupportedException("C2 Rat-Man attack differs from the captured player clock, combat state or RNG path.");
        if (!attack) return null;

        byte[] ogre = actors.Length == 3 ? actors[0] : [], ratMan = actors.Length == 3 ? actors[1] : [], creeper = actors.Length == 3 ? actors[2] : [];
        if (ratMan.Length != 38 || ratMan[1] != 13 || ratMan[10] != 0x0e || ratMan[22] != 22 || ratMan[23] != 18 ||
            Read32(ratMan, 14) != previousClock || Word(ratMan, 2) != 28 || !ratMan.AsSpan(34, 4).SequenceEqual(new byte[] { 0x04, 0, 0, 0x51 }) ||
            actors.Length != 3 || actors.Any(actor => actor[10] != 0x0e || Read32(actor, 14) != previousClock) ||
            data[0x4E23] != 17 || data[0x4E22] != 21 || SignedWord(data, 0x4E02) != 10 || data[0x4E2E] != 0 ||
            data[0x4E2F] != 0 || random != 0x2eda2fb0)
            throw new NotSupportedException("C2 Rat-Man attack requires its captured adjacent player and actor state.");

        RandomStep wakeRoll = EpisodeTwoRandomRules.Next(random, 2);
        if (wakeRoll.Value != 1 || wakeRoll.State != 0xc8d41ff1)
            throw new NotSupportedException("C2 Rat-Man wake differs from its captured native RNG draw.");
        ratMan[10] |= 1;
        ratMan[24] = data[0x4E22]; ratMan[25] = data[0x4E23];

        byte[] code = image.Data(image.Segments[15]);
        ReadOnlySpan<byte> descriptor = ratMan.AsSpan(34, 4);
        int speciesWord = Word(code, 0x00bd + ratMan[1] * 0x12);
        int basis = speciesWord * 10 - SignedWord(data, 0x4E2E) - SignedWord(data, 0x4E14) + 0x109;
        long threshold = (long)basis * basis / 1000 + (long)(Word(data, 0x4D66) - 1) * Word(data, 0x00a4);
        if (threshold < 0) threshold = 1;
        ushort resistanceIndex = Word(code, 0x73 + (descriptor[1] & 0xfe));
        int resistanceOffset = (0x4a1e + resistanceIndex * 2) & 0xffff;
        if (speciesWord != 3 || threshold != 87 || resistanceIndex != 7 || SignedWord(data, resistanceOffset) != 0)
            throw new NotSupportedException("C2 Rat-Man hit chance or physical damage resistance differs from the captured native state.");
        RandomStep hit = EpisodeTwoRandomRules.Next(wakeRoll.State, 100);
        if (hit.Value != 71 || hit.State != 0xb76dd0fe)
            throw new NotSupportedException("C2 Rat-Man attack hit roll differs from the captured native RNG draw.");
        int damage = descriptor[0] >> 1;
        uint damageRandom = hit.State;
        for (int die = 0; die < descriptor[0] >> 1; die++)
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(damageRandom, (ushort)(descriptor[3] >> 4));
            if (roll.State != (die == 0 ? 0x478b4167u : 0x9e3c9a7cu) || roll.Value != (die == 0 ? 1 : 3))
                throw new NotSupportedException("C2 Rat-Man damage dice differ from the captured native RNG draws.");
            damageRandom = roll.State;
            damage += roll.Value;
        }
        if (damage != 6 || SignedWord(data, 0x4E02) <= damage)
            throw new NotSupportedException("C2 Rat-Man physical damage differs from the captured nonlethal native hit.");
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), (short)(SignedWord(data, 0x4E02) - damage));
        Put32(data, 0x4FCA, damageRandom);
        data[0x4E2E] = unchecked((byte)(data[0x4E2E] - 10));
        Put32(ratMan, 14, unchecked(previousClock + (uint)EntityDelay(ratMan, 50)));
        ratMan[19] = 0;
        ratMan[21] = Heading(image, data[0x4E23], data[0x4E22], ratMan[23], ratMan[22]);
        ratMan[26] = 0;
        foreach (byte[] actor in new[] { ogre, creeper }) Put32(actor, 14, clock);
        if (ratMan[10] != 0x0f || Read32(ratMan, 14) != 0x754 || ratMan[21] != 7 ||
            SignedWord(data, 0x4E02) != 4 || data[0x4E2E] != 0xf6 || damageRandom != 0x9e3c9a7c)
            throw new NotSupportedException("C2 Rat-Man attack result differs from the captured native actor, health or RNG state.");
        return "The Rat-Man hits you!";
    }

    static bool IsImportedModeOneEncounterResult(ReadOnlySpan<byte> data, ushort action,
        uint previousClock, uint clock, uint random) =>
        (data[0x4E23], data[0x4E22], action, previousClock, clock, random) is
        (4, 15, 7, 0xcb2u, 0xccbu, 0x22dc176bu) or
        (3, 15, 7, 0xccbu, 0xce4u, 0x2eda2fb0u) or
        (3, 14, 1, 0xce4u, 0xcfdu, 0xc8d41ff1u) or
        (3, 13, 1, 0xcfdu, 0xd16u, 0xc8d41ff1u) or
        (3, 12, 1, 0xd16u, 0xd2fu, 0x64dc014du) or
        (3, 11, 1, 0xd2fu, 0xd48u, 0x64dc014du) or
        (3, 10, 1, 0xd48u, 0xd61u, 0x64dc014du) or
        (4, 10, 3, 0xd61u, 0xd7au, 0x64dc014du) or
        (4, 11, 5, 0xd7au, 0xd93u, 0x64dc014du) or
        (4, 12, 5, 0xd93u, 0xdacu, 0x64dc014du) or
        (4, 13, 5, 0xdacu, 0xdc5u, 0xf18af3aau) ||
        IsImportedModeOneTailResult(data, action, previousClock, clock, random);

    static bool IsImportedModeOneTailResult(ReadOnlySpan<byte> data, ushort action,
        uint previousClock, uint clock, uint random)
    {
        byte x = data[0x4E23], y = data[0x4E22];
        bool south = x == 4 && y is 14 or 15 && action == 5 && random == 0xf18af3aa &&
            clock == (y == 14 ? 0xddeu : 0xdf7u) && previousClock == clock - 0x19;
        bool east = y == 15 && x is >= 5 and <= 23 && action == 3 && random == 0xf18af3aa &&
            clock == 0xe10u + (uint)(x - 5) * 0x19 && previousClock == clock - 0x19;
        bool north = x == 23 && y is >= 9 and <= 14 && action == 1 &&
            clock == 0xfebu + (uint)(14 - y) * 0x19 && previousClock == clock - 0x19 &&
            random == ImportedModeOneNorthRandomInput[14 - y];
        bool creeperAttack = (x, y, action, previousClock, clock, random) ==
            (22, 9, 7, 0x1068u, 0x1081u, 0xe8ae529fu);
        return south || east || north || creeperAttack;
    }

    static string? RunImportedModeOneEncounterResult(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock, uint clock, uint random)
    {
        if (IsImportedModeOneTailResult(world.Player.Data, action, previousClock, clock, random))
            return RunImportedModeOneTailResult(image, world, actors, action, previousClock, clock, random);
        if (actors.Length != 3)
            throw new NotSupportedException("Imported mode1 creature turns are recovered only for the captured Huge Ogre encounter.");
        byte[] data = world.Player.Data;
        byte[] ogre = actors[0];
        byte[] troll = actors[1];
        byte[] creeper = actors[2];
        if (image.Sha256 != SourceHash ||
            troll[1] != 13 || troll[10] != 0x0e || troll[22] != 22 || troll[23] != 18 ||
            creeper[1] != 95 || creeper[10] != 0x0e || creeper[22] != 11 || creeper[23] != 21)
            throw new NotSupportedException("Imported mode1 creature turns are recovered only for the captured Huge Ogre encounter.");

        if (data[0x4E23] == 4 && data[0x4E22] == 15)
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
            if (action != 7 || previousClock != 0xcb2 || clock != 0xccb || roll.Value != 0 ||
                roll.State != 0x2eda2fb0 || ogre[1] != 19 || ogre[10] != 0x0e ||
                ogre[22] != 13 || ogre[23] != 1 || Read32(ogre, 14) != previousClock ||
                troll[10] != 0x0e || Read32(troll, 14) != previousClock ||
                creeper[10] != 0x0e || Read32(creeper, 14) != previousClock)
                throw new NotSupportedException("Imported mode1 Ogre wake roll differs from the captured hallway approach.");
            Put32(data, 0x4FCA, roll.State);
            Put32(ogre, 14, clock); Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 3 && data[0x4E22] == 15)
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
            if (action != 7 || previousClock != 0xccb || clock != 0xce4 || random != 0x2eda2fb0 ||
                roll.Value != 1 || roll.State != 0xc8d41ff1 || ogre[10] != 0x0e ||
                ogre[22] != 13 || ogre[23] != 1 || Read32(ogre, 14) != previousClock)
                throw new NotSupportedException("Imported mode1 Ogre wake relocation differs from the captured native movement.");
            Put32(data, 0x4FCA, roll.State);
            ogre[10] |= 1; ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            RelocateCapturedCreature(image, world, ogre, 1, 13, 2, 14, 0x0a, 0x20, 0x0a, 0x22,
                previousClock, unchecked(previousClock + (uint)EntityDelay(ogre, 50)));
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            if (ogre[10] != 0x0f || ogre[21] != 3 || ogre[22] != 14 || ogre[23] != 2 ||
                ogre[24] != 15 || ogre[25] != 3 || Read32(ogre, 14) != 0xd12 ||
                Read32(data, 0x4FCA) != 0xc8d41ff1)
                throw new NotSupportedException("Imported mode1 Ogre wake result differs from the captured native actor.");
            return null;
        }

        if (data[0x4E23] == 3 && data[0x4E22] == 14)
        {
            if (action != 1 || previousClock != 0xce4 || clock != 0xcfd || random != 0xc8d41ff1 ||
                ogre[10] != 0x0f || ogre[22] != 14 || ogre[23] != 2 || Read32(ogre, 14) != 0xd12)
                throw new NotSupportedException("Imported mode1 Ogre approach differs from the captured due-clock wait.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 3 && data[0x4E22] == 13)
        {
            if (action != 1 || previousClock != 0xcfd || clock != 0xd16 || random != 0xc8d41ff1 ||
                ogre[10] != 0x0f || ogre[22] != 14 || ogre[23] != 2 || Read32(ogre, 14) != 0xd12)
                throw new NotSupportedException("Imported mode1 Ogre attack differs from the captured first-hit state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            string message = ResolveOgreAttack(image, data, ogre);
            if (Read32(data, 0x4FCA) != 0x64dc014d || SignedWord(data, 0x4E02) != 3 ||
                data[0x4E2E] != 0xf6 || data[0x4E2F] != 0 || Read32(ogre, 14) != 0xd59 ||
                ogre[21] != 1 || ogre[24] != 13 || ogre[25] != 3)
                throw new NotSupportedException("Imported mode1 Huge Ogre hit differs from the captured first attack.");
            return message;
        }

        if (data[0x4E23] == 3 && data[0x4E22] == 12)
        {
            if (action != 1 || previousClock != 0xd16 || clock != 0xd2f || random != 0x64dc014d ||
                ogre[10] != 0x0f || ogre[22] != 14 || ogre[23] != 2 || Read32(ogre, 14) != 0xd59)
                throw new NotSupportedException("Imported mode1 Ogre cooldown differs from the captured first-hit follow-up.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 3 && data[0x4E22] == 11)
        {
            if (action != 1 || previousClock != 0xd2f || clock != 0xd48 || random != 0x64dc014d ||
                ogre[10] != 0x0f || ogre[22] != 14 || ogre[23] != 2 || Read32(ogre, 14) != 0xd59)
                throw new NotSupportedException("Imported mode1 Ogre approach differs from the captured due-clock wait.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 4 && data[0x4E22] == 10)
        {
            if (action != 3 || previousClock != 0xd61 || clock != 0xd7a || random != 0x64dc014d ||
                ogre[1] != 19 || Word(ogre, 2) != 31 || ogre[10] != 0x0f || ogre[21] != 1 ||
                ogre[22] != 13 || ogre[23] != 3 || ogre[24] != 11 || ogre[25] != 3 || ogre[26] != 0 ||
                Read32(ogre, 14) != 0xda0 || Read32(troll, 14) != previousClock || Read32(creeper, 14) != previousClock ||
                SignedWord(data, 0x4E02) != 3 || data[0x4E2E] != 0 || data[0x4E2F] != 0)
                throw new NotSupportedException("Imported mode1 Ogre room entry differs from its captured post-chase state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 4 && data[0x4E22] == 11)
        {
            if (action != 5 || previousClock != 0xd7a || clock != 0xd93 || random != 0x64dc014d ||
                ogre[1] != 19 || Word(ogre, 2) != 31 || ogre[10] != 0x0f || ogre[21] != 1 ||
                ogre[22] != 13 || ogre[23] != 3 || ogre[24] != 10 || ogre[25] != 4 ||
                Read32(ogre, 14) != 0xda0 || Read32(troll, 14) != previousClock || Read32(creeper, 14) != previousClock ||
                SignedWord(data, 0x4E02) != 3 || data[0x4E2E] != 0 || data[0x4E2F] != 0)
                throw new NotSupportedException("Imported mode1 Ogre room movement differs from its captured delayed state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 4 && data[0x4E22] == 12)
        {
            if (action != 5 || previousClock != 0xd93 || clock != 0xdac || random != 0x64dc014d ||
                ogre[1] != 19 || Word(ogre, 2) != 31 || ogre[10] != 0x0f || ogre[21] != 1 ||
                ogre[22] != 13 || ogre[23] != 3 || ogre[24] != 11 || ogre[25] != 4 ||
                Read32(ogre, 14) != 0xda0 || Read32(troll, 14) != previousClock || Read32(creeper, 14) != previousClock ||
                SignedWord(data, 0x4E02) != 3 || data[0x4E2E] != 0 || data[0x4E2F] != 0)
                throw new NotSupportedException("Imported mode1 Ogre room attack differs from its captured due turn.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            string message = ResolveOgreAttack(image, data, ogre);
            if (Read32(data, 0x4FCA) != 0xf18af3aa || SignedWord(data, 0x4E02) != 3 ||
                data[0x4E2E] != 0xf6 || data[0x4E2F] != 0 || Read32(ogre, 14) != 0xde7 ||
                ogre[10] != 0x0f || ogre[19] != 0 || ogre[21] != 1 || ogre[24] != 12 || ogre[25] != 4)
                throw new NotSupportedException("Imported mode1 Ogre room miss differs from its captured native result.");
            return message;
        }

        if (data[0x4E23] == 4 && data[0x4E22] == 13)
        {
            if (action != 5 || previousClock != 0xdac || clock != 0xdc5 || random != 0xf18af3aa ||
                ogre[1] != 19 || Word(ogre, 2) != 31 || ogre[10] != 0x0f || ogre[21] != 1 ||
                ogre[22] != 13 || ogre[23] != 3 || ogre[24] != 12 || ogre[25] != 4 ||
                Read32(ogre, 14) != 0xde7 || Read32(troll, 14) != previousClock || Read32(creeper, 14) != previousClock ||
                SignedWord(data, 0x4E02) != 3 || data[0x4E2E] != 0 || data[0x4E2F] != 0)
                throw new NotSupportedException("Imported mode1 Ogre room movement differs from its captured post-miss state.");
            ogre[24] = data[0x4E22]; ogre[25] = data[0x4E23];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            return null;
        }

        if (data[0x4E23] == 3 && data[0x4E22] == 10)
        {
            if (action != 1 || previousClock != 0xd48 || clock != 0xd61 || random != 0x64dc014d ||
                ogre[10] != 0x0f || ogre[22] != 14 || ogre[23] != 2 || Read32(ogre, 14) != 0xd59 ||
                ogre[24] != 11 || ogre[25] != 3 || data[0x4E24] != 11 || data[0x4E25] != 3 ||
                SignedWord(data, 0x4E02) != 3 || data[0x4E2E] != 0 || data[0x4E2F] != 0 ||
                Read32(troll, 14) != previousClock || Read32(creeper, 14) != previousClock)
                throw new NotSupportedException("Imported mode1 Ogre chase differs from the captured due turn.");
            RelocateCapturedCreature(image, world, ogre, 2, 14, 3, 13, 0x0a, 0x22, 0x0a, 0x22,
                0xd59, 0xda0);
            ogre[24] = data[0x4E24]; ogre[25] = data[0x4E25];
            Put32(troll, 14, clock); Put32(creeper, 14, clock);
            if (ogre[10] != 0x0f || ogre[21] != 1 || ogre[22] != 13 || ogre[23] != 3 ||
                ogre[24] != 11 || ogre[25] != 3 || Read32(ogre, 14) != 0xda0 ||
                Read32(data, 0x4FCA) != 0x64dc014d)
                throw new NotSupportedException("Imported mode1 Ogre chase result differs from the captured native relocation.");
            return null;
        }

        throw new NotSupportedException("Imported mode1 Ogre movement is outside the captured wake and first-hit route.");
    }

    static string? RunImportedModeOneTailResult(NeImage image, RecoveredEpisodeTwoStartWorld world,
        byte[][] actors, ushort action, uint previousClock, uint clock, uint random)
    {
        byte[] data = world.Player.Data;
        byte x = data[0x4E23], y = data[0x4E22];
        if (image.Sha256 != SourceHash || data[0x4FCE] != 1 || actors.Length != 3 || clock != previousClock + 0x19)
            throw new NotSupportedException("Imported mode1 hallway pursuit is recovered only for its captured source and clock.");

        if (action == 1 && y is >= 10 and <= 14)
        {
            int drawIndex = 14 - y;
            RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
            ushort expectedValue = y == 10 ? (ushort)1 : (ushort)0;
            if (roll.Value != expectedValue || roll.State != ImportedModeOneNorthRandomOutput[drawIndex])
                throw new NotSupportedException("Imported mode1 east-room bound-2 RNG differs from its captured native draw.");
            Put32(data, 0x4FCA, roll.State);
        }
        else if (random != (y == 9 ? 0xe8ae529fu : 0xf18af3aau))
            throw new NotSupportedException("Imported mode1 south-hallway route RNG differs from its captured native state.");

        byte[] ogre = actors[0], troll = actors[1], creeper = actors[2];
        bool creeperAttack = (x, y, action, previousClock, clock, random) ==
            (22, 9, 7, 0x1068u, 0x1081u, 0xe8ae529fu);
        foreach (var pursuit in ImportedModeOneOgrePursuit)
        {
            if (pursuit.PlayerClock != clock) continue;
            byte fromX = ogre[23], fromY = ogre[22];
            byte fromTile = fromX switch { 3 or 4 => (byte)0x0a, 5 => (byte)0x11, _ => (byte)0x01 };
            byte fromFlags = fromX switch { 3 or 4 => (byte)0x22, 5 => (byte)2, _ => (byte)2 };
            byte toTile = pursuit.X switch { 4 => (byte)0x0a, 5 => (byte)0x11, _ => (byte)0x01 };
            byte toFlags = pursuit.X == 4 ? (byte)0x22 : (byte)2;
            RelocateCapturedCreature(image, world, ogre, fromX, fromY, pursuit.X, pursuit.Y,
                fromTile, fromFlags, toTile, toFlags, Read32(ogre, 14), pursuit.OgreClock);
            if (ogre[21] != pursuit.Heading)
                throw new NotSupportedException("Imported mode1 Ogre heading differs from its native pursuit fixture.");
            break;
        }
        ogre[24] = x == 4 && y == 14 ? (byte)14 : y == 15 && x < 15 ? (byte)15 : (byte)0xff;
        ogre[25] = x <= 6 ? x : x == 7 ? (byte)6 : (byte)8;
        Put32(troll, 14, clock);
        string? message = null;

        if (clock == 0x104fu)
        {
            if (action != 1 || x != 23 || y != 10 || creeper[10] != 0x0e ||
                creeper[22] != 11 || creeper[23] != 21 || Read32(creeper, 14) != previousClock)
                throw new NotSupportedException("Imported mode1 Carrion Creeper wake differs from its captured sleeping record.");
            creeper[10] |= 1;
            creeper[24] = y; creeper[25] = x;
            RelocateCapturedCreature(image, world, creeper, 21, 11, 22, 10, 0x0a, 0x20, 0x2e, 0x22,
                previousClock, 0x1068);
        }
        else
        {
            if (creeperAttack)
            {
                if (data[0x4D5B] != 7 || data[0x4D5C] != 0 || data[0x4D5D] != 2 || data[0x4D5E] != 5)
                    throw new NotSupportedException("C2 imported mode1 Carrion Creeper death requires its captured calendar fields.");
                message = ExecuteCapturedCreeperAttack(image, data, creeper, previousClock);
                data[0x4D5D] = data[0x4D5E] = 0;
                creeper[24] = y; creeper[25] = x;
            }
            else
            {
                Put32(creeper, 14, clock);
                if (creeper[10] == 0x0f) { creeper[24] = y; creeper[25] = x; }
            }
        }

        if (creeperAttack) return message;
        RequireImportedModeOneTailActors(image, data, actors, x, y, clock);
        return null;
    }

    static string ExecuteCapturedCreeperAttack(NeImage image, byte[] data, byte[] creeper, uint previousClock)
    {
        ReadOnlySpan<byte> descriptor = creeper.AsSpan(34, 4);
        bool easternRoomAttack = previousClock == 0x8cb && Read32(data, 0x3D0A) == 0x8e4 &&
            data[0x4E23] == 23 && data[0x4E22] == 11 && SignedWord(data, 0x4E02) == 10 &&
            Read32(data, 0x4FCA) == 0xc8d41ff1;
        bool playerBumpMissAttack = previousClock == 0x8cb && Read32(data, 0x3D0A) == 0x8fd &&
            data[0x4E23] == 23 && data[0x4E22] == 12 && SignedWord(data, 0x4E02) == 10 &&
            Read32(data, 0x4FCA) == 0x478b4167;
        bool playerBumpHitAttack = previousClock == 0x8cb && Read32(data, 0x3D0A) == 0x8fd &&
            data[0x4E23] == 23 && data[0x4E22] == 12 && SignedWord(data, 0x4E02) == 10 &&
            Read32(data, 0x4FCA) == 0x2e130a5d;
        bool playerBumpAttack = playerBumpMissAttack || playerBumpHitAttack;
        bool westRoomAttack = previousClock == 0xe43 && Read32(data, 0x3D0A) == 0xe5c &&
            data[0x4E23] == 9 && data[0x4E22] == 15 && SignedWord(data, 0x4E02) == 7 &&
            Read32(data, 0x4FCA) == 0xff8a6f42;
        bool northernRoomAttack = previousClock == 0x1068 && Read32(data, 0x3D0A) == 0x1081 &&
            data[0x4E23] == 22 && data[0x4E22] == 9 && SignedWord(data, 0x4E02) == 5 &&
            Read32(data, 0x4FCA) == 0xe8ae529f;
        byte expectedX = westRoomAttack ? (byte)10 : (byte)22;
        byte expectedY = westRoomAttack ? (byte)15 : northernRoomAttack ? (byte)10 : (byte)12;
        byte expectedHeading = westRoomAttack ? (byte)6 : northernRoomAttack ? (byte)1 : (byte)3;
        byte expectedTargetX = westRoomAttack ? (byte)8 : (byte)23;
        byte expectedTargetY = westRoomAttack ? (byte)15 : northernRoomAttack ? (byte)9 : (byte)12;
        if (image.Sha256 != SourceHash || (!easternRoomAttack && !playerBumpAttack && !westRoomAttack && !northernRoomAttack) ||
            creeper[1] != 95 || creeper[10] != (playerBumpAttack ? 0x87 : 0x0f) ||
            creeper[18] != 1 || creeper[19] != 0 || creeper[20] != 1 || creeper[21] != expectedHeading ||
            creeper[22] != expectedY || creeper[23] != expectedX || creeper[24] != expectedTargetY || creeper[25] != expectedTargetX ||
            Read32(creeper, 14) != previousClock ||
            creeper[26] != (playerBumpAttack ? 0xf6 : 0) ||
            !descriptor.SequenceEqual(new byte[] { 0x02, 0x00, 0x00, 0x26 }) || EntityDelay(creeper, 50) != 50 ||
            data[0x4E2E] != 0 || data[0x4E2F] != 0 ||
            SignedWord(data, 0x4E14) != 0 || Word(data, 0x4D66) != 0 || Word(data, 0x00A4) != 0 ||
            data[0x4FCE] != (northernRoomAttack ? 1 : 0) || data.AsSpan(0x4E94, 80).IndexOfAnyExcept((byte)0) >= 0)
            throw new NotSupportedException("C2 Carrion Creeper attack is recovered only for its captured due turn and player state.");

        byte[] code = image.Data(image.Segments[15]);
        int speciesWord = Word(code, 0xbd + creeper[1] * 0x12);
        int basis = speciesWord * 10 - SignedWord(data, 0x4E2E) - SignedWord(data, 0x4E14) + 0x109;
        long bonus = (long)(Word(data, 0x4D66) - 1) * Word(data, 0x00A4);
        long threshold = (long)basis * basis / 1000 + bonus;
        if (threshold < 0) threshold = 1;
        byte attackKind = (byte)(descriptor[1] >> 1);
        ushort mapping = Word(code, 0x73 + (descriptor[1] & 0xfe));
        int resistanceOffset = (0x4A1E + mapping * 2) & 0xffff;
        if (speciesWord != 4 || threshold != 93 || attackKind != 0 || mapping != 7 ||
            SignedWord(data, resistanceOffset) != 0)
            throw new NotSupportedException("C2 Carrion Creeper hit chance or ordinary damage route differs from its native capture.");

        uint random = Read32(data, 0x4FCA);
        int hits = 0, damage = 0;
        short initialHealth = SignedWord(data, 0x4E02);
        for (int attempt = 0; attempt < (descriptor[3] & 0x0f); attempt++)
        {
            RandomStep hit = EpisodeTwoRandomRules.Next(random, 100);
            random = hit.State;
            if (hit.Value >= threshold) continue;
            hits++;
            int amount = descriptor[0] >> 1;
            for (int die = 0; die < descriptor[0] >> 1; die++)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(random, (ushort)(descriptor[3] >> 4));
                random = roll.State;
                amount += roll.Value;
            }
            damage += amount;
            // The native attack loop stops once accumulated damage kills the player.
            if (initialHealth <= damage) break;
        }
        int expectedHits = playerBumpHitAttack ? 6 : northernRoomAttack ? 4 : 5;
        int expectedDamage = playerBumpHitAttack ? 8 : playerBumpMissAttack ? 7 : westRoomAttack ? 8 : 6;
        uint expectedRandom = playerBumpHitAttack ? 0xc8d41ff1u : playerBumpAttack ? 0xff8a6f42u :
            westRoomAttack ? 0xce4821b8u : northernRoomAttack ? 0x8bada92cu : 0x80693c54u;
        bool lethal = westRoomAttack || northernRoomAttack;
        if (hits != expectedHits || damage != expectedDamage || random != expectedRandom ||
            (initialHealth <= damage && !lethal))
            throw new NotSupportedException("C2 Carrion Creeper hit rolls or damage differ from the captured native result.");

        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)(initialHealth - damage)));
        Put32(data, 0x4FCA, random);
        Put32(creeper, 14, checked(Read32(creeper, 14) + (uint)EntityDelay(creeper, 50)));
        creeper[19] = 0;
        creeper[21] = Heading(image, data[0x4E23], data[0x4E22], creeper[23], creeper[22]);
        creeper[26] = 0;
        data[0x4E2E] = unchecked((byte)(data[0x4E2E] - 10));
        if (lethal)
        {
            data[0x4FCE] = 4;
            "Killed by a Carrion Creeper\0"u8.CopyTo(data.AsSpan(0x4E94));
        }
        if (Read32(creeper, 14) != (westRoomAttack ? 0xe75u : northernRoomAttack ? 0x109au : 0x8fdu) ||
            creeper[21] != (playerBumpAttack ? 2 : westRoomAttack ? 6 : northernRoomAttack ? 0 : 1) || data[0x4E2E] != 0xf6 ||
            SignedWord(data, 0x4E02) != (lethal ? -1 : playerBumpHitAttack ? 2 : playerBumpMissAttack ? 3 : 4) ||
            data[0x4FCE] != (lethal ? 4 : 0))
            throw new NotSupportedException("C2 Carrion Creeper cooldown or attack penalty differs from its native result.");
        return $"The Carrion Creeper attacks you 6 times and hits you {hits} times!";
    }

    static string ResolveOgreAttack(NeImage image, byte[] data, byte[] ogre, bool southCounter = false)
    {
        ReadOnlySpan<byte> descriptor = ogre.AsSpan(34, 4);
        bool hasted = ogre[6] == 0x55;
        if (ogre[1] != 19 || ogre[18] != 1 || ogre[19] != 0 || descriptor[0] != 0x06 ||
            descriptor[1] != 0 || descriptor[2] != 0 || descriptor[3] != 0x41 || EntityDelay(ogre, 50) != (hasted ? 29 : 71))
            throw new NotSupportedException("C2 Huge Ogre descriptor is not the captured single 3d4 attack.");
        uint initialRandom = Read32(data, 0x4FCA);
        short health = SignedWord(data, 0x4E02);
        bool firstHit = initialRandom == 0xc8d41ff1 && health == 10;
        bool approachMiss = initialRandom == 0x64dc014d && health == 3;
        bool westwardMiss = initialRandom == 0x2e130a5d && health == 6;
        bool postRepeatHit = initialRandom == 0x2f8f472f && health == 6;
        bool defaultRouteLethalHit = initialRandom == 0x80693c54 && health == 5 && data[0x4E23] == 19 && data[0x4E22] == 15 &&
            Read32(data, 0x3D0A) == 0xe11 && Read32(ogre, 14) == 0xe08 && Word(ogre, 2) == 30 &&
            data[0x4FCE] == 0 && data.AsSpan(0x4E94, 80).IndexOfAnyExcept((byte)0) < 0;
        bool pursuitHit = initialRandom == 0x478b4167 && health is >= 17 and <= 19 &&
            Read32(data, 0x3D0A) == 0x6f0 && Read32(ogre, 14) == 0x6e8 && ogre[10] == 0x87;
        bool postDueLethalHit = initialRandom == 0x478b4167 && health == 2 && data[0x4E23] == 19 && data[0x4E22] == 15 &&
            Read32(data, 0x3D0A) == 0xea7 && Read32(ogre, 14) == 0xe96 && Word(ogre, 2) == 28 &&
            data[0x4FCE] == 0 && data.AsSpan(0x4E94, 80).IndexOfAnyExcept((byte)0) < 0;
        bool magicArrowRetaliation = initialRandom == 0x22dc176b && health == 10 && data[0x4E23] == 2 &&
            data[0x4E22] == 13 && Read32(data, 0x3D0A) == 0x68c && Word(ogre, 2) == 25 && ogre[10] == 0x87 &&
            Read32(ogre, 14) == 0x65a && ogre[21] == 0xff;
        bool coldBoltRetaliation = initialRandom == 0x22dc176b && health == 10 && data[0x4E23] == 2 &&
            data[0x4E22] == 13 && Read32(data, 0x3D0A) == 0x68c && Word(ogre, 2) == 23 && ogre[10] == 0x87 &&
            Read32(ogre, 14) == 0x65a && ogre[21] == 0xff;
        bool fireBoltRetaliation = initialRandom == 0x22dc176b && health == 10 && data[0x4E23] == 2 &&
            data[0x4E22] == 13 && Read32(data, 0x3D0A) == 0x68c && Word(ogre, 2) == 19 && ogre[10] == 0x87 &&
            Read32(ogre, 14) == 0x65a && ogre[21] == 0xff;
        bool lightningBoltRetaliation = initialRandom == 0x22dc176b && health == 10 && data[0x4E23] == 2 &&
            data[0x4E22] == 13 && Read32(data, 0x3D0A) == 0x68c && Word(ogre, 2) == 21 && ogre[10] == 0x87 &&
            Read32(ogre, 14) == 0x65a && ogre[21] == 0xff;
        bool hasteMonsterRetaliation = initialRandom == 0x22dc176b && health == 100 && data[0x4E23] == 3 && data[0x4E22] == 14 &&
            Read32(data, 0x3D0A) == 0x68c && Word(ogre, 2) == 31 && ogre[6] == 0x55 && ogre[10] == 0x87 &&
            Read32(ogre, 14) == 0x677 && ogre[21] == 3 && ogre[22] == 14 && ogre[23] == 2;
        bool splashRetaliation = initialRandom == 0x22dc176b && data[0x4E23] == 2 &&
            data[0x4E22] == 13 && Read32(data, 0x3D0A) == 0x68c && Word(ogre, 2) is 11 or 13 or 15 &&
            ogre[10] == 0x87 && Read32(ogre, 14) == 0x65a && ogre[21] == 0xff && data[0x4FCE] == 1 &&
            Word(data, 0x074E) is 13 or 28 or 29;
        bool westHallwayLethalHit = initialRandom == 0x25113be1 && health == 6 && data[0x4E23] == 2 && data[0x4E22] == 15 &&
            Read32(data, 0x3D0A) == 0xdf8 && Read32(ogre, 14) == 0xddb && Word(ogre, 2) == 30 &&
            data[0x4FCE] == 0 && data.AsSpan(0x4E94, 80).IndexOfAnyExcept((byte)0) < 0;
        if ((!firstHit && !southCounter && !approachMiss && !westwardMiss && !postRepeatHit && !defaultRouteLethalHit && !postDueLethalHit && !pursuitHit && !magicArrowRetaliation && !coldBoltRetaliation && !fireBoltRetaliation && !lightningBoltRetaliation && !splashRetaliation && !hasteMonsterRetaliation && !westHallwayLethalHit) || data[0x4E2E] != 0 || data[0x4E2F] != 0 || SignedWord(data, 0x4E14) != 0)
            throw new NotSupportedException("C2 Huge Ogre attack is recovered only for the captured player health, modifiers and RNG state.");

        byte[] code = image.Data(image.Segments[15]);
        short speciesWord = BinaryPrimitives.ReadInt16LittleEndian(code.AsSpan(0xbd + ogre[1] * 0x12));
        int basis = speciesWord * 10 - SignedWord(data, 0x4e2e) - SignedWord(data, 0x4e14) + 0x109;
        long bonus = (long)(Word(data, 0x4d66) - 1) * Word(data, 0x00a4);
        long threshold = (long)basis * basis / 1000 + bonus;
        if (threshold < 0) threshold = 1;
        uint random = Read32(data, 0x4FCA);
        RandomStep hit = EpisodeTwoRandomRules.Next(random, 100); random = hit.State;
        if (hit.Value >= threshold)
        {
            if (!(southCounter ||
                  approachMiss && hit.Value == 94 && hit.State == 0xf18af3aa ||
                  westwardMiss && hit.Value == 90 && hit.State == 0xe723057a) || threshold != 87)
                throw new NotSupportedException("C2 Huge Ogre misses are recovered only for the captured attacks.");
            Put32(data, 0x4FCA, random);
            Put32(ogre, 14, unchecked(Read32(ogre, 14) + (uint)EntityDelay(ogre, 50)));
            ogre[19] = 0;
            ogre[21] = Heading(image, data[0x4E23], data[0x4E22], ogre[23], ogre[22]);
            data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
            return "The Huge Ogre missed you!";
        }

        ushort mapping = Word(data, 0x73 + (descriptor[1] & 0xfe));
        int resistanceOffset = (0x4a1e + mapping * 2) & 0xffff;
        short resistance = SignedWord(data, resistanceOffset);
        if (resistance != 0)
            throw new NotSupportedException("C2 Huge Ogre damage scaling is not recovered for this player resistance.");
        int amount = descriptor[0] >> 1;
        for (int die = 0; die < descriptor[0] >> 1; die++)
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(random, (ushort)(descriptor[3] >> 4));
            random = roll.State; amount += roll.Value;
        }
        if (health <= amount && !southCounter && !splashRetaliation && !defaultRouteLethalHit && !postDueLethalHit && !westHallwayLethalHit)
            throw new NotSupportedException("C2 player death from the Huge Ogre is not recovered.");
        if (!(southCounter || firstHit && hit.Value == 71 && amount == 7 && random == 0x64dc014d ||
              (magicArrowRetaliation || coldBoltRetaliation || fireBoltRetaliation || lightningBoltRetaliation || splashRetaliation || hasteMonsterRetaliation) && hit.Value == 18 && amount == 9 && random == 0x478b4167 ||
              postRepeatHit && hit.Value == 63 && amount == 4 && random == 0x22dc176b ||
              defaultRouteLethalHit && hit.Value == 40 && amount == 6 && random == 0x33254b60 ||
              (postDueLethalHit || pursuitHit) && hit.Value == 61 && amount == 8 && random == 0x6e4ec123 ||
              westHallwayLethalHit && hit.Value == 79 && amount == 6 && random == 0x54d3b43d) || threshold != 87)
            throw new NotSupportedException("C2 Huge Ogre hit and 3d4 damage differ from the native capture.");

        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4e02), unchecked((short)(health - amount)));
        Put32(data, 0x4FCA, random);
        Put32(ogre, 14, unchecked(Read32(ogre, 14) + (uint)EntityDelay(ogre, 50)));
        ogre[19] = 0;
        ogre[21] = Heading(image, data[0x4E23], data[0x4E22], ogre[23], ogre[22]);
        data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
        if (health <= amount || defaultRouteLethalHit || postDueLethalHit || westHallwayLethalHit)
        {
            short expectedHealth = defaultRouteLethalHit ? (short)-1 : postDueLethalHit ? (short)-6 : (short)0;
            if ((!southCounter && !splashRetaliation && SignedWord(data, 0x4E02) != expectedHealth) || data[0x4FCE] != (southCounter || splashRetaliation ? 1 : 0) || data.AsSpan(0x4E94, 80).IndexOfAnyExcept((byte)0) >= 0)
                throw new NotSupportedException("C2 Huge Ogre death presentation requires the captured empty reason buffer and phase0.");
            data[0x4FCE] = 4;
            "Killed by a Huge Ogre\0"u8.CopyTo(data.AsSpan(0x4E94));
        }
        return "The Huge Ogre hits you!";
    }

    static byte Heading(NeImage image, byte targetX, byte targetY, byte originX, byte originY)
    {
        byte[] code = image.Data(image.Segments[15]);
        int x = Math.Clamp(targetX - originX + 3, 0, 6), y = Math.Clamp(targetY - originY + 3, 0, 6);
        return code[0xaa7 + y * 7 + x];
    }

    internal static void RelocateCapturedCreature(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[] creature,
        byte fromX, byte fromY, byte toX, byte toY, byte fromTile, byte fromFlags, byte tile, byte flags,
        uint beforeClock, uint afterClock)
    {
        if (Read32(creature, 14) == beforeClock)
        {
            RelocateOnTerrain(image, world, creature, fromX, fromY, toX, toY, fromTile, fromFlags, tile, flags);
            if (Read32(creature, 14) == afterClock) return;
        }
        throw new NotSupportedException("C2 creature pursuit delay differs from its captured native turn.");
    }

    static void MoveOntoPile(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[] actor, byte x, byte y)
    {
        byte[] data = world.Player.Data;
        int oldCell = Cell(actor[23], actor[22]), newCell = Cell(x, y);
        byte source = data[oldCell + 2], target = data[newCell + 2];
        if (world.MapObjects is not Dictionary<byte, byte[]> objects ||
            world.ObjectHandles is not Dictionary<byte, ushort> handles ||
            world.Player.Items is not Dictionary<ushort, byte[]> items ||
            !handles.TryGetValue(source, out ushort handle) || handle != Word(data, 0x4a66 + source * 2) ||
            !handles.TryGetValue(target, out ushort dest) || dest != Word(data, 0x4a66 + target * 2) ||
            !objects.TryGetValue(source, out var old) || !objects.TryGetValue(target, out var pile) ||
            items.TryGetValue(handle, out var sourceCopy) && !sourceCopy.AsSpan().SequenceEqual(old) ||
            items.TryGetValue(dest, out var pileCopy) && !pileCopy.AsSpan().SequenceEqual(pile) ||
            Word(old, 0) != Word(actor, 28) || old.AsSpan(2).ContainsAnyExcept((byte)0) ||
            Word(pile, 0) != 0 || Word(pile, 2) == 0 || Word(data, 0x4a66) != 0)
            throw new InvalidDataException("Invalid C2 creature move onto a floor pile.");
        data[oldCell + 2] = 0;
        data[newCell + 1] |= 2;
        ItemStore.Put(pile, 0, Word(actor, 28));
        old.AsSpan().Clear();
        // Cold saves also keep map records in the player heap.
        items[handle] = old;
        if (pileCopy is not null) items[dest] = pile;
        ItemStore.Put(data, 0x4a66, handle);
        ItemStore.Put(data, 0x4a66 + source * 2, 0);
        objects.Remove(source);
        handles.Remove(source);
        actor[21] = Heading(image, x, y, actor[23], actor[22]);
        actor[22] = y;
        actor[23] = x;
        Put32(actor, 14, unchecked(Read32(actor, 14) + (uint)EntityDelay(actor, 50)));
    }

    static void RelocateOnTerrain(NeImage image, RecoveredEpisodeTwoStartWorld world, byte[] creature,
        byte fromX, byte fromY, byte toX, byte toY, byte fromTile, byte fromFlags, byte tile, byte flags)
    {
        byte[] data = world.Player.Data;
        int oldCell = Cell(fromX, fromY), newCell = Cell(toX, toY);
        byte objectIndex = data[oldCell + 2];
        ushort objectHandle = Word(data, 0x4a66 + objectIndex * 2);
        if (objectIndex == 0 || data[oldCell] != fromTile || data[oldCell + 1] != fromFlags ||
            creature[23] != fromX || creature[22] != fromY ||
            data[newCell] != tile || data[newCell + 1] != flags || data[newCell + 2] != 0 ||
            !world.ObjectHandles.TryGetValue(objectIndex, out ushort mappedHandle) || mappedHandle != objectHandle ||
            !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) || Word(mapObject, 0) != Word(creature, 28))
            throw new NotSupportedException("C2 creature relocation is recovered only for its captured record and empty destination cell.");
        EpisodeTwoCreatureMovementRules.RelocateToEmptyCell(data, creature, mapObject,
            image.Data(image.Segments[15]), objectIndex, new MapPosition(toX, toY));
    }

    static int EntityDelay(ReadOnlySpan<byte> entity, int baseDelay) =>
        entity[6] == 0 ? throw new InvalidDataException("C2 creature speed divisor is zero.") :
        Math.Max(1, entity[7] * baseDelay / entity[6]);

    static int Cell(byte x, byte y) => 0x0cf2 + (y * 64 + x) * 3;

    public static RecoveredEpisodeTwoStartWorld Enter(NeImage image, RecoveredEpisodeTwoStartWorld world, bool coldStart = false,
        bool returnedReentry = false)
    {
        byte[] data = world.Player.Data;
        if (data[0x4FCE] == 1)
        {
            if (coldStart)
            {
                if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
                    Word(data, 0x0096) != 1 || Word(data, 0x3D9C) != 0xA000 ||
                    Word(data, 0x0388) != 40 || Word(data, 0x038A) != 64 || data[0x4E23] != 12 || data[0x4E22] != 0)
                    throw new NotSupportedException("C2 cold level-two construction requires the validated connector movement result.");
            }
            else EpisodeTwoLevelTransitionRecovery.RequireImportedLevelOneMovementSource(image, world);
        }
        else if (returnedReentry) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelTwoReentrySource(image, world, afterMove: true);
        else if (world.MapObjects.Count > 35) EpisodeTwoLevelTransitionRecovery.RequireReenteredLevelOneReturnSource(image, world, descending: true);
        else EpisodeTwoLevelTransitionRecovery.RequireLevelOneMovementSource(image, world);
        if (image.Sha256 != SourceHash || data[0x4FCE] > 1 || (!returnedReentry && Word(data, 0x4FD2) != 0) ||
            data[0x4E23] != 12 || data[0x4E22] != 0 || data[0x4E25] != 12 || data[0x4E24] != 1 ||
            Word(data, 0x4E26) != 1 || data[0x4FCE] == 1 && Word(data, 0x3DC0) == 0)
            throw new NotSupportedException("C2 level-two construction is recovered only after the captured object34 or imported object1 connector move.");

        return BuildArea(image, world, new ItemStore(world, image), returnedReentry);
    }

    internal static RecoveredEpisodeTwoStartWorld BuildArea(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, bool returnedReentry, bool fromBelow = false)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 2);
        byte[] code = image.Data(image.Segments[23]);
        if (code.Length < 0x238 || Word(code, 0x210) != 2 || Word(code, 0x212) != 3 ||
            !code.AsSpan(0x214, ItemDescriptors.Length).SequenceEqual(ItemDescriptors) ||
            !code.AsSpan(0x228, CreatureDescriptors.Length).SequenceEqual(CreatureDescriptors))
            throw new NotSupportedException("C2 level-two item or creature descriptors differ from the recovered type-three constructor.");

        var objects = world.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var handles = world.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);

        byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
        if (data[0x4FCE] == 1)
        {
            foreach (ushort handle in handles.Values) items.Free(handle);
            objects.Clear(); handles.Clear(); data.AsSpan(0x4A66, 512).Clear();
            Array.Clear(map);
        }
        for (int cell = 0; cell < 25 * 64; cell++)
        {
            map[cell * 3] = area.Map[cell * 3];
            map[cell * 3 + 1] = area.Map[cell * 3 + 1];
        }

        byte AddObject(byte[] record)
        {
            var occupied = new bool[256];
            foreach (byte occupiedIndex in objects.Keys) occupied[occupiedIndex] = true;
            byte index = MapObjectAllocation.FindFreeSlot(occupied);
            if (index != objects.Count + 1) throw new InvalidDataException("C2 level-two object allocation order differs from the native constructor.");
            ushort handle = items.Allocate(record);
            objects.Add(index, record);
            handles.Add(index, handle);
            Put(data, 0x4A66 + index * 2, handle);
            return index;
        }

        foreach (SceneObject item in area.Objects)
        {
            byte index = AddObject(item.State.ToArray());
            PlaceObject(item.Position, index);
        }

        byte[] itemDefinitions = image.Data(image.Segments[11]);
        uint random = Read32(data, 0x4FCA);
        for (int itemIndex = 0; itemIndex < 2; itemIndex++)
        {
            int descriptor = 0x214 + itemIndex * 5;
            byte kind = code[descriptor], subtype = code[descriptor + 1], mode = code[descriptor + 2];
            var request = new ShopItemRequest(mode, subtype, kind, 1);
            byte[] record = kind switch
            {
                7 => EffectItemFactoryRules.Create(request, itemDefinitions, ref random),
                3 => ChargedItemFactoryRules.Create(request, itemDefinitions, ref random,
                    0x22a3, EpisodeTwoRandomRules.Next),
                _ => throw new NotSupportedException("C2 level-two floor-item kind is not recovered.")
            };
            byte[] mapObject = new byte[8];
            byte index = AddObject(mapObject);
            PlaceObject(new(code[descriptor + 4], code[descriptor + 3]), index);
            ushort container = items.CreateContainer(); Put(mapObject, 2, container);
            ushort itemHandle = items.Allocate(record);
            if (!items.Append(container, itemHandle, false))
                throw new InvalidDataException("C2 level-two floor-item insertion failed.");
        }

        int templateTable = 0x11b8;
        if (image.Data(image.Segments[16]).Length < templateTable + 0x200)
            throw new InvalidDataException("C2 creature template table is truncated.");
        byte[] templates = image.Data(image.Segments[16]);
        ushort worldLevel = Word(data, 0x3D98 + 2 * 0x24);
        uint clock = Read32(data, 0x3D0A);
        for (int creature = 0; creature < 3; creature++)
        {
            int descriptor = 0x228 + creature * 4;
            byte group = code[descriptor], templateIndex = code[descriptor + 1];
            ushort pointer = Word(templates, templateTable + templateIndex * 2);
            if (pointer == 0 || pointer + 34 > templates.Length)
                throw new NotSupportedException("C2 level-two creature template is not recovered.");
            int templateLength = 34 + templates[pointer + 18] * 4;
            if (pointer + templateLength > templates.Length || templates[pointer + 1] != templateIndex)
                throw new InvalidDataException("C2 level-two creature template pointer is invalid.");
            ushort actor = EntityCreationRules.Create(templates.AsSpan(pointer, templateLength), group, worldLevel,
                Word(data, 0x4C60), Word(data, 0x00A8), clock, itemDefinitions, ref random,
                items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
                randomStep: EpisodeTwoRandomRules.Next,
                createCurrencyItem: (int denomination, ushort level, ref uint state) =>
                    EpisodeTwoCurrencyFactoryRules.Create(denomination, level, data, itemDefinitions, ref state));
            byte[] entity = items.Record(actor);
            entity[10] &= 0xfe;
            entity[22] = 0xff;
            byte objectIndex = returnedReentry ? checked((byte)(42 + creature)) : (byte)0;
            byte[] mapObject;
            if (returnedReentry)
            {
                if (!objects.ContainsKey(objectIndex) || !handles.TryGetValue(objectIndex, out ushort objectHandle))
                    throw new NotSupportedException("C2 level-two stair re-entry requires the three captured creature map-object handles.");
                mapObject = items.Record(objectHandle);
                if (mapObject.Length != 8) throw new InvalidDataException("C2 cached creature map-object record is truncated.");
                objects[objectIndex] = mapObject;
            }
            else
            {
                mapObject = new byte[8];
                objectIndex = AddObject(mapObject);
            }
            PlaceObject(new(code[descriptor + 3], code[descriptor + 2]), objectIndex);
            Put(mapObject, 0, actor);
            entity[22] = code[descriptor + 2];
            entity[23] = code[descriptor + 3];
            entity[21] = 0xff;
            items.RegisterEntity(actor);
        }
        Put32(data, 0x4FCA, random);

        ushort entityList = Word(data, 0x4FD2);
        byte[] list = items.Record(entityList);
        int entityCount = Word(list, 0);
        for (int i = 0; i < entityCount; i++) Put32(items.Record(Word(list, 4 + i * 2)), 14, clock);

        if (fromBelow)
        {
            map.CopyTo(data, 0x0CF2);
            return new(world.Player, area.Width, area.Height, area.Start, objects, handles);
        }
        for (int y = Math.Max(0, area.Start.Y - Word(data, 0x4E26)); y <= Math.Min(area.Height - 1, area.Start.Y + Word(data, 0x4E26)); y++)
        for (int x = Math.Max(0, area.Start.X - Word(data, 0x4E26)); x <= Math.Min(area.Width - 1, area.Start.X + Word(data, 0x4E26)); x++)
            map[(y * 64 + x) * 3 + 1] |= 2;

        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)area.Start.Y); data[0x4E23] = checked((byte)area.Start.X);
        Put(data, 0x0096, 2); Put(data, 0x0388, area.Height); Put(data, 0x038A, area.Width);
        map.CopyTo(data, 0x0CF2);
        var objectHandles = handles.Values.ToHashSet();
        var playerItems = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        return new(world.Player with { Items = playerItems }, area.Width, area.Height, area.Start, objects, handles);

        void PlaceObject(MapPosition position, byte index)
        {
            if (position.X < 0 || position.X >= area.Width || position.Y < 0 || position.Y >= area.Height)
                throw new InvalidDataException("C2 level-two object placement is outside the native map.");
            int cell = (position.Y * 64 + position.X) * 3;
            // The native type-three constructor overwrites preserved prior-level object-plane bytes at descriptor positions.
            map[cell + 2] = index;
        }
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static short SignedWord(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16LittleEndian(data[offset..]);
    static uint Read32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], checked((ushort)value));
    static void Put32(Span<byte> data, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(data[offset..], value);
}
