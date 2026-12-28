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
    const string LevelOneStairRouteResultHash = "76ee7fc3cf26ccca38555c21f0845c80ebd17c9dcca528dbe3a59bd980de22e8";
    const string LevelOneStairEntryResultHash = "1b0738ed1248f885084b66548063b9e191e864509902e696ecd29b6e154303f3";
    const string LevelOneReturnResultHash = "475ba2242f520364f15b136f47b6d7f7ae25455145d4708071e586db52b62ec5";
    const string LevelOneRepeatDescentResultHash = "6cf5272a6223f70df7b54cb6bb1c06aac023413c857e42899d3426852f9057e1";
    const string LevelOneSecondReturnResultHash = "d47413e18caa3d2e9717c82e630d86717e161b3955c9e62a764bd5ee3346fe13";
    const string LevelOneNextDescentApproachResultHash = "a42765bca4f027a2867cf9e9236eedc0ac1a3497bc64df000b946253f773d5bb";
    const string LevelOneThirdDescentResultHash = "050f691cb1aa059e9d1e7c599a6fdb164bc2aa50167fd0363465274b91194017";
    const string LevelOneThirdReturnResultHash = "17abb721282744bb969b30e98f29b449b235f79d5ab94a6334c2b507785b315e";
    const string LevelOneFourthDescentResultHash = "0a45ad0532e1e129b41aaf10892d46731ba33e3a23dc2793b0bbcf49e2f78f06";
    const string LevelOneFourthReturnResultHash = "e607d2bdec5cb2caa6b91e64e4663b4b848a3eb1acba564e949fe2276d5860df";
    const string LevelOneFifthDescentResultHash = "708ad7cf477f379d1dd3bcb105ad0be049c0acd5616e7107a27290710ba92abe";
    const string LevelOneFifthReturnResultHash = "c1d2781483dff3ffead6d5fd292011e9aee7beafd60a9bb7cea2143add02107a";
    const string LevelOneSixthDescentResultHash = "1444873bfacf974fdc67e04aeb97d661c89e5d5d8bf520577e3570e0d8866c8f";
    const string LevelOneSixthReturnResultHash = "ce716c77833bf37e1cd3eae760eba6d26d31e056eca66a19978f8a71f5630a2d";
    const string LevelOneSeventhDescentResultHash = "6926c5abb1e00acfe43badeece8d3a7e815681ed36ac15c77238b0e129696785";
    const string LevelOneSeventhReturnResultHash = "c4821aafe42fd8cd2130df7c8169fe5186bc7edb9f412a9c623f0437d27ca6d8";
    const string LevelTwoEntryResultHash = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11";
    const string WandApproachResultHash = "cf9d3f49de6eadda5a473157ba9f874f2cc6a7df0bffd6d0b516bee6a15e502f";
    const string WandPickupResultHash = "d78a7890b6b5dc156c9f3fbcceeef308a598217ffd3337fe3e3fe9bb9461426f";
    const string RatManPursuitResultHash = "6af7d43a4d2898f8a602ebc923f3bb39bef64468bb01ab530e828090dd622ea5";
    const string RatManPursuitContinuationResultHash = "56929ada81cee9aa4a51a61c407d70413a9d2c59f4c7fe6d2e1ae3c65e056b79";
    const string LevelTwoMovementResultHash = "6ad46f707b20d22c8c24956760a7a8de6f287f80662caedc5a0e2b94047e9f9c";
    const string LevelTwoSouthReturnResultHash = "d6da3290aa325ad816a3ea471d83f58bc5d87225369b7a99fa80d04ca868adb6";
    const string LevelTwoReturnExitStepResultHash = "32afb0f0c11e068546144b68d05ee4768cc059bb009e505d0ddbccde54c63890";
    const string LevelTwoReentryResultHash = "b2190d26b10c83ad282c709cc67dedd082854857de041f087685b9abd0c161a5";
    const string LevelTwoReentryArchwayResultHash = "b4e5aca329e4c74c45c81b8e4f697f658a204cfa234a46b8c89ccee07fdfad6b";
    const string LevelTwoReentryCorridorResultHash = "b06890d194a68e6aec2b5f2f89187e6cf32f6cd4dc4ddb94c5265697d4182227";
    const string LevelTwoReentryNorthResultHash = "dd275fa53ae8b019c6a7cde37209c5f22ce5a31ac4b60cab3270f96f54561f91";
    const string LevelTwoReturnToLevelOneResultHash = "30822e02c066bcaa512c0f331dd2dd1f792ce039315e39c441b02ae483867c21";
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

    public static (EpisodeTwoStartSession Session, Action<DateTime> SetClock) Run(NeImage[] games)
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
        var itemStore = new ItemStore(actual, image);
        ushort bagHandle = itemStore.PlayerSlot(13);
        int floorCell = 0x0CF2 + (snapshot.Y * 64 + snapshot.X) * 3;
        byte floorIndex = actual.Player.Data[floorCell + 2];
        ushort floorHandle = floorIndex == 0 ? (ushort)0 : ItemStore.Word(actual.MapObjects[floorIndex], 2);
        Require(snapshot.Level == 0 && snapshot.Width == 48 && snapshot.Height == 48 && snapshot.Objects.Length == 33 &&
                snapshot.Attributes.AsSpan().SequenceEqual(new byte[] { 45, 45, 45, 45, 45, 45, 45, 45 }) &&
                snapshot.Map.AsSpan().SequenceEqual(actual.Player.Data.AsSpan(0x0CF2, 0x3000)) &&
                snapshot.Bag.Select(item => item.Handle).SequenceEqual(bagHandle == 0 ? [] : itemStore.Contents(bagHandle)) &&
                snapshot.Ground.Select(item => item.Handle).SequenceEqual(floorHandle == 0 ? [] : itemStore.Contents(floorHandle)) &&
                snapshot.Bag.All(item => item.Name.Length != 0) && snapshot.Ground.All(item => item.Name.Length != 0),
            "Episode Two session snapshot differs from the recovered native start world or item heap.");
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

        var revisit = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        revisit.World.Player.Data[0x4e36] = 1;
        EpisodeTwoMoveResult closed = revisit.Move(8);
        Require(closed.Moved && closed.State.Story is null && closed.Message == "The gate is closed",
            "C2 keep revisit must report the closed gate without reopening page 2.");
        using var revisitDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        CompareState(revisit.World.Player.Data, storyEvent.GetProperty("state"), revisitDigest);

        Require(eventSession.Move(4) is { Moved: true, State: { X: 28, Y: 23, Clock: 51 } } &&
                eventSession.Move(8) is { Moved: true, Message: "The gate is closed", State: { X: 27, Y: 22, Clock: 76, Story: null } },
            "C2 keep return after closing page 3 did not report the closed gate.");

        var southGate = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        Require(southGate.Move(7).State is { Story.Page: 2, X: 27, Y: 23, Clock: 26 } &&
                southGate.AdvanceStory().Story?.Page == 3 && southGate.AdvanceStory().Story is null,
            "The southern keep entrance did not open pages 2 and 3.");
        foreach (var (direction, x, y, tick, cursor) in new (ushort, int, int, uint, ushort)[]
                 { (3,28,23,51,3), (7,27,23,76,3), (1,27,22,101,5), (5,27,23,126,1) })
        {
            var step = southGate.Move(direction);
            Require(step.Moved && step.State.X == x && step.State.Y == y && step.State.Clock == tick &&
                    step.State.Story is null && step.Message == (x == 27 ? "The gate is closed" : null) &&
                    BinaryPrimitives.ReadUInt16LittleEndian(southGate.World.Player.Data.AsSpan(0x023a)) == cursor,
                $"C2 keep movement diverged at tick {tick}.");
        }

        var rewards = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        byte[] history = rewards.World.Player.Data;
        foreach (int page in new[] { 6, 15, 17, 19, 21, 24 }) history[0x4e34 + page] = 1;
        ItemStore.Put32(history, 0x4d68, 60000);
        foreach (ushort page in new ushort[] { 25, 22, 7 })
        {
            var visit = rewards.Move(7);
            history = rewards.World.Player.Data;
            Require(visit.State.Story?.Page == page && history[0x4e34 + page] == 1 &&
                    ItemStore.Read32(history, 0x4d68) == (page == 7 ? 70000u : 60000u),
                $"C2 keep page {page} priority or reward changed.");
            var closedPage = rewards.AdvanceStory();
            Require(closedPage.Story is null && (page == 25
                    ? closedPage is { X: 28, Y: 23, Clock: 51 }
                    : rewards.Move(3).Moved),
                $"Could not leave the keep after page {page}.");
        }
        Require(rewards.Move(7).Message == "The gate is closed" && ItemStore.Read32(rewards.World.Player.Data, 0x4d68) == 70000,
            "C2 keep replayed the rescue reward or opened the introduction after rescue.");

        var gateGift = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        gateGift.Move(7);
        gateGift.AdvanceStory();
        gateGift.AdvanceStory();
        ItemStore.Put32(gateGift.World.Player.Data, 0x4000, 1);
        ItemStore.Put32(gateGift.World.Player.Data, 0x4fca, 0x12345678);
        Require(gateGift.Move(1).State.Story?.Page == 13 && gateGift.AdvanceStory().Story is null &&
                gateGift.Move(5).State.Ground.Length == 1, "Could not return to the gift on the southern gate.");
        var gateStore = new ItemStore(gateGift.World, image);
        Require(Convert.ToHexStringLower(gateStore.Record(gateGift.Snapshot().Ground.Single().Handle)) ==
                "0904c8320000000083033200380c00000f0000000000030c000005000000000000000000000000000000" &&
                ItemStore.Read32(gateGift.World.Player.Data, 0x4fca) == 0x92c55619, "Gate reward modifier changed.");
        Require(gateGift.Pickup().State.Ground.Length == 0 &&
                gateGift.Move(3).Moved && gateGift.Move(7).Message == "The gate is closed", "Gate lost after pickup.");

        var gifts = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        foreach (var (page, hex) in new[] {
            (13, "090418790000000083033200380c00000f0000000000030c00000f000000000000000000000000000000"),
            (10, "0b05581b0000000083033200010c00000a0000000000020c000002000000000000000000000000000000") })
        {
            // Simulate the visited floor only during the event, without saving a dangling cache handle.
            int descriptor = page == 13 ? 0x4000 : 0x3f28;
            ItemStore.Put32(gifts.World.Player.Data, descriptor, 1);
            ItemStore.Put32(gifts.World.Player.Data, 0x4fca, 0);
            Require(gifts.Move(7).State.Story?.Page == page && gifts.AdvanceStory().Story is null,
                $"C2 keep gift page {page} was not shown.");
            ItemStore.Put32(gifts.World.Player.Data, descriptor, 0);
            var pile = new ItemStore(gifts.World, image);
            ushort giftRoot = ItemStore.Word(gifts.World.MapObjects[34], 2);
            Require(Convert.ToHexStringLower(pile.Record(pile.Contents(giftRoot).Single())) == hex &&
                    ItemStore.Read32(gifts.World.Player.Data, 0x4fca) == 1, $"C2 keep gift {page} differs from CASTLE2.");
            _ = gifts.Scene();
            var invalid = gifts.Snapshot().Map;
            invalid[(23 * 64 + 28) * 3 + 2] = 0;
            invalid[(23 * 64 + 29) * 3 + 2] = 34;
            Require(!EpisodeTwoStartAreaRecovery.MatchesTownWithPiles(EpisodeTwoStartAreaRecovery.Read(image), invalid, gifts.World.MapObjects),
                "A reward pile outside the keep approach bypassed town map validation.");
            gifts = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, gifts.EncodeApplicationSave()), false, false);
            _ = gifts.Scene();
            Require(gifts.Move(3).State.Ground.Length == 1 && gifts.Pickup().State.Ground.Length == 0,
                $"Could not collect C2 keep gift {page}.");
        }
        Require(gifts.Snapshot().Bag.Length == 2, "Keep gifts were not retained.");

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
        var freshLevelTwo = RunLevelTransitionFixture(image);
        RunLevelTwoEntryFixture(image);
        RunLevelTwoEncounterFixture(image);
        RunLevelTwoQueuedExpiryMovementFixture(image, freshLevelTwo.Session);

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
        return freshLevelTwo;
    }

    static (EpisodeTwoStartSession Session, Action<DateTime> SetClock) RunLevelTransitionFixture(NeImage image)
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

        // Original action dispatcher at the start and just across the northern connector.
        foreach (bool crossConnector in new[] { false, true })
        {
            var probe = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
            if (crossConnector)
            {
                foreach (ushort direction in approachActions) probe.Move(direction);
                probe.Move(1);
            }
            foreach (int spell in new[] { 21, 22 })
            {
                var caster = new EpisodeTwoStartSession(image, probe.World);
                var cast = caster.CastSpell(spell);
                string element = spell == 21 ? "Acid" : "Fear";
                Require(cast.State.Clock == (crossConnector ? 676u : 51u) && cast.State.Mana == 7 &&
                        cast.Messages.SequenceEqual([$"You feel more resistant to {element}!"]),
                    $"Fixed-area {element} resistance differs from CASTLE2.");
                var saved = EpisodeTwoApplicationSaveRecovery.CreateCold(image, caster.EncodeApplicationSave());
                Require(saved.Player.Data.AsSpan(0x4f1e, 6) is [11, 0, var type, 0, 255, 255] && type == spell + 17 &&
                        saved.Player.Data[spell == 21 ? 0x4a24 : 0x4a26] == 1,
                    $"Lost {element} resistance on fixed-area reload.");
                var resumed = new EpisodeTwoStartSession(image, saved);
                for (int day = 1; day <= 11; day++)
                {
                    var effectTurn = resumed.Move(42);
                    Require(effectTurn.State.Clock == cast.State.Clock + 600 * day &&
                            effectTurn.Message == (day == 11 ? $"You feel less resistant to {element}!" : null),
                        $"Fixed-area {element} expiry changed on day {day}.");
                }
                Require(resumed.World.Player.Data[spell == 21 ? 0x4a24 : 0x4a26] == 0,
                    $"Expired {element} resistance remained active.");
            }
            foreach (ushort action in new ushort[] { 59, 80 })
            {
                byte[] data = probe.World.Player.Data.ToArray();
                var rest = new EpisodeTwoStartSession(image, probe.World with { Player = probe.World.Player with { Data = data } });
                Require(!rest.Move(action).Moved, "Rest at full capacity spent time.");
                data[action == 59 ? 0x4e02 : 0x4e06]--;
                int steps = action == 59 ? 12 : crossConnector ? 59 : 60;
                for (int step = 1; step <= steps; step++)
                {
                    var turn = rest.Move(action);
                    Require(turn.Moved && turn.RestPending == (step < steps) && turn.Message is null,
                        $"Fixed-area rest {action} stopped incorrectly on step {step}.");
                }
                uint expectedClock = action == 59 ? (crossConnector ? 1226u : 601u) : (crossConnector ? 36026u : 36001u);
                var restored = rest.Snapshot();
                Require(restored.Clock == expectedClock && restored.Health == 10 && restored.Mana == 5 &&
                        (rest.World.Player.Data[0x4fcf] & 0x40) == 0 && restored.Map.AsSpan().SequenceEqual(probe.Snapshot().Map),
                    $"Fixed-area rest {action} differs from CASTLE2 after connector={crossConnector}.");
                _ = rest.EncodeApplicationSave();
            }
            byte[] expectedData = probe.World.Player.Data.ToArray();
            foreach (var (input, text) in new[] { (9, "No stairs up here"), (10, "No stairs down here") })
            {
                var response = probe.Move((ushort)input);
                Require(!response.Moved && response.Message == text && probe.World.Player.Data.AsSpan().SequenceEqual(expectedData),
                    $"Fixed-area stair input {input} should report missing stairs without spending time.");
            }
            BinaryPrimitives.WriteUInt32LittleEndian(expectedData.AsSpan(0x3d0a), crossConnector ? 1226u : 601u);
            expectedData[0x4d5b]++;
            var search = probe.Move(42);
            Require(string.IsNullOrEmpty(search.Message) && probe.World.Player.Data.AsSpan().SequenceEqual(expectedData),
                $"Fixed-area Search differs from the original after connector={crossConnector}.");
            _ = probe.Scene();
            _ = probe.EncodeApplicationSave();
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
                    levelOneScene.Operations.SequenceEqual(sceneRoot.GetProperty("operations").EnumerateArray().Select(EpisodeTwoSceneGraphicsRecovery.ReadOperation)) &&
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
        var freshLevelTwo = RunLevelOneStairRouteFixture(image, session);
        RunLevelOneMovementFixture(image, session);
        return freshLevelTwo;
    }

    static (EpisodeTwoStartSession Session, Action<DateTime> SetClock) RunLevelOneStairRouteFixture(NeImage image, EpisodeTwoStartSession levelOne)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level1-stair-route-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("transitionResultSha256").GetString() == TransitionResultHash &&
                root.GetProperty("resultSha256").GetString() == LevelOneStairRouteResultHash &&
                root.GetProperty("start").GetProperty("x").GetInt32() == 51 && root.GetProperty("start").GetProperty("y").GetInt32() == 39 &&
                root.GetProperty("target").GetProperty("x").GetInt32() == 12 && root.GetProperty("target").GetProperty("y").GetInt32() == 1 &&
                root.GetProperty("steps").GetArrayLength() == 77,
            "Episode Two native level1 stair route fixture identity or route changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] code = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= code.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two level1 stair instruction slice {slice.Name} changed.");
        }

        DateTime routeClock = new(2026, 10, 23, 10, 20, 30, 400);
        var branch = new EpisodeTwoStartSession(image, CopyWorld(levelOne.World), importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, readLocalClock: () => routeClock);
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(TransitionResultHash));
        Span<byte> header = stackalloc byte[3];
        int index = 0;
        foreach (JsonElement step in root.GetProperty("steps").EnumerateArray())
        {
            ushort action = step.GetProperty("action").GetUInt16();
            byte nativeReturn = step.GetProperty("nativeReturn").GetByte();
            Require(nativeReturn == 1, $"C2 native stair route step {index} no longer moves.");
            EpisodeTwoMoveResult moved = branch.Move(action);
            Require(moved.Moved, $"C2 level1 stair route step {index} did not move.");
            BinaryPrimitives.WriteUInt16LittleEndian(header, action);
            header[2] = nativeReturn;
            digest.AppendData(header);
            foreach ((string name, int offset, int length) in Ranges)
            {
                byte[] native = Convert.FromHexString(step.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                        $"C2 level1 stair route step {index} changed native {name}.");
                digest.AppendData(native);
            }
            AppendJson(digest, step.GetProperty("userCalls"));
            byte[] mapHash = SHA256.HashData(branch.World.Player.Data.AsSpan(0x0CF2, 0x3000));
            Require(Convert.ToHexStringLower(mapHash) == step.GetProperty("mapSha256").GetString(),
                $"C2 level1 stair route step {index} changed the native map.");
            digest.AppendData(mapHash);
            index++;
        }
        var snapshot = branch.Snapshot();
        string routeHash = Convert.ToHexStringLower(digest.GetHashAndReset());
        Require(routeHash == LevelOneStairRouteResultHash &&
                snapshot.Level == 1 && snapshot.X == 12 && snapshot.Y == 1 && branch.World.MapObjects.Count == 35,
            "C2 level1 stair route digest or final player state changed.");

        VerifyReturnedDescent(image, routeClock);
        RunLevelOneReturnFixture(image, levelOne, root.GetProperty("steps"));

        JsonElement entry = root.GetProperty("stairEntry");
        Require(entry.GetProperty("action").GetUInt16() == 1 && entry.GetProperty("nativeReturn").GetByte() == 1,
            "C2 native level-one stair connector result changed.");
        EpisodeTwoMoveResult descended = branch.Move(1);
        using IncrementalHash entryDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        entryDigest.AppendData(Convert.FromHexString(routeHash));
        BinaryPrimitives.WriteUInt16LittleEndian(header, 1);
        header[2] = 1;
        entryDigest.AppendData(header);
        foreach ((string name, int offset, int length) in Ranges)
        {
            byte[] native = Convert.FromHexString(entry.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 level-one stair descent changed native {name}.");
            entryDigest.AppendData(native);
        }
        foreach ((string name, int offset, int length) in new[]
                 { ("level", 0x0096, 2), ("levelDimensions", 0x0388, 4), ("levelTable", 0x3D96, 0x3F0) })
        {
            byte[] native = Convert.FromHexString(entry.GetProperty(name).GetString()!);
            Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                $"C2 level-one stair descent changed native {name}.");
            entryDigest.AppendData(native);
        }
        byte[] entryMap = Convert.FromHexString(entry.GetProperty("map").GetString()!);
        Require(descended.Moved && descended.State.Level == 2 && descended.State.X == 12 && descended.State.Y == 24 &&
                entryMap.Length == 0x3000 && branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(entryMap) &&
                Convert.ToHexStringLower(SHA256.HashData(entryMap)) == entry.GetProperty("mapSha256").GetString(),
            "C2 native level-one stair descent changed the level-two map or arrival position.");
        entryDigest.AppendData(entryMap);
        AppendJson(entryDigest, entry.GetProperty("userCalls"));
        var entryAllocations = branch.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(branch.World.ObjectHandles.Select(item => (Handle: item.Value, Record: branch.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement expectedAllocations = entry.GetProperty("allocations");
        Require(entryAllocations.Length == expectedAllocations.GetArrayLength(),
            "C2 native level-one stair descent allocation count changed.");
        Span<byte> allocationHeader = stackalloc byte[4];
        for (int i = 0; i < entryAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = entryAllocations[i];
            JsonElement expected = expectedAllocations[i];
            ushort expectedHandle = expected.GetProperty("handle").GetUInt16();
            ushort expectedLength = expected.GetProperty("length").GetUInt16();
            byte[] expectedRecord = Convert.FromHexString(expected.GetProperty("hex").GetString()!);
            Require(handle == expectedHandle && record.Length == expectedLength && record.AsSpan().SequenceEqual(expectedRecord),
                $"C2 level-one stair descent allocation {handle:x4} differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader[2..], checked((ushort)record.Length));
            entryDigest.AppendData(allocationHeader);
            entryDigest.AppendData(record);
        }
        Require(Convert.ToHexStringLower(entryDigest.GetHashAndReset()) == LevelOneStairEntryResultHash &&
                entry.GetProperty("resultSha256").GetString() == LevelOneStairEntryResultHash,
            "C2 continuous level-one stair route and descent digest differs from native.");
        Console.WriteLine("PASS Episode Two level-one to level-two route: 77 native floor moves and the stair descent match the level-two map and all64 heap records.");
        return (branch, value => routeClock = value);
    }

    static void VerifyReturnedDescent(NeImage image, DateTime clock)
    {
        EpisodeTwoStartSession Load(string name, DateTime? generation = null)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "../../../analysis/fixtures", name);
            using var stream = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
            using var save = new MemoryStream();
            stream.CopyTo(save);
            return new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, save.ToArray()),
                false, false, movementAllowed: true, readLocalClock: () => generation ?? clock, startupTimeZone: StartupClockRules.CompiledDefault);
        }
        var encounter = Load("fresh-kobold4.sav.gz");
        Require(encounter.Move(2).State is { X: 24, Y: 25, Clock: 3026, Health: 11 },
            "Level 4 approach to the Kobold changed.");
        foreach (var (direction, hp, tick, random, map) in new (ushort, int, uint, uint, string)[]
        {
            (3, 5, 3076, 0x1228787e, "b9cf3247bb1b188c6ecd7ae32f740f69ad6033cefedb455a711dc7e60877f50f"),
            (4, -4, 3126, 0xa95a7fd4, "5047e46a587aa2683cb71ac7c6cf5e7255a6cd3fbd24108735a2cda638813b34"),
        })
        {
            var state = encounter.Move(direction).State;
            byte[] combat = encounter.World.Player.Data;
            Require(state is { X: 24, Y: 25 } && state.Health == hp && state.Clock == tick &&
                ItemStore.Read32(combat, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(combat.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 4 Kobold and Rat-Man fight diverged at tick {tick}.");
        }

        // CASTLE2 clears the remembered row while retaining the column for species 9, 13 and 77.
        var pursuit = Load("fresh-rat-man5.sav.gz");
        foreach (var (direction, x, y, tick, random, map) in new (ushort, int, int, uint, uint, string)[]
        {
            (5, 49, 46, 3176, 0x33de9b0d, "f51471fa47c906f6905007a514fd4edf69091fee031ce02c72b07d061c1c460b"),
            (5, 49, 47, 3201, 0x11e3099b, "b33ccc38517f8e8d7871b52ff0423b57e9de72179deef54a463ef9e503132e8a"),
            (5, 49, 48, 3226, 0xc51309a1, "e0dd55ab4c7041c1dd196b3bd01953b5c4e4f2018eea16ba79f57f613b94280c"),
            (5, 49, 49, 3276, 0x7eb27e78, "6822b1fae77a6c70c1341fb5c751894eb165cc67408c45c1e82432c6724b78e7"),
            (6, 48, 50, 3301, 0x7eb27e78, "12a6ec903cd31aaffd675450033c435fd263811ab26e6c4d73340ebdd7a9151c"),
            (8, 47, 49, 3326, 0x7eb27e78, "660ba50c66c96a3be21f8798c85482700495af9561c491c89dd9d300ee5d3d94"),
            (1, 47, 48, 3351, 0x06e949c4, "cd7f8dc475186a1a82720f5e682143a2b85ad3a8eb8d50ac97b03a2964583d96"),
        })
        {
            var step = pursuit.Move(direction);
            byte[] pursuitData = pursuit.World.Player.Data;
            Require(step.Moved && step.State is { Level: 5, Health: 8 } && step.State.X == x && step.State.Y == y &&
                step.State.Clock == tick && ItemStore.Read32(pursuitData, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(pursuitData.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 5 pursuit diverged at tick {tick}.");
        }

        var goblin = Load("fresh-goblin6.sav.gz");
        for (int step = 0; step < 3; step++) Require(goblin.Move(5).Moved, "Level 6 Goblin approach blocked.");
        foreach (var (hp, tick, random, map) in new (int, uint, uint, string)[]
        {
            (4, 3501, 0x2a89b855, "8a6cb2e51135bc74f67ceed294afcbdb506843fc06b70d08a9885bfb14e71925"),
            (-2, 3551, 0x63e2ab23, "b3e178343e20a0717cedf90bca48b7265f53f8de6295b2239af587b3302983af"),
        })
        {
            var state = goblin.Move(5).State;
            byte[] combat = goblin.World.Player.Data;
            Require(state is { X: 4, Y: 4 } && state.Health == hp && state.Clock == tick &&
                ItemStore.Read32(combat, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(combat.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 6 Goblin Fighter combat diverged at tick {tick}.");
        }

        var west = Load("fresh-west7.sav.gz");
        foreach (char direction in "4446666777777777777777777777777777777766868686866")
        {
            var step = west.Move((ushort)(direction - '0'));
            Require(step.Moved, "Level 7 west stair approach blocked.");
            var scene = west.Scene();
            if (step.State.Clock == 6826)
            {
                var tile = scene.Operations.Where(draw => draw.X == 15 * 32 && draw.Y == 58 * 32);
                Require(tile.Select(draw => (draw.Kind, draw.ResourceId)).SequenceEqual<(byte, ushort)>([(1, 0x9200), (2, 11)]),
                    "Level 7 tile 33 differs from CASTLE2 1088:089e.");
            }
        }
        Require(west.Snapshot() is { X: 5, Y: 59, Clock: 7076 }, "Level 7 west stair changed.");

        var wolf = Load("fresh-wolf-man9.sav.gz");
        foreach (char direction in "3333346777777776767777777777877777777777777887688811111111112333333322333344")
            wolf.Move((ushort)(direction - '0'));
        Require(wolf.Snapshot() is { X: 23, Y: 44, Health: 5, Clock: 13701 }, "Level 9 Wolf-Man approach changed.");
        Require(wolf.Move(4).State is { X: 23, Y: 44, Health: 0, Clock: 13751 } &&
            ItemStore.Read32(wolf.World.Player.Data, 0x4fca) == 0x6a70061f &&
            Convert.ToHexStringLower(SHA256.HashData(wolf.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8696be9ea1a678c42aaa175596cd7a6350567e625270e0bf811d814d23b2a698",
            "Level 9 Wolf-Man counterattack differs from CASTLE2.");

        var glyph = Load("fresh-wolf-man9.sav.gz");
        foreach (char direction in "333332111122218887777777777777781111111888111111111111")
            glyph.Move((ushort)(direction - '0'));
        Require(glyph.Snapshot() is { X: 33, Y: 21, Health: 11, Mana: 3, Clock: 13151 } &&
            ItemStore.Read32(glyph.World.Player.Data, 0x4fca) == 0x792ce3ec &&
            Convert.ToHexStringLower(SHA256.HashData(glyph.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9db3a833e1ca7d5263f3fb2fc5f0dbecdbd5c79a08d0df59979721462fd86194",
            "Level 9 mana glyph differs from CASTLE2.");

        var bearFight = Load("fresh-cave-bear10.sav.gz");
        foreach (char direction in "33333211111")
            bearFight.Move((ushort)(direction - '0'));
        foreach (var (hp, tick, random, map) in new (int, uint, uint, string)[]
        {
            (13, 16226, 0xd003caea, "04bccb21aa637a2f144f60b318094cf89d58862ff374dc0f7f9d785fa13048da"),
            (8, 16276, 0xf5ef4517, "cbcf2244ebc69827d18012e490bf828522c2b9f47187dc0cc100691d0b4ca8ea"),
            (0, 16326, 0x49d75eb2, "725afa8bcaa2766d6d527f9b45d773b5c17e94acf503e8b2b2300b7d5852991e"),
        })
        {
            var state = bearFight.Move(1).State;
            byte[] combat = bearFight.World.Player.Data;
            Require(state is { X: 22, Y: 34 } && state.Health == hp && state.Clock == tick &&
                ItemStore.Read32(combat, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(combat.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 10 Cave Bear combat diverged at tick {tick}.");
        }

        var viperFight = Load("fresh-cave-bear10.sav.gz");
        foreach (char direction in "3333321111") viperFight.Move((ushort)(direction - '0'));
        viperFight.CastSpell(4);
        foreach (char direction in "111888") viperFight.Move((ushort)(direction - '0'));
        Require(viperFight.Move(8).State is { X: 25, Y: 31, Health: 13, Clock: 16426 } &&
            ItemStore.Read32(viperFight.World.Player.Data, 0x4fca) == 0xe3bf4a87 &&
            Convert.ToHexStringLower(SHA256.HashData(viperFight.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "367a7b50eda1ab08cb22455db85e2ee8bdd7cb57c2731248007272c396bc2594",
            "Level 10 Viper follow-up differs from CASTLE2.");

        foreach (var (route, tick, random, map) in new (string, uint, uint, string)[]
        {
            ("p", 20251, 0x16d0ab20, "31fb7ba4afa0fd0f112e862fa355606b9f40dbe36b99cc8dad7232df268bc9f6"),
            ("111122211", 20426, 0xe03cf4f5, "a6bd4a492444c7fae5fffc9193e3020e678574fb3dc189442f24da3785ead265"),
        })
        {
            var wander = Load("fresh-wander13.sav.gz");
            if (route == "p") wander.CastSpell(4);
            else foreach (char direction in route) wander.Move((ushort)(direction - '0'));
            byte[] floor = wander.World.Player.Data;
            Require(wander.Snapshot().Clock == tick && ItemStore.Read32(floor, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(floor.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 13 species 21 movement differs from CASTLE2 at tick {tick}.");
        }

        var sleepGas = Load("fresh-wander13.sav.gz");
        foreach (char direction in "111122211") sleepGas.Move((ushort)(direction - '0'));
        Require(sleepGas.Move(1).State is { X: 28, Y: 29, Health: -6, Clock: 21051 } &&
            ItemStore.Read32(sleepGas.World.Player.Data, 0x4fca) == 0x8da3664c &&
            Convert.ToHexStringLower(SHA256.HashData(sleepGas.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ef70fdae8414dadf989e92c99e4bfba3927aa762ff342134401ff57e97397632",
            "Level 13 Evil Warrior failed to acquire the sleeping player during the gas delay.");

        foreach (var (route, hp, tick, random, map) in new (string, int, uint, uint, string)[]
        {
            ("rest", -15, 20626, 0xd1f00336, "efa2a0136a3a9165ed28e9a7bd44efccafcd1f2b34d36ab43790be2d4f0af73c"),
            ("phase", 5, 20626, 0x81606f9c, "0fbb875242c201a875ce0da36bb0234504e0176837b3cc72379a8545e763353b"),
            ("87", 5, 20626, 0x81606f9c, "512b48f370802421a905295d41784ca3f6fabd6750a0c1ec6528fbd60accb20c"),
            ("876677", 5, 20726, 0x9984d5ca, "a9a47a3ff993a5f8a2431ea5da2693abaeb203fe3ebb7a1f24d402de79053eeb"),
        })
        {
            var giant = Load("fresh-giant14.sav.gz");
            if (route == "rest") giant.Move(80);
            else if (route == "phase") giant.CastSpell(4);
            else foreach (char direction in route) giant.Move((ushort)(direction - '0'));
            byte[] floor = giant.World.Player.Data;
            var state = giant.Snapshot();
            Require(state.Clock == tick && state.Health == hp && ItemStore.Read32(floor, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(floor.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 14 Fire Giant stair encounter differs from CASTLE2 on {route}.");
        }

        var stairBear = Load("fresh-giant14.sav.gz");
        foreach (char direction in "876677777787777655543333333333333333333344444") stairBear.Move((ushort)(direction - '0'));
        foreach (var (hp, tick, random, map) in new (int, uint, uint, string)[]
        {
            (2, 21751, 0xdde790bd, "1d5079dc1453b10969a847c7ab348045f363df7e803aedb0280c1ccc3c65cee1"),
            (-1, 21801, 0x07f8df84, "94cf6b876ef62a3853b0350e38e91765cca5f5dd1ac06b76493bc005c2711d91"),
        })
        {
            var state = stairBear.Move(4).State;
            byte[] combat = stairBear.World.Player.Data;
            Require(state is { X: 57, Y: 42 } && state.Health == hp && state.Clock == tick &&
                ItemStore.Read32(combat, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(combat.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 14 Cave Bear combat diverged at tick {tick}.");
        }

        var trail = Load("fresh-bear-trail15.sav.gz");
        foreach (char direction in "87777777778111211111112218112333333333344") trail.Move((ushort)(direction - '0'));
        Require(trail.Snapshot() is { X: 37, Y: 33, Health: 16, Mana: 6, Clock: 29976 } &&
            ItemStore.Read32(trail.World.Player.Data, 0x4fca) == 0xbd5f669b &&
            Convert.ToHexStringLower(SHA256.HashData(trail.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7a61dabab3c5894e3050b9f2bc65339d79d77979f73626fb507a971cc61392ca",
            "Level 15 Cave Bear pursuit differs from CASTLE2.");
        Require(trail.Move(3).State is { X: 38, Y: 33, Health: 17, Mana: 3, Clock: 30001 } &&
            ItemStore.Read32(trail.World.Player.Data, 0x4fca) == 0x86dbeea1 &&
            Convert.ToHexStringLower(SHA256.HashData(trail.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9688b3e80350e5efc522b6a04b4b4a7789f5585faa34c27c423c6155a7d6e94b",
            "Level 15 mana glyph differs from CASTLE2.");

        var coldGlyph = Load("fresh-cold17.sav.gz");
        Require(coldGlyph.Move(7).State is { X: 41, Y: 45, Health: 10, Mana: 5, Clock: 34026 } &&
            ItemStore.Read32(coldGlyph.World.Player.Data, 0x4fca) == 0x69b7ec29 &&
            Convert.ToHexStringLower(SHA256.HashData(coldGlyph.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "045e31a2e7d943e3f124511d4aa117774b356656909d553fce4d147113ba8a6e",
            "Level 17 cold glyph differs from CASTLE2.");

        var dragonFight = Load("fresh-dragon18.sav.gz");
        foreach (char direction in "555555444344432222") dragonFight.Move((ushort)(direction - '0'));
        foreach (var (hp, tick, random, map) in new (int, uint, uint, string)[]
        {
            (1, 37951, 0xdc40abcd, "71d5b110eb93ae0bc09b137225ba469e5c2176d2e68262724fe4cff736017dc1"),
            (-13, 38001, 0x1d4d37e0, "0777221b20c19ff1cbb9b2ac2de8163159d9b4e54ff43ffde000abe90dc509e3"),
        })
        {
            var state = dragonFight.Move(2).State;
            byte[] combat = dragonFight.World.Player.Data;
            Require(state is { X: 27, Y: 49 } && state.Health == hp && state.Clock == tick &&
                ItemStore.Read32(combat, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(combat.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 18 dragon combat diverged at tick {tick}.");
        }

        var elementalFight = Load("fresh-elemental19.sav.gz");
        elementalFight.CastSpell(4);
        elementalFight.Move(8);
        elementalFight.CastSpell(4);
        foreach (char direction in "111111122") elementalFight.Move((ushort)(direction - '0'));
        foreach (var (hp, tick, random, map) in new (int, uint, uint, string)[]
        {
            (7, 38226, 0x5e2eb913, "ea204629d9bbf0b1e90e6b5fc18988321946d807d0a48f6774f3f94b37c343f3"),
            (-21, 38276, 0xe3a2f0de, "9203ad4344692781160360931ebdcd574930631bbe3f89be0fc69d4f6ebd0165"),
        })
        {
            var state = elementalFight.Move(2).State;
            byte[] combat = elementalFight.World.Player.Data;
            Require(state is { X: 28, Y: 35 } && state.Health == hp && state.Clock == tick &&
                ItemStore.Read32(combat, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(combat.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 19 elemental combat diverged at tick {tick}.");
        }

        var blueFight = Load("fresh-blue22.sav.gz");
        const string blueApproach = "222333333332222";
        foreach (char direction in blueApproach) blueFight.Move((ushort)(direction - '0'));
        var blueTurn = blueFight.Move(2).State;
        byte[] blueData = blueFight.World.Player.Data;
        Require(blueTurn is { X: 16, Y: 53, Health: 7, Clock: 42576 } &&
            ItemStore.Read32(blueData, 0x4fca) == 0x3aaf27df &&
            Convert.ToHexStringLower(SHA256.HashData(blueData.AsSpan(0xcf2, 0x3000))) ==
                "f4377e02310499be4dca93c6c33dfa2b892066d964c09d542e3684733de4f982",
            "Level 22 Very Old Blue Dragon melee diverged.");

        var devilPursuit = Load("fresh-blue22.sav.gz");
        foreach (char direction in blueApproach) devilPursuit.Move((ushort)(direction - '0'));
        devilPursuit.CastSpell(4);
        foreach (char direction in "11111112") devilPursuit.Move((ushort)(direction - '0'));
        foreach (var (moves, tick, hp, random, map) in new (int, uint, int, uint, string)[]
        {
            (1, 42801, 19, 0x1edfe41a, "b765e03356238d3724a70bab39d5682b6df35e8054f51d39c51a7253ba0f692d"),
            (1, 42826, 19, 0x65f091f8, "6b9afd2cbd6e51cc0493faabb10804317e3666afd87b702800d3ec5eeea461be"),
            (7, 43026, 14, 0x52d57a4a, "eab5274e50e3fd02b2d619a7e3bfa598a993942509aab3536cb0a07115eec911"),
            (2, 43076, 14, 0x837e72bf, "49d8cb8a0355bb69c3c8ac34638f499ac0664bd4c000f1b45b42f6123d013cc8"),
            (1, 43101, 14, 0x2ad495f4, "236e59084b15fd18e8a4507be2c68bb27291941743caaa7cb744d6d6deca00f6"),
            (4, 43201, 15, 0x86ebf6cc, "83ef53bf325c9f9ac06e674312f79a9f59d1601f95093edc59a33f4477b9ce31"),
        })
        {
            for (int i = 1; i < moves; i++) devilPursuit.Move(2);
            var turn = devilPursuit.Move(2).State;
            byte[] devilData = devilPursuit.World.Player.Data;
            Require(turn.Health == hp && turn.Clock == tick && ItemStore.Read32(devilData, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(devilData.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 22 pursuit diverged at tick {tick}.");
        }

        var iceballTurn = devilPursuit.Move(3).State;
        byte[] iceballData = devilPursuit.World.Player.Data;
        Require(iceballTurn is { X: 41, Y: 19, Health: -4, Clock: 43251 } &&
            ItemStore.Read32(iceballData, 0x4fca) == 0xb3bc0379 &&
            Convert.ToHexStringLower(SHA256.HashData(iceballData.AsSpan(0xcf2, 0x3000))) ==
                "6b6425eac72daa3cf489e0f65c0a7519236040281367d6ac080f6f74e471510c",
            "Level 22 lethal iceball diverged.");

        var giantFight = Load("fresh-blue22.sav.gz");
        foreach (char direction in blueApproach) giantFight.Move((ushort)(direction - '0'));
        giantFight.CastSpell(4);
        foreach (char direction in "11111112222222222222222") giantFight.Move((ushort)(direction - '0'));
        giantFight.CastSpell(4);
        foreach (char direction in "678") giantFight.Move((ushort)(direction - '0'));
        var giantTurn = giantFight.Move(8).State;
        byte[] giantData = giantFight.World.Player.Data;
        Require(giantTurn is { X: 45, Y: 20, Health: -11, Clock: 43351 } &&
            ItemStore.Read32(giantData, 0x4fca) == 0x79e07493 &&
            Convert.ToHexStringLower(SHA256.HashData(giantData.AsSpan(0xcf2, 0x3000))) ==
                "2863a0c15a2c559216e8d33878ccf06534abcc3574049655eb441b2f1fe0d2a5",
            "Level 22 Frost Giant melee on the stairs diverged.");

        var frostRestart = Load("fresh-frost22.sav.gz");
        frostRestart.Move(2);
        frostRestart.Move(6);
        var frostTurn = frostRestart.Move(6).State;
        byte[] frostData = frostRestart.World.Player.Data;
        Require(frostTurn is { X: 44, Y: 19, Health: 7, Clock: 43301 } &&
            ItemStore.Read32(frostData, 0x4fca) == 0x5425334b &&
            Convert.ToHexStringLower(SHA256.HashData(frostData.AsSpan(0xcf2, 0x3000))) ==
                "a130b86a0050c7ccd9831395527316048912809129a0d10fc309cc5886092487",
            "Level 22 Frost Giant turn after loading diverged.");

        var frostFollower = Load("fresh-frost23.sav.gz");
        foreach (char direction in "555434334333") frostFollower.Move((ushort)(direction - '0'));
        byte[] followerData = frostFollower.World.Player.Data;
        Require(ItemStore.Read32(followerData, 0x4fca) == 0x104902c8 &&
            Convert.ToHexStringLower(SHA256.HashData(followerData.AsSpan(0xcf2, 0x3000))) ==
                "26a2ebd1b603b57ea3820258c40887ee26c06b2ac2f59016f4fae015a3d0d84e",
            "Level 23 Frost Giant pursuit after descending diverged.");

        var chase25 = Load("fresh-pursuit25.sav.gz");
        foreach (char direction in "4445543222333333") chase25.Move((ushort)(direction - '0'));
        var chaseTurn = chase25.Move(3).State;
        byte[] chaseData = chase25.World.Player.Data;
        Require(chaseTurn is { X: 23, Y: 23, Health: 9, Clock: 44576 } &&
            ItemStore.Read32(chaseData, 0x4fca) == 0x26d87b1a &&
            Convert.ToHexStringLower(SHA256.HashData(chaseData.AsSpan(0xcf2, 0x3000))) ==
                "2ea2f02efa8b1bc66a27b8521e773d647d71fe2e26b7776476121200462f0f75",
            "Level 25 pursuit diverged after losing sight of the player.");

        var whiteFight = Load("fresh-pursuit25.sav.gz");
        foreach (char direction in "4445543222333333") whiteFight.Move((ushort)(direction - '0'));
        whiteFight.CastSpell(4);
        for (int i = 0; i < 13; i++) whiteFight.Move(42);
        foreach (char direction in "111111222") whiteFight.Move((ushort)(direction - '0'));
        var whiteTurn = whiteFight.Move(2).State;
        byte[] whiteData = whiteFight.World.Player.Data;
        Require(whiteTurn is { X: 27, Y: 6, Health: -37, Clock: 52676 } &&
            ItemStore.Read32(whiteData, 0x4fca) == 0x8213854d &&
            Convert.ToHexStringLower(SHA256.HashData(whiteData.AsSpan(0xcf2, 0x3000))) ==
                "a70d20a11501f5eb09074034741de702d71f0c25eb60409dfa178fc70e39bb08",
            "Level 25 Ancient White Dragon melee diverged.");

        var chase26 = Load("fresh-pursuit26.sav.gz");
        foreach (char direction in "6688878") chase26.Move((ushort)(direction - '0'));
        var westTurn = chase26.Move(1).State;
        byte[] westData = chase26.World.Player.Data;
        Require(westTurn is { X: 45, Y: 24, Health: 19, Clock: 53576 } &&
            ItemStore.Read32(westData, 0x4fca) == 0x78649404 &&
            Convert.ToHexStringLower(SHA256.HashData(westData.AsSpan(0xcf2, 0x3000))) ==
                "2f67fe202e6d06e166e2f9cd2b0329a42f87bc373d4e4a898417088429c86ad5",
            "Level 26 pursuit west of the stairs diverged.");

        foreach (var (tick, hp, random, map) in new (uint, int, uint, string)[]
        {
            (53826, 19, 0xaf11b529, "23f6aab8ed119140e5fb8282941b55c5e34cac2d7e2ecb6a86352bfa4d0abe4c"),
            (53876, 11, 0x210b7253, "3b257d0ad2432fc003b4f4871df5adf359796e96f4112a524f5d4d15479672eb"),
        })
        {
            var searchTurn = chase26.Move(42).State;
            Require(searchTurn.Clock == tick && searchTurn.Health == hp &&
                ItemStore.Read32(chase26.World.Player.Data, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(chase26.World.Player.Data.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 26 Search interruption diverged at tick {tick}.");
        }

        var return25 = Load("fresh-pursuit26.sav.gz");
        var ascent = return25.Move(9).State;
        byte[] ascentData = return25.World.Player.Data;
        Require(ascent is { Level: 25, X: 56, Y: 6, Health: 19, Clock: 53401 } &&
            ItemStore.Read32(ascentData, 0x4fca) == 0x673eaacc &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData.AsSpan(0xcf2, 0x3000))) ==
                "185cfd0705e1281900319aff33c472b98ef6def5cacdba7cf8439b2a82c017c6",
            "Level 25 stair return diverged with a pursuing Spiked Devil.");

        foreach (var (tick, hp, random, map) in new (uint, int, uint, string)[]
        {
            (53451, 19, 0x86a7215d, "393c526097f7c34021530d08fa4cec0bb0cbb1b75c2a03559fe4c22cc8ff6ca1"),
            (53501, 11, 0x365e36a4, "2da0c16839d20bb21487c047e8de073d0c7b9b215bc91eb8caec4d775d8232ff"),
            (53551, 8, 0x24e6cbfe, "b4e5cb8a8d41d4bfb9a63faf652e54cf1c955c451a87f6e0b873ab2a051941e8"),
            (53601, 1, 0x281c3023, "3c6acda7e8f3570e7abe232920f456121ab401403fd443e65879b7ee228682eb"),
            (53651, -5, 0x7983cf54, "ebbf764db9d7e84ec6e07e5462bff33be586bfe2ea53817593c010c5b857922f"),
        })
        {
            var rest = return25.Move(80);
            byte[] restData = return25.World.Player.Data;
            Require(!rest.RestPending && rest.State.Clock == tick && rest.State.Health == hp &&
                ItemStore.Read32(restData, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(restData.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 25 Cave Bear stair attack diverged at tick {tick}.");
        }

        var remembered26 = Load("fresh-pursuit26.sav.gz");
        remembered26.Move(5);
        remembered26.Move(6);
        remembered26.Move(8);
        byte[] rememberedData = remembered26.World.Player.Data;
        Require(ItemStore.Read32(rememberedData, 0x4fca) == 0x93f71eaa &&
            Convert.ToHexStringLower(SHA256.HashData(rememberedData.AsSpan(0xcf2, 0x3000))) ==
                "05b2335683777a340b641da4b98656695fc5f452acaae9965b1472d9d6a1aef0",
            "Level 26 Very Old White Dragon lost its remembered target.");

        foreach (char direction in "7887711") remembered26.Move((ushort)(direction - '0'));
        var interrupted26 = remembered26.Move(42).State;
        rememberedData = remembered26.World.Player.Data;
        Require(interrupted26 is { Clock: 53926, Health: 19 } &&
            ItemStore.Read32(rememberedData, 0x4fca) == 0x9cdfb99c &&
            Convert.ToHexStringLower(SHA256.HashData(rememberedData.AsSpan(0xcf2, 0x3000))) ==
                "b37c276032cabccdd2fda8bbe326d1e0339be1c3c113d3d329e224633ab1804a",
            "Level 26 Search should be interrupted before revealing the door.");

        var trap26 = Load("fresh-pursuit26.sav.gz");
        foreach (char direction in "66888775") trap26.Move((ushort)(direction - '0'));
        var trapTurn26 = trap26.Move(5).State;
        byte[] trapData26 = trap26.World.Player.Data;
        Require(trapTurn26 is { X: 45, Y: 28, Health: -5, Clock: 54201 } &&
            ItemStore.Read32(trapData26, 0x4fca) == 0x4873c390 &&
            Convert.ToHexStringLower(SHA256.HashData(trapData26.AsSpan(0xcf2, 0x3000))) ==
                "4029c5e87c0dbe1c1149753bf7a8bb7711417805a45e3cd6e6a40de5797c5a53",
            "Level 26 trap delay diverged south of the secret door.");

        var hill27 = Load("fresh-hill27.sav.gz");
        var rest27 = hill27.Move(80);
        byte[] hillData27 = hill27.World.Player.Data;
        Require(!rest27.RestPending && rest27.State is { X: 39, Y: 6, Health: 7, Clock: 54326 } &&
            ItemStore.Read32(hillData27, 0x4fca) == 0x739c4182 &&
            Convert.ToHexStringLower(SHA256.HashData(hillData27.AsSpan(0xcf2, 0x3000))) ==
                "9ea5640c0f27cd5255b3a3876148b97ed0ff709daca78b470362f3dd8adcb15c",
            "Level 27 Hill Giant mana rest interruption diverged.");

        var wight27 = Load("fresh-hill27.sav.gz");
        wight27.Move(5);
        wight27.Move(7);
        var wightTurn = wight27.Move(7).State;
        byte[] wightData = wight27.World.Player.Data;
        Require(wightTurn is { X: 38, Y: 7, Health: 0, Clock: 54401 } &&
            ItemStore.Read32(wightData, 0x4fca) == 0x050493b6 &&
            Convert.ToHexStringLower(SHA256.HashData(wightData.AsSpan(0xcf2, 0x3000))) ==
                "ca7e071523a1e13bdb6a69ce4da1ae6f81004a015f24fc8ad326d3ee00559d42",
            "Level 27 Barrow Wight melee diverged.");

        var west27 = Load("fresh-hill27.sav.gz");
        foreach (char direction in "55424818674488453288677777777777") west27.Move((ushort)(direction - '0'));
        byte[] west27Data = west27.World.Player.Data;
        Require(west27.Snapshot() is { X: 27, Y: 7, Health: 11, Clock: 55101 } &&
            ItemStore.Read32(west27Data, 0x4fca) == 0x62f95076 &&
            Convert.ToHexStringLower(SHA256.HashData(west27Data.AsSpan(0xcf2, 0x3000))) ==
                "a9c907521afd8a348bb6b782a1a079608c41d74f614ed5c2535e11695b1d67d4",
            "Level 27 Hill Giant pursuit diverged at the blocked doorway.");

        foreach (var (tick, hp, random, map) in new (uint, int, uint, string)[]
        {
            (55126, 11, 0x3b316c7f, "6cbc0b458ed20c94e2d99d751ca95ca77478ee6c5f362229a21d3ca71f9845c2"),
            (55751, 9, 0xe96094d4, "2303431bda0fc5d3647c3236e9789120d9db12d5cc73db61f5e4599c3b4d39ff"),
        })
        {
            var turn = west27.Move(7).State;
            byte[] gasData = west27.World.Player.Data;
            Require(turn.Clock == tick && turn.Health == hp && ItemStore.Word(gasData, 0x40c) != 0 &&
                ItemStore.Read32(gasData, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(gasData.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 27 poison and sleep traps diverged at tick {tick}.");
        }

        Require(Convert.ToHexStringLower(west27.World.Player.Data.AsSpan(0x4dee, 20)) ==
            "3c3c3c32343c362ff800fafd0000000000000000",
            "Level 27 Barrow Wight attribute drain during sleep diverged.");

        var phase27 = Load("fresh-hill27.sav.gz");
        foreach (char command in "545p33p5487p")
        {
            if (command == 'p') phase27.CastSpell(4, continueOverdraw: true);
            else phase27.Move((ushort)(command - '0'));
        }
        byte[] phaseData27 = phase27.World.Player.Data;
        Require(phase27.Snapshot() is { X: 56, Y: 16, Health: 17, Clock: 54651 } &&
            ItemStore.Read32(phaseData27, 0x4fca) == 0xf3005a16 &&
            Convert.ToHexStringLower(SHA256.HashData(phaseData27.AsSpan(0xcf2, 0x3000))) ==
                "5565dbbb2dc5fd779cc11c4239a675c0d5863a52bc91d0b8685ca25a9cfa516f",
            "Level 27 Hill Giant lost sight between movement turns before Phase Door.");

        var phaseReturn25 = Load("fresh-return25.sav.gz");
        foreach (char command in "prrrrp")
            phaseReturn25.CastSpell(command == 'p' ? (ushort)4 : (ushort)21, continueOverdraw: true);
        byte[] returnData25 = phaseReturn25.World.Player.Data;
        Require(phaseReturn25.Snapshot() is { X: 54, Y: 12, Health: 22, Clock: 370376 } &&
            ItemStore.Read32(returnData25, 0x4fca) == 0x3bdd1303 &&
            Convert.ToHexStringLower(SHA256.HashData(returnData25.AsSpan(0xcf2, 0x3000))) ==
                "9fc360c6224413004041d8f773b31da171c766c465a852a6f5d441785e68f25e",
            "Level 25 species 52 failed to move east with only the remembered X coordinate.");

        var ascent24 = Load("fresh-return25.sav.gz");
        foreach (char command in "66prp66prp679")
        {
            if (command is 'p' or 'r') ascent24.CastSpell(command == 'p' ? 4 : 21);
            else ascent24.Move((ushort)(command - '0'));
        }
        byte[] ascentData24 = ascent24.World.Player.Data;
        Require(ascent24.Snapshot() is { Level: 24, X: 16, Y: 28, Health: 10, Clock: 370551 } &&
            ItemStore.Read32(ascentData24, 0x4fca) == 0x1095a853 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData24.AsSpan(0xcf2, 0x3000))) ==
                "9db8483e6ee91ac406864cd96ff0b6c30101bcd1efba534990806c13d7180f6d",
            "Level 24 stair arrival diverged during the overdue species 118 turn.");
        ascent24.CastSpell(4);
        ascentData24 = ascent24.World.Player.Data;
        Require(ascent24.Snapshot() is { X: 21, Y: 18, Health: 10, Clock: 370601 } &&
            ItemStore.Read32(ascentData24, 0x4fca) == 0x196b5f0b &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData24.AsSpan(0xcf2, 0x3000))) ==
                "88278dd617419ac142c9de8df7a1244949d13e26b1e977df1e83605c92ea2f62",
            "Level 24 species 51 failed to resume movement after reaching its remembered target.");

        _ = ascent24.Scene();
        var resumed24 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, ascent24.EncodeApplicationSave()), false, false);
        foreach (var session24 in new[] { ascent24, resumed24 })
        {
            session24.CastSpell(4);
            byte[] data24 = session24.World.Player.Data;
            Require(session24.Snapshot() is { X: 11, Y: 25, Health: 10, Clock: 370651 } &&
                ItemStore.Read32(data24, 0x4fca) == 0xbfdb2b09 &&
                Convert.ToHexStringLower(SHA256.HashData(data24.AsSpan(0xcf2, 0x3000))) ==
                    "7ac45739e84c22c40af7f6828ce54aa5193cacd8da5d014d3e043544486a1556",
                "Level 24 Animated Wooden Statue diverged after Phase Door.");
        }

        resumed24.CastSpell(4);
        resumed24.Move(2);
        resumed24.CastSpell(4);
        ushort statueIcon = EpisodeTwoEntityGraphicsRules.ReadIconResourceId(image.Data(image.Segments[15]), 129);
        Require(resumed24.Snapshot() is { X: 16, Y: 26, Clock: 370776, Health: 2 } &&
            resumed24.Scene().Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == statueIcon &&
                draw.X == 16 * 32 && draw.Y == 27 * 32),
            "Level 24 visible wooden statue missing after Phase Door.");

        ascent24.Move(2);
        for (int cast = 0; cast < 3; cast++) ascent24.CastSpell(4);
        ascentData24 = ascent24.World.Player.Data;
        Require(ascent24.Snapshot() is { X: 16, Y: 28, Health: 11, Clock: 370826 } &&
            ItemStore.Read32(ascentData24, 0x4fca) == 0xfae75e30 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData24.AsSpan(0xcf2, 0x3000))) ==
                "3110e4d32359f5aa2d6aeaae3f24ae1ba383eec1737dfcd6e355beb0fe4f77e3",
            "Level 24 species 112 lost its turn after clearing the remembered row.");

        foreach (char command in "p2prrrprpp69")
        {
            if (command is 'p' or 'r') ascent24.CastSpell(command == 'p' ? 4 : 21);
            else ascent24.Move((ushort)(command - '0'));
        }
        byte[] ascentData23 = ascent24.World.Player.Data;
        Require(ascent24.Snapshot() is { Level: 23, X: 35, Y: 43, Health: 11, Clock: 371351 } &&
            ItemStore.Read32(ascentData23, 0x4fca) == 0x232d8db4 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData23.AsSpan(0xcf2, 0x3000))) ==
                "5dd70e8dc58fe890481f9785ceaa75da1fc2748beaa26cdda53c6f38caca195a",
            "Level 23 overdue species 118 missed its eastward move on stair arrival.");

        _ = ascent24.Scene();
        var resumed23 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, ascent24.EncodeApplicationSave()), false, false);
        foreach (char command in "pprp") resumed23.CastSpell(command == 'p' ? 4 : 21);
        byte[] resumedData23 = resumed23.World.Player.Data;
        Require(resumed23.Snapshot() is { Level: 23, X: 20, Y: 23, Health: 12, Clock: 371551 } &&
            ItemStore.Read32(resumedData23, 0x4fca) == 0xe602fbcf &&
            Convert.ToHexStringLower(SHA256.HashData(resumedData23.AsSpan(0xcf2, 0x3000))) ==
                "dab9f70848b8620e4f98b6c835845b7deec11fa4663cf5ac5bd5f13f3e45acdf",
            "Level 23 species 110 failed to move south after reaching its remembered target.");

        resumed23.CastSpell(4);
        resumed23.CastSpell(4);
        resumed23.Move(1);
        resumed23.Move(9);
        byte[] ascentData22 = resumed23.World.Player.Data;
        Require(resumed23.Snapshot() is { Level: 22, X: 15, Y: 17, Health: 12, Clock: 371701 } &&
            ItemStore.Read32(ascentData22, 0x4fca) == 0x8f31bb66 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData22.AsSpan(0xcf2, 0x3000))) ==
                "1004d5ad8d9e00eae7871666613f6d5f76cc83de4f67726788d7b5313d9915c4",
            "Level 22 stair arrival diverged during species 118 movement and species 57 and 134 pursuit.");

        _ = resumed23.Scene();
        var resumed22 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, resumed23.EncodeApplicationSave()), false, false);
        resumed22.CastSpell(4);
        byte[] resumedData22 = resumed22.World.Player.Data;
        Require(resumed22.Snapshot() is { X: 13, Y: 7, Health: 12, Clock: 371751 } &&
            ItemStore.Read32(resumedData22, 0x4fca) == 0xaa1f112a &&
            Convert.ToHexStringLower(SHA256.HashData(resumedData22.AsSpan(0xcf2, 0x3000))) ==
                "860d506069fc77265417aa3a9f4807a5190a41661f19ecb67de7a31112077071",
            "Level 22 pursuit diverged after reloading the stair arrival and casting Phase Door.");

        resumed22.CastSpell(21);
        resumed22.Move(4);
        resumedData22 = resumed22.World.Player.Data;
        byte species5Cell = resumedData22[0xcf4 + 3 * (7 * 64 + 12)];
        byte[] species5 = resumed22.World.Player.Items[ItemStore.Word(resumed22.World.MapObjects[species5Cell], 0)];
        Require(resumed22.Snapshot() is { X: 14, Y: 8, Health: 9, Clock: 371826 } &&
            species5[1] == 5 && ItemStore.Read32(species5, 14) == 371826 && ItemStore.Word(species5, 24) == 0x0d07 &&
            ItemStore.Read32(resumedData22, 0x4fca) == 0x9edb3cc2 &&
            Convert.ToHexStringLower(SHA256.HashData(resumedData22.AsSpan(0xcf2, 0x3000))) ==
                "e084aa0c6e2ab79ec56f196e78b89f69c0b943a617560de8087b19aa47102bee",
            "Level 22 species 5 must synchronize its clock without moving or updating its target.");

        void VerifyLevel22Turn(string commands, uint clock, int health, uint random, string map, string? calendar = null)
        {
            var turn = new EpisodeTwoStartSession(image,
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, resumed23.EncodeApplicationSave()), false, false);
            foreach (char command in commands)
            {
                if (command is 'p' or 'r') turn.CastSpell(command == 'p' ? 4 : 21);
                else turn.Move((ushort)(command - '0'));
            }
            byte[] data = turn.World.Player.Data;
            _ = turn.Scene();
            Require(turn.Snapshot().Clock == clock && turn.Snapshot().Health == health &&
                (calendar is null || Convert.ToHexStringLower(data.AsSpan(0x4d58, 8)) == calendar) &&
                ItemStore.Read32(data, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 22 turn diverged after {commands}.");
        }
        VerifyLevel22Turn("5p456pr5", 372001, -19, 0x9ad92152,
            "017cd27dc84c73a86b0b7f1d2b476e84d1b8578f511e4adf6793bf5b7b8ffbf3", "000a01090b000000");
        VerifyLevel22Turn("prrpp5", 372001, -3, 0x9dec5b3e,
            "9a4657682231e172d809aa6aa72dd33a1dbdf4289ca3762090fa5fc11b23c4a2", "000a01090b000000");
        VerifyLevel22Turn("5pppprrrr5pp689", 372326, -6, 0x68dd463f,
            "9cfcff83f336b327b5c2967882a5ae85495dd9484842abcabab81f6df25c8901");
        VerifyLevel22Turn("5p4r6664p", 372001, 2, 0x62f5cc0c,
            "c2fdfd1fa889d9080b7e975c4748aafd4eab95cfa60ff41b97713e341d56c7a6");
        VerifyLevel22Turn("55pp", 371851, 4, 0x1aea57cb,
            "efafd8576d15e2517a2462bf5145172157fe841e2f850b8726d791a436c37bec");
        VerifyLevel22Turn("55pr", 371851, 12, 0x99cf34e0,
            "7691ac211c0e2a91a5468b4077e11eb9194c5e4882f7abb64f3fa270573e921c");
        VerifyLevel22Turn("ppr", 371851, 12, 0xbc83a7bd,
            "ba96069150740c8df7f1d6ba1d983307fb72af2fd6321b8ffbef18a774c3da37");
        VerifyLevel22Turn("5p4r6664", 371951, 10, 0xbdcc77c7,
            "ddf0f001231cd15d1abbf1acaf5d1ce4cef341dde3fcb4e21724a41e37d92053");

        var ascent19 = Load("fresh-return20.sav.gz");
        foreach (char command in "rrp679")
        {
            if (command is 'p' or 'r') ascent19.CastSpell(command == 'p' ? 4 : 21);
            else ascent19.Move((ushort)(command - '0'));
        }
        byte[] ascentData19 = ascent19.World.Player.Data;
        Require(ascent19.Snapshot() is { Level: 19, X: 7, Y: 29, Health: 4, Clock: 372951 } &&
            ItemStore.Read32(ascentData19, 0x4fca) == 0x58556b24 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData19.AsSpan(0xcf2, 0x3000))) ==
                "0dac7f6e178958c5ac4639ac2025b31bd072dde7ef9baa9b2eb3dd7f6bff0329",
            "Level 19 species 118 failed to resume movement with its remembered column on stair arrival.");
        _ = ascent19.Scene();

        byte[] saved19 = ascent19.EncodeApplicationSave();
        var reveal19 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, saved19), false, false);
        reveal19.Move(4);
        reveal19.CastSpell(21);
        reveal19.CastSpell(4);
        Require(reveal19.Snapshot() is { X: 17, Y: 28, Health: 4, Clock: 373076 } &&
            Convert.ToHexStringLower(SHA256.HashData(reveal19.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "44cc57f12b3b2790c055124172aa377d993de78d215e45672e20c1839e0a8de8",
            "Level 19 Phase Door did not reveal terrain 29.");
        _ = reveal19.Scene();

        var pursuit19 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, saved19), false, false);
        pursuit19.Move(4);
        pursuit19.Move(4);
        pursuit19.CastSpell(4);
        pursuit19.CastSpell(21);
        byte[] pursuitData19 = pursuit19.World.Player.Data;
        Require(pursuit19.Snapshot() is { X: 10, Y: 37, Health: 4, Clock: 373101 } &&
            ItemStore.Read32(pursuitData19, 0x4fca) == 0x5c942ee8 &&
            Convert.ToHexStringLower(SHA256.HashData(pursuitData19.AsSpan(0xcf2, 0x3000))) ==
                "80ca49986f6a75af919b76947de1a59a4e2f3079c1be0a15d0089b081c0581f8",
            "Level 19 species 21 lost its turn after reaching the remembered target.");

        void VerifyArrival18(string commands, int health, uint clock, uint random, string map)
        {
            var ascent18 = new EpisodeTwoStartSession(image,
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, saved19), false, false);
            foreach (char command in commands)
            {
                if (command is 'p' or 'r') ascent18.CastSpell(command == 'p' ? 4 : 21);
                else ascent18.Move((ushort)(command - '0'));
            }
            byte[] data = ascent18.World.Player.Data;
            var state = ascent18.Snapshot();
            Require(state is { Level: 18, X: 15, Y: 6 } && state.Health == health && state.Clock == clock &&
                ItemStore.Read32(data, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 18 stair combat diverged after {commands} at {state.Health} HP.");
            _ = ascent18.Scene();
        }
        VerifyArrival18("rrpp44r5prr89", 0, 373476, 0x011c1946,
            "82dc9d9b68f78445bb3a01af949416979440f4b25a4ca6e6b8fbf99fbe7656b9");
        VerifyArrival18("44pp34rprr89", 5, 373401, 0x35764416,
            "d513045464767c186416ee970c1c98eead2bd49cdd3599d3fa0849d0c6a07330");

        var ascent17 = Load("fresh-ascent17.sav.gz");
        var arrival17 = ascent17.Move(9).State;
        byte[] ascentData17 = ascent17.World.Player.Data;
        Require(arrival17 is { Level: 17, X: 55, Y: 42, Health: 7, Clock: 374826 } &&
            ItemStore.Read32(ascentData17, 0x4fca) == 0x5a31d04b &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData17.AsSpan(0xcf2, 0x3000))) ==
                "d3571a1414e1e7a7e9aab72261351860fdc63a12a966545323ff6f120a3fd510",
            "Level 17 species 38 wandered instead of pursuing the remembered target.");
        _ = ascent17.Scene();

        byte[] saved17 = ascent17.EncodeApplicationSave();
        void VerifyPursuit17(bool cast, uint tick, uint random, string map)
        {
            var turn = new EpisodeTwoStartSession(image,
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, saved17), false, false);
            turn.CastSpell(4);
            turn.CastSpell(4);
            if (cast) turn.CastSpell(4);
            else turn.Move(4);
            byte[] data = turn.World.Player.Data;
            Require(turn.Snapshot().Clock == tick && turn.Snapshot().Health == 7 &&
                ItemStore.Read32(data, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 17 movement after reaching a remembered target diverged at {tick}.");
            _ = turn.Scene();
        }
        VerifyPursuit17(true, 374976, 0xd1d81fb1,
            "0b7bcee7e29853541834b11d07504e4e4b5a64475868adc6cef9484424e605dd");
        VerifyPursuit17(false, 374951, 0x83b41118,
            "c4a3d5bec38f609b0641cadd02b951e0276cb3ab42fad1e909c39838a671e823");

        EpisodeTwoStartSession VerifyReturn15(string commands, int level, int health, uint tick, uint random, string map)
        {
            var turn = Load("fresh-return15.sav.gz");
            foreach (char command in commands)
            {
                if (command is 'p' or 'r') turn.CastSpell(command == 'p' ? 4 : 21);
                else turn.Move((ushort)(command - '0'));
            }
            byte[] data = turn.World.Player.Data;
            var state = turn.Snapshot();
            Require(state.Level == level && state.Clock == tick && state.Health == health &&
                ItemStore.Read32(data, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 15 return diverged after {commands}.");
            _ = turn.Scene();
            return turn;
        }
        VerifyReturn15("prpp4pp", 15, 8, 375576, 0x41a03bce,
            "4ac0044e2783328fe68c48b874774b632e85a182429b0d69b1851ecb6071ffae");
        var ascent14 = VerifyReturn15("p678pp6pp1p6rrrr59", 14, 5, 375951, 0xd38b522c,
            "635e8c4da6200d6f9eaa00b0ee9f22889b7e07012fc0402f13492c62436fa5e5");

        var ascent13 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, ascent14.EncodeApplicationSave()), false, false);
        ascent13.CastSpell(4);
        ascent13.Move(2);
        ascent13.CastSpell(4);
        ascent13.Move(9);
        _ = ascent13.Scene();
        var resumed13 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, ascent13.EncodeApplicationSave()), false, false);
        resumed13.CastSpell(4);
        resumed13.CastSpell(4);
        byte[] resumedData13 = resumed13.World.Player.Data;
        Require(resumed13.Snapshot() is { Level: 13, X: 7, Y: 5, Health: 6, Clock: 376201 } &&
            ItemStore.Read32(resumedData13, 0x4fca) == 0x796537a7 &&
            Convert.ToHexStringLower(SHA256.HashData(resumedData13.AsSpan(0xcf2, 0x3000))) ==
                "f11068158bc9f8a155ff03acd3d913c872c1f341eaa106b2d8f1f15efa38ecf3",
            "Level 13 species 74 or 77 failed to move east after reaching its target.");

        var ascent11 = Load("fresh-ascent11.sav.gz");
        var arrival11 = ascent11.Move(9).State;
        byte[] ascentData11 = ascent11.World.Player.Data;
        Require(arrival11 is { Level: 11, X: 57, Y: 20, Health: 4, Clock: 377176 } &&
            ItemStore.Read32(ascentData11, 0x4fca) == 0xa9e52bde &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData11.AsSpan(0xcf2, 0x3000))) ==
                "4be6e1e93f0bd0fc64198d3852548904e8a944011e09076c990e4c0db744a014",
            "Level 11 pursuit and subsequent wandering diverged on stair arrival.");
        _ = ascent11.Scene();

        var ascent5 = Load("fresh-return6.sav.gz");
        foreach (char command in "1ppprrp89")
        {
            if (command is 'p' or 'r') ascent5.CastSpell(command == 'p' ? 4 : 21);
            else ascent5.Move((ushort)(command - '0'));
        }
        byte[] ascentData5 = ascent5.World.Player.Data;
        Require(ascent5.Snapshot() is { Level: 5, X: 3, Y: 47, Health: 6, Clock: 379201 } &&
            ItemStore.Read32(ascentData5, 0x4fca) == 0x6e2838b7 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData5.AsSpan(0xcf2, 0x3000))) ==
                "c849a3ae102c73ebbf4fec44082105c650046364abf7d643da55f8175a003db0",
            "Level 5 stair arrival diverged during species 53 pursuit and ghost overlap.");
        _ = ascent5.Scene();
        byte[] ghost5 = ascent5.World.Player.Items[ItemStore.Word(ascent5.World.MapObjects[ascentData5[0xcf4 + 3 * (47 * 64 + 3)]], 0)];
        Require(ghost5[1] == 74 && ItemStore.Read32(ghost5, 14) == 379251 && ItemStore.Word(ghost5, 24) == 0x032f,
            "Level 5 ghost lost its travel delay or arrival target.");
        var ghostTurn = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, ascent5.EncodeApplicationSave()), false, false);
        for (int i = 0; i < 3; i++) ghostTurn.CastSpell(21);
        byte[] ghostData = ghostTurn.World.Player.Data;
        Require(ghostTurn.Snapshot() is { Health: 6, Clock: 379351 } &&
            ItemStore.Read32(ghostData, 0x4fca) == 0xdb78240d &&
            Convert.ToHexStringLower(SHA256.HashData(ghostData.AsSpan(0xcf2, 0x3000))) ==
                "f515cd5d64282a1bd8e302c326221666dd9944cf06954a53fbb6591fc5c8d835",
            "The ghost missed its attack while sharing the Level 5 stairs.");

        ghostTurn.CastSpell(21);
        ghostTurn.CastSpell(21);
        ghostTurn.CastSpell(4);
        ghostTurn.CastSpell(4);
        ghostData = ghostTurn.World.Player.Data;
        Require(ghostTurn.Snapshot() is { X: 2, Y: 53, Health: 6, Clock: 379551 } &&
            ItemStore.Read32(ghostData, 0x4fca) == 0x1808dec3 &&
            Convert.ToHexStringLower(SHA256.HashData(ghostData.AsSpan(0xcf2, 0x3000))) ==
                "25fc438fc3bf7186bf02f0d2739f76cd4c650d3ba49e70ba414389be87f7a7a1",
            "Level 5 ghost failed to move after Phase Door.");

        ascent5.CastSpell(4);
        ascentData5 = ascent5.World.Player.Data;
        Require(ascent5.Snapshot() is { X: 11, Y: 46, Health: 6, Clock: 379251 } &&
            ItemStore.Read32(ascentData5, 0x4fca) == 0x97c5a5a6 &&
            Convert.ToHexStringLower(SHA256.HashData(ascentData5.AsSpan(0xcf2, 0x3000))) ==
                "dcaae1831afb976063a61c18c052d5619c8c2fb1e038f42c68868c076ea982f6",
            "Level 5 ghost moved too early after Phase Door.");

        foreach (var (route, tick, rng, map) in new[]
        {
            ("p8p118rrr1pp", 545076, 0x99b8287cu, "d9864f0cf3e6d97a8bdb8cbc9e9587d9d4ab329b69ea2007d040fcd38cf57e58"),
            ("p8p118rrr1p7778", 545126, 0xb34a8a54u, "e66db72631698454340037268a2f29fe0a9ce129c6834bdf000ac5e7365329eb")
        })
        {
            var thiefReturn = Load("fresh-thief13-return.sav.gz");
            foreach (char command in route)
                if (command is 'p' or 'r') thiefReturn.CastSpell(command == 'p' ? 4 : 21);
                else thiefReturn.Move((ushort)(command - '0'));
            byte[] thiefData = thiefReturn.World.Player.Data;
            Require(thiefReturn.Snapshot().Clock == tick && ItemStore.Read32(thiefData, 0x4fca) == rng &&
                Convert.ToHexStringLower(SHA256.HashData(thiefData.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 13 thief wake diverged at tick {tick}.");
            if (tick == 545126)
            {
                thiefReturn.Move(10);
                byte[] dragonData = thiefReturn.World.Player.Data;
                Require(thiefReturn.Snapshot() is { Level: 14, Clock: 545151 } &&
                    ItemStore.Read32(dragonData, 0x4fca) == 0xabb8abdau &&
                    Convert.ToHexStringLower(SHA256.HashData(dragonData.AsSpan(0xcf2, 0x3000))) ==
                        "f5ebe948703ca9973630f421a1fddaf0c16fbf8218dc17cdccd500038b4f76f3",
                    "Level 14 species 41 wandered instead of reaching its remembered target.");
                thiefReturn.Move(8);
                thiefReturn.CastSpell(4);
                thiefReturn.CastSpell(4);
                dragonData = thiefReturn.World.Player.Data;
                Require(thiefReturn.Snapshot().Clock == 545276 &&
                    ItemStore.Read32(dragonData, 0x4fca) == 0xd76e443au &&
                    Convert.ToHexStringLower(SHA256.HashData(dragonData.AsSpan(0xcf2, 0x3000))) ==
                        "5cd0c4c1c8c3474a00bcfbc07c8a55cdb8859dfacf4a6d4988fea91482882340",
                    "Level 14 species 98 diverged after reaching the previous player position.");
            }
        }

        foreach (var (place, expectedHp, expectedClock) in new[]
        {
            ("corridor", 36, 627101u), ("keep", 12, 628876u)
        })
        {
            var returning = Load($"fresh-helm-{place}.sav.gz");
            var heal = returning.CastSpell(0);
            Require(heal.State.Health == expectedHp && heal.State.Mana == 9 && heal.State.Clock == expectedClock &&
                heal.Message == "You feel healthier!" && ItemStore.Read32(returning.World.Player.Data, 0x4fca) == 0x9b9826c3u,
                $"Heal Minor Wounds diverged in the {place} without a creature roster.");
        }

        var helmReturnToShade = Load("fresh-helm-shade.sav.gz");
        for (int i = 0; i < 19; i++) helmReturnToShade.Move(1);
        for (int i = 0; i < 9; i++) helmReturnToShade.Move(7);
        Require(helmReturnToShade.Snapshot() is { Story.Page: 26, Health: 37, Clock: 631651, X: 3, Y: 5 } &&
            ItemStore.Read32(helmReturnToShade.World.Player.Data, 0x4fca) == 0x9b9826c3u,
            "Returning the Helm to the shade across midnight diverged.");

        var helmGlob = Load("fresh-helm-return3.sav.gz");
        foreach (int spell in new[] { 21, 4, 21, 4 }) helmGlob.CastSpell(spell);
        Require(helmGlob.Snapshot() is { X: 3, Y: 30, Health: 36, Clock: 625376 } &&
            ItemStore.Read32(helmGlob.World.Player.Data, 0x4fca) == 0x28b071d0u &&
            Convert.ToHexStringLower(SHA256.HashData(helmGlob.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "64c3264446ef3aa2ca0113ab68ecb827470d2f44fba1f097158fd7db2651a7a2",
            "Level 3 Glob failed to leave the previous player position.");

        var helmThief = Load("fresh-helm-return13.sav.gz");
        for (int i = 0; i < 3; i++) helmThief.CastSpell(4);
        Require(helmThief.Snapshot() is { X: 7, Y: 19, Health: 37, Clock: 620901 } &&
            ItemStore.Read32(helmThief.World.Player.Data, 0x4fca) == 0x3d5c1a29u &&
            Convert.ToHexStringLower(SHA256.HashData(helmThief.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "f58ec6e239281db7e73d99181f52b7f5761e1fb2b5357564bd720fce4b97b2fb",
            "Level 13 thief failed to wander after reaching the remembered position.");

        var stairBuffet = Load("fresh-helm-return19.sav.gz");
        var healOnStairs = stairBuffet.CastSpell(0);
        Require(healOnStairs.State is { Health: 9, Clock: 617901 } &&
            healOnStairs.Message == "You feel healthier!\nThe Water Elemental buffets you!" &&
            ItemStore.Read32(stairBuffet.World.Player.Data, 0x4fca) == 0x5e77d8beu,
            "The Level 19 Water Elemental skipped its shared-stair attack.");
        Require(stairBuffet.CastSpell(21).State is { Health: -3, Clock: 617951 } &&
            ItemStore.Read32(stairBuffet.World.Player.Data, 0x4fca) == 0x3a6d5a53u,
            "The Level 19 Water Elemental missed its second stair attack.");

        var helmDragon = Load("fresh-helm-dragon19.sav.gz");
        helmDragon.CastSpell(4);
        Require(helmDragon.Snapshot() is { Health: 20, Clock: 618226 } &&
            ItemStore.Read32(helmDragon.World.Player.Data, 0x4fca) == 0xc1783d57u &&
            Convert.ToHexStringLower(SHA256.HashData(helmDragon.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "273342419bc5d2557594f0feabdab4d3f0e193d1c396148800a91e4027accbd3",
            "Level 19 species 36 failed to wander after reaching its target.");

        var helmStair = Load("fresh-helm-return19.sav.gz");
        helmStair.CastSpell(4);
        Require(helmStair.Snapshot() is { X: 25, Y: 2, Health: 17, Clock: 617901 } &&
            ItemStore.Read32(helmStair.World.Player.Data, 0x4fca) == 0x24237170u &&
            Convert.ToHexStringLower(SHA256.HashData(helmStair.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "34a55de7b941acb57f944ce64133499f18f8b473f4426467d87b2930b3257df1",
            "Level 19 species 112 diverged when the helm carrier left the stairs.");

        var helmReturn = Load("fresh-helm-return26.sav.gz");
        for (int i = 0; i < 5; i++) helmReturn.CastSpell(4);
        Require(helmReturn.Snapshot() is { X: 8, Y: 31, Health: 33, Clock: 614901 } &&
            ItemStore.Read32(helmReturn.World.Player.Data, 0x4fca) == 0x9a31f7e0u &&
            Convert.ToHexStringLower(SHA256.HashData(helmReturn.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "35e1f6f6e4e03f89599aa9bedfec60ff405f7543d5a6c2608ba962cb78ef68bb",
            "Level 26 species 119 failed to wander on the return with the Helm of Storms.");

        var overdraw = Load("fresh-surtur-overdraw.sav.gz");
        var lastHeal = overdraw.CastSpell(0, continueOverdraw: true);
        Require(lastHeal.State is { Health: -14, MaximumHealth: 32, Mana: -2, Clock: 600951,
                DeathReason: "Killed by The Demon Lord Surtur" } &&
            lastHeal.Message == "You feel frailer!\nYou feel healthier!\nSurtur hits you!" &&
            ItemStore.Read32(overdraw.World.Player.Data, 0x4fca) == 0x44f61353u &&
            Convert.ToHexStringLower(SHA256.HashData(overdraw.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "95c42123d79fe64951b7b9a91e3541b589ada9f7e39bbd2443f2c375c14c73c6",
            "Level 27 healing overdraw skipped Surtur's lethal response.");

        foreach (var (second, rng, map) in new[]
        {
            (5, 0x8a9d99a6u, "a524060baa2befbf98d91dc0cb215147b7c3443b349dced5da5f1808ea8a7184"),
            (23, 0xfc849b3au, "51f3934f718a2ac7165026b80fc51fbcc7457bcf34155b75f3cb174f012be8b7")
        })
        {
            var arrival5 = Load("fresh-wolf-stairs4.sav.gz", new DateTime(1993, 8, 7, 14, 22, second));
            arrival5.Move(10);
            var landingData = arrival5.World.Player.Data;
            Require(ItemStore.Read32(landingData, 0x4fca) == rng &&
                Convert.ToHexStringLower(SHA256.HashData(landingData.AsSpan(0xcf2, 0x3000))) == map,
                $"Level 5 bear or thief arrival differs at second {second}.");
        }
        var wolfStairs = Load("fresh-wolf-stairs4.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        var nextFloor = wolfStairs.Move(10);
        Require(nextFloor.State is { X: 44, Y: 52, Clock: 3395, Health: 7 } &&
            ItemStore.Read32(wolfStairs.World.Player.Data, 0x4fca) == 0x22b56a6du &&
            Convert.ToHexStringLower(SHA256.HashData(wolfStairs.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b2d4f6c2b9353dbdc1a6714b6c3034dc7fc38c1559b8d14b9345f209c6429275",
            "Level 5 inherited the departing Level 4 wolf.");
        var restoredWolfFloor = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, wolfStairs.EncodeApplicationSave()), false, false, movementAllowed: true);
        Require(restoredWolfFloor.Move(9).State is { X: 54, Y: 13, Clock: 3432, Health: 7 } &&
            ItemStore.Read32(restoredWolfFloor.World.Player.Data, 0x4fca) == 0xaf955743u &&
            Convert.ToHexStringLower(SHA256.HashData(restoredWolfFloor.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2267a670d8840151face91b872e8d6907114ffa35587c24bbe8342daf72964ab",
            "Level 4 return after save and reload differed from CASTLE2.");

        foreach (bool paintStairs in new[] { false, true })
        {
            var whiteStairs = Load("fresh-white-wolf-stair5.sav.gz");
            if (paintStairs)
            {
                var scene5 = whiteStairs.Scene();
                Require(scene5.Operations.Contains(new SceneDraw(2, 26, 896, 736, 32, 32)) &&
                    scene5.Operations.Count(op => op == new SceneDraw(2, 362, 896, 1120, 32, 32)) == 2,
                    "Level 5 fire trap or White Wolf stair repaint differed from CASTLE2.");
            }
            var encounter5 = whiteStairs.Move(5);
            Require(encounter5.State is { X: 28, Y: 34, Health: -6, Clock: 4617 } &&
                ItemStore.Read32(whiteStairs.World.Player.Data, 0x4fca) == 0xbf0691abu,
                "White Wolf guarding Level 5 stairs differed from CASTLE2.");
        }
        foreach (bool repaint4 in new[] { false, true })
        {
            var hall4 = Load("fresh-spider-hall4.sav.gz");
            foreach (char direction in "44466555555567") hall4.Move((ushort)(direction - '0'));
            foreach (int health in new[] { 9, 7, 1, -2 })
            {
                if (repaint4) _ = hall4.Scene();
                Require(hall4.Move(7).State.Health == health, "Giant Trapdoor Spider melee differed on Level 4.");
            }
            Require(ItemStore.Read32(hall4.World.Player.Data, 0x4fca) == 0x59915b06u,
                "Level 4 spider melee random state diverged.");
        }
        var corners5 = Load("fresh-spider-hall4.sav.gz", new DateTime(1993, 8, 7, 14, 22, 49));
        foreach (char direction in "444455444333233") corners5.Move((ushort)(direction - '0'));
        var cornerWorld = EpisodeTwoApplicationSaveRecovery.CreateCold(image, corners5.EncodeApplicationSave());
        var edges = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, cornerWorld, 5)?.Operations;
        Require(edges != null && edges.Contains(new SceneDraw(3, 24, 736, 1376, 32, 32)) &&
            edges.Contains(new SceneDraw(3, 23, 800, 1376, 32, 32)) &&
            edges.Contains(new SceneDraw(3, 26, 640, 1536, 32, 32)) &&
            edges.Contains(new SceneDraw(3, 25, 896, 1536, 32, 32)), "Level 5 diagonal walls differ from CASTLE2.");
        var retainedTrap = Load("fresh-spider-hall4.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        foreach (char direction in "444455444333233") retainedTrap.Move((ushort)(direction - '0'));
        var safeLanding = retainedTrap.Snapshot();
        var safeFloor = EpisodeTwoApplicationSaveRecovery.CreateCold(image, retainedTrap.EncodeApplicationSave());
        Require(safeLanding is { Level: 5, Health: 11, Clock: 3476 } &&
            safeFloor.Player.Data[0xcf2 + 3 * (64 * safeLanding.Y + safeLanding.X)] is 1 or 2,
            "Retained trapdoor stranded the player in solid rock on Level 5.");
        var bandit5 = Load("fresh-bandit5.sav.gz");
        foreach (char move in "567667") bandit5.Move((ushort)(move - '0'));
        Require(bandit5.Snapshot() is { Health: 0, Clock: 3451 } &&
            ItemStore.Read32(bandit5.World.Player.Data, 0x4fca) == 0xc03e7f7bu, "Level 5 Bandit arrow diverged.");
        var slime5 = Load("fresh-slime5.sav.gz");
        foreach (char move in "333333332111876") slime5.Move((ushort)(move - '0'));
        Require(slime5.Snapshot() is { Health: 0, Clock: 4126 } &&
            ItemStore.Read32(slime5.World.Player.Data, 0x4fca) == 0xb80b1241u, "Level 5 Slime acid diverged.");
        var resistant = Load("fresh-slime5.sav.gz");
        foreach (char move in "3333333321118") resistant.Move((ushort)(move - '0'));
        resistant.CastSpell(21);
        foreach (char move in "766") resistant.Move((ushort)(move - '0'));
        Require(resistant.Snapshot() is { Health: -1, Clock: 4226 } &&
            ItemStore.Read32(resistant.World.Player.Data, 0x4fca) == 0xaf0c1af0u, "Level 5 resisted Slime acid diverged.");
        var creeper5 = Load("fresh-creeper5.sav.gz");
        foreach (char move in "22244423333332433333333433333333") creeper5.Move((ushort)(move - '0'));
        Require(creeper5.Snapshot() is { Health: -1, Clock: 4151 } &&
            ItemStore.Read32(creeper5.World.Player.Data, 0x4fca) == 0xdf1f98c0u, "Level 5 repeated Creeper attack diverged.");
        var phasePursuit = Load("fresh-phase4-return.sav.gz");
        foreach (char move in "5x444455555qq33pp55")
            if (move == 'p') phasePursuit.CastSpell(4);
            else phasePursuit.Move(move switch { 'q' => 42, 'x' => 10, _ => (ushort)(move - '0') });
        Require(phasePursuit.Snapshot() is { Health: 16, Clock: 11451, X: 17, Y: 46 } &&
            ItemStore.Read32(phasePursuit.World.Player.Data, 0x4fca) == 0xa1a123bdu &&
            Convert.ToHexStringLower(SHA256.HashData(phasePursuit.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0c99a0e8161f16a1be2cc68dd4aa6c05fc5f4938dfcc64ea1fa0fcb30ef34b15", "Level 5 pursuit after Phase Door diverged.");
        var marker4 = Load("fresh-marker4.sav.gz");
        Require(marker4.Move(2).State is { Health: 11, Mana: 5, Clock: 3026, X: 36, Y: 18 } &&
            ItemStore.Read32(marker4.World.Player.Data, 0x4fca) == 0x45c3b583u &&
            Convert.ToHexStringLower(SHA256.HashData(marker4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "37a125008c956adaf687e91b9edb5ca33d0bf617c5218a254ea4ed21c3bfeed3", "Level 4 room marker triggered a mana trap.");
        var glyph6 = Load("fresh-mana-glyph6.sav.gz");
        for (int step = 0; step < 9; step++) glyph6.Move(1);
        Require(glyph6.Snapshot() is { Health: 11, Mana: 3, Clock: 6251 } &&
            ItemStore.Read32(glyph6.World.Player.Data, 0x4fca) == 0xe110e9fbu, "Level 6 mana glyph diverged.");
        var wolf6 = Load("fresh-mana-glyph6.sav.gz");
        foreach (char move in "555566666678888") wolf6.Move((ushort)(move - '0'));
        Require(wolf6.Snapshot() is { Health: 3, Clock: 6426 } &&
            ItemStore.Read32(wolf6.World.Player.Data, 0x4fca) == 0x98f9a8aau, "Level 6 Wolf-Man collision diverged.");
        var prisoner6 = Load("fresh-prisoner6.sav.gz");
        Require(prisoner6.Move(6).State is { Health: 20, Clock: 8126, X: 14, Y: 28 } &&
            ItemStore.Read32(prisoner6.World.Player.Data, 0x4fca) == 0x9c36710eu &&
            Convert.ToHexStringLower(SHA256.HashData(prisoner6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "6cf1db6491e898be29004633b03806552964e40a615550ecb6da4117bd1ce184", "Level 6 approach after the prisoner spoke diverged.");
        var gas8 = Load("fresh-bandit8.sav.gz");
        gas8.Move(5);
        gas8.Move(5);
        Require(gas8.Move(5).State is { Health: 20, Clock: 27351 } &&
            ItemStore.Read32(gas8.World.Player.Data, 0x4fca) == 0xbf8aedd9u && ItemStore.Word(gas8.World.Player.Data, 0x40c) != 0, "Level 8 gas trap diverged.");
        var bandit8 = Load("fresh-bandit8.sav.gz");
        Require(bandit8.Move(9).State is { Level: 8, Health: 20, Clock: 27326 } &&
            ItemStore.Read32(bandit8.World.Player.Data, 0x4fca) == 0x40672484u, "Level 8 occupied stair attack diverged.");
        var warrior11 = Load("fresh-warrior11.sav.gz");
        Require(warrior11.Move(3).State is { Health: 8, Clock: 183176, X: 6, Y: 4 } &&
            ItemStore.Read32(warrior11.World.Player.Data, 0x4fca) == 0x9821102du, "Level 11 Evil Warrior parry diverged.");
        var pursuit13 = Load("fresh-pursuit13.sav.gz");
        Require(pursuit13.Move(3).State is { Health: 20, Clock: 186776, X: 46, Y: 19 } &&
            ItemStore.Read32(pursuit13.World.Player.Data, 0x4fca) == 0x01608727u &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit13.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4f9ed375e2ffb0789ba073dbc80647843220119bcaaec569a9a68f14eae5f922", "Level 13 pursuit after arrival diverged.");
        var arrival15 = Load("fresh-stair15-troll.sav.gz");
        Require(arrival15.Move(2).State is { Health: 20, Clock: 186676, X: 19, Y: 45 } &&
            ItemStore.Read32(arrival15.World.Player.Data, 0x4fca) == 0xa5f35c58u, "Level 15 first pursuit diverged.");
        foreach (char move in "222222112333333333333333333333444322") arrival15.Move((ushort)(move - '0'));
        Require(arrival15.Snapshot() is { Health: 20, Clock: 187576, X: 53, Y: 37 } &&
            ItemStore.Read32(arrival15.World.Player.Data, 0x4fca) == 0x6bda4ae0u &&
            Convert.ToHexStringLower(SHA256.HashData(arrival15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "d503b1410573a8a1083892ca8209a5d1ae374d12b99e51826e0f03e346b318a9", "Level 15 eastward traversal diverged.");
        var troll15 = Load("fresh-stair15-troll.sav.gz");
        Require(troll15.Move(9).State is { Level: 15, Health: 20, Clock: 186701 } &&
            ItemStore.Read32(troll15.World.Player.Data, 0x4fca) == 0x23b455aau, "Level 15 occupied stair attack diverged.");
        var rocks4 = Load("fresh-kobold-rocks4.sav.gz");
        Require(rocks4.Scene().Operations.Count(op => op.X == 1056 && op.Y == 192 && op.Mirrored) == 2,
            "Level 4 Kobold missing over triggered falling rocks.");
        Require(Load("fresh-north-tile70.sav.gz").Scene().Operations.Where(op => op.X == 1536 && op.Y == 256)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9201, 30 }),
            "Level 7 stair landing tile 70 paint diverged from CASTLE2.");
        var statue3Landing = Load("fresh-north-diagonals3.sav.gz");
        var diagonals3 = statue3Landing.Scene().Operations;
        Require(diagonals3.Where(op => op.Y == 64 && op.X is 1248 or 1312).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9001, 24, 0x9001, 23 }), "Level 3 diagonal landing paint diverged.");
        Require(diagonals3.Where(op => op.Y == 224 && op.X is 1152 or 1408).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9001, 26, 0x9001, 25 }), "Level 3 lower diagonals diverged.");
        Require(statue3Landing.Move(4).State is { Health: 2, Clock: 3001 } &&
            ItemStore.Read32(statue3Landing.World.Player.Data, 0x4fca) == 0x2d8e9493u &&
            Convert.ToHexStringLower(SHA256.HashData(statue3Landing.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4eb8e380963324d8c09d62f49634395dc432866dcc7e6b4b8f45f8999193e736",
            "Painted Level 3 statue attack diverged from CASTLE2.");
        var fireGlyph4 = Load("fresh-fire-glyph4.sav.gz");
        Require(fireGlyph4.Scene().Operations.Where(op => op.X == 960 && op.Y == 512).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 26, 323 }), "Level 4 triggered fire glyph paint diverged.");
        Require(Load("fresh-keep-actor4.sav.gz").Scene().Operations.Where(op => op.X == 192 && op.Y == 128)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9201, 315, 0x9201, 315 }),
            "Level 4 inherited keep actor repaint diverged.");
        var keepDoor4 = Load("fresh-keep-door4.sav.gz");
        foreach (char move in "87677") keepDoor4.Move((ushort)(move - '0'));
        Require(keepDoor4.Scene().Operations.Where(op => op.X == 288 && op.Y == 672).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 28 }), "Level 4 broken keep door repaint diverged.");
        var inheritedKeep4 = Load("fresh-keep-landing4.sav.gz").Scene().Operations;
        Require(inheritedKeep4.Any(op => op.X == 672 && op.Y == 448 && op.ResourceId == 0x9200) &&
            inheritedKeep4.Where(op => op.X == 704 && op.Y == 448).Select(op => op.ResourceId)
                .SequenceEqual(new ushort[] { 0x9200, 33 }), "Level 4 inherited keep terrain diverged.");
        Require(Load("fresh-hidden-rat-man3.sav.gz").Scene().Operations.Where(op => op.X == 576 && op.Y == 704)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 380 }), "Level 3 hidden floor Rat-Man repaint diverged.");
        var roomIcons3 = Load("fresh-room-icons3.sav.gz").Scene().Operations;
        foreach (int left in new[] { 1216, 1344 })
            Require(roomIcons3.Where(op => op.X == left && op.Y == 576).Select(op => op.ResourceId)
                .SequenceEqual(new ushort[] { 0x9200, 9 }), "Level 3 room icon diverged.");
        Require(Load("fresh-revealed-icon4.sav.gz").Scene().Operations.Where(op => op.X == 1184 && op.Y == 160)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 9 }), "Level 4 revealed room icon diverged.");
        var roomIcons4 = Load("fresh-room-icons4.sav.gz").Scene().Operations;
        foreach (int left in new[] { 1088, 1216 })
            Require(roomIcons4.Where(op => op.X == left && op.Y == 576).Select(op => op.ResourceId)
                .SequenceEqual(new ushort[] { 0x9200, 9 }), "Level 4 room icon diverged.");
        Require(Load("fresh-room-icon5.sav.gz").Scene().Operations.Where(op => op.X == 1248 && op.Y == 576)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 9 }), "Level 5 room icon diverged.");
        var columnRoom5 = Load("fresh-column5.sav.gz").Scene().Operations;
        Require(columnRoom5.Where(op => op.X == 96 && op.Y == 1184).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 11 }), "Level 5 room column diverged.");
        var decorated4 = Load("fresh-marker4.sav.gz");
        foreach (char move in "334555555544446644666") decorated4.Move((ushort)(move - '0'));
        var hallPaint = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, decorated4.World, 4)?.Operations;
        Require(hallPaint?.Where(op => op.X == 1312 && op.Y == 896).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9102, 31, 316, 0x9102, 31, 316 }) == true,
            "Level 4 actor did not repaint the decorated floor.");
        foreach (char move in "666467646")
        {
            decorated4.Move((ushort)(move - '0'));
            Require(EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, decorated4.World, 4) != null,
                $"Level 4 scene missing at tick {decorated4.Snapshot().Clock}.");
        }
        var bear3 = Load("fresh-bear3.sav.gz");
        for (int step = 0; step < 13; step++) bear3.Move(1);
        Require(bear3.Snapshot() is { Health: 1, Clock: 3301 } && ItemStore.Read32(bear3.World.Player.Data, 0x4fca) == 0x0ac6f316u &&
            bear3.Move(1).State is { Health: -9, Clock: 3351 } && ItemStore.Read32(bear3.World.Player.Data, 0x4fca) == 0x9b3d25dbu,
            "Level 3 Brown Bear claw and bite sequence diverged.");
        var bear4 = Load("fresh-ogre4.sav.gz");
        foreach (char move in "1111187777777q766666665555554") bear4.Move(move == 'q' ? (ushort)42 : (ushort)(move - '0'));
        Require(bear4.Snapshot() is { Health: -4, Clock: 4451 } &&
            ItemStore.Read32(bear4.World.Player.Data, 0x4fca) == 0xb6000bebu, "Level 4 Brown Bear counterattack diverged.");
        var ogre4 = Load("fresh-ogre4.sav.gz");
        Require(ogre4.Move(6).State is { Health: -1, Clock: 3576 } &&
            ItemStore.Read32(ogre4.World.Player.Data, 0x4fca) == 0x9e50fabeu, "Level 4 Ogre counterattack diverged.");
        var troll4 = Load("fresh-ogre4.sav.gz");
        foreach (char move in "11111877777771222q2222") troll4.Move(move == 'q' ? (ushort)42 : (ushort)(move - '0'));
        Require(troll4.Snapshot() is { Health: -4, Clock: 4701 } &&
            ItemStore.Read32(troll4.World.Player.Data, 0x4fca) == 0xa0736222u, "Level 4 Troll counterattack diverged.");
        var ghostFight5 = Load("fresh-ghost5.sav.gz");
        Require(ghostFight5.Move(3).State is { Health: 7, Clock: 4676 } && ItemStore.Read32(ghostFight5.World.Player.Data, 0x4fca) == 0x1be5dcbfu &&
            ghostFight5.Move(3).State is { Health: 7, Clock: 4726 } && ItemStore.Read32(ghostFight5.World.Player.Data, 0x4fca) == 0x8ff6c9b3u,
            "Level 5 Eerie Ghost resisted touches diverged.");
        var dormant7 = Load("fresh-dormant7.sav.gz");
        dormant7.Move(1);
        var afterDoor7 = dormant7.Move(8).State;
        var sleepingGiant = dormant7.World.Player.Items.Values.Single(record => record.Length == 42 && record[1] == 23 && record[22] == 17 && record[23] == 40);
        Require(afterDoor7 is { Health: 11, Clock: 6801, X: 53, Y: 27 } && ItemStore.Read32(sleepingGiant, 14) == 6801 &&
            ItemStore.Read32(dormant7.World.Player.Data, 0x4fca) == 0x90a12532u, "Level 7 sleeping giant clock diverged.");
        var bandit7 = Load("fresh-dormant7.sav.gz");
        foreach (char move in "4444444655") bandit7.Move((ushort)(move - '0'));
        Require(bandit7.Snapshot() is { Health: 0, Clock: 7026 } &&
            ItemStore.Read32(bandit7.World.Player.Data, 0x4fca) == 0xdc460e24u, "Level 7 Bandit follow-up diverged.");
        var goblin3 = Load("fresh-goblin3-retry.sav.gz");
        for (int i = 0; i < 5; i++) goblin3.Move(7);
        Require(goblin3.Snapshot() is { Health: 2, Clock: 3951 } &&
            ItemStore.Read32(goblin3.World.Player.Data, 0x4fca) == 0xe2165d16u, "Level 3 Goblin follow-up diverged.");
        var seenGoblin3 = Load("fresh-seen-goblin3.sav.gz");
        seenGoblin3.Move(7);
        Require(seenGoblin3.Move(7).State is { Health: 9, Clock: 3751 } &&
            ItemStore.Read32(seenGoblin3.World.Player.Data, 0x4fca) == 0x017ed5ccu, "Visible Level 3 Goblin diverged.");
        var scorpion4 = Load("fresh-sc-follow4.sav.gz");
        scorpion4.Move(1);
        Require(scorpion4.Move(1).State is { Health: 9, Clock: 3626 } &&
            ItemStore.Read32(scorpion4.World.Player.Data, 0x4fca) == 0xbaa77be6u, "Level 4 Giant Scorpion follow-up diverged.");
        var thiefFollow4 = Load("fresh-thief-follow4.sav.gz");
        Require(thiefFollow4.Move(6).State is { Health: -4, Clock: 3426 } &&
            ItemStore.Read32(thiefFollow4.World.Player.Data, 0x4fca) == 0x4d81c71cu, "Level 4 Sneak Thief follow-up diverged.");
        var creeperLanding4 = Load("fresh-creeper-landing4.sav.gz");
        Require(creeperLanding4.Move(5).State is { Health: -1, Clock: 3051 } &&
            ItemStore.Read32(creeperLanding4.World.Player.Data, 0x4fca) == 0x8b382e1fu, "Level 4 Creeper and Gray Wolf turn diverged.");
        var creeperFollow6 = Load("fresh-creeper-follow6.sav.gz");
        Require(creeperFollow6.Move(5).State is { Health: -1, Clock: 7826 } &&
            ItemStore.Read32(creeperFollow6.World.Player.Data, 0x4fca) == 0x9df4a0cfu, "Level 6 Creeper follow-up diverged.");
        var dayStairs6 = Load("fresh-day-stairs6.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        var dayArrival7 = dayStairs6.Move(10).State;
        var arrivalData7 = dayStairs6.World.Player.Data;
        Require(dayArrival7 is { X: 45, Y: 24, Clock: 7801, Health: 10 } &&
            ItemStore.Word(arrivalData7, 0x4ee6) == 8 && ItemStore.Word(arrivalData7, 0x4f1e) == 5 &&
            ItemStore.Read32(arrivalData7, 0x4fca) == 0x1429d1e2u &&
            Convert.ToHexStringLower(SHA256.HashData(arrivalData7.AsSpan(0xcf2, 0x3000))) ==
                "c62608ebd5ea4ece66f7a149ebe97bdabdfd69097786f7a4821f4dae274e53fe",
            "Level 7 descent across a day boundary diverged.");
        foreach (ushort direction in new ushort[] { 8, 1, 2 })
        {
            var roomDoor6 = Load("fresh-room-door6.sav.gz");
            var step6 = roomDoor6.Move(direction).State;
            var roomData6 = roomDoor6.World.Player.Data;
            Require(step6 is { Clock: 6376, Y: 7 } && step6.X == (direction == 8 ? 39 : direction == 1 ? 40 : 41) &&
                ItemStore.Read32(roomData6, 0x4fca) == 0xf7b3105du &&
                Convert.ToHexStringLower(SHA256.HashData(roomData6.AsSpan(0xcf2, 0x3000))) ==
                    "8b8e1b84f1c4bb389ef719e612f5c2c803777b1ae381897e87a542e179fa271f",
                $"Level 6 doorway reveal diverged for direction {direction}.");
        }
        var hallCreeper3 = Load("fresh-creeper-hall3.sav.gz");
        Require(hallCreeper3.Move(1).State.Health == 3 && hallCreeper3.Move(1).State is { Health: 0, Clock: 3401 } &&
            ItemStore.Read32(hallCreeper3.World.Player.Data, 0x4fca) == 0x7443ab00u, "Level 3 hall Creeper turn diverged.");
        var ratRetry3 = Load("fresh-rat-retry3.sav.gz");
        Require(ratRetry3.Move(2).State.Health == 1 && ratRetry3.Move(2).State is { Health: -4, Clock: 3176 } &&
            ItemStore.Read32(ratRetry3.World.Player.Data, 0x4fca) == 0xb694a750u, "Level 3 Rat-Man follow-up diverged.");
        var landingWight4 = Load("fresh-wight-landing4.sav.gz");
        var touch4 = landingWight4.Move(3);
        Require(touch4.State is { Health: 11, Clock: 3776 } &&
            touch4.Message?.Contains("The Wild Dog missed you!") == true && touch4.Message.Contains("You feel weaker!") &&
            ItemStore.Read32(landingWight4.World.Player.Data, 0x4fca) == 0x3245ed08u, "Level 4 Barrow Wight touch diverged.");
        var snakeFollow5 = Load("fresh-snake-follow5.sav.gz");
        Require(snakeFollow5.Move(8).State.Health == 10 && snakeFollow5.Move(8).State.Health == 10 &&
            snakeFollow5.Move(8).State is { Health: 5, Clock: 4126 } &&
            ItemStore.Read32(snakeFollow5.World.Player.Data, 0x4fca) == 0xe81f68a7u, "Level 5 Large Snake follow-up diverged.");
        var goblinFighter9 = Load("fresh-goblin-fighter9.sav.gz");
        Require(goblinFighter9.Move(1).State is { Health: -3, Clock: 13051 } &&
            ItemStore.Read32(goblinFighter9.World.Player.Data, 0x4fca) == 0xe1fb275du, "Level 9 Goblin Fighter turn diverged.");
        var fighterFollow9 = Load("fresh-goblin-fighter9-follow.sav.gz");
        Require(fighterFollow9.Move(1).State.Health == 1 && fighterFollow9.Move(1).State.Health == 1 &&
            fighterFollow9.Move(1).State is { Health: -4, Clock: 13426 } &&
            ItemStore.Read32(fighterFollow9.World.Player.Data, 0x4fca) == 0xb72e8135u, "Level 9 Goblin Fighter follow-up diverged.");
        var berserker9 = Load("fresh-berserker9.sav.gz");
        Require(berserker9.Move(3).State is { Health: -3, Clock: 11201 } &&
            ItemStore.Read32(berserker9.World.Player.Data, 0x4fca) == 0x930577b4u, "Level 9 Berserker counterattack diverged.");
        var wolfMan5 = Load("fresh-wolf-man5.sav.gz");
        Require(wolfMan5.Move(8).State is { Health: 0, Clock: 9476 } &&
            ItemStore.Read32(wolfMan5.World.Player.Data, 0x4fca) == 0x52f70756u, "Level 5 Wolf-Man counterattack diverged.");
        var beforeAnt4 = Load("fresh-before-ant4.sav.gz", new DateTime(2026, 12, 27, 1, 30, 2));
        Require(beforeAnt4.Move(10).State is { Level: 4, Health: 11, Clock: 4126 } &&
            Convert.ToHexStringLower(SHA256.HashData(beforeAnt4.EncodeApplicationSave())) ==
                "014dda60bb67e8a835bc8f7f0c3c3644186d408b99d61cd78effa70d8b2039cf",
            "The Giant Red Ant attacked during the initial landing.");
        var stairTroll4 = Load("fresh-stair-ant-troll4.sav.gz");
        Require(stairTroll4.Move(9).State is { Level: 4, Health: 1, Clock: 4176 } &&
            ItemStore.Read32(stairTroll4.World.Player.Data, 0x4fca) == 0x0445e482u,
            "Level 4 Giant Red Ant and Gruesome Troll stair exchange diverged.");
        foreach (var (file, hp, rng) in new[] { ("fresh-hill-stair4-12.sav.gz", 11, 0x72c42950u), ("fresh-hill-stair4-57.sav.gz", 11, 0x1c58814fu) })
        {
            var hillStair4 = Load(file);
            var combat4 = hillStair4.Move(9).State;
            Require(combat4.Level == 4 && combat4.Health == hp && combat4.Clock == 4176 &&
                ItemStore.Read32(hillStair4.World.Player.Data, 0x4fca) == rng, $"Level 4 Hill Giant turn diverged in {file}.");
        }
        var stairAnt4 = Load("fresh-stair-ant4.sav.gz");
        Require(stairAnt4.Move(9).State is { Level: 4, Health: -2, Clock: 4176 } &&
            ItemStore.Read32(stairAnt4.World.Player.Data, 0x4fca) == 0xda001807u,
            "Level 4 occupied stair must resolve the Giant Red Ant attack before climbing.");
        var keepReturn3 = Load("fresh-keep-actor-return3.sav.gz", new DateTime(2026, 12, 27, 1, 30, 5));
        Require(keepReturn3.Move(9).State is { Level: 3, Clock: 4151 } &&
            keepReturn3.Scene().Operations.Where(op => op.X == 160 && op.Y == 128).Select(op => op.ResourceId)
                .SequenceEqual(new ushort[] { 0x9201, 315, 0x9201, 315 }), "Level 3 inherited keep actor repaint diverged.");
        var occupiedNorth3 = Load("fresh-north-giant3.sav.gz", new DateTime(2026, 12, 27, 11, 35, 28));
        Require(occupiedNorth3.Move(10).State is { Level: 3, X: 6, Y: 15, Health: 11, Clock: 2951 } &&
            Convert.ToHexStringLower(SHA256.HashData(occupiedNorth3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9d16130da636686808b419a2da9c24926b09e8d49550c3f7e12cf4d76a4f17cb" &&
            EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, occupiedNorth3.World, 3) != null,
            "Fresh Level 3 could not safely bypass the occupied north edge.");
        var distantGiant3 = Load("fresh-north-giant3.sav.gz", new DateTime(2026, 12, 27, 7, 42, 9));
        Require(distantGiant3.Move(10).State is { Level: 3, X: 12, Y: 6, Clock: 2951 } &&
            distantGiant3.Move(5).State is { X: 12, Y: 7, Health: 11, Clock: 2976 } &&
            distantGiant3.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 23 && a[22] == 1 && a[23] == 37 &&
                ItemStore.Read32(a, 14) == 2976) && ItemStore.Read32(distantGiant3.World.Player.Data, 0x4fca) == 0xa5e77f9bu,
            "Distant Level 3 Hill Giant failed to synchronize after the first step.");
        var sleepingGiant3 = Load("fresh-inactive-giant3.sav.gz", new DateTime(2026, 12, 27, 1, 30, 1));
        Require(sleepingGiant3.Move(9).State is { Level: 3, Clock: 4151, Health: 9 } &&
            sleepingGiant3.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 23 && a[22] == 17 && a[23] == 32 &&
                ItemStore.Read32(a, 14) == 4151) && ItemStore.Read32(sleepingGiant3.World.Player.Data, 0x4fca) == 0x5c4af50cu,
            "Level 3 inactive Hill Giant did not synchronize on return.");
        var border3 = Load("fresh-border-return3.sav.gz", new DateTime(2026, 12, 27, 1, 30, 3));
        Require(border3.Move(9).State is { Level: 3, X: 47, Y: 4, Clock: 4151, Health: 10 } &&
            Convert.ToHexStringLower(SHA256.HashData(border3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c932cf32b8d0287dc80b3c56536e895b4a64cdd62b9e32114a73b6bcb6859260",
            "Level 3 return clipped the inherited room at the east border.");
        var returnPile = Load("fresh-return-pile4.sav.gz", new DateTime(2026, 12, 27, 1, 30, 40));
        Require(returnPile.Move(9).State is { Level: 3, X: 12, Y: 17, Clock: 4151 } &&
            returnPile.World.MapObjects[53].SequenceEqual(Convert.FromHexString("0661A66000000000")) &&
            Convert.ToHexStringLower(SHA256.HashData(returnPile.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4b646173953e2958e5a6dbfe13eb9d86e94a01556820efe225c4427e3abe620f",
            "Level 3 return lost the follower or the item on the stair.");
        var pileDown4 = Load("fresh-north-pileDown4.sav.gz", new DateTime(2026, 12, 27, 1, 30, 46));
        Require(pileDown4.Move(10).State is { Level: 5, X: 29, Y: 34, Clock: 3326 },
            "Level 4 descent blocked by a floor pile.");
        var reopened5 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, pileDown4.EncodeApplicationSave()), false, false);
        ushort cache4 = BinaryPrimitives.ReadUInt16LittleEndian(reopened5.World.Player.Data.AsSpan(0x3d9c + 4 * 36));
        ushort pileHandle = 0;
        var cached4 = LevelStorage.Decode(reopened5.GeneratedFloorCaches[cache4], _ => pileHandle += 2, _ => { }, out _);
        Require(BinaryPrimitives.ReadUInt16LittleEndian(cached4.Objects[cached4.Map[(64 + 18) * 3 + 2]].AsSpan(2)) != 0,
            "Level 4 stair pile missing after descending and reopening the save.");
        var stairLoot4 = Load("fresh-stair-loot4.sav.gz", new DateTime(2026, 12, 27, 1, 30, 1));
        Require(stairLoot4.Move(9).State is { Level: 3, X: 33, Y: 7, Clock: 4151 } &&
            ItemStore.Read32(stairLoot4.World.Player.Data, 0x4fca) == 0x4a6c090eu &&
            Convert.ToHexStringLower(SHA256.HashData(stairLoot4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9b3edc294e04692c653b3ab767d8bc23adfd76bac48061e533125807f5e9b2fc",
            "Level 4 stair with a floor pile failed to return to Level 3.");
        var shadow3 = Load("fresh-shadow3.sav.gz");
        for (int i = 0; i < 10; i++) shadow3.Move(7);
        Require(shadow3.Move(7) is { State: { Health: 1, Clock: 3251 }, Message: "You missed the Shadow!\nThe Shadow hits you!" } &&
            ItemStore.Read32(shadow3.World.Player.Data, 0x4fca) == 0x19feb03eu, "Level 3 Shadow exchange diverged.");
        var shadowReturn3 = Load("fresh-shadow-return3.sav.gz");
        shadowReturn3.Move(5);
        shadowReturn3.Move(6);
        Require(shadowReturn3.Move(6).State is { Health: 4, Clock: 3751 } &&
            ItemStore.Read32(shadowReturn3.World.Player.Data, 0x4fca) == 0xfd9b441bu, "Level 3 Shadow follow-up diverged.");
        var giantRat4 = Load("fresh-giant-rat4.sav.gz");
        giantRat4.Move(1);
        giantRat4.Move(1);
        Require(giantRat4.Move(1) is { State: { Health: 11, Clock: 4326 }, Message: "You hit the Giant Rat!\nThe Giant Rat is dead!" } &&
            ItemStore.Read32(giantRat4.World.Player.Data, 0x4fca) == 0x1e3ee5c4u &&
            Convert.ToHexStringLower(SHA256.HashData(giantRat4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c7a2649f7e262b2aa82e8a707463741b8e12daa10e432dde49a262e9edf14fd9", "Level 4 Giant Rat kill diverged.");
        Require(giantRat4.Move(1).State is { X: 43, Y: 20, Clock: 4351 } &&
            ItemStore.Read32(giantRat4.World.Player.Data, 0x4fca) == 0x4fccf1f5u, "Giant Rat square remained blocked.");
        var kobold3 = Load("fresh-kobold3.sav.gz");
        Require(kobold3.Move(3).State is { Health: -4, Clock: 3401 } &&
            ItemStore.Read32(kobold3.World.Player.Data, 0x4fca) == 0x59468f95u, "Level 3 Kobold and Rat-Man turn diverged.");
        var goblinReturn = Load("fresh-follower-goblin2.sav.gz");
        foreach (var (tick, hp, seed) in new[] { (3051, 11, 0x2a621ef4u), (3101, 10, 0x53d5c801u),
            (3151, 7, 0xb972ad7au), (3201, 7, 0xc0c58de6u) })
        {
            var hit = goblinReturn.Move(1).State;
            Require(hit.Clock == tick && hit.Health == hp && ItemStore.Read32(goblinReturn.World.Player.Data, 0x4fca) == seed,
                $"Returning Goblin melee diverged at {tick}.");
        }
        var arch3 = Load("fresh-arch3.sav.gz");
        Require(arch3.Move(5) is { State: { Y: 23, Clock: 3201 }, Message: "You feel a sense of relief as you pass under the archway!" } &&
            Convert.ToHexStringLower(SHA256.HashData(arch3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "64e72a47e09d55cf8a9055b01d22b39d9266a87321c55ee292f1b3d0e651439f",
            "Level 3 inherited archway crossing diverged.");
        var hillGiant3 = Load("fresh-hill-giant3.sav.gz");
        Require(hillGiant3.Move(7).State.Clock == 4751 &&
            hillGiant3.Scene().Operations.Where(op => op.X == 544 && op.Y == 640).SequenceEqual(
                new SceneDraw[] { new(1, 0x9200, 544, 640, 32, 32), new(2, 332, 544, 640, 32, 32) }),
            "Level 3 Hill Giant repaint on unseen keep terrain diverged.");
        var troll8 = Load("fresh-troll8.sav.gz");
        Require(troll8.Move(7).State is { Health: -3, Clock: 5851 } &&
            ItemStore.Read32(troll8.World.Player.Data, 0x4fca) == 0xd5aa399du, "Level 8 fatal Troll turn diverged.");
        var whiteWolf8 = Load("fresh-white-wolf8.sav.gz");
        Require(whiteWolf8.Move(3).State is { Health: 4, Clock: 5626 } &&
            ItemStore.Read32(whiteWolf8.World.Player.Data, 0x4fca) == 0x0669dfb5u, "Level 8 White Wolf melee diverged.");
        var roomLoot6 = Load("fresh-room-loot6.sav.gz");
        var lootRecord6 = roomLoot6.World.MapObjects[9].ToArray();
        Require(roomLoot6.Move(3).State is { Health: 1, X: 52, Y: 47, Clock: 5351 } &&
            roomLoot6.World.MapObjects[9].SequenceEqual(lootRecord6) &&
            ItemStore.Read32(roomLoot6.World.Player.Data, 0x4fca) == 0xde4b7dafu &&
            Convert.ToHexStringLower(SHA256.HashData(roomLoot6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "74daa9f9ec4c7ac5c0b8bb3570c66e87607dd0cd89eaf11078a5315decc032b0",
            "Level 6 loot square and Ogre turn diverged.");
        var ambush3 = Load("fresh-viper-ambush3.sav.gz");
        Require(ambush3.Move(3).State is { Health: 7, Clock: 3001 } &&
            ItemStore.Read32(ambush3.World.Player.Data, 0x4fca) == 0x697f3203u &&
            ambush3.Move(3).State is { Health: 5, Clock: 3051 } &&
            ItemStore.Read32(ambush3.World.Player.Data, 0x4fca) == 0x4e14768eu,
            "Level 3 Viper and Manticore ambush diverged from CASTLE2.");
        var slimeStair = Load("fresh-slime-stair4.sav.gz");
        Require(slimeStair.Move(5).State is { Clock: 3426, Health: 1 } &&
            ItemStore.Read32(slimeStair.World.Player.Data, 0x4fca) == 0x266ea010u &&
            slimeStair.Move(5).State is { Clock: 3476, Health: -9 } &&
            ItemStore.Read32(slimeStair.World.Player.Data, 0x4fca) == 0xf07adc2du,
            "Slime immunity and fatal acid strikes on the Level 4 stair diverged.");
        var dayStair7 = Load("fresh-day-stair7.sav.gz", new DateTime(2026, 12, 27, 1, 30, 46));
        var arrivalDay8 = dayStair7.Move(10).State;
        Require(arrivalDay8 is { Level: 8, X: 50, Y: 54, Clock: 6001, Health: 7 } &&
            ItemStore.Word(dayStair7.World.Player.Data, 0x4ee6) == 0 &&
            dayStair7.Move(1).State is { Health: 7, Clock: 6026 } &&
            ItemStore.Read32(dayStair7.World.Player.Data, 0x4fca) == 0xbb0c39c8u,
            "Level 7 descent did not expire the room timer on day rollover.");
        // C# caches Level 9 separately. CASTLE2 reloads this landing with the same countdown.
        var dayStair9 = Load("fresh-day-stair9.sav.gz", new DateTime(2026, 12, 27, 1, 30, 46));
        Require(dayStair9.Move(10).State is { Level: 10, Clock: 13201, X: 2, Y: 23 } &&
            ItemStore.Word(dayStair9.World.Player.Data, 0x4ee6) == 5 &&
            ItemStore.Read32(dayStair9.World.Player.Data, 0x4fca) == 0x3a0cabe5u &&
            dayStair9.Move(9).State is { Level: 9, X: 3, Y: 46, Clock: 13226 },
            "Level 9 stair day countdown diverged.");
        var west10 = Load("fresh-day-west10.sav.gz");
        Require(west10.Move(7).State is { Clock: 13801, X: 16, Y: 32 } &&
            ItemStore.Word(west10.World.Player.Data, 0x4ee6) == 4 &&
            ItemStore.Read32(west10.World.Player.Data, 0x4fca) == 0xb5711766u,
            "Level 10 movement day countdown diverged.");
        var teleport8 = Load("fresh-teleport-stair8.sav.gz");
        Require(teleport8.Move(5) is { State: { X: 39, Y: 14, Health: 11, Clock: 11301 }, Message: "You trigger a teleport trap!" } &&
            ItemStore.Read32(teleport8.World.Player.Data, 0x4fca) == 0x5fe06b73u &&
            Convert.ToHexStringLower(SHA256.HashData(teleport8.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b7ca906866d54bd786a8c20c4bdc309ccab0b660bf5a9b4d1e9ca9df0429b7b5",
            "Level 8 teleport trap beside the stair diverged from CASTLE2.");
        var west15 = Load("fresh-west15.sav.gz");
        foreach (ushort direction in new ushort[] { 4, 3, 4, 4 }) west15.Move(direction);
        Require(ItemStore.Read32(west15.World.Player.Data, 0x4fca) == 0xe6a66513u &&
            Convert.ToHexStringLower(SHA256.HashData(west15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2a4f80cc830a818c7dbf46784f6d3225d1350a86b4a01b0a50c4c84bd3fb2fc4",
            "Level 15 dormant wizard turns diverged.");
        var southwest11 = Load("fresh-southwest11.sav.gz");
        for (int i = 0; i < 4; i++) southwest11.Move(6);
        Require(ItemStore.Read32(southwest11.World.Player.Data, 0x4fca) == 0x9c185289u &&
            Convert.ToHexStringLower(SHA256.HashData(southwest11.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "db19556961393eb762cfe4ebeb596bad8da9cf9fa5ca0b051da0f1cb87476287",
            "Level 11 dormant creature turns diverged.");
        for (int i = 0; i < 3; i++) southwest11.Move(7);
        Require(ItemStore.Word(southwest11.World.Player.Data, 0x4ee6) == 0 &&
            ItemStore.Read32(southwest11.World.Player.Data, 0x4fca) == 0x8cc7b6e2u &&
            Convert.ToHexStringLower(SHA256.HashData(southwest11.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "26fce11ef6cba96eede782dc53e0430731e3c6bdb0bff8baa91f09feb30d37aa",
            "The Level 6 countdown did not expire on Level 11.");
        southwest11.Move(7);
        southwest11.Move(7);
        Require(southwest11.Move(7) is { State: { Health: 10, Clock: 16276 }, Message: "You are engulfed in flames!" } &&
            ItemStore.Read32(southwest11.World.Player.Data, 0x4fca) == 0x2172a8b3u &&
            Convert.ToHexStringLower(SHA256.HashData(southwest11.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "874ecb9e14ca90987b40fc226d8085198f0e889a4d1c31f222460868e35fcfd9",
            "Level 11 fire trap diverged.");
        Require(southwest11.Scene().Operations.Where(op => op.X == 992 && op.Y == 1568)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 26, 323 }), "Level 11 spent trap repaint diverged.");
        var westPit6 = Load("fresh-west-pit6.sav.gz");
        Require(westPit6.Move(1) is { State: { Health: 10, Clock: 9901 }, Message: "You fell into a pit!" } &&
            ItemStore.Read32(westPit6.World.Player.Data, 0x4fca) == 0x06c5ec42u &&
            Convert.ToHexStringLower(SHA256.HashData(westPit6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "31de245b9e0554994006736bdd1dc4fa924f20e614131c2b3a2044a8bc098779",
            "Level 6 hidden pit diverged from CASTLE2.");
        var returnRoom6 = Load("fresh-return-room6.sav.gz");
        Require(returnRoom6.Move(6).State is { X: 49, Y: 37, Clock: 5551, Health: 8 } &&
            Convert.ToHexStringLower(SHA256.HashData(returnRoom6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8cc2ea50a34eeca7a3cb3d3aa0c0b5709b349a980ce405bdc8e2bde51300e3ff",
            "Level 6 room reveal from the downward stair diverged.");
        var skeleton7 = Load("fresh-skeleton7.sav.gz");
        for (int i = 0; i < 3; i++) skeleton7.Move(5);
        Require(skeleton7.Move(5).State is { Health: 6, Clock: 5626 } &&
            ItemStore.Read32(skeleton7.World.Player.Data, 0x4fca) == 0x728cace2u, "First Level 7 Skeleton strike diverged.");
        skeleton7.Scene();
        Require(
            skeleton7.Move(5).State is { Health: 2, Clock: 5676 } &&
            ItemStore.Read32(skeleton7.World.Player.Data, 0x4fca) == 0x9639c1ccu,
            "Level 7 Skeleton strikes diverged from CASTLE2.");
        var wolfMan3 = Load("fresh-wolf-man3.sav.gz");
        Require(wolfMan3.Move(3).State is { Health: 3, Clock: 2976 } &&
            wolfMan3.Move(3).State is { Health: 0, Clock: 3026 } &&
            ItemStore.Read32(wolfMan3.World.Player.Data, 0x4fca) == 0x1364c2dbu,
            "Level 3 Wolf-Man attack diverged from CASTLE2.");
        var whiteDragon5 = Load("fresh-white-dragon5.sav.gz");
        Require(whiteDragon5.Move(8).State is { Health: -3, Clock: 3501 } &&
            ItemStore.Read32(whiteDragon5.World.Player.Data, 0x4fca) == 0xc73d1807u,
            "Level 5 Young Adult White Dragon retaliation diverged.");
        var shore16 = Load("fresh-shore16.sav.gz");
        Require(shore16.Scene().Operations.Where(op => op.Y == 352 && op.X is 928 or 992)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 43, 0x9200, 371, 0x9200, 371 }),
            "Level 16 shore and Barrow Wight repaint diverged from CASTLE2.");
        Require(shore16.Move(4).State is { Health: 18, Clock: 24676 } &&
            shore16.World.Player.Data[0x4e40] == 0 &&
            ItemStore.Read32(shore16.World.Player.Data, 0x4fca) == 0x3355b7b2u,
            "Level 16 Barrow Wight collision consumed the story or diverged from CASTLE2.");
        var phase16 = Load("fresh-shore16.sav.gz");
        phase16.CastSpell(4);
        Require(phase16.Scene().Operations.Count(op => op.X == 960 && op.Y == 448 && op.Mirrored) == 2,
            "Level 16 Castle Wight should be mirrored on both native passes.");
        phase16.CastSpell(4);
        phase16.Move(8);
        phase16.Move(8);
        Require(phase16.Scene().Operations.Any(op => op.X == 928 && op.Y == 576 && op.Mirrored),
            "Level 16 unseen Wight repaint diverged.");
        phase16.Move(1);
        _ = phase16.Scene();
        Require(phase16.Move(2).State.Story?.Page == 12, "The crossing should trigger page 12.");
        phase16.AdvanceStory();
        for (int i = 0; i < 3; i++) phase16.Move(2);
        Require(phase16.Scene().Operations.Where(op => op.X == 992 && op.Y == 512)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 41, 371, 0x9200, 41, 371 }),
            "Level 16 Wight bridge repaint diverged.");
        var glyph16 = Load("fresh-glyph16.sav.gz");
        var loss16 = glyph16.Move(3);
        Require(loss16.State is { Health: 18, Clock: 25051 } &&
            loss16.Message?.EndsWith("You lose  Dexterity", StringComparison.Ordinal) == true &&
            ItemStore.Read32(glyph16.World.Player.Data, 0x4fca) == 0xb09dec5eu,
            "Level 16 Dexterity glyph diverged from CASTLE2.");
        var icons19 = Load("fresh-icon19.sav.gz").Scene().Operations;
        Require(icons19.Where(op => op.X == 1280 && op.Y == 1536)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 10 }) &&
            icons19.Where(op => op.X == 1344 && op.Y == 1600)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 11 }),
            "Level 19 terrain icon diverged from CASTLE2.");
        var bear22 = Load("fresh-bear22.sav.gz");
        Require(bear22.Move(1).State is { Health: 10, Clock: 41076 } &&
            ItemStore.Read32(bear22.World.Player.Data, 0x4fca) == 0xc67ea9bau,
            "Level 22 Cave Bear bite diverged from CASTLE2.");
        var wake18 = Load("fresh-wake18.sav.gz");
        Require(wake18.Move(2).State is { Health: 18, Clock: 25626 } &&
            ItemStore.Read32(wake18.World.Player.Data, 0x4fca) == 0x61bb5b26u,
            "Level 18 species 119 did not act on waking.");
        var pit21 = Load("fresh-pit21.sav.gz");
        Require(pit21.Move(5).State is { Health: 11, Clock: 28401 } &&
            ItemStore.Read32(pit21.World.Player.Data, 0x4fca) == 0x733a6de8u,
            "Level 21 hidden pit diverged from CASTLE2.");
        var giant23 = Load("fresh-giant23.sav.gz");
        Require(giant23.Move(3).State is { Health: 12, Clock: 30501 } &&
            ItemStore.Read32(giant23.World.Player.Data, 0x4fca) == 0x16eb778fu &&
            Convert.ToHexStringLower(SHA256.HashData(giant23.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "744d97c6d40af9bcc54d41fc9f3c263aeb96f5c8013a841eeda98b4e4a00ac75",
            "Level 23 Hill Giant movement after Phase Door diverged.");
        var pursuit23 = Load("fresh-pursuit23.sav.gz");
        Require(pursuit23.Move(8).State is { Health: 2, Clock: 31476 } &&
            ItemStore.Read32(pursuit23.World.Player.Data, 0x4fca) == 0xee375919u &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit23.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "d1a4b192d8961cedec7d8e4c9519212e83054e29d94096fe84b42ad2be5ce34a",
            "Level 23 species 80 pursuit diverged during the Necromancer attack.");
        var corner24 = Load("fresh-corner24.sav.gz");
        Require(corner24.Move(6).State is { Health: 14, Clock: 31276 } &&
            ItemStore.Read32(corner24.World.Player.Data, 0x4fca) == 0xbf3301bdu &&
            Convert.ToHexStringLower(SHA256.HashData(corner24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0a911643534cd7ddb6573eb1e84336d92f7f782895a13fd900b4b85a6cab9742",
            "Level 24 species 82 pursuit diverged after the corner.");
        var wizard27 = Load("fresh-wizard27.sav.gz");
        var wait27 = wizard27.Move(80);
        Require(!wait27.RestPending && wait27.State is { Health: 13, Clock: 32176 } &&
            ItemStore.Read32(wizard27.World.Player.Data, 0x4fca) == 0x0a7254fcu,
            "Level 27 dormant wizard diverged on interrupted rest.");
        var devil27 = Load("fresh-wizard27.sav.gz");
        devil27.Move(5);
        Require(devil27.Move(5).State is { Health: 3, Clock: 32151 } &&
            ItemStore.Read32(devil27.World.Player.Data, 0x4fca) == 0x6bdc071fu,
            "Level 27 Horned Devil evasion and burn diverged.");
        Require(Load("fresh-stair27.sav.gz").Scene().Operations.Where(op => op.X == 1120 && op.Y == 192)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9000, 4, 351 }),
            "Level 27 unseen stair repaint diverged from CASTLE2.");
        var wight25 = Load("fresh-wight25.sav.gz");
        wight25.CastSpell(21);
        Require(wight25.Snapshot() is { Health: 17, Mana: 16, Clock: 507026 } &&
            ItemStore.Read32(wight25.World.Player.Data, 0x4fca) == 0x12090980u &&
            Convert.ToHexStringLower(SHA256.HashData(wight25.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7fb6ec9ad9b5338df723ac061018021c3f622c6b6e0b5afa9365a1d26d89857a",
            "Level 25 Barrow Wight pursuit diverged on Resist Acid.");
        var pursuit15 = Load("fresh-pursuit15.sav.gz");
        pursuit15.CastSpell(4);
        Require(pursuit15.Snapshot() is { X: 33, Y: 7, Health: 11, Clock: 510426 } &&
            ItemStore.Read32(pursuit15.World.Player.Data, 0x4fca) == 0x7e142bedu &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "611fddd2b8ba65dc184399f5c70993f67417ca8c4487c044040d38fe2efb8e84",
            "Level 15 species 5 lost its target on Phase Door.");
        var seen3 = Load("fresh-seen3.sav.gz");
        var still3 = Load("fresh-still3.sav.gz");
        Require(seen3.Move(8).State is { Health: 6, Clock: 515751 } &&
            ItemStore.Read32(seen3.World.Player.Data, 0x4fca) == 0x25620120u &&
            still3.Move(7).State is { Health: 6, Clock: 515876 } &&
            ItemStore.Read32(still3.World.Player.Data, 0x4fca) == 0x73241bcau,
            "Seen Level 3 Giant Scorpion dodge or hit diverged.");
        var returnScorpion3 = Load("fresh-scorpion-return3.sav.gz");
        foreach (char digit in "95333555555555") returnScorpion3.Move((ushort)(digit - 48));
        Require(returnScorpion3.Snapshot() is { Level: 1, X: 12, Y: 0, Health: 17, Clock: 545851 },
            "Scorpion kill left a stale spare handle across the arch.");
        var returnBear4 = Load("fresh-bear-return4.sav.gz");
        foreach (char digit in "6777") returnBear4.Move((ushort)(digit - 48));
        Require(returnBear4.Snapshot() is { Level: 4, X: 36, Y: 30, Health: 17, Clock: 721826 } &&
            ItemStore.Read32(returnBear4.World.Player.Data, 0x4fca) == 0x0193c6d5u,
            "Level 4 Cave Bear dodge diverged.");
        var returnGreen5 = Load("fresh-green-return5.sav.gz");
        returnGreen5.Move(1);
        returnGreen5.Move(1);
        Require(returnGreen5.Move(1).State is { X: 4, Y: 15, Health: 4, Clock: 722201 } &&
            ItemStore.Read32(returnGreen5.World.Player.Data, 0x4fca) == 0x6b139763u,
            "Level 5 Young Adult Green Dragon dodge and retaliation diverged.");
        var hall18 = Load("fresh-hall18.sav.gz");
        foreach (char action in "rrprrp4prprrp5p")
            if (action is 'p' or 'r') hall18.CastSpell((ushort)(action == 'p' ? 4 : 21));
            else hall18.Move((ushort)(action - 48));
        Require(hall18.Scene().Operations.Where(op => op.Y == 1728 && op.X is 384 or 416)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9201, 0x9201 }),
            "Level 18 hall repaint diverged from CASTLE2.");
        var phaseThrym = Load("fresh-thrym-phase22.sav.gz");
        phaseThrym.CastSpell(4);
        Require(phaseThrym.Snapshot() is { X: 17, Y: 26, Health: 23, Clock: 752476 } &&
            ItemStore.Read32(phaseThrym.World.Player.Data, 0x4fca) == 0x44d290fcu &&
            Convert.ToHexStringLower(SHA256.HashData(phaseThrym.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "f840229ba4aa3c004356d494372698611679d3e736a58058d69ed3123d93049e",
            "Thrym lost the last known player position after Phase Door.");
        var hall22 = Load("fresh-thrym-hall22.sav.gz");
        hall22.CastSpell(4);
        Require(hall22.Scene().Operations.Where(op => (op.X, op.Y) is (768, 736) or (1056, 800))
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9201, 10, 355, 0x9201, 0x9201, 10, 355 }),
            "Level 22 hall and Thrym repaint diverged from CASTLE2.");
        var fireWest24 = Load("fresh-fire-west24.sav.gz");
        Require(fireWest24.Move(6).State is { X: 9, Y: 13, Health: 19, Clock: 756551 } &&
            ItemStore.Read32(fireWest24.World.Player.Data, 0x4fca) == 0x0eb16453u &&
            Convert.ToHexStringLower(SHA256.HashData(fireWest24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "6e2cbe49799b6b63a83f6de49556ce3de6573369be4a6e09439b89cb7c955068",
            "Level 24 Fire Elemental westward movement diverged.");
        var stair24 = Load("fresh-thiassa-stair24.sav.gz");
        stair24.CastSpell(4);
        Require(stair24.Scene().Operations.Where(op => op.X == 1536 && op.Y == 1888)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9000, 5, 330 }),
            "Level 24 stair repaint under the Fire Giant diverged.");
        var dragonMemory24 = Load("fresh-dragon-memory24.sav.gz");
        Require(dragonMemory24.Move(8).State is { X: 42, Y: 45, Clock: 758951 } &&
            ItemStore.Read32(dragonMemory24.World.Player.Data, 0x4fca) == 0xdda8ada6u &&
            Convert.ToHexStringLower(SHA256.HashData(dragonMemory24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b5b81bdc5bc7900f79c5ed6cdd39152ed13021cd998e0c39c44d3366e1327edc",
            "Level 24 dragon did not pursue the remembered target.");
        dragonMemory24.Scene();
        var dragonNorth24 = Load("fresh-dragon-north24.sav.gz");
        Require(dragonNorth24.Move(3).State is { X: 45, Y: 56, Health: 6, Clock: 759701 } &&
            ItemStore.Read32(dragonNorth24.World.Player.Data, 0x4fca) == 0xdda48d63u &&
            Convert.ToHexStringLower(SHA256.HashData(dragonNorth24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2d89af0866bf9bd196095eb34c0dee6b6676c89eab9ece472e258b967ba52339",
            "Level 24 dragon did not wander north after losing its target.");
        var hallWander24 = Load("fresh-hall-wander24.sav.gz");
        hallWander24.CastSpell(21);
        Require(hallWander24.Snapshot() is { X: 43, Y: 56, Health: 29, Clock: 758451 } &&
            ItemStore.Read32(hallWander24.World.Player.Data, 0x4fca) == 0x8c1c6187u &&
            Convert.ToHexStringLower(SHA256.HashData(hallWander24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a32b56449b689a2f7cbd4205b63986320c85db7185a6620fd69f4e65980f7c61",
            "Level 24 species 14 wandering after Resist Acid diverged.");
        var remember24 = Load("fresh-remember24.sav.gz");
        remember24.CastSpell(4);
        Require(remember24.Snapshot() is { X: 49, Y: 37, Health: 29, Clock: 759776 } &&
            ItemStore.Read32(remember24.World.Player.Data, 0x4fca) == 0x2a0672bau &&
            Convert.ToHexStringLower(SHA256.HashData(remember24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "395b36f4d231a5abcf153a718d0df7e4fc270fe5972d8206f4e3210b6e00d336",
            "Level 24 species 120 pursuit after Phase Door diverged.");
        var wake25 = Load("fresh-abyss-wake25.sav.gz");
        wake25.CastSpell(4);
        Require(wake25.Snapshot() is { X: 33, Y: 12, Health: 7, Clock: 764276 } &&
            ItemStore.Read32(wake25.World.Player.Data, 0x4fca) == 0xf5f879b1u,
            "Level 25 Abyss Fiend missed the Phase Door arrival.");
        _ = wake25.Scene();
        wake25.CastSpell(0);
        Require(wake25.Snapshot() is { Health: 8, Clock: 764326 } &&
            ItemStore.Read32(wake25.World.Player.Data, 0x4fca) == 0x12db7c20u,
            "Level 25 Abyss Fiend burn diverged.");
        var wander25 = Load("fresh-abyss-wander25.sav.gz");
        wander25.CastSpell(4);
        Require(wander25.Snapshot() is { X: 19, Y: 19, Health: 1, Clock: 764376 } &&
            ItemStore.Read32(wander25.World.Player.Data, 0x4fca) == 0x5c7541f5u &&
            Convert.ToHexStringLower(SHA256.HashData(wander25.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8b735e0896fcb97c46c72ac35afc9b5d4126f9fffd6ea761d351626c4847c4f3",
            "Level 25 Abyss Fiend movement after Phase Door diverged.");
        var helmBear22 = Load("fresh-helm-bear22.sav.gz");
        helmBear22.CastSpell(4);
        Require(helmBear22.Snapshot() is { X: 9, Y: 53, Health: 32, Clock: 813701 } &&
            ItemStore.Read32(helmBear22.World.Player.Data, 0x4fca) == 0x927984c0u &&
            Convert.ToHexStringLower(SHA256.HashData(helmBear22.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "f82296ca2fd797a5cdea7a43e170d01098a21348e95debb798d5069a22fbb9d6",
            "Helm return helmBear22 diverged from CASTLE2.");
        var helmArrival17 = Load("fresh-helm-helmArrival17.sav.gz");
        helmArrival17.Move(9);
        Require(helmArrival17.Snapshot() is { X: 23, Y: 36, Health: 32, Clock: 814926 } &&
            helmArrival17.Snapshot().Level == 17, "Helm return failed to restore Level 17.");
        var helmPursuit17 = Load("fresh-helm-helmPursuit17.sav.gz");
        helmPursuit17.CastSpell(21);
        Require(helmPursuit17.Snapshot() is { X: 23, Y: 36, Health: 32, Clock: 814976 } &&
            ItemStore.Read32(helmPursuit17.World.Player.Data, 0x4fca) == 0x861720d8u &&
            Convert.ToHexStringLower(SHA256.HashData(helmPursuit17.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7bf649da0bc940209c061c361dce11cc793ce360cfb766e510fbf478fc7b0dda",
            "Helm return helmPursuit17 diverged from CASTLE2.");
        var glob5 = Load("fresh-helm-glob5.sav.gz");
        glob5.CastSpell(4);
        Require(glob5.Snapshot() is { X: 22, Y: 52, Health: 29, Clock: 819701 } &&
            ItemStore.Read32(glob5.World.Player.Data, 0x4fca) == 0x694224cbu &&
            Convert.ToHexStringLower(SHA256.HashData(glob5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "24783703cda0a94e93734062445305e68c5954684a330ef72a62ab56a08282a7",
            "Helm return glob5 diverged from CASTLE2.");
        var room8 = Load("fresh-north-room8.sav.gz");
        room8.Move(1);
        Require(room8.Snapshot() is { X: 21, Y: 15, Health: 2, Clock: 7026 } &&
            ItemStore.Read32(room8.World.Player.Data, 0x4fca) == 0x84335ca4u &&
            Convert.ToHexStringLower(SHA256.HashData(room8.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b097c23ae0dbfeda5375bb0033e0eba98806701a62def8476559629465f9ce2b",
            "Level 8 northern room entry diverged from CASTLE2.");
        var sleepingBear9 = Load("fresh-north-sleepingBear9.sav.gz");
        sleepingBear9.Move(1);
        Require(sleepingBear9.Snapshot() is { X: 51, Y: 13, Health: 3, Clock: 7301 } &&
            sleepingBear9.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 23 && a[22] == 4 && a[23] == 53 &&
                ItemStore.Word(a, 10) == 14 && ItemStore.Read32(a, 14) == 7301) &&
            ItemStore.Read32(sleepingBear9.World.Player.Data, 0x4fca) == 0xcbb61ebfu &&
            Convert.ToHexStringLower(SHA256.HashData(sleepingBear9.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "766241dc8487c13fe8e850201d485bb691506e10d177b85b3be995f86c714bf8",
            "Northern route sleepingBear9 diverged from CASTLE2.");
        var mantArrival8 = Load("fresh-north-mantArrival8.sav.gz");
        mantArrival8.Move(1);
        Require(mantArrival8.Snapshot() is { X: 35, Y: 41, Health: 6, Clock: 6076 } &&
            ItemStore.Read32(mantArrival8.World.Player.Data, 0x4fca) == 0x0b491358u &&
            Convert.ToHexStringLower(SHA256.HashData(mantArrival8.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0f3c8aa5ae0a48d21b52d467983ca8379747f529d5219ad4e7c4a55111ebcf74",
            "Northern route mantArrival8 diverged from CASTLE2.");
        var evilWarrior10 = Load("fresh-north-evilWarrior10.sav.gz");
        evilWarrior10.Move(7);
        Require(evilWarrior10.Snapshot() is { X: 35, Y: 40, Health: -4, Clock: 14251 } &&
            ItemStore.Read32(evilWarrior10.World.Player.Data, 0x4fca) == 0xf73c7e5fu &&
            Convert.ToHexStringLower(SHA256.HashData(evilWarrior10.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "51f07a8a604edfe85f9039defa6f91f66b0d0542972c0d119315daf503ea8882",
            "Northern route evilWarrior10 diverged from CASTLE2.");
        var wander16 = Load("fresh-north-wander16.sav.gz");
        wander16.CastSpell(4);
        Require(wander16.Snapshot() is { X: 51, Y: 23, Health: 3, Clock: 27226 } &&
            ItemStore.Read32(wander16.World.Player.Data, 0x4fca) == 0xb3d81f00u &&
            Convert.ToHexStringLower(SHA256.HashData(wander16.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "70e90a5506b541152d5ffe30834573364b601c6aba03ee1e7d8cb3233a03c16a",
            "Northern route wander16 diverged from CASTLE2.");
        var paint16 = Load("fresh-north-paint16.sav.gz");
        paint16.Move(7);
        Require(paint16.Snapshot() is { X: 58, Y: 30, Health: 16, Clock: 41751 } &&
            ItemStore.Read32(paint16.World.Player.Data, 0x4fca) == 0xb308a76eu &&
            Convert.ToHexStringLower(SHA256.HashData(paint16.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "f963ac5d95da81c6c30c902f0549fd07fd7749ed588ff37e947325bbbbe5fe40",
            "Northern route paint16 diverged from CASTLE2.");
        Require(EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, paint16.World, 16)?.Operations
            .Where(op => op.X == 1824 && op.Y == 928).Select(op => op.ResourceId).SequenceEqual(new ushort[] { 37376, 6 }) == true,
            "Level 16 revealed trap did not paint the native brush and icon.");
        var eastPaint16 = Load("fresh-north-eastPaint16.sav.gz");
        eastPaint16.Move(4);
        Require(eastPaint16.Snapshot() is { X: 56, Y: 34, Health: 16, Clock: 46601 } &&
            ItemStore.Read32(eastPaint16.World.Player.Data, 0x4fca) == 0x5c920905u &&
            Convert.ToHexStringLower(SHA256.HashData(eastPaint16.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "d55971779c9cb0152c8edfb12d04dc044601051047a38798264d120d7f4f162c",
            "Northern route eastPaint16 diverged from CASTLE2.");
        Require(EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, eastPaint16.World, 16)?.Operations
            .Where(op => op.X == 1824 && op.Y == 1120).Select(op => op.ResourceId).SequenceEqual(new ushort[] { 37376, 28 }) == true,
            "Level 16 eastern floor did not paint the native brush and icon.");
        var search16 = Load("fresh-north-search16.sav.gz");
        search16.Move(42);
        Require(search16.Snapshot() is { X: 21, Y: 30, Health: 16, Clock: 74926 } &&
            ItemStore.Read32(search16.World.Player.Data, 0x4fca) == 0xbaa3cd5eu &&
            Convert.ToHexStringLower(SHA256.HashData(search16.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "88681393df50aea74fb8e3ae8c43d8d5bb38b3ef8665c939d4bd69ebb19bc3b4",
            "Northern route search16 diverged from CASTLE2.");
        Require(search16.Scene().Operations.Count(op => op.X == 672 && op.Y == 928 && op.Mirrored) == 2,
            "Level 16 interrupted search lost a mirrored actor pass.");
        var earth17 = Load("fresh-north-earth17.sav.gz");
        earth17.Move(2);
        Require(earth17.Snapshot() is { X: 15, Y: 11, Health: -3, Clock: 72976 } &&
            ItemStore.Read32(earth17.World.Player.Data, 0x4fca) == 0xbfbdb171u &&
            Convert.ToHexStringLower(SHA256.HashData(earth17.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a8b0eb04f95f10ee16ef514252e73bb30f6055897383737982359c226a06bf4e",
            "Northern route earth17 diverged from CASTLE2.");
        var shadow18 = Load("fresh-north-shadow18.sav.gz");
        shadow18.Move(42);
        Require(shadow18.Snapshot() is { X: 54, Y: 13, Health: 12, Clock: 73651 } &&
            ItemStore.Read32(shadow18.World.Player.Data, 0x4fca) == 0x16ed859bu &&
            Convert.ToHexStringLower(SHA256.HashData(shadow18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "85f13e32ad37f1d0855e368ea46b2881e24e5002b0a58b2b11bb862335474e47",
            "Northern route shadow18 diverged from CASTLE2.");
        var fire18 = Load("fresh-north-fire18.sav.gz");
        fire18.Move(7);
        Require(fire18.Snapshot() is { X: 44, Y: 15, Health: 7, Clock: 73851 } &&
            ItemStore.Read32(fire18.World.Player.Data, 0x4fca) == 0xbfa6153fu &&
            Convert.ToHexStringLower(SHA256.HashData(fire18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "928f40e60c91755df3edaa9c10d07924ba5599bed096c4451e0de745bed1e98d",
            "Northern route fire18 diverged from CASTLE2.");
        Require(fire18.Scene().Operations.Where(op => op.X == 1408 && op.Y == 480).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 26, 323 }), "Level 18 fire glyph lost its floor or player overlay.");
        var giant18 = Load("fresh-north-giant18.sav.gz");
        giant18.Move(7);
        Require(giant18.Snapshot() is { X: 20, Y: 21, Health: 3, Clock: 74601 } &&
            ItemStore.Read32(giant18.World.Player.Data, 0x4fca) == 0x1b565ca7u &&
            Convert.ToHexStringLower(SHA256.HashData(giant18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "16e218857e74784d1c900262958b4507d5188af8751d4f3ca4bb7b2e12981afe",
            "Northern route giant18 diverged from CASTLE2.");
        var shadowStair18 = Load("fresh-north-shadow18.sav.gz");
        shadowStair18.Move(9);
        Require(shadowStair18.Snapshot() is { X: 54, Y: 13, Health: 11, Clock: 73651 } &&
            ItemStore.Read32(shadowStair18.World.Player.Data, 0x4fca) == 0x800f25ecu &&
            Convert.ToHexStringLower(SHA256.HashData(shadowStair18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "5ee57b85b007e3b0daee696b92be18cfe1f94f25f3950351661162cb23ba9ca3",
            "Northern route shadowStair18 diverged from CASTLE2.");
        var stone18 = Load("fresh-north-stone18.sav.gz");
        stone18.Move(2);
        Require(stone18.Snapshot() is { X: 26, Y: 8, Health: -8, Clock: 74601 } &&
            ItemStore.Read32(stone18.World.Player.Data, 0x4fca) == 0xa383acbcu &&
            Convert.ToHexStringLower(SHA256.HashData(stone18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "81fa78e923d3d3b421cb9e9b794093e6878fc3acf0e0ef382e70063b9c53765a",
            "Northern route stone18 diverged from CASTLE2.");
        Require(stone18.Scene().Operations.Where(op => op.X == 1408 && op.Y == 480).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 26 }), "Level 18 fire glyph missing after lethal boulder.");
        var ice18 = Load("fresh-north-ice18.sav.gz");
        ice18.Move(4);
        Require(ice18.Snapshot() is { X: 33, Y: 22, Health: -4, Clock: 74801 } &&
            ItemStore.Read32(ice18.World.Player.Data, 0x4fca) == 0xb90b69a0u &&
            Convert.ToHexStringLower(SHA256.HashData(ice18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7b21ca900f6ca445a701329cbb4594a174d0445f314b1ef25731b7ad6c63bf4d",
            "Northern route ice18 diverged from CASTLE2.");
        var return17 = Load("fresh-north-return17.sav.gz");
        return17.Move(10);
        Require(return17.Snapshot() is { X: 13, Y: 12, Health: 16, Clock: 252201 } &&
            ItemStore.Read32(return17.World.Player.Data, 0x4fca) == 0x52914f4au &&
            Convert.ToHexStringLower(SHA256.HashData(return17.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0b12ad6a46f59c0261e6fa6ed0128cfe4a3be7214b1a6a69e0ad9823e6c13bb9",
            "Northern route return17 diverged from CASTLE2.");
        Require(return17.Scene().Operations.Count(op => op.X == 448 && op.Y == 384 && op.Mirrored) == 2,
            "Level 17 cached return lost the mirrored Earth Elemental.");
        var phaseReturn17 = Load("fresh-north-phaseReturn17.sav.gz");
        phaseReturn17.CastSpell(4);
        Require(phaseReturn17.Snapshot() is { X: 17, Y: 9, Health: 7, Clock: 252301 } &&
            ItemStore.Read32(phaseReturn17.World.Player.Data, 0x4fca) == 0x40317c79u &&
            Convert.ToHexStringLower(SHA256.HashData(phaseReturn17.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "285c3479bd59ac7c21c3100410178b05e7da8318ea09b7c4c19026ae88217a64",
            "Northern route phaseReturn17 diverged from CASTLE2.");
        var return18 = Load("fresh-north-return18.sav.gz");
        return18.Move(10);
        Require(return18.Snapshot() is { X: 54, Y: 13, Health: 16, Clock: 252501 } &&
            ItemStore.Read32(return18.World.Player.Data, 0x4fca) == 0x44be9b42u &&
            ItemStore.Read32(return18.World.Player.Items[ItemStore.Word(return18.World.MapObjects[45], 0)], 14) == 252526,
            "Cached Level 18 reset the Shadow travel delay.");
        // The stair harness retains three departing actors. Compare the next turn after a separate CASTLE2 reload.
        return18.CastSpell(4);
        Require(return18.Snapshot() is { X: 56, Y: 3, Health: -9, Clock: 252551 } &&
            ItemStore.Read32(return18.World.Player.Data, 0x4fca) == 0x6a462035u &&
            Convert.ToHexStringLower(SHA256.HashData(return18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2e2cfc0f7b1756eaaffa67c73f47329f48804c077823804a97b5cd7e9c0946dd",
            "Level 18 Spiked Devil diverged from the native reload.");
        var manaGlyph21 = Load("fresh-north-manaGlyph21.sav.gz");
        manaGlyph21.Move(1);
        Require(manaGlyph21.Snapshot() is { X: 26, Y: 26, Health: 11, Clock: 253901 } &&
            ItemStore.Read32(manaGlyph21.World.Player.Data, 0x4fca) == 0xddbb3168u &&
            Convert.ToHexStringLower(SHA256.HashData(manaGlyph21.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a10eea12fdb5d8a794e805d3a113dfbbc4d3c311b6558096695973f2cde681f1",
            "Northern route manaGlyph21 diverged from CASTLE2.");
        var dart21 = Load("fresh-north-dart21.sav.gz");
        dart21.Move(1);
        Require(dart21.Snapshot() is { X: 26, Y: 20, Health: 12, Clock: 254651 } &&
            ItemStore.Read32(dart21.World.Player.Data, 0x4fca) == 0x1b0bb737u &&
            Convert.ToHexStringLower(SHA256.HashData(dart21.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "5b78e1b8f1ebc0cc4c43ef7e5164e8e5aedca25a0e157b8b7064d523311c28a6",
            "Northern route dart21 diverged from CASTLE2.");
        var sleep21 = Load("fresh-north-sleep21.sav.gz");
        sleep21.Move(8);
        Require(sleep21.Snapshot() is { X: 7, Y: 11, Health: 16, Clock: 258251 } &&
            ItemStore.Read32(sleep21.World.Player.Data, 0x4fca) == 0xa7402da6u &&
            Convert.ToHexStringLower(SHA256.HashData(sleep21.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "1036b62afa04a408db670db4ff0752c60839655acc1a4512f0cc856fa188c280",
            "Northern route sleep21 diverged from CASTLE2.");
        var phase23north = Load("fresh-north-phase23north.sav.gz");
        phase23north.CastSpell(4);
        Require(phase23north.Snapshot() is { X: 16, Y: 9, Health: 16, Clock: 383126 } &&
            ItemStore.Read32(phase23north.World.Player.Data, 0x4fca) == 0xebec9563u &&
            Convert.ToHexStringLower(SHA256.HashData(phase23north.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8945d0dc15293fad65e9ede28794e67893de6859e51015c91174888f6a5a7d68",
            "Northern route phase23north diverged from CASTLE2.");
        Require(phase23north.Scene().Operations.Where(op => op.X == 512 && op.Y == 320).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 11 }), "Level 23 Phase Door lost the adjacent floor symbol.");
        var bear24north = Load("fresh-north-bear24north.sav.gz");
        bear24north.Move(42);
        Require(bear24north.Snapshot() is { X: 21, Y: 16, Health: 16, Clock: 384251 } &&
            ItemStore.Read32(bear24north.World.Player.Data, 0x4fca) == 0xa20ed69bu &&
            Convert.ToHexStringLower(SHA256.HashData(bear24north.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "11e04b840ea3d12fa05acd4ac9525df7c2db549b666a63cc640e34bee206aedf",
            "Northern route bear24north diverged from CASTLE2.");
        var sleepingBear26 = Load("fresh-north-sleepingBear26.sav.gz");
        sleepingBear26.CastSpell(4);
        Require(sleepingBear26.Snapshot() is { X: 42, Y: 57, Health: 21, Clock: 545051 } &&
            sleepingBear26.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 23 && a[22] == 5 && a[23] == 52 &&
                ItemStore.Word(a, 10) == 14 && ItemStore.Read32(a, 14) == 545051) &&
            ItemStore.Read32(sleepingBear26.World.Player.Data, 0x4fca) == 0x607f1e3cu &&
            Convert.ToHexStringLower(SHA256.HashData(sleepingBear26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "3fade14d356b1e15904da8060fdf22026ff64fca6a22c4e07dced09db2928266",
            "Northern route sleepingBear26 diverged from CASTLE2.");
        var ancient26 = Load("fresh-north-ancient26.sav.gz");
        ancient26.Move(8);
        Require(ancient26.Snapshot() is { X: 32, Y: 25, Health: 1, Clock: 545326 } &&
            ItemStore.Read32(ancient26.World.Player.Data, 0x4fca) == 0x18fdc2d5u &&
            Convert.ToHexStringLower(SHA256.HashData(ancient26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b3f9a0d88bacbf963770d86c2f4493364d6f70d64d65691cb3d24c2b165bfa64",
            "Northern route ancient26 diverged from CASTLE2.");
        var ascend25 = Load("fresh-north-ascend25.sav.gz");
        ascend25.Move(9);
        Require(ascend25.Snapshot() is { X: 9, Y: 37, Health: 10, Clock: 547101 } &&
            ItemStore.Read32(ascend25.World.Player.Data, 0x4fca) == 0x582e03b1u &&
            ascend25.World.Player.Items.Values.Any(a => a.Length == 38 && a[1] == 109 && a[22] == 11 && a[23] == 41 &&
                a[24] == 0xff && a[25] == 41 && ItemStore.Read32(a, 14) == 0x85925),
            "Level 24 lost the remembered target column on ascent.");
        // The native stair harness carries departing actors. Check the full map after a separate native reload.
        ascend25.CastSpell(4);
        Require(ascend25.Snapshot() is { X: 18, Y: 46, Health: 10, Clock: 547151 } &&
            ItemStore.Read32(ascend25.World.Player.Data, 0x4fca) == 0xd38167d6u &&
            Convert.ToHexStringLower(SHA256.HashData(ascend25.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "efd0eb4bab77bff40bdf6f5759ab043a2f9602bba48555219305306f4016e4fe",
            "Northern route ascend25 diverged from CASTLE2.");
        var ascend24 = Load("fresh-north-ascend24.sav.gz");
        ascend24.Move(9);
        Require(ascend24.Snapshot() is { X: 44, Y: 39, Health: 11, Clock: 547226 } &&
            ascend24.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 118 && a[22] == 37 && a[23] == 39 &&
                a[24] == 37 && a[25] == 16 && ItemStore.Read32(a, 14) == 0x859b3),
            "Cached Level 23 lost pursuit on the stairs.");
        // Compare the next turn to the isolated native reload, without the harness departure roster.
        ascend24.CastSpell(4);
        Require(ascend24.Snapshot() is { X: 35, Y: 29, Health: 11, Clock: 547276 } &&
            ItemStore.Read32(ascend24.World.Player.Data, 0x4fca) == 0xf30507b5u &&
            Convert.ToHexStringLower(SHA256.HashData(ascend24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a2d02e9b68899f16ef56d2d6a8a173871b223b7a516649ac1476ae6b97f5093c",
            "Northern route ascend24 diverged from CASTLE2.");
        var returnAnt2 = Load("fresh-north-returnAnt2.sav.gz");
        returnAnt2.Move(3);
        Require(returnAnt2.Snapshot() is { X: 10, Y: 15, Health: 18, Clock: 684701 } &&
            ItemStore.Read32(returnAnt2.World.Player.Data, 0x4fca) == 0x20344288u &&
            Convert.ToHexStringLower(SHA256.HashData(returnAnt2.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0e36fb2fd9d96c3ed7c10d100261e6be517fd79946a9e726e31f1e4964844251",
            "Northern route returnAnt2 diverged from CASTLE2.");
        Require(returnAnt2.Scene().Operations.Where(op => op.X == 288 && op.Y == 448).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 35, 363, 35, 363 }), "Level 2 stair follower lost a native repaint.");
        returnAnt2.Move(3);
        Require(returnAnt2.Scene().Operations.Where(op => op.X == 320 && op.Y == 480).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 363, 37376, 363 }), "Level 2 follower lost the floor repaint.");
        foreach (char step in "355555555")
        {
            returnAnt2.Move((ushort)(step - '0'));
            var frame = returnAnt2.Scene();
            if (returnAnt2.Snapshot().Y is 21 or 23)
                Require(frame.Operations.Count(op => op.X == 384 && op.Y == (returnAnt2.Snapshot().Y == 21 ? 576 : 608) && op.Mirrored) == 2,
                    "Level 2 follower lost a mirrored pass near the archway.");
        }
        Require(returnAnt2.Snapshot() is { X: 12, Y: 23, Clock: 684976 }, "Level 2 archway route changed.");
        var bearTurn = Load("fresh-north-bearArch.sav.gz");
        foreach (ushort action in new ushort[] { 2, 1, 1, 8, 1, 1, 1, 1, 6, 7 }) bearTurn.Move(action);
        Require(bearTurn.Snapshot() is { X: 10, Y: 15, Health: 21, Clock: 724501 } &&
            ItemStore.Read32(bearTurn.World.Player.Data, 0x4fca) == 0xfdca6596u &&
            Convert.ToHexStringLower(SHA256.HashData(bearTurn.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "882985f8a087ddda98687a6ba2bf624f707445977588a9dba13f5cc931ddf4bb",
            "Brown Bear lost its remembered column on Level 2.");
        var bearBow = Load("fresh-north-bearArch.sav.gz");
        bearBow.CastSpell(3);
        var firstArrow = bearBow.CompleteSpellTarget(12, 21);
        Require(firstArrow.Message == "The Magic Arrow hit the Brown Bear!" &&
            firstArrow.State is { Health: 21, Mana: 14, Clock: 724301 },
            "Level 2 return arrow failed to hit the stair follower.");
        bearBow.CastSpell(3);
        Require(bearBow.CompleteSpellTarget(12, 21).State is { Health: 19, Mana: 13, Clock: 724351 } &&
            ItemStore.Read32(bearBow.World.Player.Data, 0x4fca) == 0x3f31ebc5u,
            "Level 2 return arrow missed the bear counterattack.");
        var bearDescent = Load("fresh-north-bearArch.sav.gz");
        foreach (char step in "21181111111111111") bearDescent.Move((ushort)(step - '0'));
        for (int row = 14; row >= 8; row--)
        {
            bearDescent.CastSpell(3);
            bearDescent.CompleteSpellTarget(12, row);
        }
        foreach (char step in "77777777733333333355555555557771") bearDescent.Move((ushort)(step - '0'));
        Require(bearDescent.Move(10).State is { X: 43, Y: 22, Health: 21, Mana: 8, Clock: 725851 } &&
            ItemStore.Read32(bearDescent.World.Player.Data, 0x4fca) == 0x02d01590u &&
            Convert.ToHexStringLower(SHA256.HashData(bearDescent.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7f81efc0ace9d569171b475b656e69761e16fb702f7702cb39b20f8cd67b771f",
            "Level 3 descent after defeating the stair follower diverged from CASTLE2.");
        var bearArch = Load("fresh-north-bearArch.sav.gz");
        bearArch.Move(1);
        Require(bearArch.Snapshot() is { X: 12, Y: 22, Health: 21, Clock: 724301 } &&
            ItemStore.Read32(bearArch.World.Player.Data, 0x4fca) == 0x43ce76d4u &&
            Convert.ToHexStringLower(SHA256.HashData(bearArch.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "88e2c42b8a6428adeb7c22ba38ff16550b2d31472e49023957b8890945204181",
            "Northern route bearArch diverged from CASTLE2.");
        var symbol3 = Load("fresh-north-symbol3.sav.gz");
        var entryPaint = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, symbol3.World, 3);
        foreach (var (x, y) in new[] { (928, 608), (960, 640) })
            Require(entryPaint != null && entryPaint.Operations.Where(op => op.X == x && op.Y == y)
                .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 37376, 9 }),
                "Level 3 entry symbol differs from CASTLE2 paint.");
        symbol3.Move(1);
        Require(EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, symbol3.World, 3)?.Operations
            .Where(op => op.X == 928 && op.Y == 544).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 9 }) == true, "Newly visible Level 3 symbol was lost after moving north.");
        var symbol23 = Load("fresh-north-symbol23.sav.gz").Scene();
        Require(symbol23.Operations.Where(op => op.X == 384 && op.Y == 256).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 10 }) &&
            symbol23.Operations.Where(op => op.X == 512 && op.Y == 320).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 37376, 11 }), "Level 23 symbols differ from CASTLE2 paint.");
        var hidden18 = Load("fresh-north-hidden18.sav.gz").Scene();
        Require(hidden18.Operations.Count(op => op.Mirrored && op.X == 1728 && op.Y == 288) == 1 &&
            hidden18.Operations.Count(op => op.Mirrored && op.X == 1696 && op.Y == 224) == 2,
            "Level 18 dragon changed the native mirrored repaint count.");
        var stairDragon17 = Load("fresh-north-berserker17.sav.gz");
        foreach (ushort step in new ushort[] { 2, 3, 2, 1 }) stairDragon17.Move(step);
        Require(stairDragon17.Snapshot() is { X: 16, Y: 9, Health: -3, Clock: 731176 } &&
            ItemStore.Read32(stairDragon17.World.Player.Data, 0x4fca) == 0xe4875c2eu,
            "Young Red Dragon failed to intercept the Level 17 stair approach.");
        var berserker17 = Load("fresh-north-berserker17.sav.gz");
        berserker17.CastSpell(21);
        berserker17.CastSpell(4);
        Require(berserker17.Snapshot() is { X: 18, Y: 16, Health: 6, Clock: 731176 } &&
            ItemStore.Read32(berserker17.World.Player.Data, 0x4fca) == 0xd5ed9c47u &&
            Convert.ToHexStringLower(SHA256.HashData(berserker17.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "afdc5518d170b70856000965c3716821745be47589bf7c970be47ef2894e9adb",
            "Northern route berserker17 diverged from CASTLE2.");
        var rungDelay = Load("fresh-north-rungDelay.sav.gz");
        rungDelay.Move(6);
        var rungRecord = rungDelay.World.Player.Items.Values.Single(record => record.Length == 42 && record[0] == 16 && record[1] == 133);
        Require(rungRecord[24] == 48 && rungRecord[25] == 9, "Rungnir lost sight of the moving player.");
        Require(rungDelay.Snapshot() is { X: 9, Y: 48, Health: 27, Clock: 766101 } &&
            ItemStore.Read32(rungDelay.World.Player.Data, 0x4fca) == 0x71901551u &&
            Convert.ToHexStringLower(SHA256.HashData(rungDelay.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b3a9521628e11ccc2dd76f5a95998e6abb9f6ea20d431da2473acd5236ab3f52",
            "Northern route rungDelay diverged from CASTLE2.");
        var thrymDelay = Load("fresh-north-thrymDelay.sav.gz");
        thrymDelay.Move(8);
        var thrymRecord = thrymDelay.World.Player.Items.Values.Single(record => record.Length == 42 && record[0] == 16 && record[1] == 134);
        Require(thrymRecord[24] == 60 && thrymRecord[25] == 36, "Thrym lost sight of the moving player.");
        Require(thrymDelay.Snapshot() is { X: 36, Y: 60, Health: 23, Clock: 777076 } &&
            ItemStore.Read32(thrymDelay.World.Player.Data, 0x4fca) == 0x43b1d332u &&
            Convert.ToHexStringLower(SHA256.HashData(thrymDelay.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ccea74906fb0f15845fd05c341ff7404f81d9f4cf5fe19f375a7e959ad95fc3b",
            "Northern route thrymDelay diverged from CASTLE2.");
        var blueSleeping = Load("fresh-north-blueSleeping.sav.gz");
        blueSleeping.Move(4);
        Require(blueSleeping.Snapshot() is { X: 36, Y: 36, Health: 16, Clock: 789676 } &&
            ItemStore.Read32(blueSleeping.World.Player.Data, 0x4fca) == 0xdb055316u &&
            Convert.ToHexStringLower(SHA256.HashData(blueSleeping.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2dcd139c791869c9b9a131f25b7f619394c1940ee486b892e1e9dfb3f658001d",
            "Northern route blueSleeping diverged from CASTLE2.");
        var keepArch44 = Load("fresh-north-keepArch44.sav.gz");
        keepArch44.Move(1);
        Require(keepArch44.Snapshot() is { X: 12, Y: 23, Health: 11, Clock: 6901 } &&
            ItemStore.Word(keepArch44.World.Player.Data, 0x023a) == 0 &&
            ItemStore.Read32(keepArch44.World.Player.Data, 0x4fca) == 0xd6987daau &&
            Convert.ToHexStringLower(SHA256.HashData(keepArch44.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "29939274b9ff47eefc5423aa1e75660b2eb92345bffedc75130de736c81d0a5d",
            "Northern route keepArch44 diverged from CASTLE2.");
        var guardedStairs3 = Load("fresh-north-guardedStairs3.sav.gz");
        guardedStairs3.Move(3);
        Require(guardedStairs3.Snapshot() is { X: 11, Y: 5, Health: 11, Clock: 3001 } &&
            ItemStore.Read32(guardedStairs3.World.Player.Data, 0x4fca) == 0xc358497au &&
            Convert.ToHexStringLower(SHA256.HashData(guardedStairs3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ac391b121d1191152e162590974639cb3c9ae9079ed473be29c0610e9f9e97b4",
            "Northern route guardedStairs3 diverged from CASTLE2.");
        var lizardStrike = Load("fresh-north-guardedStairs3.sav.gz");
        Require(lizardStrike.Move(4).State is { Health: 8, Clock: 3001 } &&
            ItemStore.Read32(lizardStrike.World.Player.Data, 0x4fca) == 0xc358497au,
            "The Hobgoblin should hit after a missed strike on the Huge Lizard.");
        Require(guardedStairs3.Move(3).State is { Health: -1, Clock: 3051 } &&
            lizardStrike.Move(4).State is { Health: -4, Clock: 3051 } &&
            ItemStore.Read32(guardedStairs3.World.Player.Data, 0x4fca) == 0xee5c5f12u &&
            ItemStore.Read32(lizardStrike.World.Player.Data, 0x4fca) == 0xee5c5f12u,
            "The second attack at the guarded stairs should be fatal in both branches.");
        var wolfPass3 = Load("fresh-north-wolfPass3.sav.gz");
        wolfPass3.Move(1);
        Require(wolfPass3.Snapshot() is { X: 12, Y: 14, Health: 8, Clock: 3276 } &&
            ItemStore.Read32(wolfPass3.World.Player.Data, 0x4fca) == 0x4b685023u &&
            Convert.ToHexStringLower(SHA256.HashData(wolfPass3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "05b96a596049ed31120fe88e16a40cc0d9a890d0bbe6f8874356b4ca4b734d42",
            "Northern route wolfPass3 diverged from CASTLE2.");
        Require(wolfPass3.Move(1).State is { Health: 5, Clock: 3326 } &&
            ItemStore.Read32(wolfPass3.World.Player.Data, 0x4fca) == 0x7b3e9a42u,
            "Gray Wolf follow-up should leave 5 HP after the evasion.");
        var signStair = Load("fresh-north-signStair3.sav.gz", new DateTime(2026, 12, 27, 1, 30, 46));
        Require(signStair.Move(10).State is { Level: 4, X: 24, Y: 50, Clock: 3576, Health: 11 } &&
            ItemStore.Read32(signStair.World.Player.Data, 0x4fca) == 0x2ae3e2d8u,
            "The sign on the eastern stair should not block the Level 4 descent.");
        var batEntry3 = Load("fresh-north-batEntry3.sav.gz");
        batEntry3.Move(5);
        Require(batEntry3.Snapshot() is { X: 30, Y: 3, Health: 11, Clock: 3001 } &&
            ItemStore.Read32(batEntry3.World.Player.Data, 0x4fca) == 0x7d038f34u &&
            Convert.ToHexStringLower(SHA256.HashData(batEntry3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2571f6caf8a7102e60aae5300c482cd7effd38acb7ca06122b86b4d7280ccc78",
            "Northern route batEntry3 diverged from CASTLE2.");
        Require(batEntry3.Move(5).State is { Health: 11, Clock: 3051 } &&
            ItemStore.Read32(batEntry3.World.Player.Data, 0x4fca) == 0xaae3efbau,
            "Giant Bat evasion diverged after the first strike.");
        var gasExit4 = Load("fresh-north-gasExit4.sav.gz");
        gasExit4.Move(1);
        Require(gasExit4.Snapshot() is { X: 51, Y: 44, Health: 11, Clock: 3151 } &&
            ItemStore.Word(gasExit4.World.Player.Data, 0x040c) != 0 &&
            ItemStore.Read32(gasExit4.World.Player.Data, 0x4fca) == 0x979a04e6u &&
            Convert.ToHexStringLower(SHA256.HashData(gasExit4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4dce33608c2d350d7ec624cf7c923b48f19c45d5811a8ecc2df7d82ecdf6d995",
            "Northern route gasExit4 diverged from CASTLE2.");
        var amuletStair = Load("fresh-north-amuletStair3.sav.gz", new DateTime(2026, 12, 27, 1, 30, 46));
        Require(amuletStair.Move(9).State is { Level: 2, X: 9, Y: 14, Clock: 3076, Health: 11 },
            "The amulet pile should not block the recorded stair to Level 2.");
        var ratArrival = Load("fresh-north-beforeRat5.sav.gz");
        Require(ratArrival.Move(9).State is { Level: 5, Health: 11, Clock: 5226 } &&
            ItemStore.Read32(ratArrival.World.Player.Data, 0x4fca) == 0x494d144cu,
            "The Rat-Man must not attack on arrival.");
        var westOfRat = Load("fresh-north-ratStair5.sav.gz");
        Require(westOfRat.Move(7).State is { X: 46, Y: 1, Clock: 5251 } &&
            westOfRat.Move(3).State is { Health: 11, Clock: 5301 } &&
            ItemStore.Read32(westOfRat.World.Player.Data, 0x4fca) == 0xe5fcfb92u &&
            westOfRat.Move(3).State is { Health: 4, Clock: 5351 } &&
            ItemStore.Read32(westOfRat.World.Player.Data, 0x4fca) == 0xa77857a3u,
            "Rat-Man should spend its first turn recovering after the player steps off the stair.");
        var ratStair5 = Load("fresh-north-ratStair5.sav.gz");
        ratStair5.Move(10);
        Require(ratStair5.Snapshot() is { X: 47, Y: 1, Health: 11, Clock: 5276 } &&
            ItemStore.Read32(ratStair5.World.Player.Data, 0x4fca) == 0xe5fcfb92u &&
            Convert.ToHexStringLower(SHA256.HashData(ratStair5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "041c2ffed6f9f6e2827b57361ba2a7af268e86077b45b9d9a2db26f0ef908637",
            "Northern route ratStair5 diverged from CASTLE2.");
        Require(ratStair5.Move(10).State is { Level: 5, Health: 4, Clock: 5326 } &&
            ItemStore.Read32(ratStair5.World.Player.Data, 0x4fca) == 0xa77857a3u,
            "Rat-Man follow-up on the occupied stair should leave 4 HP.");
        var searchDay6 = Load("fresh-north-searchDay6.sav.gz");
        searchDay6.Move(42);
        Require(searchDay6.Snapshot() is { X: 22, Y: 48, Health: 11, Clock: 11001 } &&
            searchDay6.World.Player.Data[0x4ee6] == 9 && searchDay6.World.Player.Data[0x4eea] == 2 &&
            ItemStore.Read32(searchDay6.World.Player.Data, 0x4fca) == 0xcedc75c9u &&
            Convert.ToHexStringLower(SHA256.HashData(searchDay6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "dd7d2b581fd8f1300807af2550ea1f781c2535c4bee7a809cfef876c7b823e84",
            "Northern route searchDay6 diverged from CASTLE2.");
        var corpse5 = Load("fresh-north-corpse5.sav.gz");
        Require(corpse5.Move(9).Message == "The Walking Corpse evades your swing!", "Walking Corpse stair attack message diverged.");
        Require(corpse5.Snapshot() is { X: 16, Y: 29, Health: 11, Clock: 3376 } &&
            ItemStore.Read32(corpse5.World.Player.Data, 0x4fca) == 0x7c877868u &&
            Convert.ToHexStringLower(SHA256.HashData(corpse5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "73e8ddee83a70c42c553f6cc452e7c67f20ffd4287d866910cfb47b3bb4d7259",
            "Northern route corpse5 diverged from CASTLE2.");
        Require(corpse5.Move(9).Message == "You deal the Walking Corpse a solid blow!\nThe Walking Corpse hits you!" &&
            corpse5.Snapshot() is { Health: 7, Clock: 3426 } &&
            ItemStore.Read32(corpse5.World.Player.Data, 0x4fca) == 0x64dfacc1u,
            "Walking Corpse missed its due counterattack on the Level 5 stair.");
        var creeper4South = Load("fresh-north-creeper4South.sav.gz");
        creeper4South.Move(5);
        Require(creeper4South.Move(5).State.Health == 1, "Carrion Creeper first attack diverged.");
        creeper4South.Move(5);
        Require(creeper4South.Snapshot() is { X: 43, Y: 48, Health: -1, Clock: 3601 } &&
            ItemStore.Read32(creeper4South.World.Player.Data, 0x4fca) == 0xb365e333u &&
            Convert.ToHexStringLower(SHA256.HashData(creeper4South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9106d5e33bdb930dc3b4a9b7025415a6a1c4fcff5e57d914789f2a2d5170144e",
            "Northern route creeper4South diverged from CASTLE2.");
        var rescueDrums6 = Load("fresh-north-rescueDrums6.sav.gz");
        Require(rescueDrums6.Move(42).Message == "You hear drums beating ominously!" &&
            rescueDrums6.World.Player.Data[0x4ee6] == 10 && rescueDrums6.World.Player.Data[0x4eea] == 3,
            "Rescue drums did not start the next interval.");
        Require(rescueDrums6.Snapshot() is { X: 7, Y: 28, Health: 18, Clock: 20651 } &&
            ItemStore.Read32(rescueDrums6.World.Player.Data, 0x4fca) == 0xb75f1e2cu &&
            Convert.ToHexStringLower(SHA256.HashData(rescueDrums6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "653c39c64322c51922204cfeacd557acc7366e8c9f6067e678f015d1edd843f4",
            "Northern route rescueDrums6 diverged from CASTLE2.");
        var rescueEnd7 = Load("fresh-north-rescueEnd7.sav.gz");
        rescueEnd7.Move(42);
        Require(rescueEnd7.Snapshot() is { X: 24, Y: 58, Health: 8, Clock: 20926 } &&
            rescueEnd7.World.Player.Data[0x4ee6] == 0 &&
            ItemStore.Read32(rescueEnd7.World.Player.Data, 0x4fca) == 0xfe2f9e93u &&
            Convert.ToHexStringLower(SHA256.HashData(rescueEnd7.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c4fea9fbf63cac921b0be6f3f2cc9b6bac120cfa60f4efe1bcc57845cd263884",
            "Northern route rescueEnd7 diverged from CASTLE2.");
        var dust3East = Load("fresh-north-dust3East.sav.gz");
        dust3East.Move(5);
        dust3East.Move(3);
        Require(dust3East.Snapshot() is { X: 37, Y: 4, Health: -18, Clock: 3026 } &&
            ItemStore.Read32(dust3East.World.Player.Data, 0x4fca) == 0xc3be5581u &&
            Convert.ToHexStringLower(SHA256.HashData(dust3East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a0fe7b7deb873c31faf9a82e9614ec5239882699dcc62cb25b1d65afa518f40a",
            "Northern route dust3East diverged from CASTLE2.");
        var giant5Chase = Load("fresh-north-giant5Chase.sav.gz");
        giant5Chase.Move(2);
        giant5Chase.Move(2);
        Require(giant5Chase.Snapshot() is { X: 37, Y: 37, Health: 11, Clock: 3751 } &&
            ItemStore.Read32(giant5Chase.World.Player.Data, 0x4fca) == 0x591dc59au &&
            Convert.ToHexStringLower(SHA256.HashData(giant5Chase.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "411f1c638aade4f2bdadc0548d2918311c0d6c80f49cd1566dcce03922cd15ed",
            "Northern route giant5Chase diverged from CASTLE2.");
        for (int step = 0; step < 4; step++) giant5Chase.Move(2);
        Require(giant5Chase.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 23 && a[22] == 34 && a[23] == 38 &&
            a[24] == 34 && a[25] == 40 && ItemStore.Read32(a, 14) == 3896) &&
            ItemStore.Read32(giant5Chase.World.Player.Data, 0x4fca) == 0xc3caaf78u,
            "Level 5 Hill Giant lost the last visible position between turns.");
        var troll3South = Load("fresh-north-troll3South.sav.gz");
        troll3South.Move(4);
        Require(troll3South.Snapshot() is { X: 11, Y: 5, Health: -1, Clock: 3001 } &&
            ItemStore.Read32(troll3South.World.Player.Data, 0x4fca) == 0xdc0415aau &&
            Convert.ToHexStringLower(SHA256.HashData(troll3South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4f8733b401e33d6adec6c3822581355a91e31285b226232c67499f69a451147a",
            "Northern route troll3South diverged from CASTLE2.");
        var rat3East = Load("fresh-north-troll3South.sav.gz");
        rat3East.Move(3);
        Require(rat3East.Snapshot() is { X: 11, Y: 5, Health: -6, Clock: 3001 } &&
            ItemStore.Read32(rat3East.World.Player.Data, 0x4fca) == 0x7a08fb23u &&
            Convert.ToHexStringLower(SHA256.HashData(rat3East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4f8733b401e33d6adec6c3822581355a91e31285b226232c67499f69a451147a",
            "Northern route rat3East diverged from CASTLE2.");
        var corpse3North = Load("fresh-north-corpse3North.sav.gz");
        corpse3North.Move(1);
        Require(corpse3North.Snapshot() is { X: 12, Y: 7, Health: 8, Clock: 3001 } &&
            ItemStore.Read32(corpse3North.World.Player.Data, 0x4fca) == 0xa6085267u &&
            Convert.ToHexStringLower(SHA256.HashData(corpse3North.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "332da3ea2ea5ddb4d315d204890b1a2f221a9905571f2e157e0bb86df2ceaac6",
            "Northern route corpse3North diverged from CASTLE2.");
        corpse3North.Move(1);
        Require(corpse3North.Snapshot() is { X: 12, Y: 7, Health: 1, Clock: 3051 } &&
            ItemStore.Read32(corpse3North.World.Player.Data, 0x4fca) == 0x6d446c45u &&
            Convert.ToHexStringLower(SHA256.HashData(corpse3North.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "3e66992133987258f91bd85b686ddd35b9ab1da75972d7ce97524f744433518d",
            "Northern route corpse3North follow-up diverged from CASTLE2.");
        var wight6South = Load("fresh-north-wight6South.sav.gz");
        wight6South.Move(5);
        Require(wight6South.Snapshot() is { X: 58, Y: 43, Health: 10, Clock: 7426 } &&
            ItemStore.Read32(wight6South.World.Player.Data, 0x4fca) == 0xb4290459u &&
            Convert.ToHexStringLower(SHA256.HashData(wight6South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "60671889b3a5939a25912dc21f4d9782f5a1c2b2084b0f0d192a4baf8996aae2",
            "Northern route wight6South diverged from CASTLE2.");
        wight6South.Move(5);
        Require(wight6South.Snapshot() is { X: 58, Y: 43, Health: 9, Clock: 7476 } &&
            ItemStore.Read32(wight6South.World.Player.Data, 0x4fca) == 0x2efadc47u &&
            Convert.ToHexStringLower(SHA256.HashData(wight6South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "aac0e832a1170df2a412099cdfd79c56f029fb02d7bac26d7c30757f30412f66",
            "Northern route wight6South follow-up diverged from CASTLE2.");
        var roam14 = Load("fresh-north-roam14.sav.gz");
        roam14.Move(42);
        Require(roam14.Snapshot() is { X: 30, Y: 50, Health: 19, Clock: 325126 } &&
            ItemStore.Read32(roam14.World.Player.Data, 0x4fca) == 0xd4e22953u &&
            Convert.ToHexStringLower(SHA256.HashData(roam14.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ff6e637c701d4e89190ce17150407d2cc0de3d884c6377d6b39430d6770cfe69",
            "Northern route roam14 diverged from CASTLE2.");
        var contact14 = Load("fresh-north-contact14.sav.gz");
        contact14.Move(42);
        Require(contact14.Snapshot() is { X: 30, Y: 50, Health: 9, Clock: 399076 } &&
            ItemStore.Read32(contact14.World.Player.Data, 0x4fca) == 0x44245dc0u &&
            Convert.ToHexStringLower(SHA256.HashData(contact14.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "cb59abb8e9ca1fdbb74ea8a33bd1d111feb6d20f6715a25d78d502e13492f304",
            "Northern route contact14 diverged from CASTLE2.");
        var vampire15 = Load("fresh-north-vampire15.sav.gz");
        vampire15.Move(42);
        Require(vampire15.Snapshot() is { X: 59, Y: 30, Health: 19, Clock: 401226 } &&
            ItemStore.Read32(vampire15.World.Player.Data, 0x4fca) == 0x70484de1u &&
            Convert.ToHexStringLower(SHA256.HashData(vampire15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "dd7754c9e7bd7a6079e956993e187a575ef17c4978af877421bda51ca1817032",
            "Northern route vampire15 diverged from CASTLE2.");
        var sleep20 = Load("fresh-north-sleep20.sav.gz");
        sleep20.Move(1);
        Require(sleep20.Snapshot() is { X: 17, Y: 42, Health: 15, Clock: 648676 } &&
            ItemStore.Read32(sleep20.World.Player.Data, 0x4fca) == 0x6aa5ed79u &&
            Convert.ToHexStringLower(SHA256.HashData(sleep20.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a570b9b185b03d206fa857a50cfd52e8e3d8d3e2456744d9684c6ae3382f7dcd",
            "Northern route sleep20 diverged from CASTLE2.");
        var fire27 = Load("fresh-north-fire27.sav.gz");
        fire27.Move(8);
        Require(fire27.Snapshot() is { X: 10, Y: 40, Health: -17, Clock: 973551 } &&
            ItemStore.Read32(fire27.World.Player.Data, 0x4fca) == 0xaab6695du &&
            Convert.ToHexStringLower(SHA256.HashData(fire27.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "345b2ea668965cdd9b60aeac63fbe237e27dc9d72fd8b121f1e1778dec74234f",
            "Northern route fire27 diverged from CASTLE2.");
        var fire26 = Load("fresh-north-fire26.sav.gz");
        fire26.Move(8);
        Require(fire26.Snapshot() is { X: 10, Y: 18, Health: -12, Clock: 999676 } &&
            ItemStore.Read32(fire26.World.Player.Data, 0x4fca) == 0xa1d5c54bu &&
            Convert.ToHexStringLower(SHA256.HashData(fire26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ceddd6c497f75548c471ffa5419c5021115b83b05abc4a913997328ef13459dc",
            "Northern route fire26 diverged from CASTLE2.");
        Require(fire26.Scene().Operations.Where(op => op.X == 320 && op.Y == 576).SequenceEqual(
            new SceneDraw[] { new(1, 0x9200, 320, 576, 32, 32), new(2, 26, 320, 576, 32, 32), new(2, 323, 320, 576, 32, 32) }),
            "Level 26 spent fire trap and fatal player overlay diverged from CASTLE2.");
        var pursuit26 = Load("fresh-north-pursuit26.sav.gz");
        pursuit26.Move(8);
        pursuit26.Move(1);
        pursuit26.Move(1);
        Require(pursuit26.Snapshot() is { X: 10, Y: 16, Health: 13, Clock: 1000426 } &&
            ItemStore.Read32(pursuit26.World.Player.Data, 0x4fca) == 0xcb13d2a9u &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2a1ccc895d5fe29966411e8aca86ee3744fca585199912ebbff8eea065b03c82",
            "Northern route pursuit26 diverged from CASTLE2.");
        var devil26 = Load("fresh-north-devil26.sav.gz");
        devil26.Move(1);
        Require(devil26.Snapshot() is { X: 10, Y: 16, Health: -1, Clock: 1000476 } &&
            ItemStore.Read32(devil26.World.Player.Data, 0x4fca) == 0x9bde284fu &&
            Convert.ToHexStringLower(SHA256.HashData(devil26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "240e32bcc7e7599e208f11cd4275aa22599e4a179eab10bc854335927acadbd8",
            "Northern route devil26 diverged from CASTLE2.");
        var overlay3 = Load("fresh-north-overlay3.sav.gz");
        Require(overlay3.Scene().Operations.Where(op => op.X == 704 && op.Y == 384).SequenceEqual(
            new SceneDraw[] { new(1, 0x9200, 704, 384, 32, 32), new(2, 33, 704, 384, 32, 32), new(2, 317, 704, 384, 32, 32) }),
            "Level 3 actor on terrain 46 diverged from CASTLE2.");
        var ogre3 = Load("fresh-north-ogre3.sav.gz");
        ogre3.Move(1);
        Require(ogre3.Snapshot() is { X: 24, Y: 31, Health: 11, Clock: 3001 } &&
            ItemStore.Read32(ogre3.World.Player.Data, 0x4fca) == 0xea2d5f7bu &&
            Convert.ToHexStringLower(SHA256.HashData(ogre3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "5326c5a37b5df5d1a7a28fea03217dc580937bbdce80f4bc9d16e410bc7d41eb",
            "Northern route ogre3 diverged from CASTLE2.");
        ogre3.Move(1);
        Require(ogre3.Snapshot() is { X: 24, Y: 31, Health: 3, Clock: 3051 } &&
            ItemStore.Read32(ogre3.World.Player.Data, 0x4fca) == 0xd13c6b33u &&
            Convert.ToHexStringLower(SHA256.HashData(ogre3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e1c833127c93888c3599582b580de129e404dc1f258f98d05ac8030b99c6ae37",
            "Northern route ogre3 follow-up diverged from CASTLE2.");
        var thief4Up = Load("fresh-north-thief4Up.sav.gz");
        thief4Up.Move(9);
        Require(thief4Up.Snapshot() is { X: 31, Y: 5, Health: 6, Clock: 3051 } &&
            ItemStore.Read32(thief4Up.World.Player.Data, 0x4fca) == 0x63cf8394u &&
            Convert.ToHexStringLower(SHA256.HashData(thief4Up.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "83816bcf416b4fcf2df3b6b30dc4afdcceadc4124f59f05d59f8f5023e7dd392",
            "Northern route thief4Up diverged from CASTLE2.");
        thief4Up.Move(9);
        Require(thief4Up.Snapshot() is { X: 31, Y: 5, Health: -7, Clock: 3101 } &&
            ItemStore.Read32(thief4Up.World.Player.Data, 0x4fca) == 0x978afd6eu &&
            Convert.ToHexStringLower(SHA256.HashData(thief4Up.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7bf29e682692c3c19e3a76ba25847e6b0cedb1747958f56932c3c5b7d884ea6c",
            "Northern route thief4Up follow-up diverged from CASTLE2.");
        var white4 = Load("fresh-north-white4.sav.gz");
        white4.Move(4);
        white4.Move(2);
        Require(white4.Snapshot() is { X: 16, Y: 3, Health: -5, Clock: 3126 } &&
            ItemStore.Read32(white4.World.Player.Data, 0x4fca) == 0x76f21009u &&
            Convert.ToHexStringLower(SHA256.HashData(white4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "f19e01f02cbc1269ff612ef12a9223a577dbc7dff303b32b6d2bfb67c44c402f",
            "Northern route white4 diverged from CASTLE2.");
        var kobold3North = Load("fresh-north-kobold3North.sav.gz");
        kobold3North.Move(1);
        Require(kobold3North.Snapshot() is { X: 18, Y: 30, Health: 10, Clock: 3001 } &&
            ItemStore.Read32(kobold3North.World.Player.Data, 0x4fca) == 0x6f0556f4u &&
            Convert.ToHexStringLower(SHA256.HashData(kobold3North.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "27727919412c0933eb28d2501614c04df40c30e00c1837ce3e247a1e1f4f6964",
            "Northern route kobold3North diverged from CASTLE2.");
        for (int attack = 0; attack < 5; attack++) kobold3North.Move(1);
        Require(kobold3North.Snapshot() is { Health: 3, Clock: 3251 } &&
            ItemStore.Read32(kobold3North.World.Player.Data, 0x4fca) == 0x8de1214du &&
            Convert.ToHexStringLower(SHA256.HashData(kobold3North.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "d746be625e5984baeed0ff211cb63134c7523eda8048e5220baebd6d4bd39bd4",
            "Northern route Kobold follow-up diverged from CASTLE2.");
        var slime3West = Load("fresh-north-slime3West.sav.gz");
        for (int turn = 0; turn < 4; turn++) slime3West.Move(6);
        Require(slime3West.Snapshot() is { X: 33, Y: 7, Health: -5, Clock: 3076 } &&
            ItemStore.Read32(slime3West.World.Player.Data, 0x4fca) == 0xc0165da1u &&
            Convert.ToHexStringLower(SHA256.HashData(slime3West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "6e0f2d5f98247621e066577c524fff476d105f133112eff17fd5386d361cf733",
            "Northern route slime3West diverged from CASTLE2.");
        var corpse3Hall = Load("fresh-north-corpse3Hall.sav.gz");
        for (int turn = 0; turn < 8; turn++)
        {
            _ = corpse3Hall.Scene();
            corpse3Hall.Move(1);
        }
        Require(corpse3Hall.Snapshot() is { X: 12, Y: 8, Health: 4, Clock: 3276 } &&
            ItemStore.Read32(corpse3Hall.World.Player.Data, 0x4fca) == 0x82cac115u &&
            Convert.ToHexStringLower(SHA256.HashData(corpse3Hall.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b230efb9e4172c3b8bc4a03645b0b87fc06673dbbcf6c3599549f58f58f5ec20",
            "Northern route corpse3Hall diverged from CASTLE2.");
        var warrior4South = Load("fresh-north-warrior4South.sav.gz");
        warrior4South.Move(5);
        Require(warrior4South.Snapshot() is { X: 20, Y: 4, Health: 0, Clock: 3326 } &&
            ItemStore.Read32(warrior4South.World.Player.Data, 0x4fca) == 0xc5672ab1u &&
            Convert.ToHexStringLower(SHA256.HashData(warrior4South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "935115514e221fa867d0c6e6d329418ebda33b505c5de2e5482e8fed9ef67608",
            "Northern route warrior4South diverged from CASTLE2.");
        var rat3Hall = Load("fresh-north-rat3Hall.sav.gz");
        foreach (char step in "443333332111111") rat3Hall.Move((byte)(step - '0'));
        Require(rat3Hall.Snapshot() is { X: 20, Y: 5, Health: 1, Clock: 3476 } &&
            ItemStore.Read32(rat3Hall.World.Player.Data, 0x4fca) == 0x1983cedau &&
            Convert.ToHexStringLower(SHA256.HashData(rat3Hall.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0662ff08a1b0d5e6ccd1569b0086d4ac285bfc20edaae5b913f49bb3fd28ef75",
            "Northern route rat3Hall diverged from CASTLE2.");
        var rat4Hall = Load("fresh-north-rat4Hall.sav.gz");
        for (int turn = 0; turn < 4; turn++) rat4Hall.Move(4);
        Require(rat4Hall.Snapshot() is { X: 19, Y: 1, Health: 5, Clock: 4051 } &&
            ItemStore.Read32(rat4Hall.World.Player.Data, 0x4fca) == 0x9c9468eeu &&
            Convert.ToHexStringLower(SHA256.HashData(rat4Hall.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e7700ebb95dcb31b3c564967e3c8d693c5ce234ce237ea20181bb8faded5cc89",
            "Northern route rat4Hall diverged from CASTLE2.");
        var bandit4West = Load("fresh-north-bandit4West.sav.gz");
        for (int turn = 0; turn < 5; turn++)
        {
            _ = bandit4West.Scene();
            bandit4West.Move(1);
        }
        Require(bandit4West.Snapshot() is { X: 42, Y: 12, Health: -2, Clock: 4076 } &&
            ItemStore.Read32(bandit4West.World.Player.Data, 0x4fca) == 0xe6050cf5u &&
            Convert.ToHexStringLower(SHA256.HashData(bandit4West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9dcb85d021b9f2663e68bb54d189a4f5eee0d351de52cab86379bcfcadb11e1d",
            "Northern route bandit4West diverged from CASTLE2.");
        Require(bandit4West.Scene().Operations.Where(op => op.X == 512 && op.Y == 576)
            .Select(op => (op.Kind, op.ResourceId)).SequenceEqual<(byte, ushort)>([(1, 0x9200)]),
            "Level 4 fatal Bandit turn lost the native terrain at (16,18).");
        var gas6South = Load("fresh-north-gas6South.sav.gz");
        foreach (char step in "344433346655555") gas6South.Move((byte)(step - '0'));
        Require(ItemStore.Word(gas6South.World.Player.Data, 0x40c) != 0, "Level 6 gas must queue poison.");
        Require(gas6South.Snapshot() is { X: 21, Y: 12, Health: 10, Clock: 13676 } &&
            ItemStore.Read32(gas6South.World.Player.Data, 0x4fca) == 0x6eb8ecd9u &&
            Convert.ToHexStringLower(SHA256.HashData(gas6South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "9a8e066bb1b82c6bd287afebd7bdc8ca315c43345ed9311774a5903b3bd009d8",
            "Northern route gas6South diverged from CASTLE2.");
        for (int turn = 0; turn < 4; turn++)
        {
            _ = gas6South.Scene();
            var exchange = gas6South.Move(5);
            if (turn == 2) Require(exchange.Message == "The Skeleton blocks your clumsy blow!\nThe Skeleton missed you!\nYou hear somebody screaming for help!",
                "Level 6 ambient message preceded the combat turn.");
        }
        Require(gas6South.Snapshot() is { Health: -4, Clock: 13876 } &&
            ItemStore.Read32(gas6South.World.Player.Data, 0x4fca) == 0xe09a3d0eu &&
            Convert.ToHexStringLower(SHA256.HashData(gas6South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0c13bb3e44ba016255a1fac5be2a5f3fa347af95e5223e67f499da1831eb4bcd",
            "Level 6 Skeleton beyond poison gas diverged from CASTLE2.");
        Require(gas6South.Scene().Operations.Where(op => op.X == 672 && op.Y == 1696)
            .Select(op => op.ResourceId).SequenceEqual(new ushort[] { 0x9200, 8, 359 }),
            "Level 6 fatal Skeleton turn lost the native overlay at (21,53).");
        var cave7West = Load("fresh-north-cave7West.sav.gz");
        foreach (char step in "6677")
        {
            _ = cave7West.Scene();
            cave7West.Move((byte)(step - '0'));
        }
        _ = cave7West.Scene();
        Require(cave7West.Snapshot() is { X: 33, Y: 49, Health: -2, Clock: 9126 } &&
            ItemStore.Read32(cave7West.World.Player.Data, 0x4fca) == 0x57fce174u &&
            Convert.ToHexStringLower(SHA256.HashData(cave7West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8794820a0b3d2ef203e587016eeaa76282d3da44e3288ce21ff34195335eaa3a",
            "Northern route cave7West diverged from CASTLE2.");
        var vampire13Far = Load("fresh-north-vampire13Far.sav.gz");
        vampire13Far.Move(6);
        vampire13Far.Move(6);
        Require(vampire13Far.Snapshot() is { X: 14, Y: 10, Health: 20, Clock: 106526 } &&
            ItemStore.Read32(vampire13Far.World.Player.Data, 0x4fca) == 0x0aca349au &&
            Convert.ToHexStringLower(SHA256.HashData(vampire13Far.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "03377dafc174ece6830577de361844869f8aae0637f09a8bc0108ad909e3fa0d",
            "Northern route vampire13Far diverged from CASTLE2.");
        var goblin5West = Load("fresh-north-goblin5West.sav.gz");
        goblin5West.Move(8);
        Require(goblin5West.Snapshot() is { Health: 3, Clock: 3501 }, "Level 5 Goblin Fighter opening hit diverged.");
        _ = goblin5West.Scene();
        goblin5West.Move(8);
        Require(goblin5West.Snapshot() is { X: 40, Y: 58, Health: -4, Clock: 3551 } &&
            ItemStore.Read32(goblin5West.World.Player.Data, 0x4fca) == 0x8ebc2f76u &&
            Convert.ToHexStringLower(SHA256.HashData(goblin5West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e2bdc254d38affd2f6712b9cd896a7939bfef795be24f0266c3a5465a8da8c09",
            "Northern route goblin5West diverged from CASTLE2.");
        _ = goblin5West.Scene();
        var rest14Far = Load("fresh-north-rest14Far.sav.gz");
        rest14Far.Move(42);
        Require(rest14Far.Snapshot() is { X: 41, Y: 54, Health: 20, Clock: 145101 } &&
            ItemStore.Read32(rest14Far.World.Player.Data, 0x4fca) == 0x22abdb19u &&
            Convert.ToHexStringLower(SHA256.HashData(rest14Far.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c5bd25150a58a8809c221b715996162b0305c631c1b97e71053e3e444521093e",
            "Northern route rest14Far diverged from CASTLE2.");
        var wander17North = Load("fresh-north-wander17North.sav.gz");
        wander17North.Move(1);
        wander17North.Move(1);
        Require(wander17North.Snapshot() is { X: 52, Y: 35, Health: 20, Clock: 218026 } &&
            ItemStore.Read32(wander17North.World.Player.Data, 0x4fca) == 0x8006d4eeu &&
            Convert.ToHexStringLower(SHA256.HashData(wander17North.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7885619f5af271e3a6dce8a02d730c3db411c2eca77e37c97522a91423eec0f3",
            "Northern route wander17North diverged from CASTLE2.");
        var ant4West = Load("fresh-north-ant4West.sav.gz");
        foreach (char step in "6688877677777666666")
        {
            _ = ant4West.Scene();
            ant4West.Move((byte)(step - '0'));
        }
        _ = ant4West.Scene();
        Require(ant4West.Snapshot() is { X: 32, Y: 14, Health: -2, Clock: 3601 } &&
            ItemStore.Read32(ant4West.World.Player.Data, 0x4fca) == 0xab19fcf0u &&
            Convert.ToHexStringLower(SHA256.HashData(ant4West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b395c7db847983ca3f3c0d3c837e6a8169278fd01d8d8fa64eaefbfb705b2c16",
            "Northern route ant4West diverged from CASTLE2.");
        var lizard4East = Load("fresh-north-lizard4East.sav.gz");
        lizard4East.Move(3);
        Require(lizard4East.Snapshot() is { X: 40, Y: 1, Health: 7, Clock: 3301 } &&
            ItemStore.Read32(lizard4East.World.Player.Data, 0x4fca) == 0xb4d9e5adu &&
            Convert.ToHexStringLower(SHA256.HashData(lizard4East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "45f09e4174953d8c205e93d62037908943232050418d36cae80fc70ce43051e6",
            "Northern route lizard4East diverged from CASTLE2.");
        var fiends22West = Load("fresh-north-fiends22West.sav.gz");
        fiends22West.CastSpell(4);
        Require(fiends22West.Snapshot() is { X: 48, Y: 59, Health: 4, Clock: 505051 } &&
            ItemStore.Read32(fiends22West.World.Player.Data, 0x4fca) == 0x0b705b2fu &&
            Convert.ToHexStringLower(SHA256.HashData(fiends22West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0e877a557aaebbca11069e078cc6b1816c5f191392aa6c8849f3b31a87258888",
            "Northern route fiends22West diverged from CASTLE2.");
        var pursuit13North = Load("fresh-north-pursuit13North.sav.gz");
        pursuit13North.Move(42);
        Require(pursuit13North.Snapshot() is { X: 45, Y: 15, Health: 19, Clock: 217251 } &&
            ItemStore.Read32(pursuit13North.World.Player.Data, 0x4fca) == 0xb09e10bfu &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit13North.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "20094254ee13c127f283088d9c3e70b065fc40094fab6b40c6b6bc2a4c5e0c1e",
            "Northern route pursuit13North diverged from CASTLE2.");
        var idle25East = Load("fresh-north-idle25East.sav.gz");
        idle25East.CastSpell(4);
        Require(idle25East.Snapshot() is { X: 55, Y: 1, Health: 20, Clock: 685226 } &&
            ItemStore.Read32(idle25East.World.Player.Data, 0x4fca) == 0x3c265430u &&
            Convert.ToHexStringLower(SHA256.HashData(idle25East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a720844f42889266741245435de96b52102c20b3cf33410c3208c0367c251163",
            "Northern route idle25East diverged from CASTLE2.");
        var idle16South = Load("fresh-north-idle16South.sav.gz");
        idle16South.Move(42);
        Require(idle16South.Snapshot() is { X: 35, Y: 29, Health: 18, Clock: 362926 } &&
            ItemStore.Read32(idle16South.World.Player.Data, 0x4fca) == 0x295dc79bu &&
            Convert.ToHexStringLower(SHA256.HashData(idle16South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e262820000b5c851ad8ba9c0c15bd11739b522257445f15f0521262134fc9b8f",
            "Northern route idle16South diverged from CASTLE2.");
        var vampire21West = Load("fresh-north-vampire21West.sav.gz");
        vampire21West.Move(42);
        Require(vampire21West.Snapshot() is { X: 33, Y: 20, Health: -4, Clock: 418501 } &&
            ItemStore.Read32(vampire21West.World.Player.Data, 0x4fca) == 0x2f44b3d1u &&
            Convert.ToHexStringLower(SHA256.HashData(vampire21West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "13db14b410b4ea68e5a22f7d38b7292b1cda7e1ddd1b09fa5649f1cec587c006",
            "Northern route vampire21West diverged from CASTLE2.");
        var wander26South = Load("fresh-north-wander26South.sav.gz");
        wander26South.Move(42);
        Require(wander26South.Snapshot() is { X: 52, Y: 42, Health: 19, Clock: 543051 } &&
            ItemStore.Read32(wander26South.World.Player.Data, 0x4fca) == 0xf20d6d2au &&
            Convert.ToHexStringLower(SHA256.HashData(wander26South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "310ece4dd2efe014a9ecc5b1a2821a9c8fd9de11965dbf313afca497bf6eb993",
            "Northern route wander26South diverged from CASTLE2.");
        var wander14South = Load("fresh-north-wander14South.sav.gz");
        wander14South.Move(80);
        Require(wander14South.Snapshot() is { X: 7, Y: 30, Health: 18, Clock: 216701 } &&
            ItemStore.Read32(wander14South.World.Player.Data, 0x4fca) == 0x3acabe13u &&
            Convert.ToHexStringLower(SHA256.HashData(wander14South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "3c630b4eddf30856a68153ce6d59e63df2258b3f2fdb9512ac41f5bc73920bf6",
            "Northern route wander14South diverged from CASTLE2.");
        var cleared3South = Load("fresh-north-cleared3South.sav.gz");
        cleared3South.Move(5);
        Require(cleared3South.Snapshot() is { X: 38, Y: 13, Health: 11, Clock: 6776 } &&
            ItemStore.Read32(cleared3South.World.Player.Data, 0x4fca) == 0x96489a8du &&
            Convert.ToHexStringLower(SHA256.HashData(cleared3South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "61082f2e1062f5aa2bd2e2697f2832be718418d0eb352a2b3b613b8771c0abe5",
            "Northern route cleared3South diverged from CASTLE2.");
        var wander15East = Load("fresh-north-wander15East.sav.gz");
        wander15East.Move(42);
        Require(wander15East.Snapshot() is { X: 17, Y: 22, Health: 18, Clock: 396576 } &&
            ItemStore.Read32(wander15East.World.Player.Data, 0x4fca) == 0x4dc6330bu &&
            Convert.ToHexStringLower(SHA256.HashData(wander15East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c8ed6141355bef528df6ad46985ef26bfc2a77234812dcb2f444f30e8329034e",
            "Northern route wander15East diverged from CASTLE2.");
        var inactive8East = Load("fresh-north-inactive8East.sav.gz", new DateTime(2026, 12, 27, 11, 2, 20));
        inactive8East.Move(10);
        Require(inactive8East.Snapshot() is { X: 40, Y: 51, Health: 20, Clock: 10601 } &&
            ItemStore.Read32(inactive8East.World.Player.Data, 0x4fca) == 0x08c8cd82u &&
            Convert.ToHexStringLower(SHA256.HashData(inactive8East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b4f1b23c4db9cec1a8f4856e28b4a39535623f20110394b5376607798ed9eac5",
            "Northern route inactive8East arrival changed.");
        inactive8East.Move(42);
        Require(inactive8East.Snapshot() is { Health: 20, Clock: 11201 } &&
            ItemStore.Read32(inactive8East.World.Player.Data, 0x4fca) == 0x6ab8d26bu &&
            Convert.ToHexStringLower(SHA256.HashData(inactive8East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4760c2158a11200e17397ff1ceb2cb1b640bf410b2dc9255bcc11d571f37619f",
            "Level 8 Search diverged from CASTLE2 reload.");
        var devil16South = Load("fresh-north-devil16South.sav.gz");
        devil16South.Move(42);
        Require(devil16South.Snapshot() is { X: 25, Y: 27, Health: -4, Clock: 428201 } &&
            ItemStore.Read32(devil16South.World.Player.Data, 0x4fca) == 0x4354aadbu &&
            Convert.ToHexStringLower(SHA256.HashData(devil16South.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "01172f22ac8ea9055afa6e660ffc8e5001c52c0ee16e18c6056708fada7cd604",
            "Northern route devil16South diverged from CASTLE2.");
        var arrowSouth15 = Load("fresh-north-arrowSouth15.sav.gz");
        arrowSouth15.Move(5);
        Require(arrowSouth15.Snapshot() is { X: 23, Y: 22, Health: 15, Clock: 396401 } &&
            ItemStore.Read32(arrowSouth15.World.Player.Data, 0x4fca) == 0xa9d37720u &&
            Convert.ToHexStringLower(SHA256.HashData(arrowSouth15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "fe834b210e1d281a070a7f4c606ee54f770986d3ee6a9776797e24a9d64183f5",
            "Northern route arrowSouth15 diverged from CASTLE2.");
        var wanderSouth15 = Load("fresh-north-wanderSouth15.sav.gz");
        wanderSouth15.Move(5);
        wanderSouth15.Move(5);
        Require(ItemStore.Read32(wanderSouth15.World.Player.Data, 0x4fca) == 0xb2b33502u, "Level 15 wander changed the arrow roll.");
        wanderSouth15.Move(5);
        Require(wanderSouth15.Snapshot() is { X: 23, Y: 22, Health: 14, Clock: 396401 } &&
            ItemStore.Read32(wanderSouth15.World.Player.Data, 0x4fca) == 0xa9d37720u &&
            Convert.ToHexStringLower(SHA256.HashData(wanderSouth15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "fe834b210e1d281a070a7f4c606ee54f770986d3ee6a9776797e24a9d64183f5",
            "Northern route wanderSouth15 diverged from CASTLE2.");
        var giant12West = Load("fresh-north-giant12West.sav.gz");
        giant12West.Move(42);
        Require(giant12West.Snapshot() is { X: 28, Y: 22, Health: 6, Clock: 216501 } &&
            ItemStore.Read32(giant12West.World.Player.Data, 0x4fca) == 0x5b60d470u &&
            Convert.ToHexStringLower(SHA256.HashData(giant12West.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "056a07a94fd5420d59c4b9e77256a24369227da7e91ab93377d74642925f7bef",
            "Northern route giant12West diverged from CASTLE2.");
        var giantClock12 = Load("fresh-north-giantClock12.sav.gz");
        giantClock12.Move(3);
        Require(giantClock12.Snapshot() is { X: 39, Y: 25, Health: 10, Clock: 216751 } &&
            giantClock12.World.Player.Items.Values.Any(a => a.Length == 38 && a[1] == 5 && a[22] == 21 && a[23] == 29 &&
                ItemStore.Read32(a, 14) == 216751) &&
            ItemStore.Read32(giantClock12.World.Player.Data, 0x4fca) == 0x973a69d6u &&
            Convert.ToHexStringLower(SHA256.HashData(giantClock12.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "6ec844597fcdf3a9d03eead2947c5e980f8b2854f5cd2e837c592a7a52c4dba5",
            "Northern route giantClock12 diverged from CASTLE2.");
        var fighter8East = Load("fresh-north-fighter8East.sav.gz");
        fighter8East.Move(1);
        fighter8East.Move(1);
        fighter8East.Move(1);
        Require(fighter8East.Snapshot() is { X: 60, Y: 24, Health: 11, Clock: 5126 } &&
            ItemStore.Read32(fighter8East.World.Player.Data, 0x4fca) == 0xb4f2e254u &&
            Convert.ToHexStringLower(SHA256.HashData(fighter8East.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "6085828d3858511eea4277095c9121eb4789a587a66c4701f7486b6f5bcceab2",
            "Northern route fighter8East diverged from CASTLE2.");
        var seenDust13 = Load("fresh-north-seenDust13.sav.gz");
        seenDust13.Move(1);
        Require(seenDust13.Snapshot() is { X: 34, Y: 4, Health: -11, Clock: 217101 } &&
            ItemStore.Read32(seenDust13.World.Player.Data, 0x4fca) == 0x35decaecu &&
            Convert.ToHexStringLower(SHA256.HashData(seenDust13.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "f822a62ca0aed3aae7187250a1398cbc27b8fb27b5de2b050938e57fdafa67b0",
            "Northern route seenDust13 diverged from CASTLE2.");
        var litStairs4 = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, Load("fresh-north-litStairs4.sav.gz").World, 4)?.Operations
            ?? throw new InvalidDataException("Level 4 town tiles require the published renderer.");
        Require(litStairs4.Where(op => (op.X, op.Y) is (1696, 864) or (1728, 928) or (1632, 1248)).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9103, 38, 0x9206, 37, 0x9102, 53 }), "Level 4 town edges diverged from CASTLE2.");
        Require(litStairs4.Where(op => op.Y == 896 && op.X == 704).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 320, 0x9200, 320 }), "Level 4 lit creature diverged from CASTLE2.");
        Require(litStairs4.Where(op => op.Y == 160 && op.X == 96).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9201 }), "Level 4 lit floor diverged from CASTLE2.");
        Require(litStairs4.Where(op => op.Y == 160 && op.X == 64).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9201, 34 }), "Level 4 lit icon diverged from CASTLE2.");
        Require(litStairs4.Where(op => op.Y == 96 && op.X == 96).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9201, 11 }), "Level 4 lit column diverged from CASTLE2.");
        Require(litStairs4.Where(op => op.Y == 32 && op.X is 960 or 992).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9000, 5, 0x9000, 5, 71 }), "Level 4 lit stairs and pile diverged from CASTLE2.");
        var alertCreeper4 = Load("fresh-north-alertCreeper4.sav.gz");
        alertCreeper4.Move(8);
        Require(alertCreeper4.Snapshot() is { X: 24, Y: 35, Health: 4, Clock: 3526 } &&
            ItemStore.Read32(alertCreeper4.World.Player.Data, 0x4fca) == 0xfb9455d0u &&
            Convert.ToHexStringLower(SHA256.HashData(alertCreeper4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "34ed609aef7546ba45306f5adeda62014ea19f14bc3d45b5b67ed59169ccb57f",
            "Northern route alertCreeper4 diverged from CASTLE2.");
        var hugeLizard4 = Load("fresh-north-hugeLizard4.sav.gz");
        hugeLizard4.Move(1);
        Require(hugeLizard4.Snapshot() is { X: 22, Y: 29, Health: 4, Clock: 3676 } &&
            ItemStore.Read32(hugeLizard4.World.Player.Data, 0x4fca) == 0xee42b87bu &&
            Convert.ToHexStringLower(SHA256.HashData(hugeLizard4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e31b16a71d0875c8ebe208488a44e6380331097959342c4e57a2ed999e756b7d",
            "Northern route hugeLizard4 diverged from CASTLE2.");
        var dustWest5 = Load("fresh-north-dustWest5.sav.gz");
        dustWest5.Move(8);
        Require(dustWest5.Snapshot() is { X: 39, Y: 52, Health: 1, Clock: 3926 } &&
            ItemStore.Read32(dustWest5.World.Player.Data, 0x4fca) == 0x4d974035u &&
            Convert.ToHexStringLower(SHA256.HashData(dustWest5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "afaf936fc243fbf8a823bdc7d80b37953a742c0514048dbdb91ca58974a52425",
            "Northern route dustWest5 diverged from CASTLE2.");
        var pillar12 = Load("fresh-north-pillar12.sav.gz");
        Require(pillar12.Scene().Operations.Where(op => op.X == 1536 && op.Y == 224).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 10 }), "Level 12 eastern tile diverged from CASTLE2.");
        var banditSouth6 = Load("fresh-north-banditSouth6.sav.gz");
        banditSouth6.Move(4);
        Require(banditSouth6.Snapshot() is { X: 41, Y: 57, Health: 4, Clock: 3951 } &&
            ItemStore.Read32(banditSouth6.World.Player.Data, 0x4fca) == 0xb27ee70eu &&
            Convert.ToHexStringLower(SHA256.HashData(banditSouth6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "d22954c71cd721ed527e7c8d0b6cb0a496c404e8c1fb2bde150cc47815bff854",
            "Northern route banditSouth6 diverged from CASTLE2.");
        var searchEast14 = Load("fresh-north-searchEast14.sav.gz");
        searchEast14.Move(42);
        Require(searchEast14.Snapshot() is { X: 56, Y: 22, Health: 17, Clock: 361026 } &&
            ItemStore.Read32(searchEast14.World.Player.Data, 0x4fca) == 0xa06ee13bu &&
            Convert.ToHexStringLower(SHA256.HashData(searchEast14.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "5d992a7587f15875f15e49c3c4997f1f84a61a5297bee8e274416c2162923cbd",
            "Northern route searchEast14 diverged from CASTLE2.");
        var hillClock14 = Load("fresh-north-hillClock14.sav.gz");
        hillClock14.Move(1);
        Require(hillClock14.Snapshot() is { X: 39, Y: 34, Health: 17, Clock: 396626 } &&
            hillClock14.World.Player.Items.Values.Any(a => a.Length == 38 && a[1] == 5 && a[22] == 31 && a[23] == 48 &&
                ItemStore.Read32(a, 14) == 396626) &&
            ItemStore.Read32(hillClock14.World.Player.Data, 0x4fca) == 0x4dfe417cu &&
            Convert.ToHexStringLower(SHA256.HashData(hillClock14.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "19ab456f6e887de0a966a8261c47ca0a7a68b05f231afb2cebc84d211326c0ab",
            "Northern route hillClock14 diverged from CASTLE2.");
        var acidEast15 = Load("fresh-north-acidEast15.sav.gz");
        acidEast15.Move(4);
        var acidReload15 = EpisodeTwoApplicationSaveRecovery.CreateCold(image, acidEast15.EncodeApplicationSave());
        Require(acidReload15.MapObjects[36][4] == 0x89, "Level 15 acid trap lost its revealed state.");
        Require(acidEast15.Snapshot() is { X: 30, Y: 26, Health: 14, Clock: 399376 } &&
            ItemStore.Read32(acidEast15.World.Player.Data, 0x4fca) == 0x98e0c9e3u &&
            Convert.ToHexStringLower(SHA256.HashData(acidEast15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "16726fe350437c1a535e3b79fbd520817202878321c382bc0ba030c1751bb9aa",
            "Northern route acidEast15 diverged from CASTLE2.");
        var waitPit15 = Load("fresh-north-pitEast15.sav.gz");
        waitPit15.Move(42);
        Require(waitPit15.Snapshot() is { X: 37, Y: 33, Health: 15, Clock: 399901 } &&
            ItemStore.Read32(waitPit15.World.Player.Data, 0x4fca) == 0x9571502au &&
            Convert.ToHexStringLower(SHA256.HashData(waitPit15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ad67663220e20acbdd89cc426d9e5e288e6e45c48b333e7b68140757d27263f3",
            "Level 15 Ice Devil Search interruption diverged from CASTLE2.");
        var pitEast15 = Load("fresh-north-pitEast15.sav.gz");
        pitEast15.Move(4);
        Require(pitEast15.Snapshot() is { X: 38, Y: 34, Health: 12, Clock: 399576 } &&
            ItemStore.Read32(pitEast15.World.Player.Data, 0x4fca) == 0x0010d6c3u &&
            Convert.ToHexStringLower(SHA256.HashData(pitEast15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "5eb911a070d7471fbb2a5b6fad994ca8a51b2cdf452e3d4a7143caa164df63bf",
            "Northern route pitEast15 diverged from CASTLE2.");
        var icePit15 = Load("fresh-north-icePit15.sav.gz");
        icePit15.Move(1);
        Require(icePit15.Snapshot() is { X: 40, Y: 36, Health: -3, Clock: 399676 } &&
            ItemStore.Read32(icePit15.World.Player.Data, 0x4fca) == 0x4eb06792u &&
            Convert.ToHexStringLower(SHA256.HashData(icePit15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "07b1d6b4621b278cef6e3d8c0bfef93143b3135cc722e9c93e5fb9a4d9784a40",
            "Northern route icePit15 diverged from CASTLE2.");
        var slowWest15 = Load("fresh-north-slowWest15.sav.gz");
        slowWest15.Move(8);
        Require(slowWest15.Snapshot() is { X: 18, Y: 14, Health: 17, Clock: 399438 } &&
            ItemStore.Read32(slowWest15.World.Player.Data, 0x4fca) == 0x52aaef19u &&
            Convert.ToHexStringLower(SHA256.HashData(slowWest15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "12bf88d466dbff65b36b9a689faa27a6f1a9e4eac5049c4d889ae0cce31fd431",
            "Northern route slowWest15 diverged from CASTLE2.");
        var blueWest15 = Load("fresh-north-blueWest15.sav.gz");
        blueWest15.Move(8);
        Require(blueWest15.Snapshot() is { X: 16, Y: 12, Health: 7, Clock: 399587 } &&
            ItemStore.Read32(blueWest15.World.Player.Data, 0x4fca) == 0x601759ebu &&
            Convert.ToHexStringLower(SHA256.HashData(blueWest15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "1808c98b55c6adf281bfbc6880feb988d67a5bca7ab953f7eede582d78640f5d",
            "Northern route blueWest15 diverged from CASTLE2.");
        var hornSearch15 = Load("fresh-north-hornSearch15.sav.gz");
        hornSearch15.Move(42);
        Require(hornSearch15.Snapshot() is { X: 29, Y: 33, Health: 17, Clock: 399176 } &&
            ItemStore.Read32(hornSearch15.World.Player.Data, 0x4fca) == 0x79f1a6a1u &&
            Convert.ToHexStringLower(SHA256.HashData(hornSearch15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "055a61cf904fd00231642e2b8d7750cc497a9b02b868c3a4a6417d4e7b8a225e",
            "Northern route hornSearch15 diverged from CASTLE2.");
        var bridgeCreeper6 = Load("fresh-north-bridgeCreeper6.sav.gz");
        foreach (char direction in "555554222222222222") bridgeCreeper6.Move((ushort)(direction - '0'));
        Require(bridgeCreeper6.Snapshot() is { X: 41, Y: 12, Health: 0, Clock: 8326 } &&
            ItemStore.Read32(bridgeCreeper6.World.Player.Data, 0x4fca) == 0x3ffb2114u &&
            Convert.ToHexStringLower(SHA256.HashData(bridgeCreeper6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "594129403717d93c2e4ac577f4ce4d723f9c20584092b21156fcbd2a5ef10e78",
            "Northern route bridgeCreeper6 diverged from CASTLE2.");
        var pillarEast16 = Load("fresh-north-pillarEast16.sav.gz");
        pillarEast16.Move(8);
        Require(pillarEast16.Scene().Operations.Contains(new SceneDraw(2, 11, 1568, 384, 32, 32)) &&
            pillarEast16.Snapshot() is { X: 50, Y: 12, Health: 17, Clock: 405951 } &&
            ItemStore.Read32(pillarEast16.World.Player.Data, 0x4fca) == 0x020ddb40u &&
            Convert.ToHexStringLower(SHA256.HashData(pillarEast16.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "21269833233d43f4f64bb2d88ba84dc3e19b19d2a6c3e6745e1a5f5d83092d62",
            "Northern route pillarEast16 diverged from CASTLE2.");
        var paleGate18 = Load("fresh-north-paleGate18.sav.gz");
        paleGate18.Move(5);
        Require(paleGate18.Snapshot() is { X: 2, Y: 59, Health: -9, Clock: 408501 } &&
            ItemStore.Read32(paleGate18.World.Player.Data, 0x4fca) == 0xbae6c144u &&
            Convert.ToHexStringLower(SHA256.HashData(paleGate18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a3ed0c603327493551d67a35438aa7a338fbab5e9ef47fbfa928a91a33a8d0d6",
            "Northern route paleGate18 diverged from CASTLE2.");
        var fireGate18 = Load("fresh-north-paleGate18.sav.gz");
        fireGate18.Move(4);
        Require(fireGate18.Snapshot() is { X: 3, Y: 60, Health: 6, Clock: 408476 } &&
            ItemStore.Read32(fireGate18.World.Player.Data, 0x4fca) == 0xfaba7b4fu &&
            Convert.ToHexStringLower(SHA256.HashData(fireGate18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "efc238d2d88208e591b0a9b16bf13ae835ea385ffdbfdbc4a7349f8499265b1f" &&
            fireGate18.Scene().Operations.Contains(new SceneDraw(2, 26, 96, 1920, 32, 32)),
            "Level 18 fire trap and Hill Giant retaliation diverged from CASTLE2.");
        var hallWest18 = Load("fresh-north-hallWest18.sav.gz");
        hallWest18.Move(7);
        Require(hallWest18.Snapshot() is { X: 18, Y: 11, Health: 17, Clock: 483376 } &&
            hallWest18.Scene().Operations.Contains(new SceneDraw(2, 11, 544, 352, 32, 32)) &&
            ItemStore.Read32(hallWest18.World.Player.Data, 0x4fca) == 0x26072817u &&
            Convert.ToHexStringLower(SHA256.HashData(hallWest18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8098036ec805ec3b703be60e7ad231bc5360cc9cb9ad3fe9eeafe433c4cc1f98",
            "Northern route hallWest18 diverged from CASTLE2.");
        var frostBlink19 = Load("fresh-north-frostBlink19.sav.gz");
        frostBlink19.CastSpell(4);
        Require(frostBlink19.Snapshot() is { X: 10, Y: 46, Health: 8, Clock: 483601 } &&
            ItemStore.Read32(frostBlink19.World.Player.Data, 0x4fca) == 0x239440f1u &&
            Convert.ToHexStringLower(SHA256.HashData(frostBlink19.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "549050ffa617abf782393ad6600e176eb90fba60a63e7ccb2217ce4653ab2acb",
            "Northern route frostBlink19 diverged from CASTLE2.");
        frostBlink19.CastSpell(4);
        Require(frostBlink19.Snapshot() is { X: 14, Y: 41, Health: 8, Clock: 483651 } &&
            ItemStore.Read32(frostBlink19.World.Player.Data, 0x4fca) == 0xad665f69u &&
            Convert.ToHexStringLower(SHA256.HashData(frostBlink19.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e58ef1c5185046d8582dae1ce1dc975a74f18da6382cc0d56fe9bba57d64642f",
            "The second Level 19 Phase Door turn diverged from CASTLE2.");
        frostBlink19.Move(42);
        Require(frostBlink19.Snapshot() is { X: 14, Y: 41, Health: 9, Clock: 484251 } &&
            ItemStore.Read32(frostBlink19.World.Player.Data, 0x4fca) == 0xf39ee60du &&
            Convert.ToHexStringLower(SHA256.HashData(frostBlink19.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "47c324243fe41dea9f431790ea48d89275621e7d269f6ea7f7f181006c4ff799",
            "Level 19 Search after escaping the dragon diverged from CASTLE2.");
        var archActor4 = Load("fresh-north-archActor4.sav.gz");
        archActor4.Move(2);
        Require(archActor4.Snapshot() is { X: 37, Y: 37, Health: 11, Clock: 3501 } &&
            EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, archActor4.World, 4)?.Operations
                .Count(op => op == new SceneDraw(2, 316, 384, 768, 32, 32)) == 2 &&
            ItemStore.Read32(archActor4.World.Player.Data, 0x4fca) == 0x1aff0852u &&
            Convert.ToHexStringLower(SHA256.HashData(archActor4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "52e4599b4e608bb1db9b34132fd8700cec8d30321b9e51f513e868831a4c7c4b",
            "Northern route archActor4 diverged from CASTLE2.");
        var bridgeKobold5 = Load("fresh-north-bridgeKobold5.sav.gz");
        bridgeKobold5.Move(4);
        Require(bridgeKobold5.Snapshot() is { X: 39, Y: 22, Health: 6, Clock: 3826 } &&
            ItemStore.Read32(bridgeKobold5.World.Player.Data, 0x4fca) == 0xd5ed7d86u &&
            Convert.ToHexStringLower(SHA256.HashData(bridgeKobold5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e0fb3586d1ae7300adfd7755e664834166aa8eeef1ea1d69f7ecb006e987c2e5",
            "Northern route bridgeKobold5 diverged from CASTLE2.");
        var ghostDrain19 = Load("fresh-north-ghostDrain19.sav.gz");
        var fatalDrain19 = ghostDrain19.Move(42);
        Require(ghostDrain19.Snapshot() is { X: 28, Y: 40, Health: 17, Clock: 533751, DeathReason: "Killed by a fatally low Dexterity" } &&
            fatalDrain19.Message == "The Eerie Ghost touches you!\nYou feel clumsier!\nYour Dexterity is critically low!\nYou resist the attack!\nYou are interrupted!" &&
            ItemStore.Read32(ghostDrain19.World.Player.Data, 0x4fca) == 0xfb14116du &&
            Convert.ToHexStringLower(SHA256.HashData(ghostDrain19.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a66f7c06c7a2790f0c7a65529da5998b76994409ea8f72feae61ed4c0d57d500",
            "Northern route ghostDrain19 diverged from CASTLE2.");
        var stairFrost22 = Load("fresh-north-stairFrost22.sav.gz", new DateTime(2026, 12, 27, 12, 40, 36));
        Require(stairFrost22.Move(10).State is { Level: 22, X: 58, Y: 17, Health: 17, Clock: 541601 } &&
            stairFrost22.World.Player.Items.Values.Any(a => a.Length == 42 && a[1] == 22 && a[23] == 59 && a[22] == 20 &&
                ItemStore.Word(a, 24) == 0x3a11 && ItemStore.Read32(a, 14) == 0x843bf),
            "The newly awake Level 22 Frost Giant lost its target or acted before its deadline.");
        var stairOgre4 = Load("fresh-north-stairRat4.sav.gz");
        Require(stairOgre4.Move(1).State is { Health: -4, Clock: 3051, DeathReason: "Killed by a Rat-Man" },
            "The Rat-Man must also retaliate when the player swings at the adjacent Huge Ogre.");
        var stairRat4 = Load("fresh-north-stairRat4.sav.gz");
        stairRat4.Move(9);
        Require(stairRat4.Snapshot() is { X: 46, Y: 20, Health: -4, Clock: 3051, DeathReason: "Killed by a Rat-Man" } &&
            ItemStore.Read32(stairRat4.World.Player.Data, 0x4fca) == 0xa8750d2bu &&
            Convert.ToHexStringLower(SHA256.HashData(stairRat4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a5c06c6193fb8ca42a64d9cbb072d1cad52c182ab825674c7fccf903fd5c2246",
            "Northern route stairRat4 diverged from CASTLE2.");
        var freezeStep23 = Load("fresh-north-freezeStep23.sav.gz");
        freezeStep23.CastSpell(4);
        Require(freezeStep23.Snapshot() is { X: 45, Y: 26, Health: 1, Clock: 722676 } &&
            ItemStore.Read32(freezeStep23.World.Player.Data, 0x4fca) == 0xdc3abe76u &&
            Convert.ToHexStringLower(SHA256.HashData(freezeStep23.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "bd77ecd00cc3e089286761de1a77eb953a09f57e577aaaad6d60842ab13fede4",
            "Northern route freezeStep23 diverged from CASTLE2.");
        var pursuitStep23 = Load("fresh-north-freezeStep23.sav.gz");
        foreach (char step in "66433") pursuitStep23.Move((ushort)(step - '0'));
        Require(pursuitStep23.Snapshot() is { X: 40, Y: 35, Health: 17, Clock: 722751 } &&
            ItemStore.Read32(pursuitStep23.World.Player.Data, 0x4fca) == 0x8681c4dcu &&
            Convert.ToHexStringLower(SHA256.HashData(pursuitStep23.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8e43460ede3cca927ae56170865214252db55dec771f91baebd7a4b68e2fdfda",
            "Level 23 Ice Devil lost the last visible column.");
        var phaseTarget24 = Load("fresh-north-phaseTarget24.sav.gz");
        phaseTarget24.Move(1);
        phaseTarget24.Move(1);
        phaseTarget24.Move(2);
        phaseTarget24.CastSpell(4);
        phaseTarget24.Move(5);
        phaseTarget24.CastSpell(4);
        Require(phaseTarget24.Snapshot() is { X: 8, Y: 26, Health: 17, Clock: 723501 } &&
            ItemStore.Read32(phaseTarget24.World.Player.Data, 0x4fca) == 0x7cbe5658u &&
            Convert.ToHexStringLower(SHA256.HashData(phaseTarget24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a3091bef04c3fcd7b4dc28c7735cc3381032095fde0b07bea388fe530446260b",
            "Northern route phaseTarget24 diverged from CASTLE2.");
        var smashed25 = Load("fresh-north-smashed25.sav.gz");
        smashed25.CastSpell(4);
        smashed25.Move(42);
        smashed25.Move(42);
        Require(smashed25.Snapshot() is { X: 26, Y: 17, Health: 17, Clock: 725026 } &&
            ItemStore.Read32(smashed25.World.Player.Data, 0x4fca) == 0xce27ccfcu &&
            Convert.ToHexStringLower(SHA256.HashData(smashed25.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e34ca7cc035b89b7eb7284a7b6fd83a8fee3bd4996b1c50c48a30621a9500f40",
            "Northern route smashed25 diverged from CASTLE2.");
        Require(smashed25.Scene().Operations.Where(op => op.X == 768 && op.Y == 576).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 28, 321 }), "Level 25 smashed door actor paint diverged.");
        var creeperUp4 = Load("fresh-north-creeperUp4.sav.gz");
        creeperUp4.Move(9);
        Require(creeperUp4.Snapshot() is { X: 31, Y: 20, Health: 3, Clock: 3051 } &&
            ItemStore.Read32(creeperUp4.World.Player.Data, 0x4fca) == 0x63f99d5fu &&
            Convert.ToHexStringLower(SHA256.HashData(creeperUp4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "988f1861fd1c7f1214f92fde9f307c84613b15a72d541bd137671816eefdbc4a",
            "Northern route creeperUp4 diverged from CASTLE2.");
        Require(creeperUp4.Move(9).State is { Health: -1, Clock: 3101 } &&
            ItemStore.Read32(creeperUp4.World.Player.Data, 0x4fca) == 0x942e7d97u,
            "The Large Snake should kill the poisoned player on the second stair attack.");
        var pursuit26f = Load("fresh-north-pursuit26f.sav.gz");
        foreach (char direction in "8888q888888788888777")
            pursuit26f.Move(direction == 'q' ? (ushort)42 : (ushort)(direction - '0'));
        Require(pursuit26f.Snapshot() is { X: 30, Y: 27, Health: 15, Clock: 725026 } &&
            ItemStore.Read32(pursuit26f.World.Player.Data, 0x4fca) == 0xf8efc920u &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit26f.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2e1a09b1d945fbd3909c854197a6b2a2fa8a9884a637570af5f6b1765c9f8ac9",
            "Northern route pursuit26f diverged from CASTLE2.");
        var manticoreBite4 = Load("fresh-north-manticoreBite4.sav.gz");
        manticoreBite4.Move(1);
        manticoreBite4.Move(1);
        manticoreBite4.Move(1);
        Require(manticoreBite4.Snapshot() is { X: 12, Y: 11, Health: -3, Clock: 3126 } &&
            ItemStore.Read32(manticoreBite4.World.Player.Data, 0x4fca) == 0xcafcdf30u &&
            Convert.ToHexStringLower(SHA256.HashData(manticoreBite4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "54ecc302b6f6a24c837c07e84476468bef1a3ea0b237cdf361660ee06a2c75fc",
            "Northern route manticoreBite4 diverged from CASTLE2.");
        var early27 = Load("fresh-north-early27.sav.gz");
        foreach (char direction in "657q66q66q66qq64")
            early27.Move(direction == 'q' ? (ushort)42 : (ushort)(direction - '0'));
        Require(early27.World.Player.Items.Values.Any(a => a.Length == 38 && a[1] == 5 && a[23] == 27 && a[22] == 5 &&
                ItemStore.Read32(a, 14) == 725976) && early27.Snapshot() is { X: 17, Y: 55, Health: 6, Clock: 725976 } &&
            ItemStore.Read32(early27.World.Player.Data, 0x4fca) == 0x90307175u &&
            Convert.ToHexStringLower(SHA256.HashData(early27.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "3521227b8fa6443f26c4b5efd4db31abf6efc773f52fc47031eacbc2a33ca46b",
            "Northern route early27 diverged from CASTLE2.");
        var globHit3 = Load("fresh-north-globHit3.sav.gz");
        globHit3.Move(5);
        Require(globHit3.Snapshot() is { X: 31, Y: 19, Health: -1, Clock: 4001 } &&
            ItemStore.Read32(globHit3.World.Player.Data, 0x4fca) == 0xccd86ae0u &&
            Convert.ToHexStringLower(SHA256.HashData(globHit3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7750a568bd1b0a14b26c67e8a3ad6257907b0930cf2a065dbff10dda81616fe2",
            "Northern route globHit3 diverged from CASTLE2.");
        var searchRange3 = Load("fresh-north-searchRange3.sav.gz");
        searchRange3.Move(42);
        Require(searchRange3.Snapshot() is { X: 31, Y: 19, Health: 11, Clock: 3551 } &&
            ItemStore.Read32(searchRange3.World.Player.Data, 0x4fca) == 0xaa3ab89cu &&
            Convert.ToHexStringLower(SHA256.HashData(searchRange3.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "d2a0fc3eb227b0e9cdcea4d0da584ea7a9346a5c29dbda0778706437ae82a416",
            "Northern route searchRange3 diverged from CASTLE2.");
        var wight27k = Load("fresh-north-wight27k.sav.gz");
        wight27k.CastSpell(4);
        wight27k.CastSpell(4);
        wight27k.Move(42);
        Require(wight27k.Snapshot() is { X: 24, Y: 5, Health: 17, Clock: 953351 } &&
            ItemStore.Read32(wight27k.World.Player.Data, 0x4fca) == 0x50cb946bu &&
            Convert.ToHexStringLower(SHA256.HashData(wight27k.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "556b5d65e725431e9d23b0007d8e3a17af2046c714040b2a2cb2b3052e1b8d55",
            "Northern route wight27k diverged from CASTLE2.");
        var returnDevils26 = Load("fresh-north-returnDevils26.sav.gz");
        returnDevils26.Move(9);
        Require(returnDevils26.Snapshot() is { Level: 26, X: 6, Y: 59, Health: 2, Clock: 959851 } &&
            ItemStore.Read32(returnDevils26.World.Player.Data, 0x4fca) == 0x11c65b41u &&
            Convert.ToHexStringLower(SHA256.HashData(returnDevils26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7e7025fb64ec6d4daf743e5bc3efec3956b22e1484fbf4777e6f6326dc6a0f48",
            "Cached Level 26 return must resolve both due devils and preserve the reopened map.");
        var warrior25n = Load("fresh-north-warrior25n.sav.gz");
        foreach (char direction in "46442") warrior25n.Move((ushort)(direction - '0'));
        warrior25n.Move(42);
        Require(warrior25n.Snapshot() is { X: 18, Y: 6, Health: -18, Clock: 963451 } &&
            ItemStore.Read32(warrior25n.World.Player.Data, 0x4fca) == 0x57171802u &&
            Convert.ToHexStringLower(SHA256.HashData(warrior25n.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "027d133cb8bf977e73492a390bc4a911a41d0278b840f855f0e20a64eb724eac",
            "Northern route warrior25n diverged from CASTLE2.");
        var watchRat5 = Load("fresh-north-watchRat5.sav.gz");
        watchRat5.Move(6);
        watchRat5.Move(6);
        Require(watchRat5.Snapshot() is { X: 46, Y: 25, Health: 9, Clock: 8651 } &&
            ItemStore.Read32(watchRat5.World.Player.Data, 0x4fca) == 0x3abf32d8u &&
            Convert.ToHexStringLower(SHA256.HashData(watchRat5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "762f1c721e65a69f91de35b877610b5afacb99d15638fbd8f872fcfb86bcf052",
            "Northern route watchRat5 diverged from CASTLE2.");
        var ice24p = Load("fresh-north-ice24p.sav.gz");
        ice24p.Move(3);
        ice24p.Move(3);
        Require(ice24p.Snapshot() is { X: 3, Y: 5, Health: -4, Clock: 973126 } &&
            ItemStore.Read32(ice24p.World.Player.Data, 0x4fca) == 0x2ea29738u &&
            Convert.ToHexStringLower(SHA256.HashData(ice24p.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7915577fcbb1bba5647e82457884fff42130b3c9dc0dd680bbe85680c72448a7",
            "Northern route ice24p diverged from CASTLE2.");
        var waiting22q = Load("fresh-north-waiting22q.sav.gz");
        waiting22q.Move(1);
        waiting22q.Move(42);
        Require(waiting22q.Snapshot() is { X: 18, Y: 23, Health: 17, Clock: 976751 } &&
            ItemStore.Read32(waiting22q.World.Player.Data, 0x4fca) == 0xe1471eadu &&
            Convert.ToHexStringLower(SHA256.HashData(waiting22q.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b9bdc1b23f5553581902da5eded281a80414eb57443a58ee406e82e4f7d3c756",
            "Northern route waiting22q diverged from CASTLE2.");
        var barrow22s = Load("fresh-north-barrow22s.sav.gz");
        foreach (char direction in "77778877") barrow22s.Move((ushort)(direction - '0'));
        Require(barrow22s.Snapshot() is { X: 8, Y: 12, Health: 7, Clock: 977176 } &&
            ItemStore.Read32(barrow22s.World.Player.Data, 0x4fca) == 0x13270f11u &&
            Convert.ToHexStringLower(SHA256.HashData(barrow22s.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "880430170d3415fa906b60b239987c9789dea5b57ddcde01f2e281bb76e169b3",
            "Northern route barrow22s diverged from CASTLE2.");
        var sleeping22s = Load("fresh-north-barrow22s.sav.gz");
        foreach (char direction in "777788q776")
            sleeping22s.Move(direction == 'q' ? (ushort)42 : (ushort)(direction - '0'));
        Require(sleeping22s.Snapshot() is { X: 7, Y: 12, Health: 8, Clock: 977801 } &&
            ItemStore.Read32(sleeping22s.World.Player.Data, 0x4fca) == 0xbd212614u &&
            Convert.ToHexStringLower(SHA256.HashData(sleeping22s.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "4319f89d7d58d5699a941d8204c1e90acebfae9215ac3c184a47ead02889f77c",
            "Northern route sleeping22s diverged from CASTLE2.");
        var returnWight22 = Load("fresh-north-returnWight22.sav.gz");
        foreach (char direction in "465555q5333q4432q")
            returnWight22.Move(direction == 'q' ? (ushort)42 : (ushort)(direction - '0'));
        Require(returnWight22.Snapshot() is { X: 13, Y: 13, Health: 15, Clock: 981726 } &&
            ItemStore.Read32(returnWight22.World.Player.Data, 0x4fca) == 0x403fe85fu &&
            Convert.ToHexStringLower(SHA256.HashData(returnWight22.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "bf2dba5e7059179f002259eafe0687eb86a7091c5d50225df2e769d5220d1fbe",
            "Northern route returnWight22 diverged from CASTLE2.");
        var wall22t = Load("fresh-north-wall22t.sav.gz");
        wall22t.Move(42);
        wall22t.Move(7);
        wall22t.Move(42);
        wall22t.Move(8);
        Require(wall22t.Snapshot() is { X: 47, Y: 11, Health: 18, Clock: 983401 } &&
            ItemStore.Read32(wall22t.World.Player.Data, 0x4fca) == 0xfcd7045cu &&
            Convert.ToHexStringLower(SHA256.HashData(wall22t.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "85373ca0201eabbe24869e8c7248b7ffe9956a37cd9a79bf4e82037b1752b5a9",
            "Northern route wall22t diverged from CASTLE2.");
        Require(wall22t.Scene().Operations.Where(op => op.X == 1504 && op.Y == 384).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9001, 344, 0x9001, 344 }), "Level 22 wall actor repaint diverged.");
        var frost22u = Load("fresh-north-wall22t.sav.gz");
        foreach (char direction in "qqq57q")
            frost22u.Move(direction == 'q' ? (ushort)42 : (ushort)(direction - '0'));
        Require(frost22u.Snapshot() is { X: 48, Y: 13, Health: 14, Clock: 984276 } &&
            ItemStore.Read32(frost22u.World.Player.Data, 0x4fca) == 0x3631bfddu &&
            Convert.ToHexStringLower(SHA256.HashData(frost22u.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "26c050c0d272f96e1e82c382c0d3105d6f38e557745dfe0c22efeb27cc20187a",
            "Northern route frost22u diverged from CASTLE2.");
        Require(frost22u.Scene().Operations.Where(op => op.X == 1536 && op.Y == 384).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 28, 331, 0x9200, 28, 331 }), "Level 22 Frost Giant door repaint diverged.");
        var banditUp4 = Load("fresh-north-banditUp4.sav.gz");
        banditUp4.Move(42);
        banditUp4.Move(1);
        banditUp4.Move(42);
        Require(banditUp4.Snapshot() is { X: 17, Y: 21, Health: -2, Clock: 3151 } &&
            ItemStore.Read32(banditUp4.World.Player.Data, 0x4fca) == 0x569731ffu &&
            Convert.ToHexStringLower(SHA256.HashData(banditUp4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "007e6563ce7ba8a88ac200666a992a890db0948419aa9b14feb105898677fd15",
            "Northern route banditUp4 diverged from CASTLE2.");
        var goblinPursuit4 = Load("fresh-north-goblinUp4.sav.gz");
        goblinPursuit4.Move(1);
        goblinPursuit4.Move(42);
        goblinPursuit4.Move(1);
        goblinPursuit4.Move(5);
        Require(goblinPursuit4.Snapshot() is { X: 26, Y: 16, Health: 4, Clock: 4326 } &&
            ItemStore.Read32(goblinPursuit4.World.Player.Data, 0x4fca) == 0x7e8eb361u &&
            Convert.ToHexStringLower(SHA256.HashData(goblinPursuit4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "fd28de9c1e2952a38c01ce8a2c0c107d4704d6681371f13e01461a8e423f173e",
            "Level 4 Goblin Fighter shield block after pursuit diverged from CASTLE2.");
        var goblinUp4 = Load("fresh-north-goblinUp4.sav.gz");
        goblinUp4.Move(1);
        goblinUp4.Move(5);
        Require(goblinUp4.Snapshot() is { X: 26, Y: 17, Health: 4, Clock: 4251 } &&
            ItemStore.Read32(goblinUp4.World.Player.Data, 0x4fca) == 0x0961b096u &&
            Convert.ToHexStringLower(SHA256.HashData(goblinUp4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a6b91ad96661248abdc78d125984a0c5d507bb834947be068ea4fc0a36daf8f9",
            "Northern route goblinUp4 diverged from CASTLE2.");
        var pursuit22v = Load("fresh-north-pursuit22v.sav.gz");
        pursuit22v.Move(42);
        Require(pursuit22v.Snapshot() is { X: 49, Y: 7, Health: 18, Clock: 983951 } &&
            ItemStore.Read32(pursuit22v.World.Player.Data, 0x4fca) == 0x698ba243u &&
            Convert.ToHexStringLower(SHA256.HashData(pursuit22v.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a3eaabf9270be03d910f74d0ce36362fadf57b53b5705cddd036655edddcfd2d",
            "Northern route pursuit22v diverged from CASTLE2.");
        var slimes4 = Load("fresh-north-slimes4.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        slimes4.Move(10);
        Require(slimes4.Snapshot() is { X: 35, Y: 1, Health: 8, Clock: 3026 } &&
            ItemStore.Read32(slimes4.World.Player.Data, 0x4fca) == 0xceb47227u &&
            Convert.ToHexStringLower(SHA256.HashData(slimes4.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "3aa24832e9dfddbd36fbe9124b0d2e5ef67ec3b70b4d2354d443bd20f47f12c5",
            "Northern route slimes4 diverged from CASTLE2.");
        slimes4.Move(3);
        Require(slimes4.Snapshot() is { X: 35, Y: 1, Health: -4, Clock: 3076 } &&
            ItemStore.Read32(slimes4.World.Player.Data, 0x4fca) == 0xb434dad6u,
            "Slime immunity and both acid attacks must match CASTLE2 after descent.");
        var wake5 = Load("fresh-north-wake5.sav.gz");
        wake5.Move(4);
        Require(wake5.Snapshot() is { X: 20, Y: 19, Health: 11, Clock: 3601 } &&
            ItemStore.Read32(wake5.World.Player.Data, 0x4fca) == 0x79cde015u &&
            Convert.ToHexStringLower(SHA256.HashData(wake5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b5430262921169555ac011f38434390d2bbc01f143373003be0135848befd2a3",
            "Northern route wake5 diverged from CASTLE2.");
        wake5.Move(4);
        wake5.Move(4);
        Require(wake5.Snapshot() is { X: 21, Y: 20, Health: -1, Clock: 3676 } &&
            ItemStore.Read32(wake5.World.Player.Data, 0x4fca) == 0xc2c40602u &&
            Convert.ToHexStringLower(SHA256.HashData(wake5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "617ac544d44bcf906e1ac666868de991e24a0c1c9abbe99a09cbcf1a070c21e7",
            "Level 5 thief retaliation diverged from CASTLE2.");
        var repeatThief5 = Load("fresh-north-seenThief5.sav.gz");
        repeatThief5.Move(42);
        repeatThief5.Move(4);
        repeatThief5.Move(4);
        Require(repeatThief5.Snapshot() is { X: 21, Y: 20, Health: -2, Clock: 3776 } &&
            ItemStore.Read32(repeatThief5.World.Player.Data, 0x4fca) == 0x65237cedu &&
            Convert.ToHexStringLower(SHA256.HashData(repeatThief5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "3f2522f6012e386c00e7ee8f999c17cbae806029fb68fa41495c32eda9b0b116",
            "Repeated Level 5 thief attacks diverged from CASTLE2.");
        var seenThief5 = Load("fresh-north-seenThief5.sav.gz");
        seenThief5.Move(4);
        Require(seenThief5.Snapshot() is { X: 21, Y: 20, Health: -1, Clock: 3676 } &&
            ItemStore.Read32(seenThief5.World.Player.Data, 0x4fca) == 0xc2c40602u &&
            Convert.ToHexStringLower(SHA256.HashData(seenThief5.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "617ac544d44bcf906e1ac666868de991e24a0c1c9abbe99a09cbcf1a070c21e7",
            "Northern route seenThief5 diverged from CASTLE2.");
        var search8 = Load("fresh-north-dart8.sav.gz");
        for (int i = 0; i < 5; i++) search8.Move(5);
        search8.Move(42);
        Require(search8.Snapshot() is { X: 33, Y: 6, Health: 11, Clock: 12901 } &&
            ItemStore.Read32(search8.World.Player.Data, 0x4fca) == 0xe678cedau &&
            Convert.ToHexStringLower(SHA256.HashData(search8.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "0cb5dbde8e4f992b37c73a02b1079c9e1dedb35bde1ab9d881ca37256860b320",
            "Distant Level 8 movement interrupted Search.");
        var dart8 = Load("fresh-north-dart8.sav.gz");
        dart8.Move(3);
        Require(dart8.Snapshot() is { X: 34, Y: 1, Health: 11, Clock: 12201 } &&
            ItemStore.Read32(dart8.World.Player.Data, 0x4fca) == 0xb74fe67au &&
            Convert.ToHexStringLower(SHA256.HashData(dart8.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "8465dad7df6553b3a9ad8411804212c4edfe90b94158e3f14fda76660ad99221",
            "Northern route dart8 diverged from CASTLE2.");
        var distantThief9 = Load("fresh-north-distantThief9.sav.gz");
        distantThief9.Move(4);
        Require(distantThief9.Snapshot() is { X: 7, Y: 23, Health: 19, Clock: 19251 } &&
            ItemStore.Read32(distantThief9.World.Player.Data, 0x4fca) == 0x87df0087u &&
            Convert.ToHexStringLower(SHA256.HashData(distantThief9.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e293882a2f95a22e1db2537c126af28ca26a6c103ea14d3049e3a9e241bf868c",
            "Northern route distantThief9 diverged from CASTLE2.");
        var door11 = Load("fresh-north-door11.sav.gz");
        door11.Move(42);
        Require(door11.Snapshot() is { X: 11, Y: 17, Health: 19, Clock: 57726 } &&
            ItemStore.Read32(door11.World.Player.Data, 0x4fca) == 0x5ecdacc5u &&
            Convert.ToHexStringLower(SHA256.HashData(door11.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "b7c8a2c8f93ee4d58fc5ef3fcf6d9122acf85ee2e04aad8327a78d52b24212a2",
            "Northern route door11 diverged from CASTLE2.");
        Require(door11.Scene().Operations.Where(op => op.X == 320 && op.Y == 544).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9200, 28, 321, 0x9200, 28, 321 }), "Level 11 doorway repaint diverged.");
        var visibleTroll11 = Load("fresh-north-visibleTroll11.sav.gz");
        visibleTroll11.Move(7);
        Require(visibleTroll11.Snapshot() is { X: 24, Y: 17, Health: 15, Clock: 57201 } &&
            ItemStore.Read32(visibleTroll11.World.Player.Data, 0x4fca) == 0x6e235828u &&
            Convert.ToHexStringLower(SHA256.HashData(visibleTroll11.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "99e8b35f2eaa285366c90314a7f2d436bfd7805d5272fc705e7a11e3359ea493",
            "Northern route visibleTroll11 diverged from CASTLE2.");
        var paleWraith12 = Load("fresh-north-paleWraith12.sav.gz");
        paleWraith12.Move(1); paleWraith12.Move(1); paleWraith12.Move(1);
        Require(paleWraith12.Snapshot() is { X: 33, Y: 20, Health: 19, Clock: 75626 } &&
            ItemStore.Read32(paleWraith12.World.Player.Data, 0x4fca) == 0xc359ba1cu &&
            Convert.ToHexStringLower(SHA256.HashData(paleWraith12.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "e40a289eb8f8ee39c70ad43fa261ce71ef2c49b5bfa7a9d4f906ac5b13b66f49",
            "Northern route paleWraith12 diverged from CASTLE2.");
        var species118Floor15 = Load("fresh-north-species118Floor15.sav.gz");
        species118Floor15.Move(1);
        Require(species118Floor15.Snapshot() is { X: 43, Y: 61, Health: 19, Clock: 148076 } &&
            ItemStore.Read32(species118Floor15.World.Player.Data, 0x4fca) == 0x3ecf1bbfu &&
            Convert.ToHexStringLower(SHA256.HashData(species118Floor15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c580091b4769c4891971adc3718dadf46c9f66c2474d017d516504b93cd7f031",
            "Northern route species118Floor15 diverged from CASTLE2.");
        var returnWander14 = Load("fresh-north-returnWander14.sav.gz");
        returnWander14.Move(80);
        Require(returnWander14.Snapshot() is { X: 45, Y: 47, Health: 19, Clock: 148326 } &&
            ItemStore.Read32(returnWander14.World.Player.Data, 0x4fca) == 0xd3dc07f7u &&
            Convert.ToHexStringLower(SHA256.HashData(returnWander14.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "943651e43c92f8d0fd3851839d0df83266851201854d8fb36cc3b062be854269",
            "Reloaded Level 14 interrupted rest diverged from CASTLE2.");
        var bearMan15 = Load("fresh-north-bearMan15.sav.gz");
        bearMan15.Move(7);
        for (int step = 0; step < 4; step++) bearMan15.Move(1);
        Require(bearMan15.Snapshot() is { X: 9, Y: 48, Health: 1, Clock: 155226 } &&
            ItemStore.Read32(bearMan15.World.Player.Data, 0x4fca) == 0x478c2985u &&
            Convert.ToHexStringLower(SHA256.HashData(bearMan15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "463bc278fe49c04b4f7af18c4ade65f3e1af8cde10fdd944e467541abab2b26f",
            "Northern route bearMan15 diverged from CASTLE2.");
        var dragonDoor15 = Load("fresh-north-dragonDoor15.sav.gz");
        dragonDoor15.Move(42);
        Require(dragonDoor15.Snapshot() is { X: 9, Y: 48, Health: 7, Clock: 155251 } &&
            ItemStore.Read32(dragonDoor15.World.Player.Data, 0x4fca) == 0x3e7b0ea0u &&
            Convert.ToHexStringLower(SHA256.HashData(dragonDoor15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "398b38443e2d48971d4a145528dde77ead01a43b5e6ece8a2c7ce8888fb1b6de",
            "Northern route dragonDoor15 diverged from CASTLE2.");
        Require(dragonDoor15.Scene().Operations.Where(op => op.X == 288 && op.Y == 1600 && op.Kind == 2)
            .Select(op => op.ResourceId).SequenceEqual<ushort>([28, 322, 28, 322]), "Level 15 dragon must paint over the doorway.");
        dragonDoor15.Move(42);
        Require(dragonDoor15.Move(5).State is { X: 9, Y: 48, Health: -3, Clock: 155351 } &&
            ItemStore.Read32(dragonDoor15.World.Player.Data, 0x4fca) == 0x4d06764fu &&
            Convert.ToHexStringLower(SHA256.HashData(dragonDoor15.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "bfe0a9b102368c4a6575604425986e956fe9fa787e5661542bede7a80ec8707c",
            "Level 15 Adult Blue Dragon attack diverged from CASTLE2.");
        Require(dragonDoor15.Scene().Operations.Any(op => op.X == 288 && op.Y == 1600 && op.ResourceId == 28),
            "The vacated doorway must remain visible after the fatal attack.");
        var species119Floor16 = Load("fresh-north-species119Floor16.sav.gz");
        species119Floor16.Move(4);
        Require(species119Floor16.Snapshot() is { X: 37, Y: 3, Health: 19, Clock: 149576 } &&
            ItemStore.Read32(species119Floor16.World.Player.Data, 0x4fca) == 0x2f94a89fu &&
            Convert.ToHexStringLower(SHA256.HashData(species119Floor16.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a5578a31846f69216a1b7df6922a8d56477f7d46e43b2cef3db378f7c36908a6",
            "Northern route species119Floor16 diverged from CASTLE2.");
        var species21Floor17 = Load("fresh-north-species21Floor17.sav.gz");
        species21Floor17.Move(3); species21Floor17.Move(3); species21Floor17.Move(3);
        Require(species21Floor17.Snapshot() is { X: 5, Y: 45, Health: 19, Clock: 180576 } &&
            ItemStore.Read32(species21Floor17.World.Player.Data, 0x4fca) == 0x73ae40acu &&
            Convert.ToHexStringLower(SHA256.HashData(species21Floor17.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "5dcf0b0cbbb70ec5780406fd7c27eda0e29ea99d70c87f035d42549d05f8b55a",
            "Northern route species21Floor17 diverged from CASTLE2.");
        var phaseTile43Floor18 = Load("fresh-north-phaseTile43Floor18.sav.gz");
        phaseTile43Floor18.Move(2); phaseTile43Floor18.CastSpell(4);
        Require(phaseTile43Floor18.Snapshot() is { X: 40, Y: 7, Health: 19, Clock: 289176 } &&
            ItemStore.Read32(phaseTile43Floor18.World.Player.Data, 0x4fca) == 0xffe3dd4au &&
            Convert.ToHexStringLower(SHA256.HashData(phaseTile43Floor18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "6f4c606db427b71863ad52954a070c3cf11469317a47d63dd41d4d565251083c",
            "Northern route phaseTile43Floor18 diverged from CASTLE2.");
        Require(phaseTile43Floor18.Scene().Operations.Any(op => op.X == 1312 && op.Y == 192 && op.Kind == 2 && op.ResourceId == 30),
            "Level 18 Phase Door did not reveal the native terrain icon.");
        var visibleSlime18 = Load("fresh-north-visibleSlime18.sav.gz");
        visibleSlime18.Move(42);
        Require(visibleSlime18.Snapshot() is { X: 24, Y: 21, Health: 9, Clock: 289301 } &&
            ItemStore.Read32(visibleSlime18.World.Player.Data, 0x4fca) == 0x3e24bf7au &&
            Convert.ToHexStringLower(SHA256.HashData(visibleSlime18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a059b4a62fb2d395b6caf93f96cd18ba9b156a3d2f291f47dcce6b49519275f2",
            "Northern route visibleSlime18 diverged from CASTLE2.");
        var iceDevil18 = Load("fresh-north-iceDevil18.sav.gz");
        iceDevil18.CastSpell(4);
        Require(iceDevil18.Snapshot() is { X: 44, Y: 43, Health: 3, Clock: 290126 } &&
            ItemStore.Read32(iceDevil18.World.Player.Data, 0x4fca) == 0x96af80fau &&
            Convert.ToHexStringLower(SHA256.HashData(iceDevil18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "43602bede6405daba703542d846289eec62a3cf0f96f2f6fa08691d9d64fff46",
            "Northern route iceDevil18 diverged from CASTLE2.");
        var iceMelee18 = Load("fresh-north-iceDevil18.sav.gz");
        iceMelee18.Move(4);
        Require(iceMelee18.Move(4).State is { X: 36, Y: 35, Health: -1, Clock: 290151 } &&
            ItemStore.Read32(iceMelee18.World.Player.Data, 0x4fca) == 0x1510fa33u &&
            Convert.ToHexStringLower(SHA256.HashData(iceMelee18.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7ea6f9d9cd6afecf3ebb066a026ad4d505d68b0e45a1269af4172257ae1e473a",
            "Level 18 Ice Devil melee diverged from CASTLE2.");
        Require(iceMelee18.Scene().Operations.Any(op => op.X == 1312 && op.Y == 192 && op.Kind == 2 && op.ResourceId == 30),
            "Level 18 death must preserve the revealed terrain.");
        var returnWight19 = Load("fresh-north-returnWight19.sav.gz");
        returnWight19.CastSpell(4);
        Require(returnWight19.Snapshot() is { X: 2, Y: 8, Health: 19, Clock: 389201 } &&
            ItemStore.Read32(returnWight19.World.Player.Data, 0x4fca) == 0x9e41006bu &&
            Convert.ToHexStringLower(SHA256.HashData(returnWight19.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "c05599bc7da6e1b015fc853bd145f847691b7f83cac185bd620a41d630bb4db4",
            "Northern route returnWight19 diverged from CASTLE2.");
        var blueDragon23 = Load("fresh-north-blueDragon23.sav.gz");
        blueDragon23.Move(5);
        Require(blueDragon23.Snapshot() is { X: 39, Y: 5, Health: 6, Clock: 419976 } &&
            ItemStore.Read32(blueDragon23.World.Player.Data, 0x4fca) == 0xc5bef142u &&
            Convert.ToHexStringLower(SHA256.HashData(blueDragon23.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "805604979202fde531cc9d16b813327d12233557b1f2df39ceeac9327e2c5988",
            "Northern route blueDragon23 diverged from CASTLE2.");
        var stairsHelm26 = Load("fresh-helm-stairs26.sav.gz");
        stairsHelm26.CastSpell(0);
        Require(stairsHelm26.Snapshot() is { X: 14, Y: 40, Health: 20, Clock: 812351 } &&
            ItemStore.Read32(stairsHelm26.World.Player.Data, 0x4fca) == 0x150ff995u &&
            Convert.ToHexStringLower(SHA256.HashData(stairsHelm26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "72392ee5f0db5d4730c31e30b88b485bb5f803483793e8265acb53d9c2b9df19",
            "Level 26 lost the cleared row after reaching the remembered stair.");
        var giantHelm26 = Load("fresh-helm-giant26.sav.gz");
        giantHelm26.CastSpell(21);
        Require(giantHelm26.Snapshot() is { X: 18, Y: 36, Health: 29, Clock: 812501 } &&
            ItemStore.Read32(giantHelm26.World.Player.Data, 0x4fca) == 0x4daba58bu &&
            Convert.ToHexStringLower(SHA256.HashData(giantHelm26.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "bf7832808fa34b54a9b7aaf2baeb0b420c9c49657b30dc4274bf60bcf1c71ce0",
            "Level 26 Fire Giant did not wander east on the Helm return.");
        var north4 = Load("fresh-level4-ambush.sav.gz");
        north4.Move(1);
        Require(north4.Move(1).State is { Health: -2, Clock: 3251 } &&
            ItemStore.Read32(north4.World.Player.Data, 0x4fca) == 0x71b03c56u,
            "Manticore tailspikes after a missed attack differed from CASTLE2.");
        var south4 = Load("fresh-level4-ambush.sav.gz");
        Require(south4.Move(5).State is { Health: 3, Clock: 3226 } &&
            ItemStore.Read32(south4.World.Player.Data, 0x4fca) == 0x2e6f51bcu,
            "White Wolf bite at the Level 4 landing differed from CASTLE2.");
        var afterSkip = Load("fresh-trapdoor9.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        foreach (char direction in "4433333323333332111111") afterSkip.Move((ushort)(direction - '0'));
        var next10 = afterSkip.Move(10);
        Require(next10.State is { Level: 10, X: 60, Y: 41, Clock: 6626 } &&
            ItemStore.Read32(afterSkip.World.Player.Data, 0x4fca) == 0x23d8bd70u &&
            Convert.ToHexStringLower(SHA256.HashData(afterSkip.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a9732663888aabe9bc8b018fa5765ae471d3158f7a8c9e624b867ce023daeb8e",
            "Level 10 inherited Level 9 after a three-floor trapdoor.");
        _ = EpisodeTwoApplicationSaveRecovery.CreateCold(image, afterSkip.EncodeApplicationSave());

        var skip10 = Load("fresh-north-pit10.sav.gz", new DateTime(2026, 12, 27, 1, 30, 46));
        Require(skip10.Move(6).State is { Level: 12, X: 35, Y: 26, Health: 11, Clock: 14551 },
            "Level 10 trapdoor did not reach Level 12.");
        byte[] fall10 = skip10.EncodeApplicationSave();
        byte[] restored12 = EpisodeTwoApplicationSaveRecovery.CreateCold(image, fall10).Player.Data;
        Require(ItemStore.Word(restored12, 0x96) == 12 && ItemStore.Word(restored12, 0x3d9c + 11 * 36) == 0 &&
            ItemStore.Word(restored12, 0x3d9c + 10 * 36) != 0, "Level 10 fall lost the departure cache.");
        var skip6 = Load("fresh-trapdoor6.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        skip6.CastSpell(21);
        foreach (char direction in "4544444444") skip6.Move((ushort)(direction - '0'));
        byte[] skippedSave = skip6.EncodeApplicationSave();
        var skipData = EpisodeTwoApplicationSaveRecovery.CreateCold(image, skippedSave).Player.Data;
        Require(ItemStore.Word(skipData, 0x96) == 9 && ItemStore.Read32(skipData, 0x3d0a) == 6001 &&
            ItemStore.Word(skipData, 0x4ee6) == 0 && ItemStore.Word(skipData, 0x4f1e) == 10 &&
            ItemStore.Word(skipData, 0x3d9c + 7 * 36) == 0 && ItemStore.Word(skipData, 0x3d9c + 8 * 36) == 0 &&
            Convert.ToHexStringLower(SHA256.HashData(skipData.AsSpan(0xcf2, 0x3000))) ==
                "73916de3da16e38e2b9fc398fc47e7eaba9e74b01919106f34bf90cf21a05b22",
            "Level 6 trapdoor across midnight failed to preserve the Level 9 landing.");
        RejectUntriggeredGap(skippedSave, 6, 9);
        RejectUntriggeredGap(fall10, 10, 12);
        void RejectUntriggeredGap(byte[] skippedSave, int source, int destination)
        {
            int offsets = (int)ItemStore.Read32(skippedSave, 28);
            int start = (int)ItemStore.Read32(skippedSave, offsets + source * 4);
            int end = (int)ItemStore.Read32(skippedSave, offsets + destination * 4);
            int trap = skippedSave.AsSpan(start, end - start).IndexOf(Convert.FromHexString("000000008b000000"));
            Require(trap >= 0, "Missing triggered trapdoor in departure cache.");
            skippedSave[start + trap + 4] = 11;
            try
            {
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, skippedSave);
                throw new InvalidDataException("Accepted skipped floors without a triggered trapdoor.");
            }
            catch (InvalidDataException ex) when (ex.Message == "Unexpected inactive cache for a fresh Episode Two character.") { }
        }
        var painted9 = Load("fresh-trapdoor6.sav.gz", new DateTime(1993, 8, 7, 14, 22, 46));
        painted9.CastSpell(21);
        foreach (char direction in "4544444444") painted9.Move((ushort)(direction - '0'));
        var landing9 = EpisodeTwoApplicationSaveRecovery.CreateCold(image, painted9.EncodeApplicationSave());
        var draws9 = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, landing9, 9)?.Operations;
        Require(draws9 != null && draws9.Contains(new SceneDraw(2, 10, 224, 1888, 32, 32)) &&
            draws9.Count(op => op == new SceneDraw(2, 326, 256, 1952, 32, 32, Mirrored: true)) == 2,
            "Level 9 landing lost terrain 32 or the mirrored creature beside the stairs.");
        var falling6 = Load("fresh-trapdoor6.sav.gz", new DateTime(1993, 8, 7, 14, 22, 9));
        foreach (char direction in "454444444") falling6.Move((ushort)(direction - '0'));
        var landing7 = falling6.Move(4);
        Require(landing7.State is { Level: 7, X: 23, Y: 5, Clock: 5951, Health: 11 } &&
            landing7.Message == "You fall through a trap door!" &&
            ItemStore.Read32(falling6.World.Player.Data, 0x4fca) == 0x5f21d700u &&
            Convert.ToHexStringLower(SHA256.HashData(falling6.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "217c3c9e37401cf67b4eeec71aa2ee004aae1361b0a24a5efaf9dd90aa953d2c",
            $"Level 6 trapdoor landing diverged at {landing7.State.X},{landing7.State.Y}.");
        _ = EpisodeTwoApplicationSaveRecovery.CreateCold(image, falling6.EncodeApplicationSave());
        var glyphWolf = Load("fresh-wolf-glyph.sav.gz");
        glyphWolf.Move(4);
        for (int y = 7; y <= 10; y++)
        {
            glyphWolf.Move(5);
            var glyphScene = glyphWolf.Scene();
            if (y == 8) continue;
            int glyphY = y == 7 ? 6 : 8;
            Require(glyphScene.Operations.Where(draw => draw.X == 384 && draw.Y == glyphY * 32)
                .Select(draw => (int)draw.ResourceId).SequenceEqual(y == 7
                    ? [0x9200, 27, 71, 361, 0x9200, 27, 71, 361] : [0x9200, 27, 361, 0x9200, 27, 361]),
                "Triggered glyph, floor item and wolf paint order differs from CASTLE2.");
            Require(glyphScene.Operations.Count(draw => draw.X == 384 && draw.Y == glyphY * 32 &&
                draw.ResourceId == 361 && draw.Mirrored) == 2, "Gray Wolf missing over a triggered glyph.");
        }

        var grass = Load("fresh-level4-grass.sav.gz").Scene();
        Require(grass.Operations.Contains(new SceneDraw(2, 11, 96, 96, 32, 32)), "Level 4 terrain 60 icon missing.");
        Require(grass.Operations.Where(draw => draw.X == 47 * 32 && draw.Y == 36 * 32).SequenceEqual(
            new SceneDraw[] { new(1, 0x9102, 1504, 1152, 32, 32), new(2, 371, 1504, 1152, 32, 32),
                              new(1, 0x9102, 1504, 1152, 32, 32), new(2, 371, 1504, 1152, 32, 32) }),
            "Level 4 terrain 3 and creature repaint differ from CASTLE2.");

        foreach (bool repaint in new[] { false, true })
        {
            var grassWolf = Load("fresh-level4-grass.sav.gz");
            grassWolf.Move(1);
            if (repaint) Require(grassWolf.Scene().Operations.Contains(new SceneDraw(2, 371, 1472, 1120, 32, 32, Mirrored: true)),
                "Level 4 creature missing after turning west on grass.");
            grassWolf.Move(1);
            grassWolf.Move(1);
            var counter = grassWolf.Move(1);
            Require(counter.State is { Health: 4, Clock: 4026 } &&
                ItemStore.Read32(grassWolf.World.Player.Data, 0x4fca) == 0xcffdbba1u,
                "Level 4 Gray Wolf second exchange diverged from CASTLE2.");
        }

        var surturScene = Load("fresh-surtur-scene.sav.gz");
        Require(surturScene.Scene().Operations.Any(draw => draw.Kind == 2 &&
            draw.X == 31 * 32 && draw.Y == 28 * 32), "Level 27 Surtur missing beside the player.");

        var redScene = Load("fresh-red-scene.sav.gz");
        Require(redScene.Scene().Operations.Any(draw => draw.Kind == 2 &&
            draw.X == 31 * 32 && draw.Y == 28 * 32), "Level 27 red dragon missing beside the player.");

        var redBreath = Load("fresh-red-breath.sav.gz");
        redBreath.CastSpell(3);
        var fire = redBreath.CompleteSpellTarget(28, 39);
        Require(fire.State is { Health: -50, Clock: 586651 } &&
            fire.Message == "The Magic Arrow hit the Ancient White Dragon!\nThe Very Old Red Dragon breathes Fire!" &&
            ItemStore.Read32(redBreath.World.Player.Data, 0x4fca) == 0x37ec7e94u &&
            Convert.ToHexStringLower(SHA256.HashData(redBreath.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "cd7432e38e75767ed2abc550f95dd3fd878b27cb8e2ed02ec3e3a80280f1dee5",
            "Level 27 red dragon fire diverged after shooting the white dragon.");

        var wander109 = Load("fresh-surtur-wander.sav.gz");
        wander109.CastSpell(4);
        Require(wander109.Snapshot() is { Health: 38, Clock: 591951, X: 40, Y: 55 } &&
            ItemStore.Read32(wander109.World.Player.Data, 0x4fca) == 0x03f0d3aau &&
            Convert.ToHexStringLower(SHA256.HashData(wander109.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "7b3a0f4efafaa07fffb9ae7314b2c24d6eb90a843ab694d80b4c7b7b8f6238d4",
            "Level 27 species 109 failed to wander after losing sight of the player.");

        var gateEscape = Load("fresh-surtur-escape.sav.gz");
        gateEscape.CastSpell(4);
        Require(gateEscape.Snapshot() is { Health: 13, Clock: 585926 } &&
            ItemStore.Read32(gateEscape.World.Player.Data, 0x4fca) == 0x3d4a0ea1u &&
            Convert.ToHexStringLower(SHA256.HashData(gateEscape.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ee3246d35793564d371c3078bc7f6bea26b4056a1426c385060278a444137bd3",
            "Level 27 species 42 failed to resume wandering after losing the target.");

        var gates = Load("fresh-surtur-gates.sav.gz");
        gates.CastSpell(3);
        gates.CompleteSpellTarget(13, 42);
        Require(gates.Snapshot() is { Health: 18, Clock: 585701 } &&
            ItemStore.Read32(gates.World.Player.Data, 0x4fca) == 0x4464fc4du &&
            Convert.ToHexStringLower(SHA256.HashData(gates.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "ed74561cd3e3c3818960d7af497176fd19bcfb3288ae8e748e36fae5885e166c",
            "Level 27 species 42 wandered instead of pursuing after Surtur opened two gates.");

        foreach (var (floor, route, rng, hash) in new[]
        {
            (25, "rph6rrp6pp", 0x71ba2068u, "135523c53904b01d4aaa66b93da87a2061495aa53ff2e7f0eaca2499d2b6436d"),
            (26, "666prh5pprppr", 0x9fd0ee87u, "f59d7488260a117260cc3f0335b0ca4ba4a5625f9032964097b5152120f4c621")
        })
        {
            var giantPursuit = Load($"fresh-giant-return{floor}.sav.gz");
            foreach (char command in route)
                if (command is 'p' or 'r' or 'h') giantPursuit.CastSpell(command == 'p' ? 4 : command == 'r' ? 21 : 0);
                else giantPursuit.Move((ushort)(command - '0'));
            byte[] floorData = giantPursuit.World.Player.Data;
            Require(ItemStore.Read32(floorData, 0x4fca) == rng &&
                Convert.ToHexStringLower(SHA256.HashData(floorData.AsSpan(0xcf2, 0x3000))) == hash,
                $"Level {floor} pursuit diverged after losing sight of the player.");
        }

        var stair23Giant = Load("fresh-return23-phase.sav.gz");
        stair23Giant.CastSpell(21);
        Require(stair23Giant.Snapshot() is { Health: 20, Clock: 575226 } &&
            ItemStore.Read32(stair23Giant.World.Player.Data, 0x4fca) == 0x35325ef2u,
            "Level 23 frost giant skipped its attack on the shared stair.");

        var thiassaArrival = Load("fresh-return23-phase.sav.gz");
        foreach (char command in "rphphp5r2333ppp446")
            if (command is 'p' or 'r' or 'h') thiassaArrival.CastSpell(command == 'p' ? 4 : command == 'r' ? 21 : 0);
            else thiassaArrival.Move((ushort)(command - '0'));
        thiassaArrival.Move(10);
        byte[] arrival24Data = thiassaArrival.World.Player.Data;
        Require(thiassaArrival.Snapshot() is { Level: 24, Clock: 575901, Health: 35 } &&
            ItemStore.Read32(arrival24Data, 0x4fca) == 0xbf0be4c4u &&
            Convert.ToHexStringLower(SHA256.HashData(arrival24Data.AsSpan(0xcf2, 0x3000))) ==
                "9a8532f1a960de98bd9dd98241ec4c5ec72571348fd76efc1207e5a1b519ebd9",
            "Level 24 dragon failed to pursue its remembered target on return.");
        Require(thiassaArrival.World.Player.Items.Values.Any(actor => actor.Length == 38 && actor[1] == 110 &&
            ItemStore.Read32(actor, 14) == 575957 && actor[24] == 19 && actor[25] == 44),
            "Level 24 stair follower lost its travel delay or destination.");
        var follower24 = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, thiassaArrival.EncodeApplicationSave()), false, false);
        follower24.Move(1);
        follower24.CastSpell(4);
        follower24.CastSpell(5);
        Require(follower24.Snapshot().Clock == 576026 && ItemStore.Read32(follower24.World.Player.Data, 0x4fca) == 0x24fb203fu &&
            Convert.ToHexStringLower(SHA256.HashData(follower24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "46956896c3242606c8bf037db74f51b60936f2e44248db1eed6c5aa837f1f669",
            "Level 24 stair follower stopped after reaching the remembered position.");
        var firePursuit = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, thiassaArrival.EncodeApplicationSave()), false, false);
        firePursuit.Move(5);
        foreach (int spell in new[] { 4, 21, 21, 21, 21, 21, 21, 5, 4 }) firePursuit.CastSpell(spell);
        firePursuit.Move(7);
        firePursuit.CastSpell(4);
        firePursuit.CastSpell(3);
        firePursuit.CompleteSpellTarget(14, 6);
        firePursuit.CastSpell(4);
        firePursuit.Move(8);
        Require(firePursuit.Snapshot() is { Health: 5, Clock: 576576 } &&
            ItemStore.Read32(firePursuit.World.Player.Data, 0x4fca) == 0x648f0a8bu &&
            Convert.ToHexStringLower(SHA256.HashData(firePursuit.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "764691ae4eb6f79b2a8bea08a679322a34f7e4f8912f0db17ae42e06efa9c734",
            "Fire Giant stopped at the previous Phase Door position.");
        var thiassaMelee = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, thiassaArrival.EncodeApplicationSave()), false, false);
        thiassaMelee.Move(1);
        foreach (int spell in new[] { 4, 5, 21, 21, 21, 4, 4, 4 }) thiassaMelee.CastSpell(spell);
        var thiassaStrike = thiassaMelee.Move(8);
        Require(thiassaStrike.State is { Story.Page: 20, Health: -4, Clock: 576376 } &&
            thiassaStrike.Message == "You smite Thiassa, driving it back a step.\nThiassa hits you!\nThe Fire Giant throws a boulder at you and hits!" &&
            ItemStore.Read32(thiassaMelee.World.Player.Data, 0x4fca) == 0x1ec45695u &&
            thiassaMelee.AdvanceStory().Story is null, "Thiassa introduction or retaliation diverged.");
        var dragon24 = Load("fresh-thiassa-dragon.sav.gz");
        dragon24.CastSpell(4);
        Require(dragon24.Snapshot() is { Health: 34, Clock: 580576 } &&
            ItemStore.Read32(dragon24.World.Player.Data, 0x4fca) == 0x607c4a83u &&
            Convert.ToHexStringLower(SHA256.HashData(dragon24.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a8bc67176cc33a0461049de3b0a4d6c99cb025f7f80234a645fdaf463edd5cbe",
            "Level 24 dragon stopped after reaching the remembered tile during the Thiassa fight.");
        var lostThiassa = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, thiassaArrival.EncodeApplicationSave()), false, false);
        foreach (char command in "1ps7pp88pp")
            if (command is 'p' or 's') lostThiassa.CastSpell(command == 'p' ? 4 : 5);
            else lostThiassa.Move((ushort)(command - '0'));
        lostThiassa.CastSpell(3);
        lostThiassa.CompleteSpellTarget(16, 6);
        lostThiassa.CastSpell(4);
        lostThiassa.CastSpell(4);
        Require(lostThiassa.Snapshot() is { Health: 20, Clock: 576451 } &&
            ItemStore.Read32(lostThiassa.World.Player.Data, 0x4fca) == 0x967b1bbcu,
            "Thiassa failed to move after reaching the previous Phase Door position.");
        var thiassa = Load("fresh-thiassa-pursuit.sav.gz");
        thiassa.Move(6);
        Require(thiassa.Snapshot().Clock == 576376 && ItemStore.Read32(thiassa.World.Player.Data, 0x4fca) == 0x777b8f98u &&
            thiassa.World.Player.Items.Values.Any(actor => actor.Length == 42 && actor[1] == 135 &&
                actor[22] == 4 && actor[23] == 14 && actor[24] == 5 && actor[25] == 18),
            "Thiassa must track the player without moving at her exact deadline.");
        var boulders = thiassa.Move(7);
        Require(boulders.State is { Health: -6, Clock: 576401 } &&
            boulders.Message == "Thiassa throws a boulder at you and hits!\nThe Fire Giant throws a boulder at you and hits!\nThe Fire Giant throws a boulder at you and hits!" &&
            ItemStore.Read32(thiassa.World.Player.Data, 0x4fca) == 0x419487a7u,
            "Thiassa and the Fire Giants diverged on the lethal boulder turn.");
        thiassaArrival.CastSpell(4);
        Require(thiassaArrival.Snapshot().Clock == 575951 &&
            ItemStore.Read32(thiassaArrival.World.Player.Data, 0x4fca) == 0xf7ac1336u,
            "Level 24 stair follower moved too soon after Phase Door.");

        var return23Phase = Load("fresh-return23-phase.sav.gz");
        return23Phase.CastSpell(4);
        return23Phase.CastSpell(4);
        byte[] phase23Data = return23Phase.World.Player.Data;
        Require(return23Phase.Snapshot() is { Clock: 575276, Health: 34, Mana: 11 } &&
            ItemStore.Read32(phase23Data, 0x4fca) == 0xcc725ea5u &&
            Convert.ToHexStringLower(SHA256.HashData(phase23Data.AsSpan(0xcf2, 0x3000))) ==
                "44fcef06998e1b8d7c53c87c7b5e361cb3d5e5f74b87ce561767dd9e48ed0f46",
            "Level 23 species 114 failed to move after losing its target at the stairs.");

        var thrymApproach = Load("fresh-thrym-approach.sav.gz");
        thrymApproach.CastSpell(4);
        byte[] thrymData = thrymApproach.World.Player.Data;
        Require(thrymApproach.Snapshot().Clock == 572326 && ItemStore.Read32(thrymData, 0x4fca) == 0x132c7415u &&
            Convert.ToHexStringLower(SHA256.HashData(thrymData.AsSpan(0xcf2, 0x3000))) ==
                "6a1096fab9986300567224b122017769281903d91f5a7667ba51c21d3ac18bcd",
            "Level 22 dragons lost the stair position after Phase Door.");
        thrymApproach.CastSpell(0);
        thrymApproach.CastSpell(4);
        thrymApproach.Move(2);
        thrymApproach.CastSpell(4);
        thrymApproach.CastSpell(5);
        thrymApproach.Move(7);
        thrymApproach.CastSpell(4);
        Require(thrymApproach.Scene().Operations.Any(draw => draw.Kind == 2 && draw.Mirrored &&
            draw.X == 44 * 32 && draw.Y == 21 * 32), "Level 22 mirrored dragon missing beside the player.");
        thrymApproach.CastSpell(4);
        thrymApproach.CastSpell(21);
        thrymApproach.CastSpell(21);
        thrymApproach.CastSpell(4);
        thrymApproach.Move(1);
        Require(thrymApproach.World.Player.Items.Values.Count(actor => actor.Length == 42 &&
            actor[1] == 22 && actor[24] == 18 && actor[25] == 48) == 4,
            "Awake frost giants failed to track the north step between turns.");
        var thrymShot = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, thrymApproach.EncodeApplicationSave()), false, false);
        thrymShot.CastSpell(3);
        thrymShot.CompleteSpellTarget(46, 20);
        thrymShot.CastSpell(4);
        byte[] thrymShotData = thrymShot.World.Player.Data;
        Require(thrymShot.Snapshot().Clock == 572951 && ItemStore.Read32(thrymShotData, 0x4fca) == 0x8da1a82fu &&
            Convert.ToHexStringLower(SHA256.HashData(thrymShotData.AsSpan(0xcf2, 0x3000))) ==
                "dca3fba8bc2f7dd13a573d924a04baae00feb5a59d2f1c754668ce128ea326d7",
            "Thrym lost the previous player position after Magic Arrow and Phase Door.");
        var iceball = thrymApproach.Move(6);
        var thrymAttack = thrymApproach.Move(6);
        Require(iceball.Message == "Thrym throws an iceball at you and hits!" &&
            thrymAttack.State is { Clock: 572926, Health: -13, Story.Page: 18 } &&
            thrymAttack.Message == "You missed Thrym!\nThe Frost Giant throws an iceball at you and hits!\nThrym hits you!" &&
            ItemStore.Read32(thrymApproach.World.Player.Data, 0x4fca) == 0xbad98758u,
            "Thrym introduction or retaliation diverged from the native melee turn.");

        var stoneKing = Load("fresh-rungnir-final-arrow.sav.gz");
        stoneKing.CastSpell(3);
        stoneKing.CompleteSpellTarget(12, 24);
        stoneKing.ChooseLevelUpSpell(0);
        Require(stoneKing.Snapshot().Story?.Page == 17 && stoneKing.World.Player.Data[0x4e45] == 1 &&
            stoneKing.AdvanceStory() is { Story: null, Clock: 571626, Health: 10, Experience: 296 },
            "Rungnir death page lost during spell selection.");
        var meleeKing = Load("fresh-rungnir-final-arrow.sav.gz");
        var retaliation = meleeKing.Move(5);
        Require(retaliation.State is { Clock: 571626, Health: -9 } &&
            ItemStore.Read32(meleeKing.World.Player.Data, 0x4fca) == 0x101800d5u,
            "Rungnir retaliation after a missed attack diverged.");

        var giantKing = Load("fresh-utgard-final-arrow.sav.gz");
        giantKing.CastSpell(3);
        var finalArrow = giantKing.CompleteSpellTarget(6, 13);
        Require(finalArrow.State.Story?.Page == 15 && giantKing.World.Player.Data[0x4e43] == 1 &&
            giantKing.AdvanceStory() is { Story: null, Clock: 557051, Health: 11, Experience: 216 },
            "Utgardhalok death must show page 15 and resume after the final arrow.");

        var retreat = Load("fresh-utgard-retreat.sav.gz");
        foreach (ushort direction in new ushort[] { 6, 7, 7 }) retreat.Move(direction);
        byte[] retreatData = retreat.World.Player.Data;
        Require(retreat.Snapshot().Clock == 547076 && ItemStore.Read32(retreatData, 0x4fca) == 0xc4ee0f84u &&
            Convert.ToHexStringLower(SHA256.HashData(retreatData.AsSpan(0xcf2, 0x3000))) ==
                "1fde28ac9be7fe045d9049207228d17c515ff2477d001c5f77c6d177dfc9ee4c",
            "Level 18 dragons lost the remembered target during retreat from Utgardhalok.");
        retreat.CastSpell(4);
        for (int step = 0; step < 6; step++) Require(retreat.Move(59).RestPending, "Rest interrupted early.");
        retreatData = retreat.World.Player.Data;
        Require(retreat.Snapshot().Clock == 547426 && ItemStore.Read32(retreatData, 0x4fca) == 0x103e0594u &&
            Convert.ToHexStringLower(SHA256.HashData(retreatData.AsSpan(0xcf2, 0x3000))) ==
                "1af2e893914273f6904807095317837edbae1e397ffa1a405851bd069bc7eaa8",
            "Level 18 giant took the wrong detour during rest.");

        var viperEleven = Load("fresh-pursuit11-return.sav.gz");
        viperEleven.Move(3);
        viperEleven.Move(4);
        foreach (var (tick, rng, response) in new[]
        {
            (544251, 0x40884529u, "The Viper poisons you!"),
            (544301, 0xafc09378u, "The Viper missed you!"),
            (544351, 0x4c5fffcau, "The Viper poisons you!")
        })
        {
            var result = viperEleven.Move(6);
            Require(result.State is { X: 43, Y: 30, Health: 30 } && result.State.Clock == tick &&
                result.Message?.EndsWith(response, StringComparison.Ordinal) == true &&
                ItemStore.Read32(viperEleven.World.Player.Data, 0x4fca) == rng,
                $"Level 11 Viper melee diverged at tick {tick}.");
        }

        var pursuitReturn = Load("fresh-pursuit11-return.sav.gz");
        pursuitReturn.Move(2);
        pursuitReturn.Move(3);
        pursuitReturn.CastSpell(4);
        byte[] returnPursuitData = pursuitReturn.World.Player.Data;
        Require(pursuitReturn.Snapshot() is { X: 52, Y: 24, Health: 30, Clock: 544251 } &&
            ItemStore.Read32(returnPursuitData, 0x4fca) == 0x40884529 &&
            Convert.ToHexStringLower(SHA256.HashData(returnPursuitData.AsSpan(0xcf2, 0x3000))) ==
                "ea0506c2c961abc5cc72b666e1507fcfa297bf52fd5081c567fee84361384037",
            "Level 11 remembered pursuit took the wrong diagonal after Phase Door.");

        var wightReturn = Load("fresh-wight9-return.sav.gz");
        wightReturn.CastSpell(4);
        wightReturn.CastSpell(21);
        wightReturn.CastSpell(4);
        foreach (var (tick, rng, response) in new[]
        {
            (543826, 0x41898343u, "You feel weaker!"),
            (543876, 0xea4eac65u, "The Tunnel Wight missed you!"),
            (543926, 0xceb4c07au, "You feel clumsier!")
        })
        {
            _ = wightReturn.Scene();
            var swing = wightReturn.Move(1);
            Require(swing.State is { X: 51, Y: 51, Health: 30 } && swing.State.Clock == tick &&
                swing.Message?.Contains(response, StringComparison.Ordinal) == true &&
                ItemStore.Read32(wightReturn.World.Player.Data, 0x4fca) == rng,
                $"Level 9 Tunnel Wight melee diverged at tick {tick}.");
        }
        Require(wightReturn.World.Player.Data.AsSpan(0x4dee, 12).SequenceEqual(
            Convert.FromHexString("3c3c3c32363c232ffa00e7fd")), "Tunnel Wight attribute loss diverged.");

        foreach (bool renderScene in new[] { true, false })
        {
            var koboldReturn = Load("fresh-kobold7-return.sav.gz");
            koboldReturn.CastSpell(4);
            koboldReturn.CastSpell(4);
            foreach (var (tick, hp, rng, text) in new[]
            {
                (542801, 27, 0x9dab428cu, "The Kobold blocks your attack!"),
                (542851, 27, 0xd731f4efu, "You hit the Kobold!"),
                (542901, 24, 0xbb2a2727u, "You miss the Kobold by a league!"),
                (542951, 20, 0xf00a7002u, "You merely bruise the Kobold as it dodges to one side."),
                (543001, 21, 0x4c43effdu, "You hit the Kobold in the head!")
            })
            {
                if (renderScene) _ = koboldReturn.Scene();
                var hit = koboldReturn.Move(8);
                Require(hit.State is { X: 35, Y: 34 } && hit.State.Clock == tick && hit.State.Health == hp &&
                    hit.Message?.StartsWith(text, StringComparison.Ordinal) == true &&
                    ItemStore.Read32(koboldReturn.World.Player.Data, 0x4fca) == rng,
                    $"Level 7 Kobold melee diverged at tick {tick}.");
            }
        }

        var glyphReturn = Load("fresh-viper6-return.sav.gz");
        glyphReturn.Move(5);
        var glyphStep = glyphReturn.Move(6);
        Require(glyphStep.State is { X: 3, Y: 3, Health: 1, Clock: 530551 } &&
            glyphStep.Message == "You trigger a hidden glyph!" &&
            glyphReturn.World.MapObjects[9][4] == 0x80 &&
            ItemStore.Read32(glyphReturn.World.Player.Data, 0x4fca) == 0x89c1c236,
            "Level 6 hidden glyph damage or consumption diverged.");

        var viperReturn = Load("fresh-viper6-return.sav.gz");
        viperReturn.Move(5);
        viperReturn.Move(5);
        foreach (var (tick, hp, rng, response) in new[]
        {
            (530601, 11, 0x587c2f81u, "The Viper poisons you!"),
            (530651, 10, 0x4dc6fd30u, "The Viper bites you!"),
            (530701, 10, 0x42ad2b61u, "The Viper poisons you!")
        })
        {
            var strike = viperReturn.Move(5);
            Require(strike.State is { X: 4, Y: 3 } && strike.State.Clock == tick && strike.State.Health == hp &&
                strike.Message?.EndsWith(response, StringComparison.Ordinal) == true &&
                ItemStore.Read32(viperReturn.World.Player.Data, 0x4fca) == rng,
                $"Level 6 Viper melee diverged at tick {tick}.");
        }

        var koboldFight = Load("fresh-kobold5-return.sav.gz");
        koboldFight.Move(5);
        koboldFight.Move(5);
        var koboldKill = koboldFight.Move(5);
        Require(koboldKill.State is { X: 49, Y: 40, Clock: 530126, Health: 10, Experience: 141 } &&
            koboldKill.Message == "You hit the Kobold!\nThe Kobold is dead!\nThe Rat-Man hits you!" &&
            ItemStore.Read32(koboldFight.World.Player.Data, 0x4fca) == 0xe6eb3cef,
            "Level 5 Kobold kill or Rat-Man response diverged.");

        var ogreFight = Load("fresh-ogre5-return.sav.gz");
        foreach (char direction in "555555333")
        {
            ogreFight.Move((ushort)(direction - '0'));
            _ = ogreFight.Scene();
        }
        foreach (var (tick, hp, rng) in new[]
        {
            (529876, 22, 0x98e34576u), (529926, 22, 0xe87066c0u), (529976, 17, 0x3a3ce918u)
        })
        {
            var blow = ogreFight.Move(5);
            Require(blow.State is { X: 49, Y: 38 } && blow.State.Clock == tick && blow.State.Health == hp &&
                ItemStore.Read32(ogreFight.World.Player.Data, 0x4fca) == rng,
                $"Level 5 Huge Ogre melee diverged at tick {tick}.");
            _ = ogreFight.Scene();
        }

        var snakeFight = Load("fresh-snake4-return.sav.gz");
        foreach (char action in "333334qqqqqqqqqq33")
            snakeFight.Move(action == 'q' ? (ushort)42 : (ushort)(action - '0'));
        // The original accepts consecutive attacks without a scene refresh marking the snake as seen.
        Require(snakeFight.Move(3).State is { Health: 19, Clock: 518076 } &&
            ItemStore.Read32(snakeFight.World.Player.Data, 0x4fca) == 0xa1165520,
            "Level 4 Large Snake first attack diverged.");
        var secondStrike = snakeFight.Move(3);
        Require(secondStrike.State is { Health: 16, Clock: 518126 } &&
            secondStrike.Message?.StartsWith("The Large Snake evades your clumsy blow!", StringComparison.Ordinal) == true &&
            ItemStore.Read32(snakeFight.World.Player.Data, 0x4fca) == 0xf173ccd0,
            "Level 4 Large Snake second attack diverged.");

        var ratFight = Load("fresh-rat-man3.sav.gz");
        foreach (var (tick, hp, rng, text) in new[]
        {
            (511126, 10, 0xe2f82e45u, "The Rat-Man cowers under its shield, barely avoiding your blows."),
            (511176, 10, 0x828e902cu, "You missed the Rat-Man!"),
            (511226, 3, 0x59b20a10u, "You hit the Rat-Man in the leg!")
        })
        {
            var attack = ratFight.Move(3);
            Require(attack.State is { X: 21, Y: 44 } && attack.State.Clock == tick && attack.State.Health == hp &&
                attack.Message?.StartsWith(text, StringComparison.Ordinal) == true &&
                ItemStore.Read32(ratFight.World.Player.Data, 0x4fca) == rng,
                $"Level 3 Rat-Man melee diverged at tick {tick}.");
        }

        var shadeReturn = Load("fresh-shade-return.sav.gz");
        var arrival = shadeReturn.Move(10);
        byte[] arrivalData = shadeReturn.World.Player.Data;
        Require(arrival.Moved && arrival.State is { Level: 3, X: 35, Y: 30, Clock: 509476, Health: 22 } &&
            ItemStore.Read32(arrivalData, 0x4fca) == 0xfd42793c &&
            Convert.ToHexStringLower(SHA256.HashData(arrivalData.AsSpan(0xcf2, 0x3000))) ==
                "366e4aeaa8ec0d450fa2fe6d7af68999966051fb6c1b1f16de178dc4aa49bcc7",
            "Level 3 Cave Bear turn diverged after the return to the shade.");

        var keep = Load("fresh-keep-return.sav.gz");
        foreach (char direction in "555555555555555333333345555555")
            Require(keep.Move((ushort)(direction - '0')).Moved, "Could not approach the keep after returning.");
        foreach (int page in new[] { 13, 10 })
        {
            Require(keep.Move(7).State.Story?.Page == page, $"Missing return reward page {page}.");
            var reward = keep.AdvanceStory();
            Require(reward is { Story: null, X: 28, Y: 23, Ground.Length: 1 } &&
                ItemStore.Word(keep.World.Player.Data, 0x023a) == 0 &&
                (page != 13 || reward.Clock == 506176 && ItemStore.Read32(keep.World.Player.Data, 0x4fca) == 0x9de7828b),
                $"Keep reward {page} did not finish the queued return step.");
            Require(keep.Pickup().State.Ground.Length == 0, "Could not collect the keep reward.");
        }

        var follower2 = Load("fresh-stair-follower2.sav.gz");
        follower2.Move(4);
        var stairPaint = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, follower2.World, 2)?.Operations;
        Require(stairPaint?.Where(op => op.X == 288 && op.Y == 448).Select(op => op.ResourceId)
            .SequenceEqual(new ushort[] { 0x9000, 5, 380, 0x9000, 5, 380 }) == true,
            "Level 2 follower did not repaint the down stair in roster order.");

        var resistance = Load("fresh-return2.sav.gz");
        resistance.CastSpell(21);
        byte[] resisted = resistance.World.Player.Data;
        Require(resistance.Snapshot() is { Health: 3, Clock: 380476 } &&
            BinaryPrimitives.ReadUInt16LittleEndian(resisted.AsSpan(0x4e06)) == 10 &&
            BinaryPrimitives.ReadUInt16LittleEndian(resisted.AsSpan(0x4a24)) == 36 &&
            ItemStore.Read32(resisted, 0x4fca) == 0x4b8192b2 &&
            Convert.ToHexStringLower(SHA256.HashData(resisted.AsSpan(0xcf2, 0x3000))) ==
                "431a598e7043537f686077faff7d79a0fec2e6ea0049db48a838d43e32c2e816",
            "Level 2 lost stacked Resist Acid effects on the return from Level 3.");
        var timers = PlayerExpiryQueue.ReadEpisodeTwo(resisted, new ItemStore(resistance.World, image));
        var restoredResistance = EpisodeTwoApplicationSaveRecovery.CreateCold(image, resistance.EncodeApplicationSave());
        var savedTimers = PlayerExpiryQueue.ReadEpisodeTwo(restoredResistance.Player.Data, new ItemStore(restoredResistance, image));
        Require(timers.Pending.Count == 35 && timers.Current == savedTimers.Current &&
            timers.Pending.SequenceEqual(savedTimers.Pending), "Level 2 resistance timers changed on reload.");

        var levelTwo = Load("fresh-return2.sav.gz");
        levelTwo.CastSpell(4);
        byte[] townApproach = levelTwo.World.Player.Data;
        Require(levelTwo.Snapshot() is { X: 8, Y: 5, Health: 3, Clock: 380476 } &&
            ItemStore.Read32(townApproach, 0x4fca) == 0x88b5529e &&
            Convert.ToHexStringLower(SHA256.HashData(townApproach.AsSpan(0xcf2, 0x3000))) ==
                "36474c5f2cb673a46cf83d5f38d2aa6cf63c441eedadadca5c1f962daf0113ab",
            "Level 2 Phase Door into a room diverged after reloading the return from Level 3.");

        var stairs = Load("returned-west-4.sav.gz");
        void RoundTrip(ushort action, ushort level, short x, short y, uint tick, uint random, string map)
        {
            var result = stairs.Move(action);
            Require(result.Moved && result.State.Level == level && result.State.X == x && result.State.Y == y &&
                result.State.Clock == tick && result.State.Health == 6 &&
                ItemStore.Read32(stairs.World.Player.Data, 0x4fca) == random &&
                Convert.ToHexStringLower(SHA256.HashData(stairs.World.Player.Data.AsSpan(0xcf2, 0x3000))) == map,
                $"Level {level} return differs at {tick}: {result.State.X},{result.State.Y} HP {result.State.Health}, RNG {ItemStore.Read32(stairs.World.Player.Data, 0x4fca):x}.");
            _ = stairs.Scene();
            stairs = new EpisodeTwoStartSession(image,
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, stairs.EncodeApplicationSave()), false, false);
        }
        RoundTrip(9, 3, 21, 17, 5676, 0xeeb0b35e, "f409cc4052d798cd39d2e8742fd899b6c24830667e8a112eaffe90d3b834364e");
        var revisit = new EpisodeTwoStartSession(image,
            EpisodeTwoApplicationSaveRecovery.CreateCold(image, stairs.EncodeApplicationSave()), false, false);
        foreach (var (action, steps) in new[] { (6, 1), (4, 1), (3, 7), (4, 5), (6, 5), (7, 5), (6, 11), (7, 1), (9, 1), (10, 1) })
        {
            for (int step = 0; step < steps; step++)
                Require(revisit.Move((ushort)action).Moved, $"West trapdoor revisit stopped at action {action}, step {step}.");
            if (action is 9 or 10)
                revisit = new EpisodeTwoStartSession(image,
                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, revisit.EncodeApplicationSave()), false, false);
        }
        var secondFall = revisit.Move(7);
        var data = revisit.World.Player.Data;
        Require(secondFall.Moved && secondFall.Message == "You fall through a trap door!" &&
            secondFall.State is { Level: 4, X: 30, Y: 11, Health: 8, Clock: 6651 } && ItemStore.Read32(data, 0x4fca) == 0x7027e1d0 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0xcf2, 0x3000))) ==
                "ff364a519e0351f8f24f060ba157d655b06c6860ff15a72894196015ec7a10bd",
            $"West trapdoor revisit differs at {secondFall.State.Clock}, {secondFall.State.X},{secondFall.State.Y} HP {secondFall.State.Health}, RNG {ItemStore.Read32(data, 0x4fca):x}.");
        _ = revisit.Scene();
        RoundTrip(10, 4, 30, 12, 5701, 0x41c9e649, "208a74d8f569c58a26ad8d04ae3ac84111d650d4933f71217ec25b67c6aa2bc4");
        void VerifySnakeFight(string name, (short Y, short Health, uint Clock, uint Random)[] turns)
        {
            var fight = Load(name);
            foreach (var turn in turns)
            {
                var state = fight.Move(1).State;
                if (turn.Clock == 5676)
                    fight = new EpisodeTwoStartSession(image,
                        EpisodeTwoApplicationSaveRecovery.CreateCold(image, fight.EncodeApplicationSave()), false, false);
                Require(state.Y == turn.Y && state.Health == turn.Health && state.Clock == turn.Clock &&
                    ItemStore.Read32(fight.World.Player.Data, 0x4fca) == turn.Random,
                    $"{name} differs from CASTLE2 at {turn.Clock}: {state.Y}, {state.Health}, {state.Clock}, {ItemStore.Read32(fight.World.Player.Data, 0x4fca):x}.");
            }
            Require(fight.Snapshot().DeathReason == "Killed by a Large Snake", "Lost Level 4 death attribution.");
        }
        VerifySnakeFight("returned-west-4.sav.gz",
            [(11, 6, 5676, 0x39008b10), (10, 1, 5701, 0xcff96847), (9, 1, 5726, 0xb1ba7768), (8, -4, 5751, 0xd5a81d76)]);
        VerifySnakeFight("returned-northwest-4.sav.gz",
            [(16, 10, 5676, 0x322112b7), (15, 10, 5701, 0xb8d5671d), (15, -2, 5751, 0x950d4a2b)]);
        foreach (ushort direction in new ushort[] { 7, 8 })
        {
            var fall = Load("returned-landing3.sav.gz");
            var result = fall.Move(direction);
            Require(result.Moved && result.Message == "You fall through a trap door!\nThe Large Snake bites you!" &&
                fall.Snapshot() is { Level: 4, X: 15, Y: 52, Clock: 5651, Health: 7 },
                $"Level 3 trapdoor {direction}: {result.Message}, {result.State.Level} ({result.State.X},{result.State.Y}) {result.State.Clock} HP {result.State.Health}");
            _ = fall.Scene();
            var landing = EpisodeTwoApplicationSaveRecovery.CreateCold(image, fall.EncodeApplicationSave());
            Require(ItemStore.Read32(landing.Player.Data, 0x4fca) == 0xb287c717 &&
                Convert.ToHexStringLower(SHA256.HashData(landing.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "a3794307afeefbffaf265dae9fb8817d5cfe27b9a2efdd08e233f52f7187cca8",
                "Level 4 changed across the trapdoor restart.");
        }
        var bear = Load("returned-landing3.sav.gz", new DateTime(2026, 12, 18, 7, 21, 15));
        Require(bear.Move(7).Moved && bear.Snapshot() is { Level: 4, X: 13, Y: 17, Clock: 5651, Health: 9 } &&
            ItemStore.Read32(bear.World.Player.Data, 0x4fca) == 0x034b541f &&
            bear.World.Player.Items.Values.Any(actor => actor.Length == 42 && actor[1] == 23 &&
                actor[10] == 14 && ItemStore.Read32(actor, 14) == 5651),
            "The inactive Cave Bear did not advance its clock after the fall.");
        var blocked = Load("returned-landing3.sav.gz");
        Require(!blocked.Move(1).Moved && blocked.Snapshot() is { X: 11, Y: 40, Clock: 5601 } &&
            ItemStore.Word(blocked.World.Player.Data, 0x023a) == 0, "Blocked move left the keep direction queued.");
        var east = Load("returned-landing3.sav.gz");
        Require(east.Move(3).Moved && east.Snapshot() is { X: 12, Y: 40, Clock: 5626 } &&
            ItemStore.Word(east.World.Player.Data, 0x023a) == 0 &&
            Convert.ToHexStringLower(SHA256.HashData(east.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "313beae38e02a1fa7ad65c148bea1cbfe4843db5c22d863f8805c694d1f4fe7b", "The keep direction blocked exploration on Level 3.");
        var thief = Load("returned-thief3.sav.gz");
        Require(thief.Move(1) is { Moved: true, Message: "You feel a tug on your purse" } &&
            thief.Snapshot() is { X: 13, Y: 18, Clock: 5651, Health: 11 } &&
            ItemStore.Read32(thief.World.Player.Data, 0x4fca) == 0x7e11d044 &&
            Convert.ToHexStringLower(SHA256.HashData(thief.World.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "2ea0842e15d5f690e0d306d8a6e1e825214e84a6ba2e09f2a30d81bdb305496d" &&
            ItemStore.Word(thief.World.Player.Data, 0x023a) == 0, "The south step did not follow the north move.");
        var session = Load("returned-stair2.sav.gz");
        Require(session.Move(10).Moved && session.Snapshot() is { Level: 3, X: 29, Y: 32, Clock: 5601 },
            "Seventh descent differs from CASTLE2 at the Level 3 stairs.");
        _ = session.Scene();
        var reload = EpisodeTwoApplicationSaveRecovery.CreateCold(image, session.EncodeApplicationSave());
        foreach (var state in new[] { session.World, reload })
            Require(ItemStore.Read32(state.Player.Data, 0x4fca) == 0xb9704b0e &&
                Convert.ToHexStringLower(SHA256.HashData(state.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "969a5c3e997812e5392fe7d046939051442a27d5255150fdb4ef24a6bf41fef9",
                "Repeated descent changed the Level 3 map or random state.");
        var returned = new EpisodeTwoStartSession(image, reload, false, false);
        Require(returned.Move(9).Moved && returned.Snapshot() is { Level: 2, X: 9, Y: 15, Clock: 5651 },
            "Cached ascent did not return to the Level 2 landing.");
        _ = returned.Scene();
        var restored = EpisodeTwoApplicationSaveRecovery.CreateCold(image, returned.EncodeApplicationSave());
        foreach (var state in new[] { returned.World, restored })
            Require(ItemStore.Read32(state.Player.Data, 0x4fca) == 0xb9704b0e &&
                Convert.ToHexStringLower(SHA256.HashData(state.Player.Data.AsSpan(0xcf2, 0x3000))) ==
                "cd954358cfe405eb57a3212a73c459c2a0b5c6b1554324d33152a765c05c0f55",
                "Cached ascent changed the Level 2 map or random state.");
        Require(ItemStore.Word(restored.Player.Data, 0x023a) == 0, "The return step was still queued after restart.");
        var again = new EpisodeTwoStartSession(image, restored, false, false);
        Require(again.Move(1).Moved && again.Move(10).Moved && again.Snapshot() is { Level: 3, X: 29, Y: 32, Clock: 5701 },
            "Downstairs did not restore the original Level 3.");
        _ = EpisodeTwoApplicationSaveRecovery.CreateCold(image, again.EncodeApplicationSave());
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

    static void RunLevelOneReturnFixture(NeImage image, EpisodeTwoStartSession levelOne, JsonElement stairRoute)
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
        VerifyReturnedKeep();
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

        void VerifyReturnedKeep()
        {
            var gateReturn = new EpisodeTwoStartSession(image, CopyWorld(branch.World), false, false);
            const string approach = "5555555555444443345555555";
            foreach (char direction in approach)
                Require(gateReturn.Move((ushort)(direction - '0')).Moved, "Return to the keep was blocked.");
            Require(gateReturn.Move(7).State.Story?.Page == 2 && gateReturn.AdvanceStory().Story?.Page == 3 &&
                    gateReturn.AdvanceStory().Story is null, "Returned southern gate did not open the introduction.");
            var gateReload = new EpisodeTwoStartSession(image,
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, gateReturn.EncodeApplicationSave()), false, false);
            Require(gateReload.Move(1).Message == "The gate is closed" && gateReload.Move(4).Moved,
                "Returned northern gate did not survive reload.");

            var uninterrupted = new EpisodeTwoStartSession(image, CopyWorld(gateReload.World), false, false);
            var onGate = new EpisodeTwoStartSession(image, CopyWorld(gateReturn.World), false, false);
            ItemStore.Put32(onGate.World.Player.Data, 0x4000, 1);
            Require(onGate.Move(1).State.Story?.Page == 13 && onGate.AdvanceStory().Story is null,
                "Missing reward between returned gates.");
            ItemStore.Put32(onGate.World.Player.Data, 0x4000, 0);
            _ = onGate.Scene();
            onGate = new EpisodeTwoStartSession(image,
                EpisodeTwoApplicationSaveRecovery.CreateCold(image, onGate.EncodeApplicationSave()), false, false);
            Require(onGate.Move(5).State.Ground.Length == 1 && onGate.Pickup().State.Ground.Length == 0 &&
                    onGate.Move(1).Message == "The gate is closed", "Reward replaced the returned gate.");

            foreach (int descriptor in new[] { 0x4000, 0x3f28 })
            {
                ItemStore.Put32(uninterrupted.World.Player.Data, descriptor, 1);
                uninterrupted.Move(7);
                uninterrupted.AdvanceStory();
                ItemStore.Put32(uninterrupted.World.Player.Data, descriptor, 0);
                uninterrupted.Move(3);
                uninterrupted.Pickup();
                ItemStore.Put32(gateReload.World.Player.Data, descriptor, 1);
                Require(gateReload.Move(7).State.Story?.Page == (descriptor == 0x4000 ? 13 : 10) &&
                        gateReload.AdvanceStory().Story is null, "Missing reward on return to town.");
                ItemStore.Put32(gateReload.World.Player.Data, descriptor, 0);
                _ = gateReload.Scene();
                gateReload = new EpisodeTwoStartSession(image,
                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, gateReload.EncodeApplicationSave()), false, false);
                Require(gateReload.Move(3).State.Ground.Length == 1 && gateReload.Pickup().State.Ground.Length == 0,
                    "Returned town reward could not be collected.");
                gateReload = new EpisodeTwoStartSession(image,
                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, gateReload.EncodeApplicationSave()), false, false);
            }
            _ = EpisodeTwoApplicationSaveRecovery.CreateCold(image, uninterrupted.EncodeApplicationSave());
            Require(ItemStore.Word(gateReload.World.Player.Data, 0x4a66) == 0, "Town reload retained a freed handle.");
            Require(gateReload.Snapshot().Bag.Length == 2, "Returned town lost a keep reward.");
            foreach (var session in new[] { uninterrupted, gateReload })
            {
                foreach (char direction in approach.Reverse())
                    Require(session.Move((ushort)((direction - '1' + 4) % 8 + 1)).Moved,
                        "Walk back from the keep was blocked.");
                Require(session.Snapshot().Level == 1 && session.Snapshot().Bag.Length == 2,
                    "Dungeon re-entry lost the keep rewards.");
                _ = session.Scene();
                var resumed = new EpisodeTwoStartSession(image,
                    EpisodeTwoApplicationSaveRecovery.CreateCold(image, session.EncodeApplicationSave()), false, false);
                if (session == gateReload)
                {
                    var corridor = new EpisodeTwoStartSession(image, CopyWorld(resumed.World), false, false);
                    foreach (JsonElement step in stairRoute.EnumerateArray())
                    {
                        Require(corridor.Move(step.GetProperty("action").GetUInt16()).Moved, "Blocked on the repeated Level 1 route.");
                        byte[] position = Convert.FromHexString(step.GetProperty("state").GetProperty("focusAndHistory").GetString()!);
                        Require(corridor.World.Player.Data.AsSpan(0x4e22, 4).SequenceEqual(position),
                            "Repeated Level 1 position differs from the original route.");
                        if (corridor.Snapshot() is { X: 51, Y: 30 })
                            corridor = new EpisodeTwoStartSession(image,
                                EpisodeTwoApplicationSaveRecovery.CreateCold(image, corridor.EncodeApplicationSave()), false, false);
                    }
                    Require(corridor.Snapshot() is { Level: 1, X: 12, Y: 1, Bag.Length: 2 }, "Missed the lower stairs.");
                    corridor.World.Player.Data[0x4e22] = 0; // The lower connector is an event, never ordinary floor.
                    try
                    {
                        corridor.EncodeApplicationSave();
                        throw new InvalidOperationException("Saved a player standing inside the lower connector.");
                    }
                    catch (InvalidDataException ex) when (ex.Message == "Invalid repeated Level 1 layout or player position.") { }
                    corridor.World.Player.Data[0x4e22] = 1;
                    Require(corridor.Move(1).Moved && corridor.Snapshot() is { Level: 2, X: 12, Y: 24, Bag.Length: 2 },
                        "Repeated descent failed to reach Level 2 with both rewards.");
                    _ = corridor.Scene();
                    var dungeon = new EpisodeTwoStartSession(image,
                        EpisodeTwoApplicationSaveRecovery.CreateCold(image, corridor.EncodeApplicationSave()), false, false);
                    Require(dungeon.Move(1) is { Moved: true, Message: "You feel a chill run down your spine as you pass under the archway!" } && dungeon.Snapshot() is { Level: 2, X: 12, Y: 23, Bag.Length: 2 },
                        "Could not leave the Level 2 entrance after restart.");
                }
                Require(resumed.Move(1).Moved && resumed.Snapshot().Y == 38 && resumed.Snapshot().Bag.Length == 2,
                    "Could not leave the stairs with the keep rewards after restart.");
                Require(resumed.Move(5).Moved && resumed.Snapshot().Level == 0 && resumed.Snapshot().Bag.Length == 2,
                    "Could not return to town with the keep rewards.");
            }
        }

        VerifyReturnedKeep();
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
        VerifyReturnedKeep();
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
        VerifyReturnedKeep();
        RecoveredSceneGraphics fourthReturnedScene = branch.Scene();
        Require(fourthReturnedScene.Scene.Width == 48 && fourthReturnedScene.Scene.Height == 48 &&
                fourthReturnedScene.Scene.Cells.Count == 48 * 48 && fourthReturnedScene.Operations.Count == 1341 &&
                fourthReturnedScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == 0x143 &&
                    draw.X == 20 * 32 && draw.Y == 0),
            "Episode Two fourth returned level-zero scene differs from its native painter or live player overlay.");

        JsonElement fifthDescent = root.GetProperty("fifthDescent");
        JsonElement fifthDescentStep = fifthDescent.GetProperty("step");
        Require(fifthDescent.GetProperty("resultSha256").GetString() == LevelOneFifthDescentResultHash &&
                fifthDescentStep.GetProperty("action").GetUInt16() == 1 && fifthDescentStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two fifth descent fixture identity or route changed.");
        Require(branch.Move(1).Moved, "C2 fifth descent differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(fifthDescentStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 fifth descent changed native {name}.");
        }
        byte[] fifthDescentMap = Convert.FromHexString(fifthDescent.GetProperty("map").GetString()!);
        byte[] fifthDescentData = Convert.FromHexString(fifthDescent.GetProperty("dataSegment").GetString()!);
        Require(fifthDescentData.Length == 0x10000 && fifthDescentMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(fifthDescentMap)) == fifthDescentStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(fifthDescentMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(fifthDescentData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 1 && branch.Snapshot().X == 51 && branch.Snapshot().Y == 39 &&
                branch.World.MapObjects.Count == 175 && branch.World.ObjectHandles.Count == 175,
            "Episode Two fifth descent differs from the native level-one map or player state.");
        RequireAllocations(fifthDescent.GetProperty("allocations"), "fifth-descent");

        JsonElement fifthReturn = root.GetProperty("fifthReturn");
        JsonElement fifthReturnStep = fifthReturn.GetProperty("step");
        Require(fifthReturn.GetProperty("resultSha256").GetString() == LevelOneFifthReturnResultHash &&
                fifthReturnStep.GetProperty("action").GetUInt16() == 5 && fifthReturnStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two fifth return fixture identity or route changed.");
        Require(branch.Move(5).Moved, "C2 fifth level-one return differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(fifthReturnStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 fifth return changed native {name}.");
        }
        byte[] fifthReturnMap = Convert.FromHexString(fifthReturn.GetProperty("map").GetString()!);
        byte[] fifthReturnData = Convert.FromHexString(fifthReturn.GetProperty("dataSegment").GetString()!);
        Require(fifthReturnData.Length == 0x10000 && fifthReturnMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(fifthReturnMap)) == fifthReturnStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(fifthReturnMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(fifthReturnData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 208 && branch.World.ObjectHandles.Count == 208,
            "Episode Two fifth return differs from the native level-zero map or player state.");
        RequireAllocations(fifthReturn.GetProperty("allocations"), "fifth-return");
        VerifyReturnedKeep();

        JsonElement sixthDescent = root.GetProperty("sixthDescent");
        JsonElement sixthDescentStep = sixthDescent.GetProperty("step");
        Require(sixthDescent.GetProperty("resultSha256").GetString() == LevelOneSixthDescentResultHash &&
                sixthDescentStep.GetProperty("action").GetUInt16() == 1 && sixthDescentStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two sixth descent fixture identity or route changed.");
        Require(branch.Move(1).Moved, "C2 sixth descent differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(sixthDescentStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 sixth descent changed native {name}.");
        }
        byte[] sixthDescentMap = Convert.FromHexString(sixthDescent.GetProperty("map").GetString()!);
        byte[] sixthDescentData = Convert.FromHexString(sixthDescent.GetProperty("dataSegment").GetString()!);
        Require(sixthDescentData.Length == 0x10000 && sixthDescentMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(sixthDescentMap)) == sixthDescentStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(sixthDescentMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(sixthDescentData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 1 && branch.Snapshot().X == 51 && branch.Snapshot().Y == 39 &&
                branch.World.MapObjects.Count == 210 && branch.World.ObjectHandles.Count == 210,
            "Episode Two sixth descent differs from the native level-one map or player state.");
        RequireAllocations(sixthDescent.GetProperty("allocations"), "sixth-descent");

        JsonElement sixthReturn = root.GetProperty("sixthReturn");
        JsonElement sixthReturnStep = sixthReturn.GetProperty("step");
        Require(sixthReturn.GetProperty("resultSha256").GetString() == LevelOneSixthReturnResultHash &&
                sixthReturnStep.GetProperty("action").GetUInt16() == 5 && sixthReturnStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two sixth return fixture identity or route changed.");
        Require(branch.Move(5).Moved, "C2 sixth level-one return differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(sixthReturnStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 sixth return changed native {name}.");
        }
        byte[] sixthReturnMap = Convert.FromHexString(sixthReturn.GetProperty("map").GetString()!);
        byte[] sixthReturnData = Convert.FromHexString(sixthReturn.GetProperty("dataSegment").GetString()!);
        Require(sixthReturnData.Length == 0x10000 && sixthReturnMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(sixthReturnMap)) == sixthReturnStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(sixthReturnMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(sixthReturnData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 243 && branch.World.ObjectHandles.Count == 243,
            "Episode Two sixth return differs from the native level-zero map or player state.");
        RequireAllocations(sixthReturn.GetProperty("allocations"), "sixth-return");
        VerifyReturnedKeep();

        JsonElement seventhDescent = root.GetProperty("seventhDescent");
        JsonElement seventhDescentStep = seventhDescent.GetProperty("step");
        Require(seventhDescent.GetProperty("resultSha256").GetString() == LevelOneSeventhDescentResultHash &&
                seventhDescentStep.GetProperty("action").GetUInt16() == 1 && seventhDescentStep.GetProperty("nativeReturn").GetByte() == 1,
            "Episode Two seventh descent fixture identity or route changed.");
        Require(branch.Move(1).Moved, "C2 seventh descent differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(seventhDescentStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 seventh descent changed native {name}.");
        }
        byte[] seventhDescentMap = Convert.FromHexString(seventhDescent.GetProperty("map").GetString()!);
        byte[] seventhDescentData = Convert.FromHexString(seventhDescent.GetProperty("dataSegment").GetString()!);
        Require(seventhDescentData.Length == 0x10000 && seventhDescentMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(seventhDescentMap)) == seventhDescentStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(seventhDescentMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(seventhDescentData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 1 && branch.Snapshot().X == 51 && branch.Snapshot().Y == 39 &&
                branch.World.MapObjects.Count == 245 && branch.World.ObjectHandles.Count == 245,
            "Episode Two seventh descent differs from the native level-one map or player state.");
        RequireAllocations(seventhDescent.GetProperty("allocations"), "seventh-descent");
        JsonElement seventhReturn = root.GetProperty("seventhReturn");
        JsonElement seventhReturnStep = seventhReturn.GetProperty("step");
        Require(seventhReturn.GetProperty("resultSha256").GetString() == LevelOneSeventhReturnResultHash &&
                seventhReturnStep.GetProperty("action").GetUInt16() == 5 && seventhReturnStep.GetProperty("nativeReturn").GetByte() == 1 &&
                seventhReturn.GetProperty("allocations").GetArrayLength() == 263 &&
                seventhReturnStep.GetProperty("mapSha256").GetString() == "5f4fb0b4a6a701668ea12b8a8a3b1c4e557c5eb5bdffff3c28d6d3ff89b4ce89",
            "Episode Two seventh return native fixture identity or allocation table changed.");
        Require(branch.Move(5).Moved, "C2 seventh level-one return differs from native.");
        foreach ((string name, int offset, int length) in repeatRanges)
        {
            byte[] native = Convert.FromHexString(seventhReturnStep.GetProperty("state").GetProperty(name).GetString()!);
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(branch.World.Player.Data.AsSpan(offset, length).SequenceEqual(native),
                    $"C2 seventh return changed native {name}.");
        }
        byte[] seventhReturnMap = Convert.FromHexString(seventhReturn.GetProperty("map").GetString()!);
        byte[] seventhReturnData = Convert.FromHexString(seventhReturn.GetProperty("dataSegment").GetString()!);
        Require(seventhReturnData.Length == 0x10000 && seventhReturnMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(seventhReturnMap)) == seventhReturnStep.GetProperty("mapSha256").GetString() &&
                branch.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(seventhReturnMap) &&
                branch.World.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(seventhReturnData.AsSpan(0x4A66, 512)) &&
                branch.Snapshot().Level == 0 && branch.Snapshot().X == 20 && branch.Snapshot().Y == 0 &&
                branch.World.MapObjects.Count == 255 && branch.World.ObjectHandles.Count == 255,
            "Episode Two seventh return differs from the native level-zero map or player state.");
        var exhaustedScene = branch.Scene();
        Require(exhaustedScene.Scene.Objects.Count == 11 && exhaustedScene.Scene.Cells[20].ObjectIndex == 0 &&
                exhaustedScene.Operations.SequenceEqual(returnedScene.Operations),
            "Seventh return changed town paint or restored an exhausted object slot.");
        int seventhReturnStair = 0x0CF2 + 20 * 3;
        Require(branch.World.Player.Data[seventhReturnStair] == 0x8C && branch.World.Player.Data[seventhReturnStair + 1] == 7 &&
                branch.World.Player.Data[seventhReturnStair + 2] == 0 &&
                !EpisodeTwoLevelTransitionRecovery.IsReturnedLevelZeroDescentStep(branch.World, 1),
            "Episode Two attempted to enable a native stair whose object index is zero after the 255-object limit.");
        Require(!EpisodeTwoPlayerMovementRules.IsKeepGate(branch.World.Player.Data, new(27, 22)) &&
                !EpisodeTwoPlayerMovementRules.IsKeepGate(branch.World.Player.Data, new(27, 23)),
            "The exhausted town object table cannot supply keep gates.");
        RequireAllocations(seventhReturn.GetProperty("allocations"), "seventh-return");
        Console.WriteLine("PASS Episode II stair returns: seven descents and seven returns match managed replay, including the native 255-object limit.");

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
                    $"C2 {routeName} allocation {handle:x4} differs from native ({Convert.ToHexStringLower(record)} != {expected.GetProperty("hex").GetString()}).");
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
        byte[] beforeUnsupportedStairs = managed.World.Player.Data.ToArray();
        foreach ((ushort action, string message) in new (ushort, string)[]
                 { (9, "No stairs up here"), (10, "No stairs down here") })
        {
            EpisodeTwoMoveResult result = managed.Move(action);
            Require(!result.Moved && result.Message == message &&
                    managed.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedStairs),
                $"C2 level-two action {action} did not match the native non-stair response without changing the world.");
        }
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

        RunWandApproachFixture(image);
        RunLevelTwoMovementFixture(image, managed);
    }

    static void RunLevelTwoQueuedExpiryMovementFixture(NeImage image, EpisodeTwoStartSession source)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-two-queued-expiry-movement-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) ==
                "e228c50979f319e731ec58e233bbb1f1d5d559e51751bb35c2cbef48b14fba9f",
            "C2 level-two queued-expiry movement fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement, trace = root.GetProperty("case");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("callbackFixtureSha256").GetString() ==
                    "e1782116d1dde7b66f50af9ad7416d208c2c71e7197f40f4d97fcf8aa62bb89f" &&
                trace.GetProperty("resultSha256").GetString() ==
                    "a7e30591e1ae2604af4af13946d126c8ef5753b603da81f92a3af7af88191eca" &&
                trace.GetProperty("order").EnumerateArray().Select(value => value.GetString())
                    .SequenceEqual(new[] { "actor", "actor", "actor", "expiry" }) &&
                trace.GetProperty("actorPositions").EnumerateArray().All(position =>
                    position[0].GetByte() == 12 && position[1].GetByte() == 24),
            "C2 level-two queued-expiry native ordering or actor position changed.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] code = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"C2 queued-expiry movement instruction slice {slice.Name} changed.");
        }

        JsonElement before = trace.GetProperty("before");
        var nativeRecords = before.GetProperty("allocations").EnumerateArray().ToDictionary(
            record => record.GetProperty("handle").GetUInt16(),
            record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
        RecoveredEpisodeTwoStartWorld queued = CopyWorld(source.World);
        HashSet<ushort> objectHandles = queued.ObjectHandles.Values.ToHashSet();
        queued = queued with
        {
            Player = queued.Player with
            {
                Data = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!),
                Items = nativeRecords.Where(pair => !objectHandles.Contains(pair.Key))
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
            },
            MapObjects = queued.ObjectHandles.ToDictionary(pair => pair.Key,
                pair => nativeRecords[pair.Value].ToArray())
        };
        CompareQueuedExpiryMovementData(queued.Player.Data, trace.GetProperty("before"), "movement input");
        using (IncrementalHash setupDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(queued, image, trace.GetProperty("before").GetProperty("allocations"), setupDigest);

        var session = new EpisodeTwoStartSession(image, queued);
        EpisodeTwoMoveResult result = session.Move(1);
        CompareQueuedExpiryMovementData(session.World.Player.Data, trace.GetProperty("after"), "movement result");
        Require(result.Moved &&
                result.State.X == 12 && result.State.Y == 23 &&
                result.Message == "You feel a chill run down your spine as you pass under the archway!\n" +
                    EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
            "Managed C2 archway movement, actor-before-expiry state or message order differs from native.");
        using (IncrementalHash finalDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, trace.GetProperty("after").GetProperty("allocations"), finalDigest);
        Console.WriteLine("PASS Episode Two level-two archway: pre-move actor/expiry order, gameplay data and all retained records match native.");
    }

    static void CompareQueuedExpiryMovementData(ReadOnlySpan<byte> actual, JsonElement expected, string stage)
    {
        byte[] native = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Require(native.Length == 0x10000, $"Native C2 queued-expiry {stage} data segment is truncated.");
        foreach ((string name, int offset, int length) in Ranges.Concat(CalendarEffectRanges)
                     .Append(("map", 0x0CF2, 0x3000)).Append(("currentEffect", 0x4F1E, 10))
                     .Append(("pendingEffects", 0x4DEC, 2)).Append(("runeFlags", 0x0410, 2))
                     .Append(("runeTransition", 0x023E, 2)))
            Require(actual.Slice(offset, length).SequenceEqual(native.AsSpan(offset, length)),
                $"C2 queued-expiry {stage} changed native {name}.");
    }

    static void RunWandApproachFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-wand-approach-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("entryResultSha256").GetString() == LevelTwoEntryResultHash &&
                root.GetProperty("resultSha256").GetString() == WandApproachResultHash &&
                root.GetProperty("pickup").GetProperty("resultSha256").GetString() == WandPickupResultHash &&
                root.GetProperty("ratManPursuit").GetProperty("resultSha256").GetString() == RatManPursuitResultHash &&
                root.GetProperty("ratManPursuitContinuation").GetProperty("resultSha256").GetString() == RatManPursuitContinuationResultHash &&
                root.GetProperty("steps").GetArrayLength() == 8,
            "C2 native Wand approach fixture identity or route changed.");

        var session = CreateFreshWandApproachSession(image);
        JsonElement steps = root.GetProperty("steps");
        JsonElement pursuit = root.GetProperty("ratManPursuit");
        var pursuitSession = CreateFreshWandApproachSession(image);
        for (int i = 0; i < 6; i++) Require(pursuitSession.Move(steps[i].GetProperty("action").GetUInt16()).Moved,
            "C2 Rat-Man pursuit fixture setup left the captured approach.");
        byte[] pursuitData = pursuitSession.World.Player.Data;
        JsonElement pursuitSource = steps[5];
        using (var pursuitSourceDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareState(pursuitData, pursuitSource.GetProperty("state"), pursuitSourceDigest);
        byte[] pursuitSourceMap = Convert.FromHexString(pursuitSource.GetProperty("map").GetString()!);
        Require(pursuitData.AsSpan(0x0CF2, 0x3000).SequenceEqual(pursuitSourceMap) &&
                Convert.ToHexStringLower(SHA256.HashData(pursuitSourceMap)) == pursuitSource.GetProperty("mapSha256").GetString(),
            "C2 Rat-Man pursuit source map differs from its native route fixture.");
        using (var pursuitSourceDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(pursuitSession.World, image, pursuitSource.GetProperty("allocations"), pursuitSourceDigest);
        Require(pursuit.GetProperty("sourceDataSha256").GetString() == "31ca58fe40c66313a19a780f244a9244ed68a7f212a107677c135a88f6f0cc5d",
            "C2 Rat-Man pursuit native seed source hash changed.");
        BinaryPrimitives.WriteUInt32LittleEndian(pursuitData.AsSpan(0x4FCA), pursuit.GetProperty("seed").GetUInt32());
        BinaryPrimitives.WriteUInt32LittleEndian(pursuitData.AsSpan(0x4FCA), pursuit.GetProperty("seed").GetUInt32() ^ 1);
        byte[] wrongSeedState = pursuitData.ToArray();
        Dictionary<ushort, byte[]> wrongSeedRecords = new ItemStore(pursuitSession.World, image).Records
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        try
        {
            pursuitSession.Move(pursuit.GetProperty("action").GetUInt16());
            throw new InvalidDataException("C2 Rat-Man accepted an uncaptured pursuit seed.");
        }
        catch (NotSupportedException) { }
        Require(pursuitData.AsSpan().SequenceEqual(wrongSeedState), "C2 Rat-Man pursuit refusal changed player data.");
        IReadOnlyDictionary<ushort, byte[]> refusedRecords = new ItemStore(pursuitSession.World, image).Records;
        Require(refusedRecords.Count == wrongSeedRecords.Count && wrongSeedRecords.All(pair =>
                    refusedRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
            "C2 Rat-Man pursuit refusal changed heap records.");
        BinaryPrimitives.WriteUInt32LittleEndian(pursuitData.AsSpan(0x4FCA), pursuit.GetProperty("seed").GetUInt32());
        EpisodeTwoMoveResult pursuitResult = pursuitSession.Move(pursuit.GetProperty("action").GetUInt16());
        pursuitData = pursuitSession.World.Player.Data;
        JsonElement pursuitPosition = pursuit.GetProperty("position");
        Require(pursuitResult.Moved && pursuitResult.State.X == pursuitPosition[0].GetByte() &&
                pursuitResult.State.Y == pursuitPosition[1].GetByte() && pursuitResult.Message is null,
            "C2 Rat-Man pursuit result differs from native position or messages.");
        byte[] pursuitNativeData = Convert.FromHexString(pursuit.GetProperty("dataSegment").GetString()!);
        Require(pursuitNativeData.Length == 0x10000 &&
                pursuitData.AsSpan(0x4FCA, 4).SequenceEqual(pursuitNativeData.AsSpan(0x4FCA, 4)) &&
                pursuitData.AsSpan(0x0CF2, 0x3000).SequenceEqual(Convert.FromHexString(pursuit.GetProperty("map").GetString()!)) &&
                Convert.ToHexStringLower(SHA256.HashData(pursuitData.AsSpan(0x0CF2, 0x3000))) == pursuit.GetProperty("mapSha256").GetString(),
            "C2 Rat-Man pursuit RNG or map differs from native.");
        foreach ((string name, int offset, int length) in CalendarEffectRanges.Select(range =>
                     range.Name == "levelOneSpawnLimit" ? ("levelTwoSpawnLimit", 0x3D98 + 2 * 0x24, 2) : range))
            Require(pursuitData.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(pursuit.GetProperty("calendarEffects").GetProperty(name).GetString()!)),
                $"C2 Rat-Man pursuit differs from native calendar state {name}.");
        using (var pursuitDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareState(pursuitData, pursuit.GetProperty("state"), pursuitDigest);
        using (var pursuitDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(pursuitSession.World, image, pursuit.GetProperty("allocations"), pursuitDigest);

        JsonElement continuation = root.GetProperty("ratManPursuitContinuation");
        JsonElement continuationSteps = continuation.GetProperty("steps");
        Require(continuation.GetProperty("sourceDataSha256").GetString() == pursuit.GetProperty("dataSegmentSha256").GetString() &&
                continuationSteps.GetArrayLength() == 4,
            "C2 Rat-Man pursuit continuation fixture source or length changed.");
        for (int i = 0; i < continuationSteps.GetArrayLength(); i++)
        {
            JsonElement expected = continuationSteps[i];
            byte[] data = pursuitSession.World.Player.Data;
            if (i == 0)
            {
                byte[] list = pursuitSession.World.Player.Items[BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4FD2))];
                byte[] rat = pursuitSession.World.Player.Items[BinaryPrimitives.ReadUInt16LittleEndian(list.AsSpan(6))];
                rat[24] ^= 1;
                byte[] refusedData = data.ToArray();
                byte[] refusedRat = rat.ToArray();
                try
                {
                    pursuitSession.Move(expected.GetProperty("action").GetUInt16());
                    throw new InvalidDataException("C2 Rat-Man continuation accepted an uncaptured target state.");
                }
                catch (NotSupportedException) { }
                Require(data.AsSpan().SequenceEqual(refusedData) && rat.AsSpan().SequenceEqual(refusedRat),
                    "C2 Rat-Man continuation refusal changed native source records.");
                rat[24] ^= 1;
            }
            EpisodeTwoMoveResult result = pursuitSession.Move(expected.GetProperty("action").GetUInt16());
            data = pursuitSession.World.Player.Data;
            JsonElement position = expected.GetProperty("position");
            Require(result.Moved && result.Message is null && result.State.X == position[0].GetByte() && result.State.Y == position[1].GetByte(),
                $"C2 Rat-Man pursuit continuation action {i} differs from native position or messages.");
            byte[] nativeData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            string actualMapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
            Require(nativeData.Length == 0x10000 &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(Convert.FromHexString(expected.GetProperty("map").GetString()!)) &&
                    actualMapHash == expected.GetProperty("mapSha256").GetString(),
                $"C2 Rat-Man pursuit continuation action {i} map differs from native.");
            using (var stateDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                CompareState(data, expected.GetProperty("state"), stateDigest);
            foreach ((string name, int offset, int length) in CalendarEffectRanges.Select(range =>
                         range.Name == "levelOneSpawnLimit" ? ("levelTwoSpawnLimit", 0x3D98 + 2 * 0x24, 2) : range))
                Require(data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(expected.GetProperty("calendarEffects").GetProperty(name).GetString()!)),
                    $"C2 Rat-Man pursuit continuation action {i} differs from native calendar state {name}.");
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            CompareLevelTwoAllocations(pursuitSession.World, image, expected.GetProperty("allocations"), digest);
        }

        for (int i = 0; i < steps.GetArrayLength(); i++)
        {
            JsonElement expected = steps[i];
            ushort action = expected.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult result = session.Move(action);
            byte[] data = session.World.Player.Data;
            JsonElement expectedPosition = expected.GetProperty("position");
            Require(result.Moved && result.State.Level == 2 && result.State.X == expectedPosition[0].GetByte() &&
                    result.State.Y == expectedPosition[1].GetByte(), $"C2 Wand approach action {i} reached the wrong native cell.");
            using var stateDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            CompareState(data, expected.GetProperty("state"), stateDigest);
            Require(data.AsSpan(0x4FCA, 4).SequenceEqual(Convert.FromHexString(expected.GetProperty("state").GetProperty("gameRandomState").GetString()!)),
                $"C2 Wand approach action {i} differs from native game RNG state: managed {Convert.ToHexString(data.AsSpan(0x4FCA, 4))}, native {expected.GetProperty("state").GetProperty("gameRandomState").GetString()}, message {result.Message ?? "<none>"}.");
            foreach ((string name, int offset, int length) in CalendarEffectRanges.Select(range =>
                         range.Name == "levelOneSpawnLimit" ? ("levelTwoSpawnLimit", 0x3D98 + 2 * 0x24, 2) : range))
                Require(data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(expected.GetProperty("calendarEffects").GetProperty(name).GetString()!)),
                    $"C2 Wand approach action {i} differs from native calendar state {name}.");
            byte[] nativeMap = Convert.FromHexString(expected.GetProperty("map").GetString()!);
            Require(nativeMap.Length == 0x3000 && data.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeMap) &&
                    Convert.ToHexStringLower(SHA256.HashData(nativeMap)) == expected.GetProperty("mapSha256").GetString(),
                $"C2 Wand approach action {i} differs from the native map.");
            JsonElement nativeMessages = expected.GetProperty("statusCalls");
            string? message = nativeMessages.GetArrayLength() == 0 ? null : nativeMessages[0][1].GetString();
            Require(result.Message == message, $"C2 Wand approach action {i} status differs from native.");
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            CompareLevelTwoAllocations(session.World, image, expected.GetProperty("allocations"), digest);
            if (i == 6)
            {
                byte[] random = data.AsSpan(0x4FCA, 4).ToArray();
                data[0x4FCA] ^= 1;
                byte[] unsupported = data.ToArray();
                try
                {
                    session.Move(3);
                    throw new InvalidDataException("C2 Rat-Man accepted an uncaptured wake RNG state.");
                }
                catch (NotSupportedException) { }
                Require(data.AsSpan().SequenceEqual(unsupported), "C2 Rat-Man refusal changed the player data.");
                random.CopyTo(data, 0x4FCA);
            }
        }

        EpisodeTwoPickupResult pickup = session.Pickup();
        ItemStore inventory = new(session.World, image);
        byte[] pickupData = session.World.Player.Data;
        byte[] nativePickupData = Convert.FromHexString(root.GetProperty("pickup").GetProperty("dataSegment").GetString()!);
        byte[] nativePickupMap = Convert.FromHexString(root.GetProperty("pickup").GetProperty("map").GetString()!);
        using var pickupDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        CompareLevelTwoAllocations(session.World, image, root.GetProperty("pickup").GetProperty("allocations"), pickupDigest);
        Require(pickup.Messages.SequenceEqual(new[] { "Wand" }) && pickup.State.Level == 2 &&
                pickup.State.X == 17 && pickup.State.Y == 21 &&
                root.GetProperty("pickup").GetProperty("statusCalls")[0][1].GetString() == "Wand" &&
                nativePickupData.Length == 0x10000 && nativePickupMap.Length == 0x3000 &&
                pickupData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativePickupMap) &&
                pickupData.AsSpan(0x4A66, 512).SequenceEqual(nativePickupData.AsSpan(0x4A66, 512)) &&
                !session.World.MapObjects.ContainsKey(41) &&
                inventory.Contents(inventory.PlayerSlot(13)).Any(handle =>
                    inventory.Record(handle) is { Length: >= 2 } item && item[0] == 3 && item[1] == 5),
            "C2 native Wand Get differs from its floor-cell fixture.");
        Console.WriteLine("PASS C2 fresh mode0 Rat-Man: captured sleep, pursuit continuation and attack branches; native Get collects the Wand.");
    }

    static EpisodeTwoStartSession CreateFreshWandApproachSession(NeImage image)
    {
        var session = new EpisodeTwoStartSession(image, [45, 45, 45, 45]);
        ushort[] levelZeroApproach = [1, 1, 1, 1, 1, 1, 1, 8, 7, 7, 8, 8, 8, 8, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1];
        foreach (ushort action in levelZeroApproach) Require(session.Move(action).Moved, "C2 Wand fixture setup left the level-zero corridor.");
        Require(session.Move(1).State.Level == 1, "C2 Wand fixture setup did not enter level1.");
        ushort[] levelOneStairRoute = [.. Enumerable.Repeat((ushort)8, 15), 7, .. Enumerable.Repeat((ushort)8, 23)];
        foreach (ushort action in levelOneStairRoute) Require(session.Move(action).Moved, "C2 Wand fixture setup left the level-one route.");
        Require(session.Move(1).State is { Level: 2, X: 12, Y: 24 }, "C2 Wand fixture setup did not enter level2 at its native arrival cell.");
        return session;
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
                root.GetProperty("steps").GetArrayLength() == 45 && root.GetProperty("blocked").GetProperty("nativeReturn").GetInt32() == 0 &&
                root.GetProperty("southReturnResultSha256").GetString() == LevelTwoSouthReturnResultHash &&
                root.GetProperty("southReturn").GetArrayLength() == 18 &&
                root.GetProperty("levelOneReturnResultSha256").GetString() == LevelTwoReturnToLevelOneResultHash &&
                root.GetProperty("levelOneReturnExitStepSha256").GetString() == LevelTwoReturnExitStepResultHash &&
                root.GetProperty("levelTwoReentryResultSha256").GetString() == LevelTwoReentryResultHash &&
                root.GetProperty("levelTwoReentryArchwayResultSha256").GetString() == LevelTwoReentryArchwayResultHash &&
                root.GetProperty("levelTwoReentryCorridorResultSha256").GetString() == LevelTwoReentryCorridorResultHash &&
                root.GetProperty("levelTwoReentryNorthResultSha256").GetString() == LevelTwoReentryNorthResultHash &&
                root.GetProperty("levelTwoReentryNorth").GetArrayLength() == 17 &&
                root.GetProperty("levelTwoReentryNorthBlocked").GetProperty("nativeReturn").GetInt32() == 0 &&
                root.GetProperty("levelOneReturn").GetProperty("level").GetString() == "0100" &&
                root.GetProperty("levelOneReturn").GetProperty("mapSha256").GetString() == "6776b7bc56f0acfdbb8249d1a3cfe506c6489f80b6852ec821c2b7a4db4b6ba6",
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

        using IncrementalHash southDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        southDigest.AppendData(Convert.FromHexString(LevelTwoMovementResultHash));
        JsonElement southSteps = root.GetProperty("southReturn");
        Span<byte> southAction = stackalloc byte[3];
        for (int i = 0; i < southSteps.GetArrayLength(); i++)
        {
            JsonElement expected = southSteps[i];
            Require(expected.GetProperty("action").GetUInt16() == 5 && expected.GetProperty("nativeReturn").GetInt32() == 1,
                $"C2 native south-corridor return step {i} changed.");
            EpisodeTwoMoveResult moved = session.Move(5);
            byte[] data = session.World.Player.Data;
            Require(moved.Moved && moved.State.Level == 2 && moved.State.X == 12 && moved.State.Y == i + 6,
                $"C2 south-corridor return step {i} differs from native position.");
            BinaryPrimitives.WriteUInt16LittleEndian(southAction, 5);
            southAction[2] = 1;
            southDigest.AppendData(southAction);
            foreach ((string name, int offset, int length) in stateRanges)
            {
                byte[] bytes = data.AsSpan(offset, length).ToArray();
                Require(Convert.ToHexStringLower(bytes) == expected.GetProperty("state").GetProperty(name).GetString(),
                    $"C2 south-corridor return step {i} differs from native {name}: managed {Convert.ToHexStringLower(bytes)}, native {expected.GetProperty("state").GetProperty(name).GetString()}.");
                southDigest.AppendData(bytes);
            }
            foreach ((string name, int offset, int length) in calendarRanges)
            {
                byte[] bytes = data.AsSpan(offset, length).ToArray();
                Require(Convert.ToHexStringLower(bytes) == expected.GetProperty("calendarEffects").GetProperty(name).GetString(),
                    $"C2 south-corridor return step {i} differs from native calendar state {name}.");
                southDigest.AppendData(bytes);
            }
            JsonElement nativeMessages = expected.GetProperty("statusCalls");
            string? message = nativeMessages.GetArrayLength() == 0 ? null : nativeMessages[0][1].GetString();
            Require(nativeMessages.GetArrayLength() <= 1 && (nativeMessages.GetArrayLength() == 0 || nativeMessages[0][0].GetInt32() == 0) &&
                    moved.Message == message,
                $"C2 south-corridor return step {i} message differs from native.");
            AppendJson(southDigest, expected.GetProperty("userCalls"));
            AppendJson(southDigest, nativeMessages);
            byte[] nativeMap = Convert.FromHexString(expected.GetProperty("map").GetString()!);
            Require(nativeMap.Length == 0x3000 && data.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeMap) &&
                    Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) == expected.GetProperty("mapSha256").GetString(),
                $"C2 south-corridor return step {i} changed the native map.");
            byte[] nativeData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            Require(nativeData.Length == 0x10000 &&
                    Convert.ToHexStringLower(SHA256.HashData(nativeData)) == expected.GetProperty("dataSegmentSha256").GetString(),
                $"C2 south-corridor return step {i} native data-segment snapshot changed.");
            southDigest.AppendData(Convert.FromHexString(expected.GetProperty("mapSha256").GetString()!));
            southDigest.AppendData(Convert.FromHexString(expected.GetProperty("dataSegmentSha256").GetString()!));
            CompareLevelTwoAllocations(session.World, image, expected.GetProperty("allocations"), southDigest);
        }
        Require(Convert.ToHexStringLower(southDigest.GetHashAndReset()) == LevelTwoSouthReturnResultHash &&
                session.Snapshot().Level == 2 && session.Snapshot().X == 12 && session.Snapshot().Y == 23,
            "C2 level-two south-corridor return digest or final position differs from native.");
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
        wakeBoundaryData[0x4E23] = 12;
        wakeBoundaryData[0x4E22] = 23;
        JsonElement returned = root.GetProperty("levelOneReturn");
        EpisodeTwoMoveResult returnedResult = session.Move(5);
        Require(returnedResult.Moved && session.Snapshot().Level == 1 && session.Snapshot().X == 12 && session.Snapshot().Y == 0,
            "C2 captured level-two archway return differs from native position.");
        byte[] returnedData = session.World.Player.Data;
        foreach ((string name, int offset, int length) in stateRanges)
            Require(Convert.ToHexStringLower(returnedData.AsSpan(offset, length)) == returned.GetProperty("state").GetProperty(name).GetString(),
                $"C2 level-two return {name} differs from native.");
        foreach ((string name, int offset, int length) in calendarRanges)
        {
            Require(Convert.ToHexStringLower(returnedData.AsSpan(offset, length)) == returned.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 level-two return calendar range {name} differs from native.");
        }
        Require(Convert.ToHexStringLower(returnedData.AsSpan(0x0388, 4)) == returned.GetProperty("dimensions").GetString() &&
                Convert.ToHexStringLower(returnedData.AsSpan(0x3D96, 0x3F0)) == returned.GetProperty("levelTable").GetString(),
            "C2 level-two return dimensions or level table differ from native.");
        byte[] returnedMap = Convert.FromHexString(returned.GetProperty("map").GetString()!);
        Require(returnedMap.Length == 0x3000 && returnedData.AsSpan(0x0CF2, 0x3000).SequenceEqual(returnedMap) &&
                Convert.ToHexStringLower(SHA256.HashData(returnedData.AsSpan(0x0CF2, 0x3000))) == returned.GetProperty("mapSha256").GetString(),
            "C2 level-two return map differs from native.");
        Require(returned.GetProperty("statusCalls").GetArrayLength() == 0 && returnedResult.Message is null &&
                session.World.MapObjects.Count == 46 && session.World.ObjectHandles.Count == 46,
            "C2 level-two return status or object table differs from native.");
        using (var returnDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, returned.GetProperty("allocations"), returnDigest);
        JsonElement returnExit = root.GetProperty("levelOneReturnExitStep");
        EpisodeTwoMoveResult exitStep = session.Move(5);
        Require(exitStep.Moved && exitStep.Message is null && session.Snapshot().Level == 1 &&
                session.Snapshot().X == 12 && session.Snapshot().Y == 1,
            "C2 first southward step after the level-two return differs from native.");
        byte[] returnExitData = session.World.Player.Data;
        foreach ((string name, int offset, int length) in stateRanges)
            Require(Convert.ToHexStringLower(returnExitData.AsSpan(offset, length)) == returnExit.GetProperty("state").GetProperty(name).GetString(),
                $"C2 post-return step {name} differs from native.");
        foreach ((string name, int offset, int length) in calendarRanges)
            Require(Convert.ToHexStringLower(returnExitData.AsSpan(offset, length)) == returnExit.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 post-return step calendar range {name} differs from native.");
        byte[] exitMap = Convert.FromHexString(returnExit.GetProperty("map").GetString()!);
        Require(returnExit.GetProperty("nativeReturn").GetInt32() == 1 &&
                Convert.ToHexStringLower(returnExitData.AsSpan(0x0388, 4)) == returnExit.GetProperty("dimensions").GetString() &&
                Convert.ToHexStringLower(returnExitData.AsSpan(0x3D96, 0x3F0)) == returnExit.GetProperty("levelTable").GetString() &&
                exitMap.Length == 0x3000 && returnExitData.AsSpan(0x0CF2, 0x3000).SequenceEqual(exitMap) &&
                Convert.ToHexStringLower(SHA256.HashData(exitMap)) == returnExit.GetProperty("mapSha256").GetString() &&
                returnExit.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 first southward step after the level-two return differs from native map or output.");
        using (var exitDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, returnExit.GetProperty("allocations"), exitDigest);
        JsonElement reentry = root.GetProperty("levelTwoReentry");
        EpisodeTwoMoveResult reentryResult = session.Move(1);
        Require(reentryResult.Moved && reentryResult.Message is null && session.Snapshot().Level == 2 &&
                session.Snapshot().X == 12 && session.Snapshot().Y == 24,
            "C2 stair re-entry after the captured level-two return differs from native.");
        byte[] reentryData = session.World.Player.Data;
        foreach ((string name, int offset, int length) in stateRanges)
            Require(Convert.ToHexStringLower(reentryData.AsSpan(offset, length)) == reentry.GetProperty("state").GetProperty(name).GetString(),
                $"C2 stair re-entry {name} differs from native.");
        foreach ((string name, int offset, int length) in calendarRanges)
            Require(Convert.ToHexStringLower(reentryData.AsSpan(offset, length)) == reentry.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 stair re-entry calendar range {name} differs from native.");
        byte[] reentryMap = Convert.FromHexString(reentry.GetProperty("map").GetString()!);
        Require(reentry.GetProperty("nativeReturn").GetInt32() == 1 &&
                Convert.ToHexStringLower(reentryData.AsSpan(0x0388, 4)) == reentry.GetProperty("dimensions").GetString() &&
                Convert.ToHexStringLower(reentryData.AsSpan(0x3D96, 0x3F0)) == reentry.GetProperty("levelTable").GetString() &&
                reentryMap.Length == 0x3000 && reentryData.AsSpan(0x0CF2, 0x3000).SequenceEqual(reentryMap) &&
                Convert.ToHexStringLower(SHA256.HashData(reentryMap)) == reentry.GetProperty("mapSha256").GetString() &&
                reentry.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 level-two re-entry map or output differs from native.");
        using (var reentryDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, reentry.GetProperty("allocations"), reentryDigest);
        JsonElement reentryArchway = root.GetProperty("levelTwoReentryArchway");
        EpisodeTwoMoveResult reentryArchwayResult = session.Move(1);
        Require(reentryArchwayResult.Moved && reentryArchwayResult.Message ==
                    "You feel a chill run down your spine as you pass under the archway!" &&
                session.Snapshot().Level == 2 && session.Snapshot().X == 12 && session.Snapshot().Y == 23,
            "C2 move into the level-two archway after re-entry differs from native.");
        byte[] reentryArchwayData = session.World.Player.Data;
        foreach ((string name, int offset, int length) in stateRanges)
            Require(Convert.ToHexStringLower(reentryArchwayData.AsSpan(offset, length)) == reentryArchway.GetProperty("state").GetProperty(name).GetString(),
                $"C2 post-re-entry archway {name} differs from native.");
        foreach ((string name, int offset, int length) in calendarRanges)
            Require(Convert.ToHexStringLower(reentryArchwayData.AsSpan(offset, length)) == reentryArchway.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 post-re-entry archway calendar range {name} differs from native.");
        byte[] reentryArchwayMap = Convert.FromHexString(reentryArchway.GetProperty("map").GetString()!);
        Require(reentryArchway.GetProperty("nativeReturn").GetInt32() == 1 &&
                Convert.ToHexStringLower(reentryArchwayData.AsSpan(0x0388, 4)) == reentryArchway.GetProperty("dimensions").GetString() &&
                Convert.ToHexStringLower(reentryArchwayData.AsSpan(0x3D96, 0x3F0)) == reentryArchway.GetProperty("levelTable").GetString() &&
                reentryArchwayMap.Length == 0x3000 && reentryArchwayData.AsSpan(0x0CF2, 0x3000).SequenceEqual(reentryArchwayMap) &&
                Convert.ToHexStringLower(SHA256.HashData(reentryArchwayMap)) == reentryArchway.GetProperty("mapSha256").GetString() &&
                reentryArchway.GetProperty("statusCalls").GetArrayLength() == 1,
            "C2 post-re-entry archway map or native status output differs.");
        using (var reentryArchwayDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, reentryArchway.GetProperty("allocations"), reentryArchwayDigest);
        JsonElement reentryCorridor = root.GetProperty("levelTwoReentryCorridor");
        EpisodeTwoMoveResult reentryCorridorResult = session.Move(1);
        Require(reentryCorridorResult.Moved && reentryCorridorResult.Message is null &&
                session.Snapshot().Level == 2 && session.Snapshot().X == 12 && session.Snapshot().Y == 22,
            "C2 first corridor move after the level-two re-entry archway differs from native.");
        byte[] reentryCorridorData = session.World.Player.Data;
        foreach ((string name, int offset, int length) in stateRanges)
            Require(Convert.ToHexStringLower(reentryCorridorData.AsSpan(offset, length)) == reentryCorridor.GetProperty("state").GetProperty(name).GetString(),
                $"C2 post-re-entry corridor {name} differs from native.");
        foreach ((string name, int offset, int length) in calendarRanges)
            Require(Convert.ToHexStringLower(reentryCorridorData.AsSpan(offset, length)) == reentryCorridor.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 post-re-entry corridor calendar range {name} differs from native.");
        byte[] reentryCorridorMap = Convert.FromHexString(reentryCorridor.GetProperty("map").GetString()!);
        Require(reentryCorridor.GetProperty("nativeReturn").GetInt32() == 1 &&
                Convert.ToHexStringLower(reentryCorridorData.AsSpan(0x0388, 4)) == reentryCorridor.GetProperty("dimensions").GetString() &&
                Convert.ToHexStringLower(reentryCorridorData.AsSpan(0x3D96, 0x3F0)) == reentryCorridor.GetProperty("levelTable").GetString() &&
                reentryCorridorMap.Length == 0x3000 && reentryCorridorData.AsSpan(0x0CF2, 0x3000).SequenceEqual(reentryCorridorMap) &&
                Convert.ToHexStringLower(SHA256.HashData(reentryCorridorMap)) == reentryCorridor.GetProperty("mapSha256").GetString() &&
                reentryCorridor.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 post-re-entry corridor map or native output differs.");
        using (var reentryCorridorDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, reentryCorridor.GetProperty("allocations"), reentryCorridorDigest);
        JsonElement reentryNorth = root.GetProperty("levelTwoReentryNorth");
        for (int i = 0; i < reentryNorth.GetArrayLength(); i++)
        {
            JsonElement step = reentryNorth[i];
            EpisodeTwoMoveResult result = session.Move(1);
            Require(result.Moved && result.Message is null && session.Snapshot().Level == 2 &&
                    session.Snapshot().X == 12 && session.Snapshot().Y == 21 - i,
                $"C2 post-re-entry north corridor move {i + 1} differs from native.");
            byte[] stepData = session.World.Player.Data;
            foreach ((string name, int offset, int length) in stateRanges)
                Require(Convert.ToHexStringLower(stepData.AsSpan(offset, length)) == step.GetProperty("state").GetProperty(name).GetString(),
                    $"C2 post-re-entry north corridor move {i + 1} state {name} differs from native.");
            foreach ((string name, int offset, int length) in calendarRanges)
                Require(Convert.ToHexStringLower(stepData.AsSpan(offset, length)) == step.GetProperty("calendarEffects").GetProperty(name).GetString(),
                    $"C2 post-re-entry north corridor move {i + 1} calendar {name} differs from native.");
            byte[] stepMap = Convert.FromHexString(step.GetProperty("map").GetString()!);
            Require(step.GetProperty("nativeReturn").GetInt32() == 1 && step.GetProperty("statusCalls").GetArrayLength() == 0 &&
                    Convert.ToHexStringLower(stepData.AsSpan(0x0388, 4)) == step.GetProperty("dimensions").GetString() &&
                    Convert.ToHexStringLower(stepData.AsSpan(0x3D96, 0x3F0)) == step.GetProperty("levelTable").GetString() &&
                    stepMap.Length == 0x3000 && stepData.AsSpan(0x0CF2, 0x3000).SequenceEqual(stepMap) &&
                    Convert.ToHexStringLower(SHA256.HashData(stepMap)) == step.GetProperty("mapSha256").GetString(),
                $"C2 post-re-entry north corridor move {i + 1} map or native output differs.");
            using var stepDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            CompareLevelTwoAllocations(session.World, image, step.GetProperty("allocations"), stepDigest);
        }
        JsonElement reentryNorthBlocked = root.GetProperty("levelTwoReentryNorthBlocked");
        EpisodeTwoMoveResult reentryNorthBlockedResult = session.Move(1);
        Require(!reentryNorthBlockedResult.Moved && reentryNorthBlockedResult.Message is null &&
                session.Snapshot().Level == 2 && session.Snapshot().X == 12 && session.Snapshot().Y == 5,
            "C2 post-re-entry north corridor wall stop differs from native.");
        byte[] reentryNorthBlockedData = session.World.Player.Data;
        foreach ((string name, int offset, int length) in stateRanges)
            Require(Convert.ToHexStringLower(reentryNorthBlockedData.AsSpan(offset, length)) ==
                    reentryNorthBlocked.GetProperty("state").GetProperty(name).GetString(),
                $"C2 post-re-entry north corridor wall stop state {name} differs from native.");
        foreach ((string name, int offset, int length) in calendarRanges)
            Require(Convert.ToHexStringLower(reentryNorthBlockedData.AsSpan(offset, length)) ==
                    reentryNorthBlocked.GetProperty("calendarEffects").GetProperty(name).GetString(),
                $"C2 post-re-entry north corridor wall stop calendar {name} differs from native.");
        byte[] reentryNorthBlockedMap = Convert.FromHexString(reentryNorthBlocked.GetProperty("map").GetString()!);
        Require(reentryNorthBlocked.GetProperty("nativeReturn").GetInt32() == 0 &&
                reentryNorthBlockedMap.Length == 0x3000 &&
                reentryNorthBlockedData.AsSpan(0x0CF2, 0x3000).SequenceEqual(reentryNorthBlockedMap) &&
                Convert.ToHexStringLower(SHA256.HashData(reentryNorthBlockedMap)) == reentryNorthBlocked.GetProperty("mapSha256").GetString() &&
                reentryNorthBlocked.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 post-re-entry north corridor wall stop map or native output differs.");
        using (var reentryNorthBlockedDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            CompareLevelTwoAllocations(session.World, image, reentryNorthBlocked.GetProperty("allocations"), reentryNorthBlockedDigest);
        Require(renderedMaps.Count == 28, "C2 native level-two scene fixture did not cover every distinct corridor and hallway map.");
        string actualDigest = Convert.ToHexStringLower(digest.GetHashAndReset());
        Require(actualDigest == LevelTwoMovementResultHash,
            $"C2 level-two movement digest {actualDigest} differs from native state, allocations and call traces.");
        Console.WriteLine("PASS Episode Two level-two corridor and hallway: 45 outbound and 18 return moves, the captured return, its first level-one step, stair re-entry, and the complete post-re-entry north corridor to the y5 wall match native, including all 28 outbound scenes and the archway message.");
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
                $"C2 level-two movement allocation {record.Key:x4} differs from native: managed={Convert.ToHexStringLower(record.Value)}, native={native.GetProperty("hex").GetString()}.");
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
