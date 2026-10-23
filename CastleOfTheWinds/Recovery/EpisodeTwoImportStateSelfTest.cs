using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoImportStateSelfTest
{
    public static void Run(NeImage[] games)
    {
        const string sourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
        const string saveHash = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419";
        const string resultHash = "6237eb5bf58ce637283f16b4f6c1f12c91a11233f709bedb58052c724e9552ac";
        const string episodeTwoResultHash = "97ba6e0cbfd972bd5dd42edc971b640833be3d803fdff56725da8f23546fe304";
        const string expectedAuxiliaryResultHash = "26dd88c33123918a27acac63dc8538cd022d865dfaaaa3a484ccafcc312ce5ae";
        Require(games[1].Sha256 == sourceHash, "Episode Two import state fixture belongs to a different executable.");
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] save = File.ReadAllBytes(Path.Combine(evidence, "application-save-stream-episode-1.bin"));
        Require(Convert.ToHexStringLower(SHA256.HashData(save)) == saveHash, "Captured Episode I save changed.");
        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidence, "episode-2-import-state-oracle.json")));
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == sourceHash && root.GetProperty("saveSha256").GetString() == saveHash,
            "Episode Two import state oracle identity changed.");

        int stateOffset = BinaryPrimitives.ReadUInt16LittleEndian(save.AsSpan(12));
        ReadOnlySpan<byte> capturedState = save.AsSpan(stateOffset, 64);
        Require(stateOffset == root.GetProperty("stateBlock").GetProperty("saveOffset").GetInt32() &&
                Convert.ToHexStringLower(SHA256.HashData(capturedState)) == root.GetProperty("stateBlock").GetProperty("capturedSha256").GetString(),
            "Episode Two state oracle no longer uses the captured save block.");
        byte[] code = games[1].Data(games[1].Segments[19]);
        JsonElement instructionSlice = root.GetProperty("instructionSlice");
        int start = instructionSlice.GetProperty("startOffset").GetInt32();
        int end = instructionSlice.GetProperty("endOffsetExclusive").GetInt32();
        Require(start == 0x10bf && end == 0x1124 &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(start, end - start))) == instructionSlice.GetProperty("sha256").GetString(),
            "Episode Two save-state transfer instructions changed.");

        byte[] initial = Enumerable.Range(0, 65536).Select(value => (byte)value).ToArray();
        JsonElement fixedFields = root.GetProperty("fixedFields");
        int fixedOffset = fixedFields.GetProperty("saveOffset").GetInt32();
        ReadOnlySpan<byte> capturedFixedFields = save.AsSpan(fixedOffset, 15);
        Require(fixedOffset == 1340 && fixedFields.GetProperty("byteCount").GetInt32() == 15 &&
                Convert.ToHexStringLower(SHA256.HashData(capturedFixedFields)) == fixedFields.GetProperty("capturedSha256").GetString(),
            "Episode Two fixed-field block no longer matches the captured save.");
        JsonElement fixedSlice = root.GetProperty("fixedFieldsInstructionSlice");
        int fixedStart = fixedSlice.GetProperty("startOffset").GetInt32();
        int fixedEnd = fixedSlice.GetProperty("endOffsetExclusive").GetInt32();
        Require(fixedStart == 0x1013 && fixedEnd == 0x1084 &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(fixedStart, fixedEnd - fixedStart))) == fixedSlice.GetProperty("sha256").GetString(),
            "Episode Two fixed-field transfer instructions changed.");

        int[] fixedSites = [0x1022, 0x103f, 0x1059, 0x1076];
        int[] fixedTargets = [0x41f2, 0x3d8c, 0x3d91, 0x3d7c];
        int[] fixedWidths = [3, 5, 1, 6];
        JsonElement fixedReads = fixedFields.GetProperty("events");
        Require(fixedReads.GetArrayLength() == fixedSites.Length && fixedFields.GetProperty("stopOffset").GetInt32() == fixedEnd,
            "Episode Two native fixed-field read trace changed.");
        int fixedCursor = 0;
        for (int i = 0; i < fixedSites.Length; i++)
        {
            JsonElement read = fixedReads[i];
            ReadOnlySpan<byte> bytes = capturedFixedFields.Slice(fixedCursor, fixedWidths[i]);
            Require(read.GetProperty("site").GetInt32() == fixedSites[i] &&
                    read.GetProperty("fileOffset").GetInt32() == fixedCursor &&
                    read.GetProperty("destination").GetInt32() == fixedTargets[i] &&
                    read.GetProperty("itemSize").GetInt32() == fixedWidths[i] && read.GetProperty("count").GetInt32() == 1 &&
                    read.GetProperty("bytes").GetInt32() == fixedWidths[i] &&
                    read.GetProperty("data").GetString() == Convert.ToHexStringLower(bytes),
                "Episode Two native fixed-field read order or target changed.");
            fixedCursor += fixedWidths[i];
        }

        byte[] nativeFixedResult = initial.ToArray();
        foreach (JsonElement delta in fixedFields.GetProperty("delta").EnumerateArray())
            Convert.FromHexString(delta.GetProperty("bytes").GetString()!).CopyTo(nativeFixedResult, delta.GetProperty("offset").GetInt32());
        byte[] managedFixedResult = initial.ToArray();
        EpisodeTwoImportRules.ApplyFixedFields(managedFixedResult, capturedFixedFields);
        string fixedResultHash = fixedFields.GetProperty("dataSha256").GetString()!;
        Require(fixedCursor == capturedFixedFields.Length && managedFixedResult.AsSpan().SequenceEqual(nativeFixedResult) &&
                Convert.ToHexStringLower(SHA256.HashData(managedFixedResult)) == fixedResultHash &&
                fixedResultHash == "8ee717078ec46774f8a0805b0009436f0a86d8d2a0fc9bd9a5da007ff3fcfd15",
            "Episode Two Part One fixed-field transfer differs from the native result.");

        byte[] oversizedFixedFields = new byte[16];
        capturedFixedFields.CopyTo(oversizedFixedFields);
        foreach (byte[] invalidBlock in new[] { capturedFixedFields[..14].ToArray(), oversizedFixedFields })
        {
            byte[] unchangedFields = initial.ToArray();
            bool refused = false;
            try { EpisodeTwoImportRules.ApplyFixedFields(unchangedFields, invalidBlock); }
            catch (InvalidDataException) { refused = true; }
            Require(refused && unchangedFields.AsSpan().SequenceEqual(initial), "An invalid Episode Two fixed-field block did not refuse before mutation.");
        }
        byte[] shortFixedData = initial[..^1];
        bool refusedShortFixedData = false;
        try { EpisodeTwoImportRules.ApplyFixedFields(shortFixedData, capturedFixedFields); }
        catch (ArgumentException) { refusedShortFixedData = true; }
        Require(refusedShortFixedData && shortFixedData.AsSpan().SequenceEqual(initial.AsSpan(0, shortFixedData.Length)),
            "An invalid Episode Two fixed-field data segment did not refuse before mutation.");

        ItemStore StoreFor(byte[] data, ushort next = 0x6000)
        {
            var player = new RecoveredStartingPlayer(data, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
            var world = new RecoveredOpeningGame(player, 1, 1, new Dictionary<byte, byte[]>());
            return new ItemStore(world, games[0], next);
        }
        byte[] deltaHeader = new byte[4];
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int traces = 0;
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] state = Convert.FromHexString(trace.GetProperty("stateBlock").GetString()!);
            digest.AppendData(state);
            Require(state.Length == 64 && trace.GetProperty("stopOffset").GetInt32() == 0x1124,
                "Native Part One state-transfer trace has an invalid input or endpoint.");
            if (trace.GetProperty("case").GetString() == "captured-save-state")
                Require(state.AsSpan().SequenceEqual(capturedState), "Captured state trace differs from the native save block.");

            byte[] expected = initial.ToArray();
            foreach (JsonElement delta in trace.GetProperty("delta").EnumerateArray())
            {
                int offset = delta.GetProperty("offset").GetInt32();
                byte[] bytes = Convert.FromHexString(delta.GetProperty("bytes").GetString()!);
                BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader, checked((ushort)offset));
                BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader.AsSpan(2), checked((ushort)bytes.Length));
                digest.AppendData(deltaHeader); digest.AppendData(bytes);
                bytes.CopyTo(expected, offset);
            }
            digest.AppendData(new byte[] { 0xff, 0xff });
            byte[] actual = initial.ToArray();
            EpisodeTwoImportRules.ApplyStateBlock(actual, state, partOne: true);
            Require(actual.AsSpan().SequenceEqual(expected), $"Episode Two Part One field transfer differs for {trace.GetProperty("case").GetString()}.");
            traces++;
        }
        string nativeResultHash = root.GetProperty("nativeResultSha256").GetString()!;
        Require(traces == 3 && Convert.ToHexStringLower(digest.GetHashAndReset()) == nativeResultHash && nativeResultHash == resultHash,
            "Episode Two Part One native state results differ from the pinned fixture.");

        using IncrementalHash episodeTwoDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> episodeTwoDeltaHeader = stackalloc byte[4];
        int episodeTwoTraces = 0;
        foreach (JsonElement trace in root.GetProperty("partTwoTraces").EnumerateArray())
        {
            string caseName = trace.GetProperty("case").GetString()!;
            byte[] state = Convert.FromHexString(trace.GetProperty("stateBlock").GetString()!);
            Require(caseName.StartsWith("synthetic-episode-two-", StringComparison.Ordinal) && state.Length == 64 &&
                    trace.GetProperty("stopOffset").GetInt32() == 0x1124,
                "Native Episode II state-transfer trace has an invalid input or endpoint.");
            episodeTwoDigest.AppendData(state);
            byte[] expected = initial.ToArray();
            foreach (JsonElement delta in trace.GetProperty("delta").EnumerateArray())
            {
                int offset = delta.GetProperty("offset").GetInt32();
                byte[] bytes = Convert.FromHexString(delta.GetProperty("bytes").GetString()!);
                BinaryPrimitives.WriteUInt16LittleEndian(episodeTwoDeltaHeader, checked((ushort)offset));
                BinaryPrimitives.WriteUInt16LittleEndian(episodeTwoDeltaHeader[2..], checked((ushort)bytes.Length));
                episodeTwoDigest.AppendData(episodeTwoDeltaHeader); episodeTwoDigest.AppendData(bytes);
                bytes.CopyTo(expected, offset);
            }
            episodeTwoDigest.AppendData(new byte[] { 0xff, 0xff });
            byte[] actual = initial.ToArray();
            EpisodeTwoImportRules.ApplyStateBlock(actual, state, partOne: false);
            Require(actual.AsSpan().SequenceEqual(expected), $"Episode Two save-state transfer differs for {caseName}.");
            episodeTwoTraces++;
        }
        string nativeEpisodeTwoHash = root.GetProperty("partTwoNativeResultSha256").GetString()!;
        Require(episodeTwoTraces == 2 && Convert.ToHexStringLower(episodeTwoDigest.GetHashAndReset()) == nativeEpisodeTwoHash &&
                nativeEpisodeTwoHash == episodeTwoResultHash,
            "Episode Two native save-state results differ from the pinned fixture.");

        JsonElement auxiliaryBlock = root.GetProperty("auxiliaryBlock");
        int auxiliaryOffset = auxiliaryBlock.GetProperty("saveOffset").GetInt32();
        ReadOnlySpan<byte> capturedAuxiliary = save.AsSpan(stateOffset + 64, 12);
        Require(auxiliaryOffset == stateOffset + 64 && auxiliaryOffset == 1419 &&
                auxiliaryBlock.GetProperty("byteCount").GetInt32() == 12 &&
                Convert.ToHexStringLower(SHA256.HashData(capturedAuxiliary)) == auxiliaryBlock.GetProperty("capturedSha256").GetString(),
            "Episode Two auxiliary block no longer follows the captured 64-byte state block.");
        JsonElement auxiliarySlice = root.GetProperty("auxiliaryInstructionSlice");
        int auxiliaryStart = auxiliarySlice.GetProperty("startOffset").GetInt32();
        int auxiliaryEnd = auxiliarySlice.GetProperty("endOffsetExclusive").GetInt32();
        Require(auxiliaryStart == 0x1141 && auxiliaryEnd == 0x1209 &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(auxiliaryStart, auxiliaryEnd - auxiliaryStart))) == auxiliarySlice.GetProperty("sha256").GetString(),
            "Episode Two auxiliary-list instruction slice changed.");

        using IncrementalHash auxiliaryDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int auxiliaryTraces = 0;
        foreach (JsonElement trace in root.GetProperty("auxiliaryListTraces").EnumerateArray())
        {
            string caseName = trace.GetProperty("case").GetString()!;
            byte[] stream = Convert.FromHexString(trace.GetProperty("stream").GetString()!);
            Require(stream.Length >= 12 && trace.GetProperty("stopOffset").GetInt32() == 0x1209,
                "Native Episode Two auxiliary-list trace has an invalid input or endpoint.");
            if (caseName == "captured-empty-auxiliary-list")
                Require(stream.AsSpan().SequenceEqual(capturedAuxiliary), "Captured auxiliary trace differs from the native save block.");

            JsonElement events = trace.GetProperty("events");
            int eventIndex = 0, fileCursor = 0, allocationCount = 0;
            void CheckRead(int buffer, int size, int count)
            {
                JsonElement read = events[eventIndex++];
                byte[] expectedBytes = stream.AsSpan(fileCursor, size * count).ToArray();
                Require(read.GetProperty("op").GetString() == "read" && read.GetProperty("buffer").GetInt32() == buffer &&
                        read.GetProperty("itemSize").GetInt32() == size && read.GetProperty("count").GetInt32() == count &&
                        read.GetProperty("offset").GetInt32() == fileCursor && read.GetProperty("bytes").GetInt32() == expectedBytes.Length &&
                        read.GetProperty("items").GetInt32() == count && read.GetProperty("data").GetString() == Convert.ToHexStringLower(expectedBytes),
                    "Native Episode Two auxiliary read changed its order, width, target, count or file bytes.");
                fileCursor += expectedBytes.Length;
            }
            CheckRead(0x4f1e, 10, 1);
            CheckRead(0x4dec, 2, 1);
            ushort present = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(10));
            byte[]? nativeList = null;
            if (present != 0)
            {
                int listStart = fileCursor;
                ushort count = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(listStart));
                int size = Math.Max(14, 4 + count * 10);
                Require(stream.Length - listStart >= size, "Native auxiliary-list trace omitted list records.");
                CheckRead(0x7fd8, 14, 1);
                JsonElement allocation = events[eventIndex++];
                Require(allocation.GetProperty("op").GetString() == "alloc" && allocation.GetProperty("size").GetInt32() == size &&
                        allocation.GetProperty("flags").GetInt32() == 0x42 && allocation.GetProperty("handle").GetUInt16() == 0x6000,
                    "Native auxiliary-list LocalAlloc flags, size or handle changed.");
                nativeList = Convert.FromHexString(trace.GetProperty("allocations")[0].GetProperty("bytes").GetString()!);
                byte[] fileList = stream.AsSpan(listStart, size).ToArray();
                BinaryPrimitives.WriteUInt16LittleEndian(fileList.AsSpan(2), count);
                Require(nativeList.AsSpan().SequenceEqual(fileList), "Native auxiliary LocalAlloc bytes differ from its file records.");
                if (count > 1) CheckRead(0x200e, 10, count - 1);
                allocationCount = 1;
            }
            Require(fileCursor == stream.Length && eventIndex == events.GetArrayLength(),
                "Native auxiliary-list reader changed its file consumption or call order.");

            auxiliaryDigest.AppendData(Encoding.ASCII.GetBytes(caseName)); auxiliaryDigest.AppendData(new byte[] { 0 });
            auxiliaryDigest.AppendData(stream);
            BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader, checked((ushort)trace.GetProperty("stopOffset").GetInt32()));
            auxiliaryDigest.AppendData(deltaHeader.AsSpan(0, 2));
            byte[] expected = initial.ToArray();
            foreach (JsonElement delta in trace.GetProperty("delta").EnumerateArray())
            {
                int offset = delta.GetProperty("offset").GetInt32();
                byte[] bytes = Convert.FromHexString(delta.GetProperty("bytes").GetString()!);
                BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader, checked((ushort)offset));
                BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader.AsSpan(2), checked((ushort)bytes.Length));
                auxiliaryDigest.AppendData(deltaHeader); auxiliaryDigest.AppendData(bytes);
                bytes.CopyTo(expected, offset);
            }
            byte[] actual = initial.ToArray();
            var items = StoreFor(actual);
            int consumed = EpisodeTwoImportRules.ApplyAuxiliaryBlock(actual, items, stream);
            Require(consumed == stream.Length && actual.AsSpan().SequenceEqual(expected) &&
                    trace.GetProperty("allocations").GetArrayLength() == allocationCount && items.Records.Count == allocationCount &&
                    (nativeList is null ? ItemStore.Word(actual, 0x4dec) == 0 : items.Record(ItemStore.Word(actual, 0x4dec)).AsSpan().SequenceEqual(nativeList)),
                $"Episode Two auxiliary block differs from native for {caseName}.");
            if (nativeList is not null)
            {
                JsonElement allocation = trace.GetProperty("allocations")[0];
                byte[] bytes = Convert.FromHexString(allocation.GetProperty("bytes").GetString()!);
                Require(allocation.GetProperty("size").GetInt32() == bytes.Length && items.Record(0x6000).AsSpan().SequenceEqual(bytes),
                    "Managed auxiliary list bytes or allocation size differ from native.");
                BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader, allocation.GetProperty("handle").GetUInt16());
                BinaryPrimitives.WriteUInt16LittleEndian(deltaHeader.AsSpan(2), checked((ushort)bytes.Length));
                auxiliaryDigest.AppendData(deltaHeader); auxiliaryDigest.AppendData(bytes);
            }
            auxiliaryDigest.AppendData(new byte[] { 0xff, 0xff });
            auxiliaryTraces++;
        }
        string auxiliaryResultHash = root.GetProperty("auxiliaryNativeResultSha256").GetString()!;
        Require(auxiliaryTraces == 5 && Convert.ToHexStringLower(auxiliaryDigest.GetHashAndReset()) == auxiliaryResultHash && auxiliaryResultHash == expectedAuxiliaryResultHash,
            "Episode Two auxiliary-list native results differ from the pinned fixture.");

        const string collectionResultHash = "1748b49c98e84e9a80f0a416f15369152375c1ea3440d90cf634c83ca9ca652a";
        using JsonDocument collectionFixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidence, "episode-2-import-collections-oracle.json")));
        JsonElement collectionRoot = collectionFixture.RootElement;
        int collectionOffset = BinaryPrimitives.ReadInt32LittleEndian(save.AsSpan(0x20, 4));
        ReadOnlySpan<byte> capturedCollections = save.AsSpan(collectionOffset, 4);
        JsonElement collectionSection = collectionRoot.GetProperty("collectionSection");
        Require(collectionRoot.GetProperty("sourceSha256").GetString() == sourceHash &&
                collectionRoot.GetProperty("saveSha256").GetString() == saveHash &&
                collectionSection.GetProperty("headerOffset").GetInt32() == 0x20 &&
                collectionSection.GetProperty("saveOffset").GetInt32() == collectionOffset && collectionOffset == 4209 &&
                collectionSection.GetProperty("byteCount").GetInt32() == 4 && capturedCollections.SequenceEqual(new byte[4]) &&
                Convert.ToHexStringLower(SHA256.HashData(capturedCollections)) == collectionSection.GetProperty("capturedSha256").GetString(),
            "Episode Two Part One-import collection block no longer matches the captured save.");
        JsonElement collectionSlice = collectionRoot.GetProperty("instructionSlice");
        int collectionStart = collectionSlice.GetProperty("startOffset").GetInt32();
        int collectionEnd = collectionSlice.GetProperty("endOffsetExclusive").GetInt32();
        Require(collectionRoot.GetProperty("nativeEntry").GetString() == "1098:1440" &&
                collectionStart == 0x1440 && collectionEnd == 0x15bb &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(collectionStart, collectionEnd - collectionStart))) == collectionSlice.GetProperty("sha256").GetString(),
            "Episode Two Part One-import collection-read instructions changed.");

        using IncrementalHash collectionDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] collectionDeltaHeader = new byte[4];
        int collectionTraces = 0;
        foreach (JsonElement trace in collectionRoot.GetProperty("traces").EnumerateArray())
        {
            string caseName = trace.GetProperty("case").GetString()!;
            byte[] stream = Convert.FromHexString(trace.GetProperty("stream").GetString()!);
            int stop = trace.GetProperty("stopOffset").GetInt32();
            Require(stop == 0x15bb && stream.Length >= 4, "Native collection trace has an invalid input or endpoint.");
            if (caseName == "captured-empty-collections")
                Require(stream.AsSpan().SequenceEqual(capturedCollections), "Captured collection trace differs from the native save block.");

            JsonElement events = trace.GetProperty("events");
            int eventIndex = 0, fileCursor = 0, allocationIndex = 0;
            JsonElement seek = events[eventIndex++];
            Require(seek.GetProperty("op").GetString() == "seek" && seek.GetProperty("offset").GetInt32() == collectionOffset &&
                    seek.GetProperty("origin").GetInt32() == 0, "Native collection trace changed its seek.");
            void CheckRead(int buffer, int size, int count, int headerBuffer = -1)
            {
                JsonElement read = events[eventIndex++];
                Require(read.GetProperty("op").GetString() == "read" && read.GetProperty("offset").GetInt32() == collectionOffset + fileCursor &&
                        (headerBuffer < 0 ? read.GetProperty("buffer").GetInt32() == buffer : read.GetProperty("buffer").GetInt32() == headerBuffer) &&
                        read.GetProperty("itemSize").GetInt32() == size && read.GetProperty("count").GetInt32() == count &&
                        read.GetProperty("bytes").GetInt32() == size * count && read.GetProperty("items").GetInt32() == count,
                    "Native collection read changed its order, size, count, destination or file position.");
                fileCursor += size * count;
            }
            byte[]? ReadList(ushort present, int stackBuffer)
            {
                if (present == 0) return null;
                Require(stream.Length - fileCursor >= 14, "Native collection trace omitted a 14-byte list header.");
                int listStart = fileCursor;
                ushort count = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(listStart));
                int size = Math.Max(14, 4 + count * 10);
                Require(stream.Length - fileCursor >= size, "Native collection trace omitted native list records.");
                CheckRead(0, 14, 1, stackBuffer);
                JsonElement allocation = events[eventIndex++];
                ushort nativeHandle = checked((ushort)(0x6000 + allocationIndex * 2));
                Require(allocation.GetProperty("op").GetString() == "alloc" && allocation.GetProperty("size").GetInt32() == size &&
                        allocation.GetProperty("flags").GetInt32() == 0x42 && allocation.GetProperty("handle").GetUInt16() == nativeHandle,
                    "Native collection LocalAlloc flags, size or handle order changed.");
                byte[] nativeBytes = Convert.FromHexString(trace.GetProperty("allocations")[allocationIndex].GetProperty("bytes").GetString()!);
                byte[] fileBytes = stream.AsSpan(listStart, size).ToArray();
                BinaryPrimitives.WriteUInt16LittleEndian(fileBytes.AsSpan(2), count);
                Require(nativeBytes.AsSpan().SequenceEqual(fileBytes), "Native movable list bytes differ from their file records.");
                if (count > 1) CheckRead(0x2000 + allocationIndex * 0x100 + 14, 10, count - 1);
                allocationIndex++;
                return nativeBytes;
            }

            CheckRead(0x40c, 2, 1);
            ushort firstPresent = BinaryPrimitives.ReadUInt16LittleEndian(stream);
            fileCursor = 2;
            byte[]? firstList = ReadList(firstPresent, 0x7fca);
            CheckRead(0x40e, 2, 1);
            ushort secondPresent = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(fileCursor - 2));
            byte[]? secondList = ReadList(secondPresent, 0x7fbc);
            JsonElement close = events[eventIndex++];
            Require(close.GetProperty("op").GetString() == "close" && close.GetProperty("handle").GetInt32() == 0x5500 &&
                    eventIndex == events.GetArrayLength() && fileCursor == stream.Length,
                "Native collection trace changed its close order or consumed byte count.");

            collectionDigest.AppendData(Encoding.ASCII.GetBytes(caseName)); collectionDigest.AppendData(new byte[] { 0 });
            collectionDigest.AppendData(stream);
            BinaryPrimitives.WriteUInt16LittleEndian(collectionDeltaHeader, checked((ushort)stop));
            collectionDigest.AppendData(collectionDeltaHeader.AsSpan(0, 2));
            byte[] expected = initial.ToArray();
            foreach (JsonElement item in trace.GetProperty("delta").EnumerateArray())
            {
                int offset = item.GetProperty("offset").GetInt32();
                byte[] bytes = Convert.FromHexString(item.GetProperty("bytes").GetString()!);
                BinaryPrimitives.WriteUInt16LittleEndian(collectionDeltaHeader, checked((ushort)offset));
                BinaryPrimitives.WriteUInt16LittleEndian(collectionDeltaHeader.AsSpan(2), checked((ushort)bytes.Length));
                collectionDigest.AppendData(collectionDeltaHeader); collectionDigest.AppendData(bytes);
                bytes.CopyTo(expected, offset);
            }
            byte[] actual = initial.ToArray();
            var collectionPlayer = new RecoveredStartingPlayer(actual, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
            var collectionWorld = new RecoveredOpeningGame(collectionPlayer, 1, 1, new Dictionary<byte, byte[]>());
            var collectionItems = new ItemStore(collectionWorld, games[0], 0x6000);
            int consumed = EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(actual, collectionItems, stream);
            Require(consumed == stream.Length && actual.AsSpan().SequenceEqual(expected), "Episode Two collection transfer differs from native data.");
            JsonElement nativeAllocations = trace.GetProperty("allocations");
            Require(nativeAllocations.GetArrayLength() == allocationIndex && collectionItems.Records.Count == allocationIndex &&
                    (firstList is null ? ItemStore.Word(actual, 0x40c) == 0 : collectionItems.Record(ItemStore.Word(actual, 0x40c)).AsSpan().SequenceEqual(firstList)) &&
                    (secondList is null ? ItemStore.Word(actual, 0x40e) == 0 : collectionItems.Record(ItemStore.Word(actual, 0x40e)).AsSpan().SequenceEqual(secondList)),
                "Managed Episode Two save lists differ from native LocalAlloc records.");
            foreach (JsonElement allocation in nativeAllocations.EnumerateArray())
            {
                ushort handle = allocation.GetProperty("handle").GetUInt16();
                byte[] bytes = Convert.FromHexString(allocation.GetProperty("bytes").GetString()!);
                Require(allocation.GetProperty("size").GetInt32() == bytes.Length && collectionItems.Record(handle).AsSpan().SequenceEqual(bytes),
                    "Managed collection record bytes or allocated size differ from native.");
                BinaryPrimitives.WriteUInt16LittleEndian(collectionDeltaHeader, handle);
                BinaryPrimitives.WriteUInt16LittleEndian(collectionDeltaHeader.AsSpan(2), checked((ushort)bytes.Length));
                collectionDigest.AppendData(collectionDeltaHeader); collectionDigest.AppendData(bytes);
            }
            collectionDigest.AppendData(new byte[] { 0xff, 0xff });
            collectionTraces++;
        }
        string collectionHash = collectionRoot.GetProperty("nativeResultSha256").GetString()!;
        Require(collectionTraces == 5 && Convert.ToHexStringLower(collectionDigest.GetHashAndReset()) == collectionHash && collectionHash == collectionResultHash,
            "Episode Two Part One-import collection results differ from the pinned fixture.");

        byte[] unchangedAuxiliary = initial.ToArray();
        var shortAuxiliaryItems = StoreFor(unchangedAuxiliary);
        bool refusedShortAuxiliary = false;
        try { EpisodeTwoImportRules.ApplyAuxiliaryBlock(unchangedAuxiliary, shortAuxiliaryItems, capturedAuxiliary[..11]); }
        catch (InvalidDataException) { refusedShortAuxiliary = true; }
        Require(refusedShortAuxiliary && unchangedAuxiliary.AsSpan().SequenceEqual(initial) && shortAuxiliaryItems.Records.Count == 0,
            "A truncated Episode Two auxiliary block did not refuse mutation-free.");

        byte[] truncatedAuxiliaryData = initial.ToArray();
        var truncatedAuxiliaryItems = StoreFor(truncatedAuxiliaryData);
        byte[] auxiliaryMany = Convert.FromHexString(root.GetProperty("auxiliaryListTraces")[4].GetProperty("stream").GetString()!);
        bool refusedAuxiliaryTail = false;
        try { EpisodeTwoImportRules.ApplyAuxiliaryBlock(truncatedAuxiliaryData, truncatedAuxiliaryItems, auxiliaryMany[..^1]); }
        catch (InvalidDataException) { refusedAuxiliaryTail = true; }
        Require(refusedAuxiliaryTail && truncatedAuxiliaryData.AsSpan().SequenceEqual(initial) && truncatedAuxiliaryItems.Records.Count == 0,
            "Truncated Episode Two auxiliary-list records did not refuse before mutation.");

        byte[] oversizedAuxiliaryData = initial.ToArray(), oversizedAuxiliaryStream = new byte[26];
        BinaryPrimitives.WriteUInt16LittleEndian(oversizedAuxiliaryStream.AsSpan(10), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(oversizedAuxiliaryStream.AsSpan(12), 6554);
        var oversizedAuxiliaryItems = StoreFor(oversizedAuxiliaryData);
        bool refusedOversizedAuxiliary = false;
        try { EpisodeTwoImportRules.ApplyAuxiliaryBlock(oversizedAuxiliaryData, oversizedAuxiliaryItems, oversizedAuxiliaryStream); }
        catch (NotSupportedException) { refusedOversizedAuxiliary = true; }
        Require(refusedOversizedAuxiliary && oversizedAuxiliaryData.AsSpan().SequenceEqual(initial) && oversizedAuxiliaryItems.Records.Count == 0,
            "Oversized Episode Two auxiliary list did not refuse before mutation.");

        byte[] exhaustedAuxiliary = initial.ToArray();
        var exhaustedAuxiliaryItems = StoreFor(exhaustedAuxiliary, 0xfffe);
        byte[] oneAuxiliary = Convert.FromHexString(root.GetProperty("auxiliaryListTraces")[3].GetProperty("stream").GetString()!);
        bool refusedExhaustedAuxiliary = false;
        try { EpisodeTwoImportRules.ApplyAuxiliaryBlock(exhaustedAuxiliary, exhaustedAuxiliaryItems, oneAuxiliary); }
        catch (NotSupportedException) { refusedExhaustedAuxiliary = true; }
        Require(refusedExhaustedAuxiliary && exhaustedAuxiliary.AsSpan().SequenceEqual(initial) && exhaustedAuxiliaryItems.Records.Count == 0,
            "Exhausted Episode Two auxiliary-list handle did not refuse before mutation.");

        byte[] unchangedCollections = initial.ToArray();
        var shortCollectionPlayer = new RecoveredStartingPlayer(unchangedCollections, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
        var shortCollectionItems = new ItemStore(new(shortCollectionPlayer, 1, 1, new Dictionary<byte, byte[]>()), games[0], 0x6000);
        bool refusedShortCollections = false;
        try { EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(unchangedCollections, shortCollectionItems, capturedCollections[..3]); }
        catch (InvalidDataException) { refusedShortCollections = true; }
        Require(refusedShortCollections && unchangedCollections.AsSpan().SequenceEqual(initial) && shortCollectionItems.Records.Count == 0,
            "A truncated Episode Two collection block did not refuse mutation-free.");

        byte[] presentFirst = Convert.FromHexString(collectionRoot.GetProperty("traces")[1].GetProperty("stream").GetString()!);
        byte[] truncatedTail = initial.ToArray();
        var truncatedPlayer = new RecoveredStartingPlayer(truncatedTail, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
        var truncatedItems = new ItemStore(new(truncatedPlayer, 1, 1, new Dictionary<byte, byte[]>()), games[0], 0x6000);
        bool refusedTruncatedTail = false;
        try { EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(truncatedTail, truncatedItems, presentFirst[..^1]); }
        catch (InvalidDataException) { refusedTruncatedTail = true; }
        Require(refusedTruncatedTail && truncatedTail.AsSpan().SequenceEqual(initial) && truncatedItems.Records.Count == 0,
            "A truncated second collection count did not refuse before allocation.");

        byte[] oversized = new byte[18]; BinaryPrimitives.WriteUInt16LittleEndian(oversized, 1); BinaryPrimitives.WriteUInt16LittleEndian(oversized.AsSpan(2), 6554);
        var oversizedPlayer = new RecoveredStartingPlayer(unchangedCollections, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
        var oversizedItems = new ItemStore(new(oversizedPlayer, 1, 1, new Dictionary<byte, byte[]>()), games[0], 0x6000);
        bool refusedOversized = false;
        try { EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(unchangedCollections, oversizedItems, oversized); }
        catch (NotSupportedException) { refusedOversized = true; }
        Require(refusedOversized && unchangedCollections.AsSpan().SequenceEqual(initial) && oversizedItems.Records.Count == 0,
            "An oversized native collection did not refuse before allocation.");

        byte[] exhaustedData = initial.ToArray();
        var exhaustedPlayer = new RecoveredStartingPlayer(exhaustedData, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
        var exhaustedItems = new ItemStore(new(exhaustedPlayer, 1, 1, new Dictionary<byte, byte[]>()), games[0], 0xfffc);
        byte[] bothLists = Convert.FromHexString(collectionRoot.GetProperty("traces")[4].GetProperty("stream").GetString()!);
        bool refusedExhausted = false;
        try { EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(exhaustedData, exhaustedItems, bothLists); }
        catch (NotSupportedException) { refusedExhausted = true; }
        Require(refusedExhausted && exhaustedData.AsSpan().SequenceEqual(initial) && exhaustedItems.Records.Count == 0,
            "Exhausted Episode Two collection handles did not refuse before mutation.");

        byte[] unchanged = initial.ToArray();
        bool refusedShortState = false;
        try { EpisodeTwoImportRules.ApplyStateBlock(unchanged, capturedState[..63], partOne: true); }
        catch (ArgumentException) { refusedShortState = true; }
        Require(refusedShortState && unchanged.AsSpan().SequenceEqual(initial), "A truncated Episode Two state block did not refuse mutation-free.");
        byte[] shortData = initial[..128], shortDataBefore = initial[..128];
        bool refusedShortData = false;
        try { EpisodeTwoImportRules.ApplyStateBlock(shortData, capturedState, partOne: true); }
        catch (ArgumentException) { refusedShortData = true; }
        Require(refusedShortData && shortData.AsSpan().SequenceEqual(shortDataBefore), "An invalid Episode Two data segment did not refuse mutation-free.");
        Console.WriteLine("PASS Episode Two save-state transfer: 4 fixed reads, 3 Part One and 2 synthetic Episode II state cases, 5 auxiliary-list and 5 collection native cases; malformed inputs refuse before mutation.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
