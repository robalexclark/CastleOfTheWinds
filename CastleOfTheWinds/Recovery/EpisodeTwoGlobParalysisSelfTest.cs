using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGlobParalysisSelfTest
{
    const string FixtureHash = "2d699e16e7dfbb49bf9b0fd8a773a2d3ea41773137fa5ac6401cb0412dc18248";
    const string ResultHash = "ca7ab8ed9fa90921edafa9bc9c4c42d25f2053d41898ca42734979a6f99bb250";
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ConstructorHash = "6fa2f0916939737dcc19d5a45481277e8da0b159454efaf3354edf7f67ddb5d2";
    const string PlayerMoveFixtureHash = "1315b2ee623beb51133abaff9f40dd560e1dbba3e5182d276f29b6c2ee574e41";
    const string PlayerMoveResultHash = "3cbe85884168cf1f6da27385a466234b1c2ae7c839014555231e1dadaeded935";
    const string WaitFixtureHash = "fcd0b949d395275d4e624996494b3323706d1d3f82393d68622c095f2983da06";
    const string WaitResultHash = "4e9d5b645795242621425c81789455c915aab4ec495f0eaf80a5a7db675bd808";
    const string AbsorptionFixtureHash = "1e60bade69f6201f4c04ccf38a4e1e713d0af23ec76c6e4ba80111613625e1a7";
    const string AbsorptionResultHash = "947d5c3934303ed4b807f154aa4c62c189fa4e36d5a7a026fdeb25ef14fe8f6a";
    const string MergeFixtureHash = "4e79e0dbd291d1d5712b2f20a69f3cf769e02ee6ef4a702a27db7f8e52959724";
    const string MergeResultHash = "2e20b27a7d580ea36a19cd4a0380ff42e77c44af23baf55d9604aa33ba55a329";
    const string MultiMergeFixtureHash = "d9c554a6d958841dc5a5896ace96b7b78b8ccc83581be3a830953e80f36b3e0e";
    const string MultiMergeResultHash = "e8d6ffaf314cf21cab30741b69b949903f844138e2d3182a331deaabc26ba18a";
    const string ThreeMergeFixtureHash = "959983c41a8d663e70fab562fa6c97fc5f21239a14674a8f9091a0027e5750e0";
    const string ThreeMergeResultHash = "7c6f3162c26b3c7e8673c2771f57072c2355a8d5c0727fe5178b008e68846a85";
    const string FourMergeFixtureHash = "28cced3094e56f262145eaab3b33ea0fb706abaee76c39ccf2aa9948d1a2c09a";
    const string FourMergeResultHash = "9514cc3906ec5f9b63ccdc99ba56c2db7348c0a4b700fc8802bde6fc9a017978";
    const string FiveMergeFixtureHash = "8813bbdb92a8a60f6f746744f248914ea4bb9e604ba3878bead4656be9c25a8d";
    const string FiveMergeResultHash = "20ce1ed03b6eb30670857dae475bc7f8f5013af8970994ede3608b16a30e1f90";
    const string DistanceFallbackFixtureHash = "35d4ccf6ba453d138e699872b16064c475be9cdf2c789d115462a37b5d69317b";
    const string DistanceFallbackResultHash = "dc858a162a0e92d50618daa3010fcc2bbeaa6bf0a0fa6862b5d0b6ffd56db740";
    const string MissFixtureHash = "24f79985f30835bca1eb0dc65c3cc47672a319866b4e5fa1605b21326271e65b";
    const string MissResultHash = "04bfb1497cbfe1d435ce79d48738c3735f52be3b7defdb007ce57c167c26bf5c";
    const string WakeFixtureHash = "3b0d92a45bd02e67c7caf886c9b681c70867f28907080f840d7fdf55c1e150f3";
    const string WakeResultHash = "36b01be6ee3153c730caba4598acc87edff309038329a32aebe11fcedf58ad74";
    const string PlayerMeleeFixtureHash = "8ef03479856471f540b5df56a24f5cce60039f890c1bc91176db613b4cb78503";
    const string PlayerMeleeResultHash = "cc95bc4dc15e40fa3afebfa3d53c468c5f4930d20409627aa1aa2ca425b22cf7";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-paralysis-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 Glob paralysis fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == ConstructorHash,
            "C2 Glob paralysis fixture targets a different executable, constructor or result.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob {property.Name} instructions changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        ushort globHandle = input.GetProperty("globHandle").GetUInt16();
        if (!records.TryGetValue(globHandle, out byte[]? maybeGlob))
            throw new InvalidDataException("C2 native Glob record is missing.");
        byte[] glob = maybeGlob;
        Require(glob.Length == 38 && glob[1] == 66 &&
                glob[10] == 0x0f && ItemStoreWord(data, 0x4a66 + data[0x0cf2 + (glob[22] * 64 + glob[23]) * 3 + 2] * 2) ==
                input.GetProperty("objectHandle").GetUInt16() &&
                root.GetProperty("enteredOffsets").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 0x0ed4, 0x200e, 0x4204, 0x440c }) &&
                root.GetProperty("descriptorCalls").EnumerateArray().Single().GetProperty("descriptor").GetString() == "01420001" &&
                native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetInt32())
                    .SequenceEqual(new[] { 3, 100 }) &&
                native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Gelatinous Glob paralyzes you!", "You can't move!" }),
            "C2 native Glob descriptor, dispatcher trace, RNG or messages changed.");

        var messages = new List<string>();
        Require(EpisodeTwoCreatureAttackActions.RunGlobParalysis(data, glob, games[1], messages),
            "C2 native Glob attack selector no longer admits the captured RNG3 result.");
        int dataMismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        Require(dataMismatch < 0 &&
                records.Count == nativeRecords.Count && nativeRecords.All(pair =>
                    pair.Key == globHandle
                        ? glob.AsSpan().SequenceEqual(pair.Value)
                        : records[pair.Key].AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x023a)) == 0x39 &&
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x023c)) == 600 &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)) == 0x00010dce &&
                input.GetProperty("nextHandle").GetUInt16() == native.GetProperty("nextHandle").GetUInt16(),
            $"C2 Glob paralysis descriptor differs: data@0x{dataMismatch:x}={dataMismatch switch { -1 => 0, _ => data[dataMismatch] }} / {(dataMismatch < 0 ? (byte)0 : nativeData[dataMismatch])}, actor={Convert.ToHexStringLower(glob)}, nativeActor={Convert.ToHexStringLower(nativeRecords[globHandle])}, rng=0x{BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)):x8}, messages={string.Join("|", messages)}.");

        RunPlayerMove(games);
        RunWaitMovementCandidates(games);
        RunAbsorption(games);
        RunMerge(games, "episode-2-glob-merge-oracle.json.gz", MergeFixtureHash, MergeResultHash, 1);
        RunMerge(games, "episode-2-glob-multi-merge-oracle.json.gz", MultiMergeFixtureHash, MultiMergeResultHash, 2);
        RunMerge(games, "episode-2-glob-three-merge-oracle.json.gz", ThreeMergeFixtureHash, ThreeMergeResultHash, 3);
        RunMerge(games, "episode-2-glob-four-merge-oracle.json.gz", FourMergeFixtureHash, FourMergeResultHash, 4);
        RunMerge(games, "episode-2-glob-five-merge-oracle.json.gz", FiveMergeFixtureHash, FiveMergeResultHash, 5);
        RunDistanceFallback(games);
        RunMiss(games);
        RunWake(games);
        RunPlayerMelee(games);
        Console.WriteLine("PASS C2 generated-floor Glob: player hit, counterattack, wake, paralysis hit/miss, default-AI fallback and one-to-five-item floor-list absorption match native.");
    }

    static void RunPlayerMelee(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-player-melee-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == PlayerMeleeFixtureHash,
            "C2 Glob player-melee fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == PlayerMeleeResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == FixtureHash && root.GetProperty("action").GetUInt16() == 7 &&
                root.GetProperty("instructionSlices").GetProperty("playerActionDispatcher").GetProperty("segmentIndex").GetInt32() == 5 &&
                root.GetProperty("setup").GetString() == "Captured level-three constructor and Glob records with active-player phase set to 1.",
            "C2 Glob player-melee fixture targets a different source or native action.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Glob player-melee native {property.Name} bytes changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStoreWord(data, 0x4ef0), records);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStoreWord(data, 0x4a66 + index * 2);
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStoreWord(data, 0x0388),
            (short)ItemStoreWord(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(games[1], world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(root.GetProperty("action").GetUInt16());
        byte[] expectedData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(native.GetProperty("allocations"));
        string[] expectedMessages = native.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        byte[] actualData = session.World.Player.Data;
        IReadOnlyDictionary<ushort, byte[]> actualRecords = session.World.Player.Items;
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => actualData[index] != expectedData[index], -1);
        Require(!move.Moved && mismatch < 0 && move.Message == string.Join("\n", expectedMessages) &&
                actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                    actualRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
            $"C2 player bump against Glob differs at data@0x{mismatch:x}: message={move.Message}, native={string.Join("|", expectedMessages)}.");
    }

    static void RunWake(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-wake-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == WakeFixtureHash,
            "C2 Glob wake fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == WakeResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == ConstructorHash &&
                root.GetProperty("enteredOffsets").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 0x0ed4, 0x200e, 0x4204, 0x440c }) &&
                root.GetProperty("descriptorCalls").EnumerateArray().Single().GetProperty("descriptor").GetString() == "01420001" &&
                native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetInt32())
                    .SequenceEqual(new[] { 2, 3, 100 }) &&
                native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Gelatinous Glob paralyzes you!", "You can't move!" }),
            "C2 native Glob wake fixture targets a different wake or attack branch.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob wake {property.Name} instructions changed.");
        }
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        byte[] glob = records[input.GetProperty("globHandle").GetUInt16()];
        var (session, world) = CreateAbsorptionSession(games[1], data, records);
        var messages = new List<string>();
        bool handled = session.RunGeneratedGlobTurn(data, world, glob, messages, out bool active);
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        string recordMismatch = string.Join(",", nativeRecords.Where(pair =>
            !records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
            .Select(pair => $"0x{pair.Key:x4}"));
        Require(handled && active && mismatch < 0 && records.Count == nativeRecords.Count &&
                nativeRecords.All(pair => records.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                (glob[10] & 1) != 0 && BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)) ==
                    BinaryPrimitives.ReadUInt32LittleEndian(nativeData.AsSpan(0x4fca)),
            $"C2 Glob wake turn differs at data@0x{mismatch:x}, records {records.Count}/{nativeRecords.Count} [{recordMismatch}], actor={Convert.ToHexStringLower(glob)}, nativeActor={Convert.ToHexStringLower(nativeRecords[input.GetProperty("globHandle").GetUInt16()])}.");
    }

    static void RunMiss(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-miss-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == MissFixtureHash,
            "C2 Glob miss fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == MissResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == ConstructorHash &&
                root.GetProperty("enteredOffsets").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 0x0ed4, 0x200e, 0x4204 }) &&
                root.GetProperty("descriptorCalls").EnumerateArray().Single().GetProperty("descriptor").GetString() == "01420001" &&
                native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetInt32())
                    .SequenceEqual(new[] { 3, 100 }) &&
                native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Gelatinous Glob missed you!" }),
            "C2 native Glob miss fixture targets a different attack branch or text.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob miss {property.Name} instructions changed.");
        }
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        byte[] glob = records[input.GetProperty("globHandle").GetUInt16()];
        var messages = new List<string>();
        Require(EpisodeTwoCreatureAttackActions.RunGlobParalysis(data, glob, games[1], messages),
            "C2 Glob miss selector no longer admits the captured seed.");
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        Require(mismatch < 0 && records.Count == nativeRecords.Count && nativeRecords.All(pair =>
                records.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)) ==
                    BinaryPrimitives.ReadUInt32LittleEndian(nativeData.AsSpan(0x4fca)) &&
                ItemStoreWord(data, 0x023a) == ItemStoreWord(nativeData, 0x023a) &&
                ItemStoreWord(data, 0x023c) == ItemStoreWord(nativeData, 0x023c),
            $"C2 Glob miss differs at data@0x{mismatch:x}, messages={string.Join("|", messages)}.");
    }

    static void RunDistanceFallback(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-distance-fallback-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == DistanceFallbackFixtureHash,
            "C2 Glob distance-fallback fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == DistanceFallbackResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == ConstructorHash &&
                input.GetProperty("playerX").GetInt32() - input.GetProperty("globX").GetInt32() == 5 &&
                input.GetProperty("playerY").GetInt32() == input.GetProperty("globY").GetInt32(),
            "C2 Glob distance-fallback fixture targets a different executable, constructor or input.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob fallback {property.Name} instructions changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        ushort globHandle = input.GetProperty("globHandle").GetUInt16();
        byte[] glob = records[globHandle];
        var (session, world) = CreateAbsorptionSession(games[1], data, records);
        var messages = new List<string>();
        bool handled = session.RunGeneratedGlobParalysis(data, world, glob, messages);
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        string recordMismatch = string.Join(",", nativeRecords.Where(pair =>
            !records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
            .Select(pair => $"0x{pair.Key:x4}"));
        Require(handled && mismatch < 0 && records.Count == nativeRecords.Count && nativeRecords.All(pair =>
                records.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)) == 0x12345678 &&
                input.GetProperty("nextHandle").GetUInt16() == native.GetProperty("nextHandle").GetUInt16() &&
                input.GetProperty("nextPointer").GetInt32() == native.GetProperty("nextPointer").GetInt32(),
            $"C2 non-adjacent Glob fallback differs at data@0x{mismatch:x}, records {records.Count}/{nativeRecords.Count} [{recordMismatch}], actor={Convert.ToHexStringLower(glob)}, nativeActor={Convert.ToHexStringLower(nativeRecords[globHandle])}.");
    }

    static void RunMerge(NeImage[] games, string fixtureName, string fixtureHash, string resultHash, int sourceCount)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            $"CastleOfTheWinds/evidence/ghidra/{fixtureName}"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == fixtureHash,
            "C2 Glob merge fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        string[] expectedTrace = new[] { "0x200e", "merge" }.Concat(Enumerable.Repeat("append", sourceCount))
            .Append("0x4204").ToArray();
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == resultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("entered").EnumerateArray().Select(value => value.GetString())
                    .SequenceEqual(expectedTrace) && input.GetProperty("sourceCount").GetInt32() == sourceCount &&
                native.GetProperty("randomCalls").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 3, 100 }) &&
                native.GetProperty("statusCalls").EnumerateArray().Select(value => value[1].GetString())
                    .SequenceEqual(new[] { "The Gelatinous Glob paralyzes you!", "You can't move!" }),
            "C2 native Glob inventory-merge trace changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(offset >= 0 && length >= 0 && offset + length <= code.Length,
                $"C2 native Glob merge {property.Name} slice exceeds segment size {code.Length}.");
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob merge {property.Name} instructions changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        var (session, world) = CreateAbsorptionSession(games[1], data, records);
        ushort actorHandle = input.GetProperty("globHandle").GetUInt16();
        byte[] actor = records[actorHandle];
        var messages = new List<string>();
        bool handled = session.RunGeneratedGlobParalysis(data, world, actor, messages);
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        ushort destination = input.GetProperty("destinationList").GetUInt16();
        ushort source = input.GetProperty("sourceList").GetUInt16();
        string recordMismatch = string.Join(",", nativeRecords.Where(pair =>
            !records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
            .Select(pair => $"0x{pair.Key:x4}"));
        Require(handled && mismatch < 0 && records.Count == nativeRecords.Count && nativeRecords.All(pair =>
                records.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())) &&
                ItemStoreWord(actor, 8) == destination && !records.ContainsKey(source) &&
                ItemStoreWord(records[input.GetProperty("objectHandle").GetUInt16()], 2) == 0 &&
                ItemStoreWord(records[destination], 36) == 1 + sourceCount &&
                input.GetProperty("nextHandle").GetUInt16() == native.GetProperty("nextHandle").GetUInt16(),
            $"C2 Glob existing-loot merge differs at data@0x{mismatch:x}, records {records.Count}/{nativeRecords.Count} [{recordMismatch}], actor={Convert.ToHexStringLower(actor)}, nativeActor={Convert.ToHexStringLower(nativeRecords[actorHandle])}.");
        Console.WriteLine($"PASS C2 Glob floor absorption: captured {sourceCount}-item floor list merges into existing loot and matches native.");
    }

    static void RunAbsorption(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-absorption-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == AbsorptionFixtureHash,
            "C2 Glob absorption fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == AbsorptionResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("enteredOffsets").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 0x200e, 0x4204 }) &&
                native.GetProperty("randomCalls").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 3, 100 }) &&
                native.GetProperty("statusCalls").EnumerateArray().Select(value => value[1].GetString())
                    .SequenceEqual(new[] { "The Gelatinous Glob paralyzes you!", "You can't move!" }),
            "C2 native Glob floor-list absorption trace changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob absorption {property.Name} instructions changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        var (session, world) = CreateAbsorptionSession(games[1], data, records);
        ushort actorHandle = input.GetProperty("globHandle").GetUInt16();
        byte[] actor = records[actorHandle];
        var messages = new List<string>();
        bool handled = session.RunGeneratedGlobParalysis(data, world, actor, messages);
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        Require(handled && mismatch < 0 && records.Count == nativeRecords.Count && nativeRecords.All(pair =>
                records.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())) &&
                ItemStoreWord(actor, 8) == input.GetProperty("floorList").GetUInt16() &&
                ItemStoreWord(records[input.GetProperty("objectHandle").GetUInt16()], 2) == 0,
            $"C2 Glob floor-list absorption differs at data@0x{mismatch:x}; managed object={Convert.ToHexString(records[input.GetProperty("objectHandle").GetUInt16()])}, native={Convert.ToHexString(nativeRecords[input.GetProperty("objectHandle").GetUInt16()])}.");

        byte[] refusedData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> refusedRecords = ReadAllocations(input.GetProperty("allocations"));
        byte[] refusedActor = refusedRecords[actorHandle];
        BinaryPrimitives.WriteUInt16LittleEndian(refusedActor.AsSpan(8), input.GetProperty("floorList").GetUInt16());
        byte[] beforeRefusalData = refusedData.ToArray();
        Dictionary<ushort, byte[]> beforeRefusalRecords = refusedRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var (refusalSession, refusalWorld) = CreateAbsorptionSession(games[1], refusedData, refusedRecords);
        Require(!refusalSession.RunGeneratedGlobParalysis(refusedData, refusalWorld, refusedActor, []) &&
                refusedData.AsSpan().SequenceEqual(beforeRefusalData) && beforeRefusalRecords.All(pair =>
                    refusedRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
            "C2 Glob merged-loot refusal changed the source world.");
        Console.WriteLine("PASS C2 Glob floor absorption: native one-item floor list transfers to actor loot and clears its map-object link.");
    }

    static (EpisodeTwoStartSession Session, RecoveredEpisodeTwoStartWorld World) CreateAbsorptionSession(
        NeImage image, byte[] data, Dictionary<ushort, byte[]> records)
    {
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStoreWord(data, 0x4a66 + index * 2);
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStoreWord(data, 0x4ef0), records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStoreWord(data, 0x0388),
            (short)ItemStoreWord(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
        return (new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false), world);
    }

    static void RunWaitMovementCandidates(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-wait-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == WaitFixtureHash,
            "C2 Glob wait fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == WaitResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == PlayerMoveFixtureHash &&
                root.GetProperty("randomMoveRuns").GetArrayLength() == 12 &&
                root.GetProperty("randomCalls").EnumerateArray().Count(call => call.GetProperty("bound").GetInt32() == 8) == 15,
            "C2 Glob wait fixture targets a different native path or scheduler trace.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(),
                $"C2 native Glob wait {property.Name} instructions changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] creatureDefinitions = games[1].Data(games[1].Segments[15]);
        byte[] terrainDefinitions = games[1].Data(games[1].Segments[17]);
        ushort width = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x038a));
        ushort height = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x0388));
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int candidates = 0;
        foreach (JsonElement run in root.GetProperty("randomMoveRuns").EnumerateArray())
        foreach (JsonElement candidate in run.GetProperty("candidates").EnumerateArray())
        {
            ushort? objectFirstWord = candidate.GetProperty("objectFirstWord").ValueKind == JsonValueKind.Null
                ? null : candidate.GetProperty("objectFirstWord").GetUInt16();
            bool accepted = EpisodeTwoCreatureMovementRules.CanEnter(creatureDefinitions, terrainDefinitions,
                width, height, player, candidate.GetProperty("x").GetInt32(), candidate.GetProperty("y").GetInt32(),
                candidate.GetProperty("terrain").GetByte(), run.GetProperty("originTerrain").GetByte(),
                candidate.GetProperty("mode").GetUInt16(), run.GetProperty("species").GetByte(), objectFirstWord);
            Require(accepted == candidate.GetProperty("accepted").GetBoolean(),
                $"C2 native random-move admission differs at ({candidate.GetProperty("x").GetInt32()},{candidate.GetProperty("y").GetInt32()}) from ({run.GetProperty("x").GetInt32()},{run.GetProperty("y").GetInt32()}) at due 0x{run.GetProperty("due").GetUInt32():x8}.");
            candidates++;
        }
        Require(candidates == 15, $"C2 native random-move trace contains {candidates} candidate tests, expected15.");
        Console.WriteLine("PASS C2 Glob wait candidate admission: all 15 native random-move candidates match 1078:3cda.");

        RunSpecies98CatchUp(games[1], data, input, native, root);
    }

    static void RunSpecies98CatchUp(NeImage image, byte[] sourceData, JsonElement input, JsonElement native, JsonElement root)
    {
        byte[] data = sourceData.ToArray();
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        JsonElement firstTurn = root.GetProperty("randomMoveRuns")[0];
        ushort actorHandle = firstTurn.GetProperty("handle").GetUInt16();
        ushort playerHandle = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4ef0));
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4a66 + index * 2));
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x038a)),
            (short)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x0388)), new(data[0x4e23], data[0x4e22]),
            mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        var items = new ItemStore(world, image);
        byte[] actor = records[actorHandle];
        uint now = 2323;
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3d0a), now);
        bool handled = session.RunGeneratedDefaultActor(data, world, items, actor,
            new(data[0x4e23], data[0x4e22]), now, []);
        uint expectedRandom = root.GetProperty("randomCalls")[15].GetProperty("state").GetUInt32();
        byte[] expectedActor = nativeRecords[actorHandle];
        Require(handled && actor.AsSpan().SequenceEqual(expectedActor) &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)) == expectedRandom,
            $"C2 species98 wait catch-up differs: handled={handled}, actor={Convert.ToHexStringLower(actor)}, native={Convert.ToHexStringLower(expectedActor)}, RNG=0x{BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)):x8}, expected=0x{expectedRandom:x8}.");
        Console.WriteLine("PASS C2 species98 catch-up turn: native actor record and pre-species94 RNG state match.");
    }

    static void RunPlayerMove(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-player-move-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == PlayerMoveFixtureHash,
            "C2 full Glob player-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, input = root.GetProperty("input"), native = root.GetProperty("result");
        Require(games[1].Sha256 == SourceHash && root.GetProperty("resultSha256").GetString() == PlayerMoveResultHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == FixtureHash && root.GetProperty("action").GetInt32() == 1 &&
                root.GetProperty("enteredOffsets").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 0x0ed4, 0x200e, 0x4204, 0x440c }) &&
                root.GetProperty("mapRevealCalls").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 0x17ac }) &&
                root.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetInt32())
                    .SequenceEqual(new[] { 3, 100 }) &&
                root.GetProperty("descriptorCalls").EnumerateArray().Select(value =>
                    (value.GetProperty("charge").GetInt32(), value.GetProperty("descriptor").GetString()!))
                    .SequenceEqual(new[] { (1, "01420001") }) &&
                native.GetProperty("statusCalls").EnumerateArray().Select(value => value[1].GetString())
                    .SequenceEqual(new[] { "The Gelatinous Glob paralyzes you!", "You can't move!" }),
            "C2 native full Glob player-move trace changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 full Glob player-move {property.Name} instructions changed.");
        }

        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        ushort playerHandle = ItemStoreWord(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStoreWord(data, 0x4a66 + index * 2);
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStoreWord(data, 0x0388),
            (short)ItemStoreWord(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(games[1], world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(root.GetProperty("action").GetUInt16());
        string waitPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-glob-wait-oracle.json.gz"));
        byte[] waitCompressed = File.ReadAllBytes(waitPath);
        Require(Convert.ToHexStringLower(SHA256.HashData(waitCompressed)) == WaitFixtureHash,
            "C2 Glob wait fixture bytes changed.");
        using var waitStream = new MemoryStream(waitCompressed);
        using var waitGzip = new GZipStream(waitStream, CompressionMode.Decompress);
        using JsonDocument waitDocument = JsonDocument.Parse(waitGzip);
        JsonElement waitRoot = waitDocument.RootElement;
        JsonElement waitInput = waitRoot.GetProperty("input"), waitResult = waitRoot.GetProperty("result");
        byte[] playerMoveData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> playerMoveRecords = ReadAllocations(native.GetProperty("allocations"));
        Dictionary<ushort, byte[]> waitInputRecords = ReadAllocations(waitInput.GetProperty("allocations"));
        Require(Convert.ToHexStringLower(SHA256.HashData(waitCompressed)) == WaitFixtureHash &&
                waitRoot.GetProperty("resultSha256").GetString() == WaitResultHash &&
                waitInput.GetProperty("dataSegment").GetString() == native.GetProperty("dataSegment").GetString() &&
                playerMoveRecords.Count == waitInputRecords.Count && playerMoveRecords.All(pair =>
                    waitInputRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
            "C2 native player move does not feed the captured Glob wait fixture.");
        byte[] expectedData = Convert.FromHexString(waitResult.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(waitResult.GetProperty("allocations"));
        byte[] actualData = session.World.Player.Data;
        IReadOnlyDictionary<ushort, byte[]> actualRecords = session.World.Player.Items;
        int mismatch = Enumerable.Range(0, 0x6000).FirstOrDefault(index => actualData[index] != expectedData[index], -1);
        string[] expectedMessages = native.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).Concat(waitResult.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!)).ToArray();
        Require(move.Moved && mismatch < 0 && move.Message == string.Join("\n", expectedMessages) &&
                actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                    actualRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
            $"C2 full Glob player-move and queued wait differ at data@0x{mismatch:x}: managed={((uint)mismatch < actualData.Length ? actualData[mismatch] : 0):x2}, native={((uint)mismatch < expectedData.Length ? expectedData[mismatch] : 0):x2}, message={move.Message}.");
        Console.WriteLine("PASS C2 generated-floor Glob player action and queued wait: native movement, scheduler, attack, catch-up, messages and heap match.");
    }

    static ushort ItemStoreWord(byte[] data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations)
    {
        var result = new Dictionary<ushort, byte[]>();
        foreach (JsonElement item in allocations.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16();
            byte[] record = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            if (record.Length != item.GetProperty("length").GetInt32() || !result.TryAdd(handle, record))
                throw new InvalidDataException("C2 Glob paralysis fixture contains an invalid heap record.");
        }
        return result;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
