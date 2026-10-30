using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelNineteenFirstMovementSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-first-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "4658c5cda55c198f68bc6dacdd337a736a5e12d050147eecb8563e645066181e")
            throw new InvalidDataException("C2 level-nineteen first-movement fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != games[1].Sha256 ||
            root.GetProperty("actions").GetArrayLength() != 8 ||
            root.GetProperty("fifthMoves").GetArrayLength() != 688)
            throw new InvalidDataException("C2 level-nineteen first-movement fixture targets another executable or is incomplete.");
        JsonElement source = root.GetProperty("source");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadRecords(source.GetProperty("allocations"));
        if (ItemStore.Word(sourceData, 0x0096) != 19 || sourceData[0x4e23] != 23 || sourceData[0x4e22] != 54)
            throw new InvalidDataException("C2 level-nineteen movement source differs from the native constructor output.");

        foreach (JsonElement action in root.GetProperty("actions").EnumerateArray())
        {
            VerifyMove(games[1], source, action);
        }
        JsonElement[] firstActions = root.GetProperty("actions").EnumerateArray().ToArray();
        foreach (JsonElement continuation in root.GetProperty("continuations").EnumerateArray())
        {
            JsonElement first = firstActions.Single(action =>
                action.GetProperty("action").GetInt32() == continuation.GetProperty("firstAction").GetInt32());
            VerifyMove(games[1], first.GetProperty("state"), continuation);
        }
        JsonElement[] continuations = root.GetProperty("continuations").EnumerateArray().ToArray();
        foreach (JsonElement third in root.GetProperty("thirdMoves").EnumerateArray())
        {
            JsonElement second = continuations.Single(action =>
                action.GetProperty("firstAction").GetInt32() == third.GetProperty("firstAction").GetInt32() &&
                action.GetProperty("action").GetInt32() == third.GetProperty("secondAction").GetInt32());
            VerifyMove(games[1], second.GetProperty("state"), third);
        }
        JsonElement[] thirdMoves = root.GetProperty("thirdMoves").EnumerateArray().ToArray();
        foreach (JsonElement fourth in root.GetProperty("fourthMoves").EnumerateArray())
        {
            JsonElement third = thirdMoves.Single(action =>
                action.GetProperty("firstAction").GetInt32() == fourth.GetProperty("firstAction").GetInt32() &&
                action.GetProperty("secondAction").GetInt32() == fourth.GetProperty("secondAction").GetInt32() &&
                action.GetProperty("action").GetInt32() == fourth.GetProperty("thirdAction").GetInt32());
            VerifyMove(games[1], third.GetProperty("state"), fourth);
        }
        JsonElement[] fourthMoves = root.GetProperty("fourthMoves").EnumerateArray().ToArray();
        foreach (JsonElement fifth in root.GetProperty("fifthMoves").EnumerateArray())
        {
            JsonElement fourth = fourthMoves.Single(action =>
                action.GetProperty("firstAction").GetInt32() == fifth.GetProperty("firstAction").GetInt32() &&
                action.GetProperty("secondAction").GetInt32() == fifth.GetProperty("secondAction").GetInt32() &&
                action.GetProperty("thirdAction").GetInt32() == fifth.GetProperty("thirdAction").GetInt32() &&
                action.GetProperty("action").GetInt32() == fifth.GetProperty("fourthAction").GetInt32());
            VerifyMove(games[1], fourth.GetProperty("state"), fifth);
        }
        VerifySixthMoves(games[1]);
        VerifySeventhMoves(games[1]);
        VerifyEighthMoves(games[1]);
        VerifyNinthRoute(games[1], source);
        VerifyDownStairRoute(games[1], source);
        VerifyLevelTwentyFirstMoves(games[1]);
        VerifyLevelTwentySecondMove(games[1]);
        VerifyLevelTwentyThirteenthAction(games[1]);
        VerifyLevelTwentyFourteenthAction(games[1]);
        Console.WriteLine("PASS C2 level-nineteen route: movement through the eighth frontier, ninth-action branches, and the captured level-twenty stair transition match native gameplay data, messages, allocator and complete heap.");
    }

    static void VerifySixthMoves(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-sixth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "650c7caa39c59f33f08006734d676ae2a25549838069b1f483f059bf81af4cd8")
            throw new InvalidDataException("C2 level-nineteen sixth-movement fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() !=
                "4658c5cda55c198f68bc6dacdd337a736a5e12d050147eecb8563e645066181e" ||
            root.GetProperty("frontiers").GetArrayLength() != 250)
            throw new InvalidDataException("C2 level-nineteen sixth-movement fixture targets another source or is incomplete.");
        int branches = 0, successful = 0;
        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        {
            JsonElement source = frontier.GetProperty("source");
            JsonElement[] actions = frontier.GetProperty("branches").EnumerateArray().ToArray();
            if (actions.Length != 8) throw new InvalidDataException("Incomplete C2 level-nineteen sixth-action frontier.");
            foreach (JsonElement action in actions)
            {
                VerifyMove(image, source, action);
                branches++;
                successful += action.GetProperty("nativeReturn").GetInt32();
            }
        }
        if (branches != 2000 || successful != 734)
            throw new InvalidDataException($"C2 level-nineteen sixth-movement outcomes changed: {successful}/{branches}.");
    }

    static void VerifySeventhMoves(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-seventh-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "9e419e9eb4257ae8c8145101c594799ba4158fe2c445b735e595ebbd62459357")
            throw new InvalidDataException("C2 level-nineteen seventh-movement fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() !=
                "650c7caa39c59f33f08006734d676ae2a25549838069b1f483f059bf81af4cd8" ||
            root.GetProperty("frontiers").GetArrayLength() != 734)
            throw new InvalidDataException("C2 level-nineteen seventh-movement fixture targets another source or is incomplete.");
        int branches = 0, successful = 0;
        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        {
            JsonElement source = frontier.GetProperty("source");
            JsonElement[] actions = frontier.GetProperty("branches").EnumerateArray().ToArray();
            if (actions.Length != 8) throw new InvalidDataException("Incomplete C2 level-nineteen seventh-action frontier.");
            foreach (JsonElement action in actions)
            {
                VerifyMove(image, source, action);
                branches++;
                successful += action.GetProperty("nativeReturn").GetInt32();
            }
        }
        if (branches != 5872 || successful != 2196)
            throw new InvalidDataException($"C2 level-nineteen seventh-movement outcomes changed: {successful}/{branches}.");
    }

    static void VerifyEighthMoves(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-eighth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != "fa140927c615609f899158083e553c30509f14395465aaa5f617c9c4caa65bf1")
            throw new InvalidDataException("C2 level-nineteen eighth-movement fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() !=
                "9e419e9eb4257ae8c8145101c594799ba4158fe2c445b735e595ebbd62459357" ||
            root.GetProperty("frontiers").GetArrayLength() != 2196)
            throw new InvalidDataException("C2 level-nineteen eighth-movement fixture targets another source or is incomplete.");
        string seventhPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-seventh-moves-oracle.json.gz"));
        using var seventhFile = File.OpenRead(seventhPath);
        using var seventhGzip = new GZipStream(seventhFile, CompressionMode.Decompress);
        using var seventhOracle = JsonDocument.Parse(seventhGzip);
        int branches = 0, successful = 0, frontierIndex = 0;
        foreach (JsonElement frontier in seventhOracle.RootElement.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement seventh in frontier.GetProperty("branches").EnumerateArray())
        {
            if (seventh.GetProperty("nativeReturn").GetInt32() != 1) continue;
            JsonElement eighthFrontier = root.GetProperty("frontiers")[frontierIndex++];
            if (eighthFrontier.GetProperty("seventhAction").GetInt32() != seventh.GetProperty("action").GetInt32())
                throw new InvalidDataException("C2 level-nineteen eighth-action frontier order changed.");
            EpisodeTwoStartSession session = VerifyMove(image, frontier.GetProperty("source"), seventh);
            foreach (JsonElement action in eighthFrontier.GetProperty("branches").EnumerateArray())
            {
                VerifyContinuation(CloneSession(image, session), action);
                branches++;
                successful += action.GetProperty("nativeReturn").GetInt32();
            }
        }
        if (frontierIndex != 2196 || branches != 17568 || successful != 6880)
            throw new InvalidDataException($"C2 level-nineteen eighth-movement outcomes changed: {successful}/{branches}.");
    }

    static void VerifyNinthRoute(NeImage image, JsonElement initialSource)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-ninth-route-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "c5082128bb54dd4f3e5bb140a1946c2f55210e49dfac94618fa498ad35af6c27")
            throw new InvalidDataException("C2 level-nineteen ninth-route fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() !=
                "6faef24ca5b58349253707463a587defd79a3a03abc0bbca399b9578f30cb5c6" ||
            root.GetProperty("prefix").GetArrayLength() != 8 || root.GetProperty("branches").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-nineteen ninth-route fixture targets another source or is incomplete.");

        JsonElement[] prefix = root.GetProperty("prefix").EnumerateArray().ToArray();
        EpisodeTwoStartSession session = VerifyMove(image, initialSource, prefix[0]);
        for (int index = 1; index < prefix.Length; index++)
            VerifyContinuation(session, prefix[index]);
        JsonElement source = root.GetProperty("source");
        if (Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000))) !=
                source.GetProperty("dataSha256").GetString() ||
            SessionHeapHash(session.World) != source.GetProperty("heapSha256").GetString() ||
            session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-nineteen eight-step route did not reach the captured ninth-action source.");
        foreach (JsonElement branch in root.GetProperty("branches").EnumerateArray())
            VerifyContinuation(CloneSession(image, session), branch);
    }

    static EpisodeTwoStartSession CloneSession(NeImage image, EpisodeTwoStartSession source)
    {
        byte[] data = source.World.Player.Data.ToArray();
        var records = source.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var objects = source.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var handles = source.World.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, generatedFloorNextHandle: source.GeneratedFloorNextHandle);
    }

    static void VerifyDownStairRoute(NeImage image, JsonElement initialSource)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-down-stair-route-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "25890aa2d30943a046e0499cf80c20655742bfdce9604ecacf3dd9de0704db90")
            throw new InvalidDataException("C2 level-nineteen down-stair route fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() !=
                "c5082128bb54dd4f3e5bb140a1946c2f55210e49dfac94618fa498ad35af6c27" ||
            root.GetProperty("steps").GetArrayLength() != 22 ||
            root.GetProperty("targetDescriptor")[2].GetInt32() != 20)
            throw new InvalidDataException("C2 level-nineteen down-stair route fixture targets another source or is incomplete.");

        EpisodeTwoStartSession session = CreateSession(image, initialSource);
        for (int index = 0; index < 8; index++) session.Move(1);
        JsonElement source = root.GetProperty("source");
        if (Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000))) !=
                source.GetProperty("dataSha256").GetString() ||
            SessionHeapHash(session.World) != source.GetProperty("heapSha256").GetString() ||
            session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-nineteen route prefix did not reach the captured eighth-move source.");

        foreach (JsonElement step in root.GetProperty("steps").EnumerateArray())
        {
            session.Move(step.GetProperty("action").GetUInt16());
            JsonElement expected = step.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            byte[] expectedPosition = step.GetProperty("player").EnumerateArray().Select(value => (byte)value.GetInt32()).ToArray();
            Dictionary<ushort, byte[]> expectedRecords = ReadRecords(step.GetProperty("allocations"));
            Dictionary<ushort, byte[]> actualRecords = SessionRecords(session.World);
            ushort? differentHandle = expectedRecords.Keys.Concat(actualRecords.Keys).Distinct().Order()
                .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                    !actualRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                    !expectedRecord.AsSpan().SequenceEqual(actualRecord)).Select(handle => (ushort?)handle).FirstOrDefault();
            if (session.World.Player.Data[0x4e23] != expectedPosition[0] ||
                session.World.Player.Data[0x4e22] != expectedPosition[1] ||
                dataDifference >= 0 ||
                SessionHeapHash(session.World) != expected.GetProperty("heapSha256").GetString() ||
                differentHandle is not null || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-nineteen route action {step.GetProperty("action").GetUInt16()} differs: clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a):x8}, position=({session.World.Player.Data[0x4e23]},{session.World.Player.Data[0x4e22]}), data offset={dataDifference:x4}, bytes={(dataDifference < 0 ? "match" : Convert.ToHexString(session.World.Player.Data.AsSpan(dataDifference, 4)))}/{(dataDifference < 0 ? "match" : Convert.ToHexString(expectedData.AsSpan(dataDifference, 4)))}, heap handle={differentHandle?.ToString("x4") ?? "match"}, nativeRecord={(differentHandle is { } handle && expectedRecords.TryGetValue(handle, out byte[]? nativeRecord) ? Convert.ToHexString(nativeRecord) : "missing")}, actualRecord={(differentHandle is { } actualHandle && actualRecords.TryGetValue(actualHandle, out byte[]? actualRecord) ? Convert.ToHexString(actualRecord) : "missing")}, heap={SessionHeapHash(session.World)}/{expected.GetProperty("heapSha256").GetString()}, allocator={session.GeneratedFloorNextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
        }
        JsonElement target = root.GetProperty("target");
        if (session.World.Player.Data[0x4e23] != target[0].GetByte() ||
            session.World.Player.Data[0x4e22] != target[1].GetByte())
            throw new InvalidDataException("C2 level-nineteen route did not reach the first recorded level-twenty stair.");

        string transitionPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-to-twenty-oracle.json.gz"));
        byte[] transitionBytes = File.ReadAllBytes(transitionPath);
        if (Convert.ToHexStringLower(SHA256.HashData(transitionBytes)) !=
            "9946b457f4bb32f588b4cab12c66f92b52df298c7ed9a6acefcbb2dc319f3a71")
            throw new InvalidDataException("C2 level-nineteen-to-twenty fixture bytes changed.");
        using var transitionStream = new MemoryStream(transitionBytes);
        using var transitionGzip = new GZipStream(transitionStream, CompressionMode.Decompress);
        using var transitionOracle = JsonDocument.Parse(transitionGzip);
        JsonElement transition = transitionOracle.RootElement;
        JsonElement transitionSource = transition.GetProperty("source");
        byte[] transitionSourceData = Convert.FromHexString(transitionSource.GetProperty("dataSegment").GetString()!);
        if (transition.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            transition.GetProperty("action").GetUInt16() != 10 ||
            FirstDifference(session.World.Player.Data, transitionSourceData, 0x6000) >= 0 ||
            SessionHeapHash(session.World) != HeapHash(transitionSource.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != transitionSource.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-nineteen stair route did not reach the complete captured transition source.");
        session.Move(10);
        JsonElement expectedResult = transition.GetProperty("result");
        byte[] expectedResultData = Convert.FromHexString(expectedResult.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedResultRecords = ReadRecords(expectedResult.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualResultRecords = SessionRecords(session.World);
        ushort? changedResultHandle = expectedResultRecords.Keys.Concat(actualResultRecords.Keys).Distinct().Order()
            .Where(handle => !expectedResultRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !actualResultRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                !expectedRecord.AsSpan().SequenceEqual(actualRecord)).Select(handle => (ushort?)handle).FirstOrDefault();
        int resultDataDifference = FirstDifference(session.World.Player.Data, expectedResultData, 0x6000);
        if (resultDataDifference >= 0 || changedResultHandle is not null ||
            session.GeneratedFloorNextHandle != expectedResult.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-nineteen-to-twenty replay differs: data offset {resultDataDifference:x4}, heap handle {changedResultHandle?.ToString("x4") ?? "match"}, allocator {session.GeneratedFloorNextHandle:x4}/{expectedResult.GetProperty("nextHandle").GetUInt16():x4}.");

        string action9Path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-arrival-action9-oracle.json.gz"));
        byte[] action9Bytes = File.ReadAllBytes(action9Path);
        if (Convert.ToHexStringLower(SHA256.HashData(action9Bytes)) !=
            "c35aaae1c2c6810d2a1dac8278ba4d6aa7bc45b3382b308e5d8a0dbcd4af5cc2")
            throw new InvalidDataException("C2 level-twenty arrival action9 fixture bytes changed.");
        using var action9Stream = new MemoryStream(action9Bytes);
        using var action9Gzip = new GZipStream(action9Stream, CompressionMode.Decompress);
        using var action9Document = JsonDocument.Parse(action9Gzip);
        JsonElement action9 = action9Document.RootElement;
        JsonElement action9Source = action9.GetProperty("source");
        bool GlobalCachesMatch(JsonElement state)
        {
            var caches = state.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
                entry => entry.GetProperty("handle").GetUInt16(),
                entry => Convert.FromHexString(entry.GetProperty("hex").GetString()!));
            return session.GeneratedFloorCaches.Count == 1 && session.GeneratedFloorCaches.All(pair =>
                caches.TryGetValue(pair.Key, out byte[]? nativeCache) && pair.Value.AsSpan().SequenceEqual(nativeCache));
        }
        byte[] action9SourceData = Convert.FromHexString(action9Source.GetProperty("dataSegment").GetString()!);
        if (action9.GetProperty("sourceFixtureSha256").GetString() !=
                "9946b457f4bb32f588b4cab12c66f92b52df298c7ed9a6acefcbb2dc319f3a71" ||
            FirstDifference(session.World.Player.Data, action9SourceData, 0x6000) >= 0 ||
            SessionHeapHash(session.World) != HeapHash(action9Source.GetProperty("allocations")) ||
            !GlobalCachesMatch(action9Source) ||
            session.GeneratedFloorNextHandle != action9Source.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-twenty action9 replay did not reach its exact native source state.");

        int action9MessageStart = action9Source.GetProperty("statusCalls").GetArrayLength();
        EpisodeTwoMoveResult blockedClimb = session.Move(action9.GetProperty("action").GetUInt16());
        JsonElement action9Result = action9.GetProperty("result");
        byte[] action9ResultData = Convert.FromHexString(action9Result.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> action9ExpectedRecords = ReadRecords(action9Result.GetProperty("allocations"));
        Dictionary<ushort, byte[]> action9ActualRecords = SessionRecords(session.World);
        ushort? changedAction9Handle = action9ExpectedRecords.Keys.Concat(action9ActualRecords.Keys).Distinct().Order()
            .Where(handle => !action9ExpectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !action9ActualRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                !expectedRecord.AsSpan().SequenceEqual(actualRecord)).Select(handle => (ushort?)handle).FirstOrDefault();
        string action9Messages = string.Join("\n", action9Result.GetProperty("statusCalls").EnumerateArray()
            .Skip(action9MessageStart).Select(call => call[1].GetString()).Where(value => value is not null));
        int action9DataDifference = FirstDifference(session.World.Player.Data, action9ResultData, 0x6000);
        if (action9.GetProperty("nativeReturn").GetInt32() != 0 || blockedClimb.Moved ||
            (blockedClimb.Message ?? "") != action9Messages || action9DataDifference >= 0 ||
            changedAction9Handle is not null || !GlobalCachesMatch(action9Result) ||
            session.GeneratedFloorNextHandle != action9Result.GetProperty("nextHandle").GetUInt16() ||
            action9.GetProperty("minimumStackPointer").GetInt32() < 0x6000)
            throw new InvalidDataException($"C2 level-twenty occupied up-stair action9 differs: moved={blockedClimb.Moved}, message='{blockedClimb.Message}'/'{action9Messages}', data={action9DataDifference:x4}, heap={changedAction9Handle?.ToString("x4") ?? "match"}, allocator={session.GeneratedFloorNextHandle:x4}/{action9Result.GetProperty("nextHandle").GetUInt16():x4}.");
        Console.WriteLine("PASS C2 level-twenty occupied up stair: native action9 collision, Horned Devil summon and second actor-roster pass match data, caches and complete heap.");

        string repeatPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-arrival-action9-repeat-oracle.json.gz"));
        byte[] repeatBytes = File.ReadAllBytes(repeatPath);
        if (Convert.ToHexStringLower(SHA256.HashData(repeatBytes)) !=
            "347bcbd90cc78c579aee12c44440ba8ba20eb6962f36d4ead4755e48d8dcab79")
            throw new InvalidDataException("C2 repeated level-twenty arrival action9 fixture bytes changed.");
        using var repeatStream = new MemoryStream(repeatBytes);
        using var repeatGzip = new GZipStream(repeatStream, CompressionMode.Decompress);
        using var repeatDocument = JsonDocument.Parse(repeatGzip);
        JsonElement repeat = repeatDocument.RootElement;
        JsonElement repeatSource = repeat.GetProperty("source");
        if (repeat.GetProperty("sourceFixtureSha256").GetString() !=
                "c35aaae1c2c6810d2a1dac8278ba4d6aa7bc45b3382b308e5d8a0dbcd4af5cc2" ||
            FirstDifference(session.World.Player.Data, Convert.FromHexString(repeatSource.GetProperty("dataSegment").GetString()!), 0x6000) >= 0 ||
            SessionHeapHash(session.World) != HeapHash(repeatSource.GetProperty("allocations")) ||
            !GlobalCachesMatch(repeatSource) ||
            session.GeneratedFloorNextHandle != repeatSource.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 repeated action9 replay did not reach its exact native source state.");
        byte[] repeatSourceData = Convert.FromHexString(repeatSource.GetProperty("dataSegment").GetString()!);
        string repeatSourceHeap = HeapHash(repeatSource.GetProperty("allocations"));
        JsonElement repeatResult = repeat.GetProperty("result");
        JsonElement repeatStatus = repeatResult.GetProperty("statusCalls");
        int priorStatusCount = repeatSource.GetProperty("statusCalls").GetArrayLength();
        string expectedRepeatMessage = string.Join("\n", repeatStatus.EnumerateArray().Skip(priorStatusCount)
            .Select(status => status[1].GetString()));
        EpisodeTwoMoveResult repeatedAction = session.Move(repeat.GetProperty("action").GetUInt16());
        int repeatDataDifference = FirstDifference(session.World.Player.Data,
            Convert.FromHexString(repeatResult.GetProperty("dataSegment").GetString()!), 0x6000);
        string repeatHeap = SessionHeapHash(session.World);
        string expectedRepeatHeap = HeapHash(repeatResult.GetProperty("allocations"));
        bool repeatCachesMatch = GlobalCachesMatch(repeatResult);
        ushort expectedRepeatHandle = repeatResult.GetProperty("nextHandle").GetUInt16();
        string nativeRepeatActors = string.Join(";", repeatResult.GetProperty("allocations").EnumerateArray()
            .Select(allocation => (handle: allocation.GetProperty("handle").GetUInt16(), raw: Convert.FromHexString(allocation.GetProperty("hex").GetString()!)))
            .Where(actor => actor.raw.Length == 46 && actor.raw[1] == 119)
            .Select(actor => $"{actor.handle:x4}:f{BinaryPrimitives.ReadUInt16LittleEndian(actor.raw.AsSpan(10)):x4}:d{BinaryPrimitives.ReadUInt32LittleEndian(actor.raw.AsSpan(14)):x8}:p{actor.raw[22]:x2}{actor.raw[23]:x2}"));
        string managedRepeatActors = string.Join(";", session.World.Player.Items
            .Where(pair => pair.Value.Length == 46 && pair.Value[1] == 119)
            .Select(pair => $"{pair.Key:x4}:f{BinaryPrimitives.ReadUInt16LittleEndian(pair.Value.AsSpan(10)):x4}:d{BinaryPrimitives.ReadUInt32LittleEndian(pair.Value.AsSpan(14)):x8}:p{pair.Value[22]:x2}{pair.Value[23]:x2}"));
        Dictionary<ushort, byte[]> expectedRepeatRecords = ReadRecords(repeatResult.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRepeatRecords = SessionRecords(session.World);
        string repeatRecordDetails = string.Join(";", expectedRepeatRecords.Keys.Union(actualRepeatRecords.Keys).Order()
            .Where(handle => !expectedRepeatRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !actualRepeatRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                !expectedRecord.AsSpan().SequenceEqual(actualRecord))
            .Select(handle => $"{handle:x4}:{(actualRepeatRecords.TryGetValue(handle, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}/{(expectedRepeatRecords.TryGetValue(handle, out byte[]? expected) ? Convert.ToHexString(expected) : "missing")}"));
        if (repeatedAction.Moved || repeatDataDifference >= 0 || repeatHeap != expectedRepeatHeap ||
            !repeatCachesMatch || session.GeneratedFloorNextHandle != expectedRepeatHandle ||
            repeatedAction.Message != expectedRepeatMessage)
            throw new InvalidDataException($"C2 repeated level-twenty action9 differs from native: moved={repeatedAction.Moved}, data={repeatDataDifference:x4}, hp={BinaryPrimitives.ReadUInt16LittleEndian(session.World.Player.Data.AsSpan(0x4e02))}/{BinaryPrimitives.ReadUInt16LittleEndian(Convert.FromHexString(repeatResult.GetProperty("dataSegment").GetString()!).AsSpan(0x4e02))}, heap={repeatHeap}/{expectedRepeatHeap}, records={repeatRecordDetails}, caches={repeatCachesMatch}, allocator={session.GeneratedFloorNextHandle:x4}/{expectedRepeatHandle}, actors={managedRepeatActors}/{nativeRepeatActors}, messages='{repeatedAction.Message}'/'{expectedRepeatMessage}'.");
        Console.WriteLine("PASS C2 repeated level-twenty occupied up stair: player miss and both overlapping/due Horned Devil turns match native data, messages, caches, allocator and complete heap.");

    }

    static void VerifyLevelTwentyThirteenthAction(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-thirteenth-action-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "b891f9767cd6b25c5d7d09663a213439e9d5219ed686ea81a4e1d69f3b4616e3")
            throw new InvalidDataException("C2 level-twenty thirteenth-action fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement fixture = document.RootElement;
        JsonElement source = fixture.GetProperty("source");
        if (fixture.GetProperty("twelfthFixtureSha256").GetString() !=
                "459b436f5e30886615ec7d2efe38662d07239f561243798f5656c770ce0664b7" ||
            fixture.GetProperty("action").GetUInt16() != 5 || fixture.GetProperty("nativeReturn").GetInt32() != 0 ||
            fixture.GetProperty("minimumStackPointer").GetInt32() < 0x6000)
            throw new InvalidDataException("C2 level-twenty thirteenth-action native trace metadata changed.");

        EpisodeTwoStartSession session = CreateSession(image, source);
        var beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool CachesMatch() => session.GeneratedFloorCaches.Count == beforeCaches.Count &&
            session.GeneratedFloorCaches.All(pair => beforeCaches.TryGetValue(pair.Key, out byte[]? before) &&
                pair.Value.AsSpan().SequenceEqual(before));
        int messageStart = source.GetProperty("statusCalls").GetArrayLength();
        EpisodeTwoMoveResult move;
        try { move = session.Move(fixture.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException($"C2 level-twenty thirteenth action5 reached an unrecovered native handler: {exception.Message}", exception);
        }
        JsonElement expected = fixture.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = SessionRecords(session.World);
        ushort? changedHandle = expectedRecords.Keys.Concat(actualRecords.Keys).Distinct().Order()
            .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? record) ||
                !actualRecords.TryGetValue(handle, out byte[]? actual) || !record.AsSpan().SequenceEqual(actual))
            .Select(handle => (ushort?)handle).FirstOrDefault();
        string expectedMessages = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
        int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
        bool expectedMoved = expectedData[0x4e23] != Convert.FromHexString(source.GetProperty("dataSegment").GetString()!)[0x4e23] ||
            expectedData[0x4e22] != Convert.FromHexString(source.GetProperty("dataSegment").GetString()!)[0x4e22];
        if (fixture.GetProperty("nativeReturn").GetInt32() != 0 || move.Moved != expectedMoved ||
            (move.Message ?? "") != expectedMessages || dataDifference >= 0 || changedHandle is not null ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() || !CachesMatch() ||
            fixture.GetProperty("minimumStackPointer").GetInt32() < 0x6000)
            throw new InvalidDataException($"C2 level-twenty thirteenth action5 differs: moved={move.Moved}/{expectedMoved}, message='{move.Message}'/'{expectedMessages}', data={dataDifference:x4}, heap={changedHandle?.ToString("x4") ?? "match"}, next={session.GeneratedFloorNextHandle?.ToString("x4") ?? "unset"}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
        Console.WriteLine("PASS C2 level-twenty thirteenth action5: Wight touch, weakening/resistance messages, Horned Devil attacks, gameplay data and full heap match native.");
    }

    static void VerifyLevelTwentyFourteenthAction(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-fourteenth-action-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "cc6ce11f8a1b909d0600ec30eda8c12003bce1916e1432d27dde78848686531d")
            throw new InvalidDataException("C2 level-twenty fourteenth-action fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement fixture = document.RootElement;
        JsonElement source = fixture.GetProperty("source");
        if (fixture.GetProperty("thirteenthFixtureSha256").GetString() !=
                "b891f9767cd6b25c5d7d09663a213439e9d5219ed686ea81a4e1d69f3b4616e3" ||
            fixture.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            fixture.GetProperty("action").GetUInt16() != 5 ||
            fixture.GetProperty("minimumStackPointer").GetInt32() < 0x6000)
            throw new InvalidDataException("C2 level-twenty fourteenth-action native trace metadata changed.");

        EpisodeTwoStartSession session = CreateSession(image, source);
        var beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool CachesMatch() => session.GeneratedFloorCaches.Count == beforeCaches.Count &&
            session.GeneratedFloorCaches.All(pair => beforeCaches.TryGetValue(pair.Key, out byte[]? before) &&
                pair.Value.AsSpan().SequenceEqual(before));
        int messageStart = source.GetProperty("statusCalls").GetArrayLength();
        EpisodeTwoMoveResult move = session.Move(5);
        JsonElement expected = fixture.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = SessionRecords(session.World);
        ushort? changedHandle = expectedRecords.Keys.Concat(actualRecords.Keys).Distinct().Order()
            .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? record) ||
                !actualRecords.TryGetValue(handle, out byte[]? actual) || !record.AsSpan().SequenceEqual(actual))
            .Select(handle => (ushort?)handle).FirstOrDefault();
        string expectedMessages = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
        int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
        if (fixture.GetProperty("nativeReturn").GetInt32() != 0 || move.Moved ||
            (move.Message ?? "") != expectedMessages || dataDifference >= 0 || changedHandle is not null ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() || !CachesMatch())
            throw new InvalidDataException($"C2 level-twenty fourteenth action5 differs: moved={move.Moved}, message='{move.Message}'/'{expectedMessages}', data={dataDifference:x4}, heap={changedHandle?.ToString("x4") ?? "match"}, next={session.GeneratedFloorNextHandle?.ToString("x4") ?? "unset"}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
        Console.WriteLine("PASS C2 level-twenty fourteenth action5: stationary Horned Devil attack messages, gameplay data and complete heap match native.");
    }

    static EpisodeTwoStartSession VerifyMove(NeImage image, JsonElement start, JsonElement action)
    {
        var session = CreateSession(image, start);
        EpisodeTwoMoveResult result;
        try { result = session.Move(action.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException exception) when (ItemStore.Word(session.World.Player.Data, 0x0096) == 19)
        {
            string dataHash = Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000)));
            string heapHash = SessionHeapHash(session.World);
            throw new InvalidDataException($"C2 level-nineteen captured state was refused (data={dataHash}, heap={heapHash}, next={session.GeneratedFloorNextHandle:X4}).", exception);
        }
        JsonElement expected = action.GetProperty("state");
        bool hasFullExpectedState = expected.TryGetProperty("allocations", out JsonElement expectedAllocations);
        Dictionary<ushort, byte[]> expectedRecords = hasFullExpectedState ? ReadRecords(expectedAllocations) : [];
        string expectedMessage = string.Join("\n", action.GetProperty("statusDelta").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        bool recordsMatch = !hasFullExpectedState || session.World.Player.Items.Count == expectedRecords.Count &&
            expectedRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                record.AsSpan().SequenceEqual(pair.Value));
        int minimumStackPointer = action.GetProperty("minimumStackPointer").GetInt32();
        if (minimumStackPointer < 0x6000)
            throw new InvalidDataException("C2 level-nineteen native stack overlaps gameplay state.");
        bool hasFullData = expected.TryGetProperty("dataSegment", out JsonElement expectedDataElement);
        bool dataMatches = hasFullData
            ? FirstDifference(session.World.Player.Data, Convert.FromHexString(expectedDataElement.GetString()!), 0x6000) < 0
            : Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000))) == expected.GetProperty("dataSha256").GetString();
        if (!hasFullData)
            recordsMatch &= SessionHeapHash(session.World) == expected.GetProperty("heapSha256").GetString();
        if (result.Moved != (action.GetProperty("nativeReturn").GetInt32() != 0) ||
            (result.Message ?? "") != expectedMessage || !dataMatches || !recordsMatch ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-nineteen action {action.GetProperty("action").GetUInt16()} differs: moved {result.Moved}/{action.GetProperty("nativeReturn").GetInt32() != 0}, message '{result.Message}'/'{expectedMessage}', state={dataMatches}, heap={recordsMatch}, allocator={session.GeneratedFloorNextHandle:X4}/{expected.GetProperty("nextHandle").GetUInt16():X4}.");
        return session;
    }

    static void VerifyLevelTwentyFirstMoves(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-first-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        const string fixtureHash = "ead70be1dd36e9d658e4e8c75bdce9868f673bd690dbeb82a1e2d9c7c2ad12fc";
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != fixtureHash)
            throw new InvalidDataException("C2 level-twenty first-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceFixtureSha256").GetString() !=
                "9946b457f4bb32f588b4cab12c66f92b52df298c7ed9a6acefcbb2dc319f3a71" ||
            root.GetProperty("actions").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-twenty first-move fixture targets another source or is incomplete.");

        JsonElement source = root.GetProperty("source");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        if (Convert.ToHexStringLower(SHA256.HashData(sourceData.AsSpan(0, 0x6000))) !=
                "2e7b79782e4e7f7706b01ce1593ca1b15c2ee4a265319a5a696cb62017c4a958" ||
            HeapHash(source.GetProperty("allocations")) !=
                "74ebecfeabbc98a60fafd6c71853221a7a29768d348abee69394f57224638771" ||
            source.GetProperty("nextHandle").GetUInt16() != 0x6e96)
            throw new InvalidDataException("C2 level-twenty first-move source differs from the captured stair transition.");

        JsonElement firstAction = root.GetProperty("actions")[0];
        JsonElement[] randomCallSites = firstAction.GetProperty("trace").GetProperty("randomCallSites")
            .EnumerateArray().ToArray();
        if (randomCallSites.Length != 7 ||
            randomCallSites[0].GetProperty("callerCs").GetUInt16() != 0x32cb ||
            randomCallSites[0].GetProperty("callerIp").GetUInt16() != 0x28cd ||
            randomCallSites[0].GetProperty("bound").GetUInt16() != 100 ||
            randomCallSites[1].GetProperty("callerIp").GetUInt16() != 0x36ab ||
            randomCallSites[1].GetProperty("bound").GetUInt16() != 8 ||
            randomCallSites[4].GetProperty("state").GetUInt32() != 0x676902db ||
            randomCallSites[5].GetProperty("callerIp").GetUInt16() != 0x285b ||
            randomCallSites[6].GetProperty("state").GetUInt32() != 0xe66b74e1 ||
            randomCallSites[0].GetProperty("activeHandler").GetProperty("handle").GetUInt16() != 0x6e52 ||
            randomCallSites[0].GetProperty("activeHandler").GetProperty("species").GetInt32() != 119 ||
            randomCallSites[5].GetProperty("activeHandler").GetProperty("handle").GetUInt16() != 0x6d42 ||
            randomCallSites[6].GetProperty("activeHandler").GetProperty("handle").GetUInt16() != 0x6d42)
            throw new InvalidDataException("C2 level-twenty native RNG callsite trace changed.");
        byte[] species51 = Convert.FromHexString(firstAction.GetProperty("state").GetProperty("allocations")
            .EnumerateArray().Single(allocation => allocation.GetProperty("handle").GetUInt16() == 0x6e60)
            .GetProperty("hex").GetString()!);
        bool species51Move = firstAction.GetProperty("trace").GetProperty("branchCalls").EnumerateArray()
            .Any(call => call.GetProperty("routine").GetString() == "3672" && call.GetProperty("species").GetInt32() == 51);
        bool species51Roll = firstAction.GetProperty("trace").GetProperty("randomCalls").EnumerateArray()
            .Any(call => call.GetProperty("species").GetInt32() == 51 && call.GetProperty("bound").GetInt32() == 8 &&
                call.GetProperty("state").GetUInt32() == 0x8c5d4442);
        if (species51.Length != 50 || !species51.AsSpan(21, 3).SequenceEqual(new byte[] { 3, 2, 0x25 }) ||
            !species51Move || !species51Roll)
            throw new InvalidDataException("C2 level-twenty native species51 first-step trace changed.");

        foreach (JsonElement action in root.GetProperty("actions").EnumerateArray())
        {
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000)
                throw new InvalidDataException("C2 level-twenty first-move native stack crossed the protected data region.");
            byte[] nativeData = Convert.FromHexString(action.GetProperty("state").GetProperty("dataSegment").GetString()!);
            ushort actionNumber = action.GetProperty("action").GetUInt16();
            const byte expectedX = 0x0c;
            byte expectedY = actionNumber switch { 1 => 0x34, 5 => 0x36, _ => 0x35 };
            if (nativeData[0x4e23] != expectedX || nativeData[0x4e22] != expectedY)
                throw new InvalidDataException($"C2 level-twenty action {actionNumber} player position changed.");

            var session = CreateSession(image, source);
            byte[] beforeData = session.World.Player.Data.ToArray();
            string beforeHeap = SessionHeapHash(session.World);
            ushort beforeNextHandle = session.GeneratedFloorNextHandle ??
                throw new InvalidDataException("C2 level-twenty session has no generated-floor allocator cursor.");
            if (actionNumber is 2 or 3 or 4 or 6 or 7 or 8)
            {
                EpisodeTwoMoveResult result = session.Move(actionNumber);
                if (result.Moved || result.Message is not null ||
                    !session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    SessionHeapHash(session.World) != beforeHeap || session.GeneratedFloorNextHandle != beforeNextHandle)
                    throw new InvalidDataException($"C2 level-twenty blocked action {actionNumber} differs from native.");
            }
            else if (actionNumber is 1 or 5)
            {
                EpisodeTwoMoveResult result = session.Move(actionNumber);
                byte[] expectedData = Convert.FromHexString(action.GetProperty("state").GetProperty("dataSegment").GetString()!);
                string expectedHeap = HeapHash(action.GetProperty("state").GetProperty("allocations"));
                Dictionary<ushort, byte[]> expectedRecords = ReadRecords(action.GetProperty("state").GetProperty("allocations"));
                Dictionary<ushort, byte[]> actualRecords = SessionRecords(session.World);
                string differingRecords = string.Join(",", expectedRecords.Keys.Union(actualRecords.Keys).Order()
                    .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                        !actualRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                        !expectedRecord.AsSpan().SequenceEqual(actualRecord))
                    .Select(handle => $"{handle:x4}"));
                string recordDetails = string.Join(";", differingRecords.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(value => Convert.ToUInt16(value, 16))
                    .Select(handle => $"{handle:x4}:{(actualRecords.TryGetValue(handle, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}/{(expectedRecords.TryGetValue(handle, out byte[]? expected) ? Convert.ToHexString(expected) : "missing")}"));
                if (!result.Moved || !string.IsNullOrEmpty(result.Message) ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                    SessionHeapHash(session.World) != expectedHeap ||
                    session.GeneratedFloorNextHandle != action.GetProperty("state").GetProperty("nextHandle").GetUInt16())
                    throw new InvalidDataException($"C2 level-twenty action {actionNumber} differs from native: moved={result.Moved}, message='{result.Message}', data={Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000)))}, heap={SessionHeapHash(session.World)}/{expectedHeap}, records={recordDetails}, allocator={session.GeneratedFloorNextHandle:X4}/{action.GetProperty("state").GetProperty("nextHandle").GetUInt16():X4}.");
            }
            else throw new InvalidDataException($"Unexpected level-twenty action {actionNumber}.");
        }
        Console.WriteLine("PASS C2 level-twenty first movement: all six native blocks stay unchanged and both actor-turn moves match gameplay data, heap and allocator.");
    }

    static void VerifyLevelTwentySecondMove(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-second-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "491e4feffb462379794793981ac8f3c8b5c856659ec852f0fe91cf6022409488")
            throw new InvalidDataException("C2 level-twenty second-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("firstMoveFixtureSha256").GetString() !=
                "ead70be1dd36e9d658e4e8c75bdce9868f673bd690dbeb82a1e2d9c7c2ad12fc" ||
            root.GetProperty("actions").GetArrayLength() != 16)
            throw new InvalidDataException("C2 level-twenty second-move fixture targets another source or is incomplete.");

        JsonElement source = root.GetProperty("source");
        JsonElement hornedDevil = root.GetProperty("actions").EnumerateArray().Single(item =>
            item.GetProperty("firstAction").GetInt32() == 1 && item.GetProperty("action").GetInt32() == 5);
        JsonElement[] descriptorCalls = hornedDevil.GetProperty("trace").GetProperty("descriptorCalls").EnumerateArray().ToArray();
        if (descriptorCalls.Length != 1 || descriptorCalls[0].GetProperty("handle").GetUInt16() != 0x6d42 ||
            descriptorCalls[0].GetProperty("species").GetByte() != 119 ||
            descriptorCalls[0].GetProperty("descriptor").GetString() != "06020081")
            throw new InvalidDataException("C2 level-twenty Horned Devil trace lacks the observed species119 type-1 executor descriptor.");
        JsonElement stoneGiant = root.GetProperty("actions").EnumerateArray().Single(item =>
            item.GetProperty("firstAction").GetInt32() == 5 && item.GetProperty("action").GetInt32() == 1);
        JsonElement[] boulderCalls = stoneGiant.GetProperty("trace").GetProperty("descriptorCalls").EnumerateArray()
            .Where(call => call.GetProperty("species").GetByte() == 24).ToArray();
        string[] boulderMessages = stoneGiant.GetProperty("state").GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).Where(message => message.Contains("throws a boulder", StringComparison.Ordinal)).ToArray();
        if (boulderCalls.Length != 2 || boulderCalls.Any(call => call.GetProperty("descriptor").GetString() != "063b00a1") ||
            boulderMessages.Length != 2 || boulderMessages.Any(message => message !=
                EpisodeTwoCreatureAttackTextRecovery.Read(image, 24, 0x3b, 1, 1)))
            throw new InvalidDataException("C2 level-twenty Stone Giant boulder descriptor or hit narrative differs from its native trace.");
        VerifyCapturedStoneGiantTurns(image, stoneGiant);
        VerifyCapturedLevelTwentyStoneGiantFrontier(image, source, stoneGiant);
        JsonElement action = root.GetProperty("actions").EnumerateArray().Single(item =>
            item.GetProperty("firstAction").GetInt32() == 1 && item.GetProperty("action").GetInt32() == 1);
        VerifyLevelTwentyThirdMoveFrontier(image, source, action);
        VerifyLevelTwentyFourthMoveFrontier(image, source, action);
        VerifyLevelTwentyFifthMoveFrontiers(image, source);
        VerifyLevelTwentySixthMoveFrontiers(image, source);
        VerifyLevelTwentySeventhMoveFrontiers(image, source);
        VerifyLevelTwentyEighthMoveFrontiers(image, source);
        VerifyLevelTwentyNinthMoveFrontiers(image, source);
        VerifyLevelTwentyTenthMoveFrontiers(image, source);
        VerifyLevelTwentyEleventhMoveFrontiers(image, source);
        VerifyLevelTwentyTwelfthMoveFrontiers(image, source);
        if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
            action.GetProperty("firstMinimumStackPointer").GetInt32() < 0x6000)
            throw new InvalidDataException("C2 level-twenty second-move native stack crossed the protected data region.");

        var session = CreateSession(image, source);
        EpisodeTwoMoveResult first = session.Move(1);
        JsonElement expectedFirst = action.GetProperty("firstState");
        if (!first.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                Convert.FromHexString(expectedFirst.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
            SessionHeapHash(session.World) != HeapHash(expectedFirst.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != expectedFirst.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-twenty second-move source does not follow the verified first action.");

        EpisodeTwoMoveResult result = session.Move(1);
        JsonElement expected = action.GetProperty("state");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = SessionRecords(session.World);
        string differingRecords = string.Join(",", expectedRecords.Keys.Union(actualRecords.Keys).Order()
            .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !actualRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                !expectedRecord.AsSpan().SequenceEqual(actualRecord))
            .Select(handle => $"{handle:x4}"));
        string recordDetails = string.Join(";", differingRecords.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => Convert.ToUInt16(value, 16))
            .Select(handle => $"{handle:x4}:{(actualRecords.TryGetValue(handle, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}/{(expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ? Convert.ToHexString(expectedRecord) : "missing")}"));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Skip(expectedFirst.GetProperty("statusCalls").GetArrayLength())
            .Select(call => call[1].GetString()).Where(value => value is not null));
        if (result.Moved != (action.GetProperty("nativeReturn").GetInt32() != 0) ||
            (result.Message ?? "") != expectedMessage ||
            dataDifference >= 0 ||
            SessionHeapHash(session.World) != HeapHash(expected.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-twenty second action1 differs: moved={result.Moved}, message='{result.Message}'/'{expectedMessage}', data offset={dataDifference:x4}, bytes={(dataDifference < 0 ? "match" : Convert.ToHexString(session.World.Player.Data.AsSpan(dataDifference, 4)))}/{(dataDifference < 0 ? "match" : Convert.ToHexString(expectedData.AsSpan(dataDifference, 4)))}, heap={SessionHeapHash(session.World)}/{HeapHash(expected.GetProperty("allocations"))}, records={recordDetails}, allocator={session.GeneratedFloorNextHandle:X4}/{expected.GetProperty("nextHandle").GetUInt16():X4}.");
        VerifyLevelTwentyHornedDevilBump(image, source, hornedDevil);
        Console.WriteLine("PASS C2 level-twenty second frontier: action1 movement, Horned Devil combat, and isolated Stone Giant turns match native.");
    }

    static void VerifyCapturedStoneGiantTurns(NeImage image, JsonElement action)
    {
        JsonElement first = action.GetProperty("firstState");
        JsonElement expected = action.GetProperty("state");
        var session = CreateSession(image, first);
        byte[] data = session.World.Player.Data;
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(
            expected.GetProperty("dataSegment").GetString()!).AsSpan(0x3d0a));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3d0a), now);
        JsonElement precedingWake = action.GetProperty("trace").GetProperty("randomCalls").EnumerateArray()
            .Single(call => call.GetProperty("species").ValueKind == JsonValueKind.Number &&
                call.GetProperty("species").GetInt32() == 119 && call.GetProperty("bound").GetInt32() == 2);
        ItemStore.Put32(data, 0x4fca, precedingWake.GetProperty("state").GetUInt32());
        var items = new ItemStore(session.World, image);
        var messages = new List<string>();
        var target = new MapPosition(data[0x4e23], data[0x4e22]);
        foreach (ushort handle in new ushort[] { 0x6d7e, 0x6d96 })
        {
            if (!session.World.Player.Items.TryGetValue(handle, out byte[]? actor) || actor[1] != 24 ||
                !session.RunGeneratedDefaultActor(data, session.World, items, actor, target, now, messages))
                throw new InvalidDataException($"Captured C2 Stone Giant {handle:x4} did not complete its due native turn.");
        }

        JsonElement[] nativeCalls = action.GetProperty("trace").GetProperty("randomCalls").EnumerateArray()
            .Where(call => call.GetProperty("species").ValueKind == JsonValueKind.Number &&
                call.GetProperty("species").GetInt32() == 24).ToArray();
        uint expectedRandom = nativeCalls[^1].GetProperty("state").GetUInt32();
        JsonElement nativeRecords = expected.GetProperty("allocations");
        Dictionary<ushort, byte[]> records = ReadRecords(nativeRecords);
        string details = string.Join(";", new ushort[] { 0x6d7e, 0x6d96 }.Select(handle =>
            $"{handle:x4}:{Convert.ToHexString(session.World.Player.Items[handle])}/{Convert.ToHexString(records[handle])}"));
        if (messages.Count != 2 || messages.Any(message => message !=
                EpisodeTwoCreatureAttackTextRecovery.Read(image, 24, 0x3b, 1, 1)) ||
            ItemStore.Read32(data, 0x4fca) != expectedRandom ||
            session.World.Player.Items[0x6d7e].AsSpan().SequenceEqual(records[0x6d7e]) == false ||
            session.World.Player.Items[0x6d96].AsSpan().SequenceEqual(records[0x6d96]) == false)
            throw new InvalidDataException($"Captured C2 Stone Giant due turns differ: messages={string.Join(" | ", messages)}, rng={ItemStore.Read32(data, 0x4fca):x8}/{expectedRandom:x8}, records={details}.");
    }

    static void VerifyCapturedLevelTwentyStoneGiantFrontier(NeImage image, JsonElement source, JsonElement action)
    {
        var session = CreateSession(image, source);
        EpisodeTwoMoveResult first = session.Move(5);
        JsonElement expectedFirst = action.GetProperty("firstState");
        if (!first.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                Convert.FromHexString(expectedFirst.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
            SessionHeapHash(session.World) != HeapHash(expectedFirst.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != expectedFirst.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-twenty Stone Giant frontier does not follow the captured first action5.");

        EpisodeTwoMoveResult result = session.Move(1);
        JsonElement expected = action.GetProperty("state");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Skip(expectedFirst.GetProperty("statusCalls").GetArrayLength())
            .Select(call => call[1].GetString()).Where(value => value is not null));
        if (result.Moved != (action.GetProperty("nativeReturn").GetInt32() != 0) ||
            (result.Message ?? "") != expectedMessage ||
            !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            SessionHeapHash(session.World) != HeapHash(expected.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-twenty second-frontier action1 differs from native.");
    }

    static void VerifyLevelTwentyThirdMoveFrontier(NeImage image, JsonElement source, JsonElement secondMove)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-third-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "d3ef9173c15ac96c6c99bf4fb38e2bdc9d60205ea764066f965ca9adc8b76445")
            throw new InvalidDataException("C2 level-twenty third-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("secondMoveFixtureSha256").GetString() !=
                "491e4feffb462379794793981ac8f3c8b5c856659ec852f0fe91cf6022409488" ||
            root.GetProperty("actions").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-twenty third-move fixture targets another source or is incomplete.");

        JsonElement firstExpected = secondMove.GetProperty("firstState");
        JsonElement prefixExpected = root.GetProperty("prefix").GetProperty("state");
        foreach (JsonElement action in root.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            EpisodeTwoMoveResult first = session.Move(1);
            if (!first.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(firstExpected.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(firstExpected.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != firstExpected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException("C2 level-twenty third-move route does not match its first captured action.");

            EpisodeTwoMoveResult second = session.Move(1);
            if (second.Moved != (secondMove.GetProperty("nativeReturn").GetInt32() != 0) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(secondMove.GetProperty("state").GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(secondMove.GetProperty("state").GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != secondMove.GetProperty("state").GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException("C2 level-twenty third-move route does not match its second captured action.");

            int messageStart = prefixExpected.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result = session.Move(action.GetProperty("action").GetUInt16());
            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] prefixData = Convert.FromHexString(prefixExpected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != prefixData[0x4e23] || expectedData[0x4e22] != prefixData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved ||
                (result.Message ?? "") != expectedMessage ||
                dataDifference >= 0 || actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty third action {action.GetProperty("action").GetUInt16()} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', data={dataDifference:x4}, heap={actualHeap}/{expectedHeap}, allocator={session.GeneratedFloorNextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
        }
        Console.WriteLine("PASS C2 level-twenty third movement: all eight native directions match, including due Horned Devil turns on actions1 and5.");
    }

    static void VerifyLevelTwentyFourthMoveFrontier(NeImage image, JsonElement source, JsonElement secondMove)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-fourth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "c4102515b67fa85889ebf672d6f8c9b38b4f23187b2ec4957718b577d1452046")
            throw new InvalidDataException("C2 level-twenty fourth-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("thirdMoveFixtureSha256").GetString() !=
                "d3ef9173c15ac96c6c99bf4fb38e2bdc9d60205ea764066f965ca9adc8b76445" ||
            root.GetProperty("actions").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-twenty fourth-move fixture targets another source or is incomplete.");

        byte[] firstData = Convert.FromHexString(secondMove.GetProperty("firstState").GetProperty("dataSegment").GetString()!);
        byte[] secondData = Convert.FromHexString(secondMove.GetProperty("state").GetProperty("dataSegment").GetString()!);
        JsonElement thirdExpected = root.GetProperty("prefix").GetProperty("state");
        foreach (JsonElement action in root.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            EpisodeTwoMoveResult first = session.Move(1);
            if (!first.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(firstData.AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(secondMove.GetProperty("firstState").GetProperty("allocations")))
                throw new InvalidDataException("C2 level-twenty fourth-move route differs after action1.");
            EpisodeTwoMoveResult second = session.Move(1);
            if (!second.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(secondData.AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(secondMove.GetProperty("state").GetProperty("allocations")))
                throw new InvalidDataException("C2 level-twenty fourth-move route differs after action1/action1.");
            EpisodeTwoMoveResult third = session.Move(1);
            byte[] thirdData = Convert.FromHexString(thirdExpected.GetProperty("dataSegment").GetString()!);
            if (!third.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(thirdData.AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(thirdExpected.GetProperty("allocations")))
                throw new InvalidDataException("C2 level-twenty fourth-move route differs after action1/action1/action1.");

            int messageStart = thirdExpected.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result = session.Move(action.GetProperty("action").GetUInt16());
            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != thirdData[0x4e23] || expectedData[0x4e22] != thirdData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(expected.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty fourth action {action.GetProperty("action").GetUInt16()} differs from native.");
        }
        Console.WriteLine("PASS C2 level-twenty fourth movement: all eight native directions match, including actor turns on actions1 and5.");
    }

    static void VerifyLevelTwentyFifthMoveFrontiers(NeImage image, JsonElement source)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-fifth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "c253e90f117c6e277bfc421ea4b4af82babe5ff9cef248ac647a39c02f77bc7c")
            throw new InvalidDataException("C2 level-twenty fifth-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("fourthMoveFixtureSha256").GetString() !=
                "c4102515b67fa85889ebf672d6f8c9b38b4f23187b2ec4957718b577d1452046" ||
            root.GetProperty("frontiers").GetArrayLength() != 2)
            throw new InvalidDataException("C2 level-twenty fifth-move fixture targets another source or is incomplete.");

        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement action in frontier.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            for (int prefixAction = 0; prefixAction < 3; prefixAction++)
                if (!session.Move(1).Moved)
                    throw new InvalidDataException("C2 level-twenty fifth-move prefix failed during its three north actions.");
            ushort fourthAction = frontier.GetProperty("fourthAction").GetUInt16();
            if (!session.Move(fourthAction).Moved ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(frontier.GetProperty("state").GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(frontier.GetProperty("state").GetProperty("allocations")))
                throw new InvalidDataException($"C2 level-twenty fifth-move source differs after action{fourthAction}.");

            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] beforeData = session.World.Player.Data.AsSpan(0, 0x6000).ToArray();
            int messageStart = frontier.GetProperty("state").GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result = session.Move(action.GetProperty("action").GetUInt16());
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                dataDifference >= 0 || actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty fifth action {action.GetProperty("action").GetUInt16()} after action{fourthAction} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', data={dataDifference:x4}, heap={actualHeap}/{expectedHeap}, allocator={session.GeneratedFloorNextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
        }
        Console.WriteLine("PASS C2 level-twenty fifth movement: all sixteen native actions match from both successful fourth-action frontiers.");
    }

    static void VerifyLevelTwentySixthMoveFrontiers(NeImage image, JsonElement source)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-sixth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "6570604df709e298f3492332ff67331a04b711119571fa62b9cd0919a230ad2a")
            throw new InvalidDataException("C2 level-twenty sixth-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("fifthMoveFixtureSha256").GetString() !=
                "c253e90f117c6e277bfc421ea4b4af82babe5ff9cef248ac647a39c02f77bc7c" ||
            root.GetProperty("frontiers").GetArrayLength() != 3)
            throw new InvalidDataException("C2 level-twenty sixth-move fixture targets another source or is incomplete.");

        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement action in frontier.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            for (int prefixAction = 0; prefixAction < 3; prefixAction++)
                if (!session.Move(1).Moved)
                    throw new InvalidDataException("C2 level-twenty sixth-move prefix failed during its three north actions.");
            ushort fourthAction = frontier.GetProperty("fourthAction").GetUInt16();
            ushort fifthAction = frontier.GetProperty("fifthAction").GetUInt16();
            if (!session.Move(fourthAction).Moved || !session.Move(fifthAction).Moved)
                throw new InvalidDataException($"C2 level-twenty sixth-move prefix failed after actions {fourthAction}/{fifthAction}.");

            JsonElement prefix = frontier.GetProperty("state");
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(prefix.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(prefix.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != prefix.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty sixth-move source differs after actions {fourthAction}/{fifthAction}.");

            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] beforeData = session.World.Player.Data.AsSpan(0, 0x6000).ToArray();
            int messageStart = prefix.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result = session.Move(action.GetProperty("action").GetUInt16());
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty sixth action {action.GetProperty("action").GetUInt16()} after actions {fourthAction}/{fifthAction} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', heap={actualHeap}/{expectedHeap}.");
        }
        Console.WriteLine("PASS C2 level-twenty sixth movement: all twenty-four native actions match from three successful fifth-action frontiers.");
    }

    static void VerifyLevelTwentySeventhMoveFrontiers(NeImage image, JsonElement source)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-seventh-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "c336c11af92d588c35de64824e40bcf5e911a3eeba09f4f298ea53da682ef178")
            throw new InvalidDataException("C2 level-twenty seventh-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sixthMoveFixtureSha256").GetString() !=
                "6570604df709e298f3492332ff67331a04b711119571fa62b9cd0919a230ad2a" ||
            root.GetProperty("frontiers").GetArrayLength() != 7)
            throw new InvalidDataException("C2 level-twenty seventh-move fixture targets another source or is incomplete.");

        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement action in frontier.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            foreach (ushort prefixAction in new ushort[] { 1, 1, 1,
                         frontier.GetProperty("fourthAction").GetUInt16(),
                         frontier.GetProperty("fifthAction").GetUInt16(),
                         frontier.GetProperty("sixthAction").GetUInt16() })
                try
                {
                    if (!session.Move(prefixAction).Moved)
                        throw new InvalidDataException($"C2 level-twenty seventh-move prefix failed at action{prefixAction}.");
                }
                catch (Exception exception)
                {
                    throw new InvalidDataException($"C2 level-twenty seventh-move prefix threw at action{prefixAction}.", exception);
                }

            JsonElement prefix = frontier.GetProperty("state");
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(prefix.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(prefix.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != prefix.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty seventh-move source differs after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()}.");

            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] beforeData = session.World.Player.Data.AsSpan(0, 0x6000).ToArray();
            int messageStart = prefix.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result;
            try { result = session.Move(action.GetProperty("action").GetUInt16()); }
            catch (Exception exception)
            {
                throw new InvalidDataException($"C2 level-twenty seventh action {action.GetProperty("action").GetUInt16()} after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()} threw during replay.", exception);
            }
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            string dataDifferenceDetail = dataDifference < 0 ? "none" :
                $"{dataDifference:x4} actual={session.World.Player.Data[dataDifference]:x2} expected={expectedData[dataDifference]:x2}";
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty seventh action {action.GetProperty("action").GetUInt16()} after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', data={dataDifferenceDetail}, heap={actualHeap}/{expectedHeap}.");
        }
        Console.WriteLine("PASS C2 level-twenty seventh movement: all fifty-six native actions match from seven successful sixth-action frontiers.");
    }

    static void VerifyLevelTwentyEighthMoveFrontiers(NeImage image, JsonElement source)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-eighth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "5934a4fec91c3c17019c897c9ae2192e93ee15bffc66d3c676a261043aeca6c5")
            throw new InvalidDataException("C2 level-twenty eighth-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("seventhMoveFixtureSha256").GetString() !=
                "c336c11af92d588c35de64824e40bcf5e911a3eeba09f4f298ea53da682ef178" ||
            root.GetProperty("frontiers").GetArrayLength() != 12)
            throw new InvalidDataException("C2 level-twenty eighth-move fixture targets another source or is incomplete.");

        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement action in frontier.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            foreach (ushort prefixAction in new ushort[] { 1, 1, 1,
                         frontier.GetProperty("fourthAction").GetUInt16(),
                         frontier.GetProperty("fifthAction").GetUInt16(),
                         frontier.GetProperty("sixthAction").GetUInt16(),
                         frontier.GetProperty("seventhAction").GetUInt16() })
                try
                {
                    if (!session.Move(prefixAction).Moved)
                        throw new InvalidDataException($"C2 level-twenty eighth-move prefix failed at action{prefixAction}.");
                }
                catch (Exception exception)
                {
                    throw new InvalidDataException($"C2 level-twenty eighth-move prefix threw at action{prefixAction}.", exception);
                }

            JsonElement prefix = frontier.GetProperty("state");
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(prefix.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(prefix.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != prefix.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty eighth-move source differs after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()}.");

            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] beforeData = session.World.Player.Data.AsSpan(0, 0x6000).ToArray();
            int messageStart = prefix.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result;
            try { result = session.Move(action.GetProperty("action").GetUInt16()); }
            catch (Exception exception)
            {
                throw new InvalidDataException($"C2 level-twenty eighth action {action.GetProperty("action").GetUInt16()} after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()} threw during replay.", exception);
            }
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            string dataDifferenceDetail = dataDifference < 0 ? "none" :
                $"{dataDifference:x4} actual={session.World.Player.Data[dataDifference]:x2} expected={expectedData[dataDifference]:x2}";
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty eighth action {action.GetProperty("action").GetUInt16()} after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', data={dataDifferenceDetail}, heap={actualHeap}/{expectedHeap}.");
        }
        Console.WriteLine("PASS C2 level-twenty eighth movement: all ninety-six native actions match from twelve successful seventh-action frontiers.");
    }

    static void VerifyLevelTwentyNinthMoveFrontiers(NeImage image, JsonElement source)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-ninth-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "937614e381d61fcd29d37fb7d274368bd59ee1e8d1edcc9aa860681a2c62c021")
            throw new InvalidDataException("C2 level-twenty ninth-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("eighthMoveFixtureSha256").GetString() !=
                "5934a4fec91c3c17019c897c9ae2192e93ee15bffc66d3c676a261043aeca6c5" ||
            root.GetProperty("frontiers").GetArrayLength() != 21)
            throw new InvalidDataException("C2 level-twenty ninth-move fixture targets another source or is incomplete.");

        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement action in frontier.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            foreach (ushort prefixAction in new ushort[] { 1, 1, 1,
                         frontier.GetProperty("fourthAction").GetUInt16(),
                         frontier.GetProperty("fifthAction").GetUInt16(),
                         frontier.GetProperty("sixthAction").GetUInt16(),
                         frontier.GetProperty("seventhAction").GetUInt16(),
                         frontier.GetProperty("eighthAction").GetUInt16() })
                try
                {
                    if (!session.Move(prefixAction).Moved)
                        throw new InvalidDataException($"C2 level-twenty ninth-move prefix failed at action{prefixAction}.");
                }
                catch (Exception exception)
                {
                    throw new InvalidDataException($"C2 level-twenty ninth-move prefix threw at action{prefixAction}.", exception);
                }

            JsonElement prefix = frontier.GetProperty("state");
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(prefix.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(prefix.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != prefix.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty ninth-move source differs after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()}.");

            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] beforeData = session.World.Player.Data.AsSpan(0, 0x6000).ToArray();
            int messageStart = prefix.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result;
            try { result = session.Move(action.GetProperty("action").GetUInt16()); }
            catch (Exception exception)
            {
                throw new InvalidDataException($"C2 level-twenty ninth action {action.GetProperty("action").GetUInt16()} after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()} threw during replay.", exception);
            }
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            string dataDifferenceDetail = dataDifference < 0 ? "none" :
                $"{dataDifference:x4} actual={session.World.Player.Data[dataDifference]:x2} expected={expectedData[dataDifference]:x2}";
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty ninth action {action.GetProperty("action").GetUInt16()} after actions {frontier.GetProperty("fourthAction").GetUInt16()}/{frontier.GetProperty("fifthAction").GetUInt16()}/{frontier.GetProperty("sixthAction").GetUInt16()} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', data={dataDifferenceDetail}, heap={actualHeap}/{expectedHeap}.");
        }
        Console.WriteLine("PASS C2 level-twenty ninth movement: all one hundred sixty-eight native actions match from twenty-one successful eighth-action frontiers.");
    }

    static void VerifyLevelTwentyTenthMoveFrontiers(NeImage image, JsonElement source)
        => VerifyLevelTwentyCapturedMoveFrontiers(image, source, move: 10);

    static void VerifyLevelTwentyEleventhMoveFrontiers(NeImage image, JsonElement source)
        => VerifyLevelTwentyCapturedMoveFrontiers(image, source, move: 11);

    static void VerifyLevelTwentyTwelfthMoveFrontiers(NeImage image, JsonElement source)
        => VerifyLevelTwentyCapturedMoveFrontiers(image, source, move: 12);

    static void VerifyLevelTwentyCapturedMoveFrontiers(NeImage image, JsonElement source, int move)
    {
        string moveName = move switch { 10 => "tenth", 11 => "eleventh", 12 => "twelfth", _ => throw new ArgumentOutOfRangeException(nameof(move)) };
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            $"CastleOfTheWinds/evidence/ghidra/episode-2-level-twenty-{moveName}-moves-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            move switch
            {
                10 => "dab7be1c85aa764cc44e7878d12d2411938950dadbf55b5aae2ef1bbbe4cb788",
                11 => "f523c3462000688aac6f6a75ebc5a155fe708058a56797aaac5b9332d59faad2",
                _ => "459b436f5e30886615ec7d2efe38662d07239f561243798f5656c770ce0664b7"
            })
            throw new InvalidDataException($"C2 level-twenty {moveName}-move fixture bytes changed.");
        using var stream = new MemoryStream(bytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        string parentHashName = move switch { 10 => "ninthMoveFixtureSha256", 11 => "tenthMoveFixtureSha256", _ => "eleventhMoveFixtureSha256" };
        string parentHash = move switch
        {
            10 => "937614e381d61fcd29d37fb7d274368bd59ee1e8d1edcc9aa860681a2c62c021",
            11 => "dab7be1c85aa764cc44e7878d12d2411938950dadbf55b5aae2ef1bbbe4cb788",
            _ => "f523c3462000688aac6f6a75ebc5a155fe708058a56797aaac5b9332d59faad2"
        };
        int frontierCount = move switch { 10 => 40, 11 => 96, _ => 260 };
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty(parentHashName).GetString() != parentHash ||
            root.GetProperty("frontiers").GetArrayLength() != frontierCount)
            throw new InvalidDataException($"C2 level-twenty {moveName}-move fixture targets another source or is incomplete.");

        foreach (JsonElement frontier in root.GetProperty("frontiers").EnumerateArray())
        foreach (JsonElement action in frontier.GetProperty("actions").EnumerateArray())
        {
            var session = CreateSession(image, source);
            IEnumerable<ushort> prefixActions = new ushort[] { 1, 1, 1,
                         frontier.GetProperty("fourthAction").GetUInt16(),
                         frontier.GetProperty("fifthAction").GetUInt16(),
                         frontier.GetProperty("sixthAction").GetUInt16(),
                         frontier.GetProperty("seventhAction").GetUInt16(),
                         frontier.GetProperty("eighthAction").GetUInt16(),
                         frontier.GetProperty("ninthAction").GetUInt16() };
            if (move >= 11) prefixActions = prefixActions.Append(frontier.GetProperty("tenthAction").GetUInt16());
            if (move >= 12) prefixActions = prefixActions.Append(frontier.GetProperty("eleventhAction").GetUInt16());
            foreach (ushort prefixAction in prefixActions)
                try
                {
                    if (!session.Move(prefixAction).Moved)
                    throw new InvalidDataException($"C2 level-twenty captured-move prefix failed at action{prefixAction}.");
                }
                catch (Exception exception)
                {
                    throw new InvalidDataException($"C2 level-twenty captured-move prefix threw at action{prefixAction}.", exception);
                }

            JsonElement prefix = frontier.GetProperty("state");
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                    Convert.FromHexString(prefix.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
                SessionHeapHash(session.World) != HeapHash(prefix.GetProperty("allocations")) ||
                session.GeneratedFloorNextHandle != prefix.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty captured-move source differs at the native frontier.");

            JsonElement expected = action.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            byte[] beforeData = session.World.Player.Data.AsSpan(0, 0x6000).ToArray();
            int messageStart = prefix.GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult result;
            try { result = session.Move(action.GetProperty("action").GetUInt16()); }
            catch (Exception exception)
            {
                throw new InvalidDataException($"C2 level-twenty captured action {action.GetProperty("action").GetUInt16()} threw during replay.", exception);
            }
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Skip(messageStart).Select(call => call[1].GetString()).Where(value => value is not null));
            string actualHeap = SessionHeapHash(session.World);
            string expectedHeap = HeapHash(expected.GetProperty("allocations"));
            int dataDifference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            string dataDifferenceDetail = dataDifference < 0 ? "none" :
                $"{dataDifference:x4} actual={session.World.Player.Data[dataDifference]:x2} expected={expectedData[dataDifference]:x2}";
            if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000 ||
                result.Moved != expectedMoved || (result.Message ?? "") != expectedMessage ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                actualHeap != expectedHeap ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-twenty captured action {action.GetProperty("action").GetUInt16()} differs: moved={result.Moved}/{expectedMoved}, message='{result.Message}'/'{expectedMessage}', data={dataDifferenceDetail}, heap={actualHeap}/{expectedHeap}.");
        }
        Console.WriteLine($"PASS C2 level-twenty {moveName} movement: all {frontierCount * 8} native actions match.");
    }

    static void VerifyLevelTwentyHornedDevilBump(NeImage image, JsonElement source, JsonElement action)
    {
        var session = CreateSession(image, source);
        EpisodeTwoMoveResult first = session.Move(1);
        JsonElement expectedFirst = action.GetProperty("firstState");
        if (!first.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(
                Convert.FromHexString(expectedFirst.GetProperty("dataSegment").GetString()!).AsSpan(0, 0x6000)) ||
            SessionHeapHash(session.World) != HeapHash(expectedFirst.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != expectedFirst.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 Horned Devil bump source differs from the captured first action1 result.");

        EpisodeTwoMoveResult result = session.Move(5);
        JsonElement expected = action.GetProperty("state");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        int difference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = SessionRecords(session.World);
        string recordDetails = string.Join(";", expectedRecords.Keys.Union(actualRecords.Keys).Order()
            .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !actualRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                !expectedRecord.AsSpan().SequenceEqual(actualRecord))
            .Select(handle => $"{handle:x4}:{(actualRecords.TryGetValue(handle, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}/{(expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ? Convert.ToHexString(expectedRecord) : "missing")}"));
        string message = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Skip(expectedFirst.GetProperty("statusCalls").GetArrayLength())
            .Select(call => call[1].GetString()).Where(value => value is not null));
        if (result.Moved || (result.Message ?? "") != message || difference >= 0 ||
            SessionHeapHash(session.World) != HeapHash(expected.GetProperty("allocations")) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-twenty Horned Devil bump differs: moved={result.Moved}, message='{result.Message}'/'{message}', data offset={difference:x4}, heap={SessionHeapHash(session.World)}/{HeapHash(expected.GetProperty("allocations"))}, records={recordDetails}, allocator={session.GeneratedFloorNextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}.");
    }

    static EpisodeTwoStartSession CreateSession(NeImage image, JsonElement start)
    {
        byte[] data = Convert.FromHexString(start.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadRecords(start.GetProperty("allocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, generatedFloorNextHandle: start.GetProperty("nextHandle").GetUInt16());
    }

    static void VerifyContinuation(EpisodeTwoStartSession session, JsonElement action)
    {
        EpisodeTwoMoveResult result;
        try { result = session.Move(action.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException exception)
        {
            string dataHash = Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000)));
            throw new InvalidDataException($"C2 level-nineteen eighth-action source differs (data={dataHash}, heap={SessionHeapHash(session.World)}, next={session.GeneratedFloorNextHandle:X4}).", exception);
        }
        JsonElement expected = action.GetProperty("state");
        string message = string.Join("\n", action.GetProperty("statusDelta").EnumerateArray()
            .Select(call => call[1].GetString()).Where(value => value is not null));
        bool dataMatches = Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0, 0x6000))) ==
            expected.GetProperty("dataSha256").GetString();
        bool recordsMatch = SessionHeapHash(session.World) == expected.GetProperty("heapSha256").GetString();
        if (action.GetProperty("minimumStackPointer").GetInt32() < 0x6000)
            throw new InvalidDataException("C2 level-nineteen native stack overlaps gameplay state.");
        if (result.Moved != (action.GetProperty("nativeReturn").GetInt32() != 0) ||
            (result.Message ?? "") != message || !dataMatches || !recordsMatch ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-nineteen eighth action {action.GetProperty("action").GetUInt16()} differs: moved {result.Moved}/{action.GetProperty("nativeReturn").GetInt32() != 0}, message '{result.Message}'/'{message}', state={dataMatches}, heap={recordsMatch}, allocator={session.GeneratedFloorNextHandle:X4}/{expected.GetProperty("nextHandle").GetUInt16():X4}.");
    }

    static Dictionary<ushort, byte[]> ReadRecords(JsonElement entries) => entries.EnumerateArray()
        .ToDictionary(entry => entry.GetProperty("handle").GetUInt16(),
            entry => Convert.FromHexString(entry.GetProperty("hex").GetString()!));


    static string HeapHash(JsonElement entries)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[4];
        foreach (JsonElement entry in entries.EnumerateArray().OrderBy(item => item.GetProperty("handle").GetUInt16()))
        {
            ushort handle = entry.GetProperty("handle").GetUInt16();
            byte[] record = Convert.FromHexString(entry.GetProperty("hex").GetString()!);
            BinaryPrimitives.WriteUInt16LittleEndian(header, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)record.Length));
            hash.AppendData(header);
            hash.AppendData(record);
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    static string SessionHeapHash(RecoveredEpisodeTwoStartWorld world)
    {
        var records = SessionRecords(world);
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[4];
        foreach ((ushort handle, byte[] record) in records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)record.Length));
            hash.AppendData(header); hash.AppendData(record);
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    static Dictionary<ushort, byte[]> SessionRecords(RecoveredEpisodeTwoStartWorld world)
    {
        var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach ((byte index, ushort handle) in world.ObjectHandles) records[handle] = world.MapObjects[index];
        return records;
    }

    static int FirstDifference(ReadOnlySpan<byte> actual, ReadOnlySpan<byte> expected, int length)
    {
        for (int index = 0; index < length; index++) if (actual[index] != expected[index]) return index;
        return -1;
    }
}
