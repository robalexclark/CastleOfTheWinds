using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedSpiderTurnSelfTest
{
    const string FixtureHash = "9d363113f9c0862cf74d6b2db7dcae5eae722013a46d188ce860ef73dcda3907";
    const string ResultHash = "ed45360a0351bdf58b84d83025ca430ddb9738bf38261cec987e7b9d0774b5c8";
    const string RouteFixtureHash = "d0f49b2e567fd54aab694929f4a282e910dc700bc2845d83e930130859cfaf2c";
    const string RouteResultHash = "e93302b62e6a2276e3f8c53469de233d6ebcb32cd96e6d1212bd53fe9a70a552";
    const string Tile18RouteFixtureHash = "ddd5c77b22c213ffcce688e3ff746c14f7132a51dc82d1025345468ae74ede4a";
    const string Tile18RouteResultHash = "ae73ea7981ee3963eac4ce6ce495543e4e1f68c4e7b599d4bb458df14b24b9ec";
    const string LevelFourDownStairFixtureHash = "a6d4c09ce0411217f95aa61c7ee8f76fc6a5b70fcd7a557a150dab90eaec4ed4";
    const string LevelFourDownStairResultHash = "c6b0d38e8e113ee0057c8466b564530717b282f96d2d748af9f03cf6b06d3b15";
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-spider-turn-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 native Spider-turn fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(new ushort[] { 5, 1, 5 }) &&
                root.GetProperty("steps")[2].GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()).SequenceEqual(["The Giant Trapdoor Spider bites you!"]),
            "C2 native Spider-turn fixture source or outcome changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] segment = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 Spider native {property.Name} bytes changed.");
        }

        JsonElement state = root.GetProperty("input");
        byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(state.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var session = new EpisodeTwoStartSession(games[1], world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true);

        JsonElement[] steps = root.GetProperty("steps").EnumerateArray().ToArray();
        foreach (JsonElement step in steps)
        {
            EpisodeTwoMoveResult result = session.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string[] messages = step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            string actualMessage = string.Join("\n", messages);
            if (result.Message != (actualMessage.Length == 0 ? null : actualMessage) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 generated Spider action {step.GetProperty("action").GetUInt16()} differs from native movement, actor, message or heap state.");
        }
        Console.WriteLine("PASS C2 generated level-three Spider: three native floor moves reproduce the due scheduled bite, clock, RNG, messages, gameplay data and complete heap.");
        RunEntryRoute(games[1]);
    }

    static void RunEntryRoute(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-spider-route-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == RouteFixtureHash,
            "C2 native generated Spider-route fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RouteResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(
                    new ushort[]
                    {
                        2, 2, 3, 3, 3, 3, 4, 4, 3, 2, 2, 1, 1, 42, 8, 7, 7, 7, 7, 7, 7, 7, 7, 7,
                        8, 1, 3, 4, 5, 6, 7, 2, 2, 2, 6, 4, 4, 3, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
                        2, 2, 2, 2, 1, 1, 1, 1, 2, 2, 2, 2, 4, 4, 4, 4, 5, 5, 5, 5, 5, 5, 5, 10
                    }),
            "C2 native generated Spider-route source or actions changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] segment = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 generated Spider-route {property.Name} bytes changed.");
        }

        JsonElement state = root.GetProperty("input");
        byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(state.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        Dictionary<ushort, byte[]> inputCaches = state.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: inputCaches,
            generatedFloorNextHandle: state.GetProperty("nextHandle").GetUInt16());
        foreach (JsonElement step in root.GetProperty("steps").EnumerateArray())
        {
            EpisodeTwoMoveResult result = session.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string[] messages = step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            string actualMessage = string.Join("\n", messages);
            if (result.Message != (actualMessage.Length == 0 ? null : actualMessage) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 generated Spider entry route action {step.GetProperty("action").GetUInt16()} differs from native gameplay, messages or complete heap.");
        }
        byte[] finalData = session.World.Player.Data;
        if (ItemStore.Word(finalData, 0x0096) != 4 || finalData[0x4e23] != 22 || finalData[0x4e22] != 6)
            throw new InvalidDataException("C2 generated level-three route no longer descends to its native level-four entry.");
        JsonElement arrival = root.GetProperty("levelFourArrival");
        byte[] arrivalData = Convert.FromHexString(arrival.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> arrivalRecords = ReadAllocations(arrival.GetProperty("allocations"));
        if (!finalData.AsSpan(0, 0x6000).SequenceEqual(arrivalData.AsSpan(0, 0x6000)) ||
            SessionRecords(session).Count != arrivalRecords.Count || arrivalRecords.Any(pair =>
                !SessionRecords(session).TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 generated level-three descent does not reproduce the captured level-four arrival heap.");
        JsonElement stairReturn = root.GetProperty("levelFourUpStairReturn");
        JsonElement returnOutput = stairReturn.GetProperty("output");
        var returnObjects = new Dictionary<byte, byte[]>();
        var returnHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(arrivalData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            returnObjects.Add((byte)index, arrivalRecords[handle]);
            returnHandles.Add((byte)index, handle);
        }
        var returnWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(arrivalData, ItemStore.Word(arrivalData, 0x4ef0), arrivalRecords),
            (short)ItemStore.Word(arrivalData, 0x0388), (short)ItemStore.Word(arrivalData, 0x038a),
            new(arrivalData[0x4e23], arrivalData[0x4e22]), returnObjects, returnHandles);
        var returnSession = new EpisodeTwoStartSession(image, returnWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: session.GeneratedFloorCaches,
            generatedFloorNextHandle: arrival.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult returnResult = returnSession.Move(stairReturn.GetProperty("action").GetUInt16());
        byte[] returnData = Convert.FromHexString(returnOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> returnRecords = ReadAllocations(returnOutput.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualReturnRecords = SessionRecords(returnSession);
        string returnMessage = string.Join("\n", stairReturn.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!));
        Dictionary<ushort, byte[]> nativeCaches = stairReturn.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        int returnDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            returnSession.World.Player.Data[index] != returnData[index], -1);
        ushort? returnHeapDifference = returnRecords.Keys.Union(actualReturnRecords.Keys).Order().Where(handle =>
            !returnRecords.TryGetValue(handle, out byte[]? expected) ||
            !actualReturnRecords.TryGetValue(handle, out byte[]? actual) || !expected.AsSpan().SequenceEqual(actual))
            .Select(handle => (ushort?)handle).FirstOrDefault();
        if (returnResult.Moved != (stairReturn.GetProperty("nativeReturn").GetInt32() != 0) ||
            returnResult.Message != (returnMessage.Length == 0 ? null : returnMessage) ||
            !returnSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(returnData.AsSpan(0, 0x6000)) ||
            returnSession.GeneratedFloorNextHandle != returnOutput.GetProperty("nextHandle").GetUInt16() ||
            actualReturnRecords.Count != returnRecords.Count || returnRecords.Any(pair =>
                !actualReturnRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            returnSession.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                !returnSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 generated level-four up-stair return differs from native: moved {returnResult.Moved}, destination {ItemStore.Word(returnSession.World.Player.Data, 0x0096)}, data {returnDataDifference:x}, heap {returnHeapDifference?.ToString("x4") ?? "match"} {actualReturnRecords.Count}/{returnRecords.Count}, allocator {returnSession.GeneratedFloorNextHandle:x4}/{returnOutput.GetProperty("nextHandle").GetUInt16():x4}, cache {returnSession.GeneratedFloorCaches.Count}/{nativeCaches.Count}, message {returnResult.Message ?? "null"}/{returnMessage}.");
        Console.WriteLine("PASS C2 generated level-four up stair: action9 returns to regenerated level three with native gameplay data, cached floor payload, allocator and complete heap matching.");
        JsonElement downReturn = root.GetProperty("levelThreeReturnDownStair");
        JsonElement downOutput = downReturn.GetProperty("output");
        EpisodeTwoMoveResult downResult = returnSession.Move(downReturn.GetProperty("action").GetUInt16());
        byte[] downData = Convert.FromHexString(downOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> downRecords = ReadAllocations(downOutput.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualDownRecords = SessionRecords(returnSession);
        string downMessage = string.Join("\n", downReturn.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!));
        Dictionary<ushort, byte[]> downCaches = downReturn.GetProperty("globalAllocationsAfter").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        bool nativeDownMoved = returnData[0x4e23] != downData[0x4e23] || returnData[0x4e22] != downData[0x4e22];
        int downDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            returnSession.World.Player.Data[index] != downData[index], -1);
        ushort? downHeapDifference = downRecords.Keys.Union(actualDownRecords.Keys).Order().Where(handle =>
            !downRecords.TryGetValue(handle, out byte[]? expected) ||
            !actualDownRecords.TryGetValue(handle, out byte[]? actual) || !expected.AsSpan().SequenceEqual(actual))
            .Select(handle => (ushort?)handle).FirstOrDefault();
        if (downResult.Moved != nativeDownMoved || downResult.Message != (downMessage.Length == 0 ? null : downMessage) ||
            !returnSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(downData.AsSpan(0, 0x6000)) ||
            returnSession.GeneratedFloorNextHandle != downOutput.GetProperty("nextHandle").GetUInt16() ||
            actualDownRecords.Count != downRecords.Count || downRecords.Any(pair =>
                !actualDownRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            returnSession.GeneratedFloorCaches.Count != downCaches.Count || downCaches.Any(pair =>
                !returnSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 regenerated level-three down stair differs from native: moved {downResult.Moved}/{nativeDownMoved}, destination {ItemStore.Word(returnSession.World.Player.Data, 0x0096)}, data {downDataDifference:x}, heap {downHeapDifference?.ToString("x4") ?? "match"} {actualDownRecords.Count}/{downRecords.Count}, allocator {returnSession.GeneratedFloorNextHandle:x4}/{downOutput.GetProperty("nextHandle").GetUInt16():x4}, cache {returnSession.GeneratedFloorCaches.Count}/{downCaches.Count}, message {downResult.Message ?? "null"}/{downMessage}.");
        Console.WriteLine("PASS C2 regenerated level-three down stair: action10 enters level four with native gameplay data, retained cache, allocator and complete heap matching.");
        JsonElement[] reentryMoves = root.GetProperty("levelThreeReturnDownStairMoves").EnumerateArray().ToArray();
        if (reentryMoves.Length != 8)
            throw new InvalidDataException("C2 regenerated level-four first movement frontier is incomplete.");
        int matchedReentryMoves = 0;
        int refusedPlayerMeleeMoves = 0;
        int refusedObjectOrEventMoves = 0;
        foreach (JsonElement step in reentryMoves)
        {
            var branchObjects = new Dictionary<byte, byte[]>();
            var branchHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(downData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                branchObjects.Add((byte)index, downRecords[handle]);
                branchHandles.Add((byte)index, handle);
            }
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(downData, ItemStore.Word(downData, 0x4ef0), downRecords),
                (short)ItemStore.Word(downData, 0x0388), (short)ItemStore.Word(downData, 0x038a),
                new(downData[0x4e23], downData[0x4e22]), branchObjects, branchHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: returnSession.GeneratedFloorCaches,
                generatedFloorNextHandle: downOutput.GetProperty("nextHandle").GetUInt16());
            byte[] branchDataBefore = branchSession.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> branchRecordsBefore = SessionRecords(branchSession);
            Dictionary<ushort, byte[]> branchCachesBefore = branchSession.GeneratedFloorCaches
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            EpisodeTwoMoveResult branchResult;
            try
            {
                branchResult = branchSession.Move(step.GetProperty("action").GetUInt16());
            }
            catch (NotSupportedException exception) when (
                exception.Message.Contains("generated-floor player melee is not recovered", StringComparison.Ordinal) ||
                exception.Message.Contains("generated-floor movement through objects, events or traps is not recovered", StringComparison.Ordinal))
            {
                Dictionary<ushort, byte[]> refusedRecords = SessionRecords(branchSession);
                if (!branchSession.World.Player.Data.AsSpan().SequenceEqual(branchDataBefore) ||
                    branchRecordsBefore.Count != refusedRecords.Count || branchRecordsBefore.Any(pair =>
                        !refusedRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                    branchCachesBefore.Count != branchSession.GeneratedFloorCaches.Count || branchCachesBefore.Any(pair =>
                        !branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 generated level-four action {step.GetProperty("action").GetUInt16()} changed the floor before refusing an unrecovered movement path.");
                if (exception.Message.Contains("generated-floor player melee is not recovered", StringComparison.Ordinal))
                    refusedPlayerMeleeMoves++;
                else
                    refusedObjectOrEventMoves++;
                continue;
            }
            JsonElement output = step.GetProperty("output");
            byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = step.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                    block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool nativeMoved = downData[0x4e23] != expectedData[0x4e23] || downData[0x4e22] != expectedData[0x4e22];
            if (step.GetProperty("handlerCalls").GetArrayLength() != 0 || step.GetProperty("randomCalls").GetArrayLength() != 0 ||
                branchResult.Moved != nativeMoved || branchResult.Message != (message.Length == 0 ? null : message) ||
                !branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                branchSession.GeneratedFloorNextHandle != output.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                branchSession.GeneratedFloorCaches.Count != expectedCaches.Count || expectedCaches.Any(pair =>
                    !branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 regenerated level-four action {step.GetProperty("action").GetUInt16()} differs from native gameplay, messages, cache, allocator or complete heap.");
            matchedReentryMoves++;
        }
        Console.WriteLine($"PASS C2 regenerated level-four first movement: {matchedReentryMoves} directions match native; {refusedPlayerMeleeMoves} player-melee and {refusedObjectOrEventMoves} object/event directions explicitly refuse without changing the floor.");
        RunReentrySecondFrontier(image, root);
        foreach (JsonElement step in root.GetProperty("levelFourFirstMoves").EnumerateArray())
        {
            EpisodeTwoMoveResult result = session.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string[] messages = step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            string message = string.Join("\n", messages);
            bool nativeMoved = arrivalData[0x4e23] != expected[0x4e23] || arrivalData[0x4e22] != expected[0x4e22];
            ushort? heapDifference = expectedRecords.Keys.Union(actualRecords.Keys).Order().Where(handle =>
                !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !actualRecords.TryGetValue(handle, out byte[]? actualRecord) || !expectedRecord.AsSpan().SequenceEqual(actualRecord))
                .Select(handle => (ushort?)handle).FirstOrDefault();
            ushort nativeNext = step.GetProperty("output").GetProperty("nextHandle").GetUInt16();
            ushort nativeHeapEnd = step.GetProperty("output").GetProperty("nextPointer").GetUInt16();
            bool dataMatches = LevelFourRouteDataMatches(session.World.Player.Data, expected, nativeHeapEnd);
            if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !dataMatches || nativeNext != session.GeneratedFloorNextHandle ||
                actualRecords.Count != expectedRecords.Count || heapDifference is not null)
            {
                int difference = FirstLevelFourRouteDataDifference(session.World.Player.Data, expected);
                throw new InvalidDataException($"C2 generated level-four arrival action {step.GetProperty("action").GetUInt16()}: move {result.Moved}/{nativeMoved}, data {difference:x}, heap {heapDifference?.ToString("x4") ?? "match"} {actualRecords.Count}/{expectedRecords.Count}, allocator {session.GeneratedFloorNextHandle:x4}/{nativeNext:x4}, message {result.Message ?? "null"}/{message}.");
            }
            arrivalData = expected;
        }
        JsonElement[] secondMoves = root.GetProperty("levelFourSecondMoves").EnumerateArray().ToArray();
        if (secondMoves.Length != 64)
            throw new InvalidDataException("C2 generated level-four second movement frontier is incomplete.");
        foreach (IGrouping<ushort, JsonElement> frontier in secondMoves.GroupBy(step => step.GetProperty("firstAction").GetUInt16()))
        {
            JsonElement first = root.GetProperty("levelFourFirstMoves").EnumerateArray()
                .Single(step => step.GetProperty("action").GetUInt16() == frontier.Key);
            JsonElement firstOutput = first.GetProperty("output");
            byte[] branchData = Convert.FromHexString(firstOutput.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> branchRecords = ReadAllocations(firstOutput.GetProperty("allocations"));
            var branchObjects = new Dictionary<byte, byte[]>();
            var branchHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(branchData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                branchObjects.Add((byte)index, branchRecords[handle]);
                branchHandles.Add((byte)index, handle);
            }
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld,
                importedPartOne: false, showPartOneStory: false, movementAllowed: true,
                generatedFloorNextHandle: firstOutput.GetProperty("nextHandle").GetUInt16());
            foreach (JsonElement step in frontier)
            {
                EpisodeTwoMoveResult result = branchSession.Move(step.GetProperty("action").GetUInt16());
                JsonElement output = step.GetProperty("output");
                byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
                Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
                string[] messages = step.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!).ToArray();
                string message = string.Join("\n", messages);
                bool nativeMoved = branchData[0x4e23] != expected[0x4e23] || branchData[0x4e22] != expected[0x4e22];
                ushort nativeNext = output.GetProperty("nextHandle").GetUInt16();
                if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                    !LevelFourRouteDataMatches(branchSession.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) ||
                    branchSession.GeneratedFloorNextHandle != nativeNext || actualRecords.Count != expectedRecords.Count ||
                    expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? actual) ||
                        !actual.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 generated level-four second action {frontier.Key}/{step.GetProperty("action").GetUInt16()} differs from native movement, messages or complete heap.");
                branchData = expected;
            }
        }
        JsonElement[] thirdMoves = root.GetProperty("levelFourThirdMoves").EnumerateArray().ToArray();
        if (thirdMoves.Length != 480)
            throw new InvalidDataException("C2 generated level-four third movement frontier is incomplete.");
        int thirdMoved = 0, thirdBlocked = 0, poisonGasBranches = 0;
        foreach (IGrouping<(ushort First, ushort Second), JsonElement> frontier in thirdMoves.GroupBy(step =>
                     (step.GetProperty("firstAction").GetUInt16(), step.GetProperty("secondAction").GetUInt16())))
        {
            JsonElement second = secondMoves.Single(step =>
                step.GetProperty("firstAction").GetUInt16() == frontier.Key.First &&
                step.GetProperty("action").GetUInt16() == frontier.Key.Second);
            JsonElement secondOutput = second.GetProperty("output");
            byte[] branchData = Convert.FromHexString(secondOutput.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> branchRecords = ReadAllocations(secondOutput.GetProperty("allocations"));
            var branchObjects = new Dictionary<byte, byte[]>();
            var branchHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(branchData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                branchObjects.Add((byte)index, branchRecords[handle]);
                branchHandles.Add((byte)index, handle);
            }
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld,
                importedPartOne: false, showPartOneStory: false, movementAllowed: true,
                generatedFloorNextHandle: secondOutput.GetProperty("nextHandle").GetUInt16());
            foreach (JsonElement step in frontier)
            {
                EpisodeTwoMoveResult result = branchSession.Move(step.GetProperty("action").GetUInt16());
                JsonElement output = step.GetProperty("output");
                byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
                Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
                string[] messages = step.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!).ToArray();
                string message = string.Join("\n", messages);
                bool nativeMoved = branchData[0x4e23] != expected[0x4e23] || branchData[0x4e22] != expected[0x4e22];
                ushort nativeNext = output.GetProperty("nextHandle").GetUInt16();
                if (result.Moved) thirdMoved++; else thirdBlocked++;
                if (message.StartsWith("A cloud of gas surrounds you!", StringComparison.Ordinal)) poisonGasBranches++;
                if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                    !LevelFourRouteDataMatches(branchSession.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) ||
                    branchSession.GeneratedFloorNextHandle != nativeNext || actualRecords.Count != expectedRecords.Count ||
                    expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? actual) ||
                        !actual.AsSpan().SequenceEqual(pair.Value)))
                {
                    int difference = FirstLevelFourRouteDataDifference(branchSession.World.Player.Data, expected);
                    ushort? heapDifference = expectedRecords.Keys.Union(actualRecords.Keys).Order().Where(handle =>
                        !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                        !actualRecords.TryGetValue(handle, out byte[]? actualRecord) || !expectedRecord.AsSpan().SequenceEqual(actualRecord))
                        .Select(handle => (ushort?)handle).FirstOrDefault();
                    byte[] actualData = branchSession.World.Player.Data;
                    string changed = string.Join(",", Enumerable.Range(0, 0x6000).Where(i => actualData[i] != expected[i]).Take(16)
                        .Select(i => $"{i:x}:{actualData[i]:x2}/{expected[i]:x2}"));
                    throw new InvalidDataException($"C2 generated level-four third action {frontier.Key.First}/{frontier.Key.Second}/{step.GetProperty("action").GetUInt16()}: moved {result.Moved}/{nativeMoved}, data {difference:x}, bytes {changed}, heap {heapDifference?.ToString("x4") ?? "match"} {actualRecords.Count}/{expectedRecords.Count}, allocator {branchSession.GeneratedFloorNextHandle:x4}/{nativeNext:x4}, message {result.Message ?? "null"}/{message}.");
                }
                branchData = expected;
            }
        }
        if (thirdMoved != 353 || thirdBlocked != 127 || poisonGasBranches != 1)
            throw new InvalidDataException($"C2 generated level-four third frontier counts changed: {thirdMoved} moved, {thirdBlocked} blocked, {poisonGasBranches} Poison Gas.");
        JsonElement fourthSource = root.GetProperty("levelFourFourthSource").GetProperty("output");
        byte[] fourthData = Convert.FromHexString(fourthSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> fourthRecords = ReadAllocations(fourthSource.GetProperty("allocations"));
        var fourthObjects = new Dictionary<byte, byte[]>();
        var fourthHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(fourthData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            fourthObjects.Add((byte)index, fourthRecords[handle]);
            fourthHandles.Add((byte)index, handle);
        }
        var fourthWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(fourthData, ItemStore.Word(fourthData, 0x4ef0), fourthRecords),
            (short)ItemStore.Word(fourthData, 0x0388), (short)ItemStore.Word(fourthData, 0x038a),
            new(fourthData[0x4e23], fourthData[0x4e22]), fourthObjects, fourthHandles);
        var fourthSession = new EpisodeTwoStartSession(image, fourthWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            generatedFloorNextHandle: fourthSource.GetProperty("nextHandle").GetUInt16());
        JsonElement[] fourthMoves = root.GetProperty("levelFourFourthMoves").EnumerateArray().ToArray();
        if (fourthMoves.Length != 8)
            throw new InvalidDataException("C2 generated level-four fourth movement frontier is incomplete.");
        foreach (JsonElement step in fourthMoves)
        {
            EpisodeTwoMoveResult result = fourthSession.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(fourthSession);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            bool nativeMoved = fourthData[0x4e23] != expected[0x4e23] || fourthData[0x4e22] != expected[0x4e22];
            if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !LevelFourRouteDataMatches(fourthSession.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) ||
                fourthSession.GeneratedFloorNextHandle != output.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 generated level-four fourth action {step.GetProperty("action").GetUInt16()} differs from native movement, messages, allocator or complete heap.");
            fourthData = expected;
        }
        JsonElement fifthSource = root.GetProperty("levelFourFifthSource");
        byte[] fifthSourceData = Convert.FromHexString(fifthSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> fifthSourceRecords = ReadAllocations(fifthSource.GetProperty("allocations"));
        Dictionary<ushort, byte[]> fourthEndRecords = SessionRecords(fourthSession);
        if (!fourthData.AsSpan(0, 0x6000).SequenceEqual(fifthSourceData.AsSpan(0, 0x6000)) ||
            fourthSession.GeneratedFloorNextHandle != fifthSource.GetProperty("nextHandle").GetUInt16() ||
            fourthEndRecords.Count != fifthSourceRecords.Count || fifthSourceRecords.Any(pair =>
                !fourthEndRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 generated level-four fifth route source does not follow the fourth continuation.");
        JsonElement[] fifthMoves = root.GetProperty("levelFourFifthMoves").EnumerateArray().ToArray();
        if (fifthMoves.Length != 8 || !root.GetProperty("levelFourFifthActions").EnumerateArray()
                .Select(value => value.GetUInt16()).SequenceEqual(Enumerable.Repeat((ushort)4, 8)))
            throw new InvalidDataException("C2 generated level-four fifth route continuation is incomplete.");
        foreach (JsonElement step in fifthMoves)
        {
            EpisodeTwoMoveResult result = fourthSession.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(fourthSession);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            bool nativeMoved = fourthData[0x4e23] != expected[0x4e23] || fourthData[0x4e22] != expected[0x4e22];
            if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !LevelFourRouteDataMatches(fourthSession.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) ||
                fourthSession.GeneratedFloorNextHandle != output.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 generated level-four fifth route action differs from native movement, messages, allocator or complete heap.");
            fourthData = expected;
        }
        JsonElement sixthSource = root.GetProperty("levelFourSixthSource");
        byte[] sixthSourceData = Convert.FromHexString(sixthSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sixthSourceRecords = ReadAllocations(sixthSource.GetProperty("allocations"));
        Dictionary<ushort, byte[]> fifthEndRecords = SessionRecords(fourthSession);
        if (!fourthData.AsSpan(0, 0x6000).SequenceEqual(sixthSourceData.AsSpan(0, 0x6000)) ||
            fourthSession.GeneratedFloorNextHandle != sixthSource.GetProperty("nextHandle").GetUInt16() ||
            fifthEndRecords.Count != sixthSourceRecords.Count || sixthSourceRecords.Any(pair =>
                !fifthEndRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 generated level-four sixth route source does not follow the fifth continuation.");
        JsonElement[] sixthMoves = root.GetProperty("levelFourSixthMoves").EnumerateArray().ToArray();
        if (sixthMoves.Length != 8)
            throw new InvalidDataException("C2 generated level-four sixth movement frontier is incomplete.");
        foreach (JsonElement step in sixthMoves)
        {
            EpisodeTwoMoveResult result = fourthSession.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(fourthSession);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            bool nativeMoved = fourthData[0x4e23] != expected[0x4e23] || fourthData[0x4e22] != expected[0x4e22];
            if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !LevelFourRouteDataMatches(fourthSession.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) ||
                fourthSession.GeneratedFloorNextHandle != output.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 generated level-four sixth action {step.GetProperty("action").GetUInt16()} differs from native movement, messages, allocator or complete heap.");
            fourthData = expected;
        }
        JsonElement seventhSource = root.GetProperty("levelFourSeventhSource");
        byte[] seventhSourceData = Convert.FromHexString(seventhSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> seventhSourceRecords = ReadAllocations(seventhSource.GetProperty("allocations"));
        Dictionary<ushort, byte[]> sixthEndRecords = SessionRecords(fourthSession);
        if (!fourthData.AsSpan(0, 0x6000).SequenceEqual(seventhSourceData.AsSpan(0, 0x6000)) ||
            fourthSession.GeneratedFloorNextHandle != seventhSource.GetProperty("nextHandle").GetUInt16() ||
            sixthEndRecords.Count != seventhSourceRecords.Count || seventhSourceRecords.Any(pair =>
                !sixthEndRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 generated level-four seventh route source does not follow the sixth continuation.");
        JsonElement[] seventhMoves = root.GetProperty("levelFourSeventhMoves").EnumerateArray().ToArray();
        if (seventhMoves.Length != 8)
            throw new InvalidDataException("C2 generated level-four seventh movement frontier is incomplete.");
        foreach (JsonElement step in seventhMoves)
        {
            EpisodeTwoMoveResult result = fourthSession.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(fourthSession);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            bool nativeMoved = fourthData[0x4e23] != expected[0x4e23] || fourthData[0x4e22] != expected[0x4e22];
            if (result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !LevelFourRouteDataMatches(fourthSession.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) ||
                fourthSession.GeneratedFloorNextHandle != output.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 generated level-four seventh action {step.GetProperty("action").GetUInt16()} differs from native movement, messages, allocator or complete heap.");
            fourthData = expected;
        }
        Console.WriteLine("PASS C2 generated Spider route: 72 actions reach level four; 8 first, 64 second, 480 third, 8 fourth, 8 fifth, 8 sixth and 8 seventh route moves match native gameplay, messages, allocator and complete heap.");
        RunLevelFourTile18Route(image);
        RunLevelFourDownStair(image);
    }

    static void RunReentrySecondFrontier(NeImage image, JsonElement root)
    {
        JsonElement source = root.GetProperty("levelThreeReturnDownStairSecondSource");
        JsonElement sourceOutput = source.GetProperty("output");
        byte[] data = Convert.FromHexString(sourceOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(sourceOutput.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: caches,
            generatedFloorNextHandle: sourceOutput.GetProperty("nextHandle").GetUInt16());
        JsonElement[] moves = root.GetProperty("levelThreeReturnDownStairSecondMoves").EnumerateArray().ToArray();
        if (moves.Length != 8) throw new InvalidDataException("C2 regenerated level-four sequential re-entry frontier is incomplete.");
        int matchedMoves = 0, refusedAfterDeath = 0;
        foreach (JsonElement step in moves)
        {
            if (session.World.Player.Data[0x4fce] == 4)
            {
                byte[] beforeData = session.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> beforeRecords = SessionRecords(session);
                Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                try
                {
                    _ = session.Move(step.GetProperty("action").GetUInt16());
                    throw new InvalidDataException("C2 dead-player movement unexpectedly succeeded after native lethal turn.");
                }
                catch (NotSupportedException exception) when (exception.Message == "A dead Episode Two character cannot move.")
                {
                    Dictionary<ushort, byte[]> afterRecords = SessionRecords(session);
                    if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                        beforeRecords.Count != afterRecords.Count || beforeRecords.Any(pair =>
                            !afterRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                        beforeCaches.Count != session.GeneratedFloorCaches.Count || beforeCaches.Any(pair =>
                            !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                        throw new InvalidDataException("C2 dead-player movement refusal changed the captured floor.");
                    refusedAfterDeath++;
                    continue;
                }
            }
            byte oldX = session.World.Player.Data[0x4e23], oldY = session.World.Player.Data[0x4e22];
            EpisodeTwoMoveResult result = session.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = step.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                    block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool nativeMoved = oldX != expectedData[0x4e23] || oldY != expectedData[0x4e22];
            if (step.GetProperty("handlerCalls").GetArrayLength() != 0 || step.GetProperty("randomCalls").GetArrayLength() != 0 ||
                result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != output.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                session.GeneratedFloorCaches.Count != expectedCaches.Count || expectedCaches.Any(pair =>
                    !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 regenerated level-four sequential re-entry action {step.GetProperty("action").GetUInt16()} differs from native movement, actor, cache or complete heap state.");
            matchedMoves++;
        }
        Console.WriteLine($"PASS C2 regenerated level-four sequential re-entry route: {matchedMoves} native actions match through the captured lethal Cave Bear turn; {refusedAfterDeath} later actions explicitly refuse without mutation.");
        RunReentryThirdFrontier(image, root);
    }

    static void RunReentryThirdFrontier(NeImage image, JsonElement root)
    {
        JsonElement source = root.GetProperty("levelThreeReturnDownStairThirdSource");
        JsonElement sourceOutput = source.GetProperty("output");
        byte[] data = Convert.FromHexString(sourceOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(sourceOutput.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        JsonElement[] moves = root.GetProperty("levelThreeReturnDownStairThirdMoves").EnumerateArray().ToArray();
        if (moves.Length != 8) throw new InvalidDataException("C2 regenerated level-four live third frontier is incomplete.");
        int matched = 0, refused = 0;
        foreach (JsonElement step in moves)
        {
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), mapObjects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches,
                generatedFloorNextHandle: sourceOutput.GetProperty("nextHandle").GetUInt16());
            byte[] beforeData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeRecords = SessionRecords(session);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            EpisodeTwoMoveResult result;
            try { result = session.Move(step.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                Dictionary<ushort, byte[]> afterRecords = SessionRecords(session);
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) || beforeRecords.Count != afterRecords.Count ||
                    beforeRecords.Any(pair => !afterRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                    beforeCaches.Count != session.GeneratedFloorCaches.Count || beforeCaches.Any(pair =>
                        !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 live third-frontier action {step.GetProperty("action").GetUInt16()} mutated state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            byte[] expectedData = Convert.FromHexString(step.GetProperty("output").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(step.GetProperty("output").GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = step.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                    block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool nativeMoved = data[0x4e23] != expectedData[0x4e23] || data[0x4e22] != expectedData[0x4e22];
            if (step.GetProperty("handlerCalls").GetArrayLength() != 0 || step.GetProperty("randomCalls").GetArrayLength() != 0 ||
                result.Moved != nativeMoved || result.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != step.GetProperty("output").GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                session.GeneratedFloorCaches.Count != expectedCaches.Count || expectedCaches.Any(pair =>
                    !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 live third-frontier action {step.GetProperty("action").GetUInt16()} differs from native gameplay, cache, actor or complete heap state.");
            matched++;
        }
        Console.WriteLine($"PASS C2 regenerated level-four live third frontier: {matched} native branches match; {refused} unsupported combat/event branches explicitly refuse without mutation.");
    }

    static void RunLevelFourTile18Route(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-four-tile18-route-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == Tile18RouteFixtureHash,
            "C2 native level-four tile18 route fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == RouteFixtureHash &&
                root.GetProperty("sourceResultSha256").GetString() == RouteResultHash &&
                root.GetProperty("resultSha256").GetString() == Tile18RouteResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(
                    new ushort[] { 2, 4, 4, 4, 5, 6, 6, 4, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4,
                        6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 7, 6, 6, 6, 8, 8, 7, 8, 8, 7, 6, 6, 6, 7, 8, 8 }),
            "C2 native level-four tile18 route source or action sequence changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] segment = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 tile18 route {property.Name} bytes changed.");
        }

        JsonElement arrival = root.GetProperty("levelFourArrival");
        byte[] data = Convert.FromHexString(arrival.GetProperty("dataSegment").GetString()!);
        EpisodeTwoStairConnection? entryStair = EpisodeTwoGeneratedStairRules.FindConnection(data, 9);
        if (entryStair is not { DestinationLevel: 3 } || entryStair.Value.X != 22 || entryStair.Value.Y != 6)
            throw new InvalidDataException("C2 level-four arrival stair no longer resolves to its native level-three connection.");
        Dictionary<ushort, byte[]> records = ReadAllocations(arrival.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            generatedFloorNextHandle: arrival.GetProperty("nextHandle").GetUInt16());
        foreach (JsonElement step in root.GetProperty("steps").EnumerateArray())
        {
            EpisodeTwoMoveResult result = session.Move(step.GetProperty("action").GetUInt16());
            JsonElement output = step.GetProperty("output");
            byte[] expected = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            bool nativeMoved = data[0x4e23] != expected[0x4e23] || data[0x4e22] != expected[0x4e22];
            bool matches = result.Moved == nativeMoved && result.Message == (message.Length == 0 ? null : message) &&
                LevelFourRouteDataMatches(session.World.Player.Data, expected, output.GetProperty("nextPointer").GetUInt16()) &&
                session.GeneratedFloorNextHandle == output.GetProperty("nextHandle").GetUInt16() &&
                actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                    actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            if (step.GetProperty("handlerCalls").GetArrayLength() != 0 ||
                step.GetProperty("randomCalls").GetArrayLength() != 0 || !matches)
                throw new InvalidDataException($"C2 generated level-four route action {step.GetProperty("action").GetUInt16()} differs from native gameplay, messages, allocator or complete heap.");
            data = expected;
        }
        if (data[0x4e23] != 10 || data[0x4e22] != 23 || data[0x0cf2 + (23 * 64 + 10) * 3] != 18 ||
            EpisodeTwoGeneratedStairRules.FindConnection(data, 9) is not null)
            throw new InvalidDataException("C2 generated level-four route no longer reaches tile 0x12 at (10,23), which has no stair connection.");

        JsonElement search = root.GetProperty("postRouteSearch"), searchOutput = search.GetProperty("output");
        EpisodeTwoMoveResult searchResult = session.Move(search.GetProperty("action").GetUInt16());
        byte[] searchExpectedData = Convert.FromHexString(searchOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> searchExpectedRecords = ReadAllocations(searchOutput.GetProperty("allocations"));
        Dictionary<ushort, byte[]> searchActualRecords = SessionRecords(session);
        bool searchDataMatches = LevelFourRouteDataMatches(session.World.Player.Data, searchExpectedData,
            searchOutput.GetProperty("nextPointer").GetUInt16());
        bool searchAllocatorMatches = session.GeneratedFloorNextHandle == searchOutput.GetProperty("nextHandle").GetUInt16();
        bool searchRecordsMatch = searchActualRecords.Count == searchExpectedRecords.Count && searchExpectedRecords.All(pair =>
            searchActualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        bool searchTraceMatches = search.GetProperty("statusCalls").GetArrayLength() == 0 && search.GetProperty("handlerCalls").GetArrayLength() == 0 &&
            search.GetProperty("branchCalls").GetArrayLength() == 0 && search.GetProperty("randomCalls").GetArrayLength() == 0;
        bool searchMatches = searchResult.Moved && search.GetProperty("nativeReturn").GetInt32() == 0 &&
            string.IsNullOrEmpty(searchResult.Message) && searchDataMatches && searchAllocatorMatches && searchRecordsMatch && searchTraceMatches &&
            ItemStore.Read32(searchExpectedData, 0x3d0a) == 6339;
        if (!searchMatches)
        {
            int dataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
                session.World.Player.Data[index] != searchExpectedData[index], -1);
            string recordDifference = string.Join(",", searchExpectedRecords.Where(pair =>
                    !searchActualRecords.TryGetValue(pair.Key, out byte[]? raw) || !raw.AsSpan().SequenceEqual(pair.Value))
                .Take(8).Select(pair => pair.Key.ToString("x4")));
            throw new InvalidDataException($"C2 generated level-four post-route Search differs from native: moved={searchResult.Moved}/{search.GetProperty("nativeReturn").GetInt32()}, message='{searchResult.Message}', data={searchDataMatches}@{dataDifference:x4}, records={searchRecordsMatch}({searchActualRecords.Count}/{searchExpectedRecords.Count};{recordDifference}), allocator={searchAllocatorMatches}({session.GeneratedFloorNextHandle:x4}/{searchOutput.GetProperty("nextHandle").GetUInt16():x4}), trace={searchTraceMatches}, clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}/{ItemStore.Read32(searchExpectedData, 0x3d0a)}.");
        }

        JsonElement followup = root.GetProperty("postSearchMovement"), followupOutput = followup.GetProperty("output");
        EpisodeTwoMoveResult followupResult = session.Move(followup.GetProperty("action").GetUInt16());
        byte[] followupExpectedData = Convert.FromHexString(followupOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> followupExpectedRecords = ReadAllocations(followupOutput.GetProperty("allocations"));
        Dictionary<ushort, byte[]> followupActualRecords = SessionRecords(session);
        string followupMessage = string.Join("\n", followup.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!));
        bool followupMatches = followupResult.Moved == (followup.GetProperty("nativeReturn").GetInt32() != 0) &&
            followupResult.Message == (followupMessage.Length == 0 ? null : followupMessage) &&
            followup.GetProperty("position")[0].GetInt32() == 10 && followup.GetProperty("position")[1].GetInt32() == 24 &&
            LevelFourRouteDataMatches(session.World.Player.Data, followupExpectedData,
                followupOutput.GetProperty("nextPointer").GetUInt16()) &&
            session.GeneratedFloorNextHandle == followupOutput.GetProperty("nextHandle").GetUInt16() &&
            followupActualRecords.Count == followupExpectedRecords.Count && followupExpectedRecords.All(pair =>
                followupActualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
            followup.GetProperty("handlerCalls").GetArrayLength() == 0 && followup.GetProperty("branchCalls").GetArrayLength() == 0 &&
            followup.GetProperty("randomCalls").GetArrayLength() == 0;
        if (!followupMatches)
            throw new InvalidDataException($"C2 level-four post-Search south movement differs from native at ({session.World.Player.Data[0x4e23]},{session.World.Player.Data[0x4e22]}); expected (10,24), data={LevelFourRouteDataMatches(session.World.Player.Data, followupExpectedData, followupOutput.GetProperty("nextPointer").GetUInt16())}, actors={followup.GetProperty("handlerCalls").GetArrayLength()}, rng={followup.GetProperty("randomCalls").GetArrayLength()}.");

        foreach (JsonElement step in root.GetProperty("postSearchContinuation").EnumerateArray())
        {
            JsonElement output = step.GetProperty("output");
            EpisodeTwoMoveResult movement = session.Move(step.GetProperty("action").GetUInt16());
            byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(output.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session);
            string expectedMessage = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            bool matches = movement.Moved == (step.GetProperty("nativeReturn").GetInt32() != 0) &&
                movement.Message == (expectedMessage.Length == 0 ? null : expectedMessage) &&
                session.World.Player.Data[0x4e23] == step.GetProperty("position")[0].GetByte() &&
                session.World.Player.Data[0x4e22] == step.GetProperty("position")[1].GetByte() &&
                LevelFourRouteDataMatches(session.World.Player.Data, expectedData, output.GetProperty("nextPointer").GetUInt16()) &&
                session.GeneratedFloorNextHandle == output.GetProperty("nextHandle").GetUInt16() &&
                actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                    actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                step.GetProperty("handlerCalls").GetArrayLength() == 0 && step.GetProperty("branchCalls").GetArrayLength() == 0 &&
                step.GetProperty("randomCalls").GetArrayLength() == 0;
            if (!matches)
                throw new InvalidDataException($"C2 level-four tile18 follow-up action{step.GetProperty("action").GetUInt16()} differs from native at ({session.World.Player.Data[0x4e23]},{session.World.Player.Data[0x4e22]}), expected ({step.GetProperty("position")[0].GetByte()},{step.GetProperty("position")[1].GetByte()}).");
        }
        if (ItemStore.Read32(session.World.Player.Data, 0x3d0a) != 6450)
            throw new InvalidDataException("C2 level-four tile18 south/east continuation no longer ends at native world clock6450.");
        Console.WriteLine("PASS C2 generated level-four tile18 route, Search and three-step continuation: native route plus three actions match gameplay data, messages, allocator and complete heap.");
    }


    static void RunLevelFourDownStair(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-four-down-stair-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == LevelFourDownStairFixtureHash,
            "C2 native level-four down-stair fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("parentFixtureSha256").GetString() == Tile18RouteFixtureHash &&
                root.GetProperty("parentResultSha256").GetString() == Tile18RouteResultHash &&
                root.GetProperty("resultSha256").GetString() == LevelFourDownStairResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(
                    new ushort[] { 3, 4, 4, 5, 5, 5, 5, 5, 5, 5, 5, 5, 4, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 3, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4, 5, 5 }),
            "C2 native level-four down-stair route source or action sequence changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] segment = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 level-four down-stair {property.Name} bytes changed.");
        }

        JsonElement nativeReturn = root.GetProperty("transition").GetProperty("constructorEvents")
            .EnumerateArray().Single(value => value.GetProperty("instruction").GetString() == "1038:0c6c return");
        JsonElement nativeActor = nativeReturn.GetProperty("allocations").EnumerateArray()
            .Single(value => value.GetProperty("handle").GetUInt16() == 0x6234);
        byte[] nativeActorRecord = Convert.FromHexString(nativeActor.GetProperty("hex").GetString()!);
        JsonElement creatureCalls = root.GetProperty("transition").GetProperty("creatureCalls");
        JsonElement caveBearCreation = creatureCalls[6];
        JsonElement[] caveBearClockWrites = root.GetProperty("transition").GetProperty("caveBearClockWrites")
            .EnumerateArray().ToArray();
        Require(nativeReturn.GetProperty("allocations").GetArrayLength() == 286 &&
                nativeReturn.GetProperty("nextHandle").GetUInt16() == 0x6262 &&
                nativeReturn.GetProperty("nextPointer").GetUInt16() == 0xa940 &&
                nativeActorRecord[1] == 23 && nativeActorRecord[22] == 8 && nativeActorRecord[23] == 48 &&
                root.GetProperty("transition").GetProperty("stoppedAt").GetProperty("ip").GetUInt16() == 0x2f00 &&
                creatureCalls.GetArrayLength() == 11 && caveBearCreation.GetProperty("result").GetUInt16() == 0x6234 &&
                caveBearCreation.GetProperty("mode").GetUInt16() == 0 &&
                caveBearCreation.GetProperty("species").GetUInt16() == ushort.MaxValue &&
                caveBearCreation.GetProperty("group").GetUInt16() == ushort.MaxValue &&
                caveBearCreation.GetProperty("x").GetUInt16() == 48 && caveBearCreation.GetProperty("y").GetUInt16() == 8 &&
                caveBearCreation.GetProperty("randomBefore").GetUInt32() == 0x6d1e0800 &&
                caveBearCreation.GetProperty("randomAfter").GetUInt32() == 0x3431fa9f &&
                caveBearClockWrites.Length == 2 && caveBearClockWrites[0].GetProperty("segmentIndex").GetInt32() == 15 &&
                caveBearClockWrites[0].GetProperty("offset").GetInt32() == 0x136b &&
                caveBearClockWrites[0].GetProperty("recordOffset").GetInt32() == 14 &&
                caveBearClockWrites[0].GetProperty("old").GetString() == "af1b" &&
                caveBearClockWrites[0].GetProperty("value").GetString() == "9d1b" &&
                caveBearClockWrites[1].GetProperty("offset").GetInt32() == 0x136e &&
                caveBearClockWrites[1].GetProperty("recordOffset").GetInt32() == 16 &&
                caveBearClockWrites[1].GetProperty("old").GetString() == "0000" &&
                caveBearClockWrites[1].GetProperty("value").GetString() == "0000",
            "C2 native level-five constructor-return snapshot changed.");

        JsonElement constructorEntry = root.GetProperty("transition").GetProperty("constructorEvents")[0];
        byte[] constructorData = Convert.FromHexString(constructorEntry.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> constructorRecords = ReadAllocations(constructorEntry.GetProperty("allocations"));
        var constructorObjects = new Dictionary<byte, byte[]>();
        var constructorHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(constructorData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            constructorObjects.Add((byte)index, constructorRecords[handle]);
            constructorHandles.Add((byte)index, handle);
        }
        var constructorWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(constructorData, ItemStore.Word(constructorData, 0x4ef0), constructorRecords),
            (short)ItemStore.Word(constructorData, 0x0388), (short)ItemStore.Word(constructorData, 0x038a),
            new(constructorData[0x4e23], constructorData[0x4e22]), constructorObjects, constructorHandles);
        var constructorItems = new ItemStore(constructorWorld, image);
        constructorItems.RestoreNextHandle(constructorEntry.GetProperty("nextHandle").GetUInt16());
        uint constructorSeed = StartupClockRules.Sample(() => new DateTime(2026, 10, 25, 10, 41, 3, 400),
            StartupClockRules.CompiledDefault);
        _ = EpisodeTwoGeneratedLevelBuilder.Create(image, constructorWorld, constructorItems, constructorSeed);
        Dictionary<ushort, byte[]> expectedConstructorRecords = ReadAllocations(nativeReturn.GetProperty("allocations"));
        byte[] expectedConstructorData = Convert.FromHexString(nativeReturn.GetProperty("dataSegment").GetString()!);
        Require(constructorData.AsSpan(0, 0x6000).SequenceEqual(expectedConstructorData.AsSpan(0, 0x6000)) &&
                constructorItems.NextHandle == nativeReturn.GetProperty("nextHandle").GetUInt16() &&
                constructorItems.Records.Count == expectedConstructorRecords.Count &&
                expectedConstructorRecords.All(pair => constructorItems.Records.TryGetValue(pair.Key, out byte[]? actual) &&
                    actual.AsSpan().SequenceEqual(pair.Value)),
            "C2 managed level-five constructor differs from the native level-four stair fixture.");

        JsonElement source = root.GetProperty("stairSource");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(source.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 25, 10, 41, 3, 400),
            generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        JsonElement transition = root.GetProperty("transition");
        EpisodeTwoMoveResult moved = session.Move(transition.GetProperty("action").GetUInt16());
        byte[] expectedTransitionData = Convert.FromHexString(transition.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedTransitionRecords = ReadAllocations(transition.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualTransitionRecords = SessionRecords(session);
        string[] expectedMessages = transition.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        bool transitionDataMatches = session.World.Player.Data.AsSpan(0, 0x6000)
            .SequenceEqual(expectedTransitionData.AsSpan(0, 0x6000));
        string transitionDataDiff = string.Join(',', session.World.Player.Data.AsSpan(0, 0x6000).ToArray()
            .Select((value, offset) => (value, offset))
            .Where(pair => pair.value != expectedTransitionData[pair.offset]).Take(5)
            .Select(pair => $"{pair.offset:x4}:{pair.value:x2}/{expectedTransitionData[pair.offset]:x2}"));
        string transitionHeapDiff = string.Join(',', expectedTransitionRecords.Where(pair =>
                !actualTransitionRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
            .Take(5).Select(pair => $"{pair.Key:x4}"));
        bool transitionHeapMatches = actualTransitionRecords.Count == expectedTransitionRecords.Count &&
            transitionHeapDiff.Length == 0;
        bool transitionAllocatorMatches = session.GeneratedFloorNextHandle == transition.GetProperty("nextHandle").GetUInt16();
        string nativeMessage = string.Join("\n", expectedMessages);
        bool transitionMessagesMatch = moved.Message == nativeMessage;
        Require(moved.Moved && moved.State.Level == 5 && transitionDataMatches && transitionAllocatorMatches &&
                transitionHeapMatches && transitionMessagesMatch,
            $"C2 managed level-four-to-five stair differs: data[{transitionDataDiff}], heap[{transitionHeapDiff}] {actualTransitionRecords.Count}/{expectedTransitionRecords.Count}, allocator {session.GeneratedFloorNextHandle:x4}/{transition.GetProperty("nextHandle").GetUInt16():x4}, message[{moved.Message}] / [{nativeMessage}].");

        JsonElement followup = root.GetProperty("followup");
        EpisodeTwoMoveResult followupMove = session.Move(followup.GetProperty("action").GetUInt16());
        byte[] expectedFollowupData = Convert.FromHexString(followup.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedFollowupRecords = ReadAllocations(followup.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualFollowupRecords = SessionRecords(session);
        Require(followupMove.Moved && session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedFollowupData.AsSpan(0, 0x6000)) &&
                session.GeneratedFloorNextHandle == followup.GetProperty("nextHandle").GetUInt16() &&
                actualFollowupRecords.Count == expectedFollowupRecords.Count && expectedFollowupRecords.All(pair =>
                    actualFollowupRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                followupMove.Message == string.Join("\n", followup.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)),
            "C2 captured level-five first movement differs from the native post-arrival turn, gameplay data, message, allocator or complete heap.");

        JsonElement secondFollowup = root.GetProperty("secondFollowup");
        EpisodeTwoMoveResult secondMove = session.Move(secondFollowup.GetProperty("action").GetUInt16());
        byte[] expectedSecondData = Convert.FromHexString(secondFollowup.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedSecondRecords = ReadAllocations(secondFollowup.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualSecondRecords = SessionRecords(session);
        Require(secondMove.Moved && session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedSecondData.AsSpan(0, 0x6000)) &&
                session.GeneratedFloorNextHandle == secondFollowup.GetProperty("nextHandle").GetUInt16() &&
                actualSecondRecords.Count == expectedSecondRecords.Count && expectedSecondRecords.All(pair =>
                    actualSecondRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                secondMove.Message is null,
            "C2 captured level-five second movement differs from native gameplay data, allocator or complete heap.");

        JsonElement thirdFollowup = root.GetProperty("thirdFollowup");
        EpisodeTwoMoveResult thirdMove = session.Move(thirdFollowup.GetProperty("action").GetUInt16());
        byte[] expectedThirdData = Convert.FromHexString(thirdFollowup.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedThirdRecords = ReadAllocations(thirdFollowup.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualThirdRecords = SessionRecords(session);
        Require(thirdMove.Moved && session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedThirdData.AsSpan(0, 0x6000)) &&
                session.GeneratedFloorNextHandle == thirdFollowup.GetProperty("nextHandle").GetUInt16() &&
                actualThirdRecords.Count == expectedThirdRecords.Count && expectedThirdRecords.All(pair =>
                    actualThirdRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                thirdMove.Message == string.Join("\n", thirdFollowup.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)),
            "C2 captured level-five third movement differs from native scheduler, gameplay data, message or complete heap.");
        JsonElement fourthFollowup = root.GetProperty("fourthFollowup");
        EpisodeTwoMoveResult fourthMove = session.Move(fourthFollowup.GetProperty("action").GetUInt16());
        byte[] expectedFourthData = Convert.FromHexString(fourthFollowup.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedFourthRecords = ReadAllocations(fourthFollowup.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualFourthRecords = SessionRecords(session);
        Require(fourthMove.Moved && session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedFourthData.AsSpan(0, 0x6000)) &&
                session.GeneratedFloorNextHandle == fourthFollowup.GetProperty("nextHandle").GetUInt16() &&
                actualFourthRecords.Count == expectedFourthRecords.Count && expectedFourthRecords.All(pair =>
                    actualFourthRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                fourthMove.Message is null,
            "C2 captured level-five fourth movement differs from native gameplay data, allocator or complete heap.");
        JsonElement fifthFollowup = root.GetProperty("fifthFollowup");
        EpisodeTwoMoveResult fifthMove = session.Move(fifthFollowup.GetProperty("action").GetUInt16());
        byte[] expectedFifthData = Convert.FromHexString(fifthFollowup.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedFifthRecords = ReadAllocations(fifthFollowup.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualFifthRecords = SessionRecords(session);
        Require(fifthMove.Moved && session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedFifthData.AsSpan(0, 0x6000)) &&
                session.GeneratedFloorNextHandle == fifthFollowup.GetProperty("nextHandle").GetUInt16() &&
                actualFifthRecords.Count == expectedFifthRecords.Count && expectedFifthRecords.All(pair =>
                    actualFifthRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                fifthMove.Message == string.Join("\n", fifthFollowup.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)),
            "C2 captured level-five fifth movement differs from native gameplay data, Rat turn, message or complete heap.");
        JsonElement[] fifthFrontier = root.GetProperty("fifthFrontier").EnumerateArray().ToArray();
        Require(fifthFrontier.Length == 8 && fifthFrontier.Select(value => value.GetProperty("action").GetUInt16())
                    .SequenceEqual(Enumerable.Range(1, 8).Select(value => (ushort)value)) &&
                fifthFrontier.All(frontier => frontier.GetProperty("handlerCalls").GetArrayLength() == 0 &&
                    frontier.GetProperty("position")[0].GetByte() is >= 31 and <= 33 &&
                    frontier.GetProperty("position")[1].GetByte() is >= 6 and <= 7),
            "C2 native level-five frontier probe must cover all eight directions and remain within the captured tile neighborhood.");
        byte[] frontierData = session.World.Player.Data.ToArray();
        Dictionary<ushort, byte[]> frontierRecords = SessionRecords(session).ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        foreach (JsonElement frontier in fifthFrontier)
        {
            byte[] branchData = frontierData.ToArray();
            Dictionary<ushort, byte[]> branchRecords = frontierRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var branchObjects = new Dictionary<byte, byte[]>();
            var branchHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(branchData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                branchObjects.Add((byte)index, branchRecords[handle]);
                branchHandles.Add((byte)index, handle);
            }
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                generatedFloorNextHandle: session.GeneratedFloorNextHandle);
            EpisodeTwoMoveResult branchMove = branchSession.Move(frontier.GetProperty("action").GetUInt16());
            byte[] expectedData = Convert.FromHexString(frontier.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(frontier.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
            byte[] actualData = branchSession.World.Player.Data;
            string expectedMessage = string.Join("\n", frontier.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            int dataDifference = Enumerable.Range(0, 0x6000)
                .FirstOrDefault(index => actualData[index] != expectedData[index], -1);
            string heapDifference = string.Join(',', expectedRecords.Where(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                .Take(4).Select(pair => $"{pair.Key:x4}"));
            Require(actualData[0x4e23] == frontier.GetProperty("position")[0].GetByte() &&
                    actualData[0x4e22] == frontier.GetProperty("position")[1].GetByte() &&
                    actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) &&
                    branchSession.GeneratedFloorNextHandle == frontier.GetProperty("nextHandle").GetUInt16() &&
                    actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                        actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                    branchMove.Message == (expectedMessage.Length == 0 ? null : expectedMessage),
                $"C2 level-five arrival frontier action {frontier.GetProperty("action").GetUInt16()} differs: data 0x{dataDifference:x4}, heap [{heapDifference}] {actualRecords.Count}/{expectedRecords.Count}, message [{branchMove.Message}] / [{expectedMessage}], allocator {branchSession.GeneratedFloorNextHandle:x4}/{frontier.GetProperty("nextHandle").GetUInt16():x4}.");
        }
        JsonElement arrowMiss = root.GetProperty("arrowMiss");
        byte[] arrowMissData = session.World.Player.Data.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(arrowMissData.AsSpan(0x4fca), arrowMiss.GetProperty("seed").GetUInt32());
        Dictionary<ushort, byte[]> arrowMissRecords = SessionRecords(session).ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var arrowMissObjects = new Dictionary<byte, byte[]>();
        var arrowMissHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(arrowMissData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            arrowMissObjects.Add((byte)index, arrowMissRecords[handle]);
            arrowMissHandles.Add((byte)index, handle);
        }
        var arrowMissWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(arrowMissData, ItemStore.Word(arrowMissData, 0x4ef0), arrowMissRecords),
            (short)ItemStore.Word(arrowMissData, 0x0388), (short)ItemStore.Word(arrowMissData, 0x038a),
            new(arrowMissData[0x4e23], arrowMissData[0x4e22]), arrowMissObjects, arrowMissHandles);
        var arrowMissSession = new EpisodeTwoStartSession(image, arrowMissWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            generatedFloorNextHandle: session.GeneratedFloorNextHandle);
        EpisodeTwoMoveResult arrowMissMove = arrowMissSession.Move(2);
        byte[] expectedArrowMissData = Convert.FromHexString(arrowMiss.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedArrowMissRecords = ReadAllocations(arrowMiss.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualArrowMissRecords = SessionRecords(arrowMissSession);
        string expectedArrowMissMessage = string.Join("\n", arrowMiss.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!));
        Require(BinaryPrimitives.ReadUInt32LittleEndian(arrowMissData.AsSpan(0x4fca)) == arrowMiss.GetProperty("seed").GetUInt32() &&
                arrowMissMove.Moved && arrowMissSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedArrowMissData.AsSpan(0, 0x6000)) &&
                arrowMissSession.GeneratedFloorNextHandle == arrowMiss.GetProperty("nextHandle").GetUInt16() &&
                actualArrowMissRecords.Count == expectedArrowMissRecords.Count && expectedArrowMissRecords.All(pair =>
                    actualArrowMissRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                arrowMissMove.Message == expectedArrowMissMessage,
            $"C2 level-five Bandit arrow miss differs: message [{arrowMissMove.Message}] / [{expectedArrowMissMessage}], records {actualArrowMissRecords.Count}/{expectedArrowMissRecords.Count}.");
        JsonElement[] arrowMissFrontier = root.GetProperty("arrowMissFrontier").EnumerateArray().ToArray();
        Require(arrowMissFrontier.Length == 8 && arrowMissFrontier.Select(value => value.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(value => (ushort)value)),
            "C2 native level-five arrow-miss frontier must cover every direction.");
        foreach (JsonElement frontier in arrowMissFrontier)
        {
            byte[] branchData = expectedArrowMissData.ToArray();
            Dictionary<ushort, byte[]> branchRecords = expectedArrowMissRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var branchObjects = new Dictionary<byte, byte[]>();
            var branchHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(branchData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                branchObjects.Add((byte)index, branchRecords[handle]);
                branchHandles.Add((byte)index, handle);
            }
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                generatedFloorNextHandle: arrowMiss.GetProperty("nextHandle").GetUInt16());
            EpisodeTwoMoveResult branchMove = branchSession.Move(frontier.GetProperty("action").GetUInt16());
            byte[] expectedData = Convert.FromHexString(frontier.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(frontier.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
            string expectedMessage = string.Join("\n", frontier.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            int dataDifference = Enumerable.Range(0, 0x6000)
                .FirstOrDefault(index => branchSession.World.Player.Data[index] != expectedData[index], -1);
            string recordDifference = string.Join(',', expectedRecords.Where(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                .Take(4).Select(pair => $"{pair.Key:x4}"));
            Require(branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) &&
                    branchSession.GeneratedFloorNextHandle == frontier.GetProperty("nextHandle").GetUInt16() &&
                    actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                        actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                    branchMove.Message == (expectedMessage.Length == 0 ? null : expectedMessage),
                $"C2 level-five arrow-miss frontier action {frontier.GetProperty("action").GetUInt16()} differs from native: data 0x{dataDifference:x4}, records [{recordDifference}] {actualRecords.Count}/{expectedRecords.Count}, allocator {branchSession.GeneratedFloorNextHandle:x4}/{frontier.GetProperty("nextHandle").GetUInt16():x4}, message [{branchMove.Message}] / [{expectedMessage}].");
        }
        JsonElement[] seventhFrontier = root.GetProperty("seventhFrontier").EnumerateArray().ToArray();
        Require(seventhFrontier.Length == 8 && seventhFrontier.Select(value => value.GetProperty("action").GetUInt16())
                    .SequenceEqual(Enumerable.Range(1, 8).Select(value => (ushort)value)),
            "C2 native level-five second frontier must cover all eight directions from the moved action-seven branch.");
        JsonElement seventhSource = fifthFrontier.Single(value => value.GetProperty("action").GetUInt16() == 7);
        byte[] seventhData = Convert.FromHexString(seventhSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> seventhRecords = ReadAllocations(seventhSource.GetProperty("allocations"));
        var seventhObjects = new Dictionary<byte, byte[]>();
        var seventhHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(seventhData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            seventhObjects.Add((byte)index, seventhRecords[handle]);
            seventhHandles.Add((byte)index, handle);
        }
        foreach (JsonElement frontier in seventhFrontier)
        {
            byte[] branchData = seventhData.ToArray();
            var branchRecords = seventhRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var branchObjects = seventhObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var branchHandles = seventhHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                generatedFloorNextHandle: seventhSource.GetProperty("nextHandle").GetUInt16());
            EpisodeTwoMoveResult branchMove = branchSession.Move(frontier.GetProperty("action").GetUInt16());
            byte[] expectedData = Convert.FromHexString(frontier.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(frontier.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
            byte[] actualData = branchSession.World.Player.Data;
            string expectedMessage = string.Join("\n", frontier.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!));
            Require(actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) &&
                    branchSession.GeneratedFloorNextHandle == frontier.GetProperty("nextHandle").GetUInt16() &&
                    actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                        actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                    branchMove.Message == (expectedMessage.Length == 0 ? null : expectedMessage),
                $"C2 level-five second frontier action {frontier.GetProperty("action").GetUInt16()} differs from native; allocator {branchSession.GeneratedFloorNextHandle:x4}/{frontier.GetProperty("nextHandle").GetUInt16():x4}, records {actualRecords.Count}/{expectedRecords.Count}, message [{branchMove.Message}] / [{expectedMessage}].");
        }
        JsonElement[] fifthActionThreeFrontier = root.GetProperty("fifthActionThreeFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionThreeSource = fifthFrontier.Single(value => value.GetProperty("action").GetUInt16() == 3);
        ReplayLevelFiveFrontier(fifthActionThreeSource, fifthActionThreeFrontier, "action-three");
        JsonElement[] fifthActionOneFrontier = root.GetProperty("fifthActionOneFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneSource = fifthFrontier.Single(value => value.GetProperty("action").GetUInt16() == 1);
        byte[] actionOneData = Convert.FromHexString(fifthActionOneSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> actionOneRecords = ReadAllocations(fifthActionOneSource.GetProperty("allocations"));
        byte[] actionOneRat = actionOneRecords.Values.Single(record => record.Length == 38 && record[1] == 93);
        Require(actionOneRat[10] == 0x87 &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(5, actionOneRat) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(4, actionOneRat),
            "C2 native level-five action-one Rat record no longer matches the captured descriptor and flags.");
        ReplayLevelFiveFrontier(fifthActionOneSource, fifthActionOneFrontier, "action-one");
        JsonElement[] fifthActionOneThreeFrontier = root.GetProperty("fifthActionOneThreeFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneThreeSource = fifthActionOneFrontier.Single(value => value.GetProperty("action").GetUInt16() == 3);
        ReplayLevelFiveFrontier(fifthActionOneThreeSource, fifthActionOneThreeFrontier, "action-one/action-three");
        JsonElement[] fifthActionOneFourFrontier = root.GetProperty("fifthActionOneFourFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourSource = fifthActionOneFrontier.Single(value => value.GetProperty("action").GetUInt16() == 4);
        ReplayLevelFiveFrontier(fifthActionOneFourSource, fifthActionOneFourFrontier, "action-one/action-four");
        JsonElement[] fifthActionOneFourThreeFrontier = root.GetProperty("fifthActionOneFourThreeFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourThreeSource = fifthActionOneFourFrontier.Single(value => value.GetProperty("action").GetUInt16() == 3);
        ReplayLevelFiveFrontier(fifthActionOneFourThreeSource, fifthActionOneFourThreeFrontier, "action-one/action-four/action-three");
        JsonElement[] fifthActionOneFourSevenFrontier = root.GetProperty("fifthActionOneFourSevenFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourSevenSource = fifthActionOneFourFrontier.Single(value => value.GetProperty("action").GetUInt16() == 7);
        ReplayLevelFiveFrontier(fifthActionOneFourSevenSource, fifthActionOneFourSevenFrontier, "action-one/action-four/action-seven");
        JsonElement[] fifthActionOneFourEightFrontier = root.GetProperty("fifthActionOneFourEightFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourEightSource = fifthActionOneFourFrontier.Single(value => value.GetProperty("action").GetUInt16() == 8);
        ReplayLevelFiveFrontier(fifthActionOneFourEightSource, fifthActionOneFourEightFrontier, "action-one/action-four/action-eight");
        JsonElement[] fifthActionOneFourEightEightFrontier = root.GetProperty("fifthActionOneFourEightEightFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourEightEightSource = fifthActionOneFourEightFrontier.Single(value => value.GetProperty("action").GetUInt16() == 8);
        ReplayLevelFiveFrontier(fifthActionOneFourEightEightSource, fifthActionOneFourEightEightFrontier, "action-one/action-four/action-eight/action-eight");
        JsonElement[] fifthActionOneFourEightOneFrontier = root.GetProperty("fifthActionOneFourEightOneFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourEightOneSource = fifthActionOneFourEightEightFrontier.Single(value => value.GetProperty("action").GetUInt16() == 1);
        ReplayLevelFiveFrontier(fifthActionOneFourEightOneSource, fifthActionOneFourEightOneFrontier, "action-one/action-four/action-eight/action-eight/action-one");
        JsonElement[] fifthActionOneFourEightEightSevenFrontier = root.GetProperty("fifthActionOneFourEightEightSevenFrontier").EnumerateArray().ToArray();
        JsonElement fifthActionOneFourEightEightSevenSource = fifthActionOneFourEightEightFrontier.Single(value => value.GetProperty("action").GetUInt16() == 7);
        ReplayLevelFiveFrontier(fifthActionOneFourEightEightSevenSource, fifthActionOneFourEightEightSevenFrontier, "action-one/action-four/action-eight/action-eight/action-seven");
        Console.WriteLine("PASS C2 generated level-four down stair matches native level-five construction, arrival turn, twelve movement frontiers, lethal branches and the Bandit arrow miss.");

        void ReplayLevelFiveFrontier(JsonElement source, JsonElement[] branches, string label)
        {
            Require(branches.Length == 8 && branches.Select(value => value.GetProperty("action").GetUInt16())
                    .SequenceEqual(Enumerable.Range(1, 8).Select(value => (ushort)value)),
                $"C2 native live level-five {label} continuation must cover every direction.");
            byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Require(sourceData[0x4fce] != 4, $"C2 level-five {label} continuation must start before player death.");
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
            foreach (JsonElement frontier in branches)
            {
                byte[] branchData = sourceData.ToArray();
                Dictionary<ushort, byte[]> branchRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                var branchObjects = new Dictionary<byte, byte[]>();
                var branchHandles = new Dictionary<byte, ushort>();
                for (int index = 1; index <= byte.MaxValue; index++)
                {
                    ushort handle = ItemStore.Word(branchData, 0x4a66 + index * 2);
                    if (handle == 0) continue;
                    branchObjects.Add((byte)index, branchRecords[handle]);
                    branchHandles.Add((byte)index, handle);
                }
                var branchWorld = new RecoveredEpisodeTwoStartWorld(
                    new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                    (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                    new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
                var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                    showPartOneStory: false, movementAllowed: true,
                    generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
                EpisodeTwoMoveResult branchMove = branchSession.Move(frontier.GetProperty("action").GetUInt16());
                byte[] expectedData = Convert.FromHexString(frontier.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(frontier.GetProperty("allocations"));
                Dictionary<ushort, byte[]> actualRecords = SessionRecords(branchSession);
                string expectedMessage = string.Join("\n", frontier.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!));
                Require(branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) &&
                        branchSession.GeneratedFloorNextHandle == frontier.GetProperty("nextHandle").GetUInt16() &&
                        actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                            actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                        branchMove.Message == (expectedMessage.Length == 0 ? null : expectedMessage),
                    $"C2 live level-five {label} continuation action {frontier.GetProperty("action").GetUInt16()} differs from native; allocator {branchSession.GeneratedFloorNextHandle:x4}/{frontier.GetProperty("nextHandle").GetUInt16():x4}, records {actualRecords.Count}/{expectedRecords.Count}, message [{branchMove.Message}] / [{expectedMessage}].");
            }
        }
    }

    static bool LevelFourRouteDataMatches(byte[] managed, byte[] native, ushort heapEnd) =>
        managed.AsSpan(0, 0x6000).SequenceEqual(native.AsSpan(0, 0x6000)) &&
        managed.AsSpan(0x7000, 0x1000).SequenceEqual(native.AsSpan(0x7000, 0x1000)) &&
        managed.AsSpan(heapEnd, Math.Max(0, 0xabae - heapEnd)).SequenceEqual(native.AsSpan(heapEnd, Math.Max(0, 0xabae - heapEnd))) &&
        managed.AsSpan(0xb006, 0xd000 - 0xb006).SequenceEqual(native.AsSpan(0xb006, 0xd000 - 0xb006));

    static int FirstLevelFourRouteDataDifference(byte[] managed, byte[] native)
    {
        foreach ((int start, int end) in new[] { (0, 0x6000), (0x7000, 0x8000), (0x8000, 0xabae), (0xb006, 0xd000) })
            for (int index = start; index < end; index++)
                if (managed[index] != native[index]) return index;
        return -1;
    }

    static Dictionary<ushort, byte[]> SessionRecords(EpisodeTwoStartSession session)
    {
        var records = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!records.TryAdd(pair.Value, session.World.MapObjects[pair.Key]) &&
                !records[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 Spider-turn map-object record conflicts with its item heap record.");
        return records;
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
