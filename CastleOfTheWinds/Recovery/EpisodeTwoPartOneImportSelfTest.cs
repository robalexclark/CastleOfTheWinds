using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoPartOneImportSelfTest
{
    const string EpisodeOneHash = "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0";
    const string EpisodeTwoHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string SaveHash = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419";
    const string NativeWinnerSaveHash = "26a9230a3f53f958091ed996afb4b30ba7a438f1e8a366a553febbb1a1e72953";
    const string DataHash = "139b6985ed4fd43ad31035ee119471dc79f48410028c676747b736bbe5388266";
    const string NativeResultHash = "d4bd9efabe5ab6259b14b909a3e508c543b8e268f381670342406544c7761275";
    const string ComparableStateHash = "e6b5bad1dc1e670eb63f37afa0d195b7720081ca8891d39e8ca4d372abee1288";
    const string ImportedConnectorResultHash = "9f1dff9ac21f1e9e4059e2f5b17a56f722f9fdddb8e69e9873da5727020a2f57";
    const string ImportedLevelOneMovementHash = "8e6e56bc99ef78bd71fc839b721e60b7d9f750293dec12a78816d9d21daba04f";
    const string ImportedLevelTwoConnectorHash = "c4b881ab190601e95fc58ff34699b16ee6a0bed380a58a9abf3a729deed3ad67";
    const string ImportedLevelTwoMovementHash = "f90ed2fd785015b01ecd6f925d512980f6e8db791e5c12c409636d127a425073";
    const string ImportedLevelTwoEncounterHash = "0a1dac918cf19f88a9b158015b420bd6c490d93174b05b28060836193f214946";
    static readonly (string Name, int Offset, int Length)[] MovementRanges = [
        ("eventCursor", 0x023A, 2), ("focusAndHistory", 0x4E22, 4), ("storyHistory", 0x4E34, 8),
        ("clock", 0x3D0A, 4), ("calendar", 0x4D58, 8),
        ("viewX", 0x3D92, 2), ("viewY", 0x4CEE, 2), ("viewRight", 0x4EE4, 2),
        ("viewBottom", 0x3D06, 2), ("schedulerList", 0x4FD2, 2), ("mode", 0x4FCE, 2),
        ("random", 0x4EB2, 4), ("objectHandles", 0x4A66, 512),
    ];
    static readonly (string Name, int Offset, int Length)[] CalendarEffectRanges = [
        ("healthAndMana", 0x4E02, 8), ("hourListA", 0x040C, 2), ("hourListB", 0x040E, 2),
        ("dayListA", 0x4DEC, 2), ("dayListB", 0x4F1E, 2), ("dayListC", 0x425A, 2),
        ("dayListD", 0x4EE6, 2), ("levelOneSpawnLimit", 0x3DBC, 2),
    ];

    public static void Run(NeImage[] games)
    {
        Require(games[0].Sha256 == EpisodeOneHash && games[1].Sha256 == EpisodeTwoHash,
            "Episode Two Part One import belongs to a different executable.");
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] save = File.ReadAllBytes(Path.Combine(evidence, "application-save-stream-episode-1.bin"));
        Require(Convert.ToHexStringLower(SHA256.HashData(save)) == SaveHash && (save[178] & 2) == 0,
            "Episode Two import source save changed or is no longer the captured opening save.");
        Reject(() => _ = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], save),
            "Only winning characters from game one can be brought forward.");
        byte[] completed = File.ReadAllBytes(Path.Combine(evidence, "application-save-page15-winner-episode-1.bin"));
        Require(Convert.ToHexStringLower(SHA256.HashData(completed)) == NativeWinnerSaveHash && (completed[178] & 2) != 0,
            "Native page15 Save As output or winner bit changed.");
        using (JsonDocument page15SaveFixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidence, "application-save-page15-winner-oracle-episode-1.json"))))
        {
            JsonElement saveTrace = page15SaveFixture.RootElement;
            JsonElement boundary = saveTrace.GetProperty("page15SaveBoundary"), after = saveTrace.GetProperty("page15CompletionAfter");
            Require(saveTrace.GetProperty("sourceSha256").GetString() == EpisodeOneHash &&
                    saveTrace.GetProperty("handler").GetString() == "1088:1c4a -> 10b0:0000 -> 10b0:01fe" &&
                    saveTrace.GetProperty("status").GetString() == "native-page15-save-writer-returned-success" &&
                    saveTrace.GetProperty("payloadSha256").GetString() == NativeWinnerSaveHash &&
                    saveTrace.GetProperty("bytesWritten").GetInt32() == completed.Length &&
                    saveTrace.GetProperty("writerReturnValue").GetInt32() == 1 &&
                    boundary.GetProperty("mode").GetInt32() == 1 && boundary.GetProperty("flags").GetInt32() == 1 &&
                    boundary.GetProperty("endFlags").GetInt32() == 2 &&
                    after.GetProperty("mode").GetInt32() == 4 && after.GetProperty("flags").GetInt32() == 1 &&
                    after.GetProperty("endFlags").GetInt32() == 2 && after.GetProperty("winnerText").GetString() == "A Total Winner" &&
                    saveTrace.GetProperty("page15WindowCalls").GetArrayLength() == 1 &&
                    saveTrace.GetProperty("page15WindowCalls")[0].GetProperty("result").GetInt32() == 15 &&
                    saveTrace.GetProperty("page15ConfirmationCalls").GetArrayLength() == 0,
                "Native page15 callback and C1 save-writer trace changed.");
        }
        RejectInvalid(() => _ = EpisodeTwoPartOneImportRecovery.Create(games[1], games[1], completed));

        using JsonDocument fixture = ReadFixture(Path.Combine(evidence, "episode-2-part-one-native-page15-import-oracle.json.gz"));
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == EpisodeTwoHash &&
                root.GetProperty("sourceSaveSha256").GetString() == NativeWinnerSaveHash &&
                root.GetProperty("nativePage15InputSha256").GetString() == NativeWinnerSaveHash &&
                root.GetProperty("stop").GetString() == "1098:1819 after 1098:16ec -> 1000:1e7a(1) -> 1070:1bbe(page 1) and imported startup setup",
            "Episode Two Part One native import oracle identity changed.");

        JsonElement slice = root.GetProperty("instructionSlice");
        byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int start = slice.GetProperty("startOffset").GetInt32(), end = slice.GetProperty("endOffsetExclusive").GetInt32();
        Require(start == 0x0BA6 && end == 0x1819 &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(start, end - start))) == slice.GetProperty("sha256").GetString(),
            "Episode Two Part One import instructions changed.");
        foreach (JsonElement storySlice in root.GetProperty("storyInstructionSlices").EnumerateArray())
        {
            byte[] storyCode = games[1].Data(games[1].Segments[storySlice.GetProperty("segmentIndex").GetInt32()]);
            int storyStart = storySlice.GetProperty("startOffset").GetInt32();
            int storyEnd = storySlice.GetProperty("endOffsetExclusive").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(storyCode.AsSpan(storyStart, storyEnd - storyStart))) == storySlice.GetProperty("sha256").GetString(),
                $"Episode Two imported story instructions changed at 0x{storyStart:x4}.");
        }
        Require(root.GetProperty("reads").GetArrayLength() == 30 && root.GetProperty("allocations").GetArrayLength() == 41 &&
                root.GetProperty("userCalls").GetArrayLength() == 42 && root.GetProperty("statusCalls").GetArrayLength() == 0,
            "Episode Two Part One native import call trace changed.");

        RecoveredEpisodeTwoStartWorld actual = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], completed);
        byte[] expectedData = Convert.FromHexString(root.GetProperty("dataHex").GetString()!);
        Require(expectedData.Length == 65536 && Convert.ToHexStringLower(SHA256.HashData(expectedData)) == DataHash &&
                root.GetProperty("dataSha256").GetString() == DataHash,
            "Episode Two Part One native data fixture changed.");

        var allocations = actual.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(actual.ObjectHandles.Select(item => (Handle: item.Value, Record: actual.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement nativeAllocations = root.GetProperty("allocations");
        Require(allocations.Length == nativeAllocations.GetArrayLength(), "Episode Two Part One heap allocation count differs from native import.");
        using IncrementalHash nativeDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        nativeDigest.AppendData(expectedData);
        Span<byte> word = stackalloc byte[2];
        byte[] actualData = actual.Player.Data.ToArray();
        int allocationIndex = 0;
        for (int index = 0; index < allocations.Length; index++)
        {
            (ushort handle, byte[] record) = allocations[index];
            JsonElement expected = nativeAllocations[index];
            int pointer = expected.GetProperty("pointer").GetInt32();
            Require(handle == expected.GetProperty("handle").GetUInt16() &&
                    record.Length == expected.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"Episode Two Part One heap record {handle:x4} differs from native import.");
            Require(handle == 0x6000 + allocationIndex * 2 && pointer == 0x7000 + allocationIndex * 0x200,
                "Episode Two Part One native LocalAlloc layout changed.");
            BinaryPrimitives.WriteUInt16LittleEndian(word, handle); nativeDigest.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, checked((ushort)record.Length)); nativeDigest.AppendData(word);
            nativeDigest.AppendData(record);
            expectedData.AsSpan(handle, 2).Clear(); expectedData.AsSpan(pointer, record.Length).Clear();
            actualData.AsSpan(handle, 2).Clear(); actualData.AsSpan(pointer, record.Length).Clear();
            allocationIndex++;
        }
        Require(Convert.ToHexStringLower(nativeDigest.GetHashAndReset()) == NativeResultHash &&
                root.GetProperty("resultSha256").GetString() == NativeResultHash,
            "Episode Two Part One raw native result digest changed.");

        byte[] originalData = games[1].Data(games[1].Segments[27]);
        JsonElement loaderChanges = root.GetProperty("dataSegmentLoaderChanges");
        foreach (JsonElement change in loaderChanges.EnumerateArray())
        {
            int offset = change.GetProperty("offset").GetInt32();
            Require(offset >= 0 && offset < originalData.Length && originalData[offset] == change.GetProperty("original").GetByte() &&
                    expectedData[offset] == change.GetProperty("loaded").GetByte(),
                "Episode Two Part One data-segment relocation fixture changed.");
            expectedData[offset] = originalData[offset]; actualData[offset] = originalData[offset];
        }
        (int Offset, int Length)[] nativeOnlyRanges = [
            (0x4186, 0x1A), (0x4E2A, 2), (0x4EF4, 0x2C), (0xF000, 0x1000),
        ];
        JsonElement nativeOnly = root.GetProperty("nativeOnlyRanges");
        Require(nativeOnly.GetArrayLength() == nativeOnlyRanges.Length, "Episode Two Part One native-only range count changed.");
        for (int index = 0; index < nativeOnlyRanges.Length; index++)
        {
            (int offset, int length) = nativeOnlyRanges[index];
            Require(nativeOnly[index].GetProperty("offset").GetInt32() == offset &&
                    nativeOnly[index].GetProperty("length").GetInt32() == length,
                "Episode Two Part One native-only presentation or stack range changed.");
            expectedData.AsSpan(offset, length).Clear(); actualData.AsSpan(offset, length).Clear();
        }
        for (int offset = 0; offset < expectedData.Length; offset++)
            Require(actualData[offset] == expectedData[offset],
                $"Episode Two Part One imported game state differs from native at 0x{offset:x4}: expected {expectedData[offset]:x2}, actual {actualData[offset]:x2}.");
        using IncrementalHash resultDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        resultDigest.AppendData(actualData);
        foreach ((ushort handle, byte[] record) in allocations)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(word, handle); resultDigest.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, checked((ushort)record.Length)); resultDigest.AppendData(word);
            resultDigest.AppendData(record);
        }
        Require(Convert.ToHexStringLower(resultDigest.GetHashAndReset()) == ComparableStateHash &&
                root.GetProperty("comparableStateSha256").GetString() == ComparableStateHash,
            "Episode Two Part One imported game-state and heap digest differs from native execution.");

        var session = new EpisodeTwoStartSession(games[1], actual, showPartOneStory: true);
        EpisodeTwoSessionSnapshot state = session.Snapshot();
        Require(state.Level == 0 && state.Width == 48 && state.Height == 48 && state.X == 28 && state.Y == 23 &&
                state.Health == 10 && state.MaximumHealth == 10 && state.Mana == 5 && state.MaximumMana == 5,
            "Episode Two imported player session differs from the native level-zero start.");
        Reject(() => _ = session.Move(1), "Continue the story before moving.");
        JsonElement story = root.GetProperty("importedStory");
        Require(story.GetProperty("startupState").GetProperty("mode").GetString() == "0100" &&
                actual.Player.Data[0x4FCE] == 1,
            "Episode Two imported startup mode differs from the native Part One route.");
        byte[] storyResource = games[1].Data(games[1].Resources.Single(resource => resource.Type == "custom-260" && resource.Name == "1"));
        Require(story.GetProperty("page").GetUInt16() == 1 &&
                Convert.ToHexStringLower(SHA256.HashData(storyResource)) == story.GetProperty("resourceSha256").GetString() &&
                storyResource.Length == story.GetProperty("resourceLength").GetInt32(),
            "Episode Two imported story page resource changed.");
        Require(story.GetProperty("historyBefore").GetString() == "0000000000000000" &&
                story.GetProperty("historyAfter").GetString() == "0001000000000000" &&
                state.Story is { Page: 1, HasNext: false } && state.Story.Text == story.GetProperty("pageText").GetString() &&
                Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.Latin1.GetBytes(state.Story.Text))) == story.GetProperty("pageTextSha256").GetString() &&
                actual.Player.Data.AsSpan(0x4E34, 8).SequenceEqual(Convert.FromHexString(story.GetProperty("historyAfter").GetString()!)),
            "Episode Two Part One import story text or page-history state differs from native execution.");
        JsonElement pageCalls = story.GetProperty("pageCalls");
        string[] expectedPageCalls = ["FINDRESOURCE", "LOADRESOURCE", "LOCKRESOURCE", "GETDC", "GLOBALUNLOCK", "CREATEWINDOW", "ENABLEWINDOW"];
        Require(pageCalls.GetArrayLength() == expectedPageCalls.Length &&
                pageCalls.EnumerateArray().Select(call => call.GetProperty("name").GetString()).SequenceEqual(expectedPageCalls) &&
                pageCalls[0].GetProperty("arguments").EnumerateArray().Select(argument => argument.GetUInt16()).SequenceEqual(new ushort[] { 260, 0, 1, 0, 0 }),
            "Episode Two Part One import did not follow the native page-1 resource/window path.");
        Require(session.AdvanceStory().Story is null && actual.Player.Data[0x4E35] == 1 && actual.Player.Data[0x4FCE] == 1,
            "Episode Two imported story did not close while retaining the native page-history bit.");
        JsonElement firstStep = story.GetProperty("firstStep");
        EpisodeTwoMoveResult moved = session.Move(firstStep.GetProperty("action").GetUInt16());
        Require(firstStep.GetProperty("action").GetUInt16() == 1 && moved.Moved && moved.State.X == 28 && moved.State.Y == 22 &&
                moved.State.Clock == 25 && moved.State.Story is null,
            "Episode Two imported character did not take the recovered first ordinary step after page 1 closes.");
        JsonElement nativeStepState = firstStep.GetProperty("state");
        foreach ((string name, int offset, int length) in MovementRanges)
            Require(actual.Player.Data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(nativeStepState.GetProperty(name).GetString()!)),
                $"Episode Two imported first-step {name} differs from native execution.");
        string movedMapHash = Convert.ToHexStringLower(SHA256.HashData(actual.Player.Data.AsSpan(0x0CF2, 0x3000)));
        Require(movedMapHash == firstStep.GetProperty("mapSha256").GetString() &&
                movedMapHash == story.GetProperty("startupMapSha256").GetString(),
            "Episode Two imported first movement changed the map or differs from native execution.");
        JsonElement movementCalls = firstStep.GetProperty("userCalls");
        Require(movementCalls.GetArrayLength() == 2 && movementCalls[0].GetProperty("name").GetString() == "SETRECT" &&
                movementCalls[1].GetProperty("name").GetString() == "INVALIDATERECT" &&
                movementCalls[0].GetProperty("arguments").EnumerateArray().Select(argument => argument.GetUInt16())
                    .SequenceEqual(new ushort[] { 768, 960, 672, 864, 57296, 53248 }) &&
                movementCalls[1].GetProperty("arguments").EnumerateArray().Select(argument => argument.GetUInt16())
                    .SequenceEqual(new ushort[] { 0, 57296, 53248, 0 }),
            "Episode Two imported first-step native redraw calls changed.");

        JsonElement modeOneConnector = root.GetProperty("mode1Connector");
        JsonElement approachActions = modeOneConnector.GetProperty("approachActions");
        JsonElement approach = modeOneConnector.GetProperty("approach");
        Require(approachActions.GetArrayLength() == approach.GetArrayLength(),
            "Episode Two mode1 connector route and native movement trace lengths differ.");
        for (int i = 0; i < approachActions.GetArrayLength(); i++)
        {
            ushort action = approachActions[i].GetUInt16();
            EpisodeTwoMoveResult step = session.Move(action);
            JsonElement native = approach[i];
            Require(step.Moved && step.State.Level == 0 && step.State.X == Convert.ToByte(native.GetProperty("focusAndHistory").GetString()![2..4], 16) &&
                    step.State.Y == Convert.ToByte(native.GetProperty("focusAndHistory").GetString()![0..2], 16),
                $"Episode Two mode1 connector route step {i + 1} did not reach the native focus.");
            foreach ((string name, int offset, int length) in MovementRanges)
                Require(actual.Player.Data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(native.GetProperty("state").GetProperty(name).GetString()!)),
                    $"Episode Two mode1 connector route step {i + 1} {name} differs from native execution.");
            string stepMapHash = Convert.ToHexStringLower(SHA256.HashData(actual.Player.Data.AsSpan(0x0CF2, 0x3000)));
            Require(stepMapHash == native.GetProperty("mapSha256").GetString(),
                $"Episode Two mode1 connector route step {i + 1} map differs from native execution.");
        }
        Require(actual.Player.Data[0x4E22] == 1 && actual.Player.Data[0x4E23] == 20,
            "Episode Two mode1 connector route did not arrive at (20,1).");
        byte[] nativeCacheInput = Convert.FromHexString(modeOneConnector.GetProperty("preTransitionData").GetString()!);
        Require(actual.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeCacheInput.AsSpan(0x0CF2, 0x3000)) &&
                actual.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(nativeCacheInput.AsSpan(0x4A66, 512)) &&
                actual.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(nativeCacheInput.AsSpan(0x3D0A, 4)),
            "Prepared imported mode1 cache input differs from the captured native connector source.");
        byte[] managedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(session.World);
        byte[] nativeCache = Convert.FromHexString(modeOneConnector.GetProperty("cacheBytes").GetString()!);
        Require(nativeCache.Length == 2026 && Convert.ToHexStringLower(SHA256.HashData(nativeCache)) == modeOneConnector.GetProperty("cacheSha256").GetString() &&
                managedCache.AsSpan().SequenceEqual(nativeCache),
            $"C2 imported mode1 level-zero cache differs from native 1098:1d8e ({managedCache.Length} vs {nativeCache.Length} bytes).");

        foreach (JsonProperty nativeSlice in modeOneConnector.GetProperty("transitionInstructionSlices").EnumerateObject())
        {
            JsonElement info = nativeSlice.Value;
            byte[] nativeCode = games[1].Data(games[1].Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= nativeCode.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(nativeCode.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"Episode Two imported connector instruction slice {nativeSlice.Name} changed.");
        }

        EpisodeTwoMoveResult importedEntry = session.Move(1);
        RecoveredEpisodeTwoStartWorld importedLevelOne = session.World;
        byte[] importedData = importedLevelOne.Player.Data;
        byte[] nativeAfter = Convert.FromHexString(modeOneConnector.GetProperty("dataSegment").GetString()!);
        byte[] nativeLevelOneMap = Convert.FromHexString(modeOneConnector.GetProperty("dataSegment").GetString()!).AsSpan(0x0CF2, 0x3000).ToArray();
        RecoveredEpisodeTwoStartArea importedArea = EpisodeTwoStartAreaRecovery.Read(games[1], 1);
        Require(modeOneConnector.GetProperty("resultSha256").GetString() == ImportedConnectorResultHash,
            "C2 native imported mode1 connector digest changed.");
        Require(importedEntry.Moved && importedEntry.State.Level == 1 && importedEntry.State.Width == 64 &&
                importedEntry.State.Height == 40 && importedEntry.State.X == 51 && importedEntry.State.Y == 39 &&
                importedEntry.State.Objects.Length == 2 && session.LevelZeroCache is not null &&
                session.LevelZeroCache.AsSpan().SequenceEqual(nativeCache) &&
                nativeLevelOneMap.AsSpan().SequenceEqual(importedArea.Map) &&
                BinaryPrimitives.ReadUInt16LittleEndian(importedData.AsSpan(0x3D9C)) != 0 &&
                importedData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeLevelOneMap) &&
                Convert.ToHexStringLower(SHA256.HashData(importedData.AsSpan(0x0CF2, 0x3000))) ==
                "a183673103b60f4cf60a14bb0396a7e1675980e9ce474b0efc6ddba3cfb7f5ec",
            "C2 imported mode1 connector did not enter the native fixed level1 map with its saved level-zero cache.");
        foreach ((string name, int offset, int length) in MovementRanges)
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(importedData.AsSpan(offset, length).SequenceEqual(nativeAfter.AsSpan(offset, length)),
                    $"C2 imported mode1 level1 entry changed native {name}.");
        foreach ((string name, int offset, int length) in new[]
                 { ("level", 0x0096, 2), ("levelDimensions", 0x0388, 4), ("levelTable", 0x3D96, 0x3F0) })
        {
            bool matches = name == "levelTable"
                ? importedData.AsSpan(offset, 6).SequenceEqual(nativeAfter.AsSpan(offset, 6)) &&
                  importedData.AsSpan(offset + 8, length - 8).SequenceEqual(nativeAfter.AsSpan(offset + 8, length - 8))
                : importedData.AsSpan(offset, length).SequenceEqual(nativeAfter.AsSpan(offset, length));
            Require(matches, $"C2 imported mode1 level1 entry changed native {name}.");
        }
        var importedAllocations = importedLevelOne.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(importedLevelOne.ObjectHandles.Select(item => (Handle: item.Value, Record: importedLevelOne.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement importedNativeAllocations = modeOneConnector.GetProperty("allocations");
        Require(importedAllocations.Length == importedNativeAllocations.GetArrayLength(),
            "C2 imported mode1 level1 heap allocation count differs from native.");
        using IncrementalHash importedConnectorDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        importedConnectorDigest.AppendData(nativeCacheInput);
        importedConnectorDigest.AppendData(nativeAfter);
        importedConnectorDigest.AppendData(nativeCache);
        Span<byte> importedAllocationHeader = stackalloc byte[4];
        for (int i = 0; i < importedAllocations.Length; i++)
        {
            (ushort handle, byte[] record) = importedAllocations[i];
            JsonElement nativeAllocation = importedNativeAllocations[i];
            Require(handle == nativeAllocation.GetProperty("handle").GetUInt16() &&
                    record.Length == nativeAllocation.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(nativeAllocation.GetProperty("hex").GetString()!)),
                $"C2 imported mode1 level1 allocation {handle:x4} differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(importedAllocationHeader, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(importedAllocationHeader[2..], checked((ushort)record.Length));
            importedConnectorDigest.AppendData(importedAllocationHeader);
            importedConnectorDigest.AppendData(record);
        }
        AppendJson(importedConnectorDigest, modeOneConnector.GetProperty("userCalls"));
        Require(Convert.ToHexStringLower(importedConnectorDigest.GetHashAndReset()) == ImportedConnectorResultHash,
            "C2 native imported mode1 connector state, cache, calls or heap digest changed.");

        var reloaded = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], session.EncodeApplicationSave());
        var corridor = new EpisodeTwoStartSession(games[1], reloaded, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, coldStartConnector: true);
        JsonElement importedSteps = modeOneConnector.GetProperty("levelOneSteps");
        Require(importedSteps.GetArrayLength() == 10, "C2 imported mode1 level1 corridor fixture length changed.");
        using IncrementalHash importedMovementDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        importedMovementDigest.AppendData(Convert.FromHexString(modeOneConnector.GetProperty("resultSha256").GetString()!));
        Span<byte> importedActionHeader = stackalloc byte[3];
        for (int i = 0; i < importedSteps.GetArrayLength(); i++)
        {
            JsonElement nativeStep = importedSteps[i];
            ushort action = nativeStep.GetProperty("action").GetUInt16();
            byte nativeReturn = nativeStep.GetProperty("nativeReturn").GetByte();
            Require(action == 1 && nativeReturn == (i < 9 ? 1 : 0),
                $"C2 imported mode1 native level1 movement result {i} changed.");
            EpisodeTwoMoveResult step = session.Move(action);
            Require(corridor.Move(action).Moved == step.Moved &&
                    corridor.EncodeApplicationSave().AsSpan().SequenceEqual(session.EncodeApplicationSave()),
                $"C2 level1 restart diverged at corridor step {i}.");
            Require(step.Moved == (nativeReturn == 1),
                $"C2 imported mode1 level1 movement result {i} differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(importedActionHeader, action);
            importedActionHeader[2] = nativeReturn;
            importedMovementDigest.AppendData(importedActionHeader);
            foreach ((string name, int offset, int length) in MovementRanges)
            {
                byte[] nativeState = Convert.FromHexString(nativeStep.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(session.World.Player.Data.AsSpan(offset, length).SequenceEqual(nativeState),
                        $"C2 imported mode1 level1 movement step {i} changed native {name}.");
                importedMovementDigest.AppendData(nativeState);
            }
            JsonElement nativeCalls = nativeStep.GetProperty("userCalls");
            AppendJson(importedMovementDigest, nativeCalls);
            string mapHash = Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0x0CF2, 0x3000)));
            Require(mapHash == nativeStep.GetProperty("mapSha256").GetString(),
                $"C2 imported mode1 level1 movement step {i} changed the native map.");
            importedMovementDigest.AppendData(Convert.FromHexString(nativeStep.GetProperty("mapSha256").GetString()!));
        }
        Require(Convert.ToHexStringLower(importedMovementDigest.GetHashAndReset()) ==
                ImportedLevelOneMovementHash &&
                modeOneConnector.GetProperty("levelOneMovementResultSha256").GetString() == ImportedLevelOneMovementHash &&
                session.Snapshot().X == 51 && session.Snapshot().Y == 30 && session.World.MapObjects.Count == 2,
            "C2 imported mode1 level1 corridor movement digest or final player state changed.");
        RunImportedLevelTwoConnector(games, completed, modeOneConnector, root.GetProperty("mode1LevelTwoConnector"));

        var unsupportedMode = new EpisodeTwoStartSession(games[1], [45, 45, 45, 45]);
        unsupportedMode.World.Player.Data[0x4FCE] = 2;
        byte[] beforeUnsupportedMode = unsupportedMode.World.Player.Data.ToArray();
        Reject(() => _ = unsupportedMode.Move(1), "C2 movement with a pending world scheduler or unsupported mode is not recovered.");
        Require(unsupportedMode.World.Player.Data.AsSpan().SequenceEqual(beforeUnsupportedMode),
            "Episode Two movement changed native state before refusing an unsupported mode.");
        Console.WriteLine("PASS Episode II Part One import: completed-save gate, 64K state, page-1 story, imported mode1 cache transitions, level1 corridor, level2 connector, 45 corridor/hallway moves and the 59-action Ogre/Creeper route through the captured Creeper death match native; later movement remains guarded.");
    }

    static void RunImportedLevelTwoConnector(NeImage[] games, byte[] completed, JsonElement modeOneConnector, JsonElement native)
    {
        var imported = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], completed);
        var session = new EpisodeTwoStartSession(games[1], imported, showPartOneStory: true);
        session.AdvanceStory();
        Require(session.Move(1).Moved, "C2 imported first movement step was refused before the level-one route.");
        JsonElement connectorActions = modeOneConnector.GetProperty("approachActions");
        JsonElement connectorApproach = modeOneConnector.GetProperty("approach");
        for (int i = 0; i < connectorActions.GetArrayLength(); i++)
        {
            EpisodeTwoMoveResult step = session.Move(connectorActions[i].GetUInt16());
            JsonElement expected = connectorApproach[i];
            Require(step.Moved, $"C2 imported level-zero connector route step {i + 1} was refused.");
            foreach ((string name, int offset, int length) in MovementRanges)
                Require(session.World.Player.Data.AsSpan(offset, length).SequenceEqual(
                            Convert.FromHexString(expected.GetProperty("state").GetProperty(name).GetString()!)),
                    $"C2 imported level-zero connector route step {i + 1} changed native {name}.");
            Require(Convert.ToHexStringLower(SHA256.HashData(session.World.Player.Data.AsSpan(0x0CF2, 0x3000))) ==
                    expected.GetProperty("mapSha256").GetString(),
                $"C2 imported level-zero connector route step {i + 1} changed the native map.");
        }

        byte[] expectedLevelZeroCache = Convert.FromHexString(modeOneConnector.GetProperty("cacheBytes").GetString()!);
        EpisodeTwoMoveResult levelOneEntry = session.Move(1);
        Require(levelOneEntry.Moved && levelOneEntry.State.Level == 1 && levelOneEntry.State.X == 51 &&
                levelOneEntry.State.Y == 39 && session.LevelZeroCache is not null &&
                session.LevelZeroCache.AsSpan().SequenceEqual(expectedLevelZeroCache),
            "C2 imported level-zero connector did not enter level one with its native cache.");

        foreach (JsonProperty slice in native.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] code = games[1].Data(games[1].Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= code.Length &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == info.GetProperty("sha256").GetString(),
                $"C2 imported level-two instruction slice {slice.Name} changed.");
        }

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> actionBytes = stackalloc byte[2];
        foreach (JsonElement routeStep in native.GetProperty("approach").EnumerateArray())
        {
            ushort action = routeStep.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult step = session.Move(action);
            Require(step.Moved, "C2 imported level-one approach to its level-two connector was refused.");
            byte[] stepData = session.World.Player.Data;
            BinaryPrimitives.WriteUInt16LittleEndian(actionBytes, action);
            digest.AppendData(actionBytes);
            foreach ((string name, int offset, int length) in MovementRanges)
            {
                byte[] expected = Convert.FromHexString(routeStep.GetProperty("state").GetProperty(name).GetString()!);
                if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                    Require(stepData.AsSpan(offset, length).SequenceEqual(expected),
                        $"C2 imported level-one connector approach changed native {name}.");
                digest.AppendData(expected);
            }
            foreach ((string name, int offset, int length) in CalendarEffectRanges)
            {
                byte[] expected = Convert.FromHexString(routeStep.GetProperty("calendarEffects").GetProperty(name).GetString()!);
                Require(stepData.AsSpan(offset, length).SequenceEqual(expected),
                    $"C2 imported level-one connector approach changed native {name}.");
                digest.AppendData(expected);
            }
            AppendJson(digest, routeStep.GetProperty("userCalls"));
            string mapHash = Convert.ToHexStringLower(SHA256.HashData(stepData.AsSpan(0x0CF2, 0x3000)));
            Require(mapHash == routeStep.GetProperty("mapSha256").GetString(),
                "C2 imported level-one connector approach changed the native map.");
            digest.AppendData(Convert.FromHexString(routeStep.GetProperty("mapSha256").GetString()!));
        }

        Require(session.World.Player.Data[0x4E22] == 1 && session.World.Player.Data[0x4E23] == 12 &&
                session.World.Player.Data[0x0CF2 + 12 * 3] == 0x8E &&
                session.World.Player.Data[0x0CF2 + 12 * 3 + 1] == 7 &&
                session.World.Player.Data[0x0CF2 + 12 * 3 + 2] == 1,
            "C2 imported level-one connector route did not reach the captured object1 entry.");
        byte[] expectedLevelOneCache = Convert.FromHexString(native.GetProperty("cacheBytes").GetString()!);
        byte[] actualLevelOneCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(session.World);
        Require(actualLevelOneCache.AsSpan().SequenceEqual(expectedLevelOneCache) &&
                Convert.ToHexStringLower(SHA256.HashData(actualLevelOneCache)) == native.GetProperty("cacheSha256").GetString(),
            "C2 imported level-one cache differs from native execution.");

        byte[] beforeTransition = Convert.FromHexString(native.GetProperty("preTransitionData").GetString()!);
        byte[] afterTransition = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Require(beforeTransition.Length == 0x10000 && afterTransition.Length == 0x10000 &&
                Convert.ToHexStringLower(SHA256.HashData(afterTransition)) == native.GetProperty("dataSegmentSha256").GetString(),
            "C2 imported level-two transition data fixture changed.");
        EpisodeTwoMoveResult levelTwoEntry = session.Move(1);
        byte[] data = session.World.Player.Data;
        JsonElement expectedState = native.GetProperty("state");
        Require(levelTwoEntry.Moved && levelTwoEntry.State.Level == 2 && levelTwoEntry.State.Width == 25 &&
                levelTwoEntry.State.Height == 25 && levelTwoEntry.State.X == 12 && levelTwoEntry.State.Y == 24,
            "C2 imported object1 connector did not enter the captured level-two start.");
        foreach ((string name, int offset, int length) in MovementRanges)
            if (name is not ("viewX" or "viewY" or "viewRight" or "viewBottom"))
                Require(data.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(expectedState.GetProperty(name).GetString()!)),
                    $"C2 imported level-two entry changed native {name}.");
        Require(data.AsSpan(0x0096, 2).SequenceEqual(Convert.FromHexString(expectedState.GetProperty("level").GetString()!)) &&
                data.AsSpan(0x0388, 4).SequenceEqual(Convert.FromHexString(expectedState.GetProperty("levelDimensions").GetString()!)),
            "C2 imported level-two entry changed native level metadata.");
        byte[] expectedMap = Convert.FromHexString(native.GetProperty("map").GetString()!);
        Require(expectedMap.Length == 0x3000 &&
                Convert.ToHexStringLower(SHA256.HashData(expectedMap)) == native.GetProperty("mapSha256").GetString(),
            "C2 imported level-two map fixture changed.");
        for (int i = 0; i < expectedMap.Length; i++)
            Require(data[0x0CF2 + i] == expectedMap[i],
                $"C2 imported level-two map differs from native at 0x{i:x4}: expected {expectedMap[i]:x2}, actual {data[0x0CF2 + i]:x2}.");

        byte[] expectedLevelTable = Convert.FromHexString(expectedState.GetProperty("levelTable").GetString()!);
        Require(expectedLevelTable.Length == 0x3F0 &&
                data.AsSpan(0x3D96, 6).SequenceEqual(expectedLevelTable.AsSpan(0, 6)) &&
                data.AsSpan(0x3D9E, 0x22).SequenceEqual(expectedLevelTable.AsSpan(8, 0x22)) &&
                data.AsSpan(0x3DC2, 0x3F0 - 0x2C).SequenceEqual(expectedLevelTable.AsSpan(0x2C, 0x3F0 - 0x2C)) &&
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3D9C)) != 0 &&
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3DC0)) != 0 &&
                session.LevelOneCache is not null && session.LevelOneCache.AsSpan().SequenceEqual(expectedLevelOneCache),
            "C2 imported level-two entry changed native level table state or failed to retain both cache blocks.");

        var allocations = session.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
            .Concat(session.World.ObjectHandles.Select(item => (Handle: item.Value, Record: session.World.MapObjects[item.Key])))
            .OrderBy(item => item.Handle).ToArray();
        JsonElement nativeAllocations = native.GetProperty("allocations");
        Require(allocations.Length == nativeAllocations.GetArrayLength(), "C2 imported level-two heap allocation count differs from native.");
        digest.AppendData(beforeTransition);
        digest.AppendData(afterTransition);
        digest.AppendData(expectedLevelOneCache);
        AppendJson(digest, native.GetProperty("userCalls"));
        Span<byte> allocationHeader = stackalloc byte[4];
        for (int i = 0; i < allocations.Length; i++)
        {
            (ushort handle, byte[] record) = allocations[i];
            JsonElement expected = nativeAllocations[i];
            Require(handle == expected.GetProperty("handle").GetUInt16() &&
                    record.Length == expected.GetProperty("length").GetInt32() &&
                    record.AsSpan().SequenceEqual(Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 imported level-two heap allocation {handle:x4} differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader[2..], checked((ushort)record.Length));
            digest.AppendData(allocationHeader);
            digest.AppendData(record);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == ImportedLevelTwoConnectorHash &&
                native.GetProperty("resultSha256").GetString() == ImportedLevelTwoConnectorHash,
            "C2 imported level-two route, entry state or heap digest changed.");
        CheckImportedModeOneLevelTwoMovement(session, native.GetProperty("movementAfterEntry"));
        CheckImportedModeOneLevelTwoEncounter(session, native.GetProperty("encounterAfterCorridor"));
    }

    static void CheckImportedModeOneLevelTwoMovement(EpisodeTwoStartSession session, JsonElement native)
    {
        Require(native.GetProperty("resultSha256").GetString() == ImportedLevelTwoMovementHash &&
                native.GetProperty("steps").GetArrayLength() == 46,
            "C2 imported mode1 level-two movement fixture changed.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(ImportedLevelTwoConnectorHash));
        Span<byte> actionResult = stackalloc byte[3];
        Span<byte> allocationHeader = stackalloc byte[4];
        foreach (JsonElement expected in native.GetProperty("steps").EnumerateArray())
        {
            byte[] beforeNoOp = session.World.Player.Data.ToArray();
            ushort action = expected.GetProperty("action").GetUInt16();
            bool expectedMoved = expected.GetProperty("nativeReturn").GetByte() == 1;
            EpisodeTwoMoveResult actual = session.Move(action);
            Require(actual.Moved == expectedMoved,
                $"C2 imported mode1 level-two action {action} movement result differs from native.");
            BinaryPrimitives.WriteUInt16LittleEndian(actionResult, action);
            actionResult[2] = expectedMoved ? (byte)1 : (byte)0;
            digest.AppendData(actionResult);
            byte[] data = session.World.Player.Data;
            if (!expectedMoved)
                Require(data.AsSpan().SequenceEqual(beforeNoOp), "C2 imported level-two wall input changed state before refusing.");

            foreach (JsonProperty range in native.GetProperty("stateRanges").EnumerateObject())
            {
                int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
                byte[] state = Convert.FromHexString(expected.GetProperty("state").GetProperty(range.Name).GetString()!);
                Require(data.AsSpan(offset, length).SequenceEqual(state),
                    $"C2 imported mode1 level-two movement changed native {range.Name}.");
                digest.AppendData(state);
            }
            foreach (JsonProperty range in native.GetProperty("calendarRanges").EnumerateObject())
            {
                int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
                byte[] calendar = Convert.FromHexString(expected.GetProperty("calendarEffects").GetProperty(range.Name).GetString()!);
                Require(data.AsSpan(offset, length).SequenceEqual(calendar),
                    $"C2 imported mode1 level-two movement changed native {range.Name}.");
                digest.AppendData(calendar);
            }
            byte[] map = Convert.FromHexString(expected.GetProperty("map").GetString()!);
            Require(data.AsSpan(0x0CF2, 0x3000).SequenceEqual(map) &&
                    Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) ==
                    expected.GetProperty("mapSha256").GetString(),
                "C2 imported mode1 level-two movement changed the full native map.");

            JsonElement nativeStatus = expected.GetProperty("statusCalls");
            string? expectedMessage = nativeStatus.GetArrayLength() == 0 ? null : nativeStatus[0][1].GetString();
            Require(nativeStatus.GetArrayLength() <= 1 && actual.Message == expectedMessage,
                "C2 imported mode1 level-two movement changed native status text.");

            var allocations = session.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
                .Concat(session.World.ObjectHandles.Select(item => (Handle: item.Value, Record: session.World.MapObjects[item.Key])))
                .OrderBy(item => item.Handle).ToArray();
            JsonElement nativeAllocations = expected.GetProperty("allocations");
            Require(allocations.Length == nativeAllocations.GetArrayLength(),
                "C2 imported mode1 level-two movement changed the native heap allocation count.");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("mapSha256").GetString()!));
            for (int index = 0; index < allocations.Length; index++)
            {
                (ushort handle, byte[] record) = allocations[index];
                JsonElement expectedAllocation = nativeAllocations[index];
                Require(handle == expectedAllocation.GetProperty("handle").GetUInt16() &&
                        record.Length == expectedAllocation.GetProperty("length").GetInt32() &&
                        record.AsSpan().SequenceEqual(Convert.FromHexString(expectedAllocation.GetProperty("hex").GetString()!)),
                    $"C2 imported mode1 level-two movement changed native heap record {handle:x4}.");
                BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader, handle);
                BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader[2..], checked((ushort)record.Length));
                digest.AppendData(allocationHeader);
                digest.AppendData(record);
            }
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == ImportedLevelTwoMovementHash,
            "C2 imported mode1 level-two movement digest changed.");
    }

    static void CheckImportedModeOneLevelTwoEncounter(EpisodeTwoStartSession session, JsonElement native)
    {
        Require(native.GetProperty("resultSha256").GetString() == ImportedLevelTwoEncounterHash &&
                native.GetProperty("steps").GetArrayLength() == 59,
            "C2 imported mode1 level-two Ogre encounter fixture changed.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(ImportedLevelTwoMovementHash));
        Span<byte> actionResult = stackalloc byte[4];
        Span<byte> allocationHeader = stackalloc byte[4];
        foreach (JsonElement expected in native.GetProperty("steps").EnumerateArray())
        {
            ushort action = expected.GetProperty("action").GetUInt16();
            byte nativeReturn = expected.GetProperty("nativeReturn").GetByte();
            bool playerMoved = expected.GetProperty("playerMoved").GetBoolean();
            byte[] beforeMove = session.World.Player.Data.ToArray();
            EpisodeTwoMoveResult actual = session.Move(action);
            Require(actual.Moved == playerMoved,
                $"C2 imported mode1 level-two action {action} movement differs from native coordinates.");
            BinaryPrimitives.WriteUInt16LittleEndian(actionResult, action);
            actionResult[2] = nativeReturn;
            actionResult[3] = playerMoved ? (byte)1 : (byte)0;
            digest.AppendData(actionResult);
            byte[] data = session.World.Player.Data;
            if (!playerMoved)
                Require(data.AsSpan().SequenceEqual(beforeMove),
                    "C2 imported mode1 wall stop changed player state before refusing movement.");

            foreach (JsonProperty range in native.GetProperty("stateRanges").EnumerateObject())
            {
                int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
                byte[] state = Convert.FromHexString(expected.GetProperty("state").GetProperty(range.Name).GetString()!);
                Require(data.AsSpan(offset, length).SequenceEqual(state),
                    $"C2 imported mode1 encounter changed native {range.Name} after action {action}: " +
                    $"{Convert.ToHexString(data.AsSpan(offset, length))}/{Convert.ToHexString(state)}.");
                digest.AppendData(state);
            }
            foreach (JsonProperty range in native.GetProperty("calendarRanges").EnumerateObject())
            {
                int offset = range.Value[0].GetInt32(), length = range.Value[1].GetInt32();
                byte[] calendar = Convert.FromHexString(expected.GetProperty("calendarEffects").GetProperty(range.Name).GetString()!);
                Require(data.AsSpan(offset, length).SequenceEqual(calendar),
                    $"C2 imported mode1 encounter changed native {range.Name} after action {action}: " +
                    $"{Convert.ToHexString(data.AsSpan(offset, length))}/{Convert.ToHexString(calendar)}.");
                digest.AppendData(calendar);
            }
            uint replayRandom = BinaryPrimitives.ReadUInt32LittleEndian(beforeMove.AsSpan(0x4FCA));
            JsonElement nativeRngCalls = expected.GetProperty("rngCalls");
            foreach (JsonElement call in nativeRngCalls.EnumerateArray())
            {
                uint input = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(call.GetProperty("input").GetString()!));
                ushort bound = call.GetProperty("bound").GetUInt16();
                RandomStep roll = EpisodeTwoRandomRules.Next(replayRandom, bound);
                uint output = BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(call.GetProperty("output").GetString()!));
                Require(input == replayRandom && roll.Value == call.GetProperty("value").GetUInt16() && roll.State == output,
                    "C2 imported mode1 encounter RNG calls differ from the native draws.");
                replayRandom = roll.State;
            }
            Require(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA)) == replayRandom,
                "C2 imported mode1 encounter changed RNG outside its captured native calls.");
            AppendJson(digest, nativeRngCalls);
            byte[] map = Convert.FromHexString(expected.GetProperty("map").GetString()!);
            Require(data.AsSpan(0x0CF2, 0x3000).SequenceEqual(map) &&
                    Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) ==
                    expected.GetProperty("mapSha256").GetString(),
                "C2 imported mode1 encounter changed the full native map.");

            JsonElement nativeStatus = expected.GetProperty("statusCalls");
            string? expectedMessage = nativeStatus.GetArrayLength() == 0 ? null : nativeStatus[0][1].GetString();
            Require(nativeStatus.GetArrayLength() <= 1 && actual.Message == expectedMessage,
                "C2 imported mode1 encounter changed native status text.");

            var allocations = session.World.Player.Items.Select(item => (Handle: item.Key, Record: item.Value))
                .Concat(session.World.ObjectHandles.Select(item => (Handle: item.Value, Record: session.World.MapObjects[item.Key])))
                .OrderBy(item => item.Handle).ToArray();
            JsonElement nativeAllocations = expected.GetProperty("allocations");
            Require(allocations.Length == nativeAllocations.GetArrayLength(),
                "C2 imported mode1 encounter changed the native heap allocation count.");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("mapSha256").GetString()!));
            for (int index = 0; index < allocations.Length; index++)
            {
                (ushort handle, byte[] record) = allocations[index];
                JsonElement expectedAllocation = nativeAllocations[index];
                Require(handle == expectedAllocation.GetProperty("handle").GetUInt16() &&
                        record.Length == expectedAllocation.GetProperty("length").GetInt32() &&
                        record.AsSpan().SequenceEqual(Convert.FromHexString(expectedAllocation.GetProperty("hex").GetString()!)),
                    $"C2 imported mode1 encounter changed native heap record {handle:x4}.");
                BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader, handle);
                BinaryPrimitives.WriteUInt16LittleEndian(allocationHeader[2..], checked((ushort)record.Length));
                digest.AppendData(allocationHeader);
                digest.AppendData(record);
            }
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == ImportedLevelTwoEncounterHash,
            "C2 imported mode1 encounter digest changed.");
        Require(session.Snapshot().Health == -1 && session.Snapshot().DeathReason == "Killed by a Carrion Creeper",
            "C2 imported mode1 Carrion Creeper attack differs from its captured lethal result.");
        byte[] beforeDeadMove = session.World.Player.Data.ToArray();
        Reject(() => session.Move(3), "A dead Episode Two character cannot move.");
        Require(session.World.Player.Data.AsSpan().SequenceEqual(beforeDeadMove),
            "C2 imported mode1 movement after the captured Carrion Creeper death changed player state before refusing.");
    }

    static JsonDocument ReadFixture(string path)
    {
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        return JsonDocument.Parse(gzip);
    }

    static void AppendJson(IncrementalHash digest, JsonElement value)
    {
        using var encoded = new MemoryStream();
        using (var writer = new Utf8JsonWriter(encoded)) value.WriteTo(writer);
        digest.AppendData(encoded.GetBuffer().AsSpan(0, (int)encoded.Length));
    }

    static void Reject(Action action, string? message)
    {
        try { action(); }
        catch (NotSupportedException ex) when (message is null || ex.Message == message) { return; }
        throw new InvalidDataException("Episode Two Part One import accepted a guarded save or different source executable.");
    }

    static void RejectInvalid(Action action)
    {
        try { action(); } catch (InvalidDataException) { return; }
        throw new InvalidDataException("Episode Two Part One import accepted a different source executable.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
