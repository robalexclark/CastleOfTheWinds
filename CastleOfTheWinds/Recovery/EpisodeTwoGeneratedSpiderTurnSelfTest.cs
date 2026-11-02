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
    const string RouteFixtureHash = "0398617913d42caa2cdcd53c25a45ba9031f41ff729ef59675dd3f3f261cccee";
    const string RouteResultHash = "99266aa5a5b9d5b4dc2ca8eb81f25b2b8637f7f61bc8e3f69f2eecc3ee72cdea";
    const string Tile18RouteFixtureHash = "66e098b3657cebeef2258d931202fc50c022022d0918c890a61863f45bdd8bfd";
    const string Tile18RouteResultHash = "5a749e44f7ab8458dfaa4cba8d8815825880140e83f7826ae6ab98bfe27e097e";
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
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault,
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
        Console.WriteLine("PASS C2 generated level-four tile18 route: 45 native moves reach (10,23), including hidden-glyph slow effect, with gameplay data, messages, allocator and complete heap matching.");
    }

    static bool LevelFourRouteDataMatches(byte[] managed, byte[] native, ushort heapEnd) =>
        managed.AsSpan(0, 0x6000).SequenceEqual(native.AsSpan(0, 0x6000)) &&
        managed.AsSpan(0x7000, 0x1000).SequenceEqual(native.AsSpan(0x7000, 0x1000)) &&
        managed.AsSpan(heapEnd, 0xabae - heapEnd).SequenceEqual(native.AsSpan(heapEnd, 0xabae - heapEnd)) &&
        managed.AsSpan(0xb006, 0xd000 - 0xb006).SequenceEqual(native.AsSpan(0xb006, 0xd000 - 0xb006));

    static int FirstLevelFourRouteDataDifference(byte[] managed, byte[] native)
    {
        foreach ((int start, int end) in new[] { (0, 0x6000), (0x7000, 0xabae), (0xb006, 0xd000) })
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
