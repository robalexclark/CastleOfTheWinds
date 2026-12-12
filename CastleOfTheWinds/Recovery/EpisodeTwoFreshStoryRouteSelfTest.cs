using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoFreshStoryRouteSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string EntryHash = "76ee7fc3cf26ccca38555c21f0845c80ebd17c9dcca528dbe3a59bd980de22e8";
    const string FixtureHash = "b0034f554f6088875e3bd6f6d1242cf7bd5502cfc93a0def05bf800fbc399eb1";
    static readonly (int Offset, int Length)[] NativeUntouchedRanges =
        [(0x0980, 0x20), (0x0A3A, 2), (0x4186, 0x14), (0x4EF8, 0x28)];

    public static void Run(NeImage[] games, EpisodeTwoStartSession session, Action<DateTime> setClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-two-story-event-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 fresh story route fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == EntryHash &&
                root.GetProperty("routeActions").GetArrayLength() == 27 &&
                root.GetProperty("routeSteps").GetArrayLength() == 27 &&
                root.GetProperty("descent").GetProperty("routeActions").GetArrayLength() == 23 &&
                root.GetProperty("freshEntryDifferenceInstructionAccesses").GetArrayLength() == 0 &&
                root.GetProperty("unclassifiedDataInstructionAccessesAt0980Through099F").GetArrayLength() == 0,
            "C2 fresh story route fixture identity, native route or byte-access trace changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 fresh story route instructions {property.Name} changed.");
        }

        JsonElement freshEntry = root.GetProperty("freshEntry");
        byte[] managedEntry = session.World.Player.Data.ToArray();
        byte[] nativeEntry = Convert.FromHexString(freshEntry.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeEntryRecords = ReadAllocations(freshEntry.GetProperty("allocations"));
        Require(MatchesNativeData(managedEntry, nativeEntry, managedEntry, nativeEntry) &&
                MatchesRecords(session.World, nativeEntryRecords),
            $"C2 fresh stair-entry state differs outside native-instruction-unaccessed bytes at 0x{FirstDifference(managedEntry, nativeEntry, managedEntry, nativeEntry):X4}: " +
            $"heap={MatchesRecords(session.World, nativeEntryRecords)}.");

        JsonElement steps = root.GetProperty("routeSteps");
        JsonElement actions = root.GetProperty("routeActions");
        for (int i = 0; i < actions.GetArrayLength(); i++)
        {
            EpisodeTwoMoveResult moved;
            try { moved = session.Move(actions[i].GetUInt16()); }
            catch (NotSupportedException ex) { throw new InvalidDataException($"C2 fresh story approach action {i} is not connected.", ex); }
            JsonElement expected = steps[i];
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(expected.GetProperty("allocations"));
            string[] messages = expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            Require(moved.Moved == (expected.GetProperty("returnAx").GetInt32() != 0) &&
                    moved.Message == (messages.Length == 0 ? null : string.Join("\n", messages)) &&
                    MatchesNativeData(session.World.Player.Data, expectedData, managedEntry, nativeEntry) &&
                    MatchesRecords(session.World, expectedRecords),
                $"C2 fresh story approach differs from native after action {i}.");
        }

        JsonElement input = root.GetProperty("input"), result = root.GetProperty("result");
        byte[] nativeStorySource = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Require(MatchesNativeData(session.World.Player.Data, nativeStorySource, managedEntry, nativeEntry) &&
                MatchesRecords(session.World, ReadAllocations(input.GetProperty("allocations"))),
            "C2 fresh managed approach does not reach the captured native shade story source.");
        EpisodeTwoMoveResult story = session.Move(root.GetProperty("shadeApproachEvent").GetProperty("action").GetUInt16());
        EpisodeTwoStoryView page = story.State.Story ?? throw new InvalidDataException("C2 shade event did not open its native story page.");
        byte[] expectedStoryData = Convert.FromHexString(result.GetProperty("dataSegment").GetString()!);
        Require(story.Moved && story.Message is null && page.Page == 3 && !page.HasNext && !string.IsNullOrEmpty(page.Text) &&
                result.GetProperty("storyPageCalls").EnumerateArray().Any(call =>
                    call.GetProperty("name").GetString() == "FINDRESOURCE" &&
                    call.GetProperty("arguments")[2].GetInt32() == 3) &&
                MatchesNativeData(session.World.Player.Data, expectedStoryData, managedEntry, nativeEntry) &&
                MatchesRecords(session.World, ReadAllocations(result.GetProperty("allocations"))),
            "C2 fresh shade story page, activated level-three link or retained heap differs from native.");
        session.AdvanceStory();

        JsonElement descent = root.GetProperty("descent");
        JsonElement routeActions = descent.GetProperty("routeActions"), routeSteps = descent.GetProperty("routeSteps");
        for (int i = 0; i < routeActions.GetArrayLength(); i++)
        {
            EpisodeTwoMoveResult moved;
            try { moved = session.Move(routeActions[i].GetUInt16()); }
            catch (NotSupportedException ex) { throw new InvalidDataException($"C2 fresh shade return action {i} is not connected.", ex); }
            JsonElement expected = routeSteps[i];
            string[] messages = expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            Require(moved.Moved == (expected.GetProperty("returnAx").GetInt32() != 0) &&
                    moved.Message == (messages.Length == 0 ? null : string.Join("\n", messages)) &&
                    MatchesNativeData(session.World.Player.Data,
                        Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!), managedEntry, nativeEntry) &&
                    MatchesRecords(session.World, ReadAllocations(expected.GetProperty("allocations"))),
                $"C2 fresh shade return differs from native after action {i}.");
        }

        byte[] nativeDescentSource = Convert.FromHexString(descent.GetProperty("sourceDataSegment").GetString()!);
        Require(MatchesNativeData(session.World.Player.Data, nativeDescentSource, managedEntry, nativeEntry) &&
                MatchesRecords(session.World, ReadAllocations(descent.GetProperty("sourceAllocations"))),
            "C2 fresh shade return does not reach the captured native level-two stair source.");
        setClock(new DateTime(2026, 10, 25, 10, 20, 30, 400));
        EpisodeTwoMoveResult descended = session.Move(descent.GetProperty("action").GetUInt16());
        byte[] nativeDescent = Convert.FromHexString(descent.GetProperty("resultDataSegment").GetString()!);
        Require(descended.Moved && descended.State.Level == 3 && descended.State.X == 28 && descended.State.Y == 23 &&
                MatchesNativeData(session.World.Player.Data, nativeDescent, managedEntry, nativeEntry) &&
                MatchesRecords(session.World, ReadAllocations(descent.GetProperty("allocations"))),
            $"C2 fresh level-three descent differs from native at 0x{FirstDifference(session.World.Player.Data, nativeDescent, managedEntry, nativeEntry):X4} or its retained heap.");
        RequireGeneratedScene(session, "natural level-three arrival");
        var loaded = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], session.EncodeApplicationSave());
        var resumed = new EpisodeTwoStartSession(games[1], loaded, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, coldStartConnector: true);
        void CheckReload()
        {
            var expected = session.Snapshot();
            var actual = resumed.Snapshot();
            Require((actual.Level, actual.X, actual.Y, actual.Health, actual.Mana, actual.Clock) ==
                    (expected.Level, expected.X, expected.Y, expected.Health, expected.Mana, expected.Clock) &&
                    actual.Map.AsSpan().SequenceEqual(expected.Map), "Fresh Level 3 reload changed gameplay state.");
            var original = session.Scene();
            var restored = resumed.Scene();
            Require(original.Operations.SequenceEqual(restored.Operations) &&
                    original.Brushes.OrderBy(b => b.Id).SequenceEqual(restored.Brushes.OrderBy(b => b.Id)),
                "Fresh Level 3 reload changed native drawing operations or brushes.");
        }
        CheckReload();
        RequireSceneStatVariants(session);
        RequireCapturedMove(session, root.GetProperty("levelThreeMove"), managedEntry, nativeEntry,
            "first naturally reached level-three movement");
        resumed.Move(root.GetProperty("levelThreeMove").GetProperty("action").GetUInt16());
        CheckReload();
        RequireCapturedMove(session, root.GetProperty("levelThreeFollowup"), managedEntry, nativeEntry,
            "second naturally reached level-three movement");
        foreach (JsonElement step in root.GetProperty("levelThreeContinuedMoves").EnumerateArray())
            RequireCapturedMove(session, step, managedEntry, nativeEntry, "continued naturally reached level-three movement");

        JsonElement pickup = root.GetProperty("levelThreePickup");
        EpisodeTwoPickupResult pickedUp = session.Pickup();
        string[] pickupMessages = pickup.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
        Require(pickedUp.Messages.SequenceEqual(pickupMessages) &&
                MatchesNativeData(session.World.Player.Data,
                    Convert.FromHexString(pickup.GetProperty("dataSegment").GetString()!), managedEntry, nativeEntry) &&
                MatchesRecords(session.World, ReadAllocations(pickup.GetProperty("allocations"))),
            "C2 floor-item pickup on the naturally reached level-three floor differs from native.");
        RequireGeneratedScene(session, "natural level-three pickup");
        JsonElement postPickupMoves = root.GetProperty("levelThreePostPickupMoves");
        for (int i = 0; i < postPickupMoves.GetArrayLength(); i++)
            RequireCapturedMove(session, postPickupMoves[i], managedEntry, nativeEntry,
                "naturally reached level-three post-pickup movement", requireScene: i != postPickupMoves.GetArrayLength() - 1);
        Console.WriteLine("PASS C2 fresh level-one to level-three route: native stair entry, shade story, return, generated floor, five continued moves, Staff pickup and three post-pickup moves match gameplay data and complete logical heap outside instruction-unaccessed bytes.");
    }

    static void RequireCapturedMove(EpisodeTwoStartSession session, JsonElement expected,
        ReadOnlySpan<byte> managedEntry, ReadOnlySpan<byte> nativeEntry, string label, bool requireScene = true)
    {
        EpisodeTwoSessionSnapshot before = session.Snapshot();
        EpisodeTwoMoveResult moved = session.Move(expected.GetProperty("action").GetUInt16());
        string[] messages = expected.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        bool expectedPlayerMovement = before.X != expectedData[0x4e23] || before.Y != expectedData[0x4e22];
        bool movementMatches = moved.Moved == expectedPlayerMovement;
        string? expectedMessage = messages.Length == 0 ? null : string.Join("\n", messages);
        bool messageMatches = moved.Message == expectedMessage;
        int dataDifference = FirstDifference(session.World.Player.Data, expectedData, managedEntry, nativeEntry);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(expected.GetProperty("allocations"));
        ushort recordDifference = FirstRecordDifference(session.World, expectedRecords);
        Require(movementMatches && messageMatches && dataDifference < 0 && recordDifference == 0,
            $"C2 {label} differs from native: player movement={movementMatches}, message={messageMatches} " +
            $"(actual {moved.Message ?? "<none>"}; native {expectedMessage ?? "<none>"}), data=0x{dataDifference:X4}, record=0x{recordDifference:X4}.");
        if (session.Snapshot().Level is >= 3 and <= 5)
        {
            if (requireScene) RequireGeneratedScene(session, label);
            else
            {
                try
                {
                    session.Scene();
                    throw new InvalidDataException($"C2 {label} scene unexpectedly rendered with an unresolved Win16 GDI selection handle.");
                }
                catch (NotSupportedException ex) when (ex.Message.Contains("unresolved Win16 GDI selection handle", StringComparison.Ordinal)) { }
            }
        }
    }

    static void RequireGeneratedScene(EpisodeTwoStartSession session, string label)
    {
        RecoveredSceneGraphics scene = session.Scene();
        Require(scene.Operations.Count != 0 && scene.Scene.Width == 48 && scene.Scene.Height == 48,
            $"C2 {label} generated-floor scene was empty or had unexpected dimensions.");
    }

    static void RequireSceneStatVariants(EpisodeTwoStartSession session)
    {
        byte[] data = session.World.Player.Data;
        SceneDraw[] baseline = session.Scene().Operations.ToArray();
        foreach ((int offset, int delta) in new[] { (0x4E02, -1), (0x4E04, 1), (0x4E06, -1), (0x4E08, 1) })
        {
            ushort original = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), unchecked((ushort)(original + delta)));
            try
            {
                Require(session.Scene().Operations.SequenceEqual(baseline),
                    $"C2 generated-floor scene changed when player stat DS:{offset:X4} changed.");
            }
            finally { BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), original); }
        }
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static bool MatchesRecords(RecoveredEpisodeTwoStartWorld world, Dictionary<ushort, byte[]> expected)
        => FirstRecordDifference(world, expected) == 0;

    static ushort FirstRecordDifference(RecoveredEpisodeTwoStartWorld world, Dictionary<ushort, byte[]> expected)
    {
        var actual = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach ((byte index, ushort handle) in world.ObjectHandles) actual[handle] = world.MapObjects[index];
        if (actual.Count != expected.Count) return 0xffff;
        return expected.FirstOrDefault(pair => !actual.TryGetValue(pair.Key, out byte[]? record) ||
            !record.AsSpan().SequenceEqual(pair.Value)).Key;
    }

    static bool MatchesNativeData(ReadOnlySpan<byte> actual, ReadOnlySpan<byte> expected,
        ReadOnlySpan<byte> managedEntry, ReadOnlySpan<byte> nativeEntry) =>
        FirstDifference(actual, expected, managedEntry, nativeEntry) < 0;

    static int FirstDifference(ReadOnlySpan<byte> actual, ReadOnlySpan<byte> expected,
        ReadOnlySpan<byte> managedEntry, ReadOnlySpan<byte> nativeEntry)
    {
        if (actual.Length < 0x6000 || expected.Length < 0x6000) return 0x6000;
        foreach ((int offset, int length) in NativeUntouchedRanges)
            if (!actual.Slice(offset, length).SequenceEqual(managedEntry.Slice(offset, length)) ||
                !expected.Slice(offset, length).SequenceEqual(nativeEntry.Slice(offset, length))) return offset;
        for (int i = 0; i < 0x6000; i++)
        {
            if (NativeUntouchedRanges.Any(range => i >= range.Offset && i < range.Offset + range.Length)) continue;
            if (actual[i] != expected[i]) return i;
        }
        return -1;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
