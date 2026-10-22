using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoPlayerMovementSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "bc0a57d7ecca5eac44d1f970653d05caa86eb0bc4d10a49720173e4c20d4c4bc";
    const string TransitionResultHash = "dd42eb5db63130926ce8abf6167e67742fcfd149299631277f3d20bdaa50b812";
    const string LevelOneMovementResultHash = "e3d06bd57022998aa7a83aa0a552c3fb5b03fc30ddee28f3ed6bd8ba65883e48";
    const string LevelOneReturnResultHash = "475ba2242f520364f15b136f47b6d7f7ae25455145d4708071e586db52b62ec5";
    const string LevelOneRepeatDescentResultHash = "6cf5272a6223f70df7b54cb6bb1c06aac023413c857e42899d3426852f9057e1";
    const string LevelOneSecondReturnResultHash = "d47413e18caa3d2e9717c82e630d86717e161b3955c9e62a764bd5ee3346fe13";
    const string LevelOneNextDescentApproachResultHash = "a42765bca4f027a2867cf9e9236eedc0ac1a3497bc64df000b946253f773d5bb";
    const string LevelOneThirdDescentResultHash = "050f691cb1aa059e9d1e7c599a6fdb164bc2aa50167fd0363465274b91194017";
    const string LevelOneThirdReturnResultHash = "17abb721282744bb969b30e98f29b449b235f79d5ab94a6334c2b507785b315e";
    const string LevelOneFourthDescentResultHash = "0a45ad0532e1e129b41aaf10892d46731ba33e3a23dc2793b0bbcf49e2f78f06";
    const string LevelOneFourthReturnResultHash = "e607d2bdec5cb2caa6b91e64e4663b4b848a3eb1acba564e949fe2276d5860df";
    const string LevelTwoEntryResultHash = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11";
    const string LevelTwoMovementResultHash = "6ad46f707b20d22c8c24956760a7a8de6f287f80662caedc5a0e2b94047e9f9c";
    const string LevelTwoEastRoomResultHash = "03c86745c9da7ac3d24fb6f90a68c93a216ef68cb70c5f84f4df77d359d5b5d1";
    const string LevelTwoCreeperHitSeedOneSetupHash = "930a7a8137d827c53958c041dc2f2391dc0af9766fecc897c8b9c8fc195e1418";
    const string LevelTwoCreeperHitSeedOneResultHash = "393e9f68e9a64606136af6b37af6122c0a32b47f9247cc59cef217bf0477a14c";
    const string LevelTwoWestNorthResultHash = "657315d90c29f255bd559ccd16107b274a46564a8b15e0b6458ebac069ee087c";
    const string LevelTwoWestOgreResultHash = "658a0e69ec0cc2886bac1dbca6dcfc35b369b28de17de0bdaa538f2ca6af1c4e";
    const string LevelTwoSceneResultHash = "bb922cce9e082c08c9d512b1ad3f4d34e8716419187634d3965a5deba5c92617";
    const string LevelTwoWakeResultHash = "94ce6e3e2262a95a23edb7af73f280c92111fd89b741f28ffd1f4e78cb5180d9";
    const string LevelTwoAttackResultHash = "e00d13e6f21c98dc08cb0d20bd2bf4e5bf9cafc6b23de4ad121b78a3fb59ed42";
    const string LevelTwoPlayerMeleeCasesHash = "2d84dd060ec6009c13ab2909f8d6bf5cdf23c3d7370d89a130a850202ee54247";
    const string LevelTwoPlayerMeleeMissCasesHash = "aaddbab579bd70496b18061be7bd5d8e5371aeb27b1ded4a8b45c08d3c79d550";
    const string LevelTwoPlayerMeleeFollowupResultHash = "6e41970c1b031d64c5919f1eafb8cef09309b9f457e151ef714830e458075ad1";
    const string LevelTwoPlayerMeleeWestwardResultHash = "11b5ba200b02eb18cadb8aefb2ac57bf791ae8fd7a24da0de5b4b1b12ecea370";
    const string LevelTwoPlayerMeleeWestwardApproachResultHash = "7754e879607f98c9268c76083c999e4643f70895f94ac372651f9d6bc303143c";
    const string LevelTwoPlayerMeleeWestwardCombatResultHash = "b19fa422f4e8b37960f3031944ebed8d841823ba0ef99daeb70888161881847f";
    const string LevelTwoPlayerMeleeWestwardRepeatResultHash = "64db9bcd4be0dc1cf3061147ab2a25bd47310a0b4ec0ef71ee61af8c2a7cfe76";
    const string LevelTwoPlayerMeleeWestwardDueResultHash = "af963a3eb869b44275629354cb59b90fb1e53d5863ad91c524e50856fd0240d2";
    const string LevelTwoPlayerMeleeWestwardNextResultHash = "a365c4fb9ae0811e77b1acdd3b96f768f31a5faa84759e037b0ef18027e2b980";
    const string LevelTwoPlayerMeleeWestwardLethalResultHash = "e2fbbb29b893f923a60e1cb057f465ab5fba9e0c0e2b1336b9f3e9f6d3abc191";
    static readonly (string Name, int Offset, int Length)[] Ranges = [
        ("eventCursor", 0x023A, 2), ("focusAndHistory", 0x4E22, 4), ("storyHistory", 0x4E34, 8),
        ("clock", 0x3D0A, 4), ("calendar", 0x4D58, 8),
        ("viewX", 0x3D92, 2), ("viewY", 0x4CEE, 2), ("viewRight", 0x4EE4, 2),
        ("viewBottom", 0x3D06, 2), ("schedulerList", 0x4FD2, 2), ("mode", 0x4FCE, 2),
        ("random", 0x4EB2, 4), ("objectHandles", 0x4A66, 512),
    ];
    static readonly (string Name, int Offset, int Length)[] CalendarEffectRanges = [
        ("healthAndMana", 0x4E02, 8), ("hourListA", 0x040C, 2), ("hourListB", 0x040E, 2),
        ("dayListA", 0x4DEC, 2), ("dayListB", 0x4F1E, 2),
        ("dayListC", 0x425A, 2), ("dayListD", 0x4EE6, 2), ("levelOneSpawnLimit", 0x3DBC, 2),
    ];

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash, "Episode Two movement fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-player-movement-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("movementActions").GetArrayLength() == 24 && root.GetProperty("blockedActions").GetArrayLength() == 1 &&
                root.GetProperty("storyEvent").GetProperty("action").GetUInt16() == 8,
            "Episode Two native movement fixture identity or case count changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two movement instruction slice {slice.Name} changed.");
        }

        var session = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        RecoveredEpisodeTwoStartWorld actual = session.World;
        var snapshot = session.Snapshot();
        Require(snapshot.Level == 0 && snapshot.Width == 48 && snapshot.Height == 48 && snapshot.Objects.Length == 33 &&
                snapshot.Attributes.AsSpan().SequenceEqual(new byte[] { 45, 45, 45, 45, 45, 45, 45, 45 }) &&
                snapshot.Map.AsSpan().SequenceEqual(actual.Player.Data.AsSpan(0x0CF2, 0x3000)),
            "Episode Two session snapshot differs from the recovered native start world.");
        var initialScene = session.Scene();
        Require(initialScene.Scene.Width == 48 && initialScene.Scene.Height == 48 && initialScene.Scene.Cells.Count == 48 * 48 &&
                initialScene.Scene.Objects.Count == 33 && initialScene.Operations.Count == 1341 &&
                initialScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 && draw.X == snapshot.X * 32 && draw.Y == snapshot.Y * 32),
            "Episode Two native level-zero scene fixture or player overlay changed.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> word = stackalloc byte[2];
        JsonElement nativeActions = root.GetProperty("movementActions");
        foreach (JsonElement expected in nativeActions.EnumerateArray())
        {
            ushort action = expected.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult result = session.Move(action);
            Require(result.Moved, $"C2 action {action} did not move on native floor.");
            Require(result.State.X == actual.Player.Data[0x4E23] && result.State.Y == actual.Player.Data[0x4E22] &&
                    result.State.Clock == BinaryPrimitives.ReadUInt32LittleEndian(actual.Player.Data.AsSpan(0x3D0A)) &&
                    result.State.Map.AsSpan().SequenceEqual(actual.Player.Data.AsSpan(0x0CF2, 0x3000)),
                $"C2 action {action} returned a session snapshot that differs from the native state.");
            var movedScene = session.Scene();
            Require(movedScene.Operations.Count == initialScene.Operations.Count &&
                    movedScene.Operations.Count(draw => draw.Kind == 2 && draw.ResourceId == 0x143) == 1 &&
                    movedScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                        draw.X == result.State.X * 32 && draw.Y == result.State.Y * 32),
                $"C2 action {action} did not move the native player overlay in the level-zero scene.");
            BinaryPrimitives.WriteUInt16LittleEndian(word, action); digest.AppendData(word);
            CompareState(actual.Player.Data, expected.GetProperty("state"), digest);
            byte[] mapHash = SHA256.HashData(actual.Player.Data.AsSpan(0x0CF2, 0x3000));
            Require(Convert.ToHexStringLower(mapHash) == expected.GetProperty("mapSha256").GetString() &&
                    Convert.ToHexStringLower(mapHash) == root.GetProperty("mapSha256").GetString(),
                $"C2 action {action} changed the native start map.");
            JsonElement calls = expected.GetProperty("userCalls");
            Require(calls.GetArrayLength() == 2 && calls[0].GetProperty("name").GetString() == "SETRECT" &&
                    calls[1].GetProperty("name").GetString() == "INVALIDATERECT", "C2 movement presentation calls changed.");
            using var encoded = new MemoryStream();
            using (var writer = new Utf8JsonWriter(encoded)) calls.WriteTo(writer);
            digest.AppendData(encoded.GetBuffer().AsSpan(0, (int)encoded.Length));
            digest.AppendData(mapHash);
        }
        Require(actual.Player.Data[0x4D5B] == 1 && actual.Player.Data[0x4D5C] == 0 &&
                actual.Player.Data[0x4D5D] == 0 && actual.Player.Data[0x4D5E] == 0,
            "C2 first 12-hour calendar carry differs from the native day rollover.");

        var blockedSession = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        RecoveredEpisodeTwoStartWorld blocked = blockedSession.World;
        byte[] beforeBlock = blocked.Player.Data.ToArray();
        JsonElement blockedCase = root.GetProperty("blockedActions")[0];
        EpisodeTwoMoveResult blockedResult = blockedSession.Move(6);
        Require(blockedCase.GetProperty("action").GetUInt16() == 6 &&
                !blockedResult.Moved && blockedResult.State.Map.AsSpan().SequenceEqual(beforeBlock.AsSpan(0x0CF2, 0x3000)) &&
                blocked.Player.Data.AsSpan().SequenceEqual(beforeBlock), "C2 blocked action6 changed native state.");
        BinaryPrimitives.WriteUInt16LittleEndian(word, 6); digest.AppendData(word);
        CompareState(blocked.Player.Data, blockedCase.GetProperty("state"), digest);
        byte[] blockedMapHash = SHA256.HashData(blocked.Player.Data.AsSpan(0x0CF2, 0x3000));
        Require(Convert.ToHexStringLower(blockedMapHash) == blockedCase.GetProperty("mapSha256").GetString(), "C2 blocked action6 changed the map.");
        digest.AppendData(blockedMapHash);

        JsonElement storyEvent = root.GetProperty("storyEvent");
        var eventSession = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        RecoveredEpisodeTwoStartWorld eventTile = eventSession.World;
        CompareHandlerData(eventTile.Player.Data, storyEvent.GetProperty("handlerDataBefore"));
        CompareHandlerData(eventTile.Player.Data, storyEvent.GetProperty("handlerDataAtEntry"));
        EpisodeTwoMoveResult storyResult = eventSession.Move(8);
        EpisodeTwoStoryView story = storyResult.State.Story ?? throw new InvalidDataException("C2 keep event opened no story page.");
        Require(storyResult.Moved && story.Page == 2 && story.HasNext && storyResult.State.X == 27 && storyResult.State.Y == 22 &&
                story.Text == storyEvent.GetProperty("pageText").GetString() &&
                Convert.ToHexStringLower(SHA256.HashData(Encoding.Latin1.GetBytes(story.Text))) == storyEvent.GetProperty("pageTextSha256").GetString(),
            "C2 action8 did not move onto the native keep event and open its captured page2.");
        CompareState(eventTile.Player.Data, storyEvent.GetProperty("state"), digest);
        CompareHandlerData(eventTile.Player.Data, storyEvent.GetProperty("handlerDataAfter"));
        Require(Convert.ToHexStringLower(SHA256.HashData(eventTile.Player.Data.AsSpan(0x0CF2, 0x3000))) ==
                storyEvent.GetProperty("mapSha256").GetString(), "C2 keep story event changed the native start map.");
        JsonElement eventUserCalls = storyEvent.GetProperty("userCalls");
        Require(eventUserCalls.GetArrayLength() == 3 && eventUserCalls[0].GetProperty("name").GetString() == "SETRECT" &&
                eventUserCalls[1].GetProperty("name").GetString() == "INVALIDATERECT" && eventUserCalls[2].GetProperty("name").GetString() == "UPDATEWINDOW",
            "C2 keep story movement presentation calls changed.");
        JsonElement pageCalls = storyEvent.GetProperty("pageCalls");
        string[] expectedPageCalls = ["FINDRESOURCE", "LOADRESOURCE", "LOCKRESOURCE", "GETDC", "GLOBALUNLOCK", "CREATEWINDOW", "ENABLEWINDOW"];
        Require(pageCalls.GetArrayLength() == expectedPageCalls.Length && pageCalls.EnumerateArray().Select(call => call.GetProperty("name").GetString()).SequenceEqual(expectedPageCalls) &&
                pageCalls[0].GetProperty("arguments").EnumerateArray().Select(argument => argument.GetUInt16()).SequenceEqual(new ushort[] { 260, 0, 2, 0, 0 }),
            "C2 keep story page resource or window calls changed.");
        AppendJson(digest, storyEvent.GetProperty("handlerDataBefore"));
        AppendJson(digest, storyEvent.GetProperty("handlerDataAtEntry"));
        AppendJson(digest, storyEvent.GetProperty("handlerDataAfter"));
        foreach (JsonProperty resource in root.GetProperty("storyResources").EnumerateObject())
        {
            ushort page = ushort.Parse(resource.Name);
            var matches = image.Resources.Where(item => item.Type == "custom-260" && item.Name == page.ToString()).ToArray();
            Require(matches.Length == 1, $"C2 page{page} resource lookup changed.");
            byte[] bytes = image.Data(matches[0]);
            Require(bytes.Length == resource.Value.GetProperty("length").GetInt32() &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes)) == resource.Value.GetProperty("sha256").GetString(),
                $"C2 page{page} original text resource changed.");
        }
        AppendJson(digest, storyEvent.GetProperty("userCalls"));
        AppendJson(digest, pageCalls);
        digest.AppendData(Encoding.Latin1.GetBytes(story.Text));
        digest.AppendData(Convert.FromHexString(storyEvent.GetProperty("mapSha256").GetString()!));

        byte[] beforePendingMove = eventTile.Player.Data.ToArray();
        Reject(() => eventSession.Move(1));
        Require(eventTile.Player.Data.AsSpan().SequenceEqual(beforePendingMove), "C2 movement changed while its native story window was open.");
        EpisodeTwoSessionSnapshot page3 = eventSession.AdvanceStory();
        EpisodeTwoStoryView page3Story = page3.Story ?? throw new InvalidDataException("C2 keep story did not advance to page3.");
        Require(page3Story.Page == 3 && !page3Story.HasNext && page3Story.Text.StartsWith("The shade of King Lifthransir speaks to you:", StringComparison.Ordinal),
            "C2 keep story did not advance to native custom page3.");
        Require(eventSession.AdvanceStory().Story is null, "C2 keep story did not close after its final native page.");

        var allocations = actual.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(actual.ObjectHandles.Select(item => (Handle: item.Value, Record: actual.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement nativeAllocations = root.GetProperty("allocations");
        Require(allocations.Length == nativeAllocations.GetArrayLength(), "C2 movement allocation count changed.");
        for (int i = 0; i < allocations.Length; i++)
        {
            (ushort handle, byte[] record) = allocations[i];
            JsonElement expected = nativeAllocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() && record.Length == expected.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 movement changed native allocation {handle:x4}.");
            BinaryPrimitives.WriteUInt16LittleEndian(word, handle); digest.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)record.Length); digest.AppendData(word); digest.AppendData(record);
        }
        var eventAllocations = eventTile.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(eventTile.ObjectHandles.Select(item => (Handle: item.Value, Record: eventTile.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement nativeEventAllocations = storyEvent.GetProperty("allocations");
        Require(eventAllocations.Length == nativeEventAllocations.GetArrayLength(), "C2 keep story event allocation count changed.");
        for (int i = 0; i < eventAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = eventAllocations[i]; JsonElement expected = nativeEventAllocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() && record.Length == expected.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 keep story event changed native allocation {handle:x4}.");
        }
        string actualDigest = Convert.ToHexStringLower(digest.GetHashAndReset());
        Require(actualDigest == ResultHash, $"Episode Two movement digest {actualDigest} differs from native state and call traces.");
        RunLevelTransitionFixture(image);
        RunLevelTwoEntryFixture(image);
        RunLevelTwoEncounterFixture(image);

        var laterCalendar = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        laterCalendar.World.Player.Data[0x4D5B] = 9;
        laterCalendar.World.Player.Data[0x4D5C] = 11;
        laterCalendar.World.Player.Data[0x4D5D] = 2;
        laterCalendar.World.Player.Data[0x4D5E] = 5;
        byte[] beforeLaterCalendar = laterCalendar.World.Player.Data.ToArray();
        try
        {
            laterCalendar.Move(1);
            throw new InvalidDataException("Unrecovered C2 calendar-month rollover was accepted.");
        }
        catch (NotSupportedException ex) when (ex.Message == "C2 movement into a later calendar month is not recovered.") { }
        Require(laterCalendar.World.Player.Data.AsSpan().SequenceEqual(beforeLaterCalendar),
            "C2 movement into a later calendar month changed state before refusal.");
        Console.WriteLine("PASS Episode Two movement and connector route: fresh mode0 enters native level1, traverses the captured north corridor and blocks at its native wall; mode1 cache transition and other object events refuse.");
    }

    static void RunLevelTransitionFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level-transition-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        ushort[] approachActions = [1, 1, 1, 1, 1, 1, 1, 8, 7, 7, 8, 8, 8, 8, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1];
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash && root.GetProperty("mode").GetUInt16() == 0 &&
                root.GetProperty("resultSha256").GetString() == TransitionResultHash &&
                root.GetProperty("approachActions").GetArrayLength() == approachActions.Length && root.GetProperty("connectorAction").GetUInt16() == 1,
            "Episode Two native level-transition fixture identity or route changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two transition instruction slice {slice.Name} changed.");
        }

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var session = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        Span<byte> actionBytes = stackalloc byte[2];
        for (int i = 0; i < approachActions.Length; i++)
        {
            JsonElement expected = root.GetProperty("approachActions")[i];
            ushort action = expected.GetProperty("action").GetUInt16();
            Require(action == approachActions[i], $"Episode Two native connector route action {i} changed.");
            BinaryPrimitives.WriteUInt16LittleEndian(actionBytes, action);
            digest.AppendData(actionBytes);
            EpisodeTwoMoveResult moved = session.Move(action);
            Require(moved.Moved, $"C2 connector approach action {action} did not move on the native floor.");
            JsonElement expectedState = expected.GetProperty("state");
            foreach ((string name, int offset, int length) in Ranges)
            {
                byte[] native = Convert.FromHexString(expectedState.GetProperty(name).GetString()!);
                digest.AppendData(native);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(session.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                        $"C2 connector approach action {action} changed native {name}.");
            }
            byte[] mapHash = SHA256.HashData(session.World.Player.Data.AsSpan(0x0CF2, 0x3000));
            Require(Convert.ToHexStringLower(mapHash) == expected.GetProperty("mapSha256").GetString() &&
                    Convert.ToHexStringLower(mapHash) == root.GetProperty("approachActions")[0].GetProperty("mapSha256").GetString(),
                $"C2 connector approach action {action} changed the level-zero map.");
            AppendJson(digest, expected.GetProperty("userCalls"));
            digest.AppendData(Convert.FromHexString(expected.GetProperty("mapSha256").GetString()!));
        }

        byte[] managedData = session.World.Player.Data;
        Require(managedData[0x4E23] == 20 && managedData[0x4E22] == 1,
            "C2 managed connector approach did not reach the native adjacent cell (20,1).");
        Require(managedData[0x0CF2 + 20 * 3 + 2] == 29,
            "C2 managed connector approach did not reach object29.");
        JsonElement state = root.GetProperty("state");
        foreach ((string name, int offset, int length) in Ranges)
            digest.AppendData(Convert.FromHexString(state.GetProperty(name).GetString()!));
        foreach ((string name, int offset, int length) in new[]
                 { ("level", 0x0096, 2), ("levelDimensions", 0x0388, 4), ("levelTable", 0x3D96, 0x3F0) })
            digest.AppendData(Convert.FromHexString(state.GetProperty(name).GetString()!));

        byte[] nativeMap = Convert.FromHexString(root.GetProperty("map").GetString()!);
        Require(nativeMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(nativeMap)) == root.GetProperty("mapSha256").GetString() &&
                state.GetProperty("level").GetString() == "0100" && state.GetProperty("levelDimensions").GetString() == "28004000" &&
                state.GetProperty("focusAndHistory").GetString() == "27330014" && state.GetProperty("mode").GetString() == "0000",
            "Episode Two native connector did not enter fresh mode0 level1 at (51,39).");
        byte[] nativeBefore = Convert.FromHexString(root.GetProperty("preTransitionData").GetString()!);
        byte[] nativeAfter = Convert.FromHexString(root.GetProperty("dataSegment").GetString()!);
        Require(nativeBefore.Length == 0x10000 && nativeAfter.Length == 0x10000 &&
                Convert.ToHexStringLower(SHA256.HashData(nativeBefore)) == root.GetProperty("preTransitionDataSha256").GetString() &&
                Convert.ToHexStringLower(SHA256.HashData(nativeAfter)) == root.GetProperty("dataSegmentSha256").GetString(),
            "Episode Two native transition data-segment snapshot changed.");
        foreach ((string name, int offset, int length) in Ranges)
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(managedData.AsSpan(offset, length).SequenceEqual(nativeBefore.AsSpan(offset, length)),
                    $"C2 managed connector input differs from native pre-transition {name}.");
        Require(managedData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeBefore.AsSpan(0x0CF2, 0x3000)),
            "C2 managed connector input map differs from the native pre-transition map.");
        digest.AppendData(nativeMap);
        JsonElement calls = root.GetProperty("userCalls");
        string[] expectedCalls = ["SETSCROLLPOS", "SETRECT", "INVALIDATERECT", "UPDATEWINDOW", "SETSCROLLRANGE", "SETSCROLLRANGE", "INVALIDATERECT"];
        Require(calls.EnumerateArray().Select(call => call.GetProperty("name").GetString()).SequenceEqual(expectedCalls),
            "Episode Two native connector presentation calls changed.");
        AppendJson(digest, calls);

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        for (int y = 0; y < area.Height; y++)
        for (int x = 0; x < area.Width; x++)
        {
            int cell = (y * 64 + x) * 3;
            Require(nativeMap[cell] == area.Map[cell] && nativeMap[cell + 1] == area.Map[cell + 1],
                $"Native C2 level1 transition terrain differs from the fixed constructor at ({x},{y}).");
        }
        byte[] nativeHandles = Convert.FromHexString(state.GetProperty("objectHandles").GetString()!);
        JsonElement allocations = root.GetProperty("allocations");
        Require(allocations.GetArrayLength() == 43, "C2 connector transition heap record count changed.");
        for (int i = 0; i < area.Objects.Length; i++)
        {
            SceneObject item = area.Objects[i];
            int cell = (item.Position.Y * 64 + item.Position.X) * 3;
            ushort handle = checked((ushort)(0x6052 + i * 2));
            JsonElement allocation = allocations.EnumerateArray().Single(value => value.GetProperty("handle").GetUInt16() == handle);
            Require(nativeMap[cell + 2] == 34 + i &&
                    BinaryPrimitives.ReadUInt16LittleEndian(nativeHandles.AsSpan((34 + i) * 2)) == handle &&
                    Convert.FromHexString(allocation.GetProperty("hex").GetString()!).AsSpan().SequenceEqual(item.State.ToArray()),
                $"C2 level1 fixed object {i + 1} was not registered at its native transition handle.");
        }
        Span<byte> allocationHeader = stackalloc byte[4];
        for (int i = 0; i < allocations.GetArrayLength(); i++)
        {
            JsonElement allocation = allocations[i];
            ushort handle = allocation.GetProperty("handle").GetUInt16();
            byte[] record = Convert.FromHexString(allocation.GetProperty("hex").GetString()!);
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader[2..], allocation.GetProperty("length").GetUInt16());
            digest.AppendData(allocationHeader);
            digest.AppendData(record);
        }
        EpisodeTwoMoveResult entered = session.Move(1);
        RecoveredEpisodeTwoStartWorld transitioned = session.World;
        managedData = transitioned.Player.Data;
        Require(entered.Moved && entered.State.Level == 1 && entered.State.Width == 64 && entered.State.Height == 40 &&
                entered.State.X == 51 && entered.State.Y == 39 && entered.State.Objects.Length == 35 &&
                managedData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeMap),
            "C2 managed connector did not enter the native fixed level1 map and start position.");
        foreach ((string name, int offset, int length) in Ranges)
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(managedData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(state.GetProperty(name).GetString()!)),
                    $"C2 managed level1 transition changed native {name}.");
        foreach ((string name, int offset, int length) in new[]
                 { ("level", 0x0096, 2), ("levelDimensions", 0x0388, 4), ("levelTable", 0x3D96, 0x3F0) })
            Require(managedData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(state.GetProperty(name).GetString()!)),
                $"C2 managed level1 transition changed native {name}.");

        var managedAllocations = transitioned.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(transitioned.ObjectHandles.Select(item => (Handle: item.Value, Record: transitioned.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        Require(managedAllocations.Length == allocations.GetArrayLength(), "C2 managed level1 allocation count differs from native.");
        for (int i = 0; i < managedAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = managedAllocations[i];
            JsonElement expected = allocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() && record.Length == expected.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 managed level1 transition allocation {handle:x4} differs from native.");
        }

        RecoveredSceneGraphics levelOneScene = session.Scene();
        string scenePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level1-scene-oracle.json.gz"));
        using (var sceneFile = File.OpenRead(scenePath))
        using (var sceneGzip = new GZipStream(sceneFile, CompressionMode.Decompress))
        using (JsonDocument sceneFixture = JsonDocument.Parse(sceneGzip))
        {
            JsonElement sceneRoot = sceneFixture.RootElement;
            Require(sceneRoot.GetProperty("transitionResultSha256").GetString() == TransitionResultHash &&
                    sceneRoot.GetProperty("mapSha256").GetString() == root.GetProperty("mapSha256").GetString() &&
                    levelOneScene.Scene.Width == 64 && levelOneScene.Scene.Height == 40 &&
                    levelOneScene.Scene.Objects.Count == sceneRoot.GetProperty("mapObjectCount").GetInt32() &&
                    levelOneScene.Operations.Count == sceneRoot.GetProperty("operationCount").GetInt32() &&
                    levelOneScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 && draw.X == 51 * 32 && draw.Y == 39 * 32),
                "Episode Two native level1 scene fixture or live player overlay changed.");
        }

        var modeOne = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        modeOne.World.Player.Data[0x4E23] = 20;
        modeOne.World.Player.Data[0x4E22] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(modeOne.World.Player.Data.AsSpan(0x4FCE), 1);
        byte[] beforeImportedConnector = modeOne.World.Player.Data.ToArray();
        try
        {
            modeOne.Move(1);
            throw new InvalidDataException("Unrecovered imported mode1 connector transition was accepted.");
        }
        catch (NotSupportedException ex) when (ex.Message == "C2 imported mode1 connector transition requires unrecovered level-cache save/restore.") { }
        Require(modeOne.World.Player.Data.AsSpan().SequenceEqual(beforeImportedConnector),
            "C2 imported mode1 connector refusal changed the world.");

        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == TransitionResultHash,
            "Episode Two native transition digest differs from the captured route, map, calls and heap records.");
        RunLevelOneReturnFixture(image, session);
        RunLevelOneMovementFixture(image, session);
    }

    static void RunLevelOneMovementFixture(NeImage image, EpisodeTwoStartSession session)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level1-movement-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("transitionResultSha256").GetString() == TransitionResultHash &&
                root.GetProperty("resultSha256").GetString() == LevelOneMovementResultHash &&
                root.GetProperty("steps").GetArrayLength() == 10,
            "Episode Two native level1 movement fixture identity or route changed.");

        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] code = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= code.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two level1 movement instruction slice {slice.Name} changed.");
        }

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(TransitionResultHash));
        Span<byte> header = stackalloc byte[3];
        for (int i = 0; i < root.GetProperty("steps").GetArrayLength(); i++)
        {
            JsonElement step = root.GetProperty("steps")[i];
            ushort action = step.GetProperty("action").GetUInt16();
            byte nativeReturn = step.GetProperty("nativeReturn").GetByte();
            Require(action == 1 && nativeReturn == (i < 9 ? 1 : 0), $"C2 native level1 movement result {i} changed.");
            EpisodeTwoMoveResult moved = session.Move(action);
            Require(moved.Moved == (nativeReturn == 1), $"C2 level1 movement result {i} differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(header, action);
            header[2] = nativeReturn;
            digest.AppendData(header);
            foreach ((string name, int offset, int length) in Ranges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(session.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                        $"C2 level1 movement step {i} changed native {name}.");
                digest.AppendData(native);
            }
            AppendJson(digest, step.GetProperty("userCalls"));
            byte[] mapHash = SHA256.HashData(session.World.Player.Data.AsSpan(0x0CF2, 0x3000));
            Require(Convert.ToHexStringLower(mapHash) == step.GetProperty("mapSha256").GetString(),
                $"C2 level1 movement step {i} changed the native map.");
            digest.AppendData(Convert.FromHexString(step.GetProperty("mapSha256").GetString()!));
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == LevelOneMovementResultHash &&
                session.Snapshot().X == 51 && session.Snapshot().Y == 30 && session.World.MapObjects.Count == 35,
            "C2 level1 corridor movement digest or final player state changed.");
        RecoveredSceneGraphics scene = session.Scene();
        Require(scene.Scene.Width == 64 && scene.Scene.Height == 40 &&
                scene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 && draw.X == 51 * 32 && draw.Y == 30 * 32),
            "C2 level1 movement did not update the native-backed player icon.");
    }

    static void RunLevelOneReturnFixture(NeImage image, EpisodeTwoStartSession levelOne)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level1-return-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        ushort[] actions = [1, 5];
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("transitionResultSha256").GetString() == TransitionResultHash &&
                root.GetProperty("resultSha256").GetString() == LevelOneReturnResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(action => action.GetUInt16()).SequenceEqual(actions),
            "Episode Two native level1 return fixture identity or route changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] code = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= code.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two level1 return instruction slice {slice.Name} changed.");
        }

        var branch = new EpisodeTwoStartSession(image, CopyWorld(levelOne.World));
        var ranges = Ranges.Concat(new[] { ("level", 0x0096, 2), ("levelDimensions", 0x0388, 4) }).ToArray();
        for (int i = 0; i < actions.Length; i++)
        {
            JsonElement step = root.GetProperty("steps")[i];
            Require(step.GetProperty("action").GetUInt16() == actions[i] && step.GetProperty("nativeReturn").GetByte() == 1,
                $"C2 native level1 return movement {i} changed.");
            EpisodeTwoMoveResult moved = branch.Move(actions[i]);
            Require(moved.Moved, $"C2 level1 return movement {i} differs from native.");
            foreach ((string name, int offset, int length) in ranges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                        $"C2 level1 return movement {i} changed native {name}.");
            }
            byte[] mapHash = SHA256.HashData(branch.World.Player.Data.AsSpan(0x0CF2, 0x3000));
            Require(Convert.ToHexStringLower(mapHash) == step.GetProperty("mapSha256").GetString(),
                $"C2 level1 return movement {i} changed the native map.");
        }

        byte[] nativeMap = Convert.FromHexString(root.GetProperty("map").GetString()!);
        byte[] nativeData = Convert.FromHexString(root.GetProperty("dataSegment").GetString()!);
        Require(nativeData.Length == 0x10000 && nativeMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(nativeMap)) == root.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(nativeData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 68 && branch.World.ObjectHandles.Count == 68,
            "Episode Two managed level1 stair return differs from the native level-zero map or player state.");

        JsonElement allocations = root.GetProperty("allocations");
        var managedAllocations = branch.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(branch.World.ObjectHandles.Select(item => (Handle: item.Value, Record: branch.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        Require(managedAllocations.Length == allocations.GetArrayLength(), "C2 managed level-zero return allocation count differs from native.");
        for (int i = 0; i < managedAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = managedAllocations[i];
            JsonElement expected = allocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 managed level-zero return allocation {handle:x4} differs from native.");
        }
        RecoveredSceneGraphics returnedScene = branch.Scene();
        Require(returnedScene.Scene.Width == 48 && returnedScene.Scene.Height == 48 &&
                returnedScene.Scene.Cells.Count == 48 * 48 && returnedScene.Scene.Objects.Count > 0 &&
                returnedScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 && draw.X == 20 * 32 && draw.Y == 0),
            "Episode Two returned level-zero scene differs from the native paint fixture or live player overlay.");
        byte[] returnedMap = branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).ToArray();
        branch.World.Player.Data[0x0CF2] ^= 1;
        try
        {
            branch.Scene();
            throw new InvalidDataException("An unrecorded returned level-zero map was rendered without native evidence.");
        }
        catch (NotSupportedException ex) when (ex.Message == "Episode Two level0 scene rendering requires its unchanged native map.") { }
        returnedMap.CopyTo(branch.World.Player.Data, 0x0CF2);

        JsonElement repeat = root.GetProperty("repeatDescent");
        ushort[] repeatActions = [5, 1];
        Require(repeat.GetProperty("resultSha256").GetString() == LevelOneRepeatDescentResultHash &&
                repeat.GetProperty("actions").EnumerateArray().Select(action => action.GetUInt16()).SequenceEqual(repeatActions),
            "Episode Two native repeated-descent fixture identity or route changed.");
        var repeatRanges = ranges.Concat(new[] { ("levelTable", 0x3D96, 0x3F0) }).ToArray();
        for (int i = 0; i < repeatActions.Length; i++)
        {
            JsonElement step = repeat.GetProperty("steps")[i];
            Require(step.GetProperty("action").GetUInt16() == repeatActions[i] && step.GetProperty("nativeReturn").GetByte() == 1,
                $"C2 native repeated-descent movement {i} changed.");
            EpisodeTwoMoveResult moved = branch.Move(repeatActions[i]);
            Require(moved.Moved, $"C2 repeated-descent movement {i} differs from native.");
            foreach ((string name, int offset, int length) in repeatRanges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                        $"C2 repeated-descent movement {i} changed native {name}.");
            }
            Require(Convert.ToHexStringLower(SHA256.HashData(branch.World.Player.Data.AsSpan(0x0CF2, 0x3000))) ==
                    step.GetProperty("mapSha256").GetString(),
                $"C2 repeated-descent movement {i} changed the native map.");
        }

        byte[] repeatedMap = Convert.FromHexString(repeat.GetProperty("map").GetString()!);
        byte[] repeatedData = Convert.FromHexString(repeat.GetProperty("dataSegment").GetString()!);
        Require(repeatedData.Length == 0x10000 && repeatedMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(repeatedMap)) == repeat.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(repeatedMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(repeatedData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 1 && branch.Snapshot().X == 51 && branch.Snapshot().Y == 39 &&
                branch.World.MapObjects.Count == 70 && branch.World.ObjectHandles.Count == 70,
            "Episode Two managed repeated descent differs from the native level-one map or player state.");
        JsonElement repeatAllocations = repeat.GetProperty("allocations");
        var repeatManagedAllocations = branch.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(branch.World.ObjectHandles.Select(item => (Handle: item.Value, Record: branch.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        Require(repeatManagedAllocations.Length == repeatAllocations.GetArrayLength(),
            "C2 repeated-descent allocation count differs from native.");
        for (int i = 0; i < repeatManagedAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = repeatManagedAllocations[i];
            JsonElement expected = repeatAllocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 repeated-descent allocation {handle:x4} differs from native.");
        }
        RecoveredSceneGraphics reenteredScene = branch.Scene();
        Require(reenteredScene.Scene.Width == 64 && reenteredScene.Scene.Height == 40 &&
                reenteredScene.Scene.Cells.Count == 64 * 40 && reenteredScene.Scene.Objects.Count > 0 &&
                reenteredScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 51 * 32 && draw.Y == 39 * 32),
            "Episode Two repeated-entry level-one scene differs from the native painter or live player overlay.");

        JsonElement secondReturn = root.GetProperty("secondReturn");
        ushort[] secondReturnActions = [1, 5];
        Require(secondReturn.GetProperty("resultSha256").GetString() == LevelOneSecondReturnResultHash &&
                secondReturn.GetProperty("actions").EnumerateArray().Select(action => action.GetUInt16()).SequenceEqual(secondReturnActions),
            "Episode Two second level1 return fixture identity or route changed.");
        for (int i = 0; i < secondReturnActions.Length; i++)
        {
            JsonElement step = secondReturn.GetProperty("steps")[i];
            Require(step.GetProperty("action").GetUInt16() == secondReturnActions[i] && step.GetProperty("nativeReturn").GetByte() == 1,
                $"C2 native second return movement {i} changed.");
            EpisodeTwoMoveResult moved = branch.Move(secondReturnActions[i]);
            Require(moved.Moved, $"C2 second return movement {i} differs from native.");
            foreach ((string name, int offset, int length) in repeatRanges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                        $"C2 second return movement {i} changed native {name}.");
            }
            Require(Convert.ToHexStringLower(SHA256.HashData(branch.World.Player.Data.AsSpan(0x0CF2, 0x3000))) ==
                    step.GetProperty("mapSha256").GetString(),
                $"C2 second return movement {i} changed the native map.");
        }

        byte[] secondReturnedMap = Convert.FromHexString(secondReturn.GetProperty("map").GetString()!);
        byte[] secondReturnedData = Convert.FromHexString(secondReturn.GetProperty("dataSegment").GetString()!);
        Require(secondReturnedData.Length == 0x10000 && secondReturnedMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(secondReturnedMap)) == secondReturn.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(secondReturnedMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(secondReturnedData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 103 && branch.World.ObjectHandles.Count == 103,
            "Episode Two second level1 return differs from the native level-zero map or player state.");
        JsonElement secondReturnAllocations = secondReturn.GetProperty("allocations");
        var secondReturnManagedAllocations = branch.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(branch.World.ObjectHandles.Select(item => (Handle: item.Value, Record: branch.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        Require(secondReturnManagedAllocations.Length == secondReturnAllocations.GetArrayLength(),
            "C2 second-return allocation count differs from native.");
        for (int i = 0; i < secondReturnManagedAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = secondReturnManagedAllocations[i];
            JsonElement expected = secondReturnAllocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 second-return allocation {handle:x4} differs from native.");
        }
        RecoveredSceneGraphics secondReturnedScene = branch.Scene();
        Require(secondReturnedScene.Scene.Width == 48 && secondReturnedScene.Scene.Height == 48 &&
                secondReturnedScene.Scene.Cells.Count == 48 * 48 && secondReturnedScene.Scene.Objects.Count > 0 &&
                secondReturnedScene.Operations.Count == 1341 &&
                secondReturnedScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 20 * 32 && draw.Y == 0),
            "Episode Two second returned level-zero scene differs from its native painter or live player overlay.");
        byte[] unalteredSecondReturnMap = branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).ToArray();
        branch.World.Player.Data[0x0CF2] ^= 1;
        try
        {
            branch.Scene();
            throw new InvalidDataException("An unrecorded second-return level-zero map was rendered without native evidence.");
        }
        catch (NotSupportedException ex) when (ex.Message == "Episode Two level0 scene rendering requires its unchanged native map.") { }
        unalteredSecondReturnMap.CopyTo(branch.World.Player.Data, 0x0CF2);

        JsonElement nextApproach = root.GetProperty("nextDescentApproach");
        Require(nextApproach.GetProperty("resultSha256").GetString() == LevelOneNextDescentApproachResultHash &&
                nextApproach.GetProperty("step").GetProperty("action").GetUInt16() == 5 &&
                nextApproach.GetProperty("step").GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two next-descent approach fixture identity or route changed.");
        EpisodeTwoMoveResult approach = branch.Move(5);
        Require(approach.Moved, "C2 next-descent approach differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(nextApproach.GetProperty("step").GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 next-descent approach changed native {name}.");
        }
        Require(Convert.ToHexStringLower(SHA256.HashData(branch.World.Player.Data.AsSpan(0x0CF2, 0x3000))) ==
                nextApproach.GetProperty("step").GetProperty("mapSha256").GetString(),
            "C2 next-descent approach changed the native map.");
        JsonElement thirdDescent = root.GetProperty("thirdDescent");
        JsonElement thirdDescentStep = thirdDescent.GetProperty("step");
        Require(thirdDescent.GetProperty("resultSha256").GetString() == LevelOneThirdDescentResultHash &&
                thirdDescentStep.GetProperty("action").GetUInt16() == 1 && thirdDescentStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two third descent fixture identity or route changed.");
        EpisodeTwoMoveResult thirdDescentMove = branch.Move(1);
        Require(thirdDescentMove.Moved, "C2 third descent differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(thirdDescentStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 third descent changed native {name}.");
        }
        byte[] thirdDescentMap = Convert.FromHexString(thirdDescent.GetProperty("map").GetString()!);
        byte[] thirdDescentData = Convert.FromHexString(thirdDescent.GetProperty("dataSegment").GetString()!);
        Require(thirdDescentData.Length == 0x10000 && thirdDescentMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(thirdDescentMap)) == thirdDescentStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(thirdDescentMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(thirdDescentData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 1 && branch.Snapshot().X == 51 && branch.Snapshot().Y == 39 &&
                branch.World.MapObjects.Count == 105 && branch.World.ObjectHandles.Count == 105,
            "Episode Two third descent differs from the native level-one map or player state.");
        RequireAllocations(thirdDescent.GetProperty("allocations"), "third-descent");
        RecoveredSceneGraphics thirdDescentScene = branch.Scene();
        Require(thirdDescentScene.Scene.Width == 64 && thirdDescentScene.Scene.Height == 40 &&
                thirdDescentScene.Scene.Cells.Count == 64 * 40 && thirdDescentScene.Operations.Count == 689 &&
                thirdDescentScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 51 * 32 && draw.Y == 39 * 32),
            "Episode Two third-descent level-one scene differs from its native painter or live player overlay.");

        JsonElement thirdReturn = root.GetProperty("thirdReturn");
        JsonElement thirdReturnStep = thirdReturn.GetProperty("step");
        Require(thirdReturn.GetProperty("resultSha256").GetString() == LevelOneThirdReturnResultHash &&
                thirdReturnStep.GetProperty("action").GetUInt16() == 5 && thirdReturnStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two third return fixture identity or route changed.");
        EpisodeTwoMoveResult thirdReturnMove = branch.Move(5);
        Require(thirdReturnMove.Moved, "C2 third return differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(thirdReturnStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 third return changed native {name}.");
        }
        byte[] thirdReturnedMap = Convert.FromHexString(thirdReturn.GetProperty("map").GetString()!);
        byte[] thirdReturnedData = Convert.FromHexString(thirdReturn.GetProperty("dataSegment").GetString()!);
        Require(thirdReturnedData.Length == 0x10000 && thirdReturnedMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(thirdReturnedMap)) == thirdReturnStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(thirdReturnedMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(thirdReturnedData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 138 && branch.World.ObjectHandles.Count == 138,
            "Episode Two third return differs from the native level-zero map or player state.");
        RequireAllocations(thirdReturn.GetProperty("allocations"), "third-return");
        RecoveredSceneGraphics thirdReturnedScene = branch.Scene();
        Require(thirdReturnedScene.Scene.Width == 48 && thirdReturnedScene.Scene.Height == 48 &&
                thirdReturnedScene.Scene.Cells.Count == 48 * 48 && thirdReturnedScene.Operations.Count == 1341 &&
                thirdReturnedScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 20 * 32 && draw.Y == 0),
            "Episode Two third returned level-zero scene differs from its native painter or live player overlay.");

        JsonElement fourthDescent = root.GetProperty("fourthDescent");
        JsonElement fourthDescentStep = fourthDescent.GetProperty("step");
        Require(fourthDescent.GetProperty("resultSha256").GetString() == LevelOneFourthDescentResultHash &&
                fourthDescentStep.GetProperty("action").GetUInt16() == 1 && fourthDescentStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two fourth descent fixture identity or route changed.");
        Require(branch.Move(1).Moved, "C2 fourth descent differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(fourthDescentStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 fourth descent changed native {name}.");
        }
        byte[] fourthDescentMap = Convert.FromHexString(fourthDescent.GetProperty("map").GetString()!);
        byte[] fourthDescentData = Convert.FromHexString(fourthDescent.GetProperty("dataSegment").GetString()!);
        Require(fourthDescentData.Length == 0x10000 && fourthDescentMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(fourthDescentMap)) == fourthDescentStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(fourthDescentMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(fourthDescentData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 1 && branch.Snapshot().X == 51 && branch.Snapshot().Y == 39 &&
                branch.World.MapObjects.Count == 140 && branch.World.ObjectHandles.Count == 140,
            "Episode Two fourth descent differs from the native level-one map or player state.");
        RequireAllocations(fourthDescent.GetProperty("allocations"), "fourth-descent");
        RecoveredSceneGraphics fourthDescentScene = branch.Scene();
        Require(fourthDescentScene.Scene.Width == 64 && fourthDescentScene.Scene.Height == 40 &&
                fourthDescentScene.Scene.Cells.Count == 64 * 40 && fourthDescentScene.Operations.Count == 689 &&
                fourthDescentScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 51 * 32 && draw.Y == 39 * 32),
            "Episode Two fourth-descent level-one scene differs from its native painter or live player overlay.");

        JsonElement fourthReturn = root.GetProperty("fourthReturn");
        JsonElement fourthReturnStep = fourthReturn.GetProperty("step");
        Require(fourthReturn.GetProperty("resultSha256").GetString() == LevelOneFourthReturnResultHash &&
                fourthReturnStep.GetProperty("action").GetUInt16() == 5 && fourthReturnStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two fourth return fixture identity or route changed.");
        Require(branch.Move(5).Moved, "C2 fourth return differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(fourthReturnStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 fourth return changed native {name}.");
        }
        byte[] fourthReturnedMap = Convert.FromHexString(fourthReturn.GetProperty("map").GetString()!);
        byte[] fourthReturnedData = Convert.FromHexString(fourthReturn.GetProperty("dataSegment").GetString()!);
        Require(fourthReturnedData.Length == 0x10000 && fourthReturnedMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(fourthReturnedMap)) == fourthReturnStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(fourthReturnedMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(fourthReturnedData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 173 && branch.World.ObjectHandles.Count == 173,
            "Episode Two fourth return differs from the native level-zero map or player state.");
        RequireAllocations(fourthReturn.GetProperty("allocations"), "fourth-return");
        RecoveredSceneGraphics fourthReturnedScene = branch.Scene();
        Require(fourthReturnedScene.Scene.Width == 48 && fourthReturnedScene.Scene.Height == 48 &&
                fourthReturnedScene.Scene.Cells.Count == 48 * 48 && fourthReturnedScene.Operations.Count == 1341 &&
                fourthReturnedScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 20 * 32 && draw.Y == 0),
            "Episode Two fourth returned level-zero scene differs from its native painter or live player overlay.");

        byte[] beforeUnsupportedDescent = branch.World.Player.Data.ToArray();
        try
        {
            branch.Move(1);
            throw new InvalidDataException("The unrecovered descent after the fourth level-one return was accepted.");
        }
        catch (NotSupportedException ex) when (ex.Message == "C2 descent after the fourth level-one return is not recovered.") { }
        Require(branch.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedDescent),
            "The refused fifth descent changed native state.");
        Console.WriteLine("PASS Episode II stair returns: four native descents and returns match, including all 148/181 allocations and captured scenes; the fifth descent refuses before mutation.");

        void RequireAllocations(JsonElement expectedAllocations, string routeName)
        {
            var managedAllocations = branch.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
                .Concat(branch.World.ObjectHandles.Select(item => (Handle: item.Value, Record: branch.World.MapObjects[item.Key])))
                .OrderBy(item => item.Handle).ToArray();
            Require(managedAllocations.Length == expectedAllocations.GetArrayLength(),
                $"C2 {routeName} allocation count differs from native.");
            for (int i = 0; i < managedAllocations.Length; i++)
            {
                (ushort handle, byte[] record) = managedAllocations[i];
                JsonElement expected = expectedAllocations[i];
                Require(handle == expected.GetProperty("handle").GetUInt16() &&
                        record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                    $"C2 {routeName} allocation {handle:x4} differs from native.");
            }
        }
    }

    static void RunLevelTwoEntryFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level-two-entry-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        ushort[] route = [.. Enumerable.Repeat((ushort)8, 15), 7, .. Enumerable.Repeat((ushort)8, 23)];
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == LevelTwoEntryResultHash &&
                root.GetProperty("routeActions").EnumerateArray().Select(action => action.GetUInt16()).SequenceEqual(route) &&
                root.GetProperty("approachActions").GetArrayLength() == route.Length &&
                root.GetProperty("connectorAction").GetUInt16() == 1,
            "Episode Two native level-two entry fixture identity or route changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two level-two entry instruction slice {slice.Name} changed.");
        }

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> actionBytes = stackalloc byte[2];
        JsonElement approach = root.GetProperty("approachActions");
        for (int i = 0; i < route.Length; i++)
        {
            JsonElement step = approach[i];
            Require(step.GetProperty("action").GetUInt16() == route[i], $"C2 native level-two approach action {i} changed.");
            BinaryPrimitives.WriteUInt16LittleEndian(actionBytes, route[i]);
            digest.AppendData(actionBytes);
            foreach ((string name, _, _) in Ranges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("state").GetProperty(name).GetString()!);
                digest.AppendData(native);
            }
            foreach ((string name, int offset, int length) in CalendarEffectRanges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("calendarEffects").GetProperty(name).GetString()!);
                digest.AppendData(native);
            }
            AppendJson(digest, step.GetProperty("userCalls"));
            byte[] mapHash = Convert.FromHexString(step.GetProperty("mapSha256").GetString()!);
            Require(mapHash.Length == 32, $"C2 native level-two approach action {i} map hash is malformed.");
            digest.AppendData(mapHash);
        }

        JsonElement calendarProbe = root.GetProperty("calendarProbe");
        using (IncrementalHash probeDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            foreach (JsonElement item in calendarProbe.GetProperty("cases").EnumerateArray()) AppendJson(probeDigest, item);
            byte[] probeHash = probeDigest.GetHashAndReset();
            Require(Convert.ToHexStringLower(probeHash) == calendarProbe.GetProperty("resultSha256").GetString(),
                "C2 calendar rollover probe digest differs from its native cases.");
            digest.AppendData(probeHash);
        }

        JsonElement state = root.GetProperty("state");
        foreach ((string name, _, _) in Ranges)
            digest.AppendData(Convert.FromHexString(state.GetProperty(name).GetString()!));
        foreach (string name in new[] { "level", "levelDimensions", "levelTable" })
            digest.AppendData(Convert.FromHexString(state.GetProperty(name).GetString()!));
        byte[] map = Convert.FromHexString(root.GetProperty("map").GetString()!);
        string mapHashText = Convert.ToHexStringLower(SHA256.HashData(map));
        byte[] data = Convert.FromHexString(root.GetProperty("dataSegment").GetString()!);
        Require(data.Length == 0x10000 &&
                Convert.ToHexStringLower(SHA256.HashData(data)) == root.GetProperty("dataSegmentSha256").GetString() &&
                map.Length == 0x3000 && map.AsSpan().SequenceEqual(data.AsSpan(0x0CF2, 0x3000)) &&
                mapHashText == root.GetProperty("mapSha256").GetString() &&
                state.GetProperty("level").GetString() == "0200" &&
                state.GetProperty("levelDimensions").GetString() == "19001900" &&
                data[0x4E22] == 0x18 && data[0x4E23] == 0x0c,
            "Episode Two native level-two entry state, map, or start position changed.");
        digest.AppendData(map);
        AppendJson(digest, root.GetProperty("userCalls"));
        JsonElement allocations = root.GetProperty("allocations");
        Require(allocations.GetArrayLength() == 64, "C2 level-two entry allocation count changed.");
        Span<byte> allocationHeader = stackalloc byte[4];
        for (int i = 0; i < allocations.GetArrayLength(); i++)
        {
            JsonElement allocation = allocations[i];
            ushort handle = allocation.GetProperty("handle").GetUInt16();
            ushort length = allocation.GetProperty("length").GetUInt16();
            byte[] record = Convert.FromHexString(allocation.GetProperty("hex").GetString()!);
            Require(record.Length == length, $"C2 level-two entry allocation {handle:x4} length changed.");
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader[2..], length);
            digest.AppendData(allocationHeader);
            digest.AppendData(record);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == LevelTwoEntryResultHash,
            "C2 level-two entry digest differs from its native route, map, calls and heap records.");

        var managed = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        ushort[] levelOneApproach = [1, 1, 1, 1, 1, 1, 1, 8, 7, 7, 8, 8, 8, 8, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1];
        foreach (ushort action in levelOneApproach) Require(managed.Move(action).Moved, $"C2 managed level-one connector setup action {action} did not move.");
        Require(managed.Move(1).State.Level == 1, "C2 managed fresh connector setup did not enter level1.");
        for (int i = 0; i < route.Length; i++)
        {
            EpisodeTwoMoveResult moved = managed.Move(route[i]);
            JsonElement expected = approach[i];
            string focus = expected.GetProperty("state").GetProperty("focusAndHistory").GetString()!;
            Require(moved.Moved && moved.State.Level == 1 &&
                    moved.State.X == Convert.ToByte(focus.Substring(2, 2), 16) && moved.State.Y == Convert.ToByte(focus.Substring(0, 2), 16),
                $"C2 managed level-one route action {i} differs from native position.");
            foreach ((string name, int offset, int length) in Ranges)
            {
                if (name is "viewX" or "viewY" or "viewRight" or "viewBottom") continue;
                byte[] native = Convert.FromHexString(expected.GetProperty("state").GetProperty(name).GetString()!);
                Require(managed.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 managed level-one route action {i} differs from native {name}.");
            }
            foreach ((string name, int offset, int length) in CalendarEffectRanges)
            {
                byte[] native = Convert.FromHexString(expected.GetProperty("calendarEffects").GetProperty(name).GetString()!);
                Require(managed.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 managed level-one route action {i} differs from native {name}.");
            }
            Require(Convert.ToHexStringLower(SHA256.HashData(managed.World.Player.Data.AsSpan(0x0CF2, 0x3000))) ==
                    expected.GetProperty("mapSha256").GetString(),
                $"C2 managed level-one route action {i} changed the native map.");
        }

        foreach (JsonElement probe in calendarProbe.GetProperty("cases").EnumerateArray())
        {
            var probeSession = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
            foreach (ushort action in levelOneApproach) Require(probeSession.Move(action).Moved, "C2 calendar probe setup left the level-zero corridor.");
            Require(probeSession.Move(1).State.Level == 1, "C2 calendar probe did not enter level1.");
            byte[] probeData = probeSession.World.Player.Data;
            byte[] calendarInput = Convert.FromHexString(probe.GetProperty("input").GetProperty("calendar").GetString()!);
            byte[] healthInput = Convert.FromHexString(probe.GetProperty("input").GetProperty("healthAndMana").GetString()!);
            calendarInput.CopyTo(probeData, 0x4D58);
            healthInput.CopyTo(probeData, 0x4E02);
            probeData[0x4FCF] = probe.GetProperty("input").GetProperty("flags").GetByte();
            EpisodeTwoMoveResult probeMove = probeSession.Move(probe.GetProperty("action").GetUInt16());
            JsonElement expected = probe.GetProperty("state");
            Require(probeMove.Moved && probeMove.State.X == probeData[0x4E23] && probeMove.State.Y == probeData[0x4E22],
                $"C2 calendar probe {probe.GetProperty("name").GetString()} did not move to the native position.");
            foreach ((string name, int offset, int length) in CalendarEffectRanges)
            {
                string native = expected.GetProperty("effectLists").GetProperty(name).GetString()!;
                Require(probeData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(native)),
                    $"C2 calendar probe {probe.GetProperty("name").GetString()} differs from native {name}.");
            }
            foreach ((string name, int offset, int length) in new (string, int, int)[]
                     { ("calendar", 0x4D58, 8), ("healthAndMana", 0x4E02, 8), ("focusAndHistory", 0x4E22, 4),
                       ("clock", 0x3D0A, 4), ("random", 0x4EB2, 4) })
                Require(probeData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(expected.GetProperty(name).GetString()!)),
                    $"C2 calendar probe {probe.GetProperty("name").GetString()} differs from native {name}.");
            Require(Convert.ToHexStringLower(SHA256.HashData(probeData.AsSpan(0x0CF2, 0x3000))) == expected.GetProperty("mapSha256").GetString(),
                $"C2 calendar probe {probe.GetProperty("name").GetString()} changed the native map.");
        }
        EpisodeTwoMoveResult entry = managed.Move(1);
        Require(entry.Moved && entry.State.Level == 2 && entry.State.Width == 25 && entry.State.Height == 25 &&
                entry.State.X == 12 && entry.State.Y == 24,
            "C2 managed object34 transition did not enter level2 at the native arrival position.");
        byte[] managedData = managed.World.Player.Data;
        foreach ((string name, int offset, int length) in Ranges.Concat(CalendarEffectRanges))
            Require(managedData.AsSpan(offset, length).SequenceEqual(data.AsSpan(offset, length)),
                $"C2 managed level-two transition differs from native {name} at 0x{offset:x4}.");
        foreach ((int offset, int length) in new (int, int)[]
                 { (0x0096, 2), (0x0388, 4), (0x3D96, 0x3F0), (0x4DEE, 0x61), (0x4A1E, 0x40),
                   (0x3D08, 8), (0x0090, 6), (0x4D58, 0x14), (0x4FCA, 4) })
            Require(managedData.AsSpan(offset, length).SequenceEqual(data.AsSpan(offset, length)),
                $"C2 managed level-two transition differs from native state at 0x{offset:x4}: managed {Convert.ToHexString(managedData.AsSpan(offset, length))}, native {Convert.ToHexString(data.AsSpan(offset, length))}.");
        int mapDifference = 0;
        while (mapDifference < map.Length && managedData[0x0CF2 + mapDifference] == map[mapDifference]) mapDifference++;
        Require(mapDifference == map.Length,
            mapDifference == map.Length ? "C2 managed level-two transition map differs from native." :
            $"C2 managed level-two map differs at cell ({mapDifference / 3 % 64},{mapDifference / 3 / 64}) byte {mapDifference % 3}: managed 0x{managedData[0x0CF2 + mapDifference]:x2}, native 0x{map[mapDifference]:x2}.");
        IReadOnlyDictionary<ushort, byte[]> managedRecords = new ItemStore(managed.World, image).Records;
        Require(managedRecords.Count == allocations.GetArrayLength(), "C2 managed level-two heap allocation count differs from native.");
        int allocationIndex = 0;
        foreach (KeyValuePair<ushort, byte[]> record in managedRecords.OrderBy(pair => pair.Key))
        {
            JsonElement expected = allocations[allocationIndex++];
            Require(record.Key == expected.GetProperty("handle").GetUInt16() &&
                    record.Value.SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 managed level-two heap record {record.Key:x4} differs from native.");
        }

        RunLevelTwoMovementFixture(image, managed);
    }

    static void RunLevelTwoEncounterFixture(NeImage image)
    {
        string wakePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-wake-oracle.json.gz"));
        string attackPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-attack-oracle.json.gz"));
        using var wakeFile = File.OpenRead(wakePath); using var wakeGzip = new GZipStream(wakeFile, CompressionMode.Decompress);
        using JsonDocument wake = JsonDocument.Parse(wakeGzip);
        using var attackFile = File.OpenRead(attackPath); using var attackGzip = new GZipStream(attackFile, CompressionMode.Decompress);
        using JsonDocument attack = JsonDocument.Parse(attackGzip);
        Require(wake.RootElement.GetProperty("resultSha256").GetString() == LevelTwoWakeResultHash &&
                attack.RootElement.GetProperty("sourceSha256").GetString() == SourceHash &&
                attack.RootElement.GetProperty("wakeResultSha256").GetString() == LevelTwoWakeResultHash &&
                attack.RootElement.GetProperty("resultSha256").GetString() == LevelTwoAttackResultHash &&
                attack.RootElement.GetProperty("playerMeleeCasesSha256").GetString() == LevelTwoPlayerMeleeCasesHash &&
                attack.RootElement.GetProperty("playerMeleeMissCasesSha256").GetString() == LevelTwoPlayerMeleeMissCasesHash &&
                attack.RootElement.GetProperty("playerMeleeCases").GetArrayLength() == 13 &&
                attack.RootElement.GetProperty("playerMeleeMissCases").GetArrayLength() == 20 &&
                attack.RootElement.GetProperty("steps").GetArrayLength() == 44 &&
                attack.RootElement.GetProperty("playerMeleeContinuation").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("steps")[43].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("playerMeleeContinuation").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeFollowupResultHash &&
                attack.RootElement.GetProperty("playerMeleeContinuation").GetProperty("steps").GetArrayLength() == 10 &&
                attack.RootElement.GetProperty("postMeleeWestward").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("playerMeleeContinuation").GetProperty("steps")[9].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("postMeleeWestward").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardResultHash &&
                attack.RootElement.GetProperty("postMeleeWestward").GetProperty("steps").GetArrayLength() == 3 &&
                attack.RootElement.GetProperty("postMeleeWestwardApproach").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("postMeleeWestward").GetProperty("steps")[2].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("postMeleeWestwardApproach").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardApproachResultHash &&
                attack.RootElement.GetProperty("postMeleeWestwardApproach").GetProperty("steps").GetArrayLength() == 1 &&
                attack.RootElement.GetProperty("postMeleeWestwardCombat").GetProperty("sourceDataSha256").GetString() ==
                    "f077b07ca73129e183ac6c36cc2b0d6c13a8adabed89832f8edc90d9d34196b3" &&
                attack.RootElement.GetProperty("postMeleeWestwardCombat").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardCombatResultHash &&
                attack.RootElement.GetProperty("postMeleeWestwardCombat").GetProperty("steps").GetArrayLength() == 1 &&
                attack.RootElement.GetProperty("postMeleeWestwardRepeat").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("postMeleeWestwardCombat").GetProperty("steps")[0].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("postMeleeWestwardRepeat").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardRepeatResultHash &&
                attack.RootElement.GetProperty("postMeleeWestwardRepeat").GetProperty("steps").GetArrayLength() == 1 &&
                attack.RootElement.GetProperty("postMeleeWestwardDue").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("postMeleeWestwardRepeat").GetProperty("steps")[0].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("postMeleeWestwardDue").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardDueResultHash &&
                attack.RootElement.GetProperty("postMeleeWestwardDue").GetProperty("steps").GetArrayLength() == 1 &&
                attack.RootElement.GetProperty("postMeleeWestwardNext").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("postMeleeWestwardDue").GetProperty("steps")[0].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("postMeleeWestwardNext").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardNextResultHash &&
                attack.RootElement.GetProperty("postMeleeWestwardNext").GetProperty("steps").GetArrayLength() == 1 &&
                attack.RootElement.GetProperty("postMeleeWestwardLethal").GetProperty("sourceDataSha256").GetString() ==
                    attack.RootElement.GetProperty("postMeleeWestwardApproach").GetProperty("steps")[0].GetProperty("dataSegmentSha256").GetString() &&
                attack.RootElement.GetProperty("postMeleeWestwardLethal").GetProperty("resultSha256").GetString() ==
                    LevelTwoPlayerMeleeWestwardLethalResultHash &&
                attack.RootElement.GetProperty("postMeleeWestwardLethal").GetProperty("steps").GetArrayLength() == 1 &&
                wake.RootElement.GetProperty("steps").GetArrayLength() == 18,
            "C2 native level-two wake/attack fixture identity or case count changed.");
        foreach (JsonElement fixture in new[] { wake.RootElement, attack.RootElement })
        foreach (JsonProperty slice in fixture.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"C2 wake/attack instruction slice {slice.Name} changed.");
        }

        var session = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        ushort[] levelOneApproach = [1, 1, 1, 1, 1, 1, 1, 8, 7, 7, 8, 8, 8, 8, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1];
        foreach (ushort action in levelOneApproach) Require(session.Move(action).Moved, "C2 encounter setup left the native level-zero route.");
        Require(session.Move(1).State.Level == 1, "C2 encounter setup did not enter level1.");
        ushort[] levelTwoApproach = [.. Enumerable.Repeat((ushort)8, 15), 7, .. Enumerable.Repeat((ushort)8, 23)];
        foreach (ushort action in levelTwoApproach) Require(session.Move(action).Moved, "C2 encounter setup left the native level-one route.");
        Require(session.Move(1).State.Level == 2, "C2 encounter setup did not enter level2.");
        ReplayNativeActorSteps(session, image, wake.RootElement, LevelTwoEntryResultHash, LevelTwoWakeResultHash, verifyScene: true);
        RecoveredEpisodeTwoStartWorld? beforePlayerMelee = null;
        ReplayNativeActorSteps(session, image, attack.RootElement, LevelTwoWakeResultHash, LevelTwoAttackResultHash,
            verifyScene: true, beforeFinalAction: world => beforePlayerMelee = world);
        RecoveredEpisodeTwoStartWorld playerMeleeInput = beforePlayerMelee ??
            throw new InvalidDataException("The native C2 player-melee input state was not captured.");
        RunPlayerMeleeCases(image, attack.RootElement, playerMeleeInput, hit: true);
        RunPlayerMeleeCases(image, attack.RootElement, playerMeleeInput, hit: false);

        var unsupportedRepeat = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        byte[] beforeRefusal = unsupportedRepeat.World.Player.Data.ToArray();
        var recordsBeforeRefusal = new ItemStore(unsupportedRepeat.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedRepeat.Move(7), "C2 player-initiated Huge Ogre melee is recovered only from its captured adjacent level-two state.");
        var recordsAfterRefusal = new ItemStore(unsupportedRepeat.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedRepeat.World.Player.Data.AsSpan().SequenceEqual(beforeRefusal) &&
                recordsBeforeRefusal.Length == recordsAfterRefusal.Length && recordsBeforeRefusal.Zip(recordsAfterRefusal).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "Unsupported repeated C2 Huge Ogre melee changed the managed world before refusing.");
        JsonElement continuation = attack.RootElement.GetProperty("playerMeleeContinuation");
        ReplayNativeActorSteps(session, image, continuation, continuation.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeFollowupResultHash, verifyScene: true);
        var afterPursuitWall = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        byte[] beforeWall = afterPursuitWall.World.Player.Data.ToArray();
        var wallRecords = new ItemStore(afterPursuitWall.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        EpisodeTwoMoveResult wallStop = afterPursuitWall.Move(3);
        var afterWallRecords = new ItemStore(afterPursuitWall.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(!wallStop.Moved && afterPursuitWall.World.Player.Data.AsSpan().SequenceEqual(beforeWall) &&
                wallRecords.Length == afterWallRecords.Length && wallRecords.Zip(afterWallRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "Captured C2 Ogre pursuit wall stop changed the managed world.");
        JsonElement westward = attack.RootElement.GetProperty("postMeleeWestward");
        ReplayNativeActorSteps(session, image, westward, westward.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardResultHash, verifyScene: true);
        var unsupportedAfterPursuit = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        byte[] beforePursuitRefusal = unsupportedAfterPursuit.World.Player.Data.ToArray();
        var pursuitRecords = new ItemStore(unsupportedAfterPursuit.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedAfterPursuit.Move(5),
            "C2 level-two movement is recovered only on its captured corridor, east-room route through the west-hallway return, and captured Huge Ogre and Carrion Creeper encounter routes.");
        var refusedPursuitRecords = new ItemStore(unsupportedAfterPursuit.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedAfterPursuit.World.Player.Data.AsSpan().SequenceEqual(beforePursuitRefusal) &&
                pursuitRecords.Length == refusedPursuitRecords.Length && pursuitRecords.Zip(refusedPursuitRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "Unsupported C2 Ogre turn after x20 changed the managed world before refusing.");
        JsonElement westwardApproach = attack.RootElement.GetProperty("postMeleeWestwardApproach");
        ReplayNativeActorSteps(session, image, westwardApproach, westwardApproach.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardApproachResultHash, verifyScene: true);
        var unsupportedLethalWestward = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        BinaryPrimitives.WriteUInt32LittleEndian(unsupportedLethalWestward.World.Player.Data.AsSpan(0x4FCA), 0x16027009);
        byte[] beforeLethal = unsupportedLethalWestward.World.Player.Data.ToArray();
        var lethalRecords = new ItemStore(unsupportedLethalWestward.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedLethalWestward.Move(7),
            "C2 level-two creature turns are recovered only for the three native creatures in their captured positions.");
        var afterLethalRecords = new ItemStore(unsupportedLethalWestward.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedLethalWestward.World.Player.Data.AsSpan().SequenceEqual(beforeLethal) &&
                lethalRecords.Length == afterLethalRecords.Length && lethalRecords.Zip(afterLethalRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "An uncaptured default-route C2 Huge Ogre RNG state changed the managed world before refusing.");
        var lethalWestward = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        JsonElement westwardLethal = attack.RootElement.GetProperty("postMeleeWestwardLethal");
        ReplayNativeActorSteps(lethalWestward, image, westwardLethal, westwardLethal.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardLethalResultHash, verifyScene: true);
        Require(lethalWestward.Snapshot().DeathReason == "Killed by a Huge Ogre",
            "C2 default-route lethal Huge Ogre snapshot lost the native death reason.");
        JsonElement westwardCombat = attack.RootElement.GetProperty("postMeleeWestwardCombat");
        var seededWestward = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        BinaryPrimitives.WriteUInt32LittleEndian(seededWestward.World.Player.Data.AsSpan(0x4FCA), 1);
        ReplayNativeActorSteps(seededWestward, image, westwardCombat,
            westwardCombat.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardCombatResultHash, verifyScene: true);
        session = seededWestward;
        var unsupportedRepeatedMelee = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        BinaryPrimitives.WriteUInt32LittleEndian(unsupportedRepeatedMelee.World.Player.Data.AsSpan(0x4FCA), 0xe723057b);
        byte[] beforeRepeatedRefusal = unsupportedRepeatedMelee.World.Player.Data.ToArray();
        var repeatedRecords = new ItemStore(unsupportedRepeatedMelee.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedRepeatedMelee.Move(7),
            "C2 level-two creature turns are recovered only for the three native creatures in their captured positions.");
        var refusedRepeatedRecords = new ItemStore(unsupportedRepeatedMelee.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedRepeatedMelee.World.Player.Data.AsSpan().SequenceEqual(beforeRepeatedRefusal) &&
                repeatedRecords.Length == refusedRepeatedRecords.Length && repeatedRecords.Zip(refusedRepeatedRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "Uncaptured repeated C2 melee seed changed the managed world before refusing.");
        JsonElement repeatedWestward = attack.RootElement.GetProperty("postMeleeWestwardRepeat");
        ReplayNativeActorSteps(session, image, repeatedWestward,
            repeatedWestward.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardRepeatResultHash, verifyScene: true);
        var unsupportedDueMelee = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        BinaryPrimitives.WriteUInt32LittleEndian(unsupportedDueMelee.World.Player.Data.AsSpan(0x4FCA), 0x63132a59);
        byte[] beforeDueRefusal = unsupportedDueMelee.World.Player.Data.ToArray();
        var dueRecords = new ItemStore(unsupportedDueMelee.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedDueMelee.Move(7),
            "C2 level-two creature turns are recovered only for the three native creatures in their captured positions.");
        var refusedDueRecords = new ItemStore(unsupportedDueMelee.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedDueMelee.World.Player.Data.AsSpan().SequenceEqual(beforeDueRefusal) &&
                dueRecords.Length == refusedDueRecords.Length && dueRecords.Zip(refusedDueRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "Uncaptured due C2 melee RNG changed the managed world before refusing.");
        JsonElement dueWestward = attack.RootElement.GetProperty("postMeleeWestwardDue");
        ReplayNativeActorSteps(session, image, dueWestward, dueWestward.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardDueResultHash, verifyScene: true);
        var unsupportedLethalMelee = new EpisodeTwoStartSession(image, CopyWorld(session.World));
        BinaryPrimitives.WriteUInt32LittleEndian(unsupportedLethalMelee.World.Player.Data.AsSpan(0x4FCA), 0x22dc176c);
        byte[] beforeLethalRefusal = unsupportedLethalMelee.World.Player.Data.ToArray();
        var uncapturedLethalRecords = new ItemStore(unsupportedLethalMelee.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedLethalMelee.Move(7), "C2 level-two creature turns are recovered only for the three native creatures in their captured positions.");
        var afterLethalRefusalRecords = new ItemStore(unsupportedLethalMelee.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedLethalMelee.World.Player.Data.AsSpan().SequenceEqual(beforeLethalRefusal) &&
                uncapturedLethalRecords.Length == afterLethalRefusalRecords.Length && uncapturedLethalRecords.Zip(afterLethalRefusalRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "An uncaptured lethal C2 Huge Ogre RNG state changed the managed world before refusing.");
        JsonElement nextWestward = attack.RootElement.GetProperty("postMeleeWestwardNext");
        ReplayNativeActorSteps(session, image, nextWestward, nextWestward.GetProperty("sourceDataSha256").GetString()!,
            LevelTwoPlayerMeleeWestwardNextResultHash, verifyScene: true);
        Require(session.Snapshot().DeathReason == "Killed by a Huge Ogre", "C2 lethal Huge Ogre snapshot lost the native death reason.");
        byte[] beforeDeadMove = session.World.Player.Data.ToArray();
        var deadRecords = new ItemStore(session.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => session.Move(7), "A dead Episode Two character cannot move.");
        var afterDeadMoveRecords = new ItemStore(session.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(session.World.Player.Data.AsSpan().SequenceEqual(beforeDeadMove) &&
                deadRecords.Length == afterDeadMoveRecords.Length && deadRecords.Zip(afterDeadMoveRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "A dead C2 character move changed the managed world before refusing.");
        string scenePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-scene-oracle.json.gz"));
        using var sceneFile = File.OpenRead(scenePath);
        using var sceneGzip = new GZipStream(sceneFile, CompressionMode.Decompress);
        using JsonDocument sceneFixture = JsonDocument.Parse(sceneGzip);
        CompareLevelTwoScene(session.Scene(), sceneFixture.RootElement, session.World, []);
        Console.WriteLine("PASS Episode Two level-two Huge Ogre encounter: native wake/attack/pursuit, player hit/miss narratives, repeated bumps, due hit and two exact deaths; uncaptured RNG and dead-character movement refuse.");
    }

    static void ReplayNativeActorSteps(EpisodeTwoStartSession session, NeImage image, JsonElement fixture,
        string priorHash, string resultHash, bool verifyScene = false,
        Action<RecoveredEpisodeTwoStartWorld>? beforeFinalAction = null, int? stepCount = null)
    {
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(priorHash));
        Span<byte> actionBytes = stackalloc byte[3];
        Span<byte> actorHandle = stackalloc byte[2];
        int limit = stepCount ?? fixture.GetProperty("steps").GetArrayLength();
        Require(limit >= 0 && limit <= fixture.GetProperty("steps").GetArrayLength(), "C2 native actor replay step limit is invalid.");
        int stepIndex = 0;
        foreach (JsonElement expected in fixture.GetProperty("steps").EnumerateArray())
        {
            if (stepIndex >= limit) break;
            if (stepIndex == limit - 1 && beforeFinalAction != null)
                beforeFinalAction(CopyWorld(session.World));
            ushort action = expected.GetProperty("action").GetUInt16();
            byte oldX = session.World.Player.Data[0x4E23], oldY = session.World.Player.Data[0x4E22];
            uint randomBefore = BinaryPrimitives.ReadUInt32LittleEndian(session.World.Player.Data.AsSpan(0x4FCA));
            EpisodeTwoMoveResult moved = session.Move(action);
            byte[] data = session.World.Player.Data;
            int newX = expected.GetProperty("position")[0].GetInt32();
            int newY = expected.GetProperty("position")[1].GetInt32();
            byte[] nativeData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            string nativeDataHash = expected.GetProperty("dataSegmentSha256").GetString()!;
            Require(moved.Moved == (oldX != newX || oldY != newY) && nativeData.Length == 0x10000 &&
                    Convert.ToHexStringLower(SHA256.HashData(nativeData)) == nativeDataHash &&
                    moved.State.X == newX && moved.State.Y == newY,
                $"C2 native actor step {stepIndex} action {action} fixture or position changed.");
            string? nativeDeathReason = nativeData[0x4FCE] == 4
                ? Encoding.Latin1.GetString(nativeData.AsSpan(0x4E94, 80)).Split('\0')[0]
                : null;
            Require(moved.State.Health == BinaryPrimitives.ReadInt16LittleEndian(nativeData.AsSpan(0x4E02)) &&
                    moved.State.DeathReason == nativeDeathReason &&
                    data.AsSpan(0x4E94, 80).SequenceEqual(nativeData.AsSpan(0x4E94, 80)),
                $"C2 native actor step {stepIndex} health or native death text differs.");
            uint random = randomBefore;
            JsonElement rngCalls = expected.GetProperty("rngCalls");
            foreach (JsonElement call in rngCalls.EnumerateArray())
            {
                uint input = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(call.GetProperty("input").GetString()!));
                ushort bound = call.GetProperty("bound").GetUInt16();
                RandomStep draw = EpisodeTwoRandomRules.Next(random, bound);
                uint output = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(call.GetProperty("output").GetString()!));
                Require(input == random && output == draw.State && call.GetProperty("value").GetUInt16() == draw.Value,
                    $"C2 native actor step {stepIndex} RNG trace differs from 1040:031a.");
                random = draw.State;
            }
            Require(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA)) == random,
                $"C2 native actor step {stepIndex} RNG state differs from the native call trace.");
            foreach ((string name, int offset, int length) in Ranges.Concat(CalendarEffectRanges)
                         .Append(("creatureRandom", 0x4FCA, 4))
                         .Append(("combatModifier", 0x4E2E, 2))
                         .Append(("attackPenalty", 0x4E14, 2))
                         .Append(("attackPower", 0x4D66, 2))
                         .Append(("strength", 0x00A4, 2)))
            {
                if (name is "viewX" or "viewY" or "viewRight" or "viewBottom") continue;
                Require(data.AsSpan(offset, length).SequenceEqual(nativeData.AsSpan(offset, length)),
                    $"C2 native actor step {stepIndex} differs from native {name}: " +
                    $"managed={Convert.ToHexString(data.AsSpan(offset, length))} native={Convert.ToHexString(nativeData.AsSpan(offset, length))}.");
            }
            JsonElement nativeMessages = expected.GetProperty("statusCalls");
            string? message = nativeMessages.GetArrayLength() == 0 ? null :
                string.Join("\n", nativeMessages.EnumerateArray().Select(call => call[1].GetString()));
            Require(moved.Message == message,
                $"C2 native actor action {action} message differs from native.");
            JsonElement[] peekCalls = expected.GetProperty("userCalls").EnumerateArray()
                .Where(call => call.GetProperty("name").GetString() == "PEEKMESSAGE").ToArray();
            Require(peekCalls.All(call => call.GetProperty("result").GetInt32() == 0),
                "C2 native creature fixture unexpectedly injected a Win16 queue message.");

            BinaryPrimitives.WriteUInt16LittleEndian(actionBytes, action);
            actionBytes[2] = checked((byte)expected.GetProperty("nativeReturn").GetInt32());
            digest.AppendData(actionBytes);
            digest.AppendData(Convert.FromHexString(nativeDataHash));
            AppendJson(digest, expected.GetProperty("callEntries"));
            AppendJson(digest, rngCalls);
            AppendJson(digest, expected.GetProperty("userCalls"));
            AppendJson(digest, nativeMessages);
            if (expected.TryGetProperty("formatterCalls", out JsonElement formatterCalls))
                AppendJson(digest, formatterCalls);
            foreach (JsonElement actor in expected.GetProperty("actors").EnumerateArray())
            {
                BinaryPrimitives.WriteUInt16LittleEndian(actorHandle, actor.GetProperty("handle").GetUInt16());
                digest.AppendData(actorHandle);
                digest.AppendData(Convert.FromHexString(actor.GetProperty("record").GetString()!));
            }
            bool sceneSupported = true;
            string? sceneRefusal = null;
            if (expected.TryGetProperty("sceneSupported", out JsonElement supported))
            {
                sceneSupported = supported.GetBoolean();
                digest.AppendData(new byte[] { (byte)(sceneSupported ? 1 : 0) });
                if (!sceneSupported)
                {
                    sceneRefusal = expected.GetProperty("sceneRefusal").GetString()!;
                    digest.AppendData(Encoding.UTF8.GetBytes(sceneRefusal));
                }
            }
            using IncrementalHash recordsDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            CompareLevelTwoAllocations(session.World, image, expected.GetProperty("allocations"), recordsDigest);
            string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
            Require(mapHash == expected.GetProperty("mapSha256").GetString() &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeData.AsSpan(0x0CF2, 0x3000)),
                $"C2 native actor action {action} changed the level-two map.");
            if (verifyScene)
            {
                if (sceneSupported) _ = session.Scene();
                else
                {
                    byte[] beforeScene = data.ToArray();
                    Reject(() => session.Scene(), sceneRefusal!);
                    Require(data.AsSpan().SequenceEqual(beforeScene), "C2 unsupported offscreen scene changed the player state before refusing.");
                }
            }
            stepIndex++;
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        Require(actual == resultHash, $"C2 native creature result {actual} differs from {resultHash}.");
    }

    static void RunPlayerMeleeCases(NeImage image, JsonElement fixture, RecoveredEpisodeTwoStartWorld input, bool hit)
    {
        string casesProperty = hit ? "playerMeleeCases" : "playerMeleeMissCases";
        string hashProperty = hit ? "playerMeleeCasesSha256" : "playerMeleeMissCasesSha256";
        string expectedCasesHash = hit ? LevelTwoPlayerMeleeCasesHash : LevelTwoPlayerMeleeMissCasesHash;
        JsonElement cases = fixture.GetProperty(casesProperty);
        using IncrementalHash casesDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        casesDigest.AppendData(Convert.FromHexString(fixture.GetProperty("steps")[42].GetProperty("dataSegmentSha256").GetString()!));
        Span<byte> header = stackalloc byte[4];
        foreach (JsonElement expected in cases.EnumerateArray())
        {
            uint seed = expected.GetProperty("seed").GetUInt32();
            BinaryPrimitives.WriteUInt32LittleEndian(header, seed);
            casesDigest.AppendData(header);
            casesDigest.AppendData(Convert.FromHexString(expected.GetProperty("dataSegmentSha256").GetString()!));
            AppendJson(casesDigest, expected.GetProperty("callEntries"));
            AppendJson(casesDigest, expected.GetProperty("rngCalls"));
            AppendJson(casesDigest, expected.GetProperty("userCalls"));
            AppendJson(casesDigest, expected.GetProperty("statusCalls"));
            BinaryPrimitives.WriteUInt16LittleEndian(header, expected.GetProperty("nameId").GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], expected.GetProperty("messageId").GetUInt16());
            casesDigest.AppendData(header);
            foreach (JsonElement allocation in expected.GetProperty("allocations").EnumerateArray())
            {
                BinaryPrimitives.WriteUInt16LittleEndian(header, allocation.GetProperty("handle").GetUInt16());
                BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)allocation.GetProperty("length").GetInt32()));
                casesDigest.AppendData(header);
                casesDigest.AppendData(Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
            }

            byte[] nativeData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            Require(nativeData.Length == 0x10000 &&
                    Convert.ToHexStringLower(SHA256.HashData(nativeData)) == expected.GetProperty("dataSegmentSha256").GetString(),
                $"C2 player-melee seed {seed} native state hash changed.");
            uint random = seed;
            foreach (JsonElement call in expected.GetProperty("rngCalls").EnumerateArray())
            {
                uint inputRandom = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(call.GetProperty("input").GetString()!));
                ushort bound = call.GetProperty("bound").GetUInt16();
                RandomStep draw = EpisodeTwoRandomRules.Next(random, bound);
                uint outputRandom = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(call.GetProperty("output").GetString()!));
                Require(inputRandom == random && outputRandom == draw.State && call.GetProperty("value").GetUInt16() == draw.Value,
                    $"C2 player-melee seed {seed} RNG trace differs from native 1040:031a.");
                random = draw.State;
            }
            Require(random == BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(expected.GetProperty("random").GetString()!)) &&
                    expected.GetProperty("nameId").GetUInt16() == 504 && expected.GetProperty("nativeReturn").GetInt32() == 0 &&
                    expected.GetProperty("position")[0].GetByte() == 14 && expected.GetProperty("position")[1].GetByte() == 15 &&
                    expected.GetProperty("clock").GetString() == "9a0c0000" &&
                    expected.GetProperty("callEntries").EnumerateArray().Select(entry => entry.GetString()).ToHashSet()
                        .IsSupersetOf(hit
                            ? ["playerBumpAttack", "playerHitCheck", "playerDamage", "damageApplication",
                                "damageImmunity", "damageMitigation", "damageNarrative", "creatureName"]
                            : ["playerBumpAttack", "playerHitCheck", "playerMissNarrative", "creatureName"]),
                $"C2 player-melee seed {seed} native call, message-name or result state changed.");

            var branch = new EpisodeTwoStartSession(image, CopyWorld(input));
            BinaryPrimitives.WriteUInt32LittleEndian(branch.World.Player.Data.AsSpan(0x4FCA), seed);
            string nativeMessage = expected.GetProperty("statusCalls")[0][1].GetString()!;
            EpisodeTwoMoveResult result = branch.Move(7);
            byte[] actualData = branch.World.Player.Data;
            Require(!result.Moved && result.Message == nativeMessage && result.State.X == 14 && result.State.Y == 15 &&
                    result.State.Clock == BinaryPrimitives.ReadUInt32LittleEndian(nativeData.AsSpan(0x3D0A)) &&
                    result.State.Health == BinaryPrimitives.ReadInt16LittleEndian(nativeData.AsSpan(0x4E02)) &&
                    actualData.AsSpan(0x3D0A, 4).SequenceEqual(nativeData.AsSpan(0x3D0A, 4)) &&
                    actualData.AsSpan(0x4D5C, 1).SequenceEqual(nativeData.AsSpan(0x4D5C, 1)) &&
                    actualData.AsSpan(0x4FCA, 4).SequenceEqual(nativeData.AsSpan(0x4FCA, 4)) &&
                    actualData.AsSpan(0x4E02, 2).SequenceEqual(nativeData.AsSpan(0x4E02, 2)) &&
                    actualData.AsSpan(0x4E2E, 2).SequenceEqual(nativeData.AsSpan(0x4E2E, 2)) &&
                    actualData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeData.AsSpan(0x0CF2, 0x3000)) &&
                    Convert.ToHexStringLower(SHA256.HashData(actualData.AsSpan(0x0CF2, 0x3000))) == expected.GetProperty("mapSha256").GetString(),
                $"C2 player-melee seed {seed} managed result differs from native.");
            using IncrementalHash recordsDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            CompareLevelTwoAllocations(branch.World, image, expected.GetProperty("allocations"), recordsDigest);
        }
        Reject(() => { _ = hit
                ? EpisodeTwoPlayerAttackTextRecovery.ReadHugeOgreHit(image, ushort.MaxValue)
                : EpisodeTwoPlayerAttackTextRecovery.ReadHugeOgreMiss(image, ushort.MaxValue); },
            $"C2 Huge Ogre {(hit ? "hit" : "miss")} narrative 65535 has no recovered wording.");
        string actualCasesHash = Convert.ToHexStringLower(casesDigest.GetHashAndReset());
        Require(actualCasesHash == expectedCasesHash && actualCasesHash == fixture.GetProperty(hashProperty).GetString(),
            $"C2 native player-melee cases hash {actualCasesHash} differs from the fixture identity.");
    }

    static RecoveredEpisodeTwoStartWorld CopyWorld(RecoveredEpisodeTwoStartWorld source) => source with
    {
        Player = source.Player with
        {
            Data = source.Player.Data.ToArray(),
            Items = source.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
        },
        MapObjects = source.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
        ObjectHandles = source.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
    };

    static void RunLevelTwoMovementFixture(NeImage image, EpisodeTwoStartSession session)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-movement-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("levelTwoEntryResultSha256").GetString() == LevelTwoEntryResultHash &&
                root.GetProperty("resultSha256").GetString() == LevelTwoMovementResultHash &&
                root.GetProperty("steps").GetArrayLength() == 45 && root.GetProperty("blocked").GetProperty("nativeReturn").GetInt32() == 0,
            "Episode Two native level-two movement fixture identity or route changed.");
        string scenePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-scene-oracle.json.gz"));
        using var sceneFile = File.OpenRead(scenePath);
        using var sceneGzip = new GZipStream(sceneFile, CompressionMode.Decompress);
        using JsonDocument sceneFixture = JsonDocument.Parse(sceneGzip);
        JsonElement sceneRoot = sceneFixture.RootElement;
        Require(sceneRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                sceneRoot.GetProperty("levelTwoEntryResultSha256").GetString() == LevelTwoEntryResultHash &&
                sceneRoot.GetProperty("movementResultSha256").GetString() == LevelTwoMovementResultHash &&
                sceneRoot.GetProperty("encounterResultSha256").GetString() == LevelTwoAttackResultHash &&
                sceneRoot.GetProperty("postMeleeResultSha256").GetString() == LevelTwoPlayerMeleeFollowupResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardResultSha256").GetString() == LevelTwoPlayerMeleeWestwardResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardApproachResultSha256").GetString() == LevelTwoPlayerMeleeWestwardApproachResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardCombatResultSha256").GetString() == LevelTwoPlayerMeleeWestwardCombatResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardRepeatResultSha256").GetString() == LevelTwoPlayerMeleeWestwardRepeatResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardDueResultSha256").GetString() == LevelTwoPlayerMeleeWestwardDueResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardNextResultSha256").GetString() == LevelTwoPlayerMeleeWestwardNextResultHash &&
                sceneRoot.GetProperty("postMeleeWestwardLethalResultSha256").GetString() == LevelTwoPlayerMeleeWestwardLethalResultHash &&
                sceneRoot.GetProperty("eastRoomResultSha256").GetString() == LevelTwoEastRoomResultHash &&
                sceneRoot.GetProperty("westOgreResultSha256").GetString() == LevelTwoWestOgreResultHash &&
                sceneRoot.GetProperty("westNorthResultSha256").GetString() == LevelTwoWestNorthResultHash &&
                sceneRoot.GetProperty("resultSha256").GetString() == LevelTwoSceneResultHash &&
                sceneRoot.GetProperty("frames").GetArrayLength() == 180 && sceneRoot.GetProperty("unmodeledFrames").GetArrayLength() == 0,
            "Episode Two native level-two scene fixture identity or map set changed.");
        HashSet<string> renderedMaps = [];
        CompareLevelTwoScene(session.Scene(), sceneRoot, session.World, renderedMaps);
        RunLevelTwoEastRoomFixture(image, session.World);
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two level-two movement instruction slice {slice.Name} changed.");
        }

        var stateRanges = Ranges.Concat(new[] { ("movementPending", 0x023E, 2), ("gameRandomState", 0x4FCA, 4) }).ToArray();
        (string Name, int Offset, int Length)[] calendarRanges = [
            ("healthAndMana", 0x4E02, 8), ("hourListA", 0x040C, 2), ("hourListB", 0x040E, 2),
            ("dayListA", 0x4DEC, 2), ("dayListB", 0x4F1E, 2), ("dayListC", 0x425A, 2),
            ("dayListD", 0x4EE6, 2), ("levelTwoSpawnLimit", 0x3D98 + 2 * 0x24, 2)];
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(LevelTwoEntryResultHash));
        JsonElement steps = root.GetProperty("steps");
        Span<byte> actionBytes = stackalloc byte[3];
        for (int i = 0; i < steps.GetArrayLength(); i++)
        {
            JsonElement expected = steps[i];
            ushort action = expected.GetProperty("action").GetUInt16();
            ushort expectedAction = i switch { < 9 => 1, < 16 => 7, < 29 => 3, < 35 => 7, _ => 1 };
            (byte x, byte y) expectedPosition = i switch
            {
                < 9 => (12, checked((byte)(23 - i))),
                < 16 => (checked((byte)(12 - (i - 8))), 15),
                < 29 => (checked((byte)(5 + (i - 15))), 15),
                < 35 => (checked((byte)(18 - (i - 28))), 15),
                _ => (12, checked((byte)(49 - i)))
            };
            Require(action == expectedAction && expected.GetProperty("nativeReturn").GetInt32() == 1,
                $"C2 native level-two corridor/hallway action {i} changed.");
            EpisodeTwoMoveResult moved = session.Move(action);
            byte[] data = session.World.Player.Data;
            Require(moved.Moved && moved.State.Level == 2 && moved.State.X == expectedPosition.x && moved.State.Y == expectedPosition.y &&
                    moved.State.X == data[0x4E23] && moved.State.Y == data[0x4E22],
                $"C2 level-two corridor/hallway action {i} did not reach its native position.");
            byte[] nativeSegment = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            Require(nativeSegment.Length == 0x10000 &&
                    Convert.ToHexStringLower(SHA256.HashData(nativeSegment)) == expected.GetProperty("dataSegmentSha256").GetString(),
                $"C2 level-two corridor/hallway action {i} native full-state snapshot hash changed.");
            BinaryPrimitives.WriteUInt16LittleEndian(actionBytes, action);
            actionBytes[2] = checked((byte)expected.GetProperty("nativeReturn").GetInt32());
            digest.AppendData(actionBytes);
            foreach ((string name, int offset, int length) in stateRanges)
            {
                byte[] bytes = data.AsSpan(offset, length).ToArray();
                Require(Convert.ToHexStringLower(bytes) == expected.GetProperty("state").GetProperty(name).GetString(),
                    $"C2 level-two corridor/hallway action {i} differs from native {name}.");
                digest.AppendData(bytes);
            }
            foreach ((string name, int offset, int length) in calendarRanges)
            {
                byte[] bytes = data.AsSpan(offset, length).ToArray();
                Require(Convert.ToHexStringLower(bytes) == expected.GetProperty("calendarEffects").GetProperty(name).GetString(),
                    $"C2 level-two corridor/hallway action {i} differs from native calendar state {name}.");
                digest.AppendData(bytes);
            }
            JsonElement nativeMessages = expected.GetProperty("statusCalls");
            string? message = nativeMessages.GetArrayLength() == 0 ? null : nativeMessages[0][1].GetString();
            Require(nativeMessages.GetArrayLength() <= 1 && (nativeMessages.GetArrayLength() == 0 || nativeMessages[0][0].GetInt32() == 0) &&
                    moved.Message == message,
                $"C2 level-two corridor/hallway action {i} status message differs from native.");
            AppendJson(digest, expected.GetProperty("userCalls"));
            AppendJson(digest, nativeMessages);
            byte[] nativeMap = Convert.FromHexString(expected.GetProperty("map").GetString()!);
            int mapDifference = 0;
            while (mapDifference < nativeMap.Length && data[0x0CF2 + mapDifference] == nativeMap[mapDifference]) mapDifference++;
            string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
            Require(nativeMap.Length == 0x3000 && mapDifference == nativeMap.Length &&
                    mapHash == expected.GetProperty("mapSha256").GetString(),
                $"C2 level-two corridor/hallway action {i} changed the captured map at byte {mapDifference}: managed 0x{data[0x0CF2 + mapDifference]:x2}, native 0x{(mapDifference < nativeMap.Length ? nativeMap[mapDifference] : 0):x2}.");
            digest.AppendData(Convert.FromHexString(mapHash));
            digest.AppendData(Convert.FromHexString(expected.GetProperty("dataSegmentSha256").GetString()!));
            CompareLevelTwoAllocations(session.World, image, expected.GetProperty("allocations"), digest);
            CompareLevelTwoScene(session.Scene(), sceneRoot, session.World, renderedMaps);
        }

        byte[] beforeBlockedData = session.World.Player.Data.ToArray();
        var beforeBlockedRecords = new ItemStore(session.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        JsonElement blocked = root.GetProperty("blocked");
        EpisodeTwoMoveResult blockedMove = session.Move(blocked.GetProperty("action").GetUInt16());
        Require(!blockedMove.Moved && blockedMove.Message is null && session.World.Player.Data.AsSpan().SequenceEqual(beforeBlockedData),
            "C2 level-two native wall changed managed movement state.");
        byte[] blockedNativeSegment = Convert.FromHexString(blocked.GetProperty("dataSegment").GetString()!);
        Require(blockedNativeSegment.Length == 0x10000 &&
                Convert.ToHexStringLower(SHA256.HashData(blockedNativeSegment)) == blocked.GetProperty("dataSegmentSha256").GetString(),
            "C2 blocked level-two native full-state snapshot hash changed.");
        BinaryPrimitives.WriteUInt16LittleEndian(actionBytes, blocked.GetProperty("action").GetUInt16());
        actionBytes[2] = checked((byte)blocked.GetProperty("nativeReturn").GetInt32());
        digest.AppendData(actionBytes);
        foreach ((string name, int offset, int length) in stateRanges)
        {
            byte[] bytes = session.World.Player.Data.AsSpan(offset, length).ToArray();
            Require(Convert.ToHexStringLower(bytes) == blocked.GetProperty("state").GetProperty(name).GetString(),
                $"C2 blocked level-two action differs from native {name}.");
            digest.AppendData(bytes);
        }
        foreach ((string name, int offset, int length) in calendarRanges)
        {
            byte[] bytes = session.World.Player.Data.AsSpan(offset, length).ToArray();
            Require(Convert.ToHexStringLower(bytes) == blocked.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 blocked level-two action differs from native calendar state {name}.");
            digest.AppendData(bytes);
        }
        AppendJson(digest, blocked.GetProperty("userCalls"));
        AppendJson(digest, blocked.GetProperty("statusCalls"));
        byte[] blockedMapHash = SHA256.HashData(session.World.Player.Data.AsSpan(0x0CF2, 0x3000));
        Require(Convert.ToHexStringLower(blockedMapHash) == blocked.GetProperty("mapSha256").GetString(),
            "C2 blocked level-two action changed the native map.");
        digest.AppendData(blockedMapHash);
        digest.AppendData(Convert.FromHexString(blocked.GetProperty("dataSegmentSha256").GetString()!));
        CompareLevelTwoAllocations(session.World, image, blocked.GetProperty("allocations"), digest);
        var afterBlockedRecords = new ItemStore(session.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(beforeBlockedRecords.Length == afterBlockedRecords.Length && beforeBlockedRecords.Zip(afterBlockedRecords)
                .All(pair => pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "C2 level-two native wall changed managed heap records.");
        CompareLevelTwoScene(session.Scene(), sceneRoot, session.World, renderedMaps);

        byte[] beforeUnsupportedData = session.World.Player.Data.ToArray();
        Reject(() => session.Move(5), "C2 level-two movement is recovered only on its captured corridor, east-room route through the west-hallway return, and captured Huge Ogre and Carrion Creeper encounter routes.");
        Require(session.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedData),
            "C2 unsupported level-two direction changed the managed state.");
        string wakePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-wake-oracle.json.gz"));
        using var wakeFile = File.OpenRead(wakePath);
        using var wakeGzip = new GZipStream(wakeFile, CompressionMode.Decompress);
        using JsonDocument wakeFixture = JsonDocument.Parse(wakeGzip);
        JsonElement wake = wakeFixture.RootElement;
        Require(wake.GetProperty("sourceSha256").GetString() == SourceHash &&
                wake.GetProperty("levelTwoEntryResultSha256").GetString() == LevelTwoEntryResultHash &&
                wake.GetProperty("resultSha256").GetString() == LevelTwoWakeResultHash &&
                wake.GetProperty("steps").GetArrayLength() == 18,
            "Episode Two native level-two wake fixture identity or route changed.");
        foreach (JsonProperty slice in wake.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two wake instruction slice {slice.Name} changed.");
        }
        JsonElement wakeEdge = wake.GetProperty("steps")[16], woke = wake.GetProperty("steps")[17];
        byte[] sleepingRecord = Convert.FromHexString(wakeEdge.GetProperty("actors")[0].GetProperty("record").GetString()!);
        byte[] activeRecord = Convert.FromHexString(woke.GetProperty("actors")[0].GetProperty("record").GetString()!);
        JsonElement[] peekCalls = woke.GetProperty("userCalls").EnumerateArray()
            .Where(call => call.GetProperty("name").GetString() == "PEEKMESSAGE").ToArray();
        JsonElement wakeCalls = woke.GetProperty("callEntries");
        Require(wakeEdge.GetProperty("position")[0].GetByte() == 4 && wakeEdge.GetProperty("position")[1].GetByte() == 15 &&
                sleepingRecord[1] == 19 && sleepingRecord[10] == 0x0e &&
                woke.GetProperty("position")[0].GetByte() == 3 && woke.GetProperty("position")[1].GetByte() == 15 &&
                woke.GetProperty("nativeReturn").GetInt32() == 0 && activeRecord[1] == 19 && activeRecord[10] == 0x0f &&
                activeRecord[23] == 2 && activeRecord[22] == 14 && activeRecord[25] == 3 && activeRecord[24] == 15 &&
                peekCalls.Length == 2 && peekCalls.All(call => call.GetProperty("result").GetInt32() == 0) &&
                wakeCalls.GetArrayLength() == 3 && wakeCalls.EnumerateArray().All(call => call.GetString() == "defaultCreatureHandler"),
            "C2 first level-two wake no longer moves species19 adjacent to the player in the native trace.");
        byte[] wakeBoundaryData = session.World.Player.Data;
        wakeBoundaryData[0x4E23] = 4;
        wakeBoundaryData[0x4E22] = 15;
        byte[] beforeWakeRefusal = wakeBoundaryData.ToArray();
        var beforeWakeRecords = new ItemStore(session.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => session.Move(7), "C2 level-two movement is recovered only on its captured corridor, east-room route through the west-hallway return, and captured Huge Ogre and Carrion Creeper encounter routes.");
        var afterWakeRecords = new ItemStore(session.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(wakeBoundaryData.AsSpan().SequenceEqual(beforeWakeRefusal) && beforeWakeRecords.Length == afterWakeRecords.Length &&
                beforeWakeRecords.Zip(afterWakeRecords).All(pair => pair.First.Key == pair.Second.Key &&
                    pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "C2 unsupported Huge Ogre wake state changed managed state before refusing.");
        Require(renderedMaps.Count == 28, "C2 native level-two scene fixture did not cover every distinct corridor and hallway map.");
        string actualDigest = Convert.ToHexStringLower(digest.GetHashAndReset());
        Require(actualDigest == LevelTwoMovementResultHash,
            $"C2 level-two movement digest {actualDigest} differs from native state, allocations and call traces.");
        Console.WriteLine("PASS Episode Two level-two corridor and hallway: 45 native movement steps and all28 revealed-map scenes match; noncaptured wake states refuse.");
    }

    static void RunLevelTwoEastRoomFixture(NeImage image, RecoveredEpisodeTwoStartWorld entryWorld)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-east-room-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        ushort[] actions = [.. Enumerable.Repeat((ushort)1, 9), .. Enumerable.Repeat((ushort)3, 11), 1, 1, 1, 1, 1, 1, 7, 7, 7, 7, 5, 5, 5, 3, 3, 3, 1, 1, 1, 1, 7, 7, 7, 5, 5, 5, 3, 3, 3, 3, 3, 5, 5, 5, 5, .. Enumerable.Repeat((ushort)7, 20)];
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("levelTwoEntryResultSha256").GetString() == LevelTwoEntryResultHash &&
                root.GetProperty("resultSha256").GetString() == LevelTwoEastRoomResultHash &&
                root.GetProperty("actions").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(actions) &&
                root.GetProperty("steps").GetArrayLength() == actions.Length,
            "Episode Two native east-room fixture identity or route changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two east-room instruction slice {slice.Name} changed.");
        }

        var branch = new EpisodeTwoStartSession(image, CopyWorld(entryWorld));
        ReplayNativeActorSteps(branch, image, root, LevelTwoEntryResultHash, LevelTwoEastRoomResultHash, verifyScene: true);
        JsonElement creeperMelee = root.GetProperty("creeperPlayerMelee");
        const string creeperMeleeSetupHash = "930a7a8137d827c53958c041dc2f2391dc0af9766fecc897c8b9c8fc195e1418";
        const string creeperMeleeResultHash = "d6b84959ff5a84db98faa13b62744c16bd95304f067f822eaa6f6375d8910064";
        Require(root.GetProperty("creeperPlayerMeleeSetupResultSha256").GetString() == creeperMeleeSetupHash &&
                creeperMelee.GetProperty("sourceDataSegmentSha256").GetString() ==
                    root.GetProperty("steps")[22].GetProperty("dataSegmentSha256").GetString() &&
                creeperMelee.GetProperty("resultSha256").GetString() == creeperMeleeResultHash &&
                creeperMelee.GetProperty("steps").GetArrayLength() == 1 &&
                creeperMelee.GetProperty("steps")[0].GetProperty("action").GetUInt16() == 7,
            "C2 native Carrion Creeper player-melee fixture identity or route changed.");
        foreach (JsonProperty slice in creeperMelee.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two Creeper-melee instruction slice {slice.Name} changed.");
        }
        var creeperMeleeBranch = new EpisodeTwoStartSession(image, CopyWorld(entryWorld));
        ReplayNativeActorSteps(creeperMeleeBranch, image, root, LevelTwoEntryResultHash, creeperMeleeSetupHash,
            verifyScene: true, stepCount: 23);
        ReplayNativeActorSteps(creeperMeleeBranch, image, creeperMelee,
            creeperMelee.GetProperty("sourceDataSegmentSha256").GetString()!, creeperMeleeResultHash,
            verifyScene: false);
        byte[] beforeUnsupportedScene = creeperMeleeBranch.World.Player.Data.ToArray();
        Reject(() => creeperMeleeBranch.Scene(),
            "Episode Two level-two scene rendering is recovered only for captured corridor, hallway, east-room-to-west-hallway, north-and-east west-room, and lethal Huge Ogre route states.");
        Require(creeperMeleeBranch.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedScene),
            "C2 unsupported Creeper-melee scene changed player state before refusing.");
        Require(creeperMeleeBranch.Snapshot().X == 23 && creeperMeleeBranch.Snapshot().Y == 12 &&
                creeperMeleeBranch.Snapshot().Clock == 0x8fd && creeperMeleeBranch.Snapshot().Health == 3 &&
                creeperMelee.GetProperty("steps")[0].GetProperty("statusCalls")[0][1].GetString() == "You missed the Carrion Creeper!" &&
                creeperMelee.GetProperty("steps")[0].GetProperty("statusCalls")[1][1].GetString() ==
                    "The Carrion Creeper attacks you 6 times and hits you 5 times!",
            "C2 Carrion Creeper player-melee result differs from the complete native fixture.");
        JsonElement creeperHitMelee = root.GetProperty("creeperPlayerHitMelee");
        Require(root.GetProperty("creeperPlayerHitMeleeSetupResultSha256").GetString() == LevelTwoCreeperHitSeedOneSetupHash &&
                creeperHitMelee.GetProperty("seed").GetUInt32() == 1 &&
                creeperHitMelee.GetProperty("sourceDataSegmentSha256").GetString() == "7b743e522a86e7b76999b0d1b0fdfc9eb89256e9dafeb8fdf375f407994e08cb" &&
                creeperHitMelee.GetProperty("resultSha256").GetString() == LevelTwoCreeperHitSeedOneResultHash &&
                creeperHitMelee.GetProperty("actions").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 7 }) &&
                creeperHitMelee.GetProperty("steps").GetArrayLength() == 1,
            "C2 native Carrion Creeper hit fixture identity or route changed.");
        foreach (JsonProperty slice in creeperHitMelee.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] bytes = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= bytes.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two Creeper-hit instruction slice {slice.Name} changed.");
        }
        var creeperHitBranch = new EpisodeTwoStartSession(image, CopyWorld(entryWorld));
        ReplayNativeActorSteps(creeperHitBranch, image, root, LevelTwoEntryResultHash, LevelTwoCreeperHitSeedOneSetupHash,
            verifyScene: false, stepCount: 23);
        BinaryPrimitives.WriteUInt32LittleEndian(creeperHitBranch.World.Player.Data.AsSpan(0x4FCA), 1);
        byte[] nativeCreeperHitInput = Convert.FromHexString(root.GetProperty("steps")[22].GetProperty("dataSegment").GetString()!);
        BinaryPrimitives.WriteUInt32LittleEndian(nativeCreeperHitInput.AsSpan(0x4FCA), 1);
        Require(Convert.ToHexStringLower(SHA256.HashData(nativeCreeperHitInput)) ==
                    creeperHitMelee.GetProperty("sourceDataSegmentSha256").GetString() &&
                BinaryPrimitives.ReadUInt32LittleEndian(creeperHitBranch.World.Player.Data.AsSpan(0x4FCA)) == 1,
            "C2 seeded Creeper-hit native input hash or managed RNG seed changed.");
        ReplayNativeActorSteps(creeperHitBranch, image, creeperHitMelee,
            creeperHitMelee.GetProperty("sourceDataSegmentSha256").GetString()!, LevelTwoCreeperHitSeedOneResultHash);
        Require(creeperHitBranch.Snapshot().X == 23 && creeperHitBranch.Snapshot().Y == 12 &&
                creeperHitBranch.Snapshot().Clock == 0x8fd && creeperHitBranch.Snapshot().Health == 2 &&
                creeperHitMelee.GetProperty("steps")[0].GetProperty("formatterCalls").EnumerateArray()
                    .Select(call => (call.GetProperty("nameId").GetUInt16(), call.GetProperty("messageId").GetUInt16()))
                    .SequenceEqual(new (ushort, ushort)[] { (503, 0x77), (503, 0xd3) }),
            "C2 Carrion Creeper seed-1 hit narrative or counterattack differs from native.");
        byte[] beforeUnsupportedHitScene = creeperHitBranch.World.Player.Data.ToArray();
        Reject(() => creeperHitBranch.Scene(),
            "Episode Two level-two scene rendering is recovered only for captured corridor, hallway, east-room-to-west-hallway, north-and-east west-room, and lethal Huge Ogre route states.");
        Require(creeperHitBranch.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedHitScene),
            "C2 unsupported Creeper-hit scene changed player state before refusing.");
        var unsupportedCreeperSeed = new EpisodeTwoStartSession(image, CopyWorld(creeperHitBranch.World));
        BinaryPrimitives.WriteUInt32LittleEndian(unsupportedCreeperSeed.World.Player.Data.AsSpan(0x4FCA), 2);
        byte[] beforeUnsupportedCreeperSeed = unsupportedCreeperSeed.World.Player.Data.ToArray();
        var beforeUnsupportedCreeperRecords = new ItemStore(unsupportedCreeperSeed.World, image).Records
            .OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => unsupportedCreeperSeed.Move(7),
            "C2 level-two movement is recovered only on its captured corridor, east-room route through the west-hallway return, and captured Huge Ogre and Carrion Creeper encounter routes.");
        var afterUnsupportedCreeperRecords = new ItemStore(unsupportedCreeperSeed.World, image).Records
            .OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(unsupportedCreeperSeed.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedCreeperSeed) &&
                beforeUnsupportedCreeperRecords.Length == afterUnsupportedCreeperRecords.Length &&
                beforeUnsupportedCreeperRecords.Zip(afterUnsupportedCreeperRecords).All(pair =>
                    pair.First.Key == pair.Second.Key && pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "C2 unsupported Creeper seed changed managed state before refusing.");
        byte[] data = branch.World.Player.Data;
        ItemStore actors = new(branch.World, image);
        byte[] creeper = actors.Records.Values.Single(record => record[1] == 95);
        byte[] ogre = actors.Records.Values.Single(record => record[1] == 19);
        Require(branch.Snapshot().X == 3 && branch.Snapshot().Y == 15 && branch.Snapshot().Clock == 0xdad &&
                branch.Snapshot().Health == 6 && BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA)) == 0xff8a6f42 &&
                data[0x4e2e] == 0 && creeper[10] == 0x0f && creeper[21] == 6 &&
                creeper[22] == 15 && creeper[23] == 13 && creeper[24] == 0xff && creeper[25] == 18 &&
                BinaryPrimitives.ReadUInt32LittleEndian(creeper.AsSpan(14)) == 0xdad &&
                ogre[10] == 0x0f && ogre[21] == 3 && ogre[22] == 14 && ogre[23] == 2 &&
                ogre[24] == 15 && ogre[25] == 3 && BinaryPrimitives.ReadUInt32LittleEndian(ogre.AsSpan(14)) == 0xddb,
            "C2 west-hallway route and species19 wake differ from the native state.");
        string northPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-west-north-oracle.json.gz"));
        using (var northFile = File.OpenRead(northPath))
        using (var northGzip = new GZipStream(northFile, CompressionMode.Decompress))
        using (JsonDocument northFixture = JsonDocument.Parse(northGzip))
        {
            JsonElement north = northFixture.RootElement;
            Require(north.GetProperty("sourceSha256").GetString() == SourceHash &&
                    north.GetProperty("eastRoomResultSha256").GetString() == LevelTwoEastRoomResultHash &&
                    north.GetProperty("sourceDataSegmentSha256").GetString() == root.GetProperty("steps")[root.GetProperty("steps").GetArrayLength() - 1].GetProperty("dataSegmentSha256").GetString() &&
                    north.GetProperty("resultSha256").GetString() == LevelTwoWestNorthResultHash &&
                    north.GetProperty("actions").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 1, 3, 4, 3, 3, 3, 3 }) &&
                    north.GetProperty("steps").GetArrayLength() == 7,
                "Episode Two west-room north fixture identity or source state changed.");
            foreach (JsonProperty slice in north.GetProperty("instructionSlices").EnumerateObject())
            {
                JsonElement info = slice.Value;
                byte[] code = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
                int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
                Require(offset >= 0 && length >= 0 && offset + length <= code.Length &&
                        Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                    $"Episode Two west-room instruction slice {slice.Name} changed.");
            }
            var northBranch = new EpisodeTwoStartSession(image, CopyWorld(branch.World));
            ReplayNativeActorSteps(northBranch, image, north, LevelTwoEastRoomResultHash, LevelTwoWestNorthResultHash, verifyScene: true);
            Require(northBranch.Snapshot().X == 9 && northBranch.Snapshot().Y == 15 && northBranch.Snapshot().Clock == 0xe5c &&
                    northBranch.Snapshot().Health == -1 && northBranch.Snapshot().DeathReason == "Killed by a Carrion Creeper" &&
                    BinaryPrimitives.ReadUInt32LittleEndian(northBranch.World.Player.Data.AsSpan(0x4FCA)) == 0xce4821b8,
                "C2 north-and-east west-room route or Carrion Creeper death differs from its native result.");
            byte[] deadNorthData = northBranch.World.Player.Data.ToArray();
            var deadNorthActors = new ItemStore(northBranch.World, image).Records.OrderBy(pair => pair.Key)
                .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
            Reject(() => northBranch.Move(7), "A dead Episode Two character cannot move.");
            var afterDeadNorthActors = new ItemStore(northBranch.World, image).Records.OrderBy(pair => pair.Key)
                .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
            Require(northBranch.World.Player.Data.AsSpan().SequenceEqual(deadNorthData) &&
                    deadNorthActors.Length == afterDeadNorthActors.Length &&
                    deadNorthActors.Zip(afterDeadNorthActors).All(pair => pair.First.Key == pair.Second.Key &&
                        pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
                "A dead C2 Carrion Creeper route move changed managed state before refusing.");
        }
        string followupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level2-west-ogre-oracle.json.gz"));
        using var followupFile = File.OpenRead(followupPath);
        using var followupGzip = new GZipStream(followupFile, CompressionMode.Decompress);
        using JsonDocument followupFixture = JsonDocument.Parse(followupGzip);
        JsonElement followup = followupFixture.RootElement;
        JsonElement finalRouteStep = root.GetProperty("steps")[root.GetProperty("steps").GetArrayLength() - 1];
        Require(followup.GetProperty("sourceSha256").GetString() == SourceHash &&
                followup.GetProperty("westReturnResultSha256").GetString() == LevelTwoEastRoomResultHash &&
                followup.GetProperty("sourceDataSegmentSha256").GetString() == finalRouteStep.GetProperty("dataSegmentSha256").GetString() &&
                followup.GetProperty("resultSha256").GetString() == LevelTwoWestOgreResultHash &&
                followup.GetProperty("actions").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 7, 1 }) &&
                followup.GetProperty("steps").GetArrayLength() == 2,
            "Episode Two west-hallway Huge Ogre fixture identity or source state changed.");
        ReplayNativeActorSteps(branch, image, followup, LevelTwoEastRoomResultHash, LevelTwoWestOgreResultHash, verifyScene: true);
        byte[] deadData = branch.World.Player.Data;
        Require(branch.Snapshot().X == 2 && branch.Snapshot().Y == 15 && branch.Snapshot().Clock == 0xdf8 &&
                branch.Snapshot().Health == 0 && branch.Snapshot().DeathReason == "Killed by a Huge Ogre",
            "C2 west-hallway Huge Ogre bump differs from the native death result.");
        byte[] beforeDeadData = deadData.ToArray();
        var beforeDeadRecords = new ItemStore(branch.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Reject(() => branch.Move(7), "A dead Episode Two character cannot move.");
        var afterDeadRecords = new ItemStore(branch.World, image).Records.OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();
        Require(deadData.AsSpan().SequenceEqual(beforeDeadData) && beforeDeadRecords.Length == afterDeadRecords.Length &&
                beforeDeadRecords.Zip(afterDeadRecords).All(pair => pair.First.Key == pair.Second.Key &&
                    pair.First.Item2.AsSpan().SequenceEqual(pair.Second.Item2)),
            "A dead C2 west-hallway character move changed the managed world before refusing.");
        Console.WriteLine("PASS Episode Two level-two route: 72 main-route moves, seven-step north/east Creeper death, three wall stops, species19 wake, Huge Ogre melee/death and one captured Creeper player-miss branch match native; post-death movement refuses unchanged.");
    }

    static void CompareLevelTwoScene(RecoveredSceneGraphics actual, JsonElement fixture, RecoveredEpisodeTwoStartWorld world,
        HashSet<string> renderedMaps)
    {
        byte[] data = world.Player.Data;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        string creatureHash = EpisodeTwoSceneGraphicsRecovery.CreatureRecordsHash(world, data);
        JsonElement frame = fixture.GetProperty("frames").EnumerateArray()
            .FirstOrDefault(candidate => candidate.GetProperty("mapSha256").GetString() == mapHash &&
                candidate.GetProperty("creatureRecordsSha256").GetString() == creatureHash);
        Require(frame.ValueKind != JsonValueKind.Undefined, "C2 managed level-two scene has no exact native map and actor frame.");
        renderedMaps.Add(mapHash);
        Require(actual.Scene.Width == 25 && actual.Scene.Height == 25 && actual.Scene.Start.X == data[0x4E23] &&
                actual.Scene.Start.Y == data[0x4E22] && actual.Scene.Cells.Count == 625,
            "C2 managed level-two scene dimensions, position or object count differs from native.");
        int objectCount = 0;
        for (int y = 0; y < 25; y++)
        for (int x = 0; x < 25; x++)
        {
            int mapOffset = 0x0CF2 + (y * 64 + x) * 3;
            SceneCell cell = actual.Scene.Cells[y * 25 + x];
            Require(cell.Terrain == data[mapOffset] && cell.Flags == data[mapOffset + 1] &&
                    cell.ObjectIndex == data[mapOffset + 2],
                $"C2 managed level-two scene cell ({x},{y}) differs from native state.");
            if (cell.ObjectIndex != 0) objectCount++;
        }
        Require(actual.Scene.Objects.Count == objectCount, "C2 managed level-two scene object positions differ from its native map.");

        List<SceneDraw> expectedOperations = [];
        foreach (JsonElement entry in frame.GetProperty("operations").EnumerateArray())
        {
            SceneDraw draw = EpisodeTwoSceneGraphicsRecovery.ReadOperation(entry);
            if (draw.Kind == 2 && draw.ResourceId is 0x143 or 0x144) continue;
            expectedOperations.Add(draw);
        }
        if ((data[0x4E20] & 1) == 0)
            expectedOperations.Add(new(2, checked((ushort)(0x144 - (data[0x4E28] == 0 ? 1 : 0))),
                checked((short)(data[0x4E23] * 32)), checked((short)(data[0x4E22] * 32)), 32, 32));
        Require(actual.Operations.SequenceEqual(expectedOperations), "C2 managed level-two native paint operations changed.");
    }

    static void CompareLevelTwoAllocations(RecoveredEpisodeTwoStartWorld world, NeImage image, JsonElement expected,
        IncrementalHash digest)
    {
        IReadOnlyDictionary<ushort, byte[]> actual = new ItemStore(world, image).Records;
        Require(actual.Count == expected.GetArrayLength(), "C2 level-two movement allocation count changed.");
        Span<byte> header = stackalloc byte[4];
        int index = 0;
        foreach (KeyValuePair<ushort, byte[]> record in actual.OrderBy(pair => pair.Key))
        {
            JsonElement native = expected[index++];
            Require(record.Key == native.GetProperty("handle").GetUInt16() &&
                    record.Value.Length == native.GetProperty("length").GetInt32() &&
                    record.Value.AsSpan().SequenceEqual(Convert.FromHexString(native.GetProperty("hex").GetString()!)),
                $"C2 level-two movement allocation {record.Key:x4} differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(header, record.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)record.Value.Length));
            digest.AppendData(header); digest.AppendData(record.Value);
        }
    }

    static void CompareState(ReadOnlySpan<byte> data, JsonElement expected, IncrementalHash digest)
    {
        foreach ((string name, int offset, int length) in Ranges)
        {
            byte[] bytes = data.Slice(offset, length).ToArray();
            Require(Convert.ToHexStringLower(bytes) == expected.GetProperty(name).GetString(), $"C2 movement {name} differs from native.");
            digest.AppendData(bytes);
        }
    }

    static void CompareHandlerData(ReadOnlySpan<byte> data, JsonElement expected)
    {
        foreach (JsonProperty range in expected.EnumerateObject())
        {
            int offset = Convert.ToInt32(range.Name, 16);
            byte[] bytes = Convert.FromHexString(range.Value.GetString()!);
            Require(data.Slice(offset, bytes.Length).SequenceEqual(bytes), $"C2 keep handler field {range.Name} changed.");
        }
    }

    static void AppendJson(IncrementalHash digest, JsonElement value)
    {
        using var encoded = new MemoryStream();
        using (var writer = new Utf8JsonWriter(encoded)) value.WriteTo(writer);
        digest.AppendData(encoded.GetBuffer().AsSpan(0, (int)encoded.Length));
    }

    static void Reject(Action action, string? expectedMessage = null)
    {
        try { action(); }
        catch (NotSupportedException ex) when (expectedMessage is null || ex.Message == expectedMessage) { return; }
        throw new InvalidDataException("Unrecovered C2 movement path was accepted.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
