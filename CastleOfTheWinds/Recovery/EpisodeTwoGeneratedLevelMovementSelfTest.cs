using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedLevelMovementSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "50290b7e64b2c2d8be3a2d7e2a0b8677cd42a52a74844ff6649d3abd75f5e523";
    const int NativeLevelFourStackStart = 0xABAE;
    const int NativeLevelFourStackEnd = 0xB006;

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != FixtureHash)
            throw new InvalidDataException("C2 generated-level movement fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (games[1].Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash)
            throw new InvalidDataException("C2 generated-level movement fixture targets a different executable.");
        if (root.GetProperty("resultSha256").GetString() != "2b9607782e9f2db0ca9e9208b97671bdf86192520cb42cecdbcef967e25fd139")
            throw new InvalidDataException("C2 generated-level movement fixture result digest changed.");
        JsonElement handlerSlice = root.GetProperty("instructionSlices").GetProperty("commonCreatureHandler");
        byte[] handlerCode = games[1].Data(games[1].Segments[handlerSlice.GetProperty("segmentIndex").GetInt32()]);
        int handlerOffset = handlerSlice.GetProperty("offset").GetInt32();
        int handlerLength = handlerSlice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(handlerCode.AsSpan(handlerOffset, handlerLength))) !=
            handlerSlice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 common creature handler instruction slice changed.");
        JsonElement trapSlice = root.GetProperty("instructionSlices").GetProperty("trapDispatcher");
        byte[] trapCode = games[1].Data(games[1].Segments[trapSlice.GetProperty("segmentIndex").GetInt32()]);
        int trapOffset = trapSlice.GetProperty("offset").GetInt32();
        int trapLength = trapSlice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(trapCode.AsSpan(trapOffset, trapLength))) !=
            trapSlice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 trap dispatcher instruction slice changed.");

        JsonElement initial = root.GetProperty("initial");
        byte[] initialData = Convert.FromHexString(initial.GetProperty("dataSegment").GetString()!);
        if (initialData.Length != 65536 || ItemStore.Word(initialData, 0x0096) != 5 ||
            ItemStore.Word(initialData, 0x4fd2) == 0 ||
            root.GetProperty("traces").GetArrayLength() != 8 ||
            root.GetProperty("traces").EnumerateArray().Any(trace => trace.GetProperty("nativeReturn").GetInt32() != 1))
            throw new InvalidDataException("C2 native generated-level movement capture is incomplete.");
        Dictionary<ushort, byte[]> initialRecords = ReadAllocations(initial.GetProperty("allocations"));
        JsonElement firstTrace = root.GetProperty("traces")[0];
        (string Handler, byte Species)[] nativeHandlers = firstTrace.GetProperty("handlerCalls").EnumerateArray()
            .Where(call => call.GetProperty("handler").GetString() != "dispatch")
            .Select(call => (call.GetProperty("handler").GetString()!, call.GetProperty("species").GetByte())).ToArray();
        if (!nativeHandlers.SequenceEqual(new[] { ("common", (byte)35), ("default", (byte)83),
                ("default", (byte)19), ("default", (byte)12), ("common", (byte)53),
                ("default", (byte)3), ("default", (byte)31), ("common", (byte)47),
                ("default", (byte)106) }))
            throw new InvalidDataException("C2 generated-level actor handler dispatch differs from the native trace.");
        byte[] firstData = Convert.FromHexString(firstTrace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> firstRecords = ReadAllocations(firstTrace.GetProperty("allocations"));
        ushort schedulerHandle = ItemStore.Word(initialData, 0x4fd2);
        ushort[] actorHandles = Enumerable.Range(0, 9)
            .Select(index => ItemStore.Word(initialRecords[schedulerHandle], 4 + index * 2)).ToArray();
        byte[] creatureDefinitions = games[1].Data(games[1].Segments[15]);
        byte[] terrainDefinitions = games[1].Data(games[1].Segments[17]);
        foreach (ushort handle in actorHandles.Where(handle => initialRecords[handle][1] is >= 35 and <= 58))
        {
            byte[] actor = initialRecords[handle].ToArray();
            uint random = ItemStore.Read32(firstData, 0x4fca);
            if (!EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(firstData, actor,
                    creatureDefinitions, terrainDefinitions, ref random) || !actor.AsSpan().SequenceEqual(firstRecords[handle]))
                throw new InvalidDataException("C2 common actor unseen clock sync differs from the native first-action trace.");
        }
        JsonElement secondActorTrace = root.GetProperty("dueSequence")[5];
        Dictionary<ushort, byte[]> beforeDueActors = ReadAllocations(root.GetProperty("dueSequence")[4].GetProperty("allocations"));
        Dictionary<ushort, byte[]> dueActors = ReadAllocations(secondActorTrace.GetProperty("allocations"));
        ushort type53Handle = actorHandles.Single(handle => initialRecords[handle][1] == 53);
        byte[] dueCommonActor = beforeDueActors[type53Handle].ToArray();
        uint dueRandom = ItemStore.Read32(Convert.FromHexString(secondActorTrace.GetProperty("dataSegment").GetString()!), 0x4fca);
        if (EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(
                Convert.FromHexString(secondActorTrace.GetProperty("dataSegment").GetString()!), dueCommonActor,
                creatureDefinitions, terrainDefinitions, ref dueRandom) || !dueCommonActor.AsSpan().SequenceEqual(beforeDueActors[type53Handle]) ||
            dueActors[type53Handle][22] == beforeDueActors[type53Handle][22])
            throw new InvalidDataException("C2 due active common actor did not refuse clock-only synchronization.");
        if (ItemStore.Word(initialData, 0x3d0a) != 1 || ItemStore.Word(firstData, 0x3d0a) != 26 ||
            !initialData.AsSpan(0x4fca, 4).SequenceEqual(firstData.AsSpan(0x4fca, 4)) ||
            initialRecords.Count != firstRecords.Count ||
            ItemStore.Word(initialRecords[schedulerHandle], 0) != 9)
            throw new InvalidDataException("C2 generated-level movement clock, RNG or actor-list evidence differs from the native trace.");
        int changedClocks = 0;
        foreach (ushort handle in actorHandles)
        {
            byte[] before = initialRecords[handle];
            byte[] after = firstRecords[handle];
            if (!before.AsSpan(22, 2).SequenceEqual(after.AsSpan(22, 2)))
                throw new InvalidDataException("C2 generated-level movement unexpectedly moved an actor in the first native trace.");
            if (!before.AsSpan(14, 4).SequenceEqual(after.AsSpan(14, 4)))
            {
                changedClocks++;
                if (ItemStore.Word(before, 14) is not (51 or 63) || ItemStore.Word(after, 14) != 26)
                    throw new InvalidDataException("C2 generated-level movement actor clock differs from the first native scheduler trace.");
            }
        }
        if (changedClocks != 6)
            throw new InvalidDataException("C2 generated-level movement first native scheduler trace no longer updates six actor clocks.");
        JsonElement dueSequence = root.GetProperty("dueSequence");
        if (dueSequence.GetArrayLength() != 8)
            throw new InvalidDataException("C2 generated-level movement actor-turn sequence is incomplete.");
        string[] branchSummaries = ["", "3672:53x1,3cda:53x3",
            "3672:19x1,3672:83x1,3abe:19x1,3abe:83x1,3cda:19x1,3cda:83x2,5078:19x1,5078:83x1",
            "3672:53x1,3cda:53x3",
            "3672:31x1,3986:83x1,3abe:31x1,3abe:83x1,3cda:31x1,3cda:83x3,5078:31x1,5078:83x1",
            "3672:19x1,3672:53x1,3abe:19x1,3abe:53x1,3cda:19x1,3cda:53x3,5078:19x1,5078:53x1",
            "3986:83x1,3abe:83x1,3cda:83x1,5078:83x1",
            "3986:53x1,3abe:53x1,3cda:53x1,5078:53x1"];
        for (int index = 0; index < branchSummaries.Length; index++)
        {
            string actual = string.Join(',', dueSequence[index].GetProperty("branchCalls").EnumerateArray()
                .GroupBy(call => $"{call.GetProperty("routine").GetString()}:{call.GetProperty("species").GetByte()}")
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => $"{group.Key}x{group.Count()}"));
            if (actual != branchSummaries[index])
                throw new InvalidDataException($"C2 generated-level actor branch trace differs at due step {index + 1}.");
        }
        ReadOnlySpan<ushort> actions = [1, 1, 3, 3, 5, 5, 7, 7];
        ReadOnlySpan<byte> playerXs = [59, 59, 60, 61, 61, 61, 60, 59];
        ReadOnlySpan<byte> playerYs = [31, 30, 30, 30, 31, 32, 32, 32];
        ReadOnlySpan<uint> playerClocks = [26, 51, 76, 101, 126, 151, 176, 201];
        ReadOnlySpan<uint> randomStates = [0xa2ed986c, 0xa930d9d3, 0xd57a4986, 0x5cfb6275,
            0x9bc2c8b2, 0x81f0e89e, 0x81f0e89e, 0x81f0e89e];
        var activeActorStates = new Dictionary<byte, (byte[] X, byte[] Y, uint[] Clock)>
        {
            [83] = ([20, 20, 20, 20, 21, 21, 22, 22], [8, 8, 9, 9, 10, 10, 11, 11], [51, 51, 101, 101, 151, 151, 201, 201]),
            [19] = ([31, 31, 30, 30, 30, 31, 31, 31], [29, 29, 29, 29, 29, 30, 30, 30], [72, 72, 143, 143, 143, 214, 214, 214]),
            [53] = ([45, 45, 45, 45, 45, 45, 45, 45], [28, 28, 28, 28, 28, 29, 29, 30], [26, 76, 76, 126, 126, 176, 176, 226]),
            [31] = ([42, 42, 42, 42, 42, 42, 42, 42], [15, 15, 15, 15, 16, 16, 16, 16], [101, 101, 101, 101, 201, 201, 201, 201]),
        };
        for (int index = 0; index < dueSequence.GetArrayLength(); index++)
        {
            JsonElement step = dueSequence[index];
            byte[] stepData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> stepRecords = ReadAllocations(step.GetProperty("allocations"));
            if (step.GetProperty("nativeReturn").GetInt32() != 1 || step.GetProperty("action").GetUInt16() != actions[index] ||
                stepData[0x4e23] != playerXs[index] || stepData[0x4e22] != playerYs[index] ||
                BinaryPrimitives.ReadUInt32LittleEndian(stepData.AsSpan(0x3d0a)) != playerClocks[index] ||
                BinaryPrimitives.ReadUInt32LittleEndian(stepData.AsSpan(0x4fca)) != randomStates[index] ||
                stepRecords.Count != initialRecords.Count)
                throw new InvalidDataException("C2 generated-level movement or type-0x35 actor turn differs from the native sequence.");
            foreach (ushort handle in actorHandles)
            {
                byte[] before = initialRecords[handle], current = stepRecords[handle];
                byte type = before[1];
                byte expectedX, expectedY;
                uint expectedClock;
                if ((before[10] & 1) == 0)
                {
                    expectedX = before[23]; expectedY = before[22]; expectedClock = playerClocks[index];
                }
                else if (activeActorStates.TryGetValue(type, out var expected))
                {
                    expectedX = expected.X[index]; expectedY = expected.Y[index]; expectedClock = expected.Clock[index];
                }
                else throw new InvalidDataException($"C2 generated-level movement fixture has an unrecovered active actor type {type}.");
                if (current[23] != expectedX || current[22] != expectedY ||
                    BinaryPrimitives.ReadUInt32LittleEndian(current.AsSpan(14)) != expectedClock)
                    throw new InvalidDataException($"C2 generated-level movement actor type {type} differs from the native route at step {index + 1}.");
            }
        }
        void CompareMove(JsonElement trace, byte[] sourceData, Dictionary<ushort, byte[]> sourceRecords)
        {
            byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
            byte[] data = sourceData.ToArray();
            Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort playerHandle = ItemStore.Word(data, 0x4ef0);
            var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
            var mapObjects = new Dictionary<byte, byte[]>();
            var objectHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
                {
                    objectHandles.Add((byte)index, handle);
                    mapObjects.Add((byte)index, record);
                }
            }
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
                (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
            var session = new EpisodeTwoStartSession(games[1], world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoMoveResult result;
            try { result = session.Move(trace.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 generated-level movement level {ItemStore.Word(sourceData, 0x0096)} action {trace.GetProperty("action").GetUInt16()} reached an unrecovered managed actor path.", exception);
            }
            byte[] managedData = session.World.Player.Data;
            JsonElement[] userCalls = trace.GetProperty("userCalls").EnumerateArray().ToArray();
            bool hasDrawingCalls = userCalls.Select(call => call.GetProperty("name").GetString())
                .SequenceEqual(["SETRECT", "INVALIDATERECT"]);
            if (hasDrawingCalls)
            {
                JsonElement[] arguments = userCalls[0].GetProperty("arguments").EnumerateArray().ToArray();
                if (arguments[4].GetUInt16() is < 0x8000 or >= 0xe000 || arguments[5].GetUInt16() != 0xd000)
                    throw new InvalidDataException("C2 generated-level SetRect no longer targets the isolated native stack buffer.");
            }
            bool gameplayRecordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                (current.AsSpan().SequenceEqual(pair.Value) || hasDrawingCalls && IsViewBuffer(sourceData, pair.Key)));
            if (trace.GetProperty("nativeReturn").GetInt32() != 1 || !result.Moved ||
                !managedData.AsSpan(0, 0xD000).SequenceEqual(nativeData.AsSpan(0, 0xD000)) || !gameplayRecordsMatch)
                throw new InvalidDataException($"C2 generated-level {ItemStore.Word(sourceData, 0x0096)} movement action {trace.GetProperty("action").GetUInt16()} differs from native gameplay state.");
        }
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            if (ItemStore.Word(nativeData, 0x3d0a) != 26 ||
                !initialData.AsSpan(0x4fca, 4).SequenceEqual(nativeData.AsSpan(0x4fca, 4)) ||
                ReadAllocations(trace.GetProperty("allocations")).Count != initialRecords.Count)
                throw new InvalidDataException("C2 independent level-five movement trace has an unexpected clock, RNG or heap count.");
            CompareMove(trace, initialData, initialRecords);
        }
        var routePlayer = new RecoveredEpisodeTwoNewPlayer(initialData.ToArray(), ItemStore.Word(initialData, 0x4ef0),
            initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
        var routeObjects = new Dictionary<byte, byte[]>();
        var routeHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(initialData, 0x4a66 + index * 2);
            if (handle != 0 && initialRecords.TryGetValue(handle, out byte[]? record))
            {
                routeObjects.Add((byte)index, record.ToArray());
                routeHandles.Add((byte)index, handle);
            }
        }
        var routeWorld = new RecoveredEpisodeTwoStartWorld(routePlayer, (short)ItemStore.Word(initialData, 0x0388),
            (short)ItemStore.Word(initialData, 0x038a), new(initialData[0x4e23], initialData[0x4e22]),
            routeObjects, routeHandles);
        var routeSession = new EpisodeTwoStartSession(games[1], routeWorld, importedPartOne: false, showPartOneStory: false);
        JsonElement[] route = root.GetProperty("dueSequence").EnumerateArray().ToArray();
        if (route.Length != 8) throw new InvalidDataException("C2 level-five sequential route capture is incomplete.");
        for (int index = 0; index < route.Length; index++)
        {
            JsonElement step = route[index];
            EpisodeTwoMoveResult result;
            try { result = routeSession.Move(step.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-five sequential route step {index + 1} reached an unrecovered actor turn.", exception);
            }
            byte[] nativeData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(step.GetProperty("allocations"));
            byte[] managedData = routeSession.World.Player.Data;
            int dataDifference = FirstDifference(managedData, nativeData, 0xd000);
            ushort? recordDifference = null;
            int recordOffset = -1;
            foreach (var pair in nativeRecords)
            {
                if (!routeSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current))
                {
                    recordDifference = pair.Key;
                    recordOffset = -1;
                    break;
                }
                int difference = FirstDifference(current, pair.Value, pair.Value.Length);
                if (difference < 0) continue;
                recordDifference = pair.Key;
                recordOffset = difference;
                break;
            }
            if (!result.Moved || step.GetProperty("nativeReturn").GetInt32() != 1 || dataDifference >= 0 ||
                routeSession.World.Player.Items.Count != nativeRecords.Count || recordDifference.HasValue)
            {
                string dataValue = dataDifference < 0 ? "match" : $"{managedData[dataDifference]:x2}/{nativeData[dataDifference]:x2}";
                string recordValue = recordDifference is not { } handle || recordOffset < 0 ? "unavailable" :
                    $"{routeSession.World.Player.Items[handle][recordOffset]:x2}/{nativeRecords[handle][recordOffset]:x2}";
                throw new InvalidDataException($"C2 level-five sequential route step {index + 1} differs from native: data offset {dataDifference} values {dataValue}, heap handle {recordDifference?.ToString("x4") ?? "none"} offset {recordOffset} values {recordValue}.");
            }
        }
        JsonElement additionalStates = root.GetProperty("additionalLevelStates");
        JsonElement[] additionalTraces = root.GetProperty("additionalLevelTraces").EnumerateArray().ToArray();
        (int Level, ushort Action)[] expectedAdditional = [(3, 3), (3, 7), (4, 1), (4, 2), (4, 6), (4, 7), (4, 1)];
        if (additionalTraces.Length != expectedAdditional.Length || additionalStates.EnumerateObject().Count() != 2)
            throw new InvalidDataException("C2 generated-level movement fixture lacks its level-three and level-four captures.");
        for (int index = 0; index < additionalTraces.Length; index++)
        {
            JsonElement trace = additionalTraces[index];
            int level = trace.GetProperty("level").GetInt32();
            if ((level, trace.GetProperty("action").GetUInt16()) != expectedAdditional[index])
                throw new InvalidDataException("C2 generated-level movement fixture changed its supported level-three/four actions.");
            JsonElement state = additionalStates.GetProperty(level.ToString());
            bool wakeRollZero = trace.TryGetProperty("case", out JsonElement traceCase) && traceCase.GetString() == "wake-roll-zero";
            byte[] floorData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            byte[] sourceData = wakeRollZero
                ? Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!)
                : floorData;
            if (ItemStore.Word(floorData, 0x0096) != level ||
                ItemStore.Word(floorData, 0x0388) != (level == 3 ? 48 : 56) ||
                wakeRollZero && ItemStore.Read32(sourceData, 0x4FCA) != 1)
                throw new InvalidDataException("C2 generated-level movement fixture has an invalid source-floor state.");
            Dictionary<ushort, byte[]> records = ReadAllocations(wakeRollZero
                ? trace.GetProperty("sourceAllocations") : state.GetProperty("allocations"));
            ushort action = trace.GetProperty("action").GetUInt16();
            JsonElement[] randomCalls = trace.GetProperty("randomCalls").EnumerateArray().ToArray();
            int expectedCalls = level == 4 && action != 2 ? 1 : 0;
            if (randomCalls.Length != expectedCalls)
                throw new InvalidDataException($"C2 level-{level} action {action} has an unexpected native RNG-call count.");
            if (expectedCalls != 0)
            {
                JsonElement randomCall = randomCalls[0];
                byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
                RandomStep expected = EpisodeTwoRandomRules.Next(ItemStore.Read32(sourceData, 0x4FCA), 2);
                Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
                byte[] nativeSpecies97 = nativeRecords.Values.Single(actor => actor.Length >= 38 && actor[1] == 97);
                bool expectedActive = expected.Value != 0;
                if (randomCall.GetProperty("species").GetInt32() != 97 || randomCall.GetProperty("bound").GetUInt16() != 2 ||
                    randomCall.GetProperty("state").GetUInt32() != ItemStore.Read32(sourceData, 0x4FCA) ||
                    ItemStore.Read32(nativeData, 0x4FCA) != expected.State ||
                    ((nativeSpecies97[10] & 1) != 0) != expectedActive ||
                    BinaryPrimitives.ReadUInt32LittleEndian(nativeSpecies97.AsSpan(14)) != ItemStore.Word(nativeData, 0x3D0A))
                    throw new InvalidDataException("C2 species97 wake RNG result, active flag or no-due clock differs from native.");
            }
            CompareMove(trace, sourceData, records);
        }
        JsonElement stairTrace = root.GetProperty("stairApproachTrace");
        byte[] stairSourceData = Convert.FromHexString(stairTrace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> stairSourceRecords = ReadAllocations(stairTrace.GetProperty("sourceAllocations"));
        int stairCell = 0x0cf2 + (38 * 64 + 35) * 3;
        if (stairTrace.GetProperty("action").GetUInt16() != 3 ||
            !stairTrace.GetProperty("stair").EnumerateArray().Select(value => value.GetByte()).SequenceEqual([(byte)35, (byte)38]) ||
            stairSourceData[0x4e23] != 34 || stairSourceData[0x4e22] != 38 ||
            stairSourceData[stairCell] != 0x13 || stairSourceData[stairCell + 2] != 0 ||
            stairTrace.GetProperty("randomCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 stair-approach trace does not start beside the clear generated down stair.");
        byte[] stairAfter = Convert.FromHexString(stairTrace.GetProperty("dataSegment").GetString()!);
        if (stairTrace.GetProperty("nativeReturn").GetInt32() != 1 || stairAfter[0x4e23] != 35 || stairAfter[0x4e22] != 38)
            throw new InvalidDataException("C2 native stair approach did not move onto its recorded down stair.");
        CompareMove(stairTrace, stairSourceData, stairSourceRecords);
        JsonElement levelFourState = additionalStates.GetProperty("4");
        byte[] levelFourData = Convert.FromHexString(levelFourState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> levelFourRecords = ReadAllocations(levelFourState.GetProperty("allocations"));
        var levelFourObjects = new Dictionary<byte, byte[]>();
        var levelFourHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(levelFourData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            levelFourObjects.Add((byte)index, levelFourRecords[handle]);
            levelFourHandles.Add((byte)index, handle);
        }
        var levelFourWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(levelFourData, ItemStore.Word(levelFourData, 0x4ef0), levelFourRecords),
            (short)ItemStore.Word(levelFourData, 0x0388), (short)ItemStore.Word(levelFourData, 0x038a),
            new(levelFourData[0x4e23], levelFourData[0x4e22]), levelFourObjects, levelFourHandles);
        var levelFourSession = new EpisodeTwoStartSession(games[1], levelFourWorld,
            importedPartOne: false, showPartOneStory: false);
        JsonElement[] levelFourSequence = root.GetProperty("levelFourSequence").EnumerateArray().ToArray();
        if (levelFourSequence.Length != 8)
            throw new InvalidDataException("C2 generated-level fixture lacks the eight-step level-four actor route.");
        byte previousLevelFourX = levelFourData[0x4e23], previousLevelFourY = levelFourData[0x4e22];
        bool hasNativeDrawingState = false;
        foreach (JsonElement step in levelFourSequence.Take(7))
        {
            EpisodeTwoMoveResult moved;
            try { moved = levelFourSession.Move(step.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 generated level-four active species97/115 action {step.GetProperty("action").GetUInt16()} reached an unrecovered actor path.", exception);
            }
            byte[] nativeData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(step.GetProperty("allocations"));
            byte[] managedData = levelFourSession.World.Player.Data;
            bool nativeMoved = nativeData[0x4e23] != previousLevelFourX || nativeData[0x4e22] != previousLevelFourY;
            bool hasDrawingCalls = step.GetProperty("userCalls").EnumerateArray()
                .Select(call => call.GetProperty("name").GetString()).ToHashSet()
                .IsSupersetOf(["SETRECT", "INVALIDATERECT"]);
            hasNativeDrawingState |= hasDrawingCalls;
            if (nativeMoved && !hasDrawingCalls)
                throw new InvalidDataException("C2 generated level-four moved step lacks its native drawing-call evidence.");
            bool recordsMatch = levelFourSession.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                levelFourSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                (current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key)));
            if (moved.Moved != nativeMoved || step.GetProperty("nativeReturn").GetInt32() != (nativeMoved ? 1 : 0) ||
                !LevelFourDataMatches(managedData, nativeData) || !recordsMatch)
            {
                int dataDifference = FirstDifferenceExceptLevelFourStack(managedData, nativeData);
                ushort? recordDifference = recordsMatch ? null : nativeRecords.Keys.FirstOrDefault(handle =>
                    !levelFourSession.World.Player.Items.TryGetValue(handle, out byte[]? current) ||
                    !(current.AsSpan().SequenceEqual(nativeRecords[handle]) || hasNativeDrawingState && IsViewBuffer(levelFourData, handle)));
                string dataValues = dataDifference < 0 ? "match" : $"{managedData[dataDifference]:x2}/{nativeData[dataDifference]:x2}";
                string recordValues = recordDifference is not { } handle || !levelFourSession.World.Player.Items.TryGetValue(handle, out byte[]? currentRecord)
                    ? "unavailable"
                    : $"+{FirstDifference(currentRecord, nativeRecords[handle], currentRecord.Length):X2} " +
                        $"{Convert.ToHexStringLower(currentRecord.AsSpan(0, Math.Min(30, currentRecord.Length)))}/" +
                        Convert.ToHexStringLower(nativeRecords[handle].AsSpan(0, Math.Min(30, nativeRecords[handle].Length)));
                throw new InvalidDataException($"C2 generated level-four sequence action {step.GetProperty("action").GetUInt16()} differs from native (move={moved.Moved}/{nativeMoved}, data=0x{dataDifference:X4} {dataValues}, record={(recordDifference.HasValue ? $"0x{recordDifference.Value:X4} {recordValues}" : "none")}).");
            }
            previousLevelFourX = nativeData[0x4e23]; previousLevelFourY = nativeData[0x4e22];
        }
        JsonElement attackTrace = levelFourSequence[7];
        bool nativeSpecies97Attack = attackTrace.GetProperty("branchCalls").EnumerateArray().Any(call =>
            call.GetProperty("routine").GetString() == "4198" && call.GetProperty("species").GetByte() == 97) &&
            attackTrace.GetProperty("branchCalls").EnumerateArray().Any(call =>
                call.GetProperty("routine").GetString() == "4204" && call.GetProperty("species").GetByte() == 97);
        if (!nativeSpecies97Attack || attackTrace.GetProperty("nativeReturn").GetInt32() != 0)
            throw new InvalidDataException("C2 level-four final route step no longer captures the species97 attack branch.");
        JsonElement[] nativeAttackCalls = attackTrace.GetProperty("attackCalls").EnumerateArray().ToArray();
        if (!nativeAttackCalls.Select(call => call.GetProperty("routine").GetString())
                .SequenceEqual(["descriptor", "hit-test", "damage", "apply-damage"]) ||
            nativeAttackCalls[0].GetProperty("descriptor").GetString() != "022a0081" ||
            nativeAttackCalls[0].GetProperty("attackIndex").GetByte() != 1 ||
            nativeAttackCalls[0].GetProperty("descriptorCount").GetByte() != 2 ||
            nativeAttackCalls[3].GetProperty("applyDamage").GetUInt16() != 1)
            throw new InvalidDataException("C2 Manticore native attack call sequence or applied damage changed.");
        EpisodeTwoMoveResult attackMove;
        JsonElement attackSource = root.GetProperty("levelFourAttackSource");
        byte[] attackSourceData = Convert.FromHexString(attackSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> attackSourceRecords = ReadAllocations(attackSource.GetProperty("allocations"));
        var attackObjects = new Dictionary<byte, byte[]>();
        var attackHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(attackSourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            attackObjects.Add((byte)index, attackSourceRecords[handle]);
            attackHandles.Add((byte)index, handle);
        }
        var attackWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(attackSourceData, ItemStore.Word(attackSourceData, 0x4ef0), attackSourceRecords),
            (short)ItemStore.Word(attackSourceData, 0x0388), (short)ItemStore.Word(attackSourceData, 0x038a),
            new(attackSourceData[0x4e23], attackSourceData[0x4e22]), attackObjects, attackHandles);
        var attackSession = new EpisodeTwoStartSession(games[1], attackWorld,
            importedPartOne: false, showPartOneStory: false);
        try
        {
            attackMove = attackSession.Move(attackTrace.GetProperty("action").GetUInt16());
        }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 level-four species97 native attack did not execute its recovered descriptor.", exception);
        }
        byte[] attackNativeData = Convert.FromHexString(attackTrace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> attackNativeRecords = ReadAllocations(attackTrace.GetProperty("allocations"));
        bool attackRecordsMatch = attackSession.World.Player.Items.Count == attackNativeRecords.Count && attackNativeRecords.All(pair =>
            attackSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key)));
        string nativeAttackMessage = string.Join("\n", attackTrace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        if (!attackMove.Moved) throw new InvalidDataException("C2 native Manticore attack step did not move the player.");
        if (attackMove.Message != nativeAttackMessage)
            throw new InvalidDataException($"C2 Manticore attack message differs: expected '{nativeAttackMessage}', got '{attackMove.Message}'.");
        int attackDifference = FirstDifference(attackSession.World.Player.Data, attackNativeData, 0x8000);
        if (attackDifference >= 0)
            throw new InvalidDataException($"C2 Manticore attack data differs at 0x{attackDifference:X}: expected 0x{attackNativeData[attackDifference]:X2}, got 0x{attackSession.World.Player.Data[attackDifference]:X2}.");
        if (!attackRecordsMatch)
        {
            ushort mismatch = attackNativeRecords.First(pair => !attackSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) ||
                !(current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key))).Key;
            throw new InvalidDataException($"C2 Manticore attack heap record 0x{mismatch:X4} differs from native.");
        }
        (uint Seed, short Resistance, short InputHealth, ushort? Damage, short Health, byte Phase, string? DeathReason, string Message)[] attackCases =
        [
            (0x7d00da22, 0, 10, null, 10, 1, null, "The Manticore missed you!"),
            (0x34c9b542, 0, 10, 8, 2, 1, null, "The Manticore bites you!"),
            (0x34c9b542, 1, 10, 4, 6, 1, null, "The Manticore bites you!\nYou resist the attack!"),
            (0xc7597597, -1, 10, 2, 8, 1, null, "The Manticore bites you!\nYou are vulnerable to the attack!"),
            (0x34c9b542, 0, 1, 8, -7, 4, "Killed by a Manticore", "The Manticore bites you!")
        ];
        JsonElement[] attackVariants = root.GetProperty("levelFourAttackVariants").EnumerateArray().ToArray();
        if (attackVariants.Length != attackCases.Length)
            throw new InvalidDataException("C2 Manticore fixture lacks the seeded hit, miss and resistance cases.");
        for (int index = 0; index < attackCases.Length; index++)
            CompareManticoreAttackVariant(games[1], attackSource, attackVariants[index], attackCases[index]);
        (byte Kind, bool Hidden, byte Dexterity, short Resistance, short Health, short ResultHealth, uint Random,
            byte Phase, string? DeathReason, ushort DeathSubject, byte Terrain, byte Flags, byte TrapState, string Message)[] trapCases =
        [
            (5, true, 0, 0, 100, 91, 0xe37e3706, 1, null, 0x16a, 0x23, 0x02, 0, "You are hit by falling rocks!"),
            (5, true, 255, 0, 100, 100, 0x92c55619, 1, null, 0x16a, 0x23, 0x02, 0, "You are barely missed by falling rocks!"),
            (5, true, 0, 1, 100, 96, 0xe37e3706, 1, null, 0x16a, 0x23, 0x02, 0, "You are hit by falling rocks!\nYou resist the attack!"),
            (5, true, 0, 0, 1, -8, 0xe37e3706, 4, "Killed by A deadfall", 0x16a, 0x23, 0x02, 0, "You are hit by falling rocks!"),
            (6, true, 0, 0, 100, 96, 0xe37e3706, 1, null, 0x1e1, 0x22, 0x03, 0x86, "You are hit by a dart!"),
            (6, true, 100, 0, 100, 100, 0x92c55619, 1, null, 0x1e1, 0x22, 0x03, 0x86, "You are barely missed by a dart!"),
            (6, true, 0, 0, 1, -3, 0xe37e3706, 4, "Killed by a dart trap", 0x1e1, 0x22, 0x03, 0x86, "You are hit by a dart!"),
            (2, true, 0, 0, 100, 94, 0xe37e3706, 1, null, 0x168, 0x22, 0x03, 0x82, "You are hit by an arrow!"),
            (2, true, 100, 0, 100, 100, 0x92c55619, 1, null, 0x168, 0x22, 0x03, 0x82, "You are barely missed by an arrow!"),
            (2, true, 0, 1, 100, 97, 0xe37e3706, 1, null, 0x168, 0x22, 0x03, 0x82, "You are hit by an arrow!\nYou resist the attack!"),
            (2, true, 0, 0, 1, -5, 0xe37e3706, 4, "Killed by An arrow trap", 0x168, 0x22, 0x03, 0x82, "You are hit by an arrow!"),
            (7, true, 0, 0, 100, 91, 0xe37e3706, 1, null, 0x167, 0x22, 0x03, 0x87, "You are hit by a scything blade!"),
            (7, true, 100, 0, 100, 100, 0x92c55619, 1, null, 0x167, 0x22, 0x03, 0x87, "You are barely missed by a scything blade!"),
            (7, true, 0, 1, 100, 96, 0xe37e3706, 1, null, 0x167, 0x22, 0x03, 0x87, "You are hit by a scything blade!\nYou resist the attack!"),
            (7, true, 0, 0, 1, -8, 0xe37e3706, 4, "Killed by A blade trap", 0x167, 0x22, 0x03, 0x87, "You are hit by a scything blade!"),
            (1, true, 255, 0, 100, 96, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x81, "You fell into a pit!"),
            (1, true, 0, 1, 100, 98, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x81, "You fell into a pit!\nYou resist the attack!"),
            (1, true, 0, 0, 1, -3, 0x92c55619, 4, "Killed by A pit", 0x165, 0x22, 0x03, 0x81, "You fell into a pit!"),
            (1, false, 0, 0, 100, 100, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x01, "You carefully skirt the pit."),
            (1, false, 255, 0, 100, 94, 0xe37e3706, 1, null, 0x165, 0x22, 0x03, 0x01, "You slip skirting the pit!"),
            (1, false, 0, 1, 100, 100, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x01, "You carefully skirt the pit."),
            (1, false, 0, 0, 100, 99, 0x1c5983f7, 1, null, 0x165, 0x22, 0x03, 0x01, "You slip skirting the pit!"),
            (4, true, 0, 0, 100, 98, 0x92c55619, 1, null, 0x169, 0x22, 0x03, 0x84, "You fell into a pool of water!"),
            (4, true, 0, 0, 1, -1, 0x92c55619, 4, "Killed by A deep pool of water", 0x169, 0x22, 0x03, 0x84, "You fell into a pool of water!"),
            (4, true, 0, 0, 100, 97, 0x92c55619, 1, null, 0x169, 0x22, 0x03, 0x84, "You fell into a pool of water!"),
            (8, true, 0, 0, 100, 94, 0x92c55619, 1, null, 0x166, 0x24, 0x02, 0x80, "You are engulfed in flames!"),
            (8, true, 0, 0, 1, -5, 0x92c55619, 4, "Killed by A fire trap", 0x166, 0x24, 0x02, 0x80, "You are engulfed in flames!"),
            (8, true, 0, 1, 100, 97, 0x92c55619, 1, null, 0x166, 0x24, 0x02, 0x80, "You are engulfed in flames!\nYou resist the attack!"),
            (9, true, 0, 0, 100, 95, 0x92c55619, 1, null, 0x1e2, 0x22, 0x03, 0x89, "You are sprayed with acid!"),
            (9, true, 0, 0, 1, -4, 0x92c55619, 4, "Killed by an acid trap", 0x1e2, 0x22, 0x03, 0x89, "You are sprayed with acid!"),
            (10, true, 0, 0, 100, 94, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 0, 1, -5, 0x92c55619, 4, "Killed by a glyph of warding", 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 1, 100, 97, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!\nYou resist the attack!"),
            (10, true, 0, 0, 100, 99, 0x00010dce, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 0, 100, 90, 0xe6671687, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 2, 100, 99, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!\nYou resist the attack!"),
            (10, true, 0, -1, 100, 100, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!\nYou resist the attack!")
        ];
        JsonElement[] trapVariants = root.GetProperty("trapTraces").EnumerateArray().ToArray();
        if (trapVariants.Length != trapCases.Length + 8)
            throw new InvalidDataException("C2 generated-floor trap fixture lacks the captured kind-one through eleven outcomes.");
        for (int index = 0; index < trapCases.Length; index++)
            CompareGeneratedTrap(games[1], trapVariants[index], trapCases[index]);
        for (int index = trapCases.Length; index < trapVariants.Length - 3; index++)
            CompareGeneratedTeleportTrap(games[1], trapVariants[index]);
        CompareGeneratedTrapdoor(games[1], trapVariants[^3], 0, 4);
        CompareGeneratedTrapdoor(games[1], trapVariants[^2], 0x01010101, 5);
        CompareGeneratedTrapdoor(games[1], trapVariants[^1], 0x392456de, 5);
        byte[] guardedData = initialData.ToArray();
        int northCell = 0x0CF2 + (31 * 64 + 59) * 3;
        guardedData[northCell + 1] |= 1;
        Dictionary<ushort, byte[]> guardedRecords = initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort guardedPlayer = ItemStore.Word(guardedData, 0x4EF0);
        var guardedWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(guardedData, guardedPlayer, guardedRecords),
            (short)ItemStore.Word(guardedData, 0x0388), (short)ItemStore.Word(guardedData, 0x038A),
            new(guardedData[0x4E23], guardedData[0x4E22]),
            new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var guardedSession = new EpisodeTwoStartSession(games[1], guardedWorld, importedPartOne: false, showPartOneStory: false);
        byte[] guardedBefore = guardedData.ToArray();
        try
        {
            guardedSession.Move(1);
            throw new InvalidDataException("C2 generated-floor movement accepted a tile event without its recovered handler.");
        }
        catch (NotSupportedException) { }
        if (!guardedData.AsSpan().SequenceEqual(guardedBefore))
            throw new InvalidDataException("C2 generated-floor event refusal mutated the source world.");
        byte[] searchData = initialData.ToArray();
        Dictionary<ushort, byte[]> searchRecords = initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var searchWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(searchData, ItemStore.Word(searchData, 0x4ef0), searchRecords),
            (short)ItemStore.Word(searchData, 0x0388), (short)ItemStore.Word(searchData, 0x038a),
            new(searchData[0x4e23], searchData[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var searchSession = new EpisodeTwoStartSession(games[1], searchWorld, importedPartOne: false, showPartOneStory: false);
        byte[] searchBefore = searchData.ToArray();
        Dictionary<ushort, byte[]> searchRecordsBefore = searchRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        string? searchRefusal = null;
        try { searchSession.Move(42); }
        catch (NotSupportedException error) { searchRefusal = error.Message; }
        if (searchRefusal != "C2 generated-floor Search requires the unrecovered 600-tick scheduler path." ||
            !searchData.AsSpan().SequenceEqual(searchBefore) || searchRecords.Any(pair =>
                !pair.Value.AsSpan().SequenceEqual(searchRecordsBefore[pair.Key])))
            throw new InvalidDataException("C2 generated-floor Search did not refuse before mutating the source world.");
        byte[] stairData = initialData.ToArray();
        int downStair = 0x3da2 + 5 * 36 + 2 * 4;
        stairData[0x4e22] = stairData[downStair]; stairData[0x4e23] = stairData[downStair + 1];
        var stairWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(stairData, ItemStore.Word(stairData, 0x4ef0),
                initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
            (short)ItemStore.Word(stairData, 0x0388), (short)ItemStore.Word(stairData, 0x038a),
            new(stairData[0x4e23], stairData[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var stairSession = new EpisodeTwoStartSession(games[1], stairWorld, importedPartOne: false, showPartOneStory: false);
        byte[] stairBefore = stairData.ToArray();
        try
        {
            stairSession.Move(10);
            throw new InvalidDataException("C2 generated stair transition to level six bypassed the recovered level cap.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains("outside three through five", StringComparison.Ordinal)) { }
        if (!stairData.AsSpan().SequenceEqual(stairBefore))
            throw new InvalidDataException("C2 generated stair refusal mutated the source world.");
        if (!root.GetProperty("limitations").EnumerateArray().Any(item => item.GetString()!.Contains("do not establish other seeds", StringComparison.Ordinal)))
            throw new InvalidDataException("C2 generated-level movement fixture no longer states its captured scope.");
        Console.WriteLine("PASS C2 generated-level movement: captured level-five route, seven level-four steps, seeded species97 attacks, trap outcomes, and linked-content actor relocation.");
    }

    static void CompareGeneratedTeleportTrap(NeImage image, JsonElement trace)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        ushort player = ItemStore.Word(sourceData, 0x4ef0);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, player, sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x8000);
        if (trace.GetProperty("trapKind").GetByte() != 3 ||
            trace.GetProperty("nativeReturn").GetInt32() != 1 ||
            !move.Moved || move.Message != nativeMessage || nativeMessage != "You trigger a teleport trap!" ||
            difference >= 0 || !recordsMatch ||
            ItemStore.Word(nativeRecords[checked((ushort)trace.GetProperty("trap")[3].GetInt32())], 4) != 0x0083 ||
            move.State.X != nativeData[0x4e23] || move.State.Y != nativeData[0x4e22])
            throw new InvalidDataException($"C2 generated-floor teleport trap differs at 0x{difference:X4}: message='{move.Message}'/'{nativeMessage}', destination={move.State.X},{move.State.Y}/{nativeData[0x4e23]},{nativeData[0x4e22]}, recordsMatch={recordsMatch}.");
    }

    static void CompareGeneratedTrap(NeImage image, JsonElement trace,
        (byte Kind, bool Hidden, byte Dexterity, short Resistance, short Health, short ResultHealth, uint Random,
            byte Phase, string? DeathReason, ushort DeathSubject, byte Terrain, byte Flags, byte TrapState, string Message) expected)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        DateTime nativeClock = new(2026, 10, 23, 10, 20, 30);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        string nativeDeathReason = Encoding.Latin1.GetString(nativeData.AsSpan(0x4e94, 80)).Split('\0')[0];
        string managedDeathReason = Encoding.Latin1.GetString(session.World.Player.Data.AsSpan(0x4e94, 80)).Split('\0')[0];
        ushort[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        int cell = 0x0cf2 + (trap[1] * 64 + trap[0]) * 3;
        int dataDifference = FirstDifference(session.World.Player.Data, nativeData, 0x8000);
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        JsonElement[] damageCalls = trace.GetProperty("attackCalls").EnumerateArray().ToArray();
        if (!move.Moved || move.Message != nativeMessage ||
            dataDifference >= 0 || nativeData[cell] != expected.Terrain || nativeData[cell + 1] != expected.Flags ||
            nativeData[cell + 2] != trap[2] || nativeRecords[trap[3]][4] != expected.TrapState ||
            trace.GetProperty("trapKind").GetByte() != expected.Kind ||
            trace.GetProperty("hidden").GetBoolean() != expected.Hidden ||
            expected.Kind == 4 && trace.GetProperty("carriedWeight").GetUInt32() != (expected.ResultHealth == 97 ? 5000u : 1500u) ||
            trace.GetProperty("dexterity").GetByte() != expected.Dexterity ||
            (expected.Kind == 8 ? trace.GetProperty("fireResistance").GetInt16() : expected.Kind == 10 ? trace.GetProperty("impactResistance").GetInt16() : trace.GetProperty("resistance").GetInt16()) != expected.Resistance ||
            trace.GetProperty("health").GetInt16() != expected.Health ||
            damageCalls.Length != 0 && damageCalls.Single().GetProperty("deathSubject").GetUInt16() != expected.DeathSubject ||
            move.Message != expected.Message || unchecked((short)ItemStore.Word(nativeData, 0x4e02)) != expected.ResultHealth ||
            session.World.Player.Data[0x4fce] != expected.Phase || nativeData[0x4fce] != expected.Phase ||
            nativeDeathReason != (expected.DeathReason ?? "") || managedDeathReason != (expected.DeathReason ?? "") ||
            ItemStore.Read32(nativeData, 0x4fca) != expected.Random || !recordsMatch ||
            ItemStore.Word(sourceRecords[ItemStore.Word(sourceData, 0x4fd2)], 0) != 0)
            throw new InvalidDataException($"C2 generated-floor trap kind {expected.Kind} differs: moved={move.Moved}, message='{move.Message}'/'{nativeMessage}', dataDifference=0x{dataDifference:X4}, random=0x{ItemStore.Read32(session.World.Player.Data, 0x4fca):X8}/0x{ItemStore.Read32(nativeData, 0x4fca):X8}, health={ItemStore.Word(session.World.Player.Data, 0x4e02)}/{ItemStore.Word(nativeData, 0x4e02)}, recordsMatch={recordsMatch}.");

        byte[] guardedData = sourceData.ToArray();
        Dictionary<ushort, byte[]> guardedRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var guardedObjects = new Dictionary<byte, byte[]>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(guardedData, 0x4a66 + index * 2);
            if (handle != 0) guardedObjects.Add((byte)index, guardedRecords[handle]);
        }
        guardedRecords[trap[3]][4] = 12;
        var guardedWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(guardedData, ItemStore.Word(guardedData, 0x4ef0), guardedRecords),
            (short)ItemStore.Word(guardedData, 0x0388), (short)ItemStore.Word(guardedData, 0x038a),
            new(guardedData[0x4e23], guardedData[0x4e22]), guardedObjects, handles);
        var guardedSession = new EpisodeTwoStartSession(image, guardedWorld, importedPartOne: false, showPartOneStory: false);
        byte[] guardedBefore = guardedData.ToArray();
        string? refusal = null;
        try { guardedSession.Move(trace.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException error) { refusal = error.Message; }
        if (refusal != "This C2 generated-floor event or trap type is not recovered." ||
            !guardedData.AsSpan().SequenceEqual(guardedBefore) ||
            guardedRecords[trap[3]][4] != 12)
            throw new InvalidDataException("Unsupported C2 generated-floor trap did not refuse before mutation.");
    }

    static void CompareGeneratedTrapdoor(NeImage image, JsonElement trace, uint seed, ushort destinationLevel)
    {
        if (destinationLevel == 5)
        {
            JsonElement[] dispatches = trace.GetProperty("transitionDispatches").EnumerateArray().ToArray();
            byte[] roster = [35, 83, 19, 12, 53, 3, 31, 47, 106];
            if (dispatches.Length != 17 || dispatches.Any(item => item.GetProperty("level").GetUInt16() != 5) ||
                !dispatches.Take(8).Select((item, index) => item.GetProperty("mode").GetByte() == 0 &&
                    item.GetProperty("clock").GetUInt32() == 1 &&
                    item.GetProperty("actors").EnumerateArray().Select(actor => actor.GetProperty("species").GetByte())
                        .SequenceEqual(roster.Take(index + 1))).All(match => match) ||
                !dispatches.Skip(8).Select((item, index) => item.GetProperty("mode").GetByte() == 1 &&
                    item.GetProperty("clock").GetUInt32() == 26 &&
                    item.GetProperty("currentSpecies").GetByte() == roster[index] &&
                    item.GetProperty("actors").EnumerateArray().Select(actor => actor.GetProperty("species").GetByte())
                        .SequenceEqual(roster)).All(match => match) ||
                dispatches[^1].GetProperty("random").GetUInt32() != 0xa930d9d3)
                throw new InvalidDataException("C2 level-five trapdoor native dispatch roster or RNG sequence changed.");
        }
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        ushort sourceGlobalHandle = trace.GetProperty("sourceNextGlobalHandle").GetUInt16();
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        if (trace.GetProperty("sourceNextHandle").GetUInt16() != sourceRecords.Keys.Max() + 2 ||
            trace.GetProperty("nextHandle").GetUInt16() != nativeRecords.Keys.Max() + 2)
            throw new InvalidDataException("C2 kind-eleven trapdoor trace does not retain its native local-heap high-water handles.");
        if (trace.GetProperty("nextGlobalHandle").GetUInt16() != sourceGlobalHandle + 2 ||
            ItemStore.Word(nativeData, 0x0cd6) != sourceGlobalHandle ||
            trace.GetProperty("globalAllocations").GetArrayLength() !=
                trace.GetProperty("sourceGlobalAllocations").GetArrayLength() + 1)
            throw new InvalidDataException("C2 kind-eleven trapdoor trace did not restore and advance the native global allocator.");
        if (trace.GetProperty("trapKind").GetByte() != 11 || trace.GetProperty("seed").GetUInt32() != seed ||
            ItemStore.Word(sourceData, 0x0096) != 3 || ItemStore.Word(nativeData, 0x0096) != destinationLevel ||
            trace.GetProperty("destinationLevel").GetUInt16() != destinationLevel)
            throw new InvalidDataException("C2 kind-eleven trapdoor fixture does not capture the requested level-three drop.");
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        if (destinationLevel == 5)
            CompareGeneratedTrapdoorLevelFiveGenerator(image, trace, sourceData, sourceRecords, objects, handles);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        byte[] cacheData = sourceData.ToArray();
        Dictionary<ushort, byte[]> cacheRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Dictionary<byte, byte[]> cacheObjects = objects.ToDictionary(pair => pair.Key, pair => cacheRecords[handles[pair.Key]]);
        var cacheWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(cacheData, ItemStore.Word(cacheData, 0x4ef0), cacheRecords),
            (short)ItemStore.Word(cacheData, 0x0388), (short)ItemStore.Word(cacheData, 0x038a),
            new(cacheData[0x4e23], cacheData[0x4e22]), cacheObjects,
            handles.ToDictionary(pair => pair.Key, pair => pair.Value));
        byte[] terrain = image.Data(image.Segments[17]);
        byte[] appearances = Enumerable.Range(0, 256).Select(tile => terrain[0xf6 + tile * 4]).ToArray();
        byte[] categories = Enumerable.Range(0, 256).Select(tile => terrain[0xf7 + tile * 4]).ToArray();
        var cacheItems = new ItemStore(cacheWorld, image);
        var trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetInt16()).ToArray();
        if (!EpisodeTwoPlayerMovementRules.MoveGeneratedDungeonFloorStep(cacheData, appearances,
                trace.GetProperty("action").GetUInt16(), allowSpikeTrap: true, advanceCalendar: false))
            throw new InvalidDataException("C2 kind-eleven trapdoor cache replay did not enter the trap tile.");
        _ = EpisodeTwoDungeonTrapActions.TriggerRandomTrapdoor(image, cacheData, cacheObjects, handles,
            cacheItems, new(trap[0], trap[1]));
        cacheWorld = cacheWorld with
        {
            Player = cacheWorld.Player with { Items = cacheItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        ushort cacheHandle = trace.GetProperty("sourceNextGlobalHandle").GetUInt16();
        byte[] encodedCache = EpisodeTwoLevelCacheRecovery.Save(cacheWorld, cacheHandle);
        JsonElement nativeCache = trace.GetProperty("globalAllocations").EnumerateArray().Single(block =>
            block.GetProperty("handle").GetUInt16() == cacheHandle);
        byte[] nativeCacheBytes = Convert.FromHexString(nativeCache.GetProperty("hex").GetString()!);
        if (!encodedCache.AsSpan().SequenceEqual(nativeCacheBytes) ||
            !cacheData.AsSpan(0x0cd2, 6).SequenceEqual(nativeData.AsSpan(0x0cd2, 6)) ||
            ItemStore.Word(cacheData, 0x3d9c + ItemStore.Word(cacheData, 0x0096) * 36) != cacheHandle)
            throw new InvalidDataException("C2 kind-eleven trapdoor source cache bytes or GlobalAlloc metadata differ from native.");
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        Dictionary<ushort, byte[]> managedRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            managedRecords.TryAdd(pair.Value, session.World.MapObjects[pair.Key]);
        bool recordsMatch = managedRecords.Count == nativeRecords.Count && nativeRecords.All(pair =>
            managedRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x6000);
        if (!move.Moved || move.Message != nativeMessage || nativeMessage != "You fall through a trap door!" ||
            ItemStore.Word(session.World.Player.Data, 0x0096) != destinationLevel || difference >= 0 || !recordsMatch)
        {
            string recordDiffs = string.Join(";", nativeRecords.Where(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                .Select(pair =>
                {
                    if (!managedRecords.TryGetValue(pair.Key, out byte[]? actual)) return $"{pair.Key:X4}:missing";
                    if (actual.Length != pair.Value.Length) return $"{pair.Key:X4}:length{actual.Length}/{pair.Value.Length}";
                    int offset = FirstDifference(actual, pair.Value, actual.Length);
                    return $"{pair.Key:X4}+{offset:X2}:{actual[offset]:X2}/{pair.Value[offset]:X2}";
                }));
            throw new InvalidDataException($"C2 generated-floor kind-eleven transition differs from native: level={ItemStore.Word(session.World.Player.Data, 0x0096)}, message='{move.Message}'/'{nativeMessage}', dataDifference=0x{difference:X4}, recordsMatch={recordsMatch}, recordDiffs={recordDiffs}.");
        }
        if (trace.GetProperty("followup").ValueKind == JsonValueKind.Object)
        {
            JsonElement followup = trace.GetProperty("followup");
            EpisodeTwoMoveResult moved;
            try { moved = session.Move(followup.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            { throw new InvalidDataException("C2 level-five post-trapdoor linked-list actor relocation remains unrecovered.", exception); }
            byte[] followupData = Convert.FromHexString(followup.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> followupRecords = ReadAllocations(followup.GetProperty("allocations"));
            Dictionary<ushort, byte[]> followupManagedRecords = session.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                followupManagedRecords.TryAdd(pair.Value, session.World.MapObjects[pair.Key]);
            int dataDifference = FirstDifference(session.World.Player.Data, followupData, 0x6000);
            bool followupRecordsMatch = followupManagedRecords.Count == followupRecords.Count && followupRecords.All(pair =>
                followupManagedRecords.TryGetValue(pair.Key, out byte[]? current) && current.AsSpan().SequenceEqual(pair.Value));
            string followupMessage = string.Join("\n", followup.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            if (!moved.Moved || followup.GetProperty("nativeReturn").GetInt32() != 0 || dataDifference >= 0 ||
                !followupRecordsMatch || moved.Message != (followupMessage.Length == 0 ? null : followupMessage))
                throw new InvalidDataException($"C2 level-five post-trapdoor linked-content actor relocation differs from native: moved={moved.Moved}, nativeReturn={followup.GetProperty("nativeReturn").GetInt32()}, data=0x{dataDifference:X4}, heap={followupRecordsMatch}, message='{moved.Message}'/'{followupMessage}'.");
        }
    }

    static void CompareGeneratedTrapdoorLevelFiveGenerator(NeImage image, JsonElement trace, byte[] sourceData,
        Dictionary<ushort, byte[]> sourceRecords, Dictionary<byte, byte[]> sourceObjects,
        Dictionary<byte, ushort> sourceHandles)
    {
        byte[] data = sourceData.ToArray();
        Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Dictionary<byte, byte[]> objects = sourceObjects.ToDictionary(pair => pair.Key, pair => records[sourceHandles[pair.Key]]);
        Dictionary<byte, ushort> handles = sourceHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        byte[] terrain = image.Data(image.Segments[17]);
        byte[] appearances = Enumerable.Range(0, 256).Select(tile => terrain[0xf6 + tile * 4]).ToArray();
        int[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetInt32()).ToArray();
        if (!EpisodeTwoPlayerMovementRules.MoveGeneratedDungeonFloorStep(data, appearances,
                trace.GetProperty("action").GetUInt16(), allowSpikeTrap: true, advanceCalendar: false))
            throw new InvalidDataException("C2 level-five boundary replay did not enter the native trap cell.");
        var items = new ItemStore(world, image);
        _ = EpisodeTwoDungeonTrapActions.TriggerRandomTrapdoor(image, data, objects, handles, items,
            new((short)trap[0], (short)trap[1]));
        world = world with { Player = world.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) } };
        ushort sourceCacheHandle = trace.GetProperty("sourceNextGlobalHandle").GetUInt16();
        EpisodeTwoLevelCacheRecovery.Save(world, sourceCacheHandle);
        world = EpisodeTwoLevelCacheRecovery.ClearActiveFloor(world, items);
        ItemStore.Put(data, 0x0096, 5);
        ItemStore.Put(data, 0x0388, data[0x3da0 + 5 * 36]);
        ItemStore.Put(data, 0x038a, data[0x3da1 + 5 * 36]);
        JsonElement nativeInput = trace.GetProperty("nativeGeneratorInput");
        byte[] expectedInputData = Convert.FromHexString(nativeInput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedInputRecords = ReadAllocations(nativeInput.GetProperty("allocations"));
        int inputDifference = FirstDifference(data, expectedInputData, 0x6000);
        bool inputRecordsMatch = items.Records.Count == expectedInputRecords.Count && expectedInputRecords.All(pair =>
            items.Records.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        if (inputDifference >= 0 || !inputRecordsMatch || items.NextHandle != nativeInput.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five transition differs at native generator entry: data=0x{inputDifference:X4}, rng={ItemStore.Read32(data, 0x4fca):X8}/{ItemStore.Read32(expectedInputData, 0x4fca):X8}, records={items.Records.Count}/{expectedInputRecords.Count} match={inputRecordsMatch}, next={items.NextHandle:X4}/{nativeInput.GetProperty("nextHandle").GetUInt16():X4}, player=({data[0x4e23]},{data[0x4e22]})/({expectedInputData[0x4e23]},{expectedInputData[0x4e22]}).");
        uint seed = StartupClockRules.Sample(() => new DateTime(2026, 10, 23, 10, 20, 30, 400), StartupClockRules.CompiledDefault);
        world = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        JsonElement nativeOutput = trace.GetProperty("nativeGeneratorOutput");
        byte[] expectedData = Convert.FromHexString(nativeOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(nativeOutput.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in world.ObjectHandles) actualRecords.TryAdd(pair.Value, world.MapObjects[pair.Key]);
        int outputDifference = FirstDifference(data, expectedData, 0x6000);
        bool outputRecordsMatch = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
            actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        if (outputDifference >= 0 || !outputRecordsMatch || items.NextHandle != nativeOutput.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five generated level differs from native output: data=0x{outputDifference:X4}, rng={ItemStore.Read32(data, 0x4fca):X8}/{ItemStore.Read32(expectedData, 0x4fca):X8}, records={actualRecords.Count}/{expectedRecords.Count} match={outputRecordsMatch}, next={items.NextHandle:X4}/{nativeOutput.GetProperty("nextHandle").GetUInt16():X4}.");
    }

    static void CompareManticoreAttackVariant(NeImage image, JsonElement source, JsonElement trace,
        (uint Seed, short Resistance, short InputHealth, ushort? Damage, short Health, byte Phase, string? DeathReason, string Message) expected)
    {
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        BinaryPrimitives.WriteUInt32LittleEndian(sourceData.AsSpan(0x4fca), expected.Seed);
        BinaryPrimitives.WriteInt16LittleEndian(sourceData.AsSpan(0x4a1e + 7 * 2), expected.Resistance);
        BinaryPrimitives.WriteInt16LittleEndian(sourceData.AsSpan(0x4e02), expected.InputHealth);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        JsonElement[] calls = trace.GetProperty("attackCalls").EnumerateArray().ToArray();
        string[] expectedCalls = expected.Damage.HasValue
            ? ["descriptor", "hit-test", "damage", "apply-damage"]
            : ["descriptor", "hit-test"];
        ushort[] bounds = trace.GetProperty("randomCalls").EnumerateArray()
            .Select(call => call.GetProperty("bound").GetUInt16()).ToArray();
        ushort[] expectedBounds = expected.Damage.HasValue ? [100, 8] : [100];
        int dataDifference = FirstDifference(session.World.Player.Data, nativeData, 0x8000);
        string nativeDeathReason = Encoding.Latin1.GetString(nativeData.AsSpan(0x4e94, 80)).Split('\0')[0];
        string managedDeathReason = Encoding.Latin1.GetString(session.World.Player.Data.AsSpan(0x4e94, 80)).Split('\0')[0];
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        if (trace.GetProperty("inputRandom").GetUInt32() != expected.Seed ||
            trace.GetProperty("inputResistance").GetInt16() != expected.Resistance ||
            trace.GetProperty("inputHealth").GetInt16() != expected.InputHealth ||
            trace.GetProperty("nativeReturn").GetInt32() != 0 || !move.Moved || move.Message != nativeMessage ||
            nativeMessage != expected.Message || BinaryPrimitives.ReadInt16LittleEndian(nativeData.AsSpan(0x4e02)) != expected.Health ||
            BinaryPrimitives.ReadInt16LittleEndian(session.World.Player.Data.AsSpan(0x4e02)) != expected.Health ||
            nativeData[0x4fce] != expected.Phase || session.World.Player.Data[0x4fce] != expected.Phase ||
            nativeDeathReason != (expected.DeathReason ?? "") || managedDeathReason != (expected.DeathReason ?? "") ||
            dataDifference >= 0 ||
            !recordsMatch || !calls.Select(call => call.GetProperty("routine").GetString()).SequenceEqual(expectedCalls) ||
            calls[0].GetProperty("descriptor").GetString() != "022a0081" ||
            !bounds.SequenceEqual(expectedBounds) ||
            expected.Damage is ushort damage && calls[3].GetProperty("applyDamage").GetUInt16() != damage)
            throw new InvalidDataException($"C2 Manticore seeded attack (seed 0x{expected.Seed:X8}, input health {expected.InputHealth}, resistance {expected.Resistance}) differs: move={move.Moved}, return={trace.GetProperty("nativeReturn").GetInt32()}, dataDifference=0x{dataDifference:X4}, health {BinaryPrimitives.ReadInt16LittleEndian(nativeData.AsSpan(0x4e02))}/{BinaryPrimitives.ReadInt16LittleEndian(session.World.Player.Data.AsSpan(0x4e02))} expected {expected.Health}, phase {nativeData[0x4fce]}/{session.World.Player.Data[0x4fce]} expected {expected.Phase}, death '{nativeDeathReason}'/'{managedDeathReason}' expected '{expected.DeathReason}', message '{nativeMessage}'/'{move.Message}' expected '{expected.Message}', calls [{string.Join(',', calls.Select(call => call.GetProperty("routine").GetString()))}], random [{string.Join(',', bounds)}], recordsMatch={recordsMatch}.");
    }

    static int FirstDifference(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right, int length)
    {
        for (int index = 0; index < length; index++)
            if (left[index] != right[index]) return index;
        return -1;
    }

    static bool LevelFourDataMatches(byte[] managed, byte[] native) =>
        managed.AsSpan(0, NativeLevelFourStackStart).SequenceEqual(native.AsSpan(0, NativeLevelFourStackStart)) &&
        managed.AsSpan(NativeLevelFourStackEnd, 0xD000 - NativeLevelFourStackEnd)
            .SequenceEqual(native.AsSpan(NativeLevelFourStackEnd, 0xD000 - NativeLevelFourStackEnd));

    static int FirstDifferenceExceptLevelFourStack(byte[] managed, byte[] native)
    {
        int difference = FirstDifference(managed, native, NativeLevelFourStackStart);
        if (difference >= 0) return difference;
        for (int index = NativeLevelFourStackEnd; index < 0xD000; index++)
            if (managed[index] != native[index]) return index;
        return -1;
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static bool IsViewBuffer(byte[] data, ushort handle)
    {
        ushort pointer = ItemStore.Word(data, handle);
        return pointer is >= 0xde30 and < 0xe010;
    }
}
