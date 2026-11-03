using System.IO.Compression;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Globalization;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedRoomSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        if (games[1].Sha256 != oracle.RootElement.GetProperty("sourceSha256").GetString())
            throw new InvalidDataException("C2 generated-level fixture targets a different executable.");
        JsonElement setup = oracle.RootElement.GetProperty("setup");
        byte[] generatorInput = Convert.FromHexString(setup.GetProperty("initialData").GetString()!);
        byte[] generatedData = Convert.FromHexString(oracle.RootElement.GetProperty("dataSegment").GetString()!);
        if (generatorInput.AsSpan(0x0ce0, 2).SequenceEqual(new byte[2]) is false ||
            generatedData.AsSpan(0x0ce0, 2).SequenceEqual(new byte[] { 1, 0 }) is false)
            throw new InvalidDataException("C2 level generator no longer captures the native time-zone initialization guard.");
        string[] clock = setup.GetProperty("dosDateTime").EnumerateArray().Select(value => value.GetString()!).ToArray();
        DateTime sampledClock = DateTime.ParseExact($"{clock[0]} {clock[1][..8]}", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        uint managedSeed = StartupClockRules.Sample(() => sampledClock, StartupClockRules.CompiledDefault);
        int levelSeedOffset = 0x4f48 + BinaryPrimitives.ReadUInt16LittleEndian(generatorInput.AsSpan(0x0096)) * 4;
        if (BinaryPrimitives.ReadUInt32LittleEndian(generatedData.AsSpan(levelSeedOffset)) != managedSeed)
            throw new InvalidDataException($"C2 native 1010:0846 seed differs from the managed clock conversion: {BinaryPrimitives.ReadUInt32LittleEndian(generatedData.AsSpan(levelSeedOffset)):x8}/{managedSeed:x8}.");
        byte[] timeCode = games[1].Data(games[1].Segments[2]);
        JsonElement instructionSlices = oracle.RootElement.GetProperty("instructionSlices");
        foreach ((string name, int offset, int length) in new[]
                 { ("nativeSeedClock", 0x0846, 145), ("nativeTimeConversion", 0x201c, 251),
                   ("nativeTimeZoneGuard", 0x279a, 28), ("nativeTimeZoneParser", 0x27b6, 259) })
        {
            JsonElement slice = instructionSlices.GetProperty(name);
            if (slice.GetProperty("segmentIndex").GetInt32() != 2 ||
                slice.GetProperty("offset").GetInt32() != offset || slice.GetProperty("length").GetInt32() != length ||
                !Convert.ToHexString(SHA256.HashData(timeCode.AsSpan(offset, length))).Equals(
                    slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"C2 native time initialization slice {name} differs from the executable.");
        }
        JsonElement itemFactorySlice = oracle.RootElement.GetProperty("instructionSlices").GetProperty("itemFactoryDispatcher");
        byte[] itemFactoryCode = games[1].Data(games[1].Segments[10]);
        if (itemFactorySlice.GetProperty("segmentIndex").GetInt32() != 10 ||
            itemFactorySlice.GetProperty("offset").GetInt32() != 0x07c0 ||
            itemFactorySlice.GetProperty("length").GetInt32() != 615 ||
            !Convert.ToHexString(SHA256.HashData(itemFactoryCode.AsSpan(0x07c0, 615))).Equals(
                itemFactorySlice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("C2 native item-factory dispatcher differs from CASTLE2.");
        (int kindNineFactoryCount, int kindTwelveFactoryCount, int kindFifteenFactoryCount) = ReplayRandomItemFactories(games[1]);
        ReplayLevelSixBaseRoom(games[1]);
        ReplayLevelSevenGeneratedBuilder(games[1]);
        ReplayLevelNineGeneratedBuilder(games[1]);
        ReplayLevelNineCacheSaveBoundary(games[1]);
        ReplayLevelTenGeneratedBuilder(games[1]);
        ReplayLevelTenTrapdoorGeneratedBuilder(games[1]);
        ReplayLevelElevenGeneratedBuilder(games[1]);
        ReplayLevelTwelveGeneratedBuilder(games[1]);
        ReplayLevelThirteenGeneratedBuilder(games[1]);
        ReplayLevelElevenToTwelveStair(games[1]);
        ReplayLevelThirteenFirstMoves(games[1]);
        ReplayLevelThirteenSecondMoves(games[1]);
        ReplayLevelThirteenThirdMoves(games[1]);
        ReplayLevelThirteenFourthMoves(games[1]);
        ReplayLevelThirteenSearch(games[1]);
        ReplayLevelThirteenSearchAfterFirstMove(games[1]);
        ReplayLevelThirteenUpStair(games[1]);
        ReplayLevelThirteenSearchMoves(games[1]);
        ReplayLevelThirteenSlowTrap(games[1]);
        ReplayLevelEightBaseRoom(games[1]);
        ReplayLevelEightRandomRoom(games[1]);
        ReplayLevelEightHiddenGlyphFrontier(games[1]);
        ReplayLevelSevenStairEntry(games[1]);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-episode-2.json.gz",
            "25d136fae61136ab252600484d3858e01ea0bb238eb644b551846b27a613b071",
            "3ca3a0b90cf83f2d7b12ca4d898d776e9d67570032740aece2b7fde6b7b4e7e4", 0xee87675e);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-alt-clock-episode-2.json.gz",
            "c2591a074890082e39cf7f10feff0b43a213e3f486d7963d6ae3f4bc8cc2c468",
            "70dc3b58ada313437d688d257565c6c209221fdba774f982c1386f012c800f63", 0xee891662);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-stack-safe-clock-episode-2.json.gz",
            "e7a4a4696ab59a9750344941441432900a929ea36da7933a9f8c1450c8788d1e",
            "ad938d95793ba407c4ed8eaccf2ec562fb9f09c065366fa2882ec6146ca35612", 0xee8a37f0);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-13-00-clock-episode-2.json.gz",
            "9c7bfbf03b15cd8a368ab30837ceebe35e67b855e85965806b48a8d0bb34e1cd",
            "11e7daaa58c58897195522e16d817e39d14161ab3fdbaa697b2911f23131979e", 0xee8a3dd0);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-2026-11-05-clock-episode-2.json.gz",
            "ee77430bcb884f5c8a81950bbc8477a70b0eb5457ce361012ee53f279454c2be",
            "f673390cdd946f1fa4ea95db8b21a7fabce95740ed9a64ba62729b534580635c", 0xee98d1f2);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-2026-10-18-10592841.json.gz",
            "b4bf90ca5ba9ccc01ffa0155c016023f70474d9706ce2f8a47f8c663e3767b50",
            "64b4f70c0ef9823543af737242ac93474374753049ffaec1d73d0eb9830e7597", 0xee80d900);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-clock-20261108.json.gz",
            "e21859795c3d7ccc6ce9f7dff483bbd591cf77d1f0f789145fe2c19308a57e6b",
            "3ddee6b569b394bf91af66c6e55d32cdf2fb3f5fd297d1b5c46fd7825428ce56", 0xee9c7e3e);
        ReplayLevelSixGeneratedBuilder(games[1], "episode-2-level-six-transition-2026-11-02-clock.json.gz",
            "5ce04f41f4fd42946d29a82ba8efbc70f5e407d0f83de29791214fe68d8325b0",
            "a9a4317b29d55f40e62991f310b295280add8e268e7e8d63a890a8e0f7e0ca40", 0xee94b542);
        JsonElement generatorAllocations = setup.GetProperty("initialAllocations");
        string[] specialRoomCalls = oracle.RootElement.GetProperty("specialRoomCalls").EnumerateArray()
            .Select(call => call.GetProperty("offset").GetInt32().ToString("x4")).ToArray();
        if (generatorInput.Length != 65536 ||
            Convert.ToHexString(SHA256.HashData(generatorInput)).Equals(
                setup.GetProperty("generatorInputDataSha256").GetString(), StringComparison.OrdinalIgnoreCase) is false ||
            generatorAllocations.GetArrayLength() != 64 ||
            setup.GetProperty("initialAllocator").GetProperty("nextHandle").GetUInt16() != 0x6080 ||
            !specialRoomCalls.SequenceEqual(["24ce", "21c4", "22ee"]))
            throw new InvalidDataException("C2 generated-level oracle is missing its normalized input, allocator state or reached special-room paths.");
        int generatedLevelBuilderRuns = ReplayGeneratedLevels(games[1]);
        ReplayNoTerminatingRoomConnectionGuard();
        (int alternateItemFactoryCases, int alternatePropertyCalls) = ReplayAlternateItemFactories(games[1]);
        ReplaySpecialRoom(games[1], oracle.RootElement.GetProperty("specialRoomStages"));
        int specialRoomSpawnSearches = ReplayLevelFourSpecialRoom(games[1]);
        int randomSpecialRooms = ReplayRandomSpecialRoomSelection(games[1]);
        int randomSpecialDecorationCases = ReplayRandomSpecialRoomDecoration(games[1]);
        byte[] worldCode = games[1].Data(games[1].Segments[7]);
        byte[] roomCode = games[1].Data(games[1].Segments[20]);
        byte[] nativeRoomCode = Convert.FromHexString(oracle.RootElement.GetProperty("specialRoomSegment").GetString()!);
        if (!roomCode.AsSpan().SequenceEqual(nativeRoomCode))
            throw new InvalidDataException("C2 special-room catalog segment differs from the native image.");
        int specialRoomAssetCount = 0;
        foreach (JsonProperty level in oracle.RootElement.GetProperty("specialRoomData").EnumerateObject())
        {
            JsonElement table = level.Value;
            int tableEntry = table.GetProperty("tableEntry").GetInt32();
            ushort tablePointer = table.GetProperty("tablePointer").GetUInt16();
            ushort tableCount = table.GetProperty("tableCount").GetUInt16();
            if (ItemStore.Word(worldCode, tableEntry) != tablePointer)
                throw new InvalidDataException($"C2 level{level.Name} special-room table pointer differs from the native image.");
            byte[] tableBytes = Convert.FromHexString(table.GetProperty("table").GetString()!);
            if (tableBytes.Length != (tablePointer == 0 ? 0 : 2 + tableCount * 0x1b) ||
                tablePointer != 0 && !worldCode.AsSpan(tablePointer, tableBytes.Length).SequenceEqual(tableBytes))
                throw new InvalidDataException($"C2 level{level.Name} special-room table differs from the native image.");
            JsonElement[] assets = oracle.RootElement.GetProperty("specialRoomAssets").GetProperty(level.Name)
                .EnumerateArray().ToArray();
            if (assets.Length != tableCount)
                throw new InvalidDataException($"C2 level{level.Name} special-room assets are incomplete.");
            for (int index = 0; index < assets.Length; index++)
            {
                ushort templateIndex = BinaryPrimitives.ReadUInt16LittleEndian(tableBytes.AsSpan(2 + index * 0x1b));
                EpisodeTwoSpecialRoomAsset asset = EpisodeTwoSpecialRoomCatalogRules.Read(roomCode, templateIndex);
                byte[] template = Convert.FromHexString(assets[index].GetProperty("template").GetString()!);
                if (!asset.Template.AsSpan().SequenceEqual(template))
                    throw new InvalidDataException($"C2 level{level.Name} special-room template{templateIndex} differs from the native image.");
                byte[] descriptor = Convert.FromHexString(assets[index].GetProperty("descriptor").GetString()!);
                byte[] room = Convert.FromHexString(assets[index].GetProperty("room").GetString()!);
                if (!asset.Header.AsSpan().SequenceEqual(descriptor) || !asset.Room.AsSpan().SequenceEqual(room))
                    throw new InvalidDataException($"C2 level{level.Name} special-room template{templateIndex} assets differ from the native image.");
                specialRoomAssetCount++;
            }
        }
        byte[] itemSegment = games[1].Data(games[1].Segments[16]);
        int itemSelectionCount = 0;
        Dictionary<ushort, byte[]> nativeAllocations = oracle.RootElement.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        byte[] factoryData = Convert.FromHexString(oracle.RootElement.GetProperty("dataSegment").GetString()!);
        byte[] itemDefinitions = games[1].Data(games[1].Segments[11]);
        byte[] itemKindTables = games[1].Data(games[1].Segments[10]);
        byte[] itemSpellPrices = games[1].Data(games[1].Segments[27]);
        foreach (JsonElement trace in oracle.RootElement.GetProperty("itemSelections").EnumerateArray())
        {
            if (trace.GetProperty("kind").GetUInt16() != ushort.MaxValue ||
                trace.GetProperty("subtype").GetUInt16() != ushort.MaxValue ||
                trace.GetProperty("result").GetUInt16() == 0)
                throw new InvalidDataException("C2 generated-item fixture is not a random item-construction call.");
            JsonElement templateCall = trace.GetProperty("templates")[0];
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            byte template = EpisodeTwoGeneratedItemSelectionRules.SelectRandomTemplate(
                itemSegment, trace.GetProperty("depth").GetUInt16(), ref random);
            if (template != templateCall.GetProperty("index").GetByte() ||
                random != templateCall.GetProperty("randomBefore").GetUInt32())
                throw new InvalidDataException($"C2 native generated-item selection case{itemSelectionCount} differs in template or RNG.");
            uint constructionRandom = random;
            ushort[] gameTime = trace.GetProperty("gameTime").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            if (gameTime.Length != 2 || trace.GetProperty("record").ValueKind != JsonValueKind.String)
                throw new InvalidDataException("C2 generated-item construction fixture is incomplete.");
            RecoveredEpisodeTwoStartWorld world = EpisodeTwoStartWorldRecovery.Create(games[1], [33, 33, 33, 33]);
            var items = new ItemStore(world, games[1]);
            ushort generatedHandle = EpisodeTwoGeneratedItemFactoryRules.CreateTemplate(itemSegment, template,
                gameTime[0], gameTime[1], factoryData, itemDefinitions, ref constructionRandom,
                items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
                initializeModeZero: (selectedTemplate, handle, state) => EpisodeTwoGeneratedItemFactoryRules.InitializeActionClassOne(
                    selectedTemplate, handle, itemDefinitions, factoryData, itemSpellPrices,
                    itemKindTables.AsSpan(0xa59, 42), state, items.Allocate, items.Record,
                    items.CreateContainer, (container, child) => items.Append(container, child, false),
                    (purse, coin) => items.StackThiefCoin(purse, coin), items.Free));
            byte[] expectedRecord = Convert.FromHexString(trace.GetProperty("record").GetString()!);
            byte[] actualRecord = items.Record(generatedHandle);
            BinaryPrimitives.WriteUInt16LittleEndian(expectedRecord.AsSpan(8),
                BinaryPrimitives.ReadUInt16LittleEndian(actualRecord.AsSpan(8)));
            BinaryPrimitives.WriteUInt16LittleEndian(expectedRecord.AsSpan(0x1C), generatedHandle);
            if (generatedHandle == 0 || !actualRecord.AsSpan().SequenceEqual(expectedRecord) ||
                constructionRandom != trace.GetProperty("randomAfter").GetUInt32())
            {
                string differences = string.Join(",", actualRecord.Select((value, offset) => (value, offset))
                    .Where(pair => pair.value != expectedRecord[pair.offset]).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expectedRecord[pair.offset]:x2}"));
                throw new InvalidDataException($"C2 native generated-item construction case{itemSelectionCount} differs in root record ({differences}) or RNG {constructionRandom:x8}/{trace.GetProperty("randomAfter").GetUInt32():x8}.");
            }
            ushort nativeContainer = BinaryPrimitives.ReadUInt16LittleEndian(
                Convert.FromHexString(trace.GetProperty("record").GetString()!).AsSpan(8));
            if (nativeContainer != 0)
            {
                if (!nativeAllocations.TryGetValue(nativeContainer, out byte[]? expectedContainer) ||
                    expectedContainer.Length < 45 || ItemStore.Word(expectedContainer, 36) != 1)
                    throw new InvalidDataException("C2 nested-item fixture has no single-item native container.");
                ushort nativeChild = ItemStore.Word(expectedContainer, 43);
                if (!nativeAllocations.TryGetValue(nativeChild, out byte[]? expectedChild))
                    throw new InvalidDataException("C2 nested-item fixture has no native currency child.");
                ushort actualContainerHandle = ItemStore.Word(actualRecord, 8);
                byte[] actualContainer = items.Record(actualContainerHandle);
                ushort actualChildHandle = items.Contents(actualContainerHandle).Single();
                BinaryPrimitives.WriteUInt16LittleEndian(expectedContainer.AsSpan(43), actualChildHandle);
                if (!actualContainer.AsSpan().SequenceEqual(expectedContainer) ||
                    !items.Record(actualChildHandle).AsSpan().SequenceEqual(expectedChild))
                    throw new InvalidDataException($"C2 native generated-item nested records differ in case{itemSelectionCount}.");
            }
            itemSelectionCount++;
        }
        if (itemSelectionCount != 8)
            throw new InvalidDataException("C2 native generated-item selection or construction cases are missing.");
        int dispatcherCalls = 0, dispatchedRecords = 0, nestedContainers = 0, currencyRecords = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("itemFactoryCalls").EnumerateArray())
        {
            ushort requestedKind = trace.GetProperty("kind").GetUInt16();
            ushort subtype = trace.GetProperty("subtype").GetUInt16();
            ushort depth = trace.GetProperty("depth").GetUInt16();
            ushort mode = trace.GetProperty("mode").GetUInt16();
            byte[] expected = Convert.FromHexString(trace.GetProperty("record").GetString()!);
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            ushort kind = requestedKind == 0
                ? EpisodeTwoRandomItemKindRules.Select(itemKindTables.AsSpan(0xa59, 42), 0, depth, ref random)
                : requestedKind;
            if (expected.Length == 0 || expected[0] != kind)
                throw new InvalidDataException($"C2 native random-item dispatcher case{dispatcherCalls} selected an unexpected record kind.");
            byte[]? actual;
            if (kind == 18)
            {
                ushort[] priceInputs = trace.GetProperty("currencyPriceInputs").EnumerateArray()
                    .Select(value => value.GetUInt16()).ToArray();
                if (priceInputs.Length != 2) throw new InvalidDataException("C2 native currency factory price inputs are incomplete.");
                byte[] currencyData = factoryData.ToArray();
                BinaryPrimitives.WriteUInt16LittleEndian(currencyData.AsSpan(0x4d66), priceInputs[0]);
                BinaryPrimitives.WriteUInt16LittleEndian(currencyData.AsSpan(0x00a8), priceInputs[1]);
                actual = EpisodeTwoCurrencyFactoryRules.Create(subtype, depth, currencyData, itemDefinitions, ref random);
                currencyRecords++;
            }
            else if (kind == 16)
            {
                RecoveredEpisodeTwoStartWorld factoryWorld = EpisodeTwoStartWorldRecovery.Create(games[1], [33, 33, 33, 33]);
                var factoryItems = new ItemStore(factoryWorld, games[1]);
                factoryItems.RestoreNextHandle(trace.GetProperty("nextHandleBefore").GetUInt16());
                ushort factoryHandle = EpisodeTwoRandomItemFactoryRules.CreateKindSixteen(mode, depth, subtype,
                    itemDefinitions, factoryData, itemSpellPrices, itemKindTables.AsSpan(0xa59, 42),
                    ref random, factoryItems.Allocate,
                    (parent, child) => factoryItems.Append(parent, child, false), factoryItems.Free);
                actual = factoryHandle == 0 ? null : factoryItems.Record(factoryHandle);
                JsonElement[] expectedAllocations = trace.GetProperty("allocations").EnumerateArray().ToArray();
                foreach (JsonElement allocationTrace in expectedAllocations)
                {
                    ushort expectedHandle = allocationTrace.GetProperty("handle").GetUInt16();
                    byte[] expectedRecord = Convert.FromHexString(allocationTrace.GetProperty("hex").GetString()!);
                    if (!factoryItems.Records.TryGetValue(expectedHandle, out byte[]? actualAllocation) ||
                        !actualAllocation.AsSpan().SequenceEqual(expectedRecord))
                        throw new InvalidDataException($"C2 native kind-sixteen dispatcher case{dispatcherCalls} allocation {expectedHandle:x4} differs.");
                }
                if (factoryItems.NextHandle != trace.GetProperty("nextHandleAfter").GetUInt16() ||
                    factoryItems.Records.Count(record => expectedAllocations.Any(allocation =>
                        allocation.GetProperty("handle").GetUInt16() == record.Key)) != expectedAllocations.Length)
                    throw new InvalidDataException($"C2 native kind-sixteen dispatcher case{dispatcherCalls} allocator differs.");
                nestedContainers++;
            }
            else actual = kind switch
            {
                1 => EpisodeTwoRandomItemFactoryRules.CreateKindOne(mode, depth, subtype, itemDefinitions, ref random),
                2 => EpisodeTwoRandomItemFactoryRules.CreateKindTwo(mode, depth, subtype, itemDefinitions, itemSpellPrices, ref random),
                5 => EpisodeTwoRandomItemFactoryRules.CreateKindFive(mode, depth, subtype, itemDefinitions, ref random),
                6 => EpisodeTwoRandomItemFactoryRules.CreateKindSix(mode, depth, subtype, itemDefinitions, factoryData, ref random),
                8 => EpisodeTwoRandomItemFactoryRules.CreateKindEight(mode, depth, subtype, itemDefinitions, ref random),
                10 => EpisodeTwoRandomItemFactoryRules.CreateKindTen(mode, depth, subtype, itemDefinitions, ref random),
                _ => throw new InvalidDataException($"C2 native random-item fixture reached unclassified kind{kind}.")
            };
            if (actual is null)
            {
                throw new InvalidDataException($"C2 native random-item kind{kind} has no managed factory replay.");
            }
            else
            {
                if (!actual.AsSpan().SequenceEqual(expected) || random != trace.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException($"C2 native random-item dispatcher case{dispatcherCalls} differs in record or RNG.");
                dispatchedRecords++;
            }
            dispatcherCalls++;
        }
        if (dispatcherCalls != 17 || dispatchedRecords != 17 || nestedContainers != 1 || currencyRecords != 2)
            throw new InvalidDataException("C2 generated-level random-item dispatcher fixture is incomplete.");
        byte[] lineOfSightSegment = games[1].Data(games[1].Segments[17]);
        int itemVisibilityCount = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("itemVisibility").EnumerateArray())
        {
            ushort[] args = trace.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            byte[] map = Convert.FromHexString(trace.GetProperty("map").GetString()!);
            if (args.Length != 4 || map.Length != 0x3000) throw new InvalidDataException("C2 item visibility fixture is malformed.");
            List<(ushort X, ushort Y)> visited = [];
            bool visible = VisibilityRules.HasLineOfSight(new((short)args[0], (short)args[1]), new((short)args[2], (short)args[3]),
                point =>
                {
                    visited.Add(((ushort)point.X, (ushort)point.Y));
                    byte tile = map[(point.Y * 64 + point.X) * 3];
                    return (lineOfSightSegment[0xF6 + tile * 4] & 0x40) == 0;
                });
            (ushort X, ushort Y)[] expectedCells = trace.GetProperty("cells").EnumerateArray()
                .Select(cell => ((ushort)cell[0].GetUInt16(), (ushort)cell[1].GetUInt16())).ToArray();
            if (visible != (trace.GetProperty("result").GetInt32() != 0) || !visited.SequenceEqual(expectedCells))
                throw new InvalidDataException($"C2 native item visibility case{itemVisibilityCount} differs in result or visited cells.");
            itemVisibilityCount++;
        }
        if (itemVisibilityCount != 8) throw new InvalidDataException("C2 native item visibility cases are missing.");
        JsonElement itemBefore = oracle.RootElement.GetProperty("stages").GetProperty("floorItems");
        JsonElement itemAfter = oracle.RootElement.GetProperty("stages").GetProperty("beforeTraps");
        byte[] itemData = Convert.FromHexString(itemBefore.GetProperty("data").GetString()!);
        byte[] expectedItemData = Convert.FromHexString(itemAfter.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> itemRecords = itemBefore.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var itemObjects = new Dictionary<byte, byte[]>();
        var itemObjectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort objectHandle = ItemStore.Word(itemData, 0x4a66 + index * 2);
            if (objectHandle == 0) continue;
            if (!itemRecords.TryGetValue(objectHandle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException("C2 floor-item fixture has an unresolved map-object record.");
            itemObjects.Add((byte)index, record);
            itemObjectHandles.Add((byte)index, objectHandle);
        }
        ushort itemStagePlayerHandle = ItemStore.Word(itemData, 0x4ef0);
        var itemPlayer = new RecoveredEpisodeTwoNewPlayer(itemData, itemStagePlayerHandle, itemRecords);
        var itemWorld = new RecoveredEpisodeTwoStartWorld(itemPlayer,
            (short)ItemStore.Word(itemData, 0x0388), (short)ItemStore.Word(itemData, 0x038a),
            new(itemData[0x4e23], itemData[0x4e22]), itemObjects, itemObjectHandles);
        var itemStore = new ItemStore(itemWorld, games[1]);
        ushort listHandle = ItemStore.Word(itemData, 0x4fd2);
        ushort itemsBefore = listHandle == 0 ? (ushort)0 : ItemStore.Word(itemStore.Record(listHandle), 0);
        uint itemPopulationRandom = ItemStore.Read32(itemData, 0x4fca);
        EpisodeTwoDungeonItemPopulationBuilder.Populate(games[1], itemData, itemStore,
            itemObjects, itemObjectHandles, ref itemPopulationRandom);
        listHandle = ItemStore.Word(itemData, 0x4fd2);
        ushort itemsAdded = (ushort)(ItemStore.Word(itemStore.Record(listHandle), 0) - itemsBefore);
        if (!itemData.AsSpan(0x0cf2, 0x3000).SequenceEqual(expectedItemData.AsSpan(0x0cf2, 0x3000)) ||
            !itemData.AsSpan(0x4a66, 512).SequenceEqual(expectedItemData.AsSpan(0x4a66, 512)) ||
            !itemData.AsSpan(0x4fca, 4).SequenceEqual(expectedItemData.AsSpan(0x4fca, 4)) ||
            ItemStore.Word(itemData, 0x4fd2) != ItemStore.Word(expectedItemData, 0x4fd2) ||
            itemPopulationRandom != ItemStore.Read32(expectedItemData, 0x4fca) || itemsAdded != 8)
            throw new InvalidDataException("C2 generated floor-item population differs in map, handles, list, count or RNG.");
        Dictionary<ushort, byte[]> actualItemRecords = itemStore.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        Dictionary<ushort, byte[]> expectedItemRecords = itemAfter.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        if (actualItemRecords.Count != expectedItemRecords.Count || expectedItemRecords.Any(pair =>
                !actualItemRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 generated floor-item population differs in complete heap records.");
        string transitionPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-transition-oracle.json.gz"));
        int categoryFifteenStageVariants = 0;
        int stairSourceCaches = 0;
        int stairCacheRestores = 0;
        int stairCacheCleanups = 0;
        int generatedArrivalScenes = 0;
        using (var transitionFile = File.OpenRead(transitionPath))
        using (var transitionGzip = new GZipStream(transitionFile, CompressionMode.Decompress))
        using (JsonDocument transitionOracle = JsonDocument.Parse(transitionGzip))
        {
            if (transitionOracle.RootElement.GetProperty("sourceSha256").GetString() != games[1].Sha256 ||
                transitionOracle.RootElement.GetProperty("resultSha256").GetString() !=
                    "abf1397a53bda932005e949984ce4d74753dac5856f72ad6af232482d06b3195")
                throw new InvalidDataException("C2 generated-level transition fixture targets a different executable or native capture.");
            JsonElement[] transitions = transitionOracle.RootElement.GetProperty("setup").GetProperty("transitions")
                .EnumerateArray().ToArray();
            JsonElement transitionSetup = transitionOracle.RootElement.GetProperty("setup");
            ushort[] directLevel3Arguments = transitionSetup.GetProperty("directLevel3LoaderArguments")
                .EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            int localAllocationStart = transitionOracle.RootElement.GetProperty("setup").GetProperty("localAllocationStart").GetInt32();
            int transitionStackOffset = transitionOracle.RootElement.GetProperty("setup").GetProperty("transitionStackOffset").GetInt32();
            if (transitionSetup.GetProperty("initialLevel").GetUInt16() != 0 ||
                !directLevel3Arguments.SequenceEqual(new ushort[] { 0, 0, 3 }) || transitions.Length != 2 ||
                transitions[0].GetProperty("destinationLevel").GetUInt16() != 4 ||
                transitions[1].GetProperty("destinationLevel").GetUInt16() != 5 ||
                transitionSetup.GetProperty("stairActionCaptures").GetArrayLength() != 2 ||
                transitions.Any(transition => transition.GetProperty("connection").GetUInt16() != 2 ||
                    transition.GetProperty("destinationEntry").GetUInt16() != 0 ||
                    transition.GetProperty("minimumStackPointer").GetInt32() <= localAllocationStart ||
                    transition.GetProperty("minimumStackPointer").GetInt32() >= transitionStackOffset))
                throw new InvalidDataException("C2 generated-level fixture is missing its native level-three/four down-stair transitions.");
            JsonElement[] stairActions = transitionSetup.GetProperty("stairActionCaptures").EnumerateArray().ToArray();
            ushort[] stairDestinations = [4, 5];
            uint[] stairRandom = [0x96d06456, 0xa2ed986c];
            string[] stairSourceDigests = ["460bf4a61362fd056892cec114e76a5a055c69d6aff61f19c5f1d48f8a5245e3",
                "733243cf06ac7b2a0500b5612847c463f49fb7332126aca0a14a57297bacc435"];
            ushort[] stairSourceNextHandles = [0x60da, 0x6172];
            int[] stairSourceNextPointers = [0xd8d0, 0xe400];
            void RequireStairSource(JsonElement transition, ushort level, int connection, ushort action,
                string expectedDigest, ushort expectedNextHandle, int expectedNextPointer)
            {
                JsonElement source = transition.GetProperty("source");
                byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceAllocations = source.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                int entry = 0x3da2 + level * 36 + connection * 4;
                EpisodeTwoStairConnection? found = EpisodeTwoGeneratedStairRules.FindConnection(sourceData, action);
                if (ItemStore.Word(sourceData, 0x0096) != level ||
                    sourceData[0x4e22] != sourceData[entry] || sourceData[0x4e23] != sourceData[entry + 1] ||
                    found is not { } stair || stair.Index != connection || stair.DestinationLevel !=
                        transition.GetProperty("destinationLevel").GetByte() || stair.DestinationEntry != sourceData[entry + 3] ||
                    transition.GetProperty("action").GetUInt16() != action || sourceAllocations.Count == 0 ||
                    NativeStateDigest(sourceData, sourceAllocations) != source.GetProperty("sha256").GetString() ||
                    source.GetProperty("sha256").GetString() != expectedDigest ||
                    source.GetProperty("nextHandle").GetUInt16() != expectedNextHandle ||
                    source.GetProperty("nextPointer").GetInt32() != expectedNextPointer)
                    throw new InvalidDataException($"Native generated stair action {action} source level {level} is incomplete or not on its recorded stair.");
            }
            void RequireSerializedSourceCache(JsonElement transition)
            {
                JsonElement source = transition.GetProperty("source");
                byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                var objects = new Dictionary<byte, byte[]>();
                var handles = new Dictionary<byte, ushort>();
                for (int index = 1; index < 256; index++)
                {
                    ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                    if (handle == 0) continue;
                    handles.Add((byte)index, handle);
                    objects.Add((byte)index, records[handle]);
                }
                ushort playerHandle = ItemStore.Word(data, 0x4ef0);
                var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
                var sourceWorld = new RecoveredEpisodeTwoStartWorld(player,
                    (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                    new(data[0x4e23], data[0x4e22]), objects, handles);
                ushort expectedHandle = source.GetProperty("nextGlobalHandle").GetUInt16();
                byte[] encoded = EpisodeTwoLevelCacheRecovery.Save(sourceWorld, expectedHandle);
                byte[] savedData = Convert.FromHexString(transition.GetProperty("state")
                    .GetProperty("dataSegment").GetString()!);
                JsonElement[] blocks = transition.GetProperty("state").GetProperty("globalAllocations")
                    .EnumerateArray().ToArray();
                JsonElement? saved = blocks.Cast<JsonElement?>().FirstOrDefault(block =>
                    block!.Value.GetProperty("handle").GetUInt16() == expectedHandle);
                if (saved is not { } cache || !cache.TryGetProperty("length", out JsonElement cacheLength) ||
                    !cache.TryGetProperty("hex", out JsonElement cacheHex) || cacheLength.GetInt32() != encoded.Length ||
                    !Convert.FromHexString(cacheHex.GetString()!).AsSpan().SequenceEqual(encoded) ||
                    ItemStore.Word(data, 0x0cd2) != encoded.Length ||
                    ItemStore.Word(data, 0x0cd4) != ItemStore.Word(savedData, 0x0cd4) ||
                    !data.AsSpan(0x0cd2, 6).SequenceEqual(savedData.AsSpan(0x0cd2, 6)) ||
                    ItemStore.Word(data, 0x3d9c + transition.GetProperty("sourceLevel").GetUInt16() * 36) != expectedHandle)
                    throw new InvalidDataException($"C2 stair action {transition.GetProperty("action").GetUInt16()} cache payload or GlobalAlloc metadata differs from native handle {expectedHandle:x4}.");
                VerifyGeneratedCacheRestore(games[1], sourceWorld, encoded,
                    source.GetProperty("nextHandle").GetUInt16());
                VerifyGeneratedFloorCleanup(games[1], sourceWorld,
                    source.GetProperty("nextHandle").GetUInt16(), transitionSetup);
                stairSourceCaches++;
                stairCacheRestores++;
                stairCacheCleanups++;
            }
            bool HasDispatchTrace(JsonElement trace, byte[] expectedSpecies, byte[] expectedModes)
            {
                JsonElement[] calls = trace.GetProperty("handlerCalls").EnumerateArray()
                    .Where(call => call.GetProperty("handler").GetString() == "dispatch").ToArray();
                return calls.Length == expectedSpecies.Length * expectedModes.Length && expectedSpecies.GroupBy(species => species).All(group =>
                    expectedModes.All(mode => calls.Count(call => call.GetProperty("species").GetByte() == group.Key &&
                        call.GetProperty("mode").GetByte() == mode) == group.Count()));
            }
            for (int index = 0; index < stairActions.Length; index++)
            {
                JsonElement action = stairActions[index], state = action.GetProperty("state");
                JsonElement trace = action.GetProperty("trace");
                if (trace.GetProperty("handlerCalls").GetArrayLength() != new[] { 42, 36 }[index] ||
                    trace.GetProperty("branchCalls").GetArrayLength() != new[] { 11, 9 }[index] ||
                    trace.GetProperty("randomCalls").GetArrayLength() != new[] { 424, 434 }[index] ||
                    !HasDispatchTrace(trace, index == 0 ? new byte[] { 29, 29, 29, 29, 29, 30, 30, 97, 8, 115, 83 } :
                        new byte[] { 3, 12, 19, 31, 35, 47, 53, 83, 106 }, new byte[] { 0, 1 }))
                    throw new InvalidDataException($"Native generated stair action {index + 1} scheduler trace is incomplete.");
                RequireStairSource(action, (ushort)(index + 3), 2, 10, stairSourceDigests[index],
                    stairSourceNextHandles[index], stairSourceNextPointers[index]);
                RequireSerializedSourceCache(action);
                byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> allocations = state.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                if (action.GetProperty("action").GetUInt16() != 10 ||
                    action.GetProperty("sourceLevel").GetUInt16() != index + 3 ||
                    action.GetProperty("destinationLevel").GetUInt16() != stairDestinations[index] ||
                    ItemStore.Word(data, 0x0096) != stairDestinations[index] ||
                    ItemStore.Word(data, 0x3d0a) != 26 || ItemStore.Read32(data, 0x4fca) != stairRandom[index] ||
                    allocations.Count != (index == 0 ? 78 : 80) ||
                    state.GetProperty("nextHandle").GetUInt16() != new ushort[] { 0x6172, 0x620a }[index] ||
                    state.GetProperty("nextPointer").GetInt32() != new[] { 0xe400, 0xefb0 }[index])
                    throw new InvalidDataException($"Native generated stair action {index + 1} differs in destination, clock, RNG or resulting heap.");
                if (NativeStateDigest(data, allocations) != state.GetProperty("sha256").GetString())
                    throw new InvalidDataException($"Native generated stair action {index + 1} state digest differs.");
            }
            JsonElement[] stairReturns = transitionSetup.GetProperty("stairReturnCaptures").EnumerateArray().ToArray();
            ushort[] returnDestinations = [3, 4];
            uint[] returnRandom = [0x9d18ba1b, 0x216c8a7d];
            string[] returnSourceDigests = ["f66c7064fc89f2e3c17dfe2435cc9db184d1cfc16be5488aec6882d2c9dd9afe",
                "ff90c10ecf623431be85d93b1b2264c44e01e9b98a3b5c1a2afcd59cc07000de"];
            ushort[] returnSourceNextHandles = [0x6172, 0x620a];
            int[] returnSourceNextPointers = [0xe400, 0xefb0];
            int[] returnAllocationCounts = [74, 78];
            if (stairReturns.Length != returnDestinations.Length)
                throw new InvalidDataException("C2 generated stair return captures are incomplete.");
            for (int index = 0; index < stairReturns.Length; index++)
            {
                JsonElement stairReturn = stairReturns[index], state = stairReturn.GetProperty("state");
                JsonElement trace = stairReturn.GetProperty("trace");
                if (trace.GetProperty("handlerCalls").GetArrayLength() != new[] { 16, 21 }[index] ||
                    trace.GetProperty("branchCalls").GetArrayLength() != new[] { 21, 4 }[index] ||
                    trace.GetProperty("randomCalls").GetArrayLength() != new[] { 6, 1 }[index] ||
                    !HasDispatchTrace(trace, index == 0 ? new byte[] { 2, 19, 20, 65, 73, 93, 104, 115 } :
                        new byte[] { 29, 29, 29, 29, 29, 30, 30, 97, 8, 115, 83 }, new byte[] { 1 }))
                    throw new InvalidDataException($"Native generated stair return {index + 1} scheduler trace is incomplete.");
                RequireStairSource(stairReturn, (ushort)(index + 4), 0, 9, returnSourceDigests[index],
                    returnSourceNextHandles[index], returnSourceNextPointers[index]);
                RequireSerializedSourceCache(stairReturn);
                byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> allocations = state.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                if (stairReturn.GetProperty("action").GetUInt16() != 9 ||
                    stairReturn.GetProperty("sourceLevel").GetUInt16() != index + 4 ||
                    stairReturn.GetProperty("destinationLevel").GetUInt16() != returnDestinations[index] ||
                    ItemStore.Word(data, 0x0096) != returnDestinations[index] ||
                    ItemStore.Word(data, 0x3d0a) != 26 || ItemStore.Read32(data, 0x4fca) != returnRandom[index] ||
                    allocations.Count != returnAllocationCounts[index] ||
                    state.GetProperty("nextHandle").GetUInt16() != new ushort[] { 0x61f6, 0x6296 }[index] ||
                    state.GetProperty("nextPointer").GetInt32() != new[] { 0xeca0, 0xf8d0 }[index] ||
                    NativeStateDigest(data, allocations) != state.GetProperty("sha256").GetString())
                    throw new InvalidDataException($"Native generated stair return {index + 1} differs in destination, clock, RNG or full heap.");
            }
            foreach ((int generatedLevel, byte[] connectionIndices) in new[]
                     { (3, new byte[] { 0, 2, 3 }), (4, new byte[] { 0, 1, 2, 3 }),
                       (5, new byte[] { 0, 1, 2, 3 }) })
            {
                byte[] data = Convert.FromHexString(transitionOracle.RootElement.GetProperty($"level{generatedLevel}")
                    .GetProperty("dataSegment").GetString()!);
                foreach (byte index in connectionIndices)
                {
                    int entry = 0x3da2 + generatedLevel * 36 + index * 4;
                    int x = data[entry + 1], y = data[entry];
                    data[0x4e23] = (byte)x; data[0x4e22] = (byte)y;
                    ushort action = index < 2 ? (ushort)9 : (ushort)10;
                    EpisodeTwoStairConnection? found = EpisodeTwoGeneratedStairRules.FindConnection(data, action);
                    if (data[entry + 2] == 0 || found is not { } connection || connection.Index != index ||
                        connection.DestinationLevel != data[entry + 2] || connection.DestinationEntry != data[entry + 3] ||
                        EpisodeTwoGeneratedStairRules.FindConnection(data, action == 9 ? (ushort)10 : (ushort)9) is not null)
                        throw new InvalidDataException($"C2 generated level {generatedLevel} stair connection {index} differs from native 1038:0bac lookup.");
                }
            }
            ReplayManagedStairActions(games[1], transitionSetup);
            ReplayLevelSixStairEntry(games[1], "episode-2-level-six-transition-episode-2.json.gz",
                "25d136fae61136ab252600484d3858e01ea0bb238eb644b551846b27a613b071",
                "3ca3a0b90cf83f2d7b12ca4d898d776e9d67570032740aece2b7fde6b7b4e7e4", "2026-10-23 10:20:30");
            ReplayLevelSixStairEntry(games[1], "episode-2-level-six-transition-clock-20261108.json.gz",
                "e21859795c3d7ccc6ce9f7dff483bbd591cf77d1f0f789145fe2c19308a57e6b",
                "3ddee6b569b394bf91af66c6e55d32cdf2fb3f5fd297d1b5c46fd7825428ce56", "2026-11-08 09:15:42");
            ReplayLevelSixStairEntry(games[1], "episode-2-level-six-transition-2026-11-02-clock.json.gz",
                "5ce04f41f4fd42946d29a82ba8efbc70f5e407d0f83de29791214fe68d8325b0",
                "a9a4317b29d55f40e62991f310b295280add8e268e7e8d63a890a8e0f7e0ca40", "2026-11-02 11:32:18");
            byte[] transitionCode = games[1].Data(games[1].Segments[7]);
            generatedLevelBuilderRuns += ReplayTransitionGeneratedLevels(games[1], transitionSetup);
            generatedArrivalScenes = ReplayGeneratedArrivalScenes(transitionOracle.RootElement, games[1]);
            foreach ((string name, int offset, int length) in new[]
                     { ("levelLoader", 0x07d4, 461), ("levelDispatcher", 0x09d0, 79),
                       ("stairCaller", 0x0bf6, 73), ("stairConnectionFinder", 0x0bac, 72),
                       ("freeFloorObjects", 0x1d36, 110), ("clearFloorMap", 0x1d08, 45),
                       ("generatedBuilder", 0x0c6c, 989) })
            {
                JsonElement slice = transitionOracle.RootElement.GetProperty("instructionSlices").GetProperty(name);
                if (slice.GetProperty("segmentIndex").GetInt32() != 7 ||
                    slice.GetProperty("offset").GetInt32() != offset ||
                    slice.GetProperty("length").GetInt32() != length ||
                    !Convert.ToHexString(SHA256.HashData(transitionCode.AsSpan(offset, length))).Equals(
                        slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"C2 native generated-level transition instruction slice {name} differs from CASTLE2.");
            }
            foreach ((string name, int segmentIndex, int offset, int length) in new[]
                     { ("nativeSeedClock", 2, 0x0846, 145), ("setRandomSeed", 8, 0x0394, 36) })
            {
                JsonElement slice = transitionOracle.RootElement.GetProperty("instructionSlices").GetProperty(name);
                byte[] code = games[1].Data(games[1].Segments[segmentIndex]);
                if (slice.GetProperty("segmentIndex").GetInt32() != segmentIndex ||
                    slice.GetProperty("offset").GetInt32() != offset || slice.GetProperty("length").GetInt32() != length ||
                    !Convert.ToHexString(SHA256.HashData(code.AsSpan(offset, length))).Equals(
                        slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"C2 native generated-level seed instruction slice {name} differs from CASTLE2.");
            }
            foreach ((string name, int segmentIndex, int offset, int length) in new[]
                     { ("saveCompanionsToFloor", 14, 0x1a3c, 89), ("writeFloorCache", 19, 0x1d8e, 618) })
            {
                JsonElement slice = transitionOracle.RootElement.GetProperty("instructionSlices").GetProperty(name);
                byte[] code = games[1].Data(games[1].Segments[segmentIndex]);
                if (slice.GetProperty("segmentIndex").GetInt32() != segmentIndex ||
                    slice.GetProperty("offset").GetInt32() != offset || slice.GetProperty("length").GetInt32() != length ||
                    !Convert.ToHexString(SHA256.HashData(code.AsSpan(offset, length))).Equals(
                        slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"C2 native generated-level cache instruction slice {name} differs from CASTLE2.");
            }
            foreach ((string name, int segmentIndex, int offset, int length) in new[]
                     { ("arrivalSceneEntry", 5, 0x07a4, 96), ("markNearby", 5, 0x11d2, 171),
                       ("hiddenRoomReveal", 17, 0x17ac, 635) })
            {
                JsonElement slice = transitionOracle.RootElement.GetProperty("instructionSlices").GetProperty(name);
                byte[] code = games[1].Data(games[1].Segments[segmentIndex]);
                if (slice.GetProperty("segmentIndex").GetInt32() != segmentIndex ||
                    slice.GetProperty("offset").GetInt32() != offset || slice.GetProperty("length").GetInt32() != length ||
                    !Convert.ToHexString(SHA256.HashData(code.AsSpan(offset, length))).Equals(
                        slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"C2 native generated-level scene instruction slice {name} differs from CASTLE2.");
            }
            JsonElement playerActionSlice = transitionOracle.RootElement.GetProperty("instructionSlices").GetProperty("playerAction");
            byte[] playerActionCode = games[1].Data(games[1].Segments[5]);
            int playerActionOffset = playerActionSlice.GetProperty("offset").GetInt32();
            int playerActionLength = playerActionSlice.GetProperty("length").GetInt32();
            if (playerActionSlice.GetProperty("segmentIndex").GetInt32() != 5 || playerActionOffset != 0 ||
                playerActionLength != 0x03e0 || Convert.ToHexStringLower(SHA256.HashData(
                    playerActionCode.AsSpan(playerActionOffset, playerActionLength))) != playerActionSlice.GetProperty("sha256").GetString())
                throw new InvalidDataException("C2 native player stair-action instruction slice differs from CASTLE2.");
            byte[] randomKindThresholds = Convert.FromHexString(
                transitionOracle.RootElement.GetProperty("containerKindThresholds").GetString()!);
            int randomKindCount = 0;
            for (int generatedLevel = 3; generatedLevel <= 5; generatedLevel++)
            {
                JsonElement levelStages = transitionOracle.RootElement.GetProperty($"level{generatedLevel}").GetProperty("stages");
                ReplayContainers(games[1], levelStages.GetProperty("beforeContainers"), levelStages.GetProperty("floorItems"), generatedLevel);
            }
            categoryFifteenStageVariants = ReplayKindFifteenContainerVariant(games[1], transitionOracle.RootElement);
            for (int generatedLevel = 4; generatedLevel <= 5; generatedLevel++)
            {
                JsonElement levelStages = transitionOracle.RootElement.GetProperty($"level{generatedLevel}").GetProperty("stages");
                ReplayFloorItems(games[1], levelStages.GetProperty("floorItems"), levelStages.GetProperty("beforeTraps"), generatedLevel);
                ReplayTraps(games[1], levelStages.GetProperty("beforeTraps"), levelStages.GetProperty("afterTraps"), generatedLevel);
            }
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    if (args.Length != 4) throw new InvalidDataException("C2 item-kind selection call has invalid arguments.");
                    uint random = call.GetProperty("randomBefore").GetUInt32();
                    ushort selected = EpisodeTwoRandomItemKindRules.Select(randomKindThresholds, args[2], args[3], ref random);
                    if (selected != call.GetProperty("selectedKind").GetUInt16() ||
                        random != call.GetProperty("selectionRandom").GetUInt32())
                        throw new InvalidDataException($"C2 random item-kind selection trace {call.GetProperty("callId").GetInt32()} differs in kind or RNG.");
                    randomKindCount++;
                }
            if (randomKindCount != 46)
                throw new InvalidDataException($"Expected 46 C2 random item-kind selection traces, found {randomKindCount}.");
            int kindOneCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 1) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindOne(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-one item construction case{kindOneCount} differs in record or RNG.");
                    kindOneCount++;
                }
            if (kindOneCount != 12)
                throw new InvalidDataException($"Expected 12 C2 kind-one item constructor traces, found {kindOneCount}.");
            byte[] spellPrices = games[1].Data(games[1].Segments[27]);
            int kindTwoCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 2) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindTwo(args[0], args[3], args[1],
                        itemDefinitions, spellPrices, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-two item construction case{kindTwoCount} differs in record or RNG.");
                    kindTwoCount++;
                }
            if (kindTwoCount != 8)
                throw new InvalidDataException($"Expected 8 C2 kind-two item constructor traces, found {kindTwoCount}.");
            int kindThreeCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 3) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindThree(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    uint expectedRandom = call.GetProperty("randomAfter").GetUInt32();
                    if (!actual.AsSpan().SequenceEqual(expected) || random != expectedRandom)
                        throw new InvalidDataException($"C2 native kind-three item construction case{kindThreeCount} differs: expected {Convert.ToHexString(expected)} at {expectedRandom:x8}, got {Convert.ToHexString(actual)} at {random:x8}.");
                    kindThreeCount++;
                }
            if (kindThreeCount != 1)
                throw new InvalidDataException($"Expected one C2 kind-three item constructor trace, found {kindThreeCount}.");
            int kindSixCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 6) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindSix(args[0], args[3], args[1],
                        itemDefinitions, spellPrices, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    uint expectedRandom = call.GetProperty("randomAfter").GetUInt32();
                    if (!actual.AsSpan().SequenceEqual(expected) || random != expectedRandom)
                        throw new InvalidDataException($"C2 native kind-six item construction case{kindSixCount} differs: expected {Convert.ToHexString(expected)} at {expectedRandom:x8}, got {Convert.ToHexString(actual)} at {random:x8}.");
                    kindSixCount++;
                }
            if (kindSixCount != 4)
                throw new InvalidDataException($"Expected 4 C2 kind-six item constructor traces, found {kindSixCount}.");
            int kindSevenCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 7) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindSeven(args[0], args[3], args[1],
                        itemDefinitions, spellPrices, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-seven item construction case{kindSevenCount} differs in record or RNG.");
                    kindSevenCount++;
                }
            if (kindSevenCount != 1)
                throw new InvalidDataException($"Expected one C2 kind-seven item constructor trace, found {kindSevenCount}.");
            int kindThirteenCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 13) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindThirteen(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-thirteen item construction case{kindThirteenCount} differs in record or RNG.");
                    kindThirteenCount++;
                }
            if (kindThirteenCount != 1)
                throw new InvalidDataException($"Expected one C2 kind-thirteen item constructor trace, found {kindThirteenCount}.");
            int kindEightCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 8) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindEight(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-eight item construction case{kindEightCount} differs in record or RNG.");
                    kindEightCount++;
                }
            if (kindEightCount != 6)
                throw new InvalidDataException($"Expected 6 C2 kind-eight item constructor traces, found {kindEightCount}.");
            int kindFourteenCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 14) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindFourteen(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-fourteen item construction case{kindFourteenCount} differs in record or RNG.");
                    kindFourteenCount++;
                }
            if (kindFourteenCount != 1)
                throw new InvalidDataException($"Expected one C2 kind-fourteen item constructor trace, found {kindFourteenCount}.");
            int kindSixteenCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 16) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    JsonElement expectedAllocations = call.GetProperty("newAllocations");
                    var childWorld = EpisodeTwoStartWorldRecovery.Create(games[1], [33, 33, 33, 33]);
                    var childItems = new ItemStore(childWorld, games[1]);
                    var handles = new List<ushort>();
                    ushort Allocate(byte[] record)
                    {
                        ushort handle = childItems.Allocate(record);
                        handles.Add(handle);
                        return handle;
                    }
                    bool Append(ushort parent, ushort child) => childItems.Append(parent, child, false);
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    ushort result = EpisodeTwoRandomItemFactoryRules.CreateKindSixteen(args[0], args[3], args[1],
                        itemDefinitions, factoryData, spellPrices, itemKindTables.AsSpan(0xa59, 42),
                        ref random, Allocate, Append, childItems.Free);
                    ushort[] contents = childItems.Contents(result);
                    if (handles.Count != expectedAllocations.GetArrayLength() || result != handles[0] ||
                        random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-sixteen constructor case{kindSixteenCount} differs: allocations {handles.Count}/{expectedAllocations.GetArrayLength()}, result {result:x4}/{handles[0]:x4}, RNG {random:x8}/{call.GetProperty("randomAfter").GetUInt32():x8}.");
                    int allocationNumber = 0;
                    foreach (JsonElement expected in expectedAllocations.EnumerateArray())
                    {
                        byte[] expectedRecord = Convert.FromHexString(expected.GetProperty("hex").GetString()!);
                        byte[] actual = childItems.Record(handles[allocationNumber]);
                        if (allocationNumber == 0)
                            for (int childIndex = 0; childIndex < contents.Length; childIndex++)
                                ItemStore.Put(expectedRecord, 43 + childIndex * 5, contents[childIndex]);
                        if (!actual.AsSpan().SequenceEqual(expectedRecord))
                            throw new InvalidDataException($"C2 native kind-sixteen constructor case{kindSixteenCount} allocation{allocationNumber} differs: {string.Join(',', actual.Select((value, offset) => (value, offset)).Where(pair => pair.offset >= expectedRecord.Length || pair.value != expectedRecord[pair.offset]).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{(pair.offset < expectedRecord.Length ? expectedRecord[pair.offset] : (byte)0):x2}"))}.");
                        allocationNumber++;
                    }
                    kindSixteenCount++;
                }
            if (kindSixteenCount != 3)
                throw new InvalidDataException($"Expected 3 C2 kind-sixteen item constructor traces, found {kindSixteenCount}.");
            int kindFiveCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 5) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindFive(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-five item construction case{kindFiveCount} differs in record or RNG.");
                    kindFiveCount++;
                }
            if (kindFiveCount != 4)
                throw new InvalidDataException($"Expected 4 C2 kind-five item constructor traces, found {kindFiveCount}.");
            int kindTenCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 10) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindTen(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-ten item construction case{kindTenCount} differs in record or RNG.");
                    kindTenCount++;
                }
            if (kindTenCount != 4)
                throw new InvalidDataException($"Expected 4 C2 kind-ten item constructor traces, found {kindTenCount}.");
            int kindElevenCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("containerFactoryCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    if (call.GetProperty("selectedKind").GetUInt16() != 11) continue;
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    uint random = call.GetProperty("selectionRandom").GetUInt32();
                    byte[] actual = EpisodeTwoRandomItemFactoryRules.CreateKindEleven(args[0], args[3], args[1],
                        itemDefinitions, ref random);
                    byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
                    if (!actual.AsSpan().SequenceEqual(expected) || random != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native kind-eleven item construction case{kindElevenCount} differs in record or RNG.");
                    kindElevenCount++;
                }
            if (kindElevenCount != 1)
                throw new InvalidDataException($"Expected one C2 kind-eleven item constructor trace, found {kindElevenCount}.");
            int propertyCount = 0;
            foreach (JsonProperty levelCalls in transitionOracle.RootElement.GetProperty("itemPropertyCalls").EnumerateObject())
                foreach (JsonElement call in levelCalls.Value.EnumerateArray())
                {
                    ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    if (args.Length != 6 || call.GetProperty("recordBefore").ValueKind != JsonValueKind.String ||
                        call.GetProperty("recordAfter").ValueKind != JsonValueKind.String)
                        throw new InvalidDataException("C2 item-property append trace is incomplete.");
                    byte[] record = Convert.FromHexString(call.GetProperty("recordBefore").GetString()!);
                    uint randomBefore = call.GetProperty("randomBefore").GetUInt32();
                    bool appended = EpisodeTwoItemPropertyRules.Append(ref record, args[0], args[1], args[2], args[3], args[4], (byte)args[5]);
                    if (!appended || call.GetProperty("result").GetInt32() != 1 ||
                        !record.AsSpan().SequenceEqual(Convert.FromHexString(call.GetProperty("recordAfter").GetString()!)) ||
                        randomBefore != call.GetProperty("randomAfter").GetUInt32())
                        throw new InvalidDataException($"C2 native item-property append case{propertyCount} differs in record or RNG.");
                    propertyCount++;
                }
            if (propertyCount != 48)
                throw new InvalidDataException($"Expected 48 C2 item-property append traces, found {propertyCount}.");
        }
        int count = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("roomPlacements").EnumerateArray())
        {
            short width = trace.GetProperty("width").GetInt16();
            short height = trace.GetProperty("height").GetInt16();
            short roomWidth = trace.GetProperty("roomWidth").GetInt16();
            short roomHeight = trace.GetProperty("roomHeight").GetInt16();
            byte[] map = Convert.FromHexString(trace.GetProperty("map").GetString()!);
            if (map.Length != height * 192) throw new InvalidDataException("C2 room-placement fixture has an invalid map span.");
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            MapPosition? placed = EpisodeTwoDungeonRoomRules.TryPlace(map, width, height,
                roomWidth, roomHeight, ref random);
            bool expectedPlaced = trace.GetProperty("placed").GetBoolean();
            if ((placed is not null) != expectedPlaced || random != trace.GetProperty("randomAfter").GetUInt32())
                throw new InvalidDataException($"C2 native room placement case{count} differs in result or RNG.");
            if (placed is MapPosition origin &&
                (origin.X != trace.GetProperty("origin")[0].GetInt32() || origin.Y != trace.GetProperty("origin")[1].GetInt32()))
                throw new InvalidDataException($"C2 native room placement case{count} chose a different origin.");
            count++;
        }
        if (count != 11) throw new InvalidDataException("C2 native room-placement cases are missing.");
        int geometryCount = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("roomGeometry").EnumerateArray())
        {
            short width = trace.GetProperty("width").GetInt16();
            short height = trace.GetProperty("height").GetInt16();
            short roomWidth = trace.GetProperty("roomWidth").GetInt16();
            short roomHeight = trace.GetProperty("roomHeight").GetInt16();
            JsonElement origin = trace.GetProperty("origin");
            byte[] map = Convert.FromHexString(trace.GetProperty("mapBefore").GetString()!);
            if (map.Length != 0x3000) throw new InvalidDataException("C2 room-geometry fixture has an invalid map span.");
            Span<byte> mapSpan = map.AsSpan(0, height * 192);
            var point = new MapPosition(origin[0].GetInt16(), origin[1].GetInt16());
            if (trace.GetProperty("kind").GetString() == "carve")
                EpisodeTwoDungeonRoomRules.Carve(mapSpan, width, height, point, roomWidth, roomHeight);
            else if (trace.GetProperty("kind").GetString() == "light")
                EpisodeTwoDungeonRoomRules.Light(mapSpan, width, height, point, roomWidth, roomHeight);
            else throw new InvalidDataException("C2 room-geometry fixture has an unknown operation.");
            if (!map.AsSpan().SequenceEqual(Convert.FromHexString(trace.GetProperty("mapAfter").GetString()!)))
                throw new InvalidDataException($"C2 native room geometry case{geometryCount} differs.");
            geometryCount++;
        }
        if (geometryCount != 7) throw new InvalidDataException("C2 native room-geometry cases are missing.");
        int corridorCount = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("corridors").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("dataBefore").GetString()!);
            if (data.Length != 65536) throw new InvalidDataException("C2 corridor fixture has an invalid data segment.");
            JsonElement args = trace.GetProperty("nativeArgs");
            uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca, 4));
            byte[] appearances = Convert.FromHexString(trace.GetProperty("tileAppearances").GetString()!);
            byte[] floorClasses = Convert.FromHexString(trace.GetProperty("tileFloorClasses").GetString()!);
            EpisodeTwoDungeonCorridorRules.Carve(data, appearances, floorClasses, args[1].GetUInt16(), args[2].GetUInt16(),
                new(args[3].GetInt16(), args[4].GetInt16()), new(args[5].GetInt16(), args[6].GetInt16()),
                (_, _) => throw new InvalidDataException("Captured C2 corridor unexpectedly allocated a trap."), ref random);
            byte[] expectedMap = Convert.FromHexString(trace.GetProperty("mapAfter").GetString()!);
            byte[] expectedHandles = Convert.FromHexString(trace.GetProperty("objectHandlesAfter").GetString()!);
            int mapDifferences = data.AsSpan(0x0cf2, 0x3000).SequenceEqual(expectedMap) ? 0 :
                data.AsSpan(0x0cf2, 0x3000).ToArray().Zip(expectedMap).Count(pair => pair.First != pair.Second);
            string mapMismatch = string.Join(",", data.AsSpan(0x0cf2, 0x3000).ToArray().Select((value, index) => (value, index))
                .Where(pair => pair.value != expectedMap[pair.index]).Take(8)
                .Select(pair => $"{pair.index:x}:{pair.value:x2}/{expectedMap[pair.index]:x2}"));
            int handleDifferences = data.AsSpan(0x4a66, 512).SequenceEqual(expectedHandles) ? 0 :
                data.AsSpan(0x4a66, 512).ToArray().Zip(expectedHandles).Count(pair => pair.First != pair.Second);
            uint expectedRandom = trace.GetProperty("randomAfter").GetUInt32();
            if (mapDifferences != 0 || handleDifferences != 0 || random != expectedRandom)
                throw new InvalidDataException($"C2 native corridor case{corridorCount} differs: {mapDifferences} map bytes ({mapMismatch}), {handleDifferences} handle bytes, RNG {random:x8}/{expectedRandom:x8}.");
            corridorCount++;
        }
        if (corridorCount != 14) throw new InvalidDataException("C2 native corridor cases are missing.");
        int connectionCount = 0;
        byte[] connectionAppearances = Convert.FromHexString(oracle.RootElement.GetProperty("corridors")[0].GetProperty("tileAppearances").GetString()!);
        byte[] connectionFloorClasses = Convert.FromHexString(oracle.RootElement.GetProperty("corridors")[0].GetProperty("tileFloorClasses").GetString()!);
        foreach (JsonElement trace in oracle.RootElement.GetProperty("connections").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("dataBefore").GetString()!);
            JsonElement args = trace.GetProperty("nativeArgs");
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            ushort recordOffset = args[0].GetUInt16();
            ReadOnlySpan<byte> roomRecord = recordOffset == 0 ? ReadOnlySpan<byte>.Empty : data.AsSpan(recordOffset);
            EpisodeTwoDungeonConnectionRules.Connect(data, connectionAppearances, connectionFloorClasses,
                roomRecord, args[1].GetUInt16(), args[2].GetUInt16(), args[3].GetUInt16(),
                args[4].GetUInt16(), args[5].GetUInt16(),
                (_, _) => throw new InvalidDataException("Captured C2 room connection unexpectedly allocated a trap."), ref random);
            byte[] expectedMap = Convert.FromHexString(trace.GetProperty("mapAfter").GetString()!);
            byte[] expectedHandles = Convert.FromHexString(trace.GetProperty("objectHandlesAfter").GetString()!);
            bool mapMatches = data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedMap);
            bool handlesMatch = data.AsSpan(0x4A66, 512).SequenceEqual(expectedHandles);
            uint expectedRandom = trace.GetProperty("randomAfter").GetUInt32();
            if (!mapMatches || !handlesMatch || random != expectedRandom)
                throw new InvalidDataException($"C2 native room connection case{connectionCount} differs: map {mapMatches}, handles {handlesMatch}, RNG {random:x8}/{expectedRandom:x8}.");
            connectionCount++;
        }
        if (connectionCount != 8) throw new InvalidDataException("C2 native room-connection cases are missing.");
        int passageCount = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("passages").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("dataBefore").GetString()!);
            JsonElement args = trace.GetProperty("nativeArgs");
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            ushort recordOffset = args[0].GetUInt16();
            ReadOnlySpan<byte> roomRecord = recordOffset == 0 ? ReadOnlySpan<byte>.Empty : data.AsSpan(recordOffset);
            EpisodeTwoDungeonPassage passage = EpisodeTwoDungeonPassageRules.Carve(data,
                connectionAppearances, connectionFloorClasses, roomRecord,
                args[1].GetUInt16(), args[2].GetUInt16(), args[3].GetUInt16(), args[4].GetUInt16(),
                (_, _) => throw new InvalidDataException("Captured C2 passage unexpectedly allocated a trap."), ref random);
            JsonElement selector = oracle.RootElement.GetProperty("selectors")[passageCount];
            JsonElement outputs = selector.GetProperty("outputs");
            if (passage.StartDirection != outputs[0].GetUInt16() || passage.EndDirection != outputs[1].GetUInt16() ||
                passage.Start.X != outputs[2].GetInt16() || passage.Start.Y != outputs[3].GetInt16() ||
                passage.Target.X != outputs[4].GetInt16() || passage.Target.Y != outputs[5].GetInt16())
                throw new InvalidDataException($"C2 passage selector case{passageCount} differs: got {passage.StartDirection}/{passage.EndDirection} {passage.Start}/{passage.Target}, expected {outputs[0].GetUInt16()}/{outputs[1].GetUInt16()} ({outputs[2].GetInt16()},{outputs[3].GetInt16()})/({outputs[4].GetInt16()},{outputs[5].GetInt16()}).");
            byte[] expectedMap = Convert.FromHexString(trace.GetProperty("mapAfter").GetString()!);
            byte[] expectedHandles = Convert.FromHexString(trace.GetProperty("objectHandlesAfter").GetString()!);
            uint expectedRandom = trace.GetProperty("randomAfter").GetUInt32();
            bool mapMatches = data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedMap);
            bool handlesMatch = data.AsSpan(0x4A66, 512).SequenceEqual(expectedHandles);
            if (!mapMatches || !handlesMatch || random != expectedRandom)
                throw new InvalidDataException($"C2 passage case{passageCount} differs: map {mapMatches}, handles {handlesMatch}, RNG {random:x8}/{expectedRandom:x8}.");
            passageCount++;
        }
        if (passageCount != 6 || oracle.RootElement.GetProperty("selectors").GetArrayLength() != passageCount)
            throw new InvalidDataException("C2 native passage-selector cases are missing.");
        byte[] selectorData = Convert.FromHexString(oracle.RootElement.GetProperty("dataSegment").GetString()!);
        int selectorProbeCount = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("passageSelectorProbes").EnumerateArray())
        {
            JsonElement room = trace.GetProperty("room"), origin = trace.GetProperty("origin");
            uint random = trace.GetProperty("seed").GetUInt32();
            EpisodeTwoDungeonPassage passage = EpisodeTwoDungeonPassageRules.Select(selectorData, ReadOnlySpan<byte>.Empty,
                room[0].GetUInt16(), room[1].GetUInt16(), origin[0].GetUInt16(), origin[1].GetUInt16(), ref random);
            JsonElement outputs = trace.GetProperty("outputs");
            if (passage.StartDirection != outputs[0].GetUInt16() || passage.EndDirection != outputs[1].GetUInt16() ||
                passage.Start.X != outputs[2].GetInt16() || passage.Start.Y != outputs[3].GetInt16() ||
                passage.Target.X != outputs[4].GetInt16() || passage.Target.Y != outputs[5].GetInt16() ||
                random != trace.GetProperty("randomAfter").GetUInt32())
                throw new InvalidDataException($"C2 native passage-selector probe{selectorProbeCount} differs.");
            selectorProbeCount++;
        }
        if (selectorProbeCount != 7) throw new InvalidDataException("C2 native passage-selector probes are missing.");
        int floorSelectionCount = 0;
        foreach (JsonElement trace in oracle.RootElement.GetProperty("floorSelections").EnumerateArray())
        {
            byte[] data = selectorData.ToArray();
            Convert.FromHexString(trace.GetProperty("map").GetString()!).CopyTo(data, 0x0CF2);
            Convert.FromHexString(trace.GetProperty("objectHandles").GetString()!).CopyTo(data, 0x4A66);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA, 4), trace.GetProperty("randomBefore").GetUInt32());
            Dictionary<ushort, byte[]> allocations = trace.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            MapPosition? position = EpisodeTwoDungeonFloorPlacementRules.Find(data,
                trace.GetProperty("mode").GetUInt16(), index =>
                {
                    ushort handle = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A66 + index * 2, 2));
                    if (!allocations.TryGetValue(handle, out byte[]? record) || record.Length < 8)
                        throw new InvalidDataException($"C2 floor selector references unrecovered object {index}.");
                    return new(BinaryPrimitives.ReadUInt16LittleEndian(record),
                        BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(2)), record[4], record[5],
                        BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(6)));
                }, ref random);
            bool expectedFound = trace.GetProperty("result").GetUInt16() != 0;
            if ((position is not null) != expectedFound || random != trace.GetProperty("randomAfter").GetUInt32() ||
                position is MapPosition selected && (selected.X != trace.GetProperty("x").GetInt16() ||
                    selected.Y != trace.GetProperty("y").GetInt16()))
                throw new InvalidDataException($"C2 native floor-selection case{floorSelectionCount} differs: got {position}/{random:x8}, expected found={expectedFound} at ({trace.GetProperty("x").GetInt16()},{trace.GetProperty("y").GetInt16()})/{trace.GetProperty("randomAfter").GetUInt32():x8}.");
            floorSelectionCount++;
        }
        if (floorSelectionCount == 0) throw new InvalidDataException("C2 native floor-selection cases are missing.");
        JsonElement trapPopulation = oracle.RootElement.GetProperty("trapPopulation")[0];
        byte[] populationData = Convert.FromHexString(trapPopulation.GetProperty("dataBefore").GetString()!);
        Dictionary<ushort, byte[]> trapRecords = trapPopulation.GetProperty("allocationsBefore").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<byte, byte[]> trapObjects = [];
        Dictionary<byte, ushort> trapHandles = [];
        for (int index = 1; index < 256; index++)
        {
            ushort tableHandle = BinaryPrimitives.ReadUInt16LittleEndian(populationData.AsSpan(0x4a66 + index * 2, 2));
            if (tableHandle == 0) continue;
            trapHandles.Add((byte)index, tableHandle);
            if (!trapRecords.TryGetValue(tableHandle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException("C2 trap-population fixture has an unresolved map-object handle.");
            trapObjects.Add((byte)index, record);
        }
        ushort playerHandle = BinaryPrimitives.ReadUInt16LittleEndian(populationData.AsSpan(0x4ef0, 2));
        var trapPlayer = new RecoveredEpisodeTwoNewPlayer(populationData, playerHandle, trapRecords);
        var trapWorld = new RecoveredEpisodeTwoStartWorld(trapPlayer,
            (short)BinaryPrimitives.ReadUInt16LittleEndian(populationData.AsSpan(0x388, 2)),
            (short)BinaryPrimitives.ReadUInt16LittleEndian(populationData.AsSpan(0x38a, 2)),
            new(populationData[0x4e23], populationData[0x4e22]), trapObjects, trapHandles);
        var trapStore = new ItemStore(trapWorld, games[1]);
        uint populationRandom = BinaryPrimitives.ReadUInt32LittleEndian(populationData.AsSpan(0x4fca, 4));
        EpisodeTwoDungeonTrapPopulationBuilder.Populate(games[1], populationData, trapStore,
            trapObjects, trapHandles, ref populationRandom);
        byte[] expectedPopulationData = Convert.FromHexString(trapPopulation.GetProperty("dataAfter").GetString()!);
        if (!populationData.AsSpan(0, 0x6000).SequenceEqual(expectedPopulationData.AsSpan(0, 0x6000)) ||
            populationRandom != BinaryPrimitives.ReadUInt32LittleEndian(expectedPopulationData.AsSpan(0x4fca, 4)))
        {
            string differences = string.Join(",", populationData.AsSpan(0, 0x6000).ToArray().Select((value, offset) => (value, offset))
                .Where(pair => pair.value != expectedPopulationData[pair.offset]).Take(12)
                .Select(pair => $"{pair.offset:x4}:{pair.value:x2}/{expectedPopulationData[pair.offset]:x2}"));
            throw new InvalidDataException($"C2 native additional-trap population differs in data or RNG: {differences}; RNG {populationRandom:x8}/{BinaryPrimitives.ReadUInt32LittleEndian(expectedPopulationData.AsSpan(0x4fca, 4)):x8}.");
        }
        Dictionary<ushort, byte[]> actualTrapRecords = trapStore.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in trapHandles)
            if (!actualTrapRecords.ContainsKey(pair.Value)) actualTrapRecords.Add(pair.Value, trapObjects[pair.Key]);
        Dictionary<ushort, byte[]> expectedTrapRecords = trapPopulation.GetProperty("allocationsAfter").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        if (actualTrapRecords.Count != expectedTrapRecords.Count || expectedTrapRecords.Any(pair =>
                !actualTrapRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 native additional-trap population differs in allocated heap records.");
        JsonElement trap = oracle.RootElement.GetProperty("corridorTrapProbe");
        byte[] trapData = Convert.FromHexString(trap.GetProperty("dataBefore").GetString()!);
        byte[] expectedTrapData = Convert.FromHexString(trap.GetProperty("dataAfter").GetString()!);
        byte[] expectedTrapMap = Convert.FromHexString(trap.GetProperty("mapAfter").GetString()!);
        byte[] expectedTrapHandles = Convert.FromHexString(trap.GetProperty("objectHandlesAfter").GetString()!);
        byte[] oldTrapHandles = Convert.FromHexString(trap.GetProperty("objectHandlesBefore").GetString()!);
        JsonElement allocation = trap.GetProperty("newAllocations")[0];
        ushort handle = allocation.GetProperty("handle").GetUInt16();
        ushort pointer = BinaryPrimitives.ReadUInt16LittleEndian(expectedTrapData.AsSpan(handle, 2));
        byte expectedTrapRecord = Convert.FromHexString(allocation.GetProperty("hex").GetString()!)[4];
        int slot = -1;
        for (int index = 1; index < 256; index++)
            if (BinaryPrimitives.ReadUInt16LittleEndian(oldTrapHandles.AsSpan(index * 2, 2)) == 0)
            {
                slot = index;
                break;
            }
        int trapRecordLength = allocation.GetProperty("length").GetInt32();
        if (slot < 0 || trapRecordLength != 8 ||
            BinaryPrimitives.ReadUInt16LittleEndian(expectedTrapHandles.AsSpan(slot * 2, 2)) != handle)
            throw new InvalidDataException("C2 corridor trap allocation fixture is invalid.");
        int trapCalls = 0;
        JsonElement trapArgs = trap.GetProperty("nativeArgs");
        uint trapRandom = BinaryPrimitives.ReadUInt32LittleEndian(trapData.AsSpan(0x4FCA, 4));
        EpisodeTwoDungeonCorridorRules.Carve(trapData,
            Convert.FromHexString(oracle.RootElement.GetProperty("corridors")[0].GetProperty("tileAppearances").GetString()!),
            Convert.FromHexString(oracle.RootElement.GetProperty("corridors")[0].GetProperty("tileFloorClasses").GetString()!),
            trapArgs[1].GetUInt16(), trapArgs[2].GetUInt16(),
            new(trapArgs[3].GetInt16(), trapArgs[4].GetInt16()),
            new(trapArgs[5].GetInt16(), trapArgs[6].GetInt16()),
            (_, kind) =>
            {
                if (++trapCalls != 1 || kind != expectedTrapRecord)
                    throw new InvalidDataException("C2 corridor trap callback differs from the native selector.");
                BinaryPrimitives.WriteUInt16LittleEndian(trapData.AsSpan(handle, 2), pointer);
                byte[] trapRecord = new byte[trapRecordLength];
                trapRecord[4] = kind;
                trapRecord.CopyTo(trapData, pointer);
                BinaryPrimitives.WriteUInt16LittleEndian(trapData.AsSpan(0x4A66 + slot * 2, 2), handle);
                return (byte)slot;
            }, ref trapRandom);
        bool trapMapMatches = trapData.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedTrapMap);
        bool trapHandlesMatch = trapData.AsSpan(0x4A66, 512).SequenceEqual(expectedTrapHandles);
        bool trapRecordMatches = trapData.AsSpan(pointer, trapRecordLength).SequenceEqual(expectedTrapData.AsSpan(pointer, trapRecordLength));
        if (trapCalls != 1 || !trapMapMatches || !trapHandlesMatch || trapRandom != trap.GetProperty("randomAfter").GetUInt32() || !trapRecordMatches)
        {
            string differences = string.Join(",", trapData.AsSpan(0x0CF2, 0x3000).ToArray().Select((value, index) => (value, index))
                .Where(pair => pair.value != expectedTrapMap[pair.index]).Take(12)
                .Select(pair => $"{pair.index:x}:{pair.value:x2}/{expectedTrapMap[pair.index]:x2}"));
            throw new InvalidDataException($"C2 native corridor trap differs: callbacks {trapCalls}, map {trapMapMatches} ({differences}), handles {trapHandlesMatch}, record {trapRecordMatches}, RNG {trapRandom:x8}/{trap.GetProperty("randomAfter").GetUInt32():x8}.");
        }
        Console.WriteLine($"PASS C2 generated stages: {generatedLevelBuilderRuns} full native level-builder replays plus six captured level-six replays, three exact level-five-to-six/up-stair return session round trips, one exact level-six-to-seven/up-stair return session round trip, one exact cached level-seven re-entry, eight level-seven post-re-entry direction actions, eight level-six post-return, eight fresh-entry first actions, eight action3 follow-ups, eight fourth actions and 64 fifth actions from the captured 3/3/3 state, and eight first, 64 second and 512 third level-seven movement actions plus eight fourth actions after the southward prefix, a native Search that reveals one secret door across a day tick, and movement through that door; 1 level-six base-room replay with five creature records, four room-spawn searches, loot and map links; {alternateItemFactoryCases} alternate-seed item-factory calls and {alternatePropertyCalls} property appends; {specialRoomAssetCount} special-room catalog assets, {specialRoomSpawnSearches} level-four room-spawn searches, {randomSpecialRooms} random special-room selections/applications plus five full 21c4 replays and {randomSpecialDecorationCases} value-0xff random item decoration replay, {geometryCount} room carve/light calls, {count} placements, {connectionCount} level-three room connections plus level-four/five variable-room connection snapshots, {passageCount} selected passages, {selectorProbeCount} selector probes, {floorSelectionCount} floor selections, 5 container stages (levels3–5 plus two captured level-six inputs) plus {categoryFifteenStageVariants} seed-selected kind-fifteen full-stage replays, {itemSelectionCount} complete item graphs, {itemVisibilityCount} visibility checks, {dispatchedRecords} native item-factory records including {currencyRecords} currency and {nestedContainers} complete kind-sixteen constructions, {kindNineFactoryCount} kind-nine, {kindTwelveFactoryCount} kind-twelve and {kindFifteenFactoryCount} kind-fifteen native cases, 1 kind-three, 12 kind-one, 8 kind-two, 4 kind-six, 1 kind-seven, 6 kind-eight, 1 kind-eleven, 1 kind-thirteen, 4 kind-five, 4 kind-ten, 1 kind-fourteen and 3 kind-sixteen constructors, 48 native item-property appends, floor-item and trap stages for levels3–5 plus six captured level-six seeds with exact map/heap/list/RNG; {stairSourceCaches} occupied stair-source caches match native GlobalAlloc bytes; {stairCacheRestores} C2 cache restores match map/local state and rebuild actor lists; {stairCacheCleanups} C2 active-floor teardowns match the native stair loader's retained heap/map; {generatedArrivalScenes} stair-arrival scene maps; corridors: {corridorCount} carvers plus seeded trap allocation with exact map, records, object handles and RNG.");
    }

    static int ReplayGeneratedArrivalScenes(JsonElement transitionOracle, NeImage image)
    {
        JsonElement setup = transitionOracle.GetProperty("setup");
        JsonElement[] generated = setup.GetProperty("generatedLevelOutputs").EnumerateArray().ToArray();
        JsonElement[] scenes = setup.GetProperty("generatedLevelSceneStages").EnumerateArray()
            .Where(stage => stage.GetProperty("stage").GetString() == "afterScene").ToArray();
        if (generated.Length != 4 || scenes.Length != 5)
            throw new InvalidDataException("C2 native generated arrival scene snapshots are incomplete.");

        byte[] terrain = image.Data(image.Segments[17]);
        byte[] markers = Enumerable.Range(0, 256).Select(tile => terrain[0xF5 + tile * 4]).ToArray();
        byte[] definitions = Enumerable.Range(0, 256).Select(tile => terrain[0xF6 + tile * 4]).ToArray();
        for (int index = 0; index < generated.Length; index++)
        {
            byte[] data = Convert.FromHexString(generated[index].GetProperty("dataSegment").GetString()!);
            byte[] expected = Convert.FromHexString(scenes[index].GetProperty("dataSegment").GetString()!);
            ushort level = ItemStore.Word(data, 0x0096);
            int height = ItemStore.Word(data, 0x0388), width = ItemStore.Word(data, 0x038A);
            int entry = 0x3DA2 + level * 36;
            var arrival = new MapPosition(data[entry + 1], data[entry]);
            Span<byte> map = data.AsSpan(0x0CF2, height * 64 * 3);
            VisibilityRules.MarkNearby(map, width, height, arrival, ItemStore.Word(data, 0x4E26));
            int cell = (arrival.Y * 64 + arrival.X) * 3;
            if ((map[cell + 1] & 8) != 0)
                RoomRevealRules.Reveal(map, width, height, arrival, markers, definitions);
            if (scenes[index].GetProperty("level").GetUInt16() != level ||
                !map.SequenceEqual(expected.AsSpan(0x0CF2, map.Length)))
                throw new InvalidDataException($"C2 generated arrival scene {index + 1} map differs from native 1028:07a4.");
        }
        return generated.Length;
    }

    static void ReplayManagedStairActions(NeImage image, JsonElement setup)
    {
        DateTime nativeClock = DateTime.ParseExact("2026-10-23 10:20:30", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        foreach (JsonElement transition in setup.GetProperty("stairActionCaptures").EnumerateArray()
                     .Concat(setup.GetProperty("stairReturnCaptures").EnumerateArray()))
        {
            JsonElement source = transition.GetProperty("source"), state = transition.GetProperty("state");
            byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                handles.Add((byte)index, handle);
                objects.Add((byte)index, records[handle]);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), objects, handles);
            var caches = new Dictionary<ushort, byte[]>();
            JsonElement[] nativeBlocks = source.GetProperty("globalAllocations").EnumerateArray().ToArray();
            for (int level = 3; level <= 5; level++)
            {
                ushort handle = ItemStore.Word(data, 0x3d9c + level * 36);
                if (handle == 0) continue;
                JsonElement block = nativeBlocks.Single(item => item.GetProperty("handle").GetUInt16() == handle);
                caches.Add(handle, Convert.FromHexString(block.GetProperty("hex").GetString()!));
            }
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            try { session.Move(transition.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 managed generated stair action {transition.GetProperty("action").GetUInt16()} level {transition.GetProperty("sourceLevel").GetUInt16()} reached an unrecovered path.", exception);
            }
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            byte[] actual = session.World.Player.Data;
            IReadOnlyDictionary<ushort, byte[]> actualRecords = session.World.Player.Items;
            Dictionary<ushort, byte[]> completeActualRecords = actualRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (completeActualRecords.TryGetValue(pair.Value, out byte[]? record))
                {
                    if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                        throw new InvalidDataException("C2 managed stair replay map-object heap record differs from its object table.");
                }
                else completeActualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
            if (completeActualRecords.Count != expectedRecords.Count ||
                !actual.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                expectedRecords.Any(pair => !completeActualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                    !record.AsSpan().SequenceEqual(pair.Value)))
            {
                string dataDiff = string.Join(',', actual.AsSpan(0, 0x6000).ToArray()
                    .Select((value, offset) => (value, offset)).Where(pair => pair.value != expected[pair.offset])
                    .Take(12).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expected[pair.offset]:x2}"));
                string heapDiff = string.Join(',', expectedRecords.Where(pair =>
                        !completeActualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
                    .Take(5).Select(pair => $"{pair.Key:x4}"));
                throw new InvalidDataException($"C2 managed generated stair action {transition.GetProperty("action").GetUInt16()} level {transition.GetProperty("sourceLevel").GetUInt16()} differs: data[{dataDiff}], heap[{heapDiff}], count {completeActualRecords.Count}/{expectedRecords.Count}.");
            }
        }
    }

    static void ReplayLevelSixStairEntry(NeImage image, string fixtureName, string fixtureSha256,
        string resultSha256, string clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra", fixtureName));
        byte[] compressed = File.ReadAllBytes(path);
        if (!Convert.ToHexStringLower(SHA256.HashData(compressed)).Equals(fixtureSha256, StringComparison.Ordinal))
            throw new InvalidDataException("C2 level-six stair fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, source = root.GetProperty("input").GetProperty("source");
        JsonElement native = root.GetProperty("input").GetProperty("actionState");
        if (image.Sha256 != root.GetProperty("sourceSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != resultSha256 ||
            root.GetProperty("transition").GetProperty("destinationLevel").GetUInt16() != 6)
            throw new InvalidDataException("C2 level-six stair fixture targets another executable or transition.");

        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-six stair source has unresolved map object {index}.");
            handles.Add((byte)index, handle);
            objects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var caches = new Dictionary<ushort, byte[]>();
        JsonElement[] nativeBlocks = source.GetProperty("globalAllocations").EnumerateArray().ToArray();
        for (int level = 3; level <= 5; level++)
        {
            ushort handle = ItemStore.Word(data, 0x3d9c + level * 36);
            if (handle == 0) continue;
            JsonElement block = nativeBlocks.Single(item => item.GetProperty("handle").GetUInt16() == handle);
            caches.Add(handle, Convert.FromHexString(block.GetProperty("hex").GetString()!));
        }
        var cacheData = data.ToArray();
        var cacheWorld = world with
        {
            Player = world.Player with
            {
                Data = cacheData,
                Items = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
            },
            MapObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            ObjectHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value)
        };
        var cacheItems = new ItemStore(cacheWorld, image);
        cacheItems.RestoreNextHandle(source.GetProperty("nextHandle").GetUInt16());
        byte[] serializedLevelFive = EpisodeTwoLevelCacheRecovery.Save(cacheWorld, 0xa006);
        byte[] nativeLevelFive = Convert.FromHexString(native.GetProperty("globalAllocations").EnumerateArray()
            .Single(item => item.GetProperty("handle").GetUInt16() == 0xa006).GetProperty("hex").GetString()!);
        if (!serializedLevelFive.AsSpan().SequenceEqual(nativeLevelFive))
            throw new InvalidDataException("C2 level-six entry did not preserve level-five's native cache bytes.");
        DateTime nativeClock = DateTime.ParseExact(clock, "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        uint expectedSeed = ItemStore.Read32(Convert.FromHexString(native.GetProperty("dataSegment").GetString()!), 0x4f60);
        if (StartupClockRules.Sample(() => nativeClock, StartupClockRules.CompiledDefault) != expectedSeed)
            throw new InvalidDataException("C2 level-six fixture clock no longer yields its captured native floor seed.");
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
        try { session.Move(10); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 recorded level-five down stair did not reach captured level-six construction.", exception);
        }

        byte[] expectedData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = native.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-six stair map-object heap copy differs from its world record.");
        byte[] actualData = session.World.Player.Data;
        if (!actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            ItemStore.Word(actualData, 0x0096) != 6 ||
            ItemStore.Read32(actualData, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 public level-five-to-six stair replay differs from native gameplay data or complete heap.");
        if (fixtureName == "episode-2-level-six-transition-2026-11-02-clock.json.gz")
            ReplayLevelSixFirstMoves(image, root, nativeClock);

        JsonElement nativeReturn = root.GetProperty("level6Return").GetProperty("state");
        EpisodeTwoMoveResult returnMove;
        try { returnMove = session.Move(9); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 recorded level-six up stair did not restore the cached level-five floor.", exception);
        }
        expectedData = Convert.FromHexString(nativeReturn.GetProperty("dataSegment").GetString()!);
        expectedRecords = nativeReturn.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-six return map-object heap copy differs from its world record.");
        actualData = session.World.Player.Data;
        string returnDataDiff = string.Join(',', actualData.AsSpan(0, 0x6000).ToArray()
            .Select((value, offset) => (value, offset)).Where(pair => pair.value != expectedData[pair.offset])
            .Take(12).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expectedData[pair.offset]:x2}"));
        string returnHeapDiff = string.Join(',', expectedRecords.Where(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
            .Take(5).Select(pair => $"{pair.Key:x4}"));
        if (returnDataDiff.Length != 0 || ItemStore.Word(actualData, 0x0096) != 5 ||
            ItemStore.Read32(actualData, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || returnHeapDiff.Length != 0)
            throw new InvalidDataException($"C2 public level-six-to-five stair replay differs: data[{returnDataDiff}], heap[{returnHeapDiff}], count {actualRecords.Count}/{expectedRecords.Count}, level {ItemStore.Word(actualData, 0x0096)}, RNG {ItemStore.Read32(actualData, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, moved {returnMove.Moved}, reported clock {returnMove.State.Clock}, costs {ItemStore.Word(actualData, 0x4e1e):x4}/{ItemStore.Word(actualData, 0x4e1c):x4}/{ItemStore.Word(actualData, 0x4e1a):x4}.");

    }

    static void ReplayLevelSixFirstMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-transition-first-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "41efb46307f2603c71650d895ba791c880cf76ab49e7adb152235cb9685607d6")
            throw new InvalidDataException("C2 level-six first-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != parent.GetProperty("sourceSha256").GetString() ||
            root.GetProperty("parentFixtureSha256").GetString() !=
                "5ce04f41f4fd42946d29a82ba8efbc70f5e407d0f83de29791214fe68d8325b0" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("levelSixSeed").GetUInt32() != 0xee94b542 ||
            root.GetProperty("sourceStateSha256").GetString() != parent.GetProperty("input").GetProperty("actionState").GetProperty("sha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-six first-movement fixture lineage differs from its parent construction.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        digest.AppendData(Convert.FromHexString(root.GetProperty("sourceStateSha256").GetString()!));
        int matched = 0;
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort action = testCase.GetProperty("action").GetUInt16();
            int actionAx = testCase.GetProperty("actionAx").GetInt32();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            string traceDigestInput = $"{{\"action\":{action},\"actionAx\":{actionAx},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}";
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(traceDigestInput));

            JsonElement nativeEntry = parent.GetProperty("input").GetProperty("actionState");
            byte[] branchData = Convert.FromHexString(nativeEntry.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> branchRecords = nativeEntry.GetProperty("allocations")
                .EnumerateArray().ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            var branchObjects = new Dictionary<byte, byte[]>();
            var branchHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(branchData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!branchRecords.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six first-action fixture has unresolved map object {index}.");
                branchObjects.Add((byte)index, record);
                branchHandles.Add((byte)index, handle);
            }
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4ef0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038a),
                new(branchData[0x4e23], branchData[0x4e22]), branchObjects, branchHandles);
            var globalBlocks = nativeEntry.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => block);
            Dictionary<ushort, byte[]> branchCaches = globalBlocks.ToDictionary(pair => pair.Key,
                pair => Convert.FromHexString(pair.Value.GetProperty("hex").GetString()!));
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: branchCaches,
                generatedFloorNextHandle: nativeEntry.GetProperty("nextHandle").GetUInt16(),
                capturedLevelSixFreshEntry: true);
            EpisodeTwoMoveResult move = branchSession.Move(action);
            byte[] actualData = branchSession.World.Player.Data;
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                    block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = branchSession.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value);
            foreach (var pair in branchSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, branchSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(branchSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException($"C2 level-six direction {action} map-object heap differs from its world record.");
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            string dataDiff = string.Join(',', actualData.AsSpan(0, 0x6000).ToArray()
                .Select((value, offset) => (value, offset)).Where(pair => pair.value != expectedData[pair.offset])
                .Take(8).Select(pair => $"{pair.offset:x4}:{pair.value:x2}/{expectedData[pair.offset]:x2}"));
            string recordDiff = string.Join(',', expectedRecords.Where(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
                .Take(4).Select(pair => $"{pair.Key:x4}:{Convert.ToHexString(actualRecords.GetValueOrDefault(pair.Key) ?? [])}/{Convert.ToHexString(pair.Value)}"));
            bool cachesMatch = branchSession.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            if (move.Moved != (actionAx != 0) || (move.Message ?? "") != expectedMessage || dataDiff.Length != 0 ||
                actualData[0x4e23] != expectedData[0x4e23] || actualData[0x4e22] != expectedData[0x4e22] ||
                ItemStore.Read32(actualData, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                branchSession.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || recordDiff.Length != 0 || !cachesMatch)
                throw new InvalidDataException($"C2 native level-six seed first movement action{action} differs: moved={move.Moved}/{actionAx != 0}, message='{move.Message}'/'{expectedMessage}', data[{dataDiff}], RNG={ItemStore.Read32(actualData, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, next={branchSession.GeneratedFloorNextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}, heap={actualRecords.Count}/{expectedRecords.Count} [{recordDiff}], caches={cachesMatch}.");
            matched++;
        }
        if (Convert.ToHexStringLower(digest.GetHashAndReset()) != root.GetProperty("resultSha256").GetString() ||
            matched != 8)
            throw new InvalidDataException($"C2 level-six first-movement fixture result differs: matched {matched}.");
        Console.WriteLine("PASS C2 fresh level-six first movement: all eight directions match native data and heap, including the poison-gas trap.");
        ReplayLevelSixGasFollowup(image, parent, root, nativeClock);
    }

    static void ReplayLevelSixGasFollowup(NeImage image, JsonElement parent, JsonElement firstMoveFixture,
        DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-followup-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "af5d00269bf6c507460a0a6174c174e2eef40ff833c8c28b18541e08ba2fa33f")
            throw new InvalidDataException("C2 level-six gas follow-up fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        JsonElement firstMoves = parent.GetProperty("input").GetProperty("actionState");
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "41efb46307f2603c71650d895ba791c880cf76ab49e7adb152235cb9685607d6" ||
            root.GetProperty("parentResultSha256").GetString() != firstMoveFixture.GetProperty("resultSha256").GetString() ||
            root.GetProperty("sourceSha256").GetString() != firstMoveFixture.GetProperty("sourceSha256").GetString() ||
            root.GetProperty("sourceStateSha256").GetString() != firstMoveFixture.GetProperty("cases")[0]
                .GetProperty("state").GetProperty("sha256").GetString() ||
            firstMoveFixture.GetProperty("sourceStateSha256").GetString() !=
                parent.GetProperty("input").GetProperty("actionState").GetProperty("sha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-six gas follow-up fixture lineage differs from its parent.");

        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        digest.AppendData(Convert.FromHexString(root.GetProperty("sourceStateSha256").GetString()!));
        int matched = 0, refused = 0;
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));

            byte[] data = Convert.FromHexString(firstMoves.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = firstMoves.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas follow-up source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var sourceWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), objects, handles);
            Dictionary<ushort, byte[]> caches = firstMoves.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block =>
                    Convert.FromHexString(block.GetProperty("hex").GetString()!));
            var session = new EpisodeTwoStartSession(image, sourceWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches,
                generatedFloorNextHandle: firstMoves.GetProperty("nextHandle").GetUInt16(),
                capturedLevelSixFreshEntry: true);
            session.Move(1);
            byte[] beforeData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeRecords = session.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value.ToArray());
            EpisodeTwoMoveResult move;
            try { move = session.Move(action); }
            catch (NotSupportedException exception) when (action is 1 or 5)
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    session.World.Player.Items.Count != beforeRecords.Count || beforeRecords.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 level-six post-gas action{action} changed state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six post-gas movement-only action{action} refused: {exception.Message}", exception);
            }
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            bool recordsMatch = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                actualRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block =>
                    Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            string dataDiff = string.Join(',', Enumerable.Range(0, 0x6000)
                .Where(offset => session.World.Player.Data[offset] != expectedData[offset]).Take(8)
                .Select(offset => $"{offset:x4}:{session.World.Player.Data[offset]:x2}/{expectedData[offset]:x2}"));
            if (move.Moved != (testCase.GetProperty("actionAx").GetInt32() != 0) ||
                (move.Message ?? "") != expectedMessage ||
                dataDiff.Length != 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
                !recordsMatch || !cachesMatch)
                throw new InvalidDataException($"C2 native level-six post-gas action{action} differs: moved {move.Moved}/{testCase.GetProperty("actionAx").GetInt32() != 0}, message '{move.Message ?? ""}'/'{expectedMessage}', data[{dataDiff}], RNG {ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, next {session.GeneratedFloorNextHandle}/{expected.GetProperty("nextHandle").GetUInt16():x4}, records {recordsMatch}, caches {cachesMatch}.");
            matched++;
        }
        string actualResult = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actualResult != "90a7a0b5b1bb7a3e661babbcdb9d69b398a3654c834a51b5681da9431ea5527d" ||
            root.GetProperty("resultSha256").GetString() != actualResult || matched + refused != 8 || refused > 2)
            throw new InvalidDataException($"C2 level-six gas follow-up fixture result differs: matched {matched}, refused {refused}.");
        Console.WriteLine($"PASS C2 level-six post-gas frontier: {matched} directions match native; {refused} unrecovered creature-turn directions refuse atomically.");
        ReplayLevelSixGasThirdMoves(image, root, nativeClock);
    }

    static void ReplayLevelSixGasThirdMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-third-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "4836484153ee31f327c79c44f31c14b1b606f1694bea90a4792d735988294a7d")
            throw new InvalidDataException("C2 level-six gas third-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "af5d00269bf6c507460a0a6174c174e2eef40ff833c8c28b18541e08ba2fa33f" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 16)
            throw new InvalidDataException("C2 level-six gas third-move fixture lineage differs.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        int matched = 0, refused = 0;
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort secondAction = testCase.GetProperty("secondAction").GetUInt16();
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"secondAction\":{secondAction},\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));
            var firstMoves = LoadLevelSixFirstMoveSource();
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(firstMoves.Data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!firstMoves.Records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas third-move source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(firstMoves.Data, ItemStore.Word(firstMoves.Data, 0x4ef0), firstMoves.Records),
                (short)ItemStore.Word(firstMoves.Data, 0x0388), (short)ItemStore.Word(firstMoves.Data, 0x038a),
                new(firstMoves.Data[0x4e23], firstMoves.Data[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: firstMoves.Caches,
                generatedFloorNextHandle: firstMoves.NextHandle, capturedLevelSixFreshEntry: true);
            session.Move(1);
            EpisodeTwoMoveResult second = session.Move(secondAction);
            if (!second.Moved)
                throw new InvalidDataException($"C2 level-six gas second action{secondAction} did not reach its captured third-move source.");
            byte[] beforeData = session.World.Player.Data.ToArray();
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            Dictionary<ushort, byte[]> beforeRecords = SnapshotLevelSixRecords(session.World);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult actual;
            try { actual = session.Move(action); }
            catch (NotSupportedException exception) when (!expectedMoved)
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    !RecordsEqual(SnapshotLevelSixRecords(session.World), beforeRecords) ||
                    session.GeneratedFloorNextHandle != beforeNextHandle ||
                    !RecordsEqual(session.GeneratedFloorCaches, beforeCaches))
                    throw new InvalidDataException($"C2 level-six gas third action{action} changed state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six gas third moving action{action} after second action{secondAction} refused.", exception);
            }
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                    block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool recordsMatch = RecordsEqual(SnapshotLevelSixRecords(session.World), expectedRecords);
            bool cachesMatch = RecordsEqual(session.GeneratedFloorCaches, expectedCaches);
            int diff = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            if (actual.Moved != expectedMoved ||
                (actual.Message ?? "") != expectedMessage || diff >= 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-six gas third action{action} from second{secondAction} differs: moved {actual.Moved}/{expectedMoved}, data {diff}, RNG {ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, records {recordsMatch}, caches {cachesMatch}, next {session.GeneratedFloorNextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}, message '{actual.Message ?? ""}'/'{expectedMessage}'.");
            matched++;
        }
        string result = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (result != "a51e5170c85581baa78e04f804979e691c78c9509ea935a9f3816053a2e07c9e" ||
            root.GetProperty("resultSha256").GetString() != result || matched + refused != 16)
            throw new InvalidDataException($"C2 level-six gas third-move fixture result differs: {matched} matched, {refused} refused.");
        Console.WriteLine($"PASS C2 level-six gas third frontier: {matched} directions match native; {refused} unsupported blocked outcomes refuse atomically.");
        ReplayLevelSixGasFourthMoves(image, root, nativeClock);
    }

    static void ReplayLevelSixGasFourthMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-fourth-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "7e21895983c1ba2adc052d04ef1d60686c22f4debca044f1664fe69deaf42e45")
            throw new InvalidDataException("C2 level-six gas fourth-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "4836484153ee31f327c79c44f31c14b1b606f1694bea90a4792d735988294a7d" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 32)
            throw new InvalidDataException("C2 level-six gas fourth-move fixture lineage differs.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        int matched = 0, refused = 0;
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort secondAction = testCase.GetProperty("secondAction").GetUInt16();
            ushort thirdAction = testCase.GetProperty("thirdAction").GetUInt16();
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"secondAction\":{secondAction},\"thirdAction\":{thirdAction},\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));
            var firstMoves = LoadLevelSixFirstMoveSource();
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(firstMoves.Data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!firstMoves.Records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas fourth-move source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(firstMoves.Data, ItemStore.Word(firstMoves.Data, 0x4ef0), firstMoves.Records),
                (short)ItemStore.Word(firstMoves.Data, 0x0388), (short)ItemStore.Word(firstMoves.Data, 0x038a),
                new(firstMoves.Data[0x4e23], firstMoves.Data[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: firstMoves.Caches, generatedFloorNextHandle: firstMoves.NextHandle,
                capturedLevelSixFreshEntry: true);
            if (!session.Move(1).Moved || !session.Move(secondAction).Moved || !session.Move(thirdAction).Moved)
                throw new InvalidDataException($"C2 level-six gas prefix [1,{secondAction},{thirdAction}] did not reach its fourth-move source.");
            byte[] beforeData = session.World.Player.Data.ToArray();
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            Dictionary<ushort, byte[]> beforeRecords = SnapshotLevelSixRecords(session.World);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult actual;
            try { actual = session.Move(action); }
            catch (NotSupportedException exception) when (!expectedMoved)
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    !RecordsEqual(SnapshotLevelSixRecords(session.World), beforeRecords) ||
                    session.GeneratedFloorNextHandle != beforeNextHandle ||
                    !RecordsEqual(session.GeneratedFloorCaches, beforeCaches))
                    throw new InvalidDataException($"C2 level-six gas fourth action{action} changed state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six gas fourth moving action{action} after [1,{secondAction},{thirdAction}] refused.", exception);
            }
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(), record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool recordsMatch = RecordsEqual(SnapshotLevelSixRecords(session.World), expectedRecords);
            bool cachesMatch = RecordsEqual(session.GeneratedFloorCaches, expectedCaches);
            int diff = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            if (actual.Moved != expectedMoved || (actual.Message ?? "") != expectedMessage || diff >= 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-six gas fourth action{action} after [1,{secondAction},{thirdAction}] differs: moved {actual.Moved}/{expectedMoved}, data {diff}, records {recordsMatch}, caches {cachesMatch}.");
            matched++;
        }
        string result = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (result != "5661e03288e2bbf86d930faa6be67322e21199cd835aca26b9aa7e05bccf52f8" ||
            root.GetProperty("resultSha256").GetString() != result || matched + refused != 32)
            throw new InvalidDataException($"C2 level-six gas fourth-move fixture result differs: {matched} matched, {refused} refused.");
        Console.WriteLine($"PASS C2 level-six gas fourth frontier: {matched} directions match native; {refused} unsupported blocked outcomes refuse atomically.");
        ReplayLevelSixGasFifthMoves(image, root, nativeClock);
    }

    static void ReplayLevelSixGasFifthMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-fifth-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "35eb0e60f54ee661fa4196456d50fe7e1810dd4311bf7a74e2ba1e99932dd398")
            throw new InvalidDataException("C2 level-six gas fifth-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "7e21895983c1ba2adc052d04ef1d60686c22f4debca044f1664fe69deaf42e45" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 72)
            throw new InvalidDataException("C2 level-six gas fifth-move fixture lineage differs.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        int matched = 0, refused = 0;
        var refusedBranches = new List<string>();
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort secondAction = testCase.GetProperty("secondAction").GetUInt16();
            ushort thirdAction = testCase.GetProperty("thirdAction").GetUInt16();
            ushort fourthAction = testCase.GetProperty("fourthAction").GetUInt16();
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"secondAction\":{secondAction},\"thirdAction\":{thirdAction},\"fourthAction\":{fourthAction},\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));
            var firstMoves = LoadLevelSixFirstMoveSource();
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(firstMoves.Data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!firstMoves.Records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas fifth-move source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(firstMoves.Data, ItemStore.Word(firstMoves.Data, 0x4ef0), firstMoves.Records),
                (short)ItemStore.Word(firstMoves.Data, 0x0388), (short)ItemStore.Word(firstMoves.Data, 0x038a),
                new(firstMoves.Data[0x4e23], firstMoves.Data[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: firstMoves.Caches, generatedFloorNextHandle: firstMoves.NextHandle,
                capturedLevelSixFreshEntry: true);
            if (!session.Move(1).Moved || !session.Move(secondAction).Moved ||
                !session.Move(thirdAction).Moved || !session.Move(fourthAction).Moved)
                throw new InvalidDataException($"C2 level-six gas prefix [1,{secondAction},{thirdAction},{fourthAction}] did not reach its fifth-move source.");
            byte[] beforeData = session.World.Player.Data.ToArray();
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            Dictionary<ushort, byte[]> beforeRecords = SnapshotLevelSixRecords(session.World);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult actual;
            try { actual = session.Move(action); }
            catch (NotSupportedException exception) when (!expectedMoved)
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    !RecordsEqual(SnapshotLevelSixRecords(session.World), beforeRecords) ||
                    session.GeneratedFloorNextHandle != beforeNextHandle ||
                    !RecordsEqual(session.GeneratedFloorCaches, beforeCaches))
                    throw new InvalidDataException($"C2 level-six gas fifth action{action} changed state before refusing: {exception.Message}");
                refusedBranches.Add($"{secondAction}/{thirdAction}/{fourthAction}/{action}: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six gas fifth moving action{action} after [1,{secondAction},{thirdAction},{fourthAction}] refused.", exception);
            }
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(), record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool recordsMatch = RecordsEqual(SnapshotLevelSixRecords(session.World), expectedRecords);
            bool cachesMatch = RecordsEqual(session.GeneratedFloorCaches, expectedCaches);
            int diff = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            if (actual.Moved != expectedMoved || (actual.Message ?? "") != expectedMessage || diff >= 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-six gas fifth action{action} after [1,{secondAction},{thirdAction},{fourthAction}] differs: moved {actual.Moved}/{expectedMoved}, data {diff}, records {recordsMatch}, caches {cachesMatch}.");
            matched++;
        }
        string result = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (result != "f6a2ea46d781779af7b5e19a21fed95ab615e0c40a5b7ad694bb9753b51bb086" ||
            root.GetProperty("resultSha256").GetString() != result || matched + refused != 72 ||
            !refusedBranches.Select(branch => branch.Split(':', 2)[0]).Order(StringComparer.Ordinal)
                .SequenceEqual(new[] { "1/1/5/1", "1/5/1/1" }))
            throw new InvalidDataException($"C2 level-six gas fifth-move fixture result differs: {matched} matched, {refused} refused.");
        Console.WriteLine($"PASS C2 level-six gas fifth frontier: {matched} directions match native; {refused} blocked outcomes refuse atomically ({string.Join("; ", refusedBranches)}).");
        ReplayLevelSixGasSixthMoves(image, root, nativeClock);
    }

    static void ReplayLevelSixGasSixthMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-sixth-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "1a1e3f75aee039ee05f9e49b65d0c80966c7d25b1a73d8ef8eeeafba48082961")
            throw new InvalidDataException("C2 level-six gas sixth-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "35eb0e60f54ee661fa4196456d50fe7e1810dd4311bf7a74e2ba1e99932dd398" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 224)
            throw new InvalidDataException("C2 level-six gas sixth-move fixture lineage differs.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        int matched = 0, refused = 0;
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort secondAction = testCase.GetProperty("secondAction").GetUInt16();
            ushort thirdAction = testCase.GetProperty("thirdAction").GetUInt16();
            ushort fourthAction = testCase.GetProperty("fourthAction").GetUInt16();
            ushort fifthAction = testCase.GetProperty("fifthAction").GetUInt16();
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"secondAction\":{secondAction},\"thirdAction\":{thirdAction},\"fourthAction\":{fourthAction},\"fifthAction\":{fifthAction},\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));
            var firstMoves = LoadLevelSixFirstMoveSource();
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(firstMoves.Data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!firstMoves.Records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas sixth-move source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(firstMoves.Data, ItemStore.Word(firstMoves.Data, 0x4ef0), firstMoves.Records),
                (short)ItemStore.Word(firstMoves.Data, 0x0388), (short)ItemStore.Word(firstMoves.Data, 0x038a),
                new(firstMoves.Data[0x4e23], firstMoves.Data[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: firstMoves.Caches, generatedFloorNextHandle: firstMoves.NextHandle,
                capturedLevelSixFreshEntry: true);
            if (!session.Move(1).Moved || !session.Move(secondAction).Moved || !session.Move(thirdAction).Moved ||
                !session.Move(fourthAction).Moved || !session.Move(fifthAction).Moved)
                throw new InvalidDataException($"C2 level-six gas prefix [1,{secondAction},{thirdAction},{fourthAction},{fifthAction}] did not reach its sixth-move source.");
            byte[] beforeData = session.World.Player.Data.ToArray();
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            Dictionary<ushort, byte[]> beforeRecords = SnapshotLevelSixRecords(session.World);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult actual;
            try { actual = session.Move(action); }
            catch (NotSupportedException exception) when (!expectedMoved)
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    !RecordsEqual(SnapshotLevelSixRecords(session.World), beforeRecords) ||
                    session.GeneratedFloorNextHandle != beforeNextHandle ||
                    !RecordsEqual(session.GeneratedFloorCaches, beforeCaches))
                    throw new InvalidDataException($"C2 level-six gas sixth action{action} changed state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six gas sixth moving action{action} after [1,{secondAction},{thirdAction},{fourthAction},{fifthAction}] refused.", exception);
            }
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(), record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool recordsMatch = RecordsEqual(SnapshotLevelSixRecords(session.World), expectedRecords);
            bool cachesMatch = RecordsEqual(session.GeneratedFloorCaches, expectedCaches);
            int diff = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            if (actual.Moved != expectedMoved || (actual.Message ?? "") != expectedMessage || diff >= 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-six gas sixth action{action} after [1,{secondAction},{thirdAction},{fourthAction},{fifthAction}] differs: moved {actual.Moved}/{expectedMoved}, data {diff}, records {recordsMatch}, caches {cachesMatch}.");
            matched++;
        }
        string result = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (result != "c5f118a3a6df5439c6cd37f0df9f39df711ff84b69da9ffda25bb6bf154d4ca8" ||
            root.GetProperty("resultSha256").GetString() != result || matched + refused != 224)
            throw new InvalidDataException($"C2 level-six gas sixth-move fixture result differs: {matched} matched, {refused} refused.");
        Console.WriteLine($"PASS C2 level-six gas sixth frontier: {matched} directions match native; {refused} unsupported blocked outcomes refuse atomically.");
        ReplayLevelSixGasSeventhMoves(image, root, nativeClock);
    }


    static void ReplayLevelSixGasSeventhMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-seventh-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "4e55f79add357638500927428291ac85b16b9cfd9bf000267be616de5f6bf774")
            throw new InvalidDataException("C2 level-six gas seventh-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "1a1e3f75aee039ee05f9e49b65d0c80966c7d25b1a73d8ef8eeeafba48082961" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("cases").GetArrayLength() != 1104)
            throw new InvalidDataException("C2 level-six gas seventh-move fixture lineage differs.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        int matched = 0, refused = 0;
        foreach (JsonElement testCase in root.GetProperty("cases").EnumerateArray())
        {
            ushort secondAction = testCase.GetProperty("secondAction").GetUInt16();
            ushort thirdAction = testCase.GetProperty("thirdAction").GetUInt16();
            ushort fourthAction = testCase.GetProperty("fourthAction").GetUInt16();
            ushort fifthAction = testCase.GetProperty("fifthAction").GetUInt16();
            ushort sixthAction = testCase.GetProperty("sixthAction").GetUInt16();
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"secondAction\":{secondAction},\"thirdAction\":{thirdAction},\"fourthAction\":{fourthAction},\"fifthAction\":{fifthAction},\"sixthAction\":{sixthAction},\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));
            var firstMoves = LoadLevelSixFirstMoveSource();
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(firstMoves.Data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!firstMoves.Records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas seventh-move source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(firstMoves.Data, ItemStore.Word(firstMoves.Data, 0x4ef0), firstMoves.Records),
                (short)ItemStore.Word(firstMoves.Data, 0x0388), (short)ItemStore.Word(firstMoves.Data, 0x038a),
                new(firstMoves.Data[0x4e23], firstMoves.Data[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: firstMoves.Caches, generatedFloorNextHandle: firstMoves.NextHandle,
                capturedLevelSixFreshEntry: true);
            if (!session.Move(1).Moved || !session.Move(secondAction).Moved || !session.Move(thirdAction).Moved ||
                !session.Move(fourthAction).Moved || !session.Move(fifthAction).Moved || !session.Move(sixthAction).Moved)
                throw new InvalidDataException($"C2 level-six gas prefix [1,{secondAction},{thirdAction},{fourthAction},{fifthAction},{sixthAction}] did not reach its seventh-move source.");
            byte[] beforeData = session.World.Player.Data.ToArray();
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            Dictionary<ushort, byte[]> beforeRecords = SnapshotLevelSixRecords(session.World);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult actual;
            try { actual = session.Move(action); }
            catch (NotSupportedException exception) when (!expectedMoved)
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    !RecordsEqual(SnapshotLevelSixRecords(session.World), beforeRecords) ||
                    session.GeneratedFloorNextHandle != beforeNextHandle ||
                    !RecordsEqual(session.GeneratedFloorCaches, beforeCaches))
                    throw new InvalidDataException($"C2 level-six gas seventh action{action} changed state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six gas seventh moving action{action} after [1,{secondAction},{thirdAction},{fourthAction},{fifthAction},{sixthAction}] refused.", exception);
            }
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(), record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool recordsMatch = RecordsEqual(SnapshotLevelSixRecords(session.World), expectedRecords);
            bool cachesMatch = RecordsEqual(session.GeneratedFloorCaches, expectedCaches);
            int diff = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            if (actual.Moved != expectedMoved || (actual.Message ?? "") != expectedMessage || diff >= 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-six gas seventh action{action} after [1,{secondAction},{thirdAction},{fourthAction},{fifthAction},{sixthAction}] differs: moved {actual.Moved}/{expectedMoved}, data {diff}, records {recordsMatch}, caches {cachesMatch}.");
            matched++;
        }
        string result = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (result != "a998a3c96afb5831d89e115dfcd093cc5fc1e04783979378134b71a4a2f7885d" ||
            root.GetProperty("resultSha256").GetString() != result || matched + refused != 1104)
            throw new InvalidDataException($"C2 level-six gas seventh-move fixture result differs: {matched} matched, {refused} refused.");
        Console.WriteLine($"PASS C2 level-six gas seventh frontier: {matched} directions match native; {refused} unsupported blocked outcomes refuse atomically.");
        ReplayLevelSixGasEighthMoves(image, root, nativeClock);
    }


    static void ReplayLevelSixGasEighthMoves(NeImage image, JsonElement parent, DateTime nativeClock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-gas-eighth-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
                "31ee2d7a0e9c6551f137349febea9991fb0d8ced436509b4a148a72a3f2acb13")
            throw new InvalidDataException("C2 level-six gas eighth-move manifest bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("parentFixtureSha256").GetString() !=
                "4e55f79add357638500927428291ac85b16b9cfd9bf000267be616de5f6bf774" ||
            root.GetProperty("parentResultSha256").GetString() != parent.GetProperty("resultSha256").GetString() ||
            root.GetProperty("caseCount").GetInt32() != 6576 || root.GetProperty("chunkCount").GetInt32() != 7)
            throw new InvalidDataException("C2 level-six gas eighth-move manifest lineage differs.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Convert.FromHexString(root.GetProperty("parentResultSha256").GetString()!));
        int matched = 0, refused = 0, totalCases = 0, chunkIndex = 0;
        foreach (JsonElement chunkInfo in root.GetProperty("chunks").EnumerateArray())
        {
            string chunkPath = Path.Combine(Path.GetDirectoryName(path)!, chunkInfo.GetProperty("name").GetString()!);
            byte[] chunkBytes = File.ReadAllBytes(chunkPath);
            if (Convert.ToHexStringLower(SHA256.HashData(chunkBytes)) != chunkInfo.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-six gas eighth-move chunk {chunkIndex + 1} bytes changed.");
            using var chunkStream = new MemoryStream(chunkBytes);
            using var chunkGzip = new GZipStream(chunkStream, CompressionMode.Decompress);
            using var chunkDocument = JsonDocument.Parse(chunkGzip);
            JsonElement chunkRoot = chunkDocument.RootElement;
            chunkIndex++;
            if (chunkRoot.GetProperty("parentFixtureSha256").GetString() != root.GetProperty("parentFixtureSha256").GetString() ||
                chunkRoot.GetProperty("parentResultSha256").GetString() != root.GetProperty("parentResultSha256").GetString() ||
                chunkRoot.GetProperty("chunkIndex").GetInt32() != chunkIndex ||
                chunkRoot.GetProperty("chunkCount").GetInt32() != root.GetProperty("chunkCount").GetInt32() ||
                chunkRoot.GetProperty("cases").GetArrayLength() != chunkInfo.GetProperty("caseCount").GetInt32())
                throw new InvalidDataException($"C2 level-six gas eighth-move chunk {chunkIndex} lineage or count differs.");
            totalCases += chunkRoot.GetProperty("cases").GetArrayLength();
            foreach (JsonElement testCase in chunkRoot.GetProperty("cases").EnumerateArray())
            {
            ushort secondAction = testCase.GetProperty("secondAction").GetUInt16();
            ushort thirdAction = testCase.GetProperty("thirdAction").GetUInt16();
            ushort fourthAction = testCase.GetProperty("fourthAction").GetUInt16();
            ushort fifthAction = testCase.GetProperty("fifthAction").GetUInt16();
            ushort sixthAction = testCase.GetProperty("sixthAction").GetUInt16();
            ushort seventhAction = testCase.GetProperty("seventhAction").GetUInt16();
            ushort action = testCase.GetProperty("action").GetUInt16();
            JsonElement expected = testCase.GetProperty("state");
            digest.AppendData(Convert.FromHexString(expected.GetProperty("sha256").GetString()!));
            digest.AppendData(System.Text.Encoding.UTF8.GetBytes(
                $"{{\"firstAction\":1,\"secondAction\":{secondAction},\"thirdAction\":{thirdAction},\"fourthAction\":{fourthAction},\"fifthAction\":{fifthAction},\"sixthAction\":{sixthAction},\"seventhAction\":{seventhAction},\"action\":{action},\"actionAx\":{testCase.GetProperty("actionAx").GetInt32()},\"trace\":{testCase.GetProperty("trace").GetRawText()}}}"));
            var firstMoves = LoadLevelSixFirstMoveSource();
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(firstMoves.Data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!firstMoves.Records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-six gas eighth-move source has unresolved map object {index}.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(firstMoves.Data, ItemStore.Word(firstMoves.Data, 0x4ef0), firstMoves.Records),
                (short)ItemStore.Word(firstMoves.Data, 0x0388), (short)ItemStore.Word(firstMoves.Data, 0x038a),
                new(firstMoves.Data[0x4e23], firstMoves.Data[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: firstMoves.Caches, generatedFloorNextHandle: firstMoves.NextHandle,
                capturedLevelSixFreshEntry: true);
            if (!session.Move(1).Moved || !session.Move(secondAction).Moved || !session.Move(thirdAction).Moved ||
                !session.Move(fourthAction).Moved || !session.Move(fifthAction).Moved || !session.Move(sixthAction).Moved || !session.Move(seventhAction).Moved)
                throw new InvalidDataException($"C2 level-six gas prefix [1,{secondAction},{thirdAction},{fourthAction},{fifthAction},{sixthAction},{seventhAction}] did not reach its eighth-move source.");
            byte[] beforeData = session.World.Player.Data.ToArray();
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expectedData[0x4e23] != beforeData[0x4e23] || expectedData[0x4e22] != beforeData[0x4e22];
            Dictionary<ushort, byte[]> beforeRecords = SnapshotLevelSixRecords(session.World);
            Dictionary<ushort, byte[]> beforeCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult actual;
            try { actual = session.Move(action); }
            catch (NotSupportedException exception) when (!expectedMoved ||
                exception.Message == "This C2 generated-floor event or trap type is not recovered.")
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeData) ||
                    !RecordsEqual(SnapshotLevelSixRecords(session.World), beforeRecords) ||
                    session.GeneratedFloorNextHandle != beforeNextHandle ||
                    !RecordsEqual(session.GeneratedFloorCaches, beforeCaches))
                    throw new InvalidDataException($"C2 level-six gas eighth action{action} changed state before refusing: {exception.Message}");
                refused++;
                continue;
            }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-six gas eighth moving action{action} after [1,{secondAction},{thirdAction},{fourthAction},{fifthAction},{sixthAction},{seventhAction}] refused.", exception);
            }
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0));
            Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(), record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
            bool recordsMatch = RecordsEqual(SnapshotLevelSixRecords(session.World), expectedRecords);
            bool cachesMatch = RecordsEqual(session.GeneratedFloorCaches, expectedCaches);
            int diff = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            if (actual.Moved != expectedMoved || (actual.Message ?? "") != expectedMessage || diff >= 0 ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-six gas eighth action{action} after [1,{secondAction},{thirdAction},{fourthAction},{fifthAction},{sixthAction},{seventhAction}] differs: moved {actual.Moved}/{expectedMoved}, data {diff}, records {recordsMatch}, caches {cachesMatch}.");
            matched++;
            }
        }
        string result = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (result != "66126b5786879b627ad9889d81d5d6f4ce09b3a00fbe12e92ba0a6913747f295" ||
            root.GetProperty("resultSha256").GetString() != result || totalCases != root.GetProperty("caseCount").GetInt32() ||
            chunkIndex != root.GetProperty("chunkCount").GetInt32() || matched + refused != totalCases)
            throw new InvalidDataException($"C2 level-six gas eighth-move fixture result differs: {matched} matched, {refused} refused.");
        Console.WriteLine($"PASS C2 level-six gas eighth frontier: {matched} directions match native; {refused} unsupported blocked outcomes refuse atomically.");
    }

    static Dictionary<ushort, byte[]> SnapshotLevelSixRecords(RecoveredEpisodeTwoStartWorld world)
    {
        Dictionary<ushort, byte[]> records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        foreach (var pair in world.ObjectHandles) records[pair.Value] = world.MapObjects[pair.Key].ToArray();
        return records;
    }

    static bool RecordsEqual(IReadOnlyDictionary<ushort, byte[]> actual, IReadOnlyDictionary<ushort, byte[]> expected) =>
        actual.Count == expected.Count && expected.All(pair => actual.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));

    static (byte[] Data, Dictionary<ushort, byte[]> Records, Dictionary<ushort, byte[]> Caches, ushort NextHandle)
        LoadLevelSixFirstMoveSource()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-transition-2026-11-02-clock.json.gz"));
        using var stream = File.OpenRead(path);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement source = oracle.RootElement.GetProperty("input").GetProperty("actionState");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(), block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        return (data, records, caches, source.GetProperty("nextHandle").GetUInt16());
    }

    static void VerifyGeneratedCacheRestore(NeImage image, RecoveredEpisodeTwoStartWorld source,
        byte[] cache, ushort nextHandle)
    {
        byte[] data = source.Player.Data.ToArray();
        data.AsSpan(0x0cf2, 0x3000).Clear();
        data.AsSpan(0x4a66, 512).Clear();
        ItemStore.Put(data, 0x4fd2, (ushort)0);
        ItemStore.Put(data, 0x425a, (ushort)0);
        var destination = source with
        {
            Player = source.Player with { Data = data },
            MapObjects = new Dictionary<byte, byte[]>(),
            ObjectHandles = new Dictionary<byte, ushort>()
        };
        var items = new ItemStore(destination, image);
        items.RestoreNextHandle(nextHandle);
        RecoveredEpisodeTwoStartWorld restored = EpisodeTwoLevelCacheRecovery.Decode(cache, destination, items,
            out int consumed);
        if (consumed != cache.Length || restored.MapObjects.Count != source.MapObjects.Count ||
            restored.ObjectHandles.Count != source.ObjectHandles.Count ||
            !data.AsSpan(0x0cf2, 0x3000).SequenceEqual(source.Player.Data.AsSpan(0x0cf2, 0x3000)) ||
            ItemStore.Read32(data, 0x3d0a) != ItemStore.Read32(source.Player.Data, 0x3d0a) ||
            !data.AsSpan(0x4ee6, 10).SequenceEqual(source.Player.Data.AsSpan(0x4ee6, 10)))
            throw new InvalidDataException("C2 occupied generated-level cache restore differs in map, local state or record counts.");
        int actors = 0;
        foreach (var pair in source.MapObjects)
        {
            byte[] original = pair.Value, actual = restored.MapObjects[pair.Key];
            ushort oldActor = ItemStore.Word(original, 0), newActor = ItemStore.Word(actual, 0);
            if (!original.AsSpan(4, 4).SequenceEqual(actual.AsSpan(4, 4)) ||
                (oldActor == 0) != (newActor == 0))
                throw new InvalidDataException($"C2 cache object {pair.Key} changed outside its remapped handles.");
            if (oldActor == 0) continue;
            actors++;
            byte[] oldRecord = source.Player.Items[oldActor], newRecord = items.Record(newActor);
            if (oldRecord.Length != newRecord.Length || !oldRecord.AsSpan(0, 8).SequenceEqual(newRecord.AsSpan(0, 8)) ||
                !oldRecord.AsSpan(10, 18).SequenceEqual(newRecord.AsSpan(10, 18)) ||
                !oldRecord.AsSpan(30).SequenceEqual(newRecord.AsSpan(30)))
                throw new InvalidDataException($"C2 cached actor at map object {pair.Key} changed beyond its remapped inventory/self handles.");
        }
        ushort actorList = ItemStore.Word(data, 0x4fd2);
        if ((actors == 0) != (actorList == 0) ||
            actorList != 0 && ItemStore.Word(items.Record(actorList), 0) != actors)
            throw new InvalidDataException("C2 occupied cache restore did not rebuild the level actor registry.");
    }

    static void VerifyGeneratedFloorCleanup(NeImage image, RecoveredEpisodeTwoStartWorld source,
        ushort nextHandle, JsonElement transitionSetup)
    {
        byte[] data = source.Player.Data.ToArray();
        var records = source.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var cleanupSource = source with
        {
            Player = source.Player with { Data = data, Items = records },
            MapObjects = source.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            ObjectHandles = source.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
        };
        var items = new ItemStore(cleanupSource, image);
        items.RestoreNextHandle(nextHandle);
        RecoveredEpisodeTwoStartWorld cleared = EpisodeTwoLevelCacheRecovery.ClearActiveFloor(cleanupSource, items);
        JsonElement[] baseline = transitionSetup.GetProperty("generatedLevelInputs")[0]
            .GetProperty("allocations").EnumerateArray().ToArray();
        Dictionary<ushort, byte[]> expected = baseline.ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        if (items.NextHandle != nextHandle || items.Records.Count != expected.Count || expected.Any(pair =>
                !items.Records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            cleared.MapObjects.Count != 0 || cleared.ObjectHandles.Count != 0 ||
            data.AsSpan(0x0cf2, 0x3000).ContainsAnyExcept((byte)0) ||
            data.AsSpan(0x4a66, 512).ContainsAnyExcept((byte)0) ||
            ItemStore.Word(data, 0x4fd2) != 0 || ItemStore.Word(data, 0x425a) != 0)
            throw new InvalidDataException("C2 1038:1d36/1d08 active-floor teardown differs from the native stair loader input.");
    }

    static int ReplayTransitionGeneratedLevels(NeImage image, JsonElement setup)
    {
        JsonElement[] inputs = setup.GetProperty("generatedLevelInputs").EnumerateArray().ToArray();
        JsonElement[] outputs = setup.GetProperty("generatedLevelOutputs").EnumerateArray().ToArray();
        if (inputs.Length != 4 || outputs.Length != inputs.Length)
            throw new InvalidDataException("C2 stair loader generator input/output captures are incomplete.");
        for (int index = 0; index < inputs.Length; index++)
        {
            JsonElement input = inputs[index], output = outputs[index];
            byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
                (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]),
                new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
            var items = new ItemStore(world, image);
            items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
            byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            ushort level = input.GetProperty("level").GetUInt16();
            DateTime nativeClock = DateTime.ParseExact("2026-10-23 10:20:30", "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture);
            uint seed = StartupClockRules.Sample(() => nativeClock, StartupClockRules.CompiledDefault);
            if (ItemStore.Read32(expectedData, 0x4f48 + level * 4) != seed)
                throw new InvalidDataException("C2 stair generator output does not use the fixture's native DOS clock seed.");
            RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items,
                seed);
            Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
                .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                    record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in generated.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, generated.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(generated.MapObjects[pair.Key]))
                    throw new InvalidDataException($"C2 stair generator map object {pair.Key} differs between its world and heap record.");
            bool dataMatches = data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000));
            bool heapMatches = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            if (!dataMatches || !heapMatches || items.NextHandle != output.GetProperty("nextHandle").GetUInt16())
            {
                string dataDiff = string.Join(',', data.AsSpan(0, 0x6000).ToArray().Select((value, offset) => (value, offset))
                    .Where(pair => pair.value != expectedData[pair.offset]).Take(8)
                    .Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expectedData[pair.offset]:x2}"));
                string heapDiff = string.Join(',', expectedRecords.Where(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? actual) ||
                        !actual.AsSpan().SequenceEqual(pair.Value)).Take(4)
                    .Select(pair => $"{pair.Key:x4}:{(actualRecords.TryGetValue(pair.Key, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}/{Convert.ToHexString(pair.Value)}"));
                throw new InvalidDataException($"C2 stair generator replay {index + 1}: data[{dataDiff}], next {items.NextHandle:x4}/{output.GetProperty("nextHandle").GetUInt16():x4}, records {actualRecords.Count}/{expectedRecords.Count}, heap[{heapDiff}].");
            }
        }
        return inputs.Length;
    }

    static (int KindNine, int KindTwelve, int KindFifteen) ReplayRandomItemFactories(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-random-item-factories-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException("C2 random-item factory fixture targets a different executable.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            (int Segment, int Offset, int Length) expectedSlice = property.Name switch
            {
                "randomItemDispatcher" => (10, 0x07c0, 615),
                "kindNineConstructor" => (11, 0x10e4, 422),
                "kindTwelveConstructor" => (11, 0x0900, 294),
                "kindFifteenConstructor" => (11, 0x0470, 450),
                "kindSeventeenConstructor" => (11, 0x0e92, 0x45),
                "kindNineteenConstructor" => (11, 0x12d4, 0x7b),
                "levelSelector" => (11, 0x29f8, 118),
                _ => throw new InvalidDataException($"Unexpected C2 random-item factory instruction slice {property.Name}.")
            };
            if (slice.GetProperty("segmentIndex").GetInt32() != expectedSlice.Segment ||
                slice.GetProperty("offset").GetInt32() != expectedSlice.Offset ||
                slice.GetProperty("length").GetInt32() != expectedSlice.Length)
                throw new InvalidDataException($"C2 native random-item factory instruction slice {property.Name} points at a different function.");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (!Convert.ToHexString(SHA256.HashData(code.AsSpan(offset, length))).Equals(
                    slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"C2 native random-item factory instruction slice {property.Name} differs from CASTLE2.");
        }

        byte[] definitions = image.Data(image.Segments[11]);
        JsonElement nativeTables = root.GetProperty("nativeFactoryTables");
        if (!definitions.AsSpan(0x171, 8).SequenceEqual(Convert.FromHexString(
                nativeTables.GetProperty("kindTwelveSelection").GetString()!)) ||
            !definitions.AsSpan(0xa27, 0x12).SequenceEqual(Convert.FromHexString(
                nativeTables.GetProperty("kindTwelveRows").GetString()!)) ||
            !definitions.AsSpan(0x194, 6).SequenceEqual(Convert.FromHexString(
                nativeTables.GetProperty("kindFifteenSelection").GetString()!)) ||
            !definitions.AsSpan(0x635, 0x54).SequenceEqual(Convert.FromHexString(
                nativeTables.GetProperty("kindFifteenRows").GetString()!)))
            throw new InvalidDataException("C2 native kind-twelve or kind-fifteen selector and item tables differ from CASTLE2.");
        int kindNineCount = 0, kindTwelveCount = 0, kindFifteenCount = 0;
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
        {
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            ushort kind = trace.GetProperty("kind").GetUInt16();
            ushort mode = trace.GetProperty("mode").GetUInt16();
            ushort level = trace.GetProperty("level").GetUInt16();
            ushort subtype = trace.GetProperty("subtype").GetUInt16();
            byte[] actual = kind switch
            {
                9 => EpisodeTwoRandomItemFactoryRules.CreateKindNine(mode, level, subtype, definitions, ref random),
                12 => EpisodeTwoRandomItemFactoryRules.CreateKindTwelve(mode, level, subtype, definitions, ref random),
                15 => ReplayKindFifteen(image, definitions, trace, mode, level, subtype, ref random),
                _ => throw new InvalidDataException($"Unexpected C2 random item factory kind{kind}.")
            };
            byte[] expected = Convert.FromHexString(trace.GetProperty("record").GetString()!);
            if (!actual.AsSpan().SequenceEqual(expected) || random != trace.GetProperty("randomAfter").GetUInt32())
            {
                string differences = string.Join(",", actual.Select((value, offset) => (value, offset))
                    .Where(pair => pair.offset >= expected.Length || pair.value != expected[pair.offset])
                    .Select(pair => $"{pair.offset:x}:{pair.value:x2}/{(pair.offset < expected.Length ? expected[pair.offset] : (byte)0):x2}"));
                throw new InvalidDataException($"C2 native random item kind{kind} subtype{subtype} mode{mode:x} level{level} differs in record ({differences}; lengths {actual.Length}/{expected.Length}) or RNG {random:x8}/{trace.GetProperty("randomAfter").GetUInt32():x8}.");
            }
            if (kind == 9) kindNineCount++;
            else if (kind == 12) kindTwelveCount++;
            else kindFifteenCount++;
        }
        int kindSeventeenCount = 0;
        byte[] spellPrices = image.Data(image.Segments[27]);
        byte[] randomKindTables = image.Data(image.Segments[10]);
        byte[] contributionTables = image.Data(image.Segments[12]);
        foreach (JsonElement trace in root.GetProperty("kindSeventeenCases").EnumerateArray())
        {
            ushort subtype = trace.GetProperty("subtype").GetUInt16();
            byte[] expected = Convert.FromHexString(trace.GetProperty("record").GetString()!);
            if (!EpisodeTwoRandomItemFactoryRules.CreateKindSeventeen(subtype).AsSpan().SequenceEqual(expected) ||
                trace.GetProperty("randomAfter").GetUInt32() != trace.GetProperty("randomBefore").GetUInt32())
                throw new InvalidDataException($"C2 native kind-seventeen subtype {trace.GetProperty("subtype").GetUInt16()} differs in record or RNG.");
            if (subtype == 0)
            {
                var world = EpisodeTwoStartWorldRecovery.Create(image, [33, 33, 33, 33]);
                var items = new ItemStore(world, image);
                items.RestoreNextHandle(trace.GetProperty("nextHandleBefore").GetUInt16());
                uint random = trace.GetProperty("randomBefore").GetUInt32();
                ushort handle = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(17,
                    trace.GetProperty("mode").GetUInt16(), trace.GetProperty("level").GetUInt16(), definitions,
                    world.Player.Data, spellPrices, randomKindTables, contributionTables, items, ref random);
                if (handle != trace.GetProperty("handle").GetUInt16() ||
                    !items.Record(handle).AsSpan().SequenceEqual(expected) ||
                    random != trace.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException("C2 kind-seventeen heap dispatch differs from the native default-subtype trace.");
            }
            kindSeventeenCount++;
        }
        if (kindSeventeenCount != 3)
            throw new InvalidDataException($"Expected 3 C2 kind-seventeen constructor traces, found {kindSeventeenCount}.");
        int kindNineteenCount = 0;
        foreach (JsonElement trace in root.GetProperty("kindNineteenCases").EnumerateArray())
        {
            ushort subtype = trace.GetProperty("subtype").GetUInt16();
            byte[] expected = Convert.FromHexString(trace.GetProperty("record").GetString()!);
            if (!EpisodeTwoRandomItemFactoryRules.CreateKindNineteen(subtype).AsSpan().SequenceEqual(expected) ||
                trace.GetProperty("randomAfter").GetUInt32() != trace.GetProperty("randomBefore").GetUInt32())
                throw new InvalidDataException($"C2 native kind-nineteen subtype {subtype} differs in record or RNG.");
            if (subtype == 0)
            {
                var world = EpisodeTwoStartWorldRecovery.Create(image, [33, 33, 33, 33]);
                var items = new ItemStore(world, image);
                items.RestoreNextHandle(trace.GetProperty("nextHandleBefore").GetUInt16());
                uint random = trace.GetProperty("randomBefore").GetUInt32();
                ushort handle = EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(19,
                    trace.GetProperty("mode").GetUInt16(), trace.GetProperty("level").GetUInt16(), definitions,
                    world.Player.Data, spellPrices, randomKindTables, contributionTables, items, ref random);
                if (handle != trace.GetProperty("handle").GetUInt16() ||
                    !items.Record(handle).AsSpan().SequenceEqual(expected) ||
                    random != trace.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException("C2 kind-nineteen heap dispatch differs from the native default-subtype trace.");
            }
            kindNineteenCount++;
        }
        if (kindNineteenCount != 3)
            throw new InvalidDataException($"Expected 3 C2 kind-nineteen constructor traces, found {kindNineteenCount}.");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (cases.Length != 24 || kindNineCount != 12 || kindTwelveCount != 3 ||
            cases.Count(trace => trace.GetProperty("kind").GetUInt16() == 9 && trace.GetProperty("mode").GetUInt16() == 0x40) != 9 ||
            cases.Count(trace => trace.GetProperty("kind").GetUInt16() == 9 && trace.GetProperty("mode").GetUInt16() == 0x20) != 3 ||
            cases.Count(trace => trace.GetProperty("kind").GetUInt16() == 12 && trace.GetProperty("mode").GetUInt16() == 0x20) != 3 ||
            kindFifteenCount != 9 ||
            cases.Count(trace => trace.GetProperty("kind").GetUInt16() == 15 && trace.GetProperty("mode").GetUInt16() == 0x40) != 6 ||
            cases.Count(trace => trace.GetProperty("kind").GetUInt16() == 15 && trace.GetProperty("mode").GetUInt16() == 0x20) != 3)
            throw new InvalidDataException($"C2 generated-container random-item fixtures are incomplete: kind9 {kindNineCount}, kind12 {kindTwelveCount}, kind15 {kindFifteenCount}.");
        ReplayKindSixteenRandomChildren(image);
        return (kindNineCount, kindTwelveCount, kindFifteenCount);
    }

    static void ReplayKindSixteenRandomChildren(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-kind16-random-children-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException("C2 kind-sixteen random-child fixture targets a different executable.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            (int segment, int offset, int length) = property.Name switch
            {
                "kindSixteen" => (11, 0x0a58, 539),
                "randomItemDispatcher" => (10, 0x07c0, 615),
                _ => throw new InvalidDataException($"Unexpected C2 random-child instruction slice {property.Name}.")
            };
            byte[] code = image.Data(image.Segments[segment]);
            if (slice.GetProperty("segmentIndex").GetInt32() != segment ||
                slice.GetProperty("offset").GetInt32() != offset ||
                slice.GetProperty("length").GetInt32() != length ||
                !Convert.ToHexString(SHA256.HashData(code.AsSpan(offset, length))).Equals(
                    slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"C2 native random-child instruction slice {property.Name} differs from CASTLE2.");
        }
        byte[] definitions = image.Data(image.Segments[11]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        byte[] randomKindTables = image.Data(image.Segments[10]);
        byte[] contributionTables = image.Data(image.Segments[12]);
        var coveredCategories = new HashSet<byte>();
        var coveredHeapCategories = new HashSet<byte>();
        int replayed = 0;
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            var world = EpisodeTwoStartWorldRecovery.Create(image, [33, 33, 33, 33]);
            var items = new ItemStore(world, image);
            items.RestoreNextHandle(trace.GetProperty("nextHandleBefore").GetUInt16());
            uint random = trace.GetProperty("randomBefore").GetUInt32();
            ushort CreateNested(ushort kind, ushort nestedMode, ushort nestedLevel, ref uint nestedRandom) =>
                EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(kind, nestedMode, nestedLevel,
                    definitions, data, spellPrices, randomKindTables, contributionTables, items, ref nestedRandom);
            ushort result = EpisodeTwoRandomItemFactoryRules.CreateKindSixteen(
                trace.GetProperty("mode").GetUInt16(), trace.GetProperty("level").GetUInt16(),
                trace.GetProperty("subtype").GetUInt16(), definitions, data, spellPrices,
                randomKindTables.AsSpan(0xa59, 42), ref random, items.Allocate,
                (parent, child) => items.Append(parent, child, false), items.Free, CreateNested);
            JsonElement[] expectedAllocations = trace.GetProperty("allocations").EnumerateArray().ToArray();
            if (result != trace.GetProperty("handle").GetUInt16() ||
                items.NextHandle != trace.GetProperty("nextHandleAfter").GetUInt16() ||
                expectedAllocations.Length != items.Records.Count(record => record.Key >= result))
                throw new InvalidDataException($"C2 native kind-sixteen random-child case{replayed} allocation or result differs.");
            foreach (JsonElement expected in expectedAllocations)
            {
                ushort handle = expected.GetProperty("handle").GetUInt16();
                byte[] record = Convert.FromHexString(expected.GetProperty("record").GetString()!);
                if (!items.Records.TryGetValue(handle, out byte[]? actual) || !actual.AsSpan().SequenceEqual(record))
                    throw new InvalidDataException($"C2 native kind-sixteen random-child case{replayed} allocation {handle:x4} differs.");
            }
            byte[] parentRecord = items.Record(result);
            foreach (int offset in new[] { 43, 48, 53 })
            {
                if (offset + 2 > parentRecord.Length) continue;
                ushort child = ItemStore.Word(parentRecord, offset);
                if (child != 0)
                {
                    byte category = items.Record(child)[0];
                    if (category <= 14) coveredCategories.Add(category);
                    if (category is 15 or 16 or 18) coveredHeapCategories.Add(category);
                }
            }
            if (random != trace.GetProperty("randomAfter").GetUInt32())
                throw new InvalidDataException($"C2 native kind-sixteen random-child case{replayed} RNG differs.");
            replayed++;
        }
        if (Enumerable.Range(1, 14).Any(category => !coveredCategories.Contains((byte)category)))
            throw new InvalidDataException($"C2 kind-sixteen random-child fixtures omit categories: {string.Join(',', Enumerable.Range(1, 14).Where(category => !coveredCategories.Contains((byte)category)))}.");
        if (new byte[] { 15, 16 }.Any(category => !coveredHeapCategories.Contains(category)))
            throw new InvalidDataException("C2 kind-sixteen random-child fixtures omit category15 or16.");
        Console.WriteLine($"PASS C2 kind-sixteen random children: {replayed} native seed traces cover categories1–16 with exact records, handles and RNG.");
    }

    static byte[] ReplayKindFifteen(NeImage image, byte[] definitions, JsonElement trace,
        ushort mode, ushort level, ushort subtype, ref uint random)
    {
        var world = EpisodeTwoStartWorldRecovery.Create(image, [33, 33, 33, 33]);
        var items = new ItemStore(world, image);
        JsonElement expectedAllocations = trace.GetProperty("allocations");
        items.RestoreNextHandle(expectedAllocations[0].GetProperty("handle").GetUInt16());
        var allocations = new List<ushort>();
        ushort Allocate(byte[] record)
        {
            ushort handle = items.Allocate(record);
            allocations.Add(handle);
            return handle;
        }
        bool Append(ushort parent, ushort child, ushort slot)
        {
            byte[] record = items.Record(parent);
            int offset = 43 + slot * 5;
            if (offset + 2 > record.Length || ItemStore.Word(record, offset) != 0) return false;
            ItemStore.Put(record, offset, child);
            ItemContribution contribution = ItemContributionRules.Read(items.Record(child), image.Data(image.Segments[12]));
            ItemStore.Put32(record, 12, unchecked(ItemStore.Read32(record, 12) + contribution.Weight));
            ItemStore.Put32(record, 16, unchecked(ItemStore.Read32(record, 16) + contribution.Word10));
            return true;
        }
        ushort result = EpisodeTwoRandomItemFactoryRules.CreateKindFifteen(mode, level, subtype, definitions,
            image.Data(image.Segments[27]), image.Data(image.Segments[12]), ref random, Allocate, Append, items.Free);
        if (allocations.Count != expectedAllocations.GetArrayLength() || result != allocations[0] ||
            items.NextHandle != trace.GetProperty("nextHandleAfter").GetUInt16())
            throw new InvalidDataException($"C2 native kind-fifteen case mode{mode:x} level{level} allocated {allocations.Count}/{expectedAllocations.GetArrayLength()} records, returned {result:x4}/{allocations[0]:x4}, next {items.NextHandle:x4}/{trace.GetProperty("nextHandleAfter").GetUInt16():x4}.");
        int index = 0;
        foreach (JsonElement expected in expectedAllocations.EnumerateArray())
        {
            byte[] actual = items.Record(allocations[index]);
            byte[] expectedRecord = Convert.FromHexString(expected.GetProperty("record").GetString()!);
            if (allocations[index] != expected.GetProperty("handle").GetUInt16() || !actual.AsSpan().SequenceEqual(expectedRecord))
                throw new InvalidDataException($"C2 native kind-fifteen case mode{mode:x} level{level} allocation{index} differs: {string.Join(',', actual.Select((value, offset) => (value, offset)).Where(pair => pair.offset >= expectedRecord.Length || pair.value != expectedRecord[pair.offset]).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{(pair.offset < expectedRecord.Length ? expectedRecord[pair.offset] : (byte)0):x2}"))}; lengths {actual.Length}/{expectedRecord.Length}.");
            index++;
        }
        return items.Record(result);
    }

    static int ReplayRandomSpecialRoomSelection(NeImage image)
    {
        int replayed = 0;
        int dispatches = 0;
        byte[] catalog = image.Data(image.Segments[20]);
        for (ushort level = 4; level <= 5; level++)
        {
            string name = $"episode-2-generated-level-generator-level{level}-oracle.json.gz";
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra", name));
            using var file = File.OpenRead(path);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            using JsonDocument fixture = JsonDocument.Parse(gzip);
            JsonElement root = fixture.RootElement;
            if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
                root.GetProperty("setup").GetProperty("level").GetUInt16() != level)
                throw new InvalidDataException($"C2 level{level} generated-room fixture targets a different executable or depth.");

            byte[] initial = Convert.FromHexString(root.GetProperty("setup").GetProperty("initialData").GetString()!);
            ushort depth = ItemStore.Word(initial, 0x3d98 + level * 36);
            JsonElement[] calls = root.GetProperty("specialRoomCalls").EnumerateArray()
                .Where(call => call.GetProperty("offset").GetInt32() == 0x21c4).ToArray();
            JsonElement[] selections = root.GetProperty("specialRoomSelections").EnumerateArray().ToArray();
            if (calls.Length != selections.Length || calls.Length == 0)
                throw new InvalidDataException($"C2 level{level} special-room selection trace is incomplete.");

            ushort[] Words(string hex)
            {
                byte[] bytes = Convert.FromHexString(hex);
                return Enumerable.Range(0, bytes.Length / 2)
                    .Select(index => BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(index * 2, 2))).ToArray();
            }

            for (int index = 0; index < calls.Length; index++)
            {
                ushort[] stack = Words(calls[index].GetProperty("stack").GetString()!);
                ushort requested = stack[7];
                uint state = BinaryPrimitives.ReadUInt32LittleEndian(
                    Convert.FromHexString(calls[index].GetProperty("random").GetString()!));
                ushort selected = requested;
                if (requested == ushort.MaxValue)
                    selected = EpisodeTwoSpecialRoomCatalogRules.SelectRandomTemplate(depth, ref state);
                ushort nativeSelected = selections[index].GetProperty("templateIndex").GetUInt16();
                uint nativeState = selections[index].GetProperty("randomBefore").GetUInt32();
                if (selected != nativeSelected || state != nativeState)
                    throw new InvalidDataException($"C2 level{level} special-room choice{index} differs: template {selected}/{nativeSelected}, RNG {state:x8}/{nativeState:x8}.");
            }

            JsonElement[] operations = root.GetProperty("specialRoomOperations").EnumerateArray().ToArray();
            byte[] appearances = Enumerable.Range(0, 256)
                .Select(tile => image.Data(image.Segments[17])[0xf6 + tile * 4]).ToArray();
            byte[] floorClasses = Enumerable.Range(0, 256)
                .Select(tile => image.Data(image.Segments[17])[0xf5 + tile * 4]).ToArray();
            foreach (JsonElement passageTrace in root.GetProperty("passages").EnumerateArray())
            {
                byte[] passageData = Convert.FromHexString(passageTrace.GetProperty("dataBefore").GetString()!);
                JsonElement args = passageTrace.GetProperty("nativeArgs");
                ushort recordOffset = args[0].GetUInt16();
                ReadOnlySpan<byte> roomRecord = recordOffset == 0 ? ReadOnlySpan<byte>.Empty : passageData.AsSpan(recordOffset);
                uint passageRandom = passageTrace.GetProperty("randomBefore").GetUInt32();
                EpisodeTwoDungeonPassageRules.Carve(passageData, appearances, floorClasses, roomRecord,
                    args[1].GetUInt16(), args[2].GetUInt16(), args[3].GetUInt16(), args[4].GetUInt16(),
                    (_, _) => throw new InvalidDataException($"C2 level{level} captured 10cc passage allocated an unrecovered trap."), ref passageRandom);
                byte[] nativeMap = Convert.FromHexString(passageTrace.GetProperty("mapAfter").GetString()!);
                byte[] nativeHandles = Convert.FromHexString(passageTrace.GetProperty("objectHandlesAfter").GetString()!);
                if (!passageData.AsSpan(0x0cf2, 0x3000).SequenceEqual(nativeMap) ||
                    !passageData.AsSpan(0x4a66, 512).SequenceEqual(nativeHandles) ||
                    passageRandom != passageTrace.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException($"C2 level{level} captured 10cc passage differs in map, object table or RNG.");
            }
            JsonElement[] levelConnections = root.GetProperty("connections").EnumerateArray().ToArray();
            for (int connectionIndex = 0; connectionIndex < levelConnections.Length; connectionIndex++)
            {
                JsonElement connectionTrace = levelConnections[connectionIndex];
                byte[] connectionData = Convert.FromHexString(connectionTrace.GetProperty("dataBefore").GetString()!);
                JsonElement args = connectionTrace.GetProperty("nativeArgs");
                ushort recordOffset = args[0].GetUInt16();
                ReadOnlySpan<byte> roomRecord = recordOffset == 0 ? ReadOnlySpan<byte>.Empty : connectionData.AsSpan(recordOffset);
                uint connectionRandom = connectionTrace.GetProperty("randomBefore").GetUInt32();
                byte[] nativeHandles = Convert.FromHexString(connectionTrace.GetProperty("objectHandlesAfter").GetString()!);
                byte[] initialHandles = Convert.FromHexString(connectionTrace.GetProperty("objectHandlesBefore").GetString()!);
                int[] allocatedIndices = Enumerable.Range(1, 255)
                    .Where(index => !initialHandles.AsSpan(index * 2, 2).SequenceEqual(nativeHandles.AsSpan(index * 2, 2)))
                    .ToArray();
                byte CreateTrap(MapPosition _, byte __)
                {
                    if (allocatedIndices.Length != 1) return 0;
                    byte index = checked((byte)allocatedIndices[0]);
                    BinaryPrimitives.WriteUInt16LittleEndian(connectionData.AsSpan(0x4a66 + index * 2),
                        BinaryPrimitives.ReadUInt16LittleEndian(nativeHandles.AsSpan(index * 2)));
                    return index;
                }
                EpisodeTwoDungeonConnectionRules.Connect(connectionData, appearances, floorClasses, roomRecord,
                    args[1].GetUInt16(), args[2].GetUInt16(), args[3].GetUInt16(), args[4].GetUInt16(), args[5].GetUInt16(),
                    CreateTrap, ref connectionRandom);
                byte[] nativeMap = Convert.FromHexString(connectionTrace.GetProperty("mapAfter").GetString()!);
                if (!connectionData.AsSpan(0x0cf2, 0x3000).SequenceEqual(nativeMap) ||
                    !connectionData.AsSpan(0x4a66, 512).SequenceEqual(nativeHandles) ||
                    connectionRandom != connectionTrace.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException($"C2 level{level} captured 1130 connection{connectionIndex} {string.Join(',', args.EnumerateArray().Select(value => value.GetUInt16()))} differs: map {connectionData.AsSpan(0x0CF2, 0x3000).SequenceEqual(nativeMap)}, handles {connectionData.AsSpan(0x4A66, 512).SequenceEqual(nativeHandles)}, RNG {connectionRandom:x8}/{connectionTrace.GetProperty("randomAfter").GetUInt32():x8}.");
            }

            foreach (JsonElement call in operations.Where(operation =>
                         operation.GetProperty("offset").GetInt32() == 0x21c4))
            {
                byte[] data = Convert.FromHexString(call.GetProperty("dataBefore").GetString()!);
                byte[] expectedData = Convert.FromHexString(call.GetProperty("dataAfter").GetString()!);
                JsonElement[] beforeRecords = call.GetProperty("allocationsBefore").EnumerateArray().ToArray();
                Dictionary<ushort, byte[]> records = beforeRecords.ToDictionary(
                    item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                var objects = new Dictionary<byte, byte[]>();
                var handles = new Dictionary<byte, ushort>();
                for (int objectId = 1; objectId < 256; objectId++)
                {
                    ushort handle = ItemStore.Word(data, 0x4a66 + objectId * 2);
                    if (handle == 0) continue;
                    if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                        throw new InvalidDataException($"C2 level{level} 21c4 fixture has an unresolved map object.");
                    objects.Add((byte)objectId, record);
                    handles.Add((byte)objectId, handle);
                }
                ushort playerHandle = ItemStore.Word(data, 0x4ef0);
                var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
                var world = new RecoveredEpisodeTwoStartWorld(player,
                    (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                    new(data[0x4e23], data[0x4e22]), objects, handles);
                var store = new ItemStore(world, image);
                store.RestoreNextHandle(call.GetProperty("nextHandleBefore").GetUInt16());
                ushort[] callStack = Words(call.GetProperty("stack").GetString()!);
                uint placementRandom = ItemStore.Read32(data, 0x4fca);
                ushort templateIndex = callStack[7] == ushort.MaxValue
                    ? EpisodeTwoSpecialRoomCatalogRules.SelectRandomTemplate(
                        ItemStore.Word(data, 0x3d98 + level * 36), ref placementRandom)
                    : callStack[7];
                EpisodeTwoSpecialRoomAsset selectedAsset = EpisodeTwoSpecialRoomCatalogRules.Read(catalog, templateIndex);
                MapPosition? selectedPoint = EpisodeTwoDungeonRoomRules.TryPlace(
                    data.AsSpan(0x0cf2, ItemStore.Word(data, 0x038a) * 192),
                    (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                    selectedAsset.Header[0], selectedAsset.Header[1], ref placementRandom);
                if (selectedPoint is MapPosition point)
                {
                    var expectedRoom = operations.Single(operation =>
                    {
                        if (operation.GetProperty("offset").GetInt32() != 0x22ee) return false;
                        ushort[] roomStack = Words(operation.GetProperty("stack").GetString()!);
                        return roomStack[3] == point.Y && roomStack[4] == point.X;
                    });
                    uint roomRandom = ItemStore.Read32(Convert.FromHexString(
                        expectedRoom.GetProperty("dataBefore").GetString()!), 0x4fca);
                    if (placementRandom != roomRandom)
                        throw new InvalidDataException($"C2 level{level} 17fc placement RNG differs before 22ee: {placementRandom:x8}/{roomRandom:x8}.");
                }
                uint random = ItemStore.Read32(data, 0x4fca);
                bool applied = EpisodeTwoSpecialRoomBuilder.ApplyRandom(image, data, store, objects,
                    handles, callStack[2] != 0, callStack[7], ref random, out var bounds);
                bool nativeApplied = call.GetProperty("result").GetInt32() != 0;
                bool dataMatches = data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000));
                uint expectedRandom = ItemStore.Read32(expectedData, 0x4fca);
                ushort expectedHandle = call.GetProperty("nextHandle").GetUInt16();
                if (applied != nativeApplied || !dataMatches || random != expectedRandom || store.NextHandle != expectedHandle)
                {
                    int firstDataDifference = Enumerable.Range(0, 0x6000)
                        .FirstOrDefault(offset => data[offset] != expectedData[offset], -1);
                    ushort[] nativeBounds = call.GetProperty("outputs").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    throw new InvalidDataException($"C2 level{level} 21c4 dispatch differs: result {applied}/{nativeApplied}, dataOffset {firstDataDifference:x4}, bounds {bounds}/{string.Join(',', nativeBounds)}, RNG {random:x8}/{expectedRandom:x8}, handle {store.NextHandle:x4}/{expectedHandle:x4}.");
                }
                if (nativeApplied)
                {
                    ushort[] outputs = call.GetProperty("outputs").EnumerateArray()
                        .Select(value => value.GetUInt16()).ToArray();
                    if (bounds is not { } actual || outputs.Length != 4 ||
                        (actual.Right, actual.Bottom, actual.Left, actual.Top) !=
                        (outputs[0], outputs[1], outputs[2], outputs[3]))
                        throw new InvalidDataException($"C2 level{level} 21c4 output rectangle differs from native.");
                }
                else if (bounds is not null)
                    throw new InvalidDataException($"C2 level{level} failed 21c4 dispatch returned room bounds.");

                Dictionary<ushort, byte[]> expectedRecords = call.GetProperty("allocationsAfter").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                if (store.Records.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !store.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 level{level} 21c4 dispatch heap differs from native.");
                dispatches++;
            }

            JsonElement[] placements = operations.Where(operation =>
                operation.GetProperty("offset").GetInt32() == 0x21c4 &&
                operation.GetProperty("result").GetInt32() != 0).ToArray();
            foreach (JsonElement room in operations.Where(operation => operation.GetProperty("offset").GetInt32() == 0x22ee))
            {
                ushort[] roomStack = Words(room.GetProperty("stack").GetString()!);
                ushort originX = roomStack[3], originY = roomStack[4];
                JsonElement placement = placements.Single(operation =>
                {
                    ushort[] outputs = operation.GetProperty("outputs").EnumerateArray()
                        .Select(value => value.GetUInt16()).ToArray();
                    return outputs[2] == originX && outputs[3] == originY;
                });
                int callIndex = Array.FindIndex(calls, call =>
                    call.GetProperty("random").GetString() == placement.GetProperty("randomBefore").GetString());
                if (callIndex < 0) throw new InvalidDataException($"C2 level{level} room placement has no matching 21c4 dispatch.");
                ushort templateIndex = selections[callIndex].GetProperty("templateIndex").GetUInt16();
                EpisodeTwoSpecialRoomAsset asset = EpisodeTwoSpecialRoomCatalogRules.Read(catalog, templateIndex);
                if (!asset.Template.AsSpan().SequenceEqual(Convert.FromHexString(room.GetProperty("templateRecord").GetString()!)) ||
                    !asset.Header.Concat(asset.Room).ToArray().AsSpan().SequenceEqual(
                        Convert.FromHexString(room.GetProperty("roomRecord").GetString()!)))
                    throw new InvalidDataException($"C2 level{level} special-room template{templateIndex} application data differs from native 22ee inputs.");

                byte[] data = Convert.FromHexString(room.GetProperty("dataBefore").GetString()!);
                byte[] expectedData = Convert.FromHexString(room.GetProperty("dataAfter").GetString()!);
                Dictionary<ushort, byte[]> records = room.GetProperty("allocationsBefore").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                var objects = new Dictionary<byte, byte[]>();
                var handles = new Dictionary<byte, ushort>();
                for (int index = 1; index < 256; index++)
                {
                    ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                    if (handle == 0) continue;
                    if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                        throw new InvalidDataException($"C2 level{level} room application has an unresolved map object.");
                    objects.Add((byte)index, record);
                    handles.Add((byte)index, handle);
                }
                ushort playerHandle = ItemStore.Word(data, 0x4ef0);
                var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
                var world = new RecoveredEpisodeTwoStartWorld(player,
                    (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                    new(data[0x4e23], data[0x4e22]), objects, handles);
                var store = new ItemStore(world, image);
                store.RestoreNextHandle(room.GetProperty("nextHandleBefore").GetUInt16());
                uint roomRandom = ItemStore.Read32(data, 0x4fca);
                EpisodeTwoSpecialRoomBuilder.ApplyMap(image, data, store, objects, handles, asset,
                    new((short)originX, (short)originY), roomStack[2] != 0, ref roomRandom);
                ItemStore.Put32(data, 0x4fca, roomRandom);
                if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                    store.NextHandle != room.GetProperty("nextHandleBefore").GetUInt16() ||
                    store.Records.Count != records.Count || records.Any(pair =>
                        !store.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 level{level} special-room template{templateIndex} map/heap application differs from native 22ee.");
                replayed++;
            }
        }
        if (replayed != 4) throw new InvalidDataException("C2 level-four/five random special-room applications are missing.");
        if (dispatches != 5) throw new InvalidDataException("C2 level-four/five complete 21c4 dispatch cases are missing.");
        return replayed;
    }

    static int ReplayRandomSpecialRoomDecoration(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-random-special-room-decoration-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "74b1242414f3103a0f8aa8e9238662acb7c6cb23d545ae54667dc8159a8ce898" ||
            root.GetProperty("traces").GetArrayLength() != 2)
            throw new InvalidDataException("C2 random special-room decoration fixture identity changed.");
        foreach (JsonElement slice in root.GetProperty("instructionSlices").EnumerateArray())
        {
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (!Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length)))
                    .Equals(slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"C2 native random decoration {slice.GetProperty("name").GetString()} instruction slice changed.");
        }

        byte[] catalog = image.Data(image.Segments[20]), tileData = image.Data(image.Segments[17]);
        int replayed = 0;
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            byte[] data = Convert.FromHexString(setup.GetProperty("dataBefore").GetString()!);
            Dictionary<ushort, byte[]> records = setup.GetProperty("allocationsBefore").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException("C2 random decoration fixture has an unresolved map object.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            ushort playerHandle = ItemStore.Word(data, 0x4ef0);
            var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
                (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
            var store = new ItemStore(world, image);
            store.RestoreNextHandle(setup.GetProperty("nextHandleBefore").GetUInt16());
            ushort templateIndex = setup.GetProperty("templateIndex").GetUInt16();
            EpisodeTwoSpecialRoomAsset asset = EpisodeTwoSpecialRoomCatalogRules.Read(catalog, templateIndex);
            byte[] expectedTemplate = Convert.FromHexString(setup.GetProperty("template").GetString()!);
            if (!asset.Template.AsSpan().SequenceEqual(expectedTemplate) ||
                !asset.Header.AsSpan().SequenceEqual(Convert.FromHexString(setup.GetProperty("header").GetString()!)) ||
                !asset.Room.AsSpan().SequenceEqual(Convert.FromHexString(setup.GetProperty("room").GetString()!)) ||
                expectedTemplate[4] != 0 || BinaryPrimitives.ReadUInt16LittleEndian(expectedTemplate.AsSpan(5)) != 0xff ||
                tileData[0xf7 + expectedTemplate[3] * 4] is not (5 or 9))
                throw new InvalidDataException($"C2 random decoration fixture no longer selects template{templateIndex}'s native 0xff descriptor.");

            ushort originX = setup.GetProperty("origin")[0].GetUInt16(), originY = setup.GetProperty("origin")[1].GetUInt16();
            uint random = setup.GetProperty("seed").GetUInt32();
            EpisodeTwoSpecialRoomBuilder.ApplyMap(image, data, store, objects, handles, asset,
                new((short)originX, (short)originY), setup.GetProperty("light").GetInt32() != 0, ref random);
            ItemStore.Put32(data, 0x4fca, random);

            byte[] expectedData = Convert.FromHexString(trace.GetProperty("dataAfter").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = trace.GetProperty("allocationsAfter").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            int x = originX + expectedTemplate[2], y = originY + expectedTemplate[1];
            int cell = 0x0cf2 + (y * 64 + x) * 3;
            ushort allocatedHandle = ItemStore.Word(data, 0x4a66 + data[cell + 2] * 2);
            if (data[cell + 2] == 0 || allocatedHandle == 0 ||
                trace.GetProperty("decorationValue").GetUInt16() != ItemStore.Word(store.Record(allocatedHandle), 4) ||
                !data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                random != trace.GetProperty("randomAfter").GetUInt32() ||
                store.NextHandle != trace.GetProperty("nextHandleAfter").GetUInt16() ||
                store.Records.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !store.Records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                ItemStore.Word(store.Record(allocatedHandle), 4) == 0)
                throw new InvalidDataException($"C2 template{templateIndex} random decoration differs from original 1038:22ee: return {trace.GetProperty("nativeReturn").GetInt32()}, map object {data[cell + 2]}, stored value {(allocatedHandle == 0 ? 0 : ItemStore.Word(store.Record(allocatedHandle), 4))}, RNG {random:x8}/{trace.GetProperty("randomAfter").GetUInt32():x8}.");
            replayed++;
        }
        if (replayed != 2) throw new InvalidDataException("C2 random special-room category5/category9 fixtures are incomplete.");
        return replayed;
    }

    static void ReplayNoTerminatingRoomConnectionGuard()
    {
        byte[] data = new byte[65536];
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0388), 56);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x038a), 56);
        for (int y = 21; y <= 27; y++) data[0x0cf2 + (y * 64 + 28) * 3] = 1;
        byte[] before = data.ToArray();
        uint random = 0x12345678;
        try
        {
            EpisodeTwoDungeonConnectionRules.Connect(data, new byte[256], new byte[256], [], 2,
                8, 8, 20, 20, (_, _) => throw new InvalidOperationException(), ref random);
        }
        catch (NotSupportedException exception) when (exception.Message ==
            "C2 native room-connection retry has no empty target edge cell and cannot terminate.")
        {
            if (!data.AsSpan().SequenceEqual(before) || random != 0x12345678)
                throw new InvalidDataException("C2 nonterminating room-connection refusal mutated map or RNG state.");
            Console.WriteLine("PASS C2 generated room connection: all native retry candidates occupied; explicit refusal preserves map and RNG.");
            return;
        }
        throw new InvalidDataException("C2 generated room connection did not refuse its provably occupied target edge.");
    }

    static int ReplayGeneratedLevels(NeImage image)
    {
        string[] fixtures = ["episode-2-generated-level-generator-oracle.json.gz",
            "episode-2-generated-level-generator-level4-oracle.json.gz",
            "episode-2-generated-level-generator-level5-oracle.json.gz",
            "episode-2-generated-level-generator-level3-alt-clock-oracle.json.gz",
            "episode-2-generated-level-generator-level4-alt-clock-oracle.json.gz",
            "episode-2-generated-level-generator-level5-alt-clock-oracle.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261024.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261026.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261027.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261029.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261030.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261102.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261103.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261024.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261026.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261028.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261031.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261103.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261104.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261101.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261105.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261106.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261107.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261028.json.gz"];
        foreach (string name in fixtures)
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra", name));
            using var file = File.OpenRead(path);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            using var oracle = JsonDocument.Parse(gzip);
            JsonElement root = oracle.RootElement;
            if (root.GetProperty("sourceSha256").GetString() != image.Sha256)
                throw new InvalidDataException($"C2 generated-level fixture {name} targets a different executable.");
            JsonElement setup = root.GetProperty("setup");
            byte[] data = Convert.FromHexString(setup.GetProperty("initialData").GetString()!);
            Dictionary<ushort, byte[]> records = setup.GetProperty("initialAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            ushort playerHandle = ItemStore.Word(data, 0x4ef0);
            var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
                (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]),
                new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
            var items = new ItemStore(world, image);
            items.RestoreNextHandle(setup.GetProperty("initialAllocator").GetProperty("nextHandle").GetUInt16());
            string[] clock = setup.GetProperty("dosDateTime").EnumerateArray().Select(value => value.GetString()!).ToArray();
            DateTime sampledClock = DateTime.ParseExact($"{clock[0]} {clock[1][..8]}", "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture);
            uint seed = StartupClockRules.Sample(() => sampledClock, StartupClockRules.CompiledDefault);
            if (name == "episode-2-generated-level-generator-level3-alt-seed-20261026.json.gz" &&
                !root.GetProperty("itemSelections").EnumerateArray()
                    .Any(selection => selection.GetProperty("templates").EnumerateArray()
                        .Any(template => template.GetProperty("index").GetByte() == 1)))
                throw new InvalidDataException("C2 generated-level fixture no longer reaches native item template 1.");
            RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
            byte[] expectedData = Convert.FromHexString(root.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in generated.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record)) actualRecords.Add(pair.Value, generated.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(generated.MapObjects[pair.Key]))
                    throw new InvalidDataException($"C2 {name} map object {pair.Key} differs between heap and generated world.");
            Dictionary<ushort, byte[]> expectedRecords = root.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string dataDiff = string.Join(',', data.AsSpan(0, 0x6000).ToArray().Select((value, offset) => (value, offset))
                .Where(pair => pair.value != expectedData[pair.offset]).Take(10)
                .Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expectedData[pair.offset]:x2}"));
            string heapDiff = string.Join(',', expectedRecords.Where(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                    !record.AsSpan().SequenceEqual(pair.Value)).Take(6)
                .Select(pair => $"{pair.Key:x4}:{(actualRecords.TryGetValue(pair.Key, out byte[]? record) ? Convert.ToHexString(record) : "missing")}/{Convert.ToHexString(pair.Value)}"));
            ushort expectedNextHandle = root.GetProperty("allocator").GetProperty("nextHandle").GetUInt16();
            if (dataDiff.Length != 0 || actualRecords.Count != expectedRecords.Count || heapDiff.Length != 0 ||
                items.NextHandle != expectedNextHandle)
                throw new InvalidDataException($"C2 {name} full generated-level builder differs: data[{dataDiff}], next handle {items.NextHandle:x4}/{expectedNextHandle:x4}, heap count {actualRecords.Count}/{expectedRecords.Count}, records[{heapDiff}].");
        }
        return fixtures.Length;
    }

    static (int Factories, int PropertyCalls) ReplayAlternateItemFactories(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-level4-alt-clock-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException("C2 alternate item factory fixture targets a different executable.");
        byte[] categoryTables = image.Data(image.Segments[10]);
        byte[] factoryCode = image.Data(image.Segments[11]);
        int count = 0;
        foreach (JsonElement call in root.GetProperty("itemFactoryCalls").EnumerateArray())
        {
            byte[] expected = Convert.FromHexString(call.GetProperty("record").GetString()!);
            if (expected[0] is not (4 or 6)) continue;
            ushort mode = call.GetProperty("mode").GetUInt16(), level = call.GetProperty("depth").GetUInt16();
            uint random = call.GetProperty("randomBefore").GetUInt32();
            ushort kind = EpisodeTwoRandomItemKindRules.Select(categoryTables.AsSpan(0xa59, 42), 0,
                level, ref random);
            if (kind != expected[0]) throw new InvalidDataException($"C2 alternate factory trace selected category{kind}.");
            byte[] actual = kind == 4
                ? EpisodeTwoRandomItemFactoryRules.CreateKindFour(mode, level,
                    call.GetProperty("subtype").GetUInt16(), factoryCode, ref random)
                : EpisodeTwoRandomItemFactoryRules.CreateKindSix(mode, level,
                    call.GetProperty("subtype").GetUInt16(), factoryCode,
                    Convert.FromHexString(root.GetProperty("dataSegment").GetString()!), ref random);
            if (random != call.GetProperty("randomAfter").GetUInt32() || !actual.AsSpan().SequenceEqual(expected))
                throw new InvalidDataException($"C2 alternate kind-{kind} native factory record or RNG differs.");
            count++;
        }
        if (count != 4) throw new InvalidDataException("C2 alternate level-four fixture is missing its kind-four or kind-six factory calls.");
        int propertyCount = 0;
        foreach (JsonElement call in root.GetProperty("itemPropertyCalls").EnumerateArray())
        {
            ushort[] args = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            if (args.Length != 7 || call.GetProperty("recordBefore").ValueKind != JsonValueKind.String ||
                call.GetProperty("recordAfter").ValueKind != JsonValueKind.String)
                throw new InvalidDataException("C2 alternate item-property trace is incomplete.");
            byte[] record = Convert.FromHexString(call.GetProperty("recordBefore").GetString()!);
            bool appended = EpisodeTwoItemPropertyRules.Append(ref record, args[0], args[1], args[2], args[3], args[4], (byte)args[5]);
            byte[] expected = Convert.FromHexString(call.GetProperty("recordAfter").GetString()!);
            if (call.GetProperty("result").GetUInt16() != 1 || !appended || !record.AsSpan().SequenceEqual(expected))
                throw new InvalidDataException($"C2 alternate native item-property append{propertyCount} differs.");
            propertyCount++;
        }
        if (propertyCount != 14) throw new InvalidDataException("C2 alternate level-four fixture is missing native item-property calls.");
        return (count, propertyCount);
    }

    static void ReplayContainers(NeImage image, JsonElement before, JsonElement after, int expectedLevel)
    {
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level{expectedLevel} container fixture has an unresolved map object.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var store = new ItemStore(world, image);
        store.RestoreNextHandle(before.GetProperty("nextHandle").GetUInt16());
        uint random = ItemStore.Read32(data, 0x4fca);
        EpisodeTwoDungeonContainerPopulationBuilder.Populate(image, data, store, objects, handles, ref random);
        Dictionary<ushort, byte[]> expectedRecords = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string dataDiff = string.Join(',', data.Select((value, offset) => (value, offset))
            .Where(pair => pair.offset < 0x6000 && pair.value != expectedData[pair.offset]).Take(12)
            .Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expectedData[pair.offset]:x2}"));
        string heapDiff = string.Join(',', expectedRecords.Where(pair => !store.Records.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)).Take(8).Select(pair =>
                $"{pair.Key:x4}:{(store.Records.TryGetValue(pair.Key, out byte[]? record) ? Convert.ToHexString(record) : "missing")}/{Convert.ToHexString(pair.Value)}"));
        ushort expectedNextHandle = after.GetProperty("nextHandle").GetUInt16();
        if (dataDiff.Length != 0 || random != ItemStore.Read32(expectedData, 0x4fca) || store.Records.Count != expectedRecords.Count ||
            store.NextHandle != expectedNextHandle || heapDiff.Length != 0)
            throw new InvalidDataException($"C2 level{expectedLevel} generated container stage differs: data[{dataDiff}], RNG {random:x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, next handle {store.NextHandle:x4}/{expectedNextHandle:x4}, heap count {store.Records.Count}/{expectedRecords.Count}, records[{heapDiff}].");
    }

    static int ReplayKindFifteenContainerVariant(NeImage image, JsonElement root)
    {
        JsonElement variant = root.GetProperty("categoryFifteenContainerVariant");
        JsonElement baseline = root.GetProperty("level3").GetProperty("stages").GetProperty("beforeContainers");
        JsonElement before = variant.GetProperty("before");
        byte[] baselineData = Convert.FromHexString(baseline.GetProperty("data").GetString()!);
        byte[] seededData = Convert.FromHexString(before.GetProperty("data").GetString()!);
        JsonElement[] baselineAllocations = baseline.GetProperty("allocations").EnumerateArray().ToArray();
        JsonElement[] seededAllocations = before.GetProperty("allocations").EnumerateArray().ToArray();
        bool sameAllocations = baselineAllocations.Length == seededAllocations.Length &&
            baselineAllocations.Zip(seededAllocations).All(pair =>
                pair.First.GetProperty("handle").GetUInt16() == pair.Second.GetProperty("handle").GetUInt16() &&
                pair.First.GetProperty("length").GetInt32() == pair.Second.GetProperty("length").GetInt32() &&
                pair.First.GetProperty("hex").GetString() == pair.Second.GetProperty("hex").GetString());
        if (baselineData.Length != 65536 || seededData.Length != 65536 ||
            !baselineData.AsSpan(0, 0x4fca).SequenceEqual(seededData.AsSpan(0, 0x4fca)) ||
            !baselineData.AsSpan(0x4fce).SequenceEqual(seededData.AsSpan(0x4fce)) ||
            ItemStore.Read32(seededData, 0x4fca) != variant.GetProperty("seed").GetUInt32() ||
            baseline.GetProperty("nextHandle").GetUInt16() != before.GetProperty("nextHandle").GetUInt16() ||
            baseline.GetProperty("nextPointer").GetUInt32() != before.GetProperty("nextPointer").GetUInt32() || !sameAllocations)
            throw new InvalidDataException("C2 category-fifteen stage variant does not begin at the captured level-three container boundary with only its RNG seed changed.");
        JsonElement[] calls = variant.GetProperty("calls").EnumerateArray().ToArray();
        if (variant.GetProperty("seed").GetUInt32() != 1 || calls.Length != 17 ||
            calls.Count(call => call.GetProperty("selectedKind").GetUInt16() == 15) != 2)
            throw new InvalidDataException("C2 native category-fifteen container-stage capture is missing its ordinary seed or selected factory call.");
        JsonElement slice = root.GetProperty("instructionSlices").GetProperty("containerPopulation");
        byte[] code = image.Data(image.Segments[7]);
        if (slice.GetProperty("segmentIndex").GetInt32() != 7 ||
            slice.GetProperty("offset").GetInt32() != 0x1da4 ||
            slice.GetProperty("length").GetInt32() != 311 ||
            !Convert.ToHexString(SHA256.HashData(code.AsSpan(0x1da4, 311))).Equals(
                slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("C2 native container-population instructions differ from CASTLE2.");
        ReplayContainers(image, variant.GetProperty("before"), variant.GetProperty("after"), 3);
        return 1;
    }

    static void ReplaySpecialRoom(NeImage image, JsonElement stages)
    {
        ReplaySpecialRoom(image, stages.GetProperty("before"), stages.GetProperty("after"), 3);
    }

    static int ReplayLevelFourSpecialRoom(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-transition-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        if (image.Sha256 != oracle.RootElement.GetProperty("sourceSha256").GetString())
            throw new InvalidDataException("C2 level-four special-room fixture targets a different executable.");
        JsonElement call = oracle.RootElement.GetProperty("specialRoomStages").GetProperty("4")[0];
        JsonElement placements = oracle.RootElement.GetProperty("specialRoomPlacementCalls").GetProperty("4");
        JsonElement creatures = oracle.RootElement.GetProperty("specialRoomCreatureCalls").GetProperty("4");
        if (placements.GetArrayLength() != 7 || creatures.GetArrayLength() != 7)
            throw new InvalidDataException("C2 level-four special-room creature placement trace is incomplete.");
        JsonElement[] placementCalls = placements.EnumerateArray().ToArray();
        JsonElement[] creatureCalls = creatures.EnumerateArray().ToArray();
        for (int index = 0; index < creatureCalls.Length; index++)
        {
            JsonElement placement = placementCalls[index], creature = creatureCalls[index];
            ushort species = index < 5 ? (ushort)29 : (ushort)30;
            byte[] record = Convert.FromHexString(creature.GetProperty("record").GetString()!);
            if (placement.GetProperty("mode").GetUInt16() != 1 ||
                !placement.GetProperty("rectangle").EnumerateArray().Select(value => value.GetUInt16())
                    .SequenceEqual(new ushort[] { 11, 47, 18, 54 }) || placement.GetProperty("result").GetInt32() != 1 ||
                creature.GetProperty("mode").GetUInt16() != 2 ||
                creature.GetProperty("species").GetUInt16() != species ||
                creature.GetProperty("group").GetUInt16() != 3 ||
                creature.GetProperty("result").GetUInt16() == 0 || record[1] != species ||
                creature.GetProperty("x").GetUInt16() != placement.GetProperty("x").GetUInt16() ||
                creature.GetProperty("y").GetUInt16() != placement.GetProperty("y").GetUInt16() ||
                record[23] != creature.GetProperty("x").GetByte() ||
                record[22] != creature.GetProperty("y").GetByte() ||
                placement.GetProperty("randomAfter").GetUInt32() != creature.GetProperty("randomBefore").GetUInt32() ||
                index < creatureCalls.Length - 1 && creature.GetProperty("randomAfter").GetUInt32() !=
                    placementCalls[index + 1].GetProperty("randomBefore").GetUInt32())
                throw new InvalidDataException($"C2 level-four special-room creature trace differs at placement{index}.");
        }
        ReplaySpecialRoom(image, call.GetProperty("before"), call.GetProperty("after"), 4, placementCalls);
        JsonElement dispatcher = oracle.RootElement.GetProperty("specialRoomDispatcherStages").GetProperty("4");
        ReplaySpecialRoom(image, dispatcher.GetProperty("before"), dispatcher.GetProperty("after"), 4,
            placementCalls, completeLevelFour: true);
        string alternatePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-level4-alt-clock-oracle.json.gz"));
        using var alternateFile = File.OpenRead(alternatePath);
        using var alternateGzip = new GZipStream(alternateFile, CompressionMode.Decompress);
        using var alternateOracle = JsonDocument.Parse(alternateGzip);
        JsonElement[] alternatePlacements = alternateOracle.RootElement.GetProperty("roomSpawnCalls")
            .EnumerateArray().ToArray();
        ReplayRoomSpawnCalls(image, alternatePlacements);
        JsonElement alternateStage = alternateOracle.RootElement.GetProperty("specialRoomStages");
        ReplaySpecialRoom(image, alternateStage.GetProperty("before"), alternateStage.GetProperty("after"), 4,
            completeLevelFour: true);
        return placementCalls.Length + alternatePlacements.Length;
    }

    static void ReplayRoomSpawnCalls(NeImage image, JsonElement[] calls)
    {
        byte[] tileData = image.Data(image.Segments[17]);
        for (int index = 0; index < calls.Length; index++)
        {
            JsonElement call = calls[index];
            byte[] data = Convert.FromHexString(call.GetProperty("dataBefore").GetString()!);
            Dictionary<byte, byte[]> records = call.GetProperty("objectsBefore").EnumerateArray()
                .ToDictionary(item => item.GetProperty("index").GetByte(),
                    item => Convert.FromHexString(item.GetProperty("record").GetString()!));
            MapObjectRecord Resolve(byte objectIndex)
            {
                if (!records.TryGetValue(objectIndex, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException("C2 room-spawn snapshot references an unresolved map object.");
                return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6));
            }
            ushort[] rectangle = call.GetProperty("rectangle").EnumerateArray()
                .Select(value => value.GetUInt16()).ToArray();
            uint random = call.GetProperty("randomBefore").GetUInt32();
            MapPosition? point = EpisodeTwoRoomSpawnRules.Find(data, tileData, call.GetProperty("mode").GetUInt16(),
                rectangle[0], rectangle[1], rectangle[2], rectangle[3], Resolve, ref random);
            if (call.GetProperty("result").GetInt32() != 1 || point is not MapPosition selected ||
                selected.X != call.GetProperty("x").GetInt16() || selected.Y != call.GetProperty("y").GetInt16() ||
                random != call.GetProperty("randomAfter").GetUInt32())
                throw new InvalidDataException($"C2 alternate-clock native room-spawn placement differs at search{index}: managed {point?.X},{point?.Y} RNG{random:x8}, native {call.GetProperty("x").GetInt16()},{call.GetProperty("y").GetInt16()} RNG{call.GetProperty("randomAfter").GetUInt32():x8}.");
        }
    }

    static void ReplaySpecialRoom(NeImage image, JsonElement before, JsonElement after, ushort expectedLevel,
        JsonElement[]? expectedPlacements = null, bool completeLevelFour = false)
    {
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level{expectedLevel} special-room fixture has an unresolved map object.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var store = new ItemStore(world, image);
        store.RestoreNextHandle(before.GetProperty("nextHandle").GetUInt16());
        uint random = ItemStore.Read32(data, 0x4fca);
        bool applied = expectedLevel == 3
            ? EpisodeTwoSpecialRoomBuilder.Apply(image, data, store, objects, handles, ref random)
            : completeLevelFour
                ? EpisodeTwoSpecialRoomBuilder.ApplyLevelFour(image, data, store, objects, handles, ref random)
                : EpisodeTwoSpecialRoomBuilder.ApplyBaseRoom(image, data, store, objects, handles, ref random);
        if (!applied) throw new InvalidDataException($"C2 level{expectedLevel} special-room placement unexpectedly found no valid location.");
        Dictionary<ushort, byte[]> expectedRecords = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string dataDiff = string.Join(',', data.Select((value, offset) => (value, offset))
            .Where(pair => pair.offset < 0x6000 && pair.value != expectedData[pair.offset]).Take(12)
            .Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expectedData[pair.offset]:x2}"));
        string heapDiff = string.Join(',', expectedRecords.Where(pair => !store.Records.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)).Take(8).Select(pair =>
                $"{pair.Key:x4}:{(store.Records.TryGetValue(pair.Key, out byte[]? record) ? Convert.ToHexString(record) : "missing")}/{Convert.ToHexString(pair.Value)}"));
        if (dataDiff.Length != 0 || random != ItemStore.Read32(expectedData, 0x4fca) ||
            store.Records.Count != expectedRecords.Count || store.NextHandle != after.GetProperty("nextHandle").GetUInt16() ||
            heapDiff.Length != 0)
            throw new InvalidDataException($"C2 level{expectedLevel} native special-room stage differs: data[{dataDiff}], RNG {random:x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, next handle {store.NextHandle:x4}/{after.GetProperty("nextHandle").GetUInt16():x4}, heap count {store.Records.Count}/{expectedRecords.Count}, records[{heapDiff}].");

        if (expectedPlacements is not null)
        {
            byte[] tileData = image.Data(image.Segments[17]);
            int placementIndex = 0;
            foreach (JsonElement placement in expectedPlacements)
            {
                byte[] placementData = data.ToArray();
                byte[] map = Convert.FromHexString(placement.GetProperty("map").GetString()!);
                if (map.Length != 0x3000) throw new InvalidDataException("C2 room-spawn map snapshot is malformed.");
                map.CopyTo(placementData, 0x0cf2);
                var placementObjects = placement.GetProperty("objects").EnumerateArray().ToDictionary(
                    item => item.GetProperty("index").GetByte(),
                    item => Convert.FromHexString(item.GetProperty("record").GetString()!));
                MapObjectRecord Resolve(byte index)
                {
                    if (!placementObjects.TryGetValue(index, out byte[]? record))
                        throw new InvalidDataException("C2 room-spawn snapshot references an unresolved map object.");
                    return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6));
                }
                ushort[] rectangle = placement.GetProperty("rectangle").EnumerateArray()
                    .Select(value => value.GetUInt16()).ToArray();
                uint placementRandom = placement.GetProperty("randomBefore").GetUInt32();
                ItemStore.Put32(placementData, 0x4fca, placementRandom);
                MapPosition? point = EpisodeTwoRoomSpawnRules.Find(placementData, tileData,
                    placement.GetProperty("mode").GetUInt16(), rectangle[0], rectangle[1], rectangle[2], rectangle[3],
                    Resolve, ref placementRandom);
                if (point is not MapPosition selected || selected.X != placement.GetProperty("x").GetUInt16() ||
                    selected.Y != placement.GetProperty("y").GetUInt16() ||
                    placementRandom != placement.GetProperty("randomAfter").GetUInt32())
                    throw new InvalidDataException($"C2 level-four native room-spawn placement differs at search{placementIndex}.");
                placementIndex++;
            }
        }
    }

    static void ReplayFloorItems(NeImage image, JsonElement before, JsonElement after, int expectedLevel)
    {
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level{expectedLevel} item fixture has an unresolved map object.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var store = new ItemStore(world, image);
        uint random = ItemStore.Read32(data, 0x4fca);
        EpisodeTwoDungeonItemPopulationBuilder.Populate(image, data, store, objects, handles, ref random);
        Dictionary<ushort, byte[]> actualRecords = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        Dictionary<ushort, byte[]> expectedRecords = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        ushort listHandle = ItemStore.Word(data, 0x4fd2);
        if (!data.AsSpan(0x0cf2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0cf2, 0x3000)) ||
            !data.AsSpan(0x4a66, 512).SequenceEqual(expectedData.AsSpan(0x4a66, 512)) ||
            !data.AsSpan(0x4fca, 4).SequenceEqual(expectedData.AsSpan(0x4fca, 4)) ||
            listHandle != ItemStore.Word(expectedData, 0x4fd2) || random != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level{expectedLevel} generated floor-item stage differs in map, handles, list, RNG or complete heap.");
    }

    static void ReplayTraps(NeImage image, JsonElement before, JsonElement after, int expectedLevel)
    {
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level{expectedLevel} trap fixture has an unresolved map object.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var store = new ItemStore(world, image);
        uint random = ItemStore.Read32(data, 0x4fca);
        EpisodeTwoDungeonTrapPopulationBuilder.Populate(image, data, store, objects, handles, ref random);
        Dictionary<ushort, byte[]> actualRecords = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in handles)
            if (!actualRecords.ContainsKey(pair.Value)) actualRecords.Add(pair.Value, objects[pair.Key]);
        Dictionary<ushort, byte[]> expectedRecords = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            random != ItemStore.Read32(expectedData, 0x4fca) || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level{expectedLevel} generated trap stage differs in data, RNG or complete heap.");
    }

    static void ReplayLevelSixEighthMovement(NeImage image, JsonElement movementTree,
        RecoveredEpisodeTwoStartWorld sourceWorld, Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-eighth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "3fe437089b1ea58b3f89ff471ec76424868a1c507d511f12836ffb7fb515c8f5")
            throw new InvalidDataException("C2 level-six eighth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement source = root.GetProperty("source");
        JsonElement seventhSource = movementTree.GetProperty("seventhCases").EnumerateArray()
            .Single(item => item.GetProperty("action").GetUInt16() == 1).GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "fb889d78305d0459c398568debaeef5ede63742842caee9f9e7a2de310f7d6f4" ||
            root.GetProperty("parentResultSha256").GetString() != "39e45ee30e24193482ba9cc27f0d69f6a849f5812ce0e406380ffecf44fa4d44" ||
            root.GetProperty("resultSha256").GetString() != "3dea5da0b7cb8b7b030fb9015cd546c6c625185390d22911572aa73ae840bdba" ||
            source.GetProperty("sha256").GetString() != seventhSource.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 3, 3, 3, 3, 3, 5, 1 }) ||
            !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-six eighth-movement fixture lineage or branches changed.");

        foreach (JsonElement branch in cases)
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1 }) session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six eighth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six eighth action {branch.GetProperty("action").GetUInt16()} differs from native movement, gameplay data, RNG, messages or complete heap.");
        }
        Console.WriteLine("PASS C2 fresh level-six eighth movement: all eight branches after the captured 3/3/3/3/3/5/1 prefix match native gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixNinthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-ninth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "474c7c0f5bf56865cf004cd236b089554bebf723cc17d270f4e96411f9e9db69")
            throw new InvalidDataException("C2 level-six ninth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "3fe437089b1ea58b3f89ff471ec76424868a1c507d511f12836ffb7fb515c8f5" ||
            root.GetProperty("parentResultSha256").GetString() != "3dea5da0b7cb8b7b030fb9015cd546c6c625185390d22911572aa73ae840bdba" ||
            root.GetProperty("resultSha256").GetString() != "78fcae36c07a8ccc71fa90b4b25afb0cae8dbafcafd8982d2beff017256ff195" ||
            !frontiers.Select(item => item.GetProperty("eighthAction").GetUInt16()).SequenceEqual(new ushort[] { 5, 6, 7 }) ||
            frontiers.Any(item => item.GetProperty("branches").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-six ninth-movement fixture lineage or branches changed.");

        foreach (JsonElement frontier in frontiers)
        foreach (JsonElement branch in frontier.GetProperty("branches").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1 }) session.Move(action);
            session.Move(frontier.GetProperty("eighthAction").GetUInt16());
            JsonElement source = frontier.GetProperty("source");
            byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != sourceHeap.Count || sourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six ninth-movement prefix does not reach its captured native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six ninth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six ninth action {frontier.GetProperty("eighthAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} differs from native movement, gameplay data, RNG, messages or complete heap.");
        }
        Console.WriteLine("PASS C2 fresh level-six ninth movement: 24 native branches from three exact eighth-action frontiers match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixTenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-tenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "539d21eacc49aa7ed3f6c32a0ff35796f78a92eeeeecbff162bd01caafe9fef4")
            throw new InvalidDataException("C2 level-six tenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "474c7c0f5bf56865cf004cd236b089554bebf723cc17d270f4e96411f9e9db69" ||
            root.GetProperty("parentResultSha256").GetString() != "78fcae36c07a8ccc71fa90b4b25afb0cae8dbafcafd8982d2beff017256ff195" ||
            root.GetProperty("resultSha256").GetString() != "cd15611c6e6625a58583ef9a1bd1abcdf99131c6937b690071d2acb09df90531" ||
            frontiers.Length != 18 || frontiers.Any(item => item.GetProperty("branches").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-six tenth-movement fixture lineage or branch count changed.");

        foreach (JsonElement frontier in frontiers)
        foreach (JsonElement branch in frontier.GetProperty("branches").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1,
                         frontier.GetProperty("eighthAction").GetUInt16(), frontier.GetProperty("ninthAction").GetUInt16() })
                session.Move(action);
            JsonElement source = frontier.GetProperty("source");
            byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != sourceHeap.Count || sourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six tenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six tenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            {
                int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => session.World.Player.Data[index] != expected[index], -1);
                string changed = string.Join(", ", expectedHeap.Where(pair => !actualHeap.TryGetValue(pair.Key, out byte[]? record) ||
                    !record.AsSpan().SequenceEqual(pair.Value)).Take(8).Select(pair => pair.Key.ToString("x4")));
                throw new InvalidDataException($"C2 level-six tenth action {frontier.GetProperty("eighthAction").GetUInt16()}/{frontier.GetProperty("ninthAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} differs: moved={actual.Moved}/{moved}, data={difference:x4}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expected, 0x4fca):x8}, message='{actual.Message}'/'{message}', records={changed}.");
            }
        }
        Console.WriteLine("PASS C2 fresh level-six tenth movement: 144 native branches from 18 exact ninth-action frontiers match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixEleventhMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-eleventh-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "e80807b597944221eb5c6463c0af2da891105862d5d173f9e69bc2df1f274cfb")
            throw new InvalidDataException("C2 level-six eleventh-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement source = root.GetProperty("source");
        JsonElement[] branches = root.GetProperty("branches").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "539d21eacc49aa7ed3f6c32a0ff35796f78a92eeeeecbff162bd01caafe9fef4" ||
            root.GetProperty("parentResultSha256").GetString() != "cd15611c6e6625a58583ef9a1bd1abcdf99131c6937b690071d2acb09df90531" ||
            root.GetProperty("resultSha256").GetString() != "3a4e06f98bdb0487be29459fc33360c00aeff5ed9ad9585edf306e81edd45ff1" ||
            root.GetProperty("lineage").GetProperty("eighthAction").GetUInt16() != 5 ||
            root.GetProperty("lineage").GetProperty("ninthAction").GetUInt16() != 1 ||
            root.GetProperty("lineage").GetProperty("tenthAction").GetUInt16() != 5 ||
            !branches.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-six eleventh-movement fixture lineage or branches changed.");

        foreach (JsonElement branch in branches)
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5 }) session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six eleventh-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six eleventh-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six eleventh action {branch.GetProperty("action").GetUInt16()} differs from native movement, gameplay data, RNG, messages or complete heap.");

        }
        Console.WriteLine("PASS C2 fresh level-six eleventh movement: eight native branches from one exact tenth-action result match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixTwelfthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-twelfth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "e2c00ae835d562e5c00f8d88ce7c9197e03081a5ff781ebcd125a3c5a6af2cae")
            throw new InvalidDataException("C2 level-six twelfth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "e80807b597944221eb5c6463c0af2da891105862d5d173f9e69bc2df1f274cfb" ||
            root.GetProperty("parentResultSha256").GetString() != "3a4e06f98bdb0487be29459fc33360c00aeff5ed9ad9585edf306e81edd45ff1" ||
            root.GetProperty("resultSha256").GetString() != "bcfe57bda16223dec6016f0996d3fc3ca5e5c7d18a078631e5b92fffc9f1d1dc" ||
            frontiers.Length != 5 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-six twelfth-movement fixture lineage or branch count changed.");

        foreach (JsonElement frontier in frontiers)
        foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5,
                         frontier.GetProperty("eleventhAction").GetUInt16() }) session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            JsonElement source = frontier.GetProperty("source");
            byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six twelfth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six twelfth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six twelfth action {frontier.GetProperty("eleventhAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} differs from native gameplay state.");

        }
        Console.WriteLine("PASS C2 fresh level-six twelfth movement: 40 native branches from five exact eleventh-action frontiers match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixThirteenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-thirteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "696eb4cb747b1028d3703da32effe5dde331a12c9e9b7e039129bd03f5316c1b")
            throw new InvalidDataException("C2 level-six thirteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement source = root.GetProperty("source");
        JsonElement[] branches = root.GetProperty("branches").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "e2c00ae835d562e5c00f8d88ce7c9197e03081a5ff781ebcd125a3c5a6af2cae" ||
            root.GetProperty("parentResultSha256").GetString() != "bcfe57bda16223dec6016f0996d3fc3ca5e5c7d18a078631e5b92fffc9f1d1dc" ||
            root.GetProperty("resultSha256").GetString() != "387e61dac13c5a2d6d9d3344cff9b35a89264cbadfb613b835e09612ce5f6e5a" ||
            root.GetProperty("lineage").GetProperty("eleventhAction").GetUInt16() != 1 ||
            root.GetProperty("lineage").GetProperty("twelfthAction").GetUInt16() != 5 ||
            !branches.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-six thirteenth-movement fixture lineage or branches changed.");

        foreach (JsonElement branch in branches)
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5, 1, 5 }) session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six thirteenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six thirteenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six thirteenth action {branch.GetProperty("action").GetUInt16()} differs from native gameplay state.");

        }
        Console.WriteLine("PASS C2 fresh level-six thirteenth movement: eight native branches from one exact twelfth-action result match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixFourteenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-fourteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "c0a9359a0ccbd2d73a46db3469341dbcbb98cc9454c48437770992af46e9f2fc")
            throw new InvalidDataException("C2 level-six fourteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "696eb4cb747b1028d3703da32effe5dde331a12c9e9b7e039129bd03f5316c1b" ||
            root.GetProperty("parentResultSha256").GetString() != "387e61dac13c5a2d6d9d3344cff9b35a89264cbadfb613b835e09612ce5f6e5a" ||
            root.GetProperty("resultSha256").GetString() != "ace0c8d6e13060aff5ecc0424815063317d6bc3590c605e69cecd8c7185900c1" ||
            frontiers.Length != 5 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-six fourteenth-movement fixture lineage or branch count changed.");

        foreach (JsonElement frontier in frontiers)
        foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5, 1, 5,
                         frontier.GetProperty("thirteenthAction").GetUInt16() }) session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            JsonElement source = frontier.GetProperty("source");
            byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six fourteenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six fourteenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six fourteenth action {frontier.GetProperty("thirteenthAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} differs from native gameplay state.");

            if (!moved)
            {
                byte[] beforeRefusal = session.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> heapBeforeRefusal = session.World.Player.Items
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                ushort? nextHandleBeforeRefusal = session.GeneratedFloorNextHandle;
                try
                {
                    session.Move(1);
                    throw new InvalidDataException("C2 level-six fifteenth action was admitted beyond its captured frontier.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-six movement requires", StringComparison.Ordinal)) { }
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeRefusal) ||
                    session.GeneratedFloorNextHandle != nextHandleBeforeRefusal || heapBeforeRefusal.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 level-six fifteenth-action refusal changed gameplay data, allocator or heap.");
            }
        }
        Console.WriteLine("PASS C2 fresh level-six fourteenth movement: 40 native branches from five exact thirteenth-action frontiers match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixFifteenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-fifteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "407b1b4b70a4572d502851570173910f29e1d41168c01ac8cdb13702dced8792")
            throw new InvalidDataException("C2 level-six fifteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "c0a9359a0ccbd2d73a46db3469341dbcbb98cc9454c48437770992af46e9f2fc" ||
            root.GetProperty("parentResultSha256").GetString() != "ace0c8d6e13060aff5ecc0424815063317d6bc3590c605e69cecd8c7185900c1" ||
            root.GetProperty("resultSha256").GetString() != "5c3d3aa9f014b5352b3d2ccd94df45db5db75428b212a931ad4bf1061c523977" ||
            frontiers.Length != 29 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-six fifteenth-movement fixture lineage or branch count changed.");

        foreach (JsonElement frontier in frontiers)
        foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5, 1, 5,
                         frontier.GetProperty("parentAction14").GetUInt16(), frontier.GetProperty("action14").GetUInt16() })
                session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            JsonElement source = frontier.GetProperty("source");
            byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six fifteenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six fifteenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six fifteenth action {frontier.GetProperty("parentAction14").GetUInt16()}/{frontier.GetProperty("action14").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} differs from native gameplay state.");

            if (!moved)
            {
                byte[] beforeRefusal = session.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> heapBeforeRefusal = session.World.Player.Items
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                ushort? nextHandleBeforeRefusal = session.GeneratedFloorNextHandle;
                try
                {
                    session.Move(1);
                    throw new InvalidDataException("C2 level-six sixteenth action was admitted beyond its captured frontier.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-six movement requires", StringComparison.Ordinal)) { }
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeRefusal) ||
                    session.GeneratedFloorNextHandle != nextHandleBeforeRefusal || heapBeforeRefusal.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 level-six sixteenth-action refusal changed gameplay data, allocator or heap.");
            }
        }
        Console.WriteLine("PASS C2 fresh level-six fifteenth movement: 232 native branches from 29 exact fourteenth-action frontiers match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixSixteenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-sixteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "9eab6c3b1f99458ddb5ca13c44fceee053e3856761966db9e9b1bb59082cc215")
            throw new InvalidDataException("C2 level-six sixteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "407b1b4b70a4572d502851570173910f29e1d41168c01ac8cdb13702dced8792" ||
            root.GetProperty("parentResultSha256").GetString() != "5c3d3aa9f014b5352b3d2ccd94df45db5db75428b212a931ad4bf1061c523977" ||
            root.GetProperty("resultSha256").GetString() != "77deedd0c48d390ac2482801c0aaabee38bba8edf001e238a0df50ac7227a663" ||
            frontiers.Length != 180 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-six sixteenth-movement fixture lineage or branch count changed.");

        foreach (JsonElement frontier in frontiers)
        foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5, 1, 5,
                         frontier.GetProperty("parentAction13").GetUInt16(), frontier.GetProperty("action14").GetUInt16(),
                         frontier.GetProperty("action15").GetUInt16() })
                session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            JsonElement source = frontier.GetProperty("source");
            byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six sixteenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six sixteenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            {
                int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => session.World.Player.Data[index] != expected[index], -1);
                string changed = string.Join(",", expectedHeap.Where(pair => !actualHeap.TryGetValue(pair.Key, out byte[]? record) ||
                    !record.AsSpan().SequenceEqual(pair.Value)).Take(5).Select(pair => pair.Key.ToString("x4")));
                throw new InvalidDataException($"C2 level-six sixteenth action {frontier.GetProperty("parentAction13").GetUInt16()}/{frontier.GetProperty("action14").GetUInt16()}/{frontier.GetProperty("action15").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} differs: moved={actual.Moved}/{moved}, data={difference:x4}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expected, 0x4fca):x8}, message='{actual.Message}'/'{message}', records={changed}.");
            }

            bool capturedStairApproach = frontier.GetProperty("parentAction13").GetUInt16() == 6 &&
                frontier.GetProperty("action14").GetUInt16() == 6 &&
                frontier.GetProperty("action15").GetUInt16() == 6 && branch.GetProperty("action").GetUInt16() == 6;
            if (!capturedStairApproach)
            {
                byte[] beforeRefusal = session.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> heapBeforeRefusal = session.World.Player.Items
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                ushort? nextHandleBeforeRefusal = session.GeneratedFloorNextHandle;
                try
                {
                    session.Move(1);
                    throw new InvalidDataException($"C2 level-six seventeenth action {frontier.GetProperty("parentAction13").GetUInt16()}/{frontier.GetProperty("action14").GetUInt16()}/{frontier.GetProperty("action15").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} was admitted beyond its captured frontier.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-six movement requires", StringComparison.Ordinal) ||
                       exception.Message.Contains("A dead Episode Two character cannot move", StringComparison.Ordinal)) { }
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeRefusal) ||
                    session.GeneratedFloorNextHandle != nextHandleBeforeRefusal || heapBeforeRefusal.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 level-six seventeenth-action refusal changed gameplay data, allocator or heap.");
            }
        }
        Console.WriteLine("PASS C2 fresh level-six sixteenth movement: 1440 native branches from 180 exact fifteenth-action frontiers match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixSeventeenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-seventeenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "c5a8d745156168e7d6eb75ae183cbcdabec03de50a3944ce1e318041d0977ae2")
            throw new InvalidDataException("C2 level-six seventeenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement source = root.GetProperty("source");
        JsonElement[] branches = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "9eab6c3b1f99458ddb5ca13c44fceee053e3856761966db9e9b1bb59082cc215" ||
            root.GetProperty("parentResultSha256").GetString() != "77deedd0c48d390ac2482801c0aaabee38bba8edf001e238a0df50ac7227a663" ||
            root.GetProperty("resultSha256").GetString() != "3bbb8a91dd9bbcd6c481951e01763922f3df4ad06e8ccc1fb560c8150569222b" ||
            !branches.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-six seventeenth-movement fixture lineage or branches changed.");

        byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedSourceHeap = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

        foreach (JsonElement branch in branches)
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 6, 6, 6, 6 })
                session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six seventeenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six seventeenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six seventeenth action {branch.GetProperty("action").GetUInt16()} differs from native gameplay state.");

            if (branch.GetProperty("action").GetUInt16() != 5)
            {
                byte[] beforeRefusal = session.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> heapBeforeRefusal = actualHeap.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                ushort? nextHandleBeforeRefusal = session.GeneratedFloorNextHandle;
                try
                {
                    session.Move(1);
                    throw new InvalidDataException("C2 level-six eighteenth action was admitted beyond its captured frontier.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-six movement requires", StringComparison.Ordinal) ||
                       exception.Message.Contains("A dead Episode Two character cannot move", StringComparison.Ordinal)) { }
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeRefusal) ||
                    session.GeneratedFloorNextHandle != nextHandleBeforeRefusal || heapBeforeRefusal.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 level-six eighteenth-action refusal changed gameplay data, allocator or heap.");
            }
        }
        Console.WriteLine("PASS C2 fresh level-six seventeenth movement: eight native directions from the exact two-steps-from-stair state match gameplay data, RNG, messages and complete heap.");
    }

    static void ReplayLevelSixEighteenthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string movementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-eighteenth-movement-oracle.json.gz"));
        byte[] movementBytes = File.ReadAllBytes(movementPath);
        if (Convert.ToHexStringLower(SHA256.HashData(movementBytes)) != "f6995848f799adf150684eb8f3bb5167727701c2f0219ef3b851542c1a853e13")
            throw new InvalidDataException("C2 level-six eighteenth-movement fixture bytes changed.");
        using var movementStream = new MemoryStream(movementBytes);
        using var movementGzip = new GZipStream(movementStream, CompressionMode.Decompress);
        using var movementDocument = JsonDocument.Parse(movementGzip);
        JsonElement movementRoot = movementDocument.RootElement;
        JsonElement movementSource = movementRoot.GetProperty("source");
        JsonElement[] branches = movementRoot.GetProperty("cases").EnumerateArray().ToArray();
        if (movementRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            movementRoot.GetProperty("parentFixtureSha256").GetString() != "c5a8d745156168e7d6eb75ae183cbcdabec03de50a3944ce1e318041d0977ae2" ||
            movementRoot.GetProperty("parentResultSha256").GetString() != "3bbb8a91dd9bbcd6c481951e01763922f3df4ad06e8ccc1fb560c8150569222b" ||
            movementRoot.GetProperty("resultSha256").GetString() != "175c1df8ef928202f60003cda7187e6664d59f1e953123e374d0d72e39d814bc" ||
            !branches.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-six eighteenth-movement fixture lineage or branches changed.");

        string stairPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-down-stair-oracle.json.gz"));
        byte[] stairBytes = File.ReadAllBytes(stairPath);
        if (Convert.ToHexStringLower(SHA256.HashData(stairBytes)) != "8f4ba2486f9caa426d041472b24f1184064ac0896665510a4b508a89782df25c")
            throw new InvalidDataException("C2 level-six down-stair fixture bytes changed.");
        using var stairStream = new MemoryStream(stairBytes);
        using var stairGzip = new GZipStream(stairStream, CompressionMode.Decompress);
        using var stairDocument = JsonDocument.Parse(stairGzip);
        JsonElement stairRoot = stairDocument.RootElement;
        JsonElement stairSource = stairRoot.GetProperty("source");
        JsonElement stairState = stairRoot.GetProperty("state");
        if (stairRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            stairRoot.GetProperty("parentFixtureSha256").GetString() != "f6995848f799adf150684eb8f3bb5167727701c2f0219ef3b851542c1a853e13" ||
            stairRoot.GetProperty("parentResultSha256").GetString() != "175c1df8ef928202f60003cda7187e6664d59f1e953123e374d0d72e39d814bc" ||
            stairRoot.GetProperty("resultSha256").GetString() != "80f8d2c0740919e100b4dd870363d6d5e7b24365cfac0e650765feb5d98f700e" ||
            stairRoot.GetProperty("action").GetUInt16() != 10 ||
            BinaryPrimitives.ReadUInt16LittleEndian(Convert.FromHexString(stairState.GetProperty("dataSegment").GetString()!).AsSpan(0x0096)) != 7)
            throw new InvalidDataException("C2 level-six down-stair fixture lineage or destination changed.");
        JsonElement level7Stages = stairRoot.GetProperty("level7").GetProperty("stages");
        if (!level7Stages.EnumerateObject().Select(property => property.Name)
                .SequenceEqual(["beforeContainers", "floorItems", "beforeTraps", "afterTraps"]) ||
            stairRoot.GetProperty("level7").GetProperty("containerCalls").GetArrayLength() != 17 ||
            stairRoot.GetProperty("level7").GetProperty("itemPropertyCalls").GetArrayLength() != 20)
            throw new InvalidDataException("C2 native level-seven generation-stage fixture is incomplete.");
        ReplayContainers(image, level7Stages.GetProperty("beforeContainers"), level7Stages.GetProperty("floorItems"), 7);
        ReplayFloorItems(image, level7Stages.GetProperty("floorItems"), level7Stages.GetProperty("beforeTraps"), 7);
        ReplayTraps(image, level7Stages.GetProperty("beforeTraps"), level7Stages.GetProperty("afterTraps"), 7);

        foreach (JsonElement branch in branches)
        {
            RecoveredEpisodeTwoStartWorld branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
            session.Move(10);
            foreach (ushort action in new ushort[] { 3, 3, 3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 6, 6, 6, 6, 5 })
                session.Move(action);
            byte[] sourceData = session.World.Player.Data;
            byte[] expectedSource = Convert.FromHexString(movementSource.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedSourceHeap = movementSource.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            if (!sourceData.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                session.World.Player.Items.Count != expectedSourceHeap.Count || expectedSourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-six eighteenth-movement prefix does not reach its native source.");

            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualHeap.ContainsKey(pair.Value)) actualHeap.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!actualHeap[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six eighteenth-movement map-object heap copy differs.");
            string message = string.Join("\n", branch.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-six eighteenth action {branch.GetProperty("action").GetUInt16()} differs from native gameplay state.");

            if (branch.GetProperty("action").GetUInt16() == 5)
            {
                byte[] expectedStairSource = Convert.FromHexString(stairSource.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> expectedStairSourceHeap = stairSource.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedStairSource.AsSpan(0, 0x6000)) ||
                    session.World.Player.Items.Count != expectedStairSourceHeap.Count || expectedStairSourceHeap.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 level-six action18 did not place the player on the captured down stair.");

                EpisodeTwoMoveResult stair = session.Move(10);
                byte[] expectedStair = Convert.FromHexString(stairState.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> expectedStairHeap = stairState.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                Dictionary<ushort, byte[]> actualStairHeap = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.World.ObjectHandles) actualStairHeap[pair.Value] = session.World.MapObjects[pair.Key];
                Dictionary<ushort, byte[]> expectedCaches = stairState.GetProperty("globalAllocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                string stairMessage = string.Join("\n", stairRoot.GetProperty("statusDelta").EnumerateArray()
                    .Select(call => call[1].GetString()));
                if (ItemStore.Word(session.World.Player.Data, 0x0096) != 7 ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedStair.AsSpan(0, 0x6000)) ||
                    ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedStair, 0x4fca) ||
                    session.GeneratedFloorNextHandle != stairState.GetProperty("nextHandle").GetUInt16() ||
                    actualStairHeap.Count != expectedStairHeap.Count || expectedStairHeap.Any(pair =>
                        !actualStairHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                    session.GeneratedFloorCaches.Count != expectedCaches.Count || expectedCaches.Any(pair =>
                        !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                    stair.Message != (stairMessage.Length == 0 ? null : stairMessage))
                    throw new InvalidDataException("C2 level-six down-stair action differs from native level-seven construction, RNG, allocator, cache set, messages or complete heap.");
            }
            else
            {
                byte[] beforeRefusal = session.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> heapBeforeRefusal = actualHeap.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                ushort? nextHandleBeforeRefusal = session.GeneratedFloorNextHandle;
                try
                {
                    session.Move(1);
                    throw new InvalidDataException("C2 level-six nineteenth action was admitted from an uncaptured branch.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-six movement requires", StringComparison.Ordinal) ||
                       exception.Message.Contains("A dead Episode Two character cannot move", StringComparison.Ordinal)) { }
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeRefusal) ||
                    session.GeneratedFloorNextHandle != nextHandleBeforeRefusal || heapBeforeRefusal.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 level-six nineteenth-action refusal changed gameplay data, allocator or heap.");
            }
        }
        Console.WriteLine("PASS C2 fresh level-six eighteenth movement and down stair: eight native directions, exact step onto the stair, and descent to level seven match gameplay data, RNG, caches, messages and complete heap.");
    }

    static void ReplayLevelSevenSouthwestEntryMovement(NeImage image, DateTime clock)
    {
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra"));
        byte[] stairBytes = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-six-down-stair-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(stairBytes)) != "8f4ba2486f9caa426d041472b24f1184064ac0896665510a4b508a89782df25c")
            throw new InvalidDataException("C2 level-six down-stair fixture bytes changed.");
        using var stairStream = new MemoryStream(stairBytes);
        using var stairGzip = new GZipStream(stairStream, CompressionMode.Decompress);
        using var stairDoc = JsonDocument.Parse(stairGzip);
        JsonElement stairRoot = stairDoc.RootElement, stairSource = stairRoot.GetProperty("source");

        byte[] movementBytes = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-seven-southwest-entry-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(movementBytes)) != "f4f197265a69ce93d4dd49aabb575a285ade8bb00e6f92c7a8655a77e6200f30")
            throw new InvalidDataException("C2 level-seven southwest-entry movement fixture bytes changed.");
        using var movementStream = new MemoryStream(movementBytes);
        using var movementGzip = new GZipStream(movementStream, CompressionMode.Decompress);
        using var movementDoc = JsonDocument.Parse(movementGzip);
        JsonElement root = movementDoc.RootElement, source = root.GetProperty("source");
        JsonElement[] branches = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "8f4ba2486f9caa426d041472b24f1184064ac0896665510a4b508a89782df25c" ||
            root.GetProperty("parentResultSha256").GetString() != "80f8d2c0740919e100b4dd870363d6d5e7b24365cfac0e650765feb5d98f700e" ||
            root.GetProperty("resultSha256").GetString() != "286206ffe6d188e692b6025d62be1f1332dade00b59fb776573588c7f28ed2d4" ||
            !branches.Select(branch => branch.GetProperty("action").GetUInt16()).SequenceEqual(
                Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-seven southwest-entry fixture lineage or branches changed.");

        byte[] data = Convert.FromHexString(stairSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = stairSource.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-six stair source has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var sourceWorld = new RecoveredEpisodeTwoStartWorld(new RecoveredEpisodeTwoNewPlayer(data,
            ItemStore.Word(data, 0x4ef0), records), (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var caches = stairSource.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        byte[] expectedSource = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedSourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in branches)
        {
            var branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with { Data = sourceWorld.Player.Data.ToArray(), Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()) },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, readLocalClock: () => clock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            session.Move(10);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedSource.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedSource, 0x4fca) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != expectedSourceRecords.Count || expectedSourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 managed level-seven descent differs from the native movement source data, RNG, allocator or complete heap.");

            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(branch.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != expectedSource[0x4e23] || expected[0x4e22] != expectedSource[0x4e22];
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            {
                string diff = string.Join(',', session.World.Player.Data.Select((value, offset) => (value, offset))
                    .Where(pair => pair.offset < 0x6000 && pair.value != expected[pair.offset]).Take(8)
                    .Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expected[pair.offset]:x2}"));
                throw new InvalidDataException($"C2 level-seven southwest-entry action {branch.GetProperty("action").GetUInt16()} differs from native: moved {actual.Moved}/{moved}, message [{actual.Message}]/[{message}], data[{diff}], rng {ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expected, 0x4fca):x8}, next {session.GeneratedFloorNextHandle:x4}/{expectedState.GetProperty("nextHandle").GetUInt16():x4}, records {actualRecords.Count}/{expectedRecords.Count}.");
            }
        }
        Console.WriteLine("PASS C2 level-seven southwest-entry movement: all eight independent native directions match gameplay data, RNG, messages, allocator and complete heap.");
        ReplayLevelSevenSouthwestFollowupMovement(image, sourceWorld, caches, clock);
    }

    static void ReplayLevelSevenSouthwestFollowupMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-followup-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "5ff8ae6b71499696c09f0694bc77e7618cd1610c4387403c4d951346a0247c92")
            throw new InvalidDataException("C2 level-seven southwest follow-up fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "f4f197265a69ce93d4dd49aabb575a285ade8bb00e6f92c7a8655a77e6200f30" ||
            root.GetProperty("parentResultSha256").GetString() != "286206ffe6d188e692b6025d62be1f1332dade00b59fb776573588c7f28ed2d4" ||
            root.GetProperty("resultSha256").GetString() != "16b4df530d1681dafbb82f86d489829c2e6b4968592b4bd469a50cf11636ae2d" ||
            frontiers.Length != 8 || cases.Length != 64)
            throw new InvalidDataException("C2 level-seven southwest follow-up fixture lineage or dimensions changed.");

        foreach (JsonElement branch in cases)
        {
            ushort firstAction = branch.GetProperty("firstAction").GetUInt16();
            ushort action = branch.GetProperty("action").GetUInt16();
            JsonElement frontier = frontiers.Single(item => item.GetProperty("firstAction").GetUInt16() == firstAction);
            if (branch.GetProperty("sourceSha256").GetString() != frontier.GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-seven follow-up action {firstAction}/{action} has a mismatched native source.");

            var branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with { Data = sourceWorld.Player.Data.ToArray(), Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()) },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, readLocalClock: () => clock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            session.Move(10);
            _ = session.Move(firstAction);
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven southwest follow-up {firstAction}/{action} differs from native gameplay data, RNG, message, allocator or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven southwest follow-up movement: all 64 native second-action branches match gameplay data, RNG, messages, allocator and complete heap.");
        ReplayLevelSevenSouthwestThirdMovement(image, sourceWorld, caches, clock);
    }

    static void ReplayLevelSevenSouthwestThirdMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra"));
        byte[] parentBytes = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-seven-southwest-followup-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(parentBytes)) != "5ff8ae6b71499696c09f0694bc77e7618cd1610c4387403c4d951346a0247c92")
            throw new InvalidDataException("C2 level-seven southwest follow-up fixture bytes changed.");
        using var parentStream = new MemoryStream(parentBytes);
        using var parentGzip = new GZipStream(parentStream, CompressionMode.Decompress);
        using var parentDoc = JsonDocument.Parse(parentGzip);
        JsonElement parent = parentDoc.RootElement;
        Dictionary<(ushort, ushort), string?> parentHashes = parent.GetProperty("cases").EnumerateArray().ToDictionary(
            item => (item.GetProperty("firstAction").GetUInt16(), item.GetProperty("action").GetUInt16()),
            item => item.GetProperty("state").GetProperty("sha256").GetString());

        byte[] compressed = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-seven-southwest-third-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "ef61f6a407469a34595b929a084f8cd99d9ea4bcfc0e1be9697143aebba11636")
            throw new InvalidDataException("C2 level-seven southwest third-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "5ff8ae6b71499696c09f0694bc77e7618cd1610c4387403c4d951346a0247c92" ||
            root.GetProperty("parentResultSha256").GetString() != "16b4df530d1681dafbb82f86d489829c2e6b4968592b4bd469a50cf11636ae2d" ||
            root.GetProperty("resultSha256").GetString() != "ed94ad7f3774691fc6d65b2624663d19bf9c7441748fbbb6020267a72fc37287" ||
            frontiers.Length != 64 || cases.Length != 512)
            throw new InvalidDataException("C2 level-seven southwest third-movement fixture lineage or dimensions changed.");

        foreach (JsonElement frontier in frontiers)
        {
            ushort firstAction = frontier.GetProperty("firstAction").GetUInt16();
            ushort secondAction = frontier.GetProperty("secondAction").GetUInt16();
            string? stateHash = frontier.GetProperty("state").GetProperty("sha256").GetString();
            if (!parentHashes.TryGetValue((firstAction, secondAction), out string? parentHash) || stateHash != parentHash)
                throw new InvalidDataException($"C2 level-seven third-action frontier {firstAction}/{secondAction} differs from the second-action fixture.");
        }

        foreach (JsonElement branch in cases)
        {
            ushort firstAction = branch.GetProperty("firstAction").GetUInt16();
            ushort secondAction = branch.GetProperty("secondAction").GetUInt16();
            ushort action = branch.GetProperty("action").GetUInt16();
            JsonElement frontier = frontiers.Single(item => item.GetProperty("firstAction").GetUInt16() == firstAction &&
                item.GetProperty("secondAction").GetUInt16() == secondAction);
            if (branch.GetProperty("sourceSha256").GetString() != frontier.GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-seven third action {firstAction}/{secondAction}/{action} has a mismatched native source.");
            var branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with { Data = sourceWorld.Player.Data.ToArray(), Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()) },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, readLocalClock: () => clock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            session.Move(10);
            session.Move(firstAction);
            session.Move(secondAction);
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven southwest third action {firstAction}/{secondAction}/{action} differs from native gameplay data, RNG, message, allocator or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven southwest third movement: all 512 native branches match gameplay data, RNG, messages, allocator and complete heap.");
        ReplayLevelSevenSouthwestFourthMovement(image, sourceWorld, caches, clock, root);
    }

    static void ReplayLevelSevenSouthwestReturnFourthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement returnThirdRoot)
    {
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra"));
        byte[] parentBytes = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-seven-southwest-return-third-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(parentBytes)) != "55e14e5871449c73d37477c32c7f977e5185805f4747aa68a6ea50a52d0d0a36")
            throw new InvalidDataException("C2 southwest-return third-movement fixture bytes changed.");
        byte[] compressed = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-seven-southwest-return-fourth-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "320bac740f258d6e5a4e9c2fe7417630b7697b07cfb16f480e73567472bfff15")
            throw new InvalidDataException("C2 southwest-return fourth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "55e14e5871449c73d37477c32c7f977e5185805f4747aa68a6ea50a52d0d0a36" ||
            root.GetProperty("parentResultSha256").GetString() != returnThirdRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "2daf3216e8c0b579bca6bc58bc60113a351e3d82ae344808fc4b5bc23b36fb06" ||
            frontiers.Length != 152 || cases.Length != 1216)
            throw new InvalidDataException("C2 southwest-return fourth-movement fixture lineage or dimensions changed.");

        var parentCases = returnThirdRoot.GetProperty("frontiers").EnumerateArray().SelectMany(frontier =>
            frontier.GetProperty("cases").EnumerateArray().Select(item =>
                (Key: (frontier.GetProperty("firstAction").GetUInt16(), frontier.GetProperty("secondAction").GetUInt16(),
                    item.GetProperty("action").GetUInt16()), Case: item, Parent: frontier))).ToDictionary(item => item.Key);
        foreach (JsonElement frontier in frontiers)
        {
            var key = (frontier.GetProperty("firstAction").GetUInt16(), frontier.GetProperty("secondAction").GetUInt16(),
                frontier.GetProperty("thirdAction").GetUInt16());
            var linked = parentCases[key];
            JsonElement source = linked.Case;
            if (frontier.GetProperty("source").GetProperty("sha256").GetString() != source.GetProperty("state").GetProperty("sha256").GetString() ||
                linked.Parent.GetProperty("source").GetProperty("sha256").GetString() != source.GetProperty("sourceSha256").GetString())
                throw new InvalidDataException("C2 southwest-return fourth-action frontier does not link to its exact third-action state.");
        }
        foreach (JsonElement branch in cases)
        {
            ushort first = branch.GetProperty("firstAction").GetUInt16(), second = branch.GetProperty("secondAction").GetUInt16();
            ushort third = branch.GetProperty("thirdAction").GetUInt16(), action = branch.GetProperty("action").GetUInt16();
            JsonElement frontier = frontiers.Single(item => item.GetProperty("firstAction").GetUInt16() == first &&
                item.GetProperty("secondAction").GetUInt16() == second && item.GetProperty("thirdAction").GetUInt16() == third);
            if (branch.GetProperty("sourceSha256").GetString() != frontier.GetProperty("source").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 southwest-return fourth action {first}/{second}/{third}/{action} has a mismatched source.");
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9);
            session.Move(first); session.Move(second); session.Move(third);
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            {
                int offset = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expected[i], -1);
                throw new InvalidDataException($"C2 southwest-return fourth action {first}/{second}/{third}/{action} differs from native: moved {actual.Moved}/{moved}, message {actual.Message}/{message}, data offset {offset:x}, RNG {ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expected, 0x4fca):x8}, handle {session.GeneratedFloorNextHandle:x4}/{expectedState.GetProperty("nextHandle").GetUInt16():x4}, heap {actualRecords.Count}/{expectedRecords.Count}.");
            }
        }
        Console.WriteLine("PASS C2 level-seven southwest return fourth movement: 1216 native branches from 152 moved third-action states match gameplay data, messages, allocator and complete heap.");
    }

    static void ReplayLevelSevenSouthwestFourthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock, JsonElement thirdRoot)
    {
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra"));
        byte[] compressed = File.ReadAllBytes(Path.Combine(evidence, "episode-2-level-seven-southwest-fourth-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "d07b8c35f4354cb5018e6bae3b870bc7449fff54ade410390f7f220deee78579")
            throw new InvalidDataException("C2 level-seven southwest fourth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "ef61f6a407469a34595b929a084f8cd99d9ea4bcfc0e1be9697143aebba11636" ||
            root.GetProperty("parentResultSha256").GetString() != "ed94ad7f3774691fc6d65b2624663d19bf9c7441748fbbb6020267a72fc37287" ||
            root.GetProperty("resultSha256").GetString() != "bcc19d8d1275a35df465fc4a01cb3cfd5a615748fbd440c7051a71ee22527cff" ||
            frontiers.Length != 459 || cases.Length != 3672)
            throw new InvalidDataException("C2 level-seven southwest fourth-movement fixture lineage or dimensions changed.");

        Dictionary<(ushort, ushort, ushort), JsonElement> parentCases = thirdRoot.GetProperty("cases").EnumerateArray()
            .ToDictionary(item => (item.GetProperty("firstAction").GetUInt16(), item.GetProperty("secondAction").GetUInt16(),
                item.GetProperty("action").GetUInt16()));
        Dictionary<(ushort, ushort), JsonElement> sourceFrontiers = thirdRoot.GetProperty("frontiers").EnumerateArray()
            .ToDictionary(item => (item.GetProperty("firstAction").GetUInt16(), item.GetProperty("secondAction").GetUInt16()));
        var movedThird = new HashSet<(ushort, ushort, ushort)>();
        foreach (JsonElement branch in parentCases.Values)
        {
            ushort first = branch.GetProperty("firstAction").GetUInt16();
            ushort second = branch.GetProperty("secondAction").GetUInt16();
            ushort third = branch.GetProperty("action").GetUInt16();
            byte[] source = Convert.FromHexString(sourceFrontiers[(first, second)].GetProperty("state").GetProperty("dataSegment").GetString()!);
            byte[] result = Convert.FromHexString(branch.GetProperty("state").GetProperty("dataSegment").GetString()!);
            if (source[0x4e23] != result[0x4e23] || source[0x4e22] != result[0x4e22]) movedThird.Add((first, second, third));
        }
        if (movedThird.Count != frontiers.Length || frontiers.Any(frontier =>
                !movedThird.Contains((frontier.GetProperty("firstAction").GetUInt16(), frontier.GetProperty("secondAction").GetUInt16(),
                    frontier.GetProperty("thirdAction").GetUInt16())) ||
                parentCases[(frontier.GetProperty("firstAction").GetUInt16(), frontier.GetProperty("secondAction").GetUInt16(),
                    frontier.GetProperty("thirdAction").GetUInt16())].GetProperty("state").GetProperty("sha256").GetString() !=
                frontier.GetProperty("state").GetProperty("sha256").GetString()))
            throw new InvalidDataException("C2 level-seven fourth-action sources do not match every moved third-action result.");

        foreach (JsonElement branch in cases)
        {
            ushort first = branch.GetProperty("firstAction").GetUInt16();
            ushort second = branch.GetProperty("secondAction").GetUInt16();
            ushort third = branch.GetProperty("thirdAction").GetUInt16();
            ushort action = branch.GetProperty("action").GetUInt16();
            JsonElement frontier = frontiers.Single(item => item.GetProperty("firstAction").GetUInt16() == first &&
                item.GetProperty("secondAction").GetUInt16() == second && item.GetProperty("thirdAction").GetUInt16() == third);
            if (branch.GetProperty("sourceSha256").GetString() != frontier.GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-seven fourth action {first}/{second}/{third}/{action} has a mismatched native source.");
            var branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with { Data = sourceWorld.Player.Data.ToArray(), Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()) },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, readLocalClock: () => clock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            session.Move(10);
            session.Move(first);
            session.Move(second);
            session.Move(third);
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven southwest fourth action {first}/{second}/{third}/{action} differs from native gameplay data, RNG, message, allocator or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven southwest fourth movement: all 3672 native branches from 459 moved third-action states match gameplay data, RNG, messages, allocator and complete heap.");
        ReplayLevelSevenSouthwestFifthMovement(image, sourceWorld, caches, clock, root);
    }

    static void ReplayLevelSevenSouthwestFifthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock, JsonElement fourthRoot)
    {
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra"));
        string metadataPath = Path.Combine(evidence, "episode-2-level-seven-southwest-fifth-metadata.json");
        string frontiersPath = Path.Combine(evidence, "episode-2-level-seven-southwest-fifth-frontiers.jsonl.gz");
        string casesPath = Path.Combine(evidence, "episode-2-level-seven-southwest-fifth-cases.jsonl.gz");
        byte[] metadataBytes = File.ReadAllBytes(metadataPath);
        string HashFile(string path)
        {
            using var file = File.OpenRead(path);
            return Convert.ToHexStringLower(SHA256.HashData(file));
        }
        if (Convert.ToHexStringLower(SHA256.HashData(metadataBytes)) != "ca96c8e486626bc7fc0d995303711153e393424204cb442337215806a6e1295c" ||
            HashFile(frontiersPath) != "e3dfee2af41ca00f877121c86b712f955344bcc6c2c65176ab435882efe5bc0c" ||
            HashFile(casesPath) != "ecfb9eb37d327eeda421f7d61aeb4e347efc32e0e77a469f4dd119ceea9f1371")
            throw new InvalidDataException("C2 level-seven southwest fifth-movement fixture bytes changed.");
        using var metadataDocument = JsonDocument.Parse(metadataBytes);
        JsonElement metadata = metadataDocument.RootElement;
        if (metadata.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            metadata.GetProperty("parentFixtureSha256").GetString() != "d07b8c35f4354cb5018e6bae3b870bc7449fff54ade410390f7f220deee78579" ||
            metadata.GetProperty("parentResultSha256").GetString() != "bcc19d8d1275a35df465fc4a01cb3cfd5a615748fbd440c7051a71ee22527cff" ||
            metadata.GetProperty("resultSha256").GetString() != "0cac11611d946960fa98b440163fe7d35d11a9b0479e440d2d4da21bdca48bc7" ||
            metadata.GetProperty("frontierCount").GetInt32() != 3301 || metadata.GetProperty("caseCount").GetInt32() != 26408)
            throw new InvalidDataException("C2 level-seven southwest fifth-movement fixture lineage or dimensions changed.");

        Dictionary<(ushort, ushort, ushort, ushort), JsonElement> parentCases = fourthRoot.GetProperty("cases").EnumerateArray()
            .ToDictionary(item => (item.GetProperty("firstAction").GetUInt16(), item.GetProperty("secondAction").GetUInt16(),
                item.GetProperty("thirdAction").GetUInt16(), item.GetProperty("action").GetUInt16()));
        Dictionary<(ushort, ushort, ushort), JsonElement> sourceFrontiers = fourthRoot.GetProperty("frontiers").EnumerateArray()
            .ToDictionary(item => (item.GetProperty("firstAction").GetUInt16(), item.GetProperty("secondAction").GetUInt16(),
                item.GetProperty("thirdAction").GetUInt16()));
        var movedFourth = new HashSet<(ushort, ushort, ushort, ushort)>();
        foreach (JsonElement branch in parentCases.Values)
        {
            ushort first = branch.GetProperty("firstAction").GetUInt16();
            ushort second = branch.GetProperty("secondAction").GetUInt16();
            ushort third = branch.GetProperty("thirdAction").GetUInt16();
            ushort fourth = branch.GetProperty("action").GetUInt16();
            byte[] source = Convert.FromHexString(sourceFrontiers[(first, second, third)].GetProperty("state").GetProperty("dataSegment").GetString()!);
            byte[] result = Convert.FromHexString(branch.GetProperty("state").GetProperty("dataSegment").GetString()!);
            if (source[0x4e23] != result[0x4e23] || source[0x4e22] != result[0x4e22]) movedFourth.Add((first, second, third, fourth));
        }
        if (movedFourth.Count != 3301)
            throw new InvalidDataException("C2 level-seven fifth-action sources do not match every moved fourth-action result.");

        var frontierHashes = new Dictionary<(ushort, ushort, ushort, ushort), string>();
        using (var frontierFile = File.OpenRead(frontiersPath))
        using (var frontierGzip = new GZipStream(frontierFile, CompressionMode.Decompress))
        using (var frontierReader = new StreamReader(frontierGzip))
        {
            string? line;
            while ((line = frontierReader.ReadLine()) is not null)
            {
                using JsonDocument frontierDocument = JsonDocument.Parse(line);
                JsonElement frontier = frontierDocument.RootElement;
                var key = (frontier.GetProperty("firstAction").GetUInt16(), frontier.GetProperty("secondAction").GetUInt16(),
                    frontier.GetProperty("thirdAction").GetUInt16(), frontier.GetProperty("fourthAction").GetUInt16());
                string? hash = frontier.GetProperty("state").GetProperty("sha256").GetString();
                if (!movedFourth.Contains(key) || parentCases[key].GetProperty("state").GetProperty("sha256").GetString() != hash ||
                    !frontierHashes.TryAdd(key, hash!))
                    throw new InvalidDataException("C2 level-seven fifth-action source frontier is duplicated or mismatched.");
            }
        }
        if (frontierHashes.Count != 3301) throw new InvalidDataException("C2 level-seven fifth-action source frontier count changed.");

        int replayed = 0;
        string? sixthSourceStateSha256 = null;
        using (var caseFile = File.OpenRead(casesPath))
        using (var caseGzip = new GZipStream(caseFile, CompressionMode.Decompress))
        using (var caseReader = new StreamReader(caseGzip))
        {
            string? line;
            while ((line = caseReader.ReadLine()) is not null)
            {
            using JsonDocument branchDocument = JsonDocument.Parse(line);
            JsonElement branch = branchDocument.RootElement;
            ushort first = branch.GetProperty("firstAction").GetUInt16();
            ushort second = branch.GetProperty("secondAction").GetUInt16();
            ushort third = branch.GetProperty("thirdAction").GetUInt16();
            ushort fourth = branch.GetProperty("fourthAction").GetUInt16();
            ushort action = branch.GetProperty("action").GetUInt16();
            if ((first, second, third, fourth, action) == (6, 6, 6, 7, 7))
                sixthSourceStateSha256 = branch.GetProperty("state").GetProperty("sha256").GetString();
            if (!frontierHashes.TryGetValue((first, second, third, fourth), out string? frontierHash) ||
                branch.GetProperty("sourceSha256").GetString() != frontierHash)
                throw new InvalidDataException($"C2 level-seven fifth action {first}/{second}/{third}/{fourth}/{action} has a mismatched native source.");
            var branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with { Data = sourceWorld.Player.Data.ToArray(), Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()) },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, readLocalClock: () => clock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            session.Move(10);
            session.Move(first);
            session.Move(second);
            session.Move(third);
            session.Move(fourth);
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven southwest fifth action {first}/{second}/{third}/{fourth}/{action} differs from native gameplay data, RNG, message, allocator or complete heap.");
            replayed++;
            }
        }
        if (replayed != 26408) throw new InvalidDataException("C2 level-seven southwest fifth-action count changed.");
        Console.WriteLine("PASS C2 level-seven southwest fifth movement: all 26408 native branches from 3301 moved fourth-action states match gameplay data, RNG, messages, allocator and complete heap.");
        ReplayLevelSevenSouthwestSixthMovement(image, sourceWorld, caches, clock, sixthSourceStateSha256);
    }

    static void ReplayLevelSevenSouthwestSixthMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock, string? fifthSourceStateSha256)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-sixth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "c5b578e8d34c7d22a3a5c97eabc64120aed08cab1d3cac15604e691096226d92")
            throw new InvalidDataException("C2 level-seven southwest sixth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentCasesSha256").GetString() != "ecfb9eb37d327eeda421f7d61aeb4e347efc32e0e77a469f4dd119ceea9f1371" ||
            root.GetProperty("parentResultSha256").GetString() != "0cac11611d946960fa98b440163fe7d35d11a9b0479e440d2d4da21bdca48bc7" ||
            root.GetProperty("resultSha256").GetString() != "deff514351b2a1e6b7132350269b2745699a483a130cee88d0e7b46b86533c0c" ||
            !root.GetProperty("sourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7 }) ||
            root.GetProperty("sourceStateSha256").GetString() != fifthSourceStateSha256 ||
            root.GetProperty("cases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-seven southwest sixth-movement fixture lineage or dimensions changed.");

        string? seventhSourceStateSha256 = null;
        foreach (JsonElement branch in root.GetProperty("cases").EnumerateArray())
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            if (action == 7) seventhSourceStateSha256 = branch.GetProperty("state").GetProperty("sha256").GetString();
            var branchWorld = sourceWorld with
            {
                Player = sourceWorld.Player with
                {
                    Data = sourceWorld.Player.Data.ToArray(),
                    Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
            };
            var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            foreach (ushort prefixAction in new ushort[] { 10, 6, 6, 6, 7, 7 }) session.Move(prefixAction);
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            EpisodeTwoMoveResult actual = session.Move(action);
            JsonElement expectedState = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven southwest sixth action {action} differs from native gameplay data, RNG, message, allocator or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven southwest sixth movement: all eight native directions from the exact 6/6/6/7/7 prefix match gameplay data, RNG, messages, allocator and complete heap.");
        ReplayLevelSevenSouthwestSeventhMovement(image, sourceWorld, caches, clock, seventhSourceStateSha256);
    }

    static void ReplayLevelSevenSouthwestSeventhMovement(NeImage image, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock, string? sixthSourceStateSha256)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-seventh-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "ca7971a56ee618eb20c96dcbf5f3182b64c5ae8359e662584fa20d8dc5099450")
            throw new InvalidDataException("C2 level-seven southwest seventh-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "c5b578e8d34c7d22a3a5c97eabc64120aed08cab1d3cac15604e691096226d92" ||
            root.GetProperty("parentResultSha256").GetString() != "deff514351b2a1e6b7132350269b2745699a483a130cee88d0e7b46b86533c0c" ||
            root.GetProperty("resultSha256").GetString() != "f29886f71c375d5c2b6c45cebed894978796f05c762a1376068e09ddfa30d087" ||
            !root.GetProperty("sourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7 }) ||
            root.GetProperty("sourceStateSha256").GetString() != sixthSourceStateSha256 ||
            root.GetProperty("cases").GetArrayLength() != 8 || root.GetProperty("eighthCases").GetArrayLength() != 8 ||
            root.GetProperty("ninthCases").GetArrayLength() != 8 || root.GetProperty("tenthCases").GetArrayLength() != 8 ||
            root.GetProperty("eleventhCases").GetArrayLength() != 8 || root.GetProperty("twelfthCases").GetArrayLength() != 8 || root.GetProperty("thirteenthCases").GetArrayLength() != 8 || root.GetProperty("fourteenthCases").GetArrayLength() != 8 || root.GetProperty("fifteenthCases").GetArrayLength() != 8 || root.GetProperty("sixteenthCases").GetArrayLength() != 8 || root.GetProperty("seventeenthCases").GetArrayLength() != 8 || root.GetProperty("eighteenthCases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-seven southwest seventh-movement fixture lineage or dimensions changed.");

        JsonElement[] seventhCases = root.GetProperty("cases").EnumerateArray().ToArray();
        string? eighthSourceStateSha256 = seventhCases.Single(branch => branch.GetProperty("action").GetUInt16() == 7)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("eighthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7 }) ||
            root.GetProperty("eighthSourceStateSha256").GetString() != eighthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest eighth-action source lineage changed.");
        string? ninthSourceStateSha256 = root.GetProperty("eighthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 7)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("ninthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7 }) ||
            root.GetProperty("ninthSourceStateSha256").GetString() != ninthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest ninth-action source lineage changed.");
        string? tenthSourceStateSha256 = root.GetProperty("ninthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 7)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("tenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7 }) ||
            root.GetProperty("tenthSourceStateSha256").GetString() != tenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest tenth-action source lineage changed.");
        string? eleventhSourceStateSha256 = root.GetProperty("tenthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 7)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("eleventhSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7 }) ||
            root.GetProperty("eleventhSourceStateSha256").GetString() != eleventhSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest eleventh-action source lineage changed.");
        string? twelfthSourceStateSha256 = root.GetProperty("eleventhCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 6)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("twelfthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6 }) ||
            root.GetProperty("twelfthSourceStateSha256").GetString() != twelfthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest twelfth-action source lineage changed.");
        string? thirteenthSourceStateSha256 = root.GetProperty("twelfthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 5)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("thirteenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5 }) ||
            root.GetProperty("thirteenthSourceStateSha256").GetString() != thirteenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest thirteenth-action source lineage changed.");
        string? fourteenthSourceStateSha256 = root.GetProperty("thirteenthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 5)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("fourteenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5 }) ||
            root.GetProperty("fourteenthSourceStateSha256").GetString() != fourteenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest fourteenth-action source lineage changed.");
        string? fifteenthSourceStateSha256 = root.GetProperty("fourteenthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 5)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("fifteenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5 }) ||
            root.GetProperty("fifteenthSourceStateSha256").GetString() != fifteenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest fifteenth-action source lineage changed.");
        string? sixteenthSourceStateSha256 = root.GetProperty("fifteenthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 5)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("sixteenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5 }) ||
            root.GetProperty("sixteenthSourceStateSha256").GetString() != sixteenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest sixteenth-action source lineage changed.");
        string? seventeenthSourceStateSha256 = root.GetProperty("sixteenthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 5)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("seventeenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5, 5 }) ||
            root.GetProperty("seventeenthSourceStateSha256").GetString() != seventeenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest seventeenth-action source lineage changed.");
        string? eighteenthSourceStateSha256 = root.GetProperty("seventeenthCases").EnumerateArray()
            .Single(branch => branch.GetProperty("action").GetUInt16() == 5)
            .GetProperty("state").GetProperty("sha256").GetString();
        if (!root.GetProperty("eighteenthSourcePrefix").EnumerateArray().Select(item => item.GetUInt16())
                .SequenceEqual(new ushort[] { 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5, 5, 5 }) ||
            root.GetProperty("eighteenthSourceStateSha256").GetString() != eighteenthSourceStateSha256)
            throw new InvalidDataException("C2 level-seven southwest eighteenth-action source lineage changed.");

        void ReplayCases(JsonElement[] branches, ushort[] prefix, string frontierName)
        {
            foreach (JsonElement branch in branches)
            {
                ushort action = branch.GetProperty("action").GetUInt16();
                var branchWorld = sourceWorld with
                {
                    Player = sourceWorld.Player with
                    {
                        Data = sourceWorld.Player.Data.ToArray(),
                        Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                    },
                    MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                    ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
                };
                var session = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                    showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                    startupTimeZone: StartupClockRules.CompiledDefault,
                    generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
                foreach (ushort prefixAction in prefix) session.Move(prefixAction);
                byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
                EpisodeTwoMoveResult actual = session.Move(action);
                JsonElement expectedState = branch.GetProperty("state");
                byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.World.ObjectHandles)
                    actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
                string message = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()));
                bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
                if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                    ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                    session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                    actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 level-seven southwest {frontierName} action {action} differs from native gameplay data, RNG, message, allocator or complete heap.");
            }
        }
        ReplayCases(seventhCases, [10, 6, 6, 6, 7, 7, 7], "seventh");
        ReplayCases(root.GetProperty("eighthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7], "eighth");
        ReplayCases(root.GetProperty("ninthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7], "ninth");
        ReplayCases(root.GetProperty("tenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7], "tenth");
        ReplayCases(root.GetProperty("eleventhCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7], "eleventh");
        ReplayCases(root.GetProperty("twelfthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6], "twelfth");
        ReplayCases(root.GetProperty("thirteenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5], "thirteenth");
        ReplayCases(root.GetProperty("fourteenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5], "fourteenth");
        ReplayCases(root.GetProperty("fifteenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5], "fifteenth");
        ReplayCases(root.GetProperty("sixteenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5], "sixteenth");
        ReplayCases(root.GetProperty("seventeenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5, 5], "seventeenth");
        ReplayCases(root.GetProperty("eighteenthCases").EnumerateArray().ToArray(), [10, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5, 5, 5], "eighteenth");
        string searchPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-search-oracle.json.gz"));
        byte[] searchCompressed = File.ReadAllBytes(searchPath);
        if (Convert.ToHexStringLower(SHA256.HashData(searchCompressed)) != "8c752ac074a792e851ce5de057feefa27dd0dd01e09c36ec182d17eead304eab")
            throw new InvalidDataException("C2 level-seven southwest Search fixture bytes changed.");
        using var searchStream = new MemoryStream(searchCompressed);
        using var searchGzip = new GZipStream(searchStream, CompressionMode.Decompress);
        using var searchDocument = JsonDocument.Parse(searchGzip);
        JsonElement searchRoot = searchDocument.RootElement;
        if (searchRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            searchRoot.GetProperty("parentFixtureSha256").GetString() != "ca7971a56ee618eb20c96dcbf5f3182b64c5ae8359e662584fa20d8dc5099450" ||
            searchRoot.GetProperty("parentResultSha256").GetString() != "f29886f71c375d5c2b6c45cebed894978796f05c762a1376068e09ddfa30d087" ||
            searchRoot.GetProperty("resultSha256").GetString() != "6a1e4e380d616b41b0b69661e604cf7dfce43bf537cf884cd9ca1b983529aec0" ||
            searchRoot.GetProperty("searchEntries").GetArrayLength() != 1 ||
            searchRoot.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 72 ||
            searchRoot.GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 13)
            throw new InvalidDataException("C2 level-seven southwest Search fixture lineage or native trace changed.");
        byte[] expectedSearchSource = Convert.FromHexString(searchRoot.GetProperty("source").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedSearchSourceRecords = searchRoot.GetProperty("source").GetProperty("allocations")
            .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var searchWorld = sourceWorld with
        {
            Player = sourceWorld.Player with
            {
                Data = sourceWorld.Player.Data.ToArray(),
                Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
            },
            MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            ObjectHandles = sourceWorld.ObjectHandles.ToDictionary()
        };
        var searchSession = new EpisodeTwoStartSession(image, searchWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
        searchSession.Move(10);
        foreach (JsonElement action in searchRoot.GetProperty("sourcePrefix").EnumerateArray())
            searchSession.Move(action.GetUInt16());
        Dictionary<ushort, byte[]> actualSearchSourceRecords = searchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in searchSession.World.ObjectHandles)
            actualSearchSourceRecords[pair.Value] = searchSession.World.MapObjects[pair.Key];
        if (!searchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedSearchSource.AsSpan(0, 0x6000)) ||
            searchSession.GeneratedFloorNextHandle != searchRoot.GetProperty("source").GetProperty("nextHandle").GetUInt16() ||
            actualSearchSourceRecords.Count != expectedSearchSourceRecords.Count || expectedSearchSourceRecords.Any(pair =>
                !actualSearchSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("Managed southwest route does not reach the captured native Search source.");
        EpisodeTwoMoveResult searchResult = searchSession.Move(42);
        JsonElement expectedSearchState = searchRoot.GetProperty("state");
        byte[] expectedSearchData = Convert.FromHexString(expectedSearchState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedSearchRecords = expectedSearchState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualSearchRecords = searchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in searchSession.World.ObjectHandles)
            actualSearchRecords[pair.Value] = searchSession.World.MapObjects[pair.Key];
        string[] expectedSearchMessages = expectedSearchState.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
        if (!searchResult.Moved || searchResult.Message !=
                (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
            !searchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedSearchData.AsSpan(0, 0x6000)) ||
            actualSearchRecords.Count != expectedSearchRecords.Count || expectedSearchRecords.Any(pair =>
                !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            searchSession.GeneratedFloorNextHandle != expectedSearchState.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 southwest Search differs from native gameplay data, messages, allocator or complete heap.");

        string followupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-search-followup-oracle.json.gz"));
        byte[] followupCompressed = File.ReadAllBytes(followupPath);
        if (Convert.ToHexStringLower(SHA256.HashData(followupCompressed)) != "7811745b965453e0c3de6fac6a4b7cdb267e7fc1ad687bfc12da0b6686093bde")
            throw new InvalidDataException("C2 level-seven southwest Search follow-up fixture bytes changed.");
        using var followupStream = new MemoryStream(followupCompressed);
        using var followupGzip = new GZipStream(followupStream, CompressionMode.Decompress);
        using var followupDocument = JsonDocument.Parse(followupGzip);
        JsonElement followupRoot = followupDocument.RootElement;
        if (followupRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            followupRoot.GetProperty("parentFixtureSha256").GetString() != "8c752ac074a792e851ce5de057feefa27dd0dd01e09c36ec182d17eead304eab" ||
            followupRoot.GetProperty("parentResultSha256").GetString() != "6a1e4e380d616b41b0b69661e604cf7dfce43bf537cf884cd9ca1b983529aec0" ||
            followupRoot.GetProperty("resultSha256").GetString() != "566073b57860550f3aea0fd514f3b2e60ac55dbc91b3c665c7a473b62d48ec24" ||
            followupRoot.GetProperty("searches").GetArrayLength() != 3 ||
            followupRoot.GetProperty("doorEntry").GetProperty("action").GetUInt16() != 5 ||
            followupRoot.GetProperty("movementCases").GetArrayLength() != 8 ||
            followupRoot.GetProperty("nextFrontier").GetProperty("action").GetUInt16() != 5 ||
            followupRoot.GetProperty("nextFrontier").GetProperty("cases").GetArrayLength() != 8 ||
            followupRoot.GetProperty("nextFrontier2").GetProperty("action").GetUInt16() != 5 ||
            followupRoot.GetProperty("nextFrontier2").GetProperty("cases").GetArrayLength() != 8 ||
            followupRoot.GetProperty("nextFrontier3").GetProperty("action").GetUInt16() != 5 ||
            followupRoot.GetProperty("nextFrontier3").GetProperty("cases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 southwest Search follow-up fixture lineage or native trace changed.");

        byte[] expectedData;
        Dictionary<ushort, byte[]> expectedRecords;
        foreach (JsonElement followup in followupRoot.GetProperty("searches").EnumerateArray())
        {
            EpisodeTwoMoveResult actual = searchSession.Move(42);
            JsonElement expectedState = followup.GetProperty("state");
            expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            expectedRecords = expectedState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = searchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in searchSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = searchSession.World.MapObjects[pair.Key];
            expectedSearchMessages = expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            if (!actual.Moved || actual.Message != (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                !searchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                searchSession.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 repeated southwest Search differs from native gameplay data, message, allocator or complete heap.");
        }

        EpisodeTwoMoveResult doorResult = searchSession.Move(5);
        JsonElement expectedDoor = followupRoot.GetProperty("doorEntry").GetProperty("state");
        expectedData = Convert.FromHexString(expectedDoor.GetProperty("dataSegment").GetString()!);
        expectedRecords = expectedDoor.GetProperty("allocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualSearchRecords = searchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in searchSession.World.ObjectHandles)
            actualSearchRecords[pair.Value] = searchSession.World.MapObjects[pair.Key];
        if (!doorResult.Moved || doorResult.Message is not null ||
            !searchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            searchSession.GeneratedFloorNextHandle != expectedDoor.GetProperty("nextHandle").GetUInt16() ||
            actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 southwest movement through the Search-revealed door differs from native data, allocator or complete heap.");

        EpisodeTwoStartSession CreateDoorSession()
        {
            RecoveredEpisodeTwoStartWorld movementWorld = searchWorld with
            {
                Player = searchWorld.Player with
                {
                    Data = searchWorld.Player.Data.ToArray(),
                    Items = searchWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = searchWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = searchWorld.ObjectHandles.ToDictionary()
            };
            var movementSession = new EpisodeTwoStartSession(image, movementWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            movementSession.Move(10);
            foreach (JsonElement prefixAction in searchRoot.GetProperty("sourcePrefix").EnumerateArray())
                movementSession.Move(prefixAction.GetUInt16());
            movementSession.Move(42);
            foreach (JsonElement _ in followupRoot.GetProperty("searches").EnumerateArray()) movementSession.Move(42);
            movementSession.Move(5);
            return movementSession;
        }

        foreach (JsonElement movement in followupRoot.GetProperty("movementCases").EnumerateArray())
        {
            var movementSession = CreateDoorSession();
            byte sourceX = movementSession.World.Player.Data[0x4e23], sourceY = movementSession.World.Player.Data[0x4e22];
            ushort action = movement.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult actual = movementSession.Move(action);
            JsonElement expectedState = movement.GetProperty("state");
            expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            expectedRecords = expectedState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            expectedSearchMessages = expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expectedData[0x4e23] != sourceX || expectedData[0x4e22] != sourceY;
            if (actual.Moved != expectedMoved || actual.Message !=
                    (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 southwest post-door movement action {action} differs from native data, message, allocator or complete heap.");
        }

        JsonElement nextFrontier = followupRoot.GetProperty("nextFrontier");
        byte[] expectedFrontierData = Convert.FromHexString(nextFrontier.GetProperty("source").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedFrontierRecords = nextFrontier.GetProperty("source").GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement movement in nextFrontier.GetProperty("cases").EnumerateArray())
        {
            var movementSession = CreateDoorSession();
            movementSession.Move(nextFrontier.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualFrontierRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualFrontierRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            if (!movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedFrontierData.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != nextFrontier.GetProperty("source").GetProperty("nextHandle").GetUInt16() ||
                actualFrontierRecords.Count != expectedFrontierRecords.Count || expectedFrontierRecords.Any(pair =>
                    !actualFrontierRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("Managed southwest route does not reach the captured post-door movement frontier.");

            byte sourceX = movementSession.World.Player.Data[0x4e23], sourceY = movementSession.World.Player.Data[0x4e22];
            ushort action = movement.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult actual = movementSession.Move(action);
            JsonElement expectedState = movement.GetProperty("state");
            expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            expectedRecords = expectedState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            expectedSearchMessages = expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expectedData[0x4e23] != sourceX || expectedData[0x4e22] != sourceY;
            if (actual.Moved != expectedMoved || actual.Message !=
                    (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 southwest continuation movement action {action} differs from native data, message, allocator or complete heap.");
        }

        JsonElement nextFrontier2 = followupRoot.GetProperty("nextFrontier2");
        byte[] expectedFrontier2Data = Convert.FromHexString(nextFrontier2.GetProperty("source").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedFrontier2Records = nextFrontier2.GetProperty("source").GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement movement in nextFrontier2.GetProperty("cases").EnumerateArray())
        {
            var movementSession = CreateDoorSession();
            movementSession.Move(nextFrontier.GetProperty("action").GetUInt16());
            movementSession.Move(nextFrontier2.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualFrontierRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualFrontierRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            if (!movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedFrontier2Data.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != nextFrontier2.GetProperty("source").GetProperty("nextHandle").GetUInt16() ||
                actualFrontierRecords.Count != expectedFrontier2Records.Count || expectedFrontier2Records.Any(pair =>
                    !actualFrontierRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("Managed southwest route does not reach the captured second post-door movement frontier.");

            byte sourceX = movementSession.World.Player.Data[0x4e23], sourceY = movementSession.World.Player.Data[0x4e22];
            ushort action = movement.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult actual = movementSession.Move(action);
            JsonElement expectedState = movement.GetProperty("state");
            expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            expectedRecords = expectedState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            expectedSearchMessages = expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expectedData[0x4e23] != sourceX || expectedData[0x4e22] != sourceY;
            if (actual.Moved != expectedMoved || actual.Message !=
                    (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 southwest second continuation action {action} differs from native data, message, allocator or complete heap.");
        }

        JsonElement nextFrontier3 = followupRoot.GetProperty("nextFrontier3");
        byte[] expectedFrontier3Data = Convert.FromHexString(nextFrontier3.GetProperty("source").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedFrontier3Records = nextFrontier3.GetProperty("source").GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement movement in nextFrontier3.GetProperty("cases").EnumerateArray())
        {
            var movementSession = CreateDoorSession();
            movementSession.Move(nextFrontier.GetProperty("action").GetUInt16());
            movementSession.Move(nextFrontier2.GetProperty("action").GetUInt16());
            movementSession.Move(nextFrontier3.GetProperty("action").GetUInt16());
            Dictionary<ushort, byte[]> actualFrontierRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualFrontierRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            if (!movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedFrontier3Data.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != nextFrontier3.GetProperty("source").GetProperty("nextHandle").GetUInt16() ||
                actualFrontierRecords.Count != expectedFrontier3Records.Count || expectedFrontier3Records.Any(pair =>
                    !actualFrontierRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("Managed southwest route does not reach the captured third post-door movement frontier.");

            byte sourceX = movementSession.World.Player.Data[0x4e23], sourceY = movementSession.World.Player.Data[0x4e22];
            ushort action = movement.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult actual = movementSession.Move(action);
            JsonElement expectedState = movement.GetProperty("state");
            expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            expectedRecords = expectedState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            expectedSearchMessages = expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expectedData[0x4e23] != sourceX || expectedData[0x4e22] != sourceY;
            if (actual.Moved != expectedMoved || actual.Message !=
                    (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 southwest third continuation action {action} differs from native data, message, allocator or complete heap.");
        }

        string returnPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-return-oracle.json.gz"));
        byte[] returnCompressed = File.ReadAllBytes(returnPath);
        if (Convert.ToHexStringLower(SHA256.HashData(returnCompressed)) != "3f955b6f17a0842439a4dcc669931c12355f0b515f05c43eec736e87d244da0c")
            throw new InvalidDataException("C2 level-seven southwest return fixture bytes changed.");
        using var returnStream = new MemoryStream(returnCompressed);
        using var returnGzip = new GZipStream(returnStream, CompressionMode.Decompress);
        using var returnDocument = JsonDocument.Parse(returnGzip);
        JsonElement returnRoot = returnDocument.RootElement;
        if (returnRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            returnRoot.GetProperty("parentFixtureSha256").GetString() != "7811745b965453e0c3de6fac6a4b7cdb267e7fc1ad687bfc12da0b6686093bde" ||
            !returnRoot.GetProperty("route").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(
                new ushort[] { 1, 1, 1, 1, 1, 1, 1, 2, 3, 3, 3, 3, 3, 3, 2, 2, 2, 3 }))
            throw new InvalidDataException("C2 level-seven southwest return fixture lineage or route changed.");

        EpisodeTwoStartSession returnSession = CreateDoorSession();
        foreach (JsonElement action in returnRoot.GetProperty("route").EnumerateArray())
            returnSession.Move(action.GetUInt16());
        JsonElement returnSource = returnRoot.GetProperty("source");
        expectedData = Convert.FromHexString(returnSource.GetProperty("dataSegment").GetString()!);
        expectedRecords = returnSource.GetProperty("allocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualSearchRecords = returnSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in returnSession.World.ObjectHandles)
            actualSearchRecords[pair.Value] = returnSession.World.MapObjects[pair.Key];
        if (!returnSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            returnSession.GeneratedFloorNextHandle != returnSource.GetProperty("nextHandle").GetUInt16() ||
            actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("Managed southwest stair source differs from the captured native state.");

        EpisodeTwoMoveResult returnMove = returnSession.Move(9);
        JsonElement returned = returnRoot.GetProperty("returned");
        expectedData = Convert.FromHexString(returned.GetProperty("dataSegment").GetString()!);
        expectedRecords = returned.GetProperty("allocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualSearchRecords = returnSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in returnSession.World.ObjectHandles)
            actualSearchRecords[pair.Value] = returnSession.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> expectedCaches = returned.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        int returnDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(offset =>
            returnSession.World.Player.Data[offset] != expectedData[offset], -1);
        bool returnRecordsMatch = actualSearchRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
            actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
        bool returnCachesMatch = returnSession.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
            returnSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (!returnMove.Moved || returnMove.Message is not null || returnDifference >= 0 ||
            returnSession.GeneratedFloorNextHandle != returned.GetProperty("nextHandle").GetUInt16() ||
            !returnRecordsMatch || !returnCachesMatch)
            throw new InvalidDataException($"C2 level-seven southwest cached return differs: moved={returnMove.Moved}, message={returnMove.Message}, data@{returnDifference:x4}, next item handle={returnSession.GeneratedFloorNextHandle:x4}/{returned.GetProperty("nextHandle").GetUInt16():x4}, records={returnRecordsMatch} ({actualSearchRecords.Count}/{expectedRecords.Count}), caches={returnCachesMatch} ({returnSession.GeneratedFloorCaches.Count}/{expectedCaches.Count}).");

        string returnFollowupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-return-followup-oracle.json.gz"));
        byte[] returnFollowupCompressed = File.ReadAllBytes(returnFollowupPath);
        if (Convert.ToHexStringLower(SHA256.HashData(returnFollowupCompressed)) != "9ad9f05a80290c8e23766e5aa4df7068b1710ff93b0115cf6b097db8adc287bd")
            throw new InvalidDataException("C2 level-seven southwest return follow-up fixture bytes changed.");
        using var returnFollowupStream = new MemoryStream(returnFollowupCompressed);
        using var returnFollowupGzip = new GZipStream(returnFollowupStream, CompressionMode.Decompress);
        using var returnFollowupDocument = JsonDocument.Parse(returnFollowupGzip);
        JsonElement returnFollowupRoot = returnFollowupDocument.RootElement;
        if (returnFollowupRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            returnFollowupRoot.GetProperty("parentFixtureSha256").GetString() != "3f955b6f17a0842439a4dcc669931c12355f0b515f05c43eec736e87d244da0c" ||
            returnFollowupRoot.GetProperty("parentResultSha256").GetString() != returnRoot.GetProperty("resultSha256").GetString() ||
            returnFollowupRoot.GetProperty("source").GetProperty("sha256").GetString() != returned.GetProperty("sha256").GetString() ||
            !returnFollowupRoot.GetProperty("cases").EnumerateArray().Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)) ||
            returnFollowupRoot.GetProperty("cases").EnumerateArray().Any(item =>
                item.GetProperty("sourceSha256").GetString() != returned.GetProperty("sha256").GetString()))
            throw new InvalidDataException("C2 southwest return follow-up fixture lineage or case count changed.");

        byte[] followupSourceData = Convert.FromHexString(returnFollowupRoot.GetProperty("source").GetProperty("dataSegment").GetString()!);
        foreach (JsonElement branch in returnFollowupRoot.GetProperty("cases").EnumerateArray())
        {
            var branchSession = CreateDoorSession();
            foreach (JsonElement action in returnRoot.GetProperty("route").EnumerateArray())
                branchSession.Move(action.GetUInt16());
            branchSession.Move(9);
            JsonElement branchState = branch.GetProperty("state");
            EpisodeTwoMoveResult branchMove = branchSession.Move(branch.GetProperty("action").GetUInt16());
            expectedData = Convert.FromHexString(branchState.GetProperty("dataSegment").GetString()!);
            expectedRecords = branchState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = branchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in branchSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
            expectedSearchMessages = branch.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            Dictionary<ushort, byte[]> branchCaches = branchState.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool branchCacheMatch = branchSession.GeneratedFloorCaches.Count == branchCaches.Count && branchCaches.All(pair =>
                branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            bool expectedBranchMoved = expectedData[0x4e23] != followupSourceData[0x4e23] || expectedData[0x4e22] != followupSourceData[0x4e22];
            int branchDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(offset =>
                branchSession.World.Player.Data[offset] != expectedData[offset], -1);
            bool branchRecordsMatch = actualSearchRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            if (branchMove.Moved != expectedBranchMoved ||
                branchMove.Message != (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                branchDifference >= 0 ||
                branchSession.GeneratedFloorNextHandle != branchState.GetProperty("nextHandle").GetUInt16() ||
                !branchRecordsMatch ||
                !branchCacheMatch)
                throw new InvalidDataException($"C2 level-six post-return action {branch.GetProperty("action").GetUInt16()} differs: moved={branchMove.Moved}/{expectedBranchMoved}, message='{branchMove.Message}'/'{string.Join("\\n", expectedSearchMessages)}', data@{branchDifference:x4}, next={branchSession.GeneratedFloorNextHandle:x4}/{branchState.GetProperty("nextHandle").GetUInt16():x4}, records={branchRecordsMatch}, caches={branchCacheMatch}.");
        }

        string secondMovementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-return-second-movement-oracle.json.gz"));
        byte[] secondMovementCompressed = File.ReadAllBytes(secondMovementPath);
        if (Convert.ToHexStringLower(SHA256.HashData(secondMovementCompressed)) != "c6f8d8236691827a5972a1806151a4075a77774546b66c21666fdb4bde2a5e64")
            throw new InvalidDataException("C2 level-seven southwest return second-movement fixture bytes changed.");
        using var secondMovementStream = new MemoryStream(secondMovementCompressed);
        using var secondMovementGzip = new GZipStream(secondMovementStream, CompressionMode.Decompress);
        using var secondMovementDocument = JsonDocument.Parse(secondMovementGzip);
        JsonElement secondMovementRoot = secondMovementDocument.RootElement;
        if (secondMovementRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            secondMovementRoot.GetProperty("parentFixtureSha256").GetString() != "9ad9f05a80290c8e23766e5aa4df7068b1710ff93b0115cf6b097db8adc287bd" ||
            secondMovementRoot.GetProperty("parentResultSha256").GetString() != returnFollowupRoot.GetProperty("resultSha256").GetString() ||
            secondMovementRoot.GetProperty("frontiers").GetArrayLength() != 5 ||
            secondMovementRoot.GetProperty("frontiers").EnumerateArray().Any(frontier => frontier.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 southwest return second-movement fixture lineage or branches changed.");

        foreach (JsonElement frontier in secondMovementRoot.GetProperty("frontiers").EnumerateArray())
        {
            ushort firstAction = frontier.GetProperty("firstAction").GetUInt16();
            var frontierSession = CreateDoorSession();
            foreach (JsonElement action in returnRoot.GetProperty("route").EnumerateArray())
                frontierSession.Move(action.GetUInt16());
            frontierSession.Move(9);
            frontierSession.Move(firstAction);
            JsonElement frontierSource = frontier.GetProperty("source");
            byte[] frontierSourceData = Convert.FromHexString(frontierSource.GetProperty("dataSegment").GetString()!);
            expectedData = frontierSourceData;
            expectedRecords = frontierSource.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualSearchRecords = frontierSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in frontierSession.World.ObjectHandles)
                actualSearchRecords[pair.Value] = frontierSession.World.MapObjects[pair.Key];
            if (frontierSource.GetProperty("sha256").GetString() !=
                    returnFollowupRoot.GetProperty("cases").EnumerateArray().Single(item =>
                        item.GetProperty("action").GetUInt16() == firstAction).GetProperty("state").GetProperty("sha256").GetString() ||
                !frontierSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                frontierSession.GeneratedFloorNextHandle != frontierSource.GetProperty("nextHandle").GetUInt16() ||
                actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"Managed level-six first-action frontier {firstAction} differs from native.");

            if (!frontier.GetProperty("cases").EnumerateArray().Select(item => item.GetProperty("action").GetUInt16())
                    .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
                throw new InvalidDataException($"C2 level-six second-action frontier {firstAction} is missing directions.");
            foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
            {
                var branchSession = CreateDoorSession();
                foreach (JsonElement action in returnRoot.GetProperty("route").EnumerateArray())
                    branchSession.Move(action.GetUInt16());
                branchSession.Move(9);
                branchSession.Move(firstAction);
                EpisodeTwoMoveResult branchMove = branchSession.Move(branch.GetProperty("action").GetUInt16());
                JsonElement branchState = branch.GetProperty("state");
                expectedData = Convert.FromHexString(branchState.GetProperty("dataSegment").GetString()!);
                expectedRecords = branchState.GetProperty("allocations").EnumerateArray().ToDictionary(
                    item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                actualSearchRecords = branchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in branchSession.World.ObjectHandles)
                    actualSearchRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
                expectedSearchMessages = branch.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
                Dictionary<ushort, byte[]> branchCaches = branchState.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
                    item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                bool branchCacheMatch = branchSession.GeneratedFloorCaches.Count == branchCaches.Count && branchCaches.All(pair =>
                    branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
                bool expectedBranchMoved = expectedData[0x4e23] != frontierSourceData[0x4e23] ||
                    expectedData[0x4e22] != frontierSourceData[0x4e22];
                if (branchMove.Moved != expectedBranchMoved ||
                    branchMove.Message != (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                    !branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                    branchSession.GeneratedFloorNextHandle != branchState.GetProperty("nextHandle").GetUInt16() ||
                    actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                    !branchCacheMatch)
                    throw new InvalidDataException($"C2 level-six post-return second action {firstAction}/{branch.GetProperty("action").GetUInt16()} differs from native.");
            }
        }

        string thirdMovementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-southwest-return-third-movement-oracle.json.gz"));
        byte[] thirdMovementCompressed = File.ReadAllBytes(thirdMovementPath);
        if (Convert.ToHexStringLower(SHA256.HashData(thirdMovementCompressed)) != "55e14e5871449c73d37477c32c7f977e5185805f4747aa68a6ea50a52d0d0a36")
            throw new InvalidDataException("C2 level-seven southwest return third-movement fixture bytes changed.");
        using var thirdMovementStream = new MemoryStream(thirdMovementCompressed);
        using var thirdMovementGzip = new GZipStream(thirdMovementStream, CompressionMode.Decompress);
        using var thirdMovementDocument = JsonDocument.Parse(thirdMovementGzip);
        JsonElement thirdMovementRoot = thirdMovementDocument.RootElement;
        if (thirdMovementRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            thirdMovementRoot.GetProperty("parentFixtureSha256").GetString() != "c6f8d8236691827a5972a1806151a4075a77774546b66c21666fdb4bde2a5e64" ||
            thirdMovementRoot.GetProperty("parentResultSha256").GetString() != secondMovementRoot.GetProperty("resultSha256").GetString() ||
            thirdMovementRoot.GetProperty("frontiers").GetArrayLength() != 27 ||
            thirdMovementRoot.GetProperty("frontiers").EnumerateArray().Any(frontier => frontier.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 southwest return third-movement fixture lineage or branches changed.");

        foreach (JsonElement frontier in thirdMovementRoot.GetProperty("frontiers").EnumerateArray())
        {
            ushort firstAction = frontier.GetProperty("firstAction").GetUInt16();
            ushort secondAction = frontier.GetProperty("secondAction").GetUInt16();
            JsonElement previousFrontier = secondMovementRoot.GetProperty("frontiers").EnumerateArray().Single(item =>
                item.GetProperty("firstAction").GetUInt16() == firstAction);
            JsonElement previousBranch = previousFrontier.GetProperty("cases").EnumerateArray().Single(item =>
                item.GetProperty("action").GetUInt16() == secondAction);
            JsonElement frontierSource = frontier.GetProperty("source");
            if (frontierSource.GetProperty("sha256").GetString() != previousBranch.GetProperty("state").GetProperty("sha256").GetString() ||
                frontier.GetProperty("cases").EnumerateArray().Any(item =>
                    item.GetProperty("sourceSha256").GetString() != frontierSource.GetProperty("sha256").GetString()) ||
                !frontier.GetProperty("cases").EnumerateArray().Select(item => item.GetProperty("action").GetUInt16())
                    .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
                throw new InvalidDataException($"C2 level-six third-action frontier {firstAction}/{secondAction} has invalid native lineage or directions.");

            byte[] frontierSourceData = Convert.FromHexString(frontierSource.GetProperty("dataSegment").GetString()!);
            var sourceSession = CreateDoorSession();
            foreach (JsonElement action in returnRoot.GetProperty("route").EnumerateArray())
                sourceSession.Move(action.GetUInt16());
            sourceSession.Move(9);
            sourceSession.Move(firstAction);
            sourceSession.Move(secondAction);
            if (!sourceSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(frontierSourceData.AsSpan(0, 0x6000)) ||
                sourceSession.GeneratedFloorNextHandle != frontierSource.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"Managed level-six second-action source {firstAction}/{secondAction} differs from native.");

            foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
            {
                var branchSession = CreateDoorSession();
                foreach (JsonElement action in returnRoot.GetProperty("route").EnumerateArray())
                    branchSession.Move(action.GetUInt16());
                branchSession.Move(9);
                branchSession.Move(firstAction);
                branchSession.Move(secondAction);
                EpisodeTwoMoveResult branchMove = branchSession.Move(branch.GetProperty("action").GetUInt16());
                JsonElement branchState = branch.GetProperty("state");
                expectedData = Convert.FromHexString(branchState.GetProperty("dataSegment").GetString()!);
                expectedRecords = branchState.GetProperty("allocations").EnumerateArray().ToDictionary(
                    item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                actualSearchRecords = branchSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in branchSession.World.ObjectHandles)
                    actualSearchRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
                expectedSearchMessages = branch.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
                Dictionary<ushort, byte[]> branchCaches = branchState.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
                    item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                bool branchCacheMatch = branchSession.GeneratedFloorCaches.Count == branchCaches.Count && branchCaches.All(pair =>
                    branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
                bool expectedBranchMoved = expectedData[0x4e23] != frontierSourceData[0x4e23] ||
                    expectedData[0x4e22] != frontierSourceData[0x4e22];
                if (branchMove.Moved != expectedBranchMoved ||
                    branchMove.Message != (expectedSearchMessages.Length == 0 ? null : string.Join("\n", expectedSearchMessages)) ||
                    !branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                    branchSession.GeneratedFloorNextHandle != branchState.GetProperty("nextHandle").GetUInt16() ||
                    actualSearchRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !actualSearchRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                    !branchCacheMatch)
                    throw new InvalidDataException($"C2 level-six post-return third action {firstAction}/{secondAction}/{branch.GetProperty("action").GetUInt16()} differs from native.");
            }
        }

        ReplayLevelSevenSouthwestReturnFourthMovement(image, CreateDoorSession, returnRoot.GetProperty("route"), thirdMovementRoot);
        ReplayLevelSixSouthwestReturnStairReentry(image, CreateDoorSession, returnRoot.GetProperty("route"), thirdMovementRoot);
        Console.WriteLine("PASS C2 level-seven southwest movement and return: native route, Search, four movement frontiers, cached stair return, eight post-return actions, 40 second-action, 216 third-action and 1216 fourth-action branches, then exact stair re-entry match data, messages, allocator, caches and complete heap.");
    }

    static void ReplayLevelSixSouthwestReturnStairReentry(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement returnThirdRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-return-stair-reentry-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "4e98cfb2d297832c60f5c85876a93d133832ce1f43b9a856470de0bea121ca00")
            throw new InvalidDataException("C2 level-six southwest-return stair fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement, state = root.GetProperty("state");
        JsonElement frontier = returnThirdRoot.GetProperty("frontiers").EnumerateArray().Single(item =>
            item.GetProperty("firstAction").GetUInt16() == 1 && item.GetProperty("secondAction").GetUInt16() == 3);
        JsonElement branch = frontier.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 6);
        if (root.GetProperty("sourceFixtureSha256").GetString() != "55e14e5871449c73d37477c32c7f977e5185805f4747aa68a6ea50a52d0d0a36" ||
            root.GetProperty("sourceResultSha256").GetString() != returnThirdRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("sourceStateSha256").GetString() != branch.GetProperty("state").GetProperty("sha256").GetString() ||
            root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 1, 3, 6 }) is false ||
            root.GetProperty("action").GetUInt16() != 10 ||
            root.GetProperty("resultSha256").GetString() != "e7948115c75a93be5df03777f3a4402718975d40143ed3ed3f41fe1a45b6b63e" ||
            root.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 6 ||
            root.GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 1 ||
            root.GetProperty("statusCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 level-six southwest-return stair fixture lineage or native trace changed.");

        EpisodeTwoStartSession session = createDoorSession();
        foreach (JsonElement action in returnRoute.EnumerateArray()) session.Move(action.GetUInt16());
        session.Move(9); session.Move(1); session.Move(3); session.Move(6);
        EpisodeTwoMoveResult actual = session.Move(10);
        byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (!actual.Moved || actual.Message is not null || ItemStore.Word(session.World.Player.Data, 0x0096) != 7 ||
            session.World.Player.Data[0x4e23] != expected[0x4e23] || session.World.Player.Data[0x4e22] != expected[0x4e22] ||
            !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
            throw new InvalidDataException("C2 level-six southwest-return stair re-entry differs from native data, allocator, caches or complete heap.");
        Console.WriteLine("PASS C2 level-six southwest-return stair re-entry: native action10 restores the exact cached level-seven floor and matches gameplay data, allocator, caches and complete heap.");

        string movementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-movement-oracle.json.gz"));
        byte[] movementBytes = File.ReadAllBytes(movementPath);
        if (Convert.ToHexStringLower(SHA256.HashData(movementBytes)) != "98ce80b8db897160e66afd54779ff76db21ffab893c601ea72b2a3d57dc85676")
            throw new InvalidDataException("C2 level-seven stair re-entry movement fixture bytes changed.");
        using var movementStream = new MemoryStream(movementBytes);
        using var movementGzip = new GZipStream(movementStream, CompressionMode.Decompress);
        using var movementDocument = JsonDocument.Parse(movementGzip);
        JsonElement movementRoot = movementDocument.RootElement;
        JsonElement[] movementCases = movementRoot.GetProperty("cases").EnumerateArray().ToArray();
        if (movementRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            movementRoot.GetProperty("parentFixtureSha256").GetString() != "4e98cfb2d297832c60f5c85876a93d133832ce1f43b9a856470de0bea121ca00" ||
            movementRoot.GetProperty("parentResultSha256").GetString() != root.GetProperty("resultSha256").GetString() ||
            movementRoot.GetProperty("sourceStateSha256").GetString() != state.GetProperty("sha256").GetString() ||
            movementRoot.GetProperty("resultSha256").GetString() != "22756eaffb5d4c846ab4aac54346955c565de06fad395aac38b64d7cb19fd95b" ||
            movementCases.Length != 8 || !movementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven stair re-entry movement fixture lineage or directions changed.");
        foreach (JsonElement movement in movementCases)
        {
            EpisodeTwoStartSession movementSession = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) movementSession.Move(routeAction.GetUInt16());
            movementSession.Move(9); movementSession.Move(1); movementSession.Move(3); movementSession.Move(6); movementSession.Move(10);
            byte[] expectedMoveData = Convert.FromHexString(movement.GetProperty("state").GetProperty("dataSegment").GetString()!);
            byte sourceX = movementSession.World.Player.Data[0x4e23], sourceY = movementSession.World.Player.Data[0x4e22];
            EpisodeTwoMoveResult move = movementSession.Move(movement.GetProperty("action").GetUInt16());
            JsonElement moveState = movement.GetProperty("state");
            expectedRecords = moveState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles) actualRecords[pair.Value] = movementSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> moveCaches = moveState.GetProperty("globalAllocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool moveCachesMatch = movementSession.GeneratedFloorCaches.Count == moveCaches.Count && moveCaches.All(pair =>
                movementSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string moveMessage = string.Join("\n", movement.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool expectedMoved = expectedMoveData[0x4e23] != sourceX || expectedMoveData[0x4e22] != sourceY;
            if (movement.GetProperty("sourceSha256").GetString() != state.GetProperty("sha256").GetString() ||
                move.Moved != expectedMoved || move.Message != (moveMessage.Length == 0 ? null : moveMessage) ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                movementSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !moveCachesMatch)
                throw new InvalidDataException($"C2 level-seven stair re-entry movement action {movement.GetProperty("action").GetUInt16()} differs from native state.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry movement: all eight native directions match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySecondMovement(image, createDoorSession, returnRoute, movementRoot);
    }

    static void ReplayLevelSevenReturnReentrySecondMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement movementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-second-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "d134086c88f8f7b717407246a510ef8c9576edf19d7620e0571401789fb261d2")
            throw new InvalidDataException("C2 level-seven stair re-entry second-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "98ce80b8db897160e66afd54779ff76db21ffab893c601ea72b2a3d57dc85676" ||
            root.GetProperty("parentResultSha256").GetString() != movementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "836e6e638d86b2ba21d3b0df9991acc250f4c44851e5d48dd7491021f74f8dd1" ||
            frontiers.Length != 8 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-seven stair re-entry second-movement fixture lineage or dimensions changed.");
        foreach (JsonElement frontier in frontiers)
        {
            ushort first = frontier.GetProperty("firstAction").GetUInt16();
            JsonElement parentCase = movementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == first);
            JsonElement source = frontier.GetProperty("source");
            if (source.GetProperty("sha256").GetString() != parentCase.GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-seven stair re-entry second frontier {first} differs from its first-action result.");
            foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
            {
                ushort action = branch.GetProperty("action").GetUInt16();
                if (branch.GetProperty("sourceSha256").GetString() != source.GetProperty("sha256").GetString())
                    throw new InvalidDataException($"C2 level-seven stair re-entry second action {first}/{action} has a mismatched source.");
                EpisodeTwoStartSession session = createDoorSession();
                foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
                session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10); session.Move(first);
                byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
                JsonElement state = branch.GetProperty("state");
                byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
                EpisodeTwoMoveResult actual = session.Move(action);
                Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
                Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                    session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
                string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
                bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
                if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                    session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                    actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                    throw new InvalidDataException($"C2 level-seven stair re-entry second action {first}/{action} differs from native data, message, allocator, caches or complete heap.");
            }
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry second movement: all 64 native branches match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentryThirdMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentryThirdMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement secondMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-third-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "a4f79ca0c3d4493752d949e10c1c44885cd58070af0ee465e5decb23a4fe1481")
            throw new InvalidDataException("C2 level-seven stair re-entry third-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "d134086c88f8f7b717407246a510ef8c9576edf19d7620e0571401789fb261d2" ||
            root.GetProperty("parentResultSha256").GetString() != secondMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "69af58703f50f0bb3f44ec069c5d4e81fa9ea5c010b9b1e3885df5f59d785bb8" ||
            frontiers.Length != 64 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-seven stair re-entry third-movement fixture lineage or dimensions changed.");
        foreach (JsonElement frontier in frontiers)
        {
            ushort first = frontier.GetProperty("firstAction").GetUInt16(), second = frontier.GetProperty("secondAction").GetUInt16();
            JsonElement previousFrontier = secondMovementRoot.GetProperty("frontiers").EnumerateArray().Single(item =>
                item.GetProperty("firstAction").GetUInt16() == first);
            JsonElement previousCase = previousFrontier.GetProperty("cases").EnumerateArray().Single(item =>
                item.GetProperty("action").GetUInt16() == second);
            JsonElement source = frontier.GetProperty("source");
            if (source.GetProperty("sha256").GetString() != previousCase.GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-seven stair re-entry third frontier {first}/{second} differs from its second-action result.");
            foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
            {
                ushort action = branch.GetProperty("action").GetUInt16();
                if (branch.GetProperty("sourceSha256").GetString() != source.GetProperty("sha256").GetString())
                    throw new InvalidDataException($"C2 level-seven stair re-entry third action {first}/{second}/{action} has a mismatched source.");
                EpisodeTwoStartSession session = createDoorSession();
                foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
                session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
                session.Move(first); session.Move(second);
                byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
                JsonElement state = branch.GetProperty("state");
                byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
                EpisodeTwoMoveResult actual = session.Move(action);
                Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
                Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                    session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
                string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
                bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
                if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                    session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                    actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                    throw new InvalidDataException($"C2 level-seven stair re-entry third action {first}/{second}/{action} differs from native data, message, allocator, caches or complete heap.");
            }
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry third movement: all 512 native branches match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentryFourthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentryFourthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement thirdMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-fourth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "018f306c18a11514a34b2d25788cb6bbb08166dd430005fd87e7936272cf5bda")
            throw new InvalidDataException("C2 level-seven stair re-entry fourth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] frontiers = root.GetProperty("frontiers").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "a4f79ca0c3d4493752d949e10c1c44885cd58070af0ee465e5decb23a4fe1481" ||
            root.GetProperty("parentResultSha256").GetString() != thirdMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "224ece3482d59c6bb4760fa0d2f2f216f22d439a59c930e7949f2f8fa81da8a6" ||
            frontiers.Length != 459 || frontiers.Any(item => item.GetProperty("cases").GetArrayLength() != 8))
            throw new InvalidDataException("C2 level-seven stair re-entry fourth-movement fixture lineage or dimensions changed.");
        var parentCases = thirdMovementRoot.GetProperty("frontiers").EnumerateArray().SelectMany(frontier =>
            frontier.GetProperty("cases").EnumerateArray().Select(item =>
                (Key: (frontier.GetProperty("firstAction").GetUInt16(), frontier.GetProperty("secondAction").GetUInt16(),
                    item.GetProperty("action").GetUInt16()), Case: item))).ToDictionary(item => item.Key);
        foreach (JsonElement frontier in frontiers)
        {
            ushort first = frontier.GetProperty("firstAction").GetUInt16();
            ushort second = frontier.GetProperty("secondAction").GetUInt16();
            ushort third = frontier.GetProperty("thirdAction").GetUInt16();
            JsonElement parent = parentCases[(first, second, third)].Case;
            JsonElement source = frontier.GetProperty("source");
            if (source.GetProperty("sha256").GetString() != parent.GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-seven stair re-entry fourth frontier {first}/{second}/{third} differs from its third-action result.");
            foreach (JsonElement branch in frontier.GetProperty("cases").EnumerateArray())
            {
                ushort action = branch.GetProperty("action").GetUInt16();
                if (branch.GetProperty("sourceSha256").GetString() != source.GetProperty("sha256").GetString())
                    throw new InvalidDataException($"C2 level-seven stair re-entry fourth action {first}/{second}/{third}/{action} has a mismatched source.");
                EpisodeTwoStartSession session = createDoorSession();
                foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
                session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
                session.Move(first); session.Move(second); session.Move(third);
                byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
                JsonElement state = branch.GetProperty("state");
                byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
                EpisodeTwoMoveResult actual = session.Move(action);
                Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
                Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                    session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
                string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
                bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
                if (actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                    session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                    actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                        !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                    throw new InvalidDataException($"C2 level-seven stair re-entry fourth action {first}/{second}/{third}/{action} differs from native data, message, allocator, caches or complete heap.");
            }
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry fourth movement: all 3672 native branches match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthFifthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthFifthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement fourthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-fifth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "b119c567899fd2465d5c4eea301c8e85fe53e2a1b3b589811352789eafd315ab")
            throw new InvalidDataException("C2 level-seven stair re-entry south fifth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        JsonElement parentFrontier = fourthMovementRoot.GetProperty("frontiers").EnumerateArray().Single(item =>
            item.GetProperty("firstAction").GetUInt16() == 5 && item.GetProperty("secondAction").GetUInt16() == 5 &&
            item.GetProperty("thirdAction").GetUInt16() == 5);
        JsonElement parentCase = parentFrontier.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 5);
        JsonElement source = parentCase.GetProperty("state");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "018f306c18a11514a34b2d25788cb6bbb08166dd430005fd87e7936272cf5bda" ||
            root.GetProperty("parentResultSha256").GetString() != fourthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "964ad573258fa5632daf3c8323974063f9616e462f9a1768abc43a11e22758f7" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south fifth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            session.Move(5); session.Move(5); session.Move(5); session.Move(5);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south fifth-action source differs from its exact fourth-action state.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south fifth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south fifth movement: all eight native branches after four south moves match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthSixthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthSixthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement fifthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-sixth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "e26584e93c0542f65a902d5ae76828c5f0405af849f50573330d601f6660830f")
            throw new InvalidDataException("C2 level-seven south sixth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = fifthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 5);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "b119c567899fd2465d5c4eea301c8e85fe53e2a1b3b589811352789eafd315ab" ||
            root.GetProperty("parentResultSha256").GetString() != fifthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "d56cec875762c61497dff44179f3457e2abf4747af45dd4b24783ba337744d3b" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south sixth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            session.Move(5); session.Move(5); session.Move(5); session.Move(5); session.Move(5);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south sixth-action source differs from its exact fifth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south sixth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south sixth movement: all eight native branches after prefix [5,5,5,5,5] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthSeventhMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthSeventhMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-seventh-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "4923140a84255a98ad0293d9454e694a2d1d787ba979ae08577851b4ffd8f76a")
            throw new InvalidDataException("C2 level-seven south seventh-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 5);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "e26584e93c0542f65a902d5ae76828c5f0405af849f50573330d601f6660830f" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "34fe56107ad3b43a3783537a83fb96a46e3c989ab9dd3e05dc95d9256cc6a815" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south seventh-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 6; step++) session.Move(5);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south seventh-action source differs from its exact sixth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south seventh action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south seventh movement: all eight native branches after prefix [5,5,5,5,5,5] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthEighthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthEighthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-eighth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "a5a405658920cc1415bb6767642b4a3a2d1e99bd913162a8003d76b0acdfc4e8")
            throw new InvalidDataException("C2 level-seven south eighth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 5);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "4923140a84255a98ad0293d9454e694a2d1d787ba979ae08577851b4ffd8f76a" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "e6f4dc6203a1ef9710dd0e825fbc597cc0d68e7315835fe0c6f9df7d198580d4" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south eighth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 7; step++) session.Move(5);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south eighth-action source differs from its exact seventh-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south eighth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south eighth movement: all eight native branches after prefix [5,5,5,5,5,5,5] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthNinthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthNinthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-ninth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "9796587ac38c928d24479e44dd338f6162208ba98a4b732da5dd2c582ae1bd82")
            throw new InvalidDataException("C2 level-seven south ninth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 5);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "a5a405658920cc1415bb6767642b4a3a2d1e99bd913162a8003d76b0acdfc4e8" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "e72303d07232e5fb15a4f6b9f287656a2a3581439859a15e4760f0e932205214" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south ninth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 8; step++) session.Move(5);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south ninth-action source differs from its exact eighth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south ninth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south ninth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthTenthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthTenthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-tenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "67f89f8bd03d99ed012d3cb4f99f5c1307325f0756d1e244f8ede78e4b821867")
            throw new InvalidDataException("C2 level-seven south tenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 5);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "9796587ac38c928d24479e44dd338f6162208ba98a4b732da5dd2c582ae1bd82" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "d5018858cd741e05b1b738d6f7a5669518c4357b21f37123468b8a520f449d74" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south tenth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south tenth-action source differs from its exact ninth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south tenth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south tenth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnReentrySouthEleventhMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnReentrySouthEleventhMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-eleventh-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "ededee66f4650e5ec95868d207147695661b0592906ddd818aa7eb70a8835c63")
            throw new InvalidDataException("C2 level-seven south eleventh-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 7);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "67f89f8bd03d99ed012d3cb4f99f5c1307325f0756d1e244f8ede78e4b821867" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "9e104601f3cce69f0f66539e3aec206c173c3ec0195ac3f84fbd180ca7c6213c" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south eleventh-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south eleventh-action source differs from its exact tenth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south eleventh action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south eleventh movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnActionSevenTwelfthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnActionSevenTwelfthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-twelfth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "3fb9c49a7113435f067b03f2288db67ef26a9dcd9daa9d3cc8efa81963bbad93")
            throw new InvalidDataException("C2 level-seven south twelfth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 7);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "ededee66f4650e5ec95868d207147695661b0592906ddd818aa7eb70a8835c63" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "c9e3a94569e8beaeadfbd725f8a1e7f90d009f0fa297bdf4335b160db884e534" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south twelfth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7); session.Move(7);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south twelfth-action source differs from its exact eleventh-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south twelfth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south twelfth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7,7] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnActionSevenThirteenthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnActionSevenThirteenthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-thirteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "14111e53aee46374a28ac83ea1654b818b32d34c9a408a69764bc24d717060b3")
            throw new InvalidDataException("C2 level-seven south thirteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 7);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "3fb9c49a7113435f067b03f2288db67ef26a9dcd9daa9d3cc8efa81963bbad93" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "a879217a0b2e41c5e7fd17d645ac9b27fee4c4abe2115d92f6a50231a3c78589" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 7 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south thirteenth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7); session.Move(7); session.Move(7);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south thirteenth-action source differs from its exact twelfth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south thirteenth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south thirteenth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7,7,7] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnActionSevenFourteenthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnActionSevenFourteenthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-fourteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "3ea692702b2d521e759e6fc70907d3b1d7eaf6736a37337f00a72f07c9793488")
            throw new InvalidDataException("C2 level-seven south fourteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 7);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "14111e53aee46374a28ac83ea1654b818b32d34c9a408a69764bc24d717060b3" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "431cf8ee4d7387822caf72dd5cbffbe0c00b5e41a09f387c7685c6fe52cec419" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 7, 7 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south fourteenth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7); session.Move(7); session.Move(7); session.Move(7);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south fourteenth-action source differs from its exact thirteenth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south fourteenth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south fourteenth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7,7,7,7] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnActionSevenFifteenthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnActionSevenFifteenthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-fifteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "df611a4d9a1963b6a2a919a227945ee602c40914eed6dce8e06df345c19dcf3c")
            throw new InvalidDataException("C2 level-seven south fifteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 7);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "3ea692702b2d521e759e6fc70907d3b1d7eaf6736a37337f00a72f07c9793488" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "f2b6c8dcecfed7c5184fb603ef869ef2c19bd46225324d68464b1fce0b5255d4" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 7, 7, 7 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south fifteenth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7); session.Move(7); session.Move(7); session.Move(7); session.Move(7);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south fifteenth-action source differs from its exact fourteenth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south fifteenth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south fifteenth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7,7,7,7,7] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnActionEightSixteenthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnActionEightSixteenthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-sixteenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "0be773dc57c55f4ef70061b23f8de3f4df1efab4f3b6e39e6e06ad79f2b75a35")
            throw new InvalidDataException("C2 level-seven south sixteenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 8);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "df611a4d9a1963b6a2a919a227945ee602c40914eed6dce8e06df345c19dcf3c" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "961bcdc461608080346a3b4c6d4d0c3237cc25fde3c56b63428eea5aafa79257" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 7, 7, 7, 8 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south sixteenth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7); session.Move(7); session.Move(7); session.Move(7); session.Move(7); session.Move(8);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south sixteenth-action source differs from its exact fifteenth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south sixteenth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south sixteenth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7,7,7,7,7,8] match gameplay data, messages, allocator, caches and complete heap.");
        ReplayLevelSevenReturnActionEightSeventeenthMovement(image, createDoorSession, returnRoute, root);
    }

    static void ReplayLevelSevenReturnActionEightSeventeenthMovement(NeImage image, Func<EpisodeTwoStartSession> createDoorSession,
        JsonElement returnRoute, JsonElement sixthMovementRoot)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-return-reentry-south-seventeenth-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "b2d1d6bdede0c10c1e4898416c73138b8c7881cee1539763af0caa9c5befee31")
            throw new InvalidDataException("C2 level-seven south seventeenth-movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement parentCase = sixthMovementRoot.GetProperty("cases").EnumerateArray().Single(item => item.GetProperty("action").GetUInt16() == 8);
        JsonElement source = parentCase.GetProperty("state");
        JsonElement[] cases = root.GetProperty("cases").EnumerateArray().ToArray();
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != "0be773dc57c55f4ef70061b23f8de3f4df1efab4f3b6e39e6e06ad79f2b75a35" ||
            root.GetProperty("parentResultSha256").GetString() != sixthMovementRoot.GetProperty("resultSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "cc295ac8305540684555a27d332fa7301ad616617347c9d1005f7ab6ef17165c" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            !root.GetProperty("prefix").EnumerateArray().Select(item => item.GetUInt16()).SequenceEqual(new ushort[] { 5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 7, 7, 7, 8, 8 }) ||
            cases.Length != 8 || !cases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(item => (ushort)item)))
            throw new InvalidDataException("C2 level-seven south seventeenth-movement fixture lineage or directions changed.");
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        foreach (JsonElement branch in cases)
        {
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession session = createDoorSession();
            foreach (JsonElement routeAction in returnRoute.EnumerateArray()) session.Move(routeAction.GetUInt16());
            session.Move(9); session.Move(1); session.Move(3); session.Move(6); session.Move(10);
            for (int step = 0; step < 9; step++) session.Move(5);
            session.Move(7); session.Move(7); session.Move(7); session.Move(7); session.Move(7); session.Move(8); session.Move(8);
            Dictionary<ushort, byte[]> actualSourceRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualSourceRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sourceData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != source.GetProperty("nextHandle").GetUInt16() ||
                actualSourceRecords.Count != sourceRecords.Count || sourceRecords.Any(pair =>
                    !actualSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-seven south seventeenth-action source differs from its exact sixteenth-action parent.");
            byte sourceX = session.World.Player.Data[0x4e23], sourceY = session.World.Player.Data[0x4e22];
            JsonElement state = branch.GetProperty("state");
            byte[] expected = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            EpisodeTwoMoveResult actual = session.Move(action);
            Dictionary<ushort, byte[]> expectedRecords = state.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = state.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            string message = string.Join("\n", branch.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            bool moved = expected[0x4e23] != sourceX || expected[0x4e22] != sourceY;
            if (branch.GetProperty("sourceSha256").GetString() != root.GetProperty("sourceStateSha256").GetString() ||
                actual.Moved != moved || actual.Message != (message.Length == 0 ? null : message) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) || !cachesMatch)
                throw new InvalidDataException($"C2 level-seven south seventeenth action {action} differs from native data, message, allocator, caches or complete heap.");
        }
        Console.WriteLine("PASS C2 level-seven stair re-entry south seventeenth movement: all eight native branches after prefix [5,5,5,5,5,5,5,5,5,7,7,7,7,7,8,8] match gameplay data, messages, allocator, caches and complete heap.");
    }

    static void ReplayLevelSixFreshSearch(NeImage image, JsonElement transition, RecoveredEpisodeTwoStartWorld sourceWorld,
        Dictionary<ushort, byte[]> caches, DateTime clock)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-search-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != "eb35d13bc1919b1028c36dfa0d61bfc0cb24e0793f1dd1c7297f45e31c54230c")
            throw new InvalidDataException("C2 level-six Search fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        JsonElement sourceState = transition.GetProperty("level6FreshEntry").GetProperty("state");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceFixtureSha256").GetString() != "0d6e27ef49db2a00887da392de692874cbeb8c648cc4c936494716855ca83d3f" ||
            root.GetProperty("sourceStateSha256").GetString() != sourceState.GetProperty("sha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "dad2f0bdcc3534fa517cea6b40063b150b7718aabc04197aa995b738916556da" ||
            root.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 348 ||
            root.GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 55 ||
            !root.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                .SequenceEqual(["You hear somebody screaming for help!"]))
            throw new InvalidDataException("C2 level-six native Search trace changed.");
        JsonElement nativeFollowups = root.GetProperty("followups");
        string[] followupHashes = ["eec74fe4ccecaa62b2b967782002c27683af33faf763f16d17fe1991e747bc14",
            "346f74132a4a229dc19a2181d659ccd20fb90b41f21de051938fec67a4e199b6",
            "716c72cfe01c2a01b967883adbf4371db2872c27d68655bf7cdf1de1761249e8",
            "bc95753db957052bfa1a8aa6a46bb55d29076bc1d0392a80e1c07d6335b1cb6a",
            "19f0cb97b2f8e64dfbd3ddb3a0cf3c0d2be3e47bc511fa9a7ccd63e6b3cf3a5e",
            "42dac3fd9c5abe84cd7e31b1c819291b7cbd8fe3b70636e938f797dca09722f6",
            "fe9333082ee4db124ff7bc10bfd530b69425f516e152489d2802679ea7c643f0",
            "8030867882bfafa0521073fcc73e1317adcc8240986607599f208d8913a2b90b",
            "1968873c35a30ba1cf8b5f95d1451348fd2afb39b119fb54dfdb77c9af2c0c7f",
            "eb4a544a4f00db206dc409d7d5f12e3f246ae68640c336fcb7fed405708f3ead"];
        int[] followupRandomCounts = [28, 43, 46, 54, 56, 51, 50, 45, 38, 51];
        if (nativeFollowups.GetArrayLength() != followupHashes.Length)
            throw new InvalidDataException("C2 level-six native Search follow-up count changed.");
        for (int index = 0; index < followupHashes.Length; index++)
        {
            JsonElement followup = nativeFollowups[index];
            string[] messages = followup.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            string[] expectedMessages = index == 9 ? ["You hear screams echoing through the halls!"] : [];
            if (followup.GetProperty("result").GetProperty("sha256").GetString() != followupHashes[index] ||
                followup.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 348 ||
                followup.GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != followupRandomCounts[index] ||
                !messages.SequenceEqual(expectedMessages))
                throw new InvalidDataException($"C2 level-six native Search follow-up {index + 1} changed.");
        }
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-six Search {property.Name} instructions changed.");
        }
        JsonElement month = root.GetProperty("monthRegeneration");
        RecoveredEpisodeTwoStartWorld monthWorld = EpisodeTwoFloorPickupSelfTest.RestoreWorld(month.GetProperty("before"));
        var monthItems = new ItemStore(monthWorld, image);
        EpisodeTwoStartSession.AdvanceMonthlyCreatureHealth(monthWorld.Player.Data, monthItems);
        byte[] monthData = Convert.FromHexString(month.GetProperty("after").GetProperty("dataSegment").GetString()!);
        if (!monthWorld.Player.Data.AsSpan(0, 0x6000).SequenceEqual(monthData.AsSpan(0, 0x6000)))
            throw new InvalidDataException("C2 native monthly creature regeneration changed player data unexpectedly.");
        Dictionary<ushort, byte[]> monthExpectedRecords = month.GetProperty("after").GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        ushort monthRosterHandle = ItemStore.Word(monthWorld.Player.Data, 0x4FD2);
        byte[] monthRoster = monthItems.Record(monthRosterHandle);
        ushort monthActorCount = ItemStore.Word(monthRoster, 0);
        if (monthActorCount > ItemStore.Word(monthRoster, 2) || monthRoster.Length < 4 + monthActorCount * 2)
            throw new InvalidDataException("C2 monthly regeneration fixture has an invalid actor roster.");
        ushort woundedHandle = month.GetProperty("actorHandle").GetUInt16();
        for (int actorIndex = 0; actorIndex < monthActorCount; actorIndex++)
        {
            ushort actorHandle = ItemStore.Word(monthRoster, 4 + actorIndex * 2);
            if (!monthExpectedRecords.TryGetValue(actorHandle, out byte[]? expectedActor) ||
                !monthItems.Record(actorHandle).AsSpan().SequenceEqual(expectedActor))
                throw new InvalidDataException($"C2 native monthly creature regeneration differs for actor {actorHandle:x4}.");
        }
        byte[] woundedActor = monthItems.Record(woundedHandle);
        if (ItemStore.Word(woundedActor, 2) != month.GetProperty("maximumHealth").GetUInt16() ||
            ItemStore.Word(woundedActor, 2) != month.GetProperty("beforeHealth").GetUInt16() + 1)
            throw new InvalidDataException("C2 native monthly creature regeneration did not restore one health point.");

        RecoveredEpisodeTwoStartWorld attemptWorld = sourceWorld with
        {
            Player = sourceWorld.Player with
            {
                Data = sourceWorld.Player.Data.ToArray(),
                Items = sourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
            },
            MapObjects = sourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            ObjectHandles = sourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
        };
        var session = new EpisodeTwoStartSession(image, attemptWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, readLocalClock: () => clock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
        _ = session.Move(10);
        byte[] expectedEntry = Convert.FromHexString(sourceState.GetProperty("dataSegment").GetString()!);
        int entryDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            session.World.Player.Data[index] != expectedEntry[index], -1);
        if (entryDifference >= 0)
            throw new InvalidDataException($"C2 level-six Search started from a different stair-arrival state at {entryDifference:x4}: {session.World.Player.Data[entryDifference]:x2}/{expectedEntry[entryDifference]:x2}.");
        void RequireSearchMatch(EpisodeTwoMoveResult search, JsonElement expectedState, string? expectedMessage)
        {
            byte[] expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six Search map-object heap copy differs.");
            int dataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
                session.World.Player.Data[index] != expectedData[index], -1);
            ushort? recordDifference = expectedRecords.Keys.Concat(actualRecords.Keys).Distinct().Where(handle =>
                !expectedRecords.TryGetValue(handle, out byte[]? expected) || !actualRecords.TryGetValue(handle, out byte[]? actual) ||
                !actual.AsSpan().SequenceEqual(expected)).Select(handle => (ushort?)handle).FirstOrDefault();
            if (!search.Moved || search.Message != expectedMessage || dataDifference >= 0 ||
                session.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || recordDifference is not null)
                throw new InvalidDataException($"C2 level-six Search differs from native: message {search.Message ?? "<none>"}, data {dataDifference:x4}, handle {recordDifference}, allocator {session.GeneratedFloorNextHandle:x4}/{expectedState.GetProperty("nextHandle").GetUInt16():x4}.");
        }

        RequireSearchMatch(session.Move(42), root.GetProperty("result"), "You hear somebody screaming for help!");
        for (int index = 0; index < nativeFollowups.GetArrayLength(); index++)
            RequireSearchMatch(session.Move(42), nativeFollowups[index].GetProperty("result"),
                index == 9 ? "You hear screams echoing through the halls!" : null);
        byte[] after = session.World.Player.Data.ToArray();
        Dictionary<ushort, byte[]> afterRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        try
        {
            _ = session.Move(42);
            throw new InvalidDataException("C2 level-six Search admitted a twelfth uncaptured search.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains("ten captured follow-up Searches", StringComparison.Ordinal)) { }
        if (!session.World.Player.Data.AsSpan().SequenceEqual(after) || afterRecords.Any(pair =>
                !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 refused twelfth level-six Search mutated gameplay state.");
    }


    static void ReplayLevelSevenGeneratedBuilder(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "4d8240ffd6720fbd5ffae3566fafb314b420c6eb014b9b7bd0011c0ac930c87c")
            throw new InvalidDataException("C2 level-seven transition fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, input = root.GetProperty("level7").GetProperty("generationStages").GetProperty("input");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException("C2 level-seven fixture targets another executable or native result.");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-seven builder input has an unresolved map object at {index}.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        byte[] nativeFinalData = Convert.FromHexString(root.GetProperty("level7").GetProperty("state")
            .GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld actualWorld = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items,
            ItemStore.Read32(nativeFinalData, 0x4f64));
        JsonElement expected = root.GetProperty("level7").GetProperty("generationStages").GetProperty("output");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in actualWorld.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, actualWorld.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(actualWorld.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-seven map-object heap copy differs from its world record.");
        if (!actualWorld.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            ItemStore.Read32(actualWorld.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            items.NextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-seven generated constructor differs from native data, RNG, allocator or complete heap.");
    }

    static void ReplayLevelNineGeneratedBuilder(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "4d8240ffd6720fbd5ffae3566fafb314b420c6eb014b9b7bd0011c0ac930c87c")
            throw new InvalidDataException("C2 level-nine transition fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, stages = root.GetProperty("level9Descent").GetProperty("generationStages");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "4a2e92da9e17f31cfc80eeea76b27fba45c009dec912d09a2e60e51c3cab7f49")
            throw new InvalidDataException("C2 level-nine constructor fixture targets another executable or native result.");
        JsonElement input = stages.GetProperty("input"), output = stages.GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        uint seed = ItemStore.Read32(Convert.FromHexString(output.GetProperty("dataSegment").GetString()!), 0x4f48 + 9 * 4);
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in generated.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record)) actualRecords.Add(pair.Value, generated.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(generated.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-nine map-object heap copy differs from its world record.");
        if (!generated.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != output.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-nine generated constructor differs from native map, RNG, allocator or complete heap.");
    }

    static void ReplayLevelNineCacheSaveBoundary(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement descent = oracle.RootElement.GetProperty("level9Descent");
        JsonElement savedInput = descent.GetProperty("cacheSaveInput");
        JsonElement source = descent.GetProperty("source");
        byte[] data = Convert.FromHexString(savedInput.GetProperty("dataSegment").GetString()!);
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = savedInput.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> sourceRecords = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        int adjacentCell = 0x0cf2 + (1 * 64 + 23) * 3;
        byte staleIndex = sourceData[adjacentCell + 2];
        ushort staleObject = ItemStore.Word(sourceData, 0x4a66 + staleIndex * 2);
        ushort staleActor = ItemStore.Word(sourceRecords[staleObject], 0);
        ushort oldActorList = ItemStore.Word(sourceData, 0x4fd2), newActorList = ItemStore.Word(data, 0x4fd2);
        if (staleIndex != 25 || staleActor != 0x63ce || sourceRecords[staleActor][1] != 115 ||
            data[adjacentCell + 2] != 0 || ItemStore.Word(data, 0x4a66) != staleObject ||
            ItemStore.Word(data, 0x4a66 + staleIndex * 2) != 0 ||
            records[staleObject].AsSpan().IndexOfAnyExcept((byte)0) >= 0 ||
            ItemStore.Word(sourceRecords[oldActorList], 0) != ItemStore.Word(records[newActorList], 0) + 1 ||
            Enumerable.Range(0, ItemStore.Word(records[newActorList], 0))
                .Select(index => ItemStore.Word(records[newActorList], 4 + index * 2)).Contains(staleActor))
            throw new InvalidDataException("C2 level-nine cache-save prelude no longer matches its captured stale-object and actor-list changes.");
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-nine cache-save input has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(savedInput.GetProperty("nextHandle").GetUInt16());
        byte[] managedCache = EpisodeTwoLevelCacheRecovery.Save(world, 0xa00c);
        byte[] nativeCache = Convert.FromHexString(descent.GetProperty("state").GetProperty("globalAllocations")
            .EnumerateArray().Single(item => item.GetProperty("handle").GetUInt16() == 0xa00c)
            .GetProperty("hex").GetString()!);
        byte[] nativeData = Convert.FromHexString(descent.GetProperty("state").GetProperty("dataSegment").GetString()!);
        if (!managedCache.AsSpan().SequenceEqual(nativeCache) || managedCache.Length != 3975 ||
            !data.AsSpan(0x0cd2, 6).SequenceEqual(nativeData.AsSpan(0x0cd2, 6)) ||
            ItemStore.Word(data, 0x3d9c + 8 * 36) != ItemStore.Word(nativeData, 0x3d9c + 8 * 36) ||
            items.NextHandle != savedInput.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-nine cache-save entry does not serialize to the exact native cache and gameplay data.");
        var sourceObjects = new Dictionary<byte, byte[]>(); var sourceHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!sourceRecords.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-nine stair source has unresolved map object {index}.");
            sourceObjects.Add((byte)index, record); sourceHandles.Add((byte)index, handle);
        }
        var sourceWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), sourceObjects, sourceHandles);
        Dictionary<ushort, byte[]> sourceCaches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        DateTime nativeClock = DateTime.ParseExact("2026-10-18 10:59:28", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        if (StartupClockRules.Sample(() => nativeClock, StartupClockRules.CompiledDefault) != 0xee80d900)
            throw new InvalidDataException("C2 level-nine stair fixture clock no longer yields its captured native floor seed.");
        var session = new EpisodeTwoStartSession(image, sourceWorld, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: sourceCaches,
            capturedLevelEightFloor: true);
        try { session.Move(10); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 captured level-eight down stair did not reach native level-nine construction.", exception);
        }
        JsonElement nativeDescent = descent.GetProperty("state");
        byte[] expectedTransitionData = Convert.FromHexString(nativeDescent.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedTransitionRecords = nativeDescent.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualTransitionRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualTransitionRecords[pair.Value] = session.World.MapObjects[pair.Key];
        int transitionDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            session.World.Player.Data[index] != expectedTransitionData[index], -1);
        ushort? nextDifference = session.GeneratedFloorNextHandle;
        ushort expectedNext = nativeDescent.GetProperty("nextHandle").GetUInt16();
        ushort recordDifference = expectedTransitionRecords.Keys.Concat(actualTransitionRecords.Keys).Distinct().Order()
            .FirstOrDefault(handle => !actualTransitionRecords.TryGetValue(handle, out byte[]? actual) ||
                !expectedTransitionRecords.TryGetValue(handle, out byte[]? expected) || !actual.AsSpan().SequenceEqual(expected));
        if (transitionDataDifference >= 0 || nextDifference != expectedNext ||
            actualTransitionRecords.Count != expectedTransitionRecords.Count || recordDifference != 0)
        {
            string actualChangedRecord = actualTransitionRecords.TryGetValue(recordDifference, out byte[]? actualRecord)
                ? Convert.ToHexStringLower(actualRecord) : "<missing>";
            string expectedChangedRecord = expectedTransitionRecords.TryGetValue(recordDifference, out byte[]? expectedRecord)
                ? Convert.ToHexStringLower(expectedRecord) : "<missing>";
            throw new InvalidDataException($"C2 captured level-eight-to-nine stair action differs: data@{transitionDataDifference:x4} actual={Convert.ToHexString(session.World.Player.Data.AsSpan(Math.Max(0, transitionDataDifference - 4), 12))}, expected={Convert.ToHexString(expectedTransitionData.AsSpan(Math.Max(0, transitionDataDifference - 4), 12))}; next {nextDifference?.ToString("x4") ?? "<none>"}/{expectedNext:x4}, heap {actualTransitionRecords.Count}/{expectedTransitionRecords.Count}, record 0x{recordDifference:x4} actual={actualChangedRecord} expected={expectedChangedRecord}, extra={string.Join(',', actualTransitionRecords.Keys.Except(expectedTransitionRecords.Keys).Select(handle => $"{handle:x4}"))}.");
        }
        Console.WriteLine($"PASS C2 level-nine stair transition: native 1038:0bf6 adjacent-actor cleanup, 1098:1d8e cache ({managedCache.Length} bytes), and level-nine construction match the captured action; all logical heap records match.");
    }

    static void ReplayLevelTenGeneratedBuilder(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "4d8240ffd6720fbd5ffae3566fafb314b420c6eb014b9b7bd0011c0ac930c87c")
            throw new InvalidDataException("C2 level-ten transition fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, stages = root.GetProperty("level10Descent").GetProperty("generationStages");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "4a2e92da9e17f31cfc80eeea76b27fba45c009dec912d09a2e60e51c3cab7f49")
            throw new InvalidDataException("C2 level-ten constructor fixture targets another executable or native result.");
        JsonElement input = stages.GetProperty("input"), output = stages.GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        uint seed = ItemStore.Read32(Convert.FromHexString(output.GetProperty("dataSegment").GetString()!), 0x4f48 + 10 * 4);
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in generated.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record)) actualRecords.Add(pair.Value, generated.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(generated.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-ten map-object heap copy differs from its world record.");
        if (!generated.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != output.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-ten generated constructor differs from native map, RNG, allocator or complete heap.");

        ReplayLevelNineToTenStair(image, root.GetProperty("level10Descent"));
    }

    static void ReplayLevelTenTrapdoorGeneratedBuilder(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-ten-trapdoor-builder-entry-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "e02d13de4949f552b51a489a029d2d5ca427fe7b38d766e54dfb26d775426132")
            throw new InvalidDataException("C2 level-ten trapdoor constructor fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("fixtureSha256").GetString() != "cb2d5801f9b98a40394ca772017ab03cfb3f994f38413c43ad5f8a302ec53557")
            throw new InvalidDataException("C2 level-ten trapdoor constructor fixture targets another executable or native capture.");
        byte[] worldCode = image.Data(image.Segments[7]);
        foreach (JsonProperty instruction in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = instruction.Value;
            int offset = slice.GetProperty("segmentOffset").GetInt32();
            byte[] expected = Convert.FromHexString(slice.GetProperty("bytes").GetString()!);
            if (!worldCode.AsSpan(offset, expected.Length).SequenceEqual(expected) ||
                Convert.ToHexStringLower(SHA256.HashData(worldCode.AsSpan(offset, expected.Length))) !=
                    slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-ten trapdoor native instruction slice {instruction.Name} changed.");
        }
        JsonElement input = root.GetProperty("builderInput"), output = root.GetProperty("builderOutput");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        uint seed = output.GetProperty("seed").GetUInt32();
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        int dataDifference = -1;
        for (int offset = 0; offset < 0x6000; offset++)
            if (generated.Player.Data[offset] != expectedData[offset]) { dataDifference = offset; break; }
        ushort recordDifference = items.Records.Keys.Union(expectedRecords.Keys).Order()
            .FirstOrDefault(handle => !items.Records.TryGetValue(handle, out byte[]? actual) ||
                !expectedRecords.TryGetValue(handle, out byte[]? expected) || !actual.AsSpan().SequenceEqual(expected));
        if (dataDifference >= 0 || items.NextHandle != output.GetProperty("nextHandle").GetUInt16() ||
            items.Records.Count != expectedRecords.Count || recordDifference != 0)
            throw new InvalidDataException($"C2 level-ten trapdoor constructor differs from native: data@{dataDifference:x4}, " +
                $"next 0x{items.NextHandle:x4}/0x{output.GetProperty("nextHandle").GetUInt16():x4}, " +
                $"records {items.Records.Count}/{expectedRecords.Count}, first record 0x{recordDifference:x4}.");
        Console.WriteLine($"PASS C2 level-nine trapdoor to level-ten generated constructor: native seed 0x{seed:x8}, " +
            $"{expectedRecords.Count} retained allocations, map, RNG and complete logical heap match.");
    }

    static void ReplayLevelElevenGeneratedBuilder(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-transition-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "cd32a94630953b1cc2a706576aae6a2c19d760e519b5aabf1aceaf51229773a0")
            throw new InvalidDataException("C2 level-eleven transition fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "860f0c35b83f68de6445dd6a9da49ebbb34fa05f9bb0e1548e948a01c9f23b67")
            throw new InvalidDataException("C2 level-eleven transition fixture targets another executable or native result.");
        JsonElement source = root.GetProperty("positionedSource"), expected = root.GetProperty("state");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-eleven stair source has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), objects, handles);
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        JsonElement stages = root.GetProperty("generationStages"), input = stages.GetProperty("input"), output = stages.GetProperty("output");
        byte[] generatorData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> generatorRecords = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var generatorWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(generatorData, ItemStore.Word(generatorData, 0x4ef0), generatorRecords), 64, 64,
            new(generatorData[0x4e23], generatorData[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var generatorItems = new ItemStore(generatorWorld, image);
        generatorItems.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        byte[] outputData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, generatorWorld,
            generatorItems, ItemStore.Read32(outputData, 0x4f74));
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = generatorItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in generated.ObjectHandles) actualRecords[pair.Value] = generated.MapObjects[pair.Key];
        if (!generated.Player.Data.AsSpan(0, 0x6000).SequenceEqual(outputData.AsSpan(0, 0x6000)) ||
            generatorItems.NextHandle != output.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-eleven generated constructor differs from native map, RNG, allocator or complete heap.");

        DateTime nativeClock = DateTime.ParseExact("2026-10-18 10:59:28", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches,
            capturedLevelTenFloor: true);
        EpisodeTwoMoveResult move;
        try { move = session.Move(10); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 captured level-ten down stair did not reach native level-eleven construction.", exception);
        }
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedStateRecords = expected.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualStateRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles) actualStateRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> expectedStateCaches = expected.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
            actualStateRecords.Count != expectedStateRecords.Count || expectedStateRecords.Any(pair =>
                !actualStateRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            session.GeneratedFloorCaches.Count != expectedStateCaches.Count || expectedStateCaches.Any(pair =>
                !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
            move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
            throw new InvalidDataException("C2 captured level-ten-to-eleven stair action differs from native data, RNG, allocator, cache set, messages or complete heap.");

        string returnPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-return-oracle.json.gz"));
        byte[] returnCompressed = File.ReadAllBytes(returnPath);
        if (Convert.ToHexStringLower(SHA256.HashData(returnCompressed)) !=
            "7bbde6d7427acc6b0255f94c79ac2f558230d5824ac5cba3e1c431187d19dc1b")
            throw new InvalidDataException("C2 level-eleven return fixture bytes changed.");
        using var returnStream = new MemoryStream(returnCompressed);
        using var returnGzip = new GZipStream(returnStream, CompressionMode.Decompress);
        using var returnOracle = JsonDocument.Parse(returnGzip);
        JsonElement returnRoot = returnOracle.RootElement;
        if (returnRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            returnRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "cd32a94630953b1cc2a706576aae6a2c19d760e519b5aabf1aceaf51229773a0")
            throw new InvalidDataException("C2 level-eleven return fixture does not follow its captured stair entry.");
        void AssertReturnState(EpisodeTwoMoveResult stairMove, JsonElement trace)
        {
            JsonElement nativeState = trace.GetProperty("state");
            byte[] nativeData = Convert.FromHexString(nativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = nativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> managedRecords = session.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                managedRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> nativeCaches = nativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (((trace.GetProperty("nativeReturn").GetUInt16() != 0) != stairMove.Moved) ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) ||
                session.GeneratedFloorNextHandle != nativeState.GetProperty("nextHandle").GetUInt16() ||
                managedRecords.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                session.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                    !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                stairMove.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                throw new InvalidDataException($"C2 level-eleven stair action {trace.GetProperty("action").GetUInt16()} differs from native gameplay data, allocator, caches, messages or complete heap.");
        }
        JsonElement[] returnTraces = returnRoot.GetProperty("traces").EnumerateArray().ToArray();
        AssertReturnState(session.Move(10), returnRoot.GetProperty("noDownStair"));
        AssertReturnState(session.Move(9), returnTraces[0]);
        AssertReturnState(session.Move(10), returnTraces[1]);

        string movementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-movement-oracle.json.gz"));
        byte[] movementCompressed = File.ReadAllBytes(movementPath);
        if (Convert.ToHexStringLower(SHA256.HashData(movementCompressed)) !=
            "d6bf768a8b51299a0938986691b3529136a32cc1de30cb5e9e15823f30feb5e0")
            throw new InvalidDataException("C2 level-eleven movement fixture bytes changed.");
        using var movementStream = new MemoryStream(movementCompressed);
        using var movementGzip = new GZipStream(movementStream, CompressionMode.Decompress);
        using var movementOracle = JsonDocument.Parse(movementGzip);
        JsonElement movementRoot = movementOracle.RootElement;
        if (movementRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            movementRoot.GetProperty("transitionFixtureSha256").GetString() !=
                "cd32a94630953b1cc2a706576aae6a2c19d760e519b5aabf1aceaf51229773a0")
            throw new InvalidDataException("C2 level-eleven movement fixture does not follow the captured stair transition.");
        string secondMovesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-second-moves-oracle.json.gz"));
        byte[] secondMovesCompressed = File.ReadAllBytes(secondMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(secondMovesCompressed)) !=
            "efca8923de66fcd437e05425e7058365e262967915474eb2f2383f3bb0bd1739")
            throw new InvalidDataException("C2 level-eleven second-move fixture bytes changed.");
        using var secondMovesStream = new MemoryStream(secondMovesCompressed);
        using var secondMovesGzip = new GZipStream(secondMovesStream, CompressionMode.Decompress);
        using var secondMovesOracle = JsonDocument.Parse(secondMovesGzip);
        JsonElement secondMovesRoot = secondMovesOracle.RootElement;
        if (secondMovesRoot.GetProperty("sourceFixtureSha256").GetString() !=
            Convert.ToHexStringLower(SHA256.HashData(movementCompressed)))
            throw new InvalidDataException("C2 level-eleven second-move fixture does not follow the captured first moves.");
        string thirdMovesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-third-moves-oracle.json.gz"));
        byte[] thirdMovesCompressed = File.ReadAllBytes(thirdMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(thirdMovesCompressed)) !=
            "63044e68473775d877e44d6c803e53e6c79da008805f1036628fdbb82be9506e")
            throw new InvalidDataException("C2 level-eleven third-move fixture bytes changed.");
        using var thirdMovesStream = new MemoryStream(thirdMovesCompressed);
        using var thirdMovesGzip = new GZipStream(thirdMovesStream, CompressionMode.Decompress);
        using var thirdMovesOracle = JsonDocument.Parse(thirdMovesGzip);
        JsonElement thirdMovesRoot = thirdMovesOracle.RootElement;
        if (thirdMovesRoot.GetProperty("sourceFixtureSha256").GetString() !=
            Convert.ToHexStringLower(SHA256.HashData(secondMovesCompressed)))
            throw new InvalidDataException("C2 level-eleven third-move fixture does not follow the captured second moves.");
        string fourthMovesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-fourth-moves-oracle.json.gz"));
        byte[] fourthMovesCompressed = File.ReadAllBytes(fourthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fourthMovesCompressed)) !=
            "dbb8c5457fabe9b4fa2e2ca3be0e8bddfbf2e0f1316ee0685f7df67086f60285")
            throw new InvalidDataException("C2 level-eleven fourth-move fixture bytes changed.");
        using var fourthMovesStream = new MemoryStream(fourthMovesCompressed);
        using var fourthMovesGzip = new GZipStream(fourthMovesStream, CompressionMode.Decompress);
        using var fourthMovesOracle = JsonDocument.Parse(fourthMovesGzip);
        JsonElement fourthMovesRoot = fourthMovesOracle.RootElement;
        if (fourthMovesRoot.GetProperty("sourceFixtureSha256").GetString() !=
            Convert.ToHexStringLower(SHA256.HashData(thirdMovesCompressed)))
            throw new InvalidDataException("C2 level-eleven fourth-move fixture does not follow the captured third moves.");
        RecoveredEpisodeTwoStartWorld capturedSourceWorld = new(
            new RecoveredEpisodeTwoNewPlayer(world.Player.Data.ToArray(), world.Player.PlayerHandle,
                world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
            world.Width, world.Height, world.Start,
            world.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            world.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value));
        string dueTurnsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-due-turns-oracle.json.gz"));
        byte[] dueTurnsCompressed = File.ReadAllBytes(dueTurnsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(dueTurnsCompressed)) !=
            "22d8e7b292ff06ebc6bee8320012f4dc342df261ccdb7ca900209271282b09c7")
            throw new InvalidDataException("C2 level-eleven due-turn fixture bytes changed.");
        using var dueTurnsStream = new MemoryStream(dueTurnsCompressed);
        using var dueTurnsGzip = new GZipStream(dueTurnsStream, CompressionMode.Decompress);
        using var dueTurnsOracle = JsonDocument.Parse(dueTurnsGzip);
        JsonElement dueTurnsRoot = dueTurnsOracle.RootElement;
        if (dueTurnsRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            dueTurnsRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "d6bf768a8b51299a0938986691b3529136a32cc1de30cb5e9e15823f30feb5e0")
            throw new InvalidDataException("C2 level-eleven due-turn fixture does not follow the captured first moves.");
        string secondDueTurnsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-second-due-turns-oracle.json.gz"));
        byte[] secondDueTurnsCompressed = File.ReadAllBytes(secondDueTurnsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(secondDueTurnsCompressed)) !=
            "733087942352d1af5847deb2b69f1ea585fbaffc7b7ebc64fdf1dda92e684162")
            throw new InvalidDataException("C2 level-eleven second due-turn fixture bytes changed.");
        using var secondDueTurnsStream = new MemoryStream(secondDueTurnsCompressed);
        using var secondDueTurnsGzip = new GZipStream(secondDueTurnsStream, CompressionMode.Decompress);
        using var secondDueTurnsOracle = JsonDocument.Parse(secondDueTurnsGzip);
        JsonElement secondDueTurnsRoot = secondDueTurnsOracle.RootElement;
        if (secondDueTurnsRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            secondDueTurnsRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "22d8e7b292ff06ebc6bee8320012f4dc342df261ccdb7ca900209271282b09c7")
            throw new InvalidDataException("C2 level-eleven second due-turn fixture does not follow the first due-turn fixture.");
        string thirdDueTurnsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-third-due-turns-oracle.json.gz"));
        byte[] thirdDueTurnsCompressed = File.ReadAllBytes(thirdDueTurnsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(thirdDueTurnsCompressed)) !=
            "beb91f2a7f833728710e3b738fc13b14da57b0ae7183052f1febe1c98109dba8")
            throw new InvalidDataException("C2 level-eleven third due-turn fixture bytes changed.");
        using var thirdDueTurnsStream = new MemoryStream(thirdDueTurnsCompressed);
        using var thirdDueTurnsGzip = new GZipStream(thirdDueTurnsStream, CompressionMode.Decompress);
        using var thirdDueTurnsOracle = JsonDocument.Parse(thirdDueTurnsGzip);
        JsonElement thirdDueTurnsRoot = thirdDueTurnsOracle.RootElement;
        if (thirdDueTurnsRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            thirdDueTurnsRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "733087942352d1af5847deb2b69f1ea585fbaffc7b7ebc64fdf1dda92e684162")
            throw new InvalidDataException("C2 level-eleven third due-turn fixture does not follow the second continuation.");
        string fourthDueTurnsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-fourth-due-turns-oracle.json.gz"));
        byte[] fourthDueTurnsCompressed = File.ReadAllBytes(fourthDueTurnsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fourthDueTurnsCompressed)) !=
            "b0a9c68fc26951a0b9fce7c4aefd34f68bdcf654817f101ea77618b944f9597b")
            throw new InvalidDataException("C2 level-eleven fourth due-turn fixture bytes changed.");
        using var fourthDueTurnsStream = new MemoryStream(fourthDueTurnsCompressed);
        using var fourthDueTurnsGzip = new GZipStream(fourthDueTurnsStream, CompressionMode.Decompress);
        using var fourthDueTurnsOracle = JsonDocument.Parse(fourthDueTurnsGzip);
        JsonElement fourthDueTurnsRoot = fourthDueTurnsOracle.RootElement;
        if (fourthDueTurnsRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            fourthDueTurnsRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "beb91f2a7f833728710e3b738fc13b14da57b0ae7183052f1febe1c98109dba8")
            throw new InvalidDataException("C2 level-eleven fourth due-turn fixture does not follow the third continuation.");
        string fifthDueTurnsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-fifth-due-turns-oracle.json.gz"));
        byte[] fifthDueTurnsCompressed = File.ReadAllBytes(fifthDueTurnsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fifthDueTurnsCompressed)) !=
            "7367b61c7f83bef7688d1a705a4e1a708552aae0330e35833b5bcc09b1201c9a")
            throw new InvalidDataException("C2 level-eleven fifth due-turn fixture bytes changed.");
        using var fifthDueTurnsStream = new MemoryStream(fifthDueTurnsCompressed);
        using var fifthDueTurnsGzip = new GZipStream(fifthDueTurnsStream, CompressionMode.Decompress);
        using var fifthDueTurnsOracle = JsonDocument.Parse(fifthDueTurnsGzip);
        JsonElement fifthDueTurnsRoot = fifthDueTurnsOracle.RootElement;
        if (fifthDueTurnsRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            fifthDueTurnsRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "b0a9c68fc26951a0b9fce7c4aefd34f68bdcf654817f101ea77618b944f9597b")
            throw new InvalidDataException("C2 level-eleven fifth due-turn fixture does not follow the fourth continuation.");
        foreach (JsonElement trace in movementRoot.GetProperty("traces").EnumerateArray())
        {
            var actionSession = new EpisodeTwoStartSession(image, world, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches,
                capturedLevelTenFloor: true);
            _ = actionSession.Move(10);
            EpisodeTwoMoveResult actionMove = actionSession.Move(trace.GetProperty("action").GetUInt16());
            JsonElement nativeState = trace.GetProperty("state");
            byte[] nativeData = Convert.FromHexString(nativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = nativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> managedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                managedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> nativeCaches = nativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!actionMove.Moved || !actionSession.World.Player.Data.AsSpan(0, 0x6000)
                    .SequenceEqual(nativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != nativeState.GetProperty("nextHandle").GetUInt16() ||
                managedRecords.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                actionMove.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                throw new InvalidDataException($"C2 level-eleven first move {trace.GetProperty("action").GetUInt16()} differs from native data, RNG, allocator, caches, messages or complete heap.");
            JsonElement dueTrace = dueTurnsRoot.GetProperty("traces").EnumerateArray()
                .Single(item => item.GetProperty("firstAction").GetUInt16() == trace.GetProperty("action").GetUInt16());
            EpisodeTwoMoveResult dueMove = actionSession.Move(dueTrace.GetProperty("action").GetUInt16());
            JsonElement dueNativeState = dueTrace.GetProperty("state");
            byte[] dueNativeData = Convert.FromHexString(dueNativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> dueNativeRecords = dueNativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> dueManagedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                dueManagedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> dueNativeCaches = dueNativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string dueNativeMessage = string.Join("\n", dueTrace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!dueMove.Moved || !actionSession.World.Player.Data.AsSpan(0, 0x6000)
                    .SequenceEqual(dueNativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != dueNativeState.GetProperty("nextHandle").GetUInt16() ||
                dueManagedRecords.Count != dueNativeRecords.Count || dueNativeRecords.Any(pair =>
                    !dueManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != dueNativeCaches.Count || dueNativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                dueMove.Message != (dueNativeMessage.Length == 0 ? null : dueNativeMessage))
                throw new InvalidDataException($"C2 level-eleven due turn after first move {trace.GetProperty("action").GetUInt16()} differs from native data, RNG, allocator, caches, messages or complete heap.");
            JsonElement secondDueTrace = secondDueTurnsRoot.GetProperty("traces").EnumerateArray()
                .Single(item => item.GetProperty("firstAction").GetUInt16() == trace.GetProperty("action").GetUInt16());
            EpisodeTwoMoveResult secondDueMove = actionSession.Move(secondDueTrace.GetProperty("action").GetUInt16());
            JsonElement secondDueNativeState = secondDueTrace.GetProperty("state");
            byte[] secondDueNativeData = Convert.FromHexString(secondDueNativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> secondDueNativeRecords = secondDueNativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> secondDueManagedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                secondDueManagedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> secondDueNativeCaches = secondDueNativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string secondDueNativeMessage = string.Join("\n", secondDueTrace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!actionSession.World.Player.Data.AsSpan(0, 0x6000)
                    .SequenceEqual(secondDueNativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != secondDueNativeState.GetProperty("nextHandle").GetUInt16() ||
                secondDueManagedRecords.Count != secondDueNativeRecords.Count || secondDueNativeRecords.Any(pair =>
                    !secondDueManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != secondDueNativeCaches.Count || secondDueNativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                secondDueMove.Message != (secondDueNativeMessage.Length == 0 ? null : secondDueNativeMessage))
                throw new InvalidDataException($"C2 level-eleven second continuation after first action {trace.GetProperty("action").GetUInt16()} differs from native data, RNG, allocator, caches, messages or complete heap.");

            JsonElement thirdDueTrace = thirdDueTurnsRoot.GetProperty("traces").EnumerateArray()
                .Single(item => item.GetProperty("firstAction").GetUInt16() == trace.GetProperty("action").GetUInt16());
            EpisodeTwoMoveResult thirdDueMove = actionSession.Move(thirdDueTrace.GetProperty("action").GetUInt16());
            JsonElement thirdDueNativeState = thirdDueTrace.GetProperty("state");
            byte[] thirdDueNativeData = Convert.FromHexString(thirdDueNativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> thirdDueNativeRecords = thirdDueNativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> thirdDueManagedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                thirdDueManagedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> thirdDueNativeCaches = thirdDueNativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string thirdDueNativeMessage = string.Join("\n", thirdDueTrace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!actionSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(thirdDueNativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != thirdDueNativeState.GetProperty("nextHandle").GetUInt16() ||
                thirdDueManagedRecords.Count != thirdDueNativeRecords.Count || thirdDueNativeRecords.Any(pair =>
                    !thirdDueManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != thirdDueNativeCaches.Count || thirdDueNativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                thirdDueMove.Message != (thirdDueNativeMessage.Length == 0 ? null : thirdDueNativeMessage))
                throw new InvalidDataException($"C2 level-eleven third continuation after first action {trace.GetProperty("action").GetUInt16()} differs from native data, RNG, allocator, caches, messages or complete heap.");

            JsonElement fourthDueTrace = fourthDueTurnsRoot.GetProperty("traces").EnumerateArray()
                .Single(item => item.GetProperty("firstAction").GetUInt16() == trace.GetProperty("action").GetUInt16());
            EpisodeTwoMoveResult fourthDueMove = actionSession.Move(fourthDueTrace.GetProperty("action").GetUInt16());
            JsonElement fourthDueNativeState = fourthDueTrace.GetProperty("state");
            byte[] fourthDueNativeData = Convert.FromHexString(fourthDueNativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> fourthDueNativeRecords = fourthDueNativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> fourthDueManagedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                fourthDueManagedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> fourthDueNativeCaches = fourthDueNativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string fourthDueNativeMessage = string.Join("\n", fourthDueTrace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!actionSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(fourthDueNativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != fourthDueNativeState.GetProperty("nextHandle").GetUInt16() ||
                fourthDueManagedRecords.Count != fourthDueNativeRecords.Count || fourthDueNativeRecords.Any(pair =>
                    !fourthDueManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != fourthDueNativeCaches.Count || fourthDueNativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                fourthDueMove.Message != (fourthDueNativeMessage.Length == 0 ? null : fourthDueNativeMessage))
                throw new InvalidDataException($"C2 level-eleven fourth continuation after first action {trace.GetProperty("action").GetUInt16()} differs from native data, RNG, allocator, caches, messages or complete heap.");

            JsonElement fifthDueTrace = fifthDueTurnsRoot.GetProperty("traces").EnumerateArray()
                .Single(item => item.GetProperty("firstAction").GetUInt16() == trace.GetProperty("action").GetUInt16());
            EpisodeTwoMoveResult fifthDueMove = actionSession.Move(fifthDueTrace.GetProperty("action").GetUInt16());
            JsonElement fifthDueNativeState = fifthDueTrace.GetProperty("state");
            byte[] fifthDueNativeData = Convert.FromHexString(fifthDueNativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> fifthDueNativeRecords = fifthDueNativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> fifthDueManagedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                fifthDueManagedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> fifthDueNativeCaches = fifthDueNativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string fifthDueNativeMessage = string.Join("\n", fifthDueTrace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!actionSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(fifthDueNativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != fifthDueNativeState.GetProperty("nextHandle").GetUInt16() ||
                fifthDueManagedRecords.Count != fifthDueNativeRecords.Count || fifthDueNativeRecords.Any(pair =>
                    !fifthDueManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != fifthDueNativeCaches.Count || fifthDueNativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                fifthDueMove.Message != (fifthDueNativeMessage.Length == 0 ? null : fifthDueNativeMessage))
                throw new InvalidDataException($"C2 level-eleven fifth continuation after first action {trace.GetProperty("action").GetUInt16()} differs from native data, RNG, allocator, caches, messages or complete heap.");

            EpisodeTwoMoveResult repeatedBlockedMove = actionSession.Move(1);
            Dictionary<ushort, byte[]> retriedRecords = actionSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in actionSession.World.ObjectHandles)
                retriedRecords[pair.Value] = actionSession.World.MapObjects[pair.Key];
            if (repeatedBlockedMove.Moved || !actionSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(fifthDueNativeData.AsSpan(0, 0x6000)) ||
                actionSession.GeneratedFloorNextHandle != fifthDueNativeState.GetProperty("nextHandle").GetUInt16() ||
                retriedRecords.Count != fifthDueNativeRecords.Count || fifthDueNativeRecords.Any(pair =>
                    !retriedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                actionSession.GeneratedFloorCaches.Count != fifthDueNativeCaches.Count || fifthDueNativeCaches.Any(pair =>
                    !actionSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 repeated blocked level-eleven action changed the unchanged native state.");

        }
        foreach (JsonElement trace in secondMovesRoot.GetProperty("traces").EnumerateArray())
        {
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(capturedSourceWorld.Player.Data.ToArray(),
                    capturedSourceWorld.Player.PlayerHandle,
                    capturedSourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
                capturedSourceWorld.Width, capturedSourceWorld.Height, capturedSourceWorld.Start,
                capturedSourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                capturedSourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value));
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                capturedLevelTenFloor: true);
            _ = branchSession.Move(10);
            _ = branchSession.Move(trace.GetProperty("firstAction").GetUInt16());
            EpisodeTwoMoveResult secondMove = branchSession.Move(trace.GetProperty("action").GetUInt16());
            JsonElement nativeState = trace.GetProperty("state");
            byte[] nativeData = Convert.FromHexString(nativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = nativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> managedRecords = branchSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in branchSession.World.ObjectHandles)
                managedRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> nativeCaches = nativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            int dataDifference = -1;
            for (int offset = 0; offset < 0x6000; offset++)
                if (branchSession.World.Player.Data[offset] != nativeData[offset]) { dataDifference = offset; break; }
            if (!secondMove.Moved || dataDifference >= 0 ||
                branchSession.GeneratedFloorNextHandle != nativeState.GetProperty("nextHandle").GetUInt16() ||
                managedRecords.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                branchSession.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                    !branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                secondMove.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                throw new InvalidDataException($"C2 level-eleven second move {trace.GetProperty("firstAction").GetUInt16()}/{trace.GetProperty("action").GetUInt16()} differs from native: moved={secondMove.Moved}, dataOffset={dataDifference:X}, next={branchSession.GeneratedFloorNextHandle:X4}/{nativeState.GetProperty("nextHandle").GetUInt16():X4}, records={managedRecords.Count}/{nativeRecords.Count}, caches={branchSession.GeneratedFloorCaches.Count}/{nativeCaches.Count}, message={secondMove.Message == (nativeMessage.Length == 0 ? null : nativeMessage)}.");
        }
        foreach (JsonElement trace in thirdMovesRoot.GetProperty("traces").EnumerateArray())
        {
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(capturedSourceWorld.Player.Data.ToArray(),
                    capturedSourceWorld.Player.PlayerHandle,
                    capturedSourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
                capturedSourceWorld.Width, capturedSourceWorld.Height, capturedSourceWorld.Start,
                capturedSourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                capturedSourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value));
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                capturedLevelTenFloor: true);
            _ = branchSession.Move(10);
            _ = branchSession.Move(trace.GetProperty("firstAction").GetUInt16());
            _ = branchSession.Move(trace.GetProperty("secondAction").GetUInt16());
            EpisodeTwoMoveResult thirdMove = branchSession.Move(trace.GetProperty("action").GetUInt16());
            JsonElement nativeState = trace.GetProperty("state");
            byte[] nativeData = Convert.FromHexString(nativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = nativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> managedRecords = branchSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in branchSession.World.ObjectHandles)
                managedRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> nativeCaches = nativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if ((trace.GetProperty("nativeReturn").GetByte() == 1) != thirdMove.Moved ||
                !branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) ||
                branchSession.GeneratedFloorNextHandle != nativeState.GetProperty("nextHandle").GetUInt16() ||
                managedRecords.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                branchSession.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                    !branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                thirdMove.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                throw new InvalidDataException($"C2 level-eleven third move {trace.GetProperty("firstAction").GetUInt16()}/{trace.GetProperty("secondAction").GetUInt16()}/{trace.GetProperty("action").GetUInt16()} differs from native gameplay data, allocator, caches, messages or complete heap.");
        }
        foreach (JsonElement trace in fourthMovesRoot.GetProperty("traces").EnumerateArray())
        {
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(capturedSourceWorld.Player.Data.ToArray(),
                    capturedSourceWorld.Player.PlayerHandle,
                    capturedSourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
                capturedSourceWorld.Width, capturedSourceWorld.Height, capturedSourceWorld.Start,
                capturedSourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                capturedSourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value));
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                capturedLevelTenFloor: true);
            _ = branchSession.Move(10);
            _ = branchSession.Move(trace.GetProperty("firstAction").GetUInt16());
            _ = branchSession.Move(trace.GetProperty("secondAction").GetUInt16());
            _ = branchSession.Move(trace.GetProperty("thirdAction").GetUInt16());
            EpisodeTwoMoveResult fourthMove = branchSession.Move(trace.GetProperty("action").GetUInt16());
            JsonElement nativeState = trace.GetProperty("state");
            byte[] nativeData = Convert.FromHexString(nativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = nativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> managedRecords = branchSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in branchSession.World.ObjectHandles)
                managedRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> nativeCaches = nativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if ((trace.GetProperty("nativeReturn").GetByte() == 1) != fourthMove.Moved ||
                !branchSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) ||
                branchSession.GeneratedFloorNextHandle != nativeState.GetProperty("nextHandle").GetUInt16() ||
                managedRecords.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                branchSession.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                    !branchSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                fourthMove.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                throw new InvalidDataException($"C2 level-eleven fourth move {trace.GetProperty("firstAction").GetUInt16()}/{trace.GetProperty("secondAction").GetUInt16()}/{trace.GetProperty("thirdAction").GetUInt16()}/{trace.GetProperty("action").GetUInt16()} differs from native gameplay data, allocator, caches, messages or complete heap.");
            if (trace.GetProperty("secondAction").GetUInt16() != 1 ||
                trace.GetProperty("thirdAction").GetUInt16() != 1 ||
                trace.GetProperty("action").GetUInt16() != 1)
            {
                byte[] unchangedData = branchSession.World.Player.Data.ToArray();
                Dictionary<ushort, byte[]> unchangedRecords = managedRecords.ToDictionary(pair => pair.Key,
                    pair => pair.Value.ToArray());
                ushort? unchangedNextHandle = branchSession.GeneratedFloorNextHandle;
                try
                {
                    _ = branchSession.Move(1);
                    throw new InvalidDataException($"C2 uncaptured level-eleven fifth move after {trace.GetProperty("firstAction").GetUInt16()}/{trace.GetProperty("secondAction").GetUInt16()}/{trace.GetProperty("thirdAction").GetUInt16()}/{trace.GetProperty("action").GetUInt16()} unexpectedly passed its evidence gate.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-eleven movement is recovered only", StringComparison.Ordinal))
                {
                    Dictionary<ushort, byte[]> refusedRecords = branchSession.World.Player.Items
                        .ToDictionary(pair => pair.Key, pair => pair.Value);
                    foreach (var pair in branchSession.World.ObjectHandles)
                        refusedRecords[pair.Value] = branchSession.World.MapObjects[pair.Key];
                    if (!branchSession.World.Player.Data.AsSpan().SequenceEqual(unchangedData) ||
                        branchSession.GeneratedFloorNextHandle != unchangedNextHandle ||
                        refusedRecords.Count != unchangedRecords.Count || unchangedRecords.Any(pair =>
                            !refusedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                        throw new InvalidDataException("C2 refused level-eleven fifth move changed the floor state.");
                }
            }
        }
        string secretRoutePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-secret-route-oracle.json.gz"));
        byte[] secretRouteCompressed = File.ReadAllBytes(secretRoutePath);
        if (Convert.ToHexStringLower(SHA256.HashData(secretRouteCompressed)) !=
            "5ee4e8c140d7fdcf5c60a608c6cbb754250ac6def8d0f5ab90d57784f520bb34")
            throw new InvalidDataException("C2 level-eleven secret-route fixture bytes changed.");
        using var secretRouteStream = new MemoryStream(secretRouteCompressed);
        using var secretRouteGzip = new GZipStream(secretRouteStream, CompressionMode.Decompress);
        using var secretRouteOracle = JsonDocument.Parse(secretRouteGzip);
        JsonElement secretRouteRoot = secretRouteOracle.RootElement;
        if (secretRouteRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            secretRouteRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "cd32a94630953b1cc2a706576aae6a2c19d760e519b5aabf1aceaf51229773a0")
            throw new InvalidDataException("C2 level-eleven secret-route fixture does not follow the captured stair entry.");
        var secretWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(capturedSourceWorld.Player.Data.ToArray(),
                capturedSourceWorld.Player.PlayerHandle,
                capturedSourceWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
            capturedSourceWorld.Width, capturedSourceWorld.Height, capturedSourceWorld.Start,
            capturedSourceWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            capturedSourceWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value));
        var secretSession = new EpisodeTwoStartSession(image, secretWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            capturedLevelTenFloor: true);
        _ = secretSession.Move(10);
        foreach (JsonElement trace in secretRouteRoot.GetProperty("traces").EnumerateArray())
        {
            EpisodeTwoMoveResult routeMove = secretSession.Move(trace.GetProperty("action").GetUInt16());
            JsonElement nativeState = trace.GetProperty("state");
            byte[] nativeData = Convert.FromHexString(nativeState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = nativeState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> managedRecords = secretSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in secretSession.World.ObjectHandles)
                managedRecords[pair.Value] = secretSession.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> nativeCaches = nativeState.GetProperty("globalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if ((trace.GetProperty("nativeReturn").GetUInt16() != 0) != routeMove.Moved ||
                !secretSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) ||
                secretSession.GeneratedFloorNextHandle != nativeState.GetProperty("nextHandle").GetUInt16() ||
                managedRecords.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                secretSession.GeneratedFloorCaches.Count != nativeCaches.Count || nativeCaches.Any(pair =>
                    !secretSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
                routeMove.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                throw new InvalidDataException($"C2 level-eleven secret-route action {trace.GetProperty("action").GetUInt16()} differs from native gameplay data, RNG, allocator, caches, messages or complete heap.");
        }
        byte[] refusedRouteData = secretSession.World.Player.Data.ToArray();
        Dictionary<ushort, byte[]> refusedRouteRecords = secretSession.World.Player.Items
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        foreach (var pair in secretSession.World.ObjectHandles)
            refusedRouteRecords[pair.Value] = secretSession.World.MapObjects[pair.Key].ToArray();
        ushort? refusedRouteNextHandle = secretSession.GeneratedFloorNextHandle;
        try
        {
            _ = secretSession.Move(1);
            throw new InvalidDataException("C2 uncaptured level-eleven movement after the secret-wall approach passed its evidence gate.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains(
                   "C2 level-eleven movement is recovered only", StringComparison.Ordinal))
        {
            Dictionary<ushort, byte[]> afterRefusal = secretSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in secretSession.World.ObjectHandles)
                afterRefusal[pair.Value] = secretSession.World.MapObjects[pair.Key];
            if (!secretSession.World.Player.Data.AsSpan().SequenceEqual(refusedRouteData) ||
                secretSession.GeneratedFloorNextHandle != refusedRouteNextHandle ||
                afterRefusal.Count != refusedRouteRecords.Count || refusedRouteRecords.Any(pair =>
                    !afterRefusal.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("Refused movement after the C2 level-eleven secret-wall approach changed floor state.");
        }
        JsonElement searchTrace = secretRouteRoot.GetProperty("search"), searchState = searchTrace.GetProperty("state");
        EpisodeTwoMoveResult searchMove = secretSession.Move(42);
        byte[] searchData = Convert.FromHexString(searchState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> searchRecords = searchState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> searchManagedRecords = secretSession.World.Player.Items
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in secretSession.World.ObjectHandles)
            searchManagedRecords[pair.Value] = secretSession.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> searchCaches = searchState.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string searchMessage = string.Join("\n", searchTrace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        bool searchDataMatch = secretSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(searchData.AsSpan(0, 0x6000));
        bool searchHeapMatch = searchManagedRecords.Count == searchRecords.Count && !searchRecords.Any(pair =>
            !searchManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value));
        bool searchCacheMatch = secretSession.GeneratedFloorCaches.Count == searchCaches.Count && !searchCaches.Any(pair =>
            !secretSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value));
        bool searchReturnMatch = (searchTrace.GetProperty("nativeReturn").GetUInt16() != 0) == searchMove.Moved;
        bool searchMessageMatch = searchMove.Message == (searchMessage.Length == 0 ? null : searchMessage);
        bool searchAllocatorMatch = secretSession.GeneratedFloorNextHandle == searchState.GetProperty("nextHandle").GetUInt16();
        if (!searchReturnMatch || !searchDataMatch || !searchAllocatorMatch || !searchHeapMatch ||
            !searchCacheMatch || !searchMessageMatch)
            throw new InvalidDataException("C2 level-eleven captured Search differs from native gameplay data, RNG, allocator, caches, messages or complete heap.");
        foreach ((string name, ushort action) in new[] { ("south", (ushort)5), ("southeast", (ushort)4) })
        {
            JsonElement blockedTrace = secretRouteRoot.GetProperty(name);
            EpisodeTwoMoveResult blockedMove = secretSession.Move(action);
            Dictionary<ushort, byte[]> blockedRecords = secretSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in secretSession.World.ObjectHandles)
                blockedRecords[pair.Value] = secretSession.World.MapObjects[pair.Key];
            if (blockedTrace.GetProperty("nativeReturn").GetUInt16() != 0 || blockedMove.Moved ||
                !secretSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(searchData.AsSpan(0, 0x6000)) ||
                secretSession.GeneratedFloorNextHandle != searchState.GetProperty("nextHandle").GetUInt16() ||
                blockedRecords.Count != searchRecords.Count || searchRecords.Any(pair =>
                    !blockedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                blockedMove.Message is not null)
                throw new InvalidDataException($"C2 level-eleven blocked {name} step differs from native state or changed floor state.");
        }
        byte[] afterSearchData = secretSession.World.Player.Data.ToArray();
        Dictionary<ushort, byte[]> afterSearchRecords = searchManagedRecords.ToDictionary(pair => pair.Key,
            pair => pair.Value.ToArray());
        ushort? afterSearchNextHandle = secretSession.GeneratedFloorNextHandle;
        try
        {
            _ = secretSession.Move(42);
            throw new InvalidDataException("Repeated C2 level-eleven Search passed its one-capture evidence gate.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains(
                   "C2 level-eleven Search is recovered only once", StringComparison.Ordinal))
        {
            Dictionary<ushort, byte[]> refusedRecords = secretSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in secretSession.World.ObjectHandles)
                refusedRecords[pair.Value] = secretSession.World.MapObjects[pair.Key];
            if (!secretSession.World.Player.Data.AsSpan().SequenceEqual(afterSearchData) ||
                secretSession.GeneratedFloorNextHandle != afterSearchNextHandle ||
                refusedRecords.Count != afterSearchRecords.Count || afterSearchRecords.Any(pair =>
                    !refusedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("Refused repeated C2 level-eleven Search changed floor state.");
        }
        foreach (JsonElement continuationTrace in secretRouteRoot.GetProperty("continuation").EnumerateArray())
        {
        EpisodeTwoMoveResult continuationMove = secretSession.Move(continuationTrace.GetProperty("action").GetUInt16());
        JsonElement continuationState = continuationTrace.GetProperty("state");
        byte[] continuationData = Convert.FromHexString(continuationState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> continuationRecords = continuationState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> continuationManagedRecords = secretSession.World.Player.Items
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in secretSession.World.ObjectHandles)
            continuationManagedRecords[pair.Value] = secretSession.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> continuationCaches = continuationState.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string continuationMessage = string.Join("\n", continuationTrace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        if (!secretSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(continuationData.AsSpan(0, 0x6000)) ||
            secretSession.GeneratedFloorNextHandle != continuationState.GetProperty("nextHandle").GetUInt16() ||
            continuationManagedRecords.Count != continuationRecords.Count || continuationRecords.Any(pair =>
                !continuationManagedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            secretSession.GeneratedFloorCaches.Count != continuationCaches.Count || continuationCaches.Any(pair =>
                !secretSession.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
            continuationMove.Message != (continuationMessage.Length == 0 ? null : continuationMessage))
            throw new InvalidDataException("C2 level-eleven captured movement after the stair-entry route differs from native gameplay data, RNG, allocator, caches, messages or complete heap.");
        }
        Console.WriteLine("PASS C2 level-eleven route and Bull-Man melee: captured approach, Search, blocked actions, four further actions including the Bull-Man bump attack match native gameplay data, RNG, allocator, caches, messages and complete heap; uncaptured inputs refuse.");
    }

    static void ReplayLevelTwelveGeneratedBuilder(NeImage image)
    {
        byte[] compressed = File.ReadAllBytes(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-transition-oracle.json.gz")));
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "709f1386cd9bfc332d9813e7946b4f3c229061fdc812de072dee0e9b52d32c42")
            throw new InvalidDataException("C2 level-twelve transition fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() !=
            "5a11f60f603fc1810eba78a47fdc705697a06e1795436d10aab06a838a0b9bd0")
            throw new InvalidDataException("C2 level-twelve transition fixture targets another executable or native result.");
        JsonElement stages = root.GetProperty("generationStages"), input = stages.GetProperty("input"),
            output = stages.GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray().ToDictionary(a => a.GetProperty("handle").GetUInt16(), a => Convert.FromHexString(a.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var items = new ItemStore(world, image); items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items,
            ItemStore.Read32(expectedData, 0x4f78));
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in generated.ObjectHandles)
            actualRecords[pair.Value] = generated.MapObjects[pair.Key];
        if (!generated.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != output.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) ||
                !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-twelve generated constructor differs from native map, RNG, allocator or complete heap.");
        Console.WriteLine("PASS C2 level-twelve generated constructor: native terrain, fixed-room items, random rooms, creatures, containers, floor items, traps, RNG, allocator and complete heap match.");
    }

    static void ReplayLevelThirteenGeneratedBuilder(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-to-thirteen-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "d52977bb1dcfc6f643dd53a2ac33001056469a3b48cbfd53184d42b0091321ea")
            throw new InvalidDataException("C2 level-thirteen constructor fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("stair").GetProperty("state").GetProperty("sha256").GetString() !=
                "bd60dc40429c0b4e943369a0b3c22d14cbc9a0c89fcee554f871ed68cdb7fc0f")
            throw new InvalidDataException("C2 level-thirteen constructor fixture targets another executable or native result.");
        JsonElement input = root.GetProperty("generationStages").GetProperty("input");
        JsonElement output = root.GetProperty("generationStages").GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        uint seed = ItemStore.Read32(expectedData, 0x4f48 + 13 * 4);
        if (seed != 0xee87675e || ItemStore.Read32(data, 0x4fca) != 0x03c74344)
            throw new InvalidDataException("C2 level-thirteen constructor seed differs from the native stair trace.");
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in generated.ObjectHandles) actualRecords[pair.Value] = generated.MapObjects[pair.Key];
        if (!generated.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != output.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 captured level-thirteen constructor differs from native map, RNG, allocator or complete heap.");
        Console.WriteLine("PASS C2 level-thirteen generated constructor: captured native seed matches map, rooms, creatures, items, traps, RNG, allocator and complete heap.");
    }

    static void ReplayLevelElevenToTwelveStair(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-transition-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, source = root.GetProperty("positionedSource"), expected = root.GetProperty("state");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-eleven stair source has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(new RecoveredEpisodeTwoNewPlayer(data,
            ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), objects, handles);
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        DateTime clock = DateTime.ParseExact("2026-10-18 10:59:28", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => clock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches,
            generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult result = session.Move(10);
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(text => text is not null));
        bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (ItemStore.Word(session.World.Player.Data, 0x0096) != 12 || !result.Moved ||
            result.Message != (expectedMessage.Length == 0 ? null : expectedMessage) ||
            !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            !cachesMatch)
            throw new InvalidDataException("C2 captured level-eleven down stair transition differs from native gameplay state, cache, allocator or complete heap.");
        string firstMovePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-first-move-oracle.json.gz"));
        byte[] firstMoveFixture = File.ReadAllBytes(firstMovePath);
        if (Convert.ToHexStringLower(SHA256.HashData(firstMoveFixture)) !=
            "29fba78f68ca765bf6cd35dc0a0618b111596a4ae8ff2622aff5eeafe2a28c51")
            throw new InvalidDataException("C2 level-twelve first-move fixture bytes changed.");
        using var firstMoveStream = new MemoryStream(firstMoveFixture);
        using var firstMoveGzip = new GZipStream(firstMoveStream, CompressionMode.Decompress);
        using var firstMoveOracle = JsonDocument.Parse(firstMoveGzip);
        JsonElement firstMoveRoot = firstMoveOracle.RootElement;
        JsonElement firstMoveState = firstMoveRoot.GetProperty("state");
        if (firstMoveRoot.GetProperty("sourceFixtureSha256").GetString() !=
                Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) ||
            firstMoveRoot.GetProperty("nativeReturn").GetInt32() != 1 ||
            firstMoveRoot.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 22 ||
            firstMoveRoot.GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 5 ||
            firstMoveRoot.GetProperty("continuation").GetProperty("nativeReturn").GetInt32() != 1 ||
            firstMoveRoot.GetProperty("continuation").GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 20 ||
            firstMoveRoot.GetProperty("continuation").GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 4 ||
            firstMoveRoot.GetProperty("continuation2").GetProperty("nativeReturn").GetInt32() != 1 ||
            firstMoveRoot.GetProperty("continuation2").GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 22 ||
            firstMoveRoot.GetProperty("continuation2").GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 2 ||
            firstMoveRoot.GetProperty("continuation3").GetProperty("nativeReturn").GetInt32() != 1 ||
            firstMoveRoot.GetProperty("continuation3").GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 20 ||
            firstMoveRoot.GetProperty("continuation3").GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 1)
            throw new InvalidDataException("C2 level-twelve first-move fixture references a different transition capture.");
        EpisodeTwoMoveResult firstMove = session.Move(firstMoveRoot.GetProperty("action").GetUInt16());
        byte[] firstMoveData = Convert.FromHexString(firstMoveState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> firstMoveRecords = firstMoveState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualFirstMoveRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualFirstMoveRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> firstMoveCaches = firstMoveState.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        bool firstMoveCachesMatch = session.GeneratedFloorCaches.Count == firstMoveCaches.Count && firstMoveCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (!firstMove.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(firstMoveData.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != firstMoveState.GetProperty("nextHandle").GetUInt16() ||
            actualFirstMoveRecords.Count != firstMoveRecords.Count || firstMoveRecords.Any(pair =>
                !actualFirstMoveRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            !firstMoveCachesMatch)
            throw new InvalidDataException("C2 first level-twelve movement differs from native data, RNG, allocator or complete heap.");
        JsonElement continuationState = firstMoveRoot.GetProperty("continuation").GetProperty("state");
        EpisodeTwoMoveResult continuation = session.Move(firstMoveRoot.GetProperty("continuation").GetProperty("action").GetUInt16());
        byte[] continuationData = Convert.FromHexString(continuationState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> continuationRecords = continuationState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualContinuationRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualContinuationRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> continuationCaches = continuationState.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        bool continuationCachesMatch = session.GeneratedFloorCaches.Count == continuationCaches.Count && continuationCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (!continuation.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(continuationData.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != continuationState.GetProperty("nextHandle").GetUInt16() ||
            actualContinuationRecords.Count != continuationRecords.Count || continuationRecords.Any(pair =>
                !actualContinuationRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            !continuationCachesMatch)
            throw new InvalidDataException("C2 second level-twelve movement differs from native data, RNG, allocator or complete heap.");
        JsonElement continuation2State = firstMoveRoot.GetProperty("continuation2").GetProperty("state");
        EpisodeTwoMoveResult continuation2 = session.Move(firstMoveRoot.GetProperty("continuation2").GetProperty("action").GetUInt16());
        byte[] continuation2Data = Convert.FromHexString(continuation2State.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> continuation2Records = continuation2State.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualContinuation2Records = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualContinuation2Records[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> continuation2Caches = continuation2State.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        bool continuation2CachesMatch = session.GeneratedFloorCaches.Count == continuation2Caches.Count && continuation2Caches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (!continuation2.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(continuation2Data.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != continuation2State.GetProperty("nextHandle").GetUInt16() ||
            actualContinuation2Records.Count != continuation2Records.Count || continuation2Records.Any(pair =>
                !actualContinuation2Records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            !continuation2CachesMatch)
            throw new InvalidDataException("C2 third level-twelve movement differs from native data, RNG, allocator or complete heap.");
        JsonElement continuation3State = firstMoveRoot.GetProperty("continuation3").GetProperty("state");
        EpisodeTwoMoveResult continuation3 = session.Move(firstMoveRoot.GetProperty("continuation3").GetProperty("action").GetUInt16());
        byte[] continuation3Data = Convert.FromHexString(continuation3State.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> continuation3Records = continuation3State.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualContinuation3Records = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualContinuation3Records[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> continuation3Caches = continuation3State.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        bool continuation3CachesMatch = session.GeneratedFloorCaches.Count == continuation3Caches.Count && continuation3Caches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        if (!continuation3.Moved || !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(continuation3Data.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != continuation3State.GetProperty("nextHandle").GetUInt16() ||
            actualContinuation3Records.Count != continuation3Records.Count || continuation3Records.Any(pair =>
                !actualContinuation3Records.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            !continuation3CachesMatch)
            throw new InvalidDataException("C2 fourth level-twelve movement differs from native data, RNG, allocator or complete heap.");
        try
        {
            _ = session.Move(1);
            throw new InvalidDataException("C2 uncaptured level-twelve movement passed its exact continuation gate.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains(
                   "C2 level-twelve movement is recovered only", StringComparison.Ordinal))
        {
            Dictionary<ushort, byte[]> refusedRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
                pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                refusedRecords[pair.Value] = session.World.MapObjects[pair.Key];
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(continuation3Data.AsSpan(0, 0x6000)) ||
                refusedRecords.Count != continuation3Records.Count || continuation3Records.Any(pair =>
                    !refusedRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                session.GeneratedFloorCaches.Count != continuation3Caches.Count || continuation3Caches.Any(pair =>
                    !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 refused uncaptured level-twelve movement after changing the floor.");
        }
        string routePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-to-thirteen-oracle.json.gz"));
        byte[] routeBytes = File.ReadAllBytes(routePath);
        if (Convert.ToHexStringLower(SHA256.HashData(routeBytes)) !=
            "d52977bb1dcfc6f643dd53a2ac33001056469a3b48cbfd53184d42b0091321ea")
            throw new InvalidDataException("C2 level-twelve-to-thirteen route fixture bytes changed.");
        using var routeStream = new MemoryStream(routeBytes);
        using var routeGzip = new GZipStream(routeStream, CompressionMode.Decompress);
        using var routeOracle = JsonDocument.Parse(routeGzip);
        JsonElement route = routeOracle.RootElement;
        session.World.Player.Data[0x4e02] = 100;
        session.World.Player.Data[0x4e04] = 100;
        CompareCapturedLevelTwelveState(session, route.GetProperty("routeSource"), "route source");
        JsonElement[] routeSteps = route.GetProperty("steps").EnumerateArray().ToArray();
        if (routeSteps.Length != 39 || route.GetProperty("routeActions").GetArrayLength() != 39)
            throw new InvalidDataException("C2 captured level-twelve route no longer has 39 movement actions.");
        for (int index = 0; index < routeSteps.Length; index++)
        {
            JsonElement step = routeSteps[index];
            ushort routeAction = route.GetProperty("routeActions")[index].GetUInt16();
            EpisodeTwoMoveResult routeMove;
            try { routeMove = session.Move(routeAction); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 native route step {index + 1} action {routeAction} hit an unrecovered managed path.", exception);
            }
            if (!routeMove.Moved)
                throw new InvalidDataException($"C2 captured level-twelve route step {index + 1} did not move.");
            CompareCapturedLevelTwelveState(session, step.GetProperty("state"), $"route step {index + 1}");
        }
        EpisodeTwoMoveResult down = session.Move(10);
        JsonElement stairState = route.GetProperty("stair").GetProperty("state");
        if (!down.Moved || ItemStore.Word(session.World.Player.Data, 0x0096) != 13)
            throw new InvalidDataException("C2 captured level-twelve down stair did not reach level thirteen.");
        CompareCapturedLevelTwelveState(session, stairState, "level-thirteen stair result");
        byte[] alteredData = data.ToArray(); alteredData[0x4d28] ^= 1;
        var alteredWorld = new RecoveredEpisodeTwoStartWorld(new RecoveredEpisodeTwoNewPlayer(alteredData,
            ItemStore.Word(alteredData, 0x4ef0), records.ToDictionary(pair => pair.Key,
                pair => pair.Value.ToArray())), 64, 64, world.Start,
            objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            handles.ToDictionary(pair => pair.Key, pair => pair.Value));
        var alteredSession = new EpisodeTwoStartSession(image, alteredWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, generatedFloorCaches: caches,
            generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        try
        {
            _ = alteredSession.Move(10);
            throw new InvalidDataException("C2 uncaptured level-eleven stair source passed the level-twelve transition gate.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains(
                   "C2 level-eleven stair actions are recovered only", StringComparison.Ordinal))
        {
            if (!alteredSession.World.Player.Data.AsSpan().SequenceEqual(alteredData) ||
                alteredSession.World.Player.Items.Count != records.Count || records.Any(pair =>
                    !alteredSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) ||
                    !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("Refused uncaptured C2 level-eleven stair action changed the source floor.");
        }
        Console.WriteLine("PASS C2 captured level-eleven and level-twelve dungeon route: level thirteen, 39 movement states, stair result, caches and complete heap match native.");
    }

    static void CompareCapturedLevelTwelveState(EpisodeTwoStartSession session, JsonElement expected, string label)
    {
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
        int dataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            session.World.Player.Data[index] != expectedData[index], -1);
        ushort recordDifference = expectedRecords.FirstOrDefault(pair =>
            !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)).Key;
        if (dataDifference >= 0 || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || recordDifference != 0 || !cachesMatch)
            throw new InvalidDataException($"C2 {label} differs from native: data {dataDifference:x4} " +
                $"(actual { (dataDifference < 0 ? 0 : session.World.Player.Data[dataDifference]):x2}, expected {(dataDifference < 0 ? 0 : expectedData[dataDifference]):x2}), " +
                $"record 0x{recordDifference:x4}, handles {session.GeneratedFloorNextHandle}/{expected.GetProperty("nextHandle").GetUInt16()}, caches {cachesMatch}.");
    }

    static void ReplayLevelThirteenFirstMoves(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-first-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "aab9c340010fb1bd511c789da6f8bca1f9e4ca70ccef1227e43932c292160ae9")
            throw new InvalidDataException("C2 level-thirteen first-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, source = root.GetProperty("source");
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("actions").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-thirteen movement fixture targets another executable or action set.");
        foreach (JsonElement action in root.GetProperty("actions").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, source);
            EpisodeTwoMoveResult result = session.Move(action.GetProperty("action").GetUInt16());
            if (action.GetProperty("nativeReturn").GetInt32() != 1 || !result.Moved || result.Message is not null ||
                action.GetProperty("statusDelta").GetArrayLength() != 0)
                throw new InvalidDataException($"C2 level-thirteen first action {action.GetProperty("action").GetUInt16()} changed its native move/message result.");
            CompareCapturedLevelTwelveState(session, action.GetProperty("state"),
                $"level-thirteen first action {action.GetProperty("action").GetUInt16()}");
        }
        Console.WriteLine("PASS C2 level-thirteen first movement: all eight native directions match gameplay data, RNG, allocator, cache and complete heap; later actions remain guarded.");
    }

    static EpisodeTwoStartSession CreateCapturedLevelThirteenSession(NeImage image, JsonElement source)
    {
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-thirteen source has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(new RecoveredEpisodeTwoNewPlayer(data,
            ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), objects, handles);
        return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, generatedFloorCaches: caches,
            generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
    }

    static void ReplayLevelThirteenSecondMoves(NeImage image)
    {
        string firstPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-first-moves-oracle.json.gz"));
        byte[] firstBytes = File.ReadAllBytes(firstPath);
        if (Convert.ToHexStringLower(SHA256.HashData(firstBytes)) !=
            "aab9c340010fb1bd511c789da6f8bca1f9e4ca70ccef1227e43932c292160ae9")
            throw new InvalidDataException("C2 level-thirteen first-move fixture bytes changed before second-move replay.");
        using var firstStream = new MemoryStream(firstBytes);
        using var firstGzip = new GZipStream(firstStream, CompressionMode.Decompress);
        using var firstOracle = JsonDocument.Parse(firstGzip);
        JsonElement firstRoot = firstOracle.RootElement;

        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-second-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "72205d8ef8a51e2e40f3105204805ebe0dca777bfb4df6a05b4b2cb83cc6695f")
            throw new InvalidDataException("C2 level-thirteen second-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(firstBytes)) ||
            root.GetProperty("branches").GetArrayLength() != 64)
            throw new InvalidDataException("C2 level-thirteen second-move fixture targets another executable or first-move capture.");
        Dictionary<byte, JsonElement> parents = firstRoot.GetProperty("actions").EnumerateArray()
            .ToDictionary(action => action.GetProperty("action").GetByte(), action => action.GetProperty("state"));
        foreach (JsonElement branch in root.GetProperty("branches").EnumerateArray())
        {
            byte firstAction = branch.GetProperty("firstAction").GetByte();
            byte action = branch.GetProperty("action").GetByte();
            var session = CreateCapturedLevelThirteenSession(image, parents[firstAction]);
            EpisodeTwoMoveResult result = session.Move(action);
            if (branch.GetProperty("nativeReturn").GetInt32() != 1 || !result.Moved || result.Message is not null ||
                branch.GetProperty("statusDelta").GetArrayLength() != 0)
                throw new InvalidDataException($"C2 level-thirteen second action {firstAction}/{action} changed its native move/message result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen second action {firstAction}/{action}");
        }
        Console.WriteLine("PASS C2 level-thirteen second movement: all 64 native branches match.");
    }

    static void ReplayLevelThirteenThirdMoves(NeImage image)
    {
        string secondPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-second-moves-oracle.json.gz"));
        byte[] secondBytes = File.ReadAllBytes(secondPath);
        if (Convert.ToHexStringLower(SHA256.HashData(secondBytes)) !=
            "72205d8ef8a51e2e40f3105204805ebe0dca777bfb4df6a05b4b2cb83cc6695f")
            throw new InvalidDataException("C2 level-thirteen second-move fixture bytes changed before third-move replay.");
        using var secondStream = new MemoryStream(secondBytes);
        using var secondGzip = new GZipStream(secondStream, CompressionMode.Decompress);
        using var secondOracle = JsonDocument.Parse(secondGzip);
        JsonElement secondRoot = secondOracle.RootElement;

        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-third-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "6f1c62033e0ca7040d2212183d589b7e245d1878b86370f16f479254e1c9d784")
            throw new InvalidDataException("C2 level-thirteen third-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(secondBytes)) ||
            root.GetProperty("branches").GetArrayLength() != 512)
            throw new InvalidDataException("C2 level-thirteen third-move fixture targets another executable or second-move capture.");
        Dictionary<(byte First, byte Second), JsonElement> parents = secondRoot.GetProperty("branches").EnumerateArray()
            .ToDictionary(branch => (branch.GetProperty("firstAction").GetByte(), branch.GetProperty("action").GetByte()),
                branch => branch.GetProperty("state"));
        bool fourthActionRefused = false;
        foreach (JsonElement branch in root.GetProperty("branches").EnumerateArray())
        {
            byte firstAction = branch.GetProperty("firstAction").GetByte();
            byte secondAction = branch.GetProperty("secondAction").GetByte();
            byte action = branch.GetProperty("action").GetByte();
            var session = CreateCapturedLevelThirteenSession(image, parents[(firstAction, secondAction)]);
            EpisodeTwoMoveResult result = session.Move(action);
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() == 1;
            if (result.Moved != nativeMoved || result.Message is not null || branch.GetProperty("statusDelta").GetArrayLength() != 0)
                throw new InvalidDataException($"C2 level-thirteen third action {firstAction}/{secondAction}/{action} changed its native move/message result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen third action {firstAction}/{secondAction}/{action}");
            if (nativeMoved && !fourthActionRefused)
            {
                try
                {
                    _ = session.Move(1);
                    throw new InvalidDataException("C2 uncaptured level-thirteen fourth action passed its continuation gate.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                        "unchanged refused level-thirteen fourth action");
                    fourthActionRefused = true;
                }
            }
        }
        if (!fourthActionRefused)
            throw new InvalidDataException("No successful C2 level-thirteen third branch exercised the fourth-action refusal gate.");
        Console.WriteLine("PASS C2 level-thirteen third movement: all 512 native branches, including 53 blocked moves, match; uncaptured fourth action refuses unchanged.");
    }

    static void ReplayLevelThirteenFourthMoves(NeImage image)
    {
        string sourcePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-third-moves-oracle.json.gz"));
        byte[] sourceBytes = File.ReadAllBytes(sourcePath);
        if (Convert.ToHexStringLower(SHA256.HashData(sourceBytes)) !=
            "6f1c62033e0ca7040d2212183d589b7e245d1878b86370f16f479254e1c9d784")
            throw new InvalidDataException("C2 level-thirteen third-move fixture changed before fourth-move replay.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-fourth-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "ae9ab7ad8122784f6a6b9cda44e70e0ac6ee3e2e3fbe85a804657daf720a52f6")
            throw new InvalidDataException("C2 level-thirteen fourth-move fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, parent = root.GetProperty("parent");
        JsonElement state = parent.GetProperty("state");
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(sourceBytes)) ||
            parent.GetProperty("firstAction").GetByte() != 7 || parent.GetProperty("secondAction").GetByte() != 8 ||
            parent.GetProperty("thirdAction").GetByte() != 8 || root.GetProperty("branches").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-thirteen fourth-move fixture targets another native frontier.");
        foreach (JsonElement branch in root.GetProperty("branches").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, state);
            ushort action = branch.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult result = session.Move(action);
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() == 1;
            if (result.Moved != nativeMoved || result.Message is not null)
                throw new InvalidDataException($"C2 level-thirteen fourth action 7/8/8/{action} changed its native move/message result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"), $"level-thirteen fourth action 7/8/8/{action}");
        }
        string fifthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-fifth-moves-oracle.json.gz"));
        byte[] fifthBytes = File.ReadAllBytes(fifthPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fifthBytes)) !=
            "7efe8e7b7df2bc365a3799d3bc93a090c40c1fe204ddf0d243da52aa2e783a93")
            throw new InvalidDataException("C2 level-thirteen fifth-move fixture bytes changed.");
        using var fifthStream = new MemoryStream(fifthBytes);
        using var fifthGzip = new GZipStream(fifthStream, CompressionMode.Decompress);
        using var fifthOracle = JsonDocument.Parse(fifthGzip);
        JsonElement fifthRoot = fifthOracle.RootElement;
        if (fifthRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            fifthRoot.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(compressed)) ||
            fifthRoot.GetProperty("frontiers").GetArrayLength() != 3)
            throw new InvalidDataException("C2 level-thirteen fifth-move fixture targets another native frontier.");
        string sixthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-sixth-moves-oracle.json.gz"));
        byte[] sixthBytes = File.ReadAllBytes(sixthPath);
        if (Convert.ToHexStringLower(SHA256.HashData(sixthBytes)) !=
            "d6309f2d3359a77ca7acf5d8bbfdc4e2850e4e03bcd07cb5e7c81cdc82548c7d")
            throw new InvalidDataException("C2 level-thirteen sixth-move fixture bytes changed.");
        using var sixthStream = new MemoryStream(sixthBytes);
        using var sixthGzip = new GZipStream(sixthStream, CompressionMode.Decompress);
        using var sixthOracle = JsonDocument.Parse(sixthGzip);
        JsonElement sixthRoot = sixthOracle.RootElement;
        if (sixthRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            sixthRoot.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(fifthBytes)) ||
            sixthRoot.GetProperty("frontiers").GetArrayLength() != 18)
            throw new InvalidDataException("C2 level-thirteen sixth-move fixture targets another native frontier.");
        string seventhPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-seventh-moves-oracle.json.gz"));
        byte[] seventhBytes = File.ReadAllBytes(seventhPath);
        if (Convert.ToHexStringLower(SHA256.HashData(seventhBytes)) !=
            "4d6ea6354a93a1d2ad43dbc928f12a01bda3d00457afade0471ffa9d961bbc73")
            throw new InvalidDataException("C2 level-thirteen seventh-move fixture bytes changed.");
        using var seventhStream = new MemoryStream(seventhBytes);
        using var seventhGzip = new GZipStream(seventhStream, CompressionMode.Decompress);
        using var seventhOracle = JsonDocument.Parse(seventhGzip);
        JsonElement seventhRoot = seventhOracle.RootElement;
        if (seventhRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            seventhRoot.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(sixthBytes)) ||
            seventhRoot.GetProperty("frontiers").GetArrayLength() != 105)
            throw new InvalidDataException("C2 level-thirteen seventh-move fixture targets another native frontier.");
        foreach (JsonElement frontier in fifthRoot.GetProperty("frontiers").EnumerateArray())
        {
            byte fourthAction = frontier.GetProperty("fourthAction").GetByte();
            JsonElement matchingFourth = root.GetProperty("branches").EnumerateArray().Single(branch =>
                branch.GetProperty("action").GetByte() == fourthAction);
            JsonElement sourceState = matchingFourth.GetProperty("state");
            if (matchingFourth.GetProperty("nativeReturn").GetInt32() != 1 ||
                frontier.GetProperty("source").GetProperty("sha256").GetString() != sourceState.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-thirteen fifth frontier {fourthAction} differs from its fourth-move result.");
            foreach (JsonElement branch in frontier.GetProperty("branches").EnumerateArray())
            {
                var session = CreateCapturedLevelThirteenSession(image, state);
                EpisodeTwoMoveResult fourth = session.Move(fourthAction);
                if (!fourth.Moved)
                    throw new InvalidDataException($"C2 level-thirteen fourth action {fourthAction} stopped moving before its fifth frontier.");
                CompareCapturedLevelTwelveState(session, sourceState, $"level-thirteen fifth frontier after {fourthAction}");
                ushort action = branch.GetProperty("action").GetUInt16();
                EpisodeTwoMoveResult fifth = session.Move(action);
                if (fifth.Moved != (branch.GetProperty("nativeReturn").GetInt32() == 1) || fifth.Message is not null)
                    throw new InvalidDataException($"C2 level-thirteen fifth action {fourthAction}/{action} changed its native move/message result.");
                CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                    $"level-thirteen fifth action {fourthAction}/{action}");
                if (fifth.Moved)
                {
                    JsonElement sixthFrontier = sixthRoot.GetProperty("frontiers").EnumerateArray().Single(candidate =>
                        candidate.GetProperty("fourthAction").GetByte() == fourthAction &&
                        candidate.GetProperty("fifthAction").GetByte() == action);
                    JsonElement sixthSource = sixthFrontier.GetProperty("source");
                    if (sixthSource.GetProperty("sha256").GetString() != branch.GetProperty("state").GetProperty("sha256").GetString())
                        throw new InvalidDataException($"C2 level-thirteen sixth frontier {fourthAction}/{action} differs from its fifth-move result.");
                    foreach (JsonElement sixthBranch in sixthFrontier.GetProperty("branches").EnumerateArray())
                    {
                        var sixthSession = CreateCapturedLevelThirteenSession(image, state);
                        if (!sixthSession.Move(fourthAction).Moved || !sixthSession.Move(action).Moved)
                            throw new InvalidDataException($"C2 level-thirteen sixth frontier {fourthAction}/{action} stopped moving during replay.");
                        CompareCapturedLevelTwelveState(sixthSession, sixthSource,
                            $"level-thirteen sixth frontier {fourthAction}/{action}");
                        ushort sixthAction = sixthBranch.GetProperty("action").GetUInt16();
                        EpisodeTwoMoveResult sixth = sixthSession.Move(sixthAction);
                        if (sixth.Moved != (sixthBranch.GetProperty("nativeReturn").GetInt32() == 1) || sixth.Message is not null)
                            throw new InvalidDataException($"C2 level-thirteen sixth action {fourthAction}/{action}/{sixthAction} changed its native move/message result.");
                        CompareCapturedLevelTwelveState(sixthSession, sixthBranch.GetProperty("state"),
                            $"level-thirteen sixth action {fourthAction}/{action}/{sixthAction}");
                        if (sixth.Moved)
                        {
                            JsonElement seventhFrontier = seventhRoot.GetProperty("frontiers").EnumerateArray().Single(candidate =>
                                candidate.GetProperty("fourthAction").GetByte() == fourthAction &&
                                candidate.GetProperty("fifthAction").GetByte() == action &&
                                candidate.GetProperty("sixthAction").GetByte() == sixthAction);
                            JsonElement seventhSource = seventhFrontier.GetProperty("source");
                            if (seventhSource.GetProperty("sha256").GetString() != sixthBranch.GetProperty("state").GetProperty("sha256").GetString())
                                throw new InvalidDataException($"C2 level-thirteen seventh frontier {fourthAction}/{action}/{sixthAction} differs from its sixth-move result.");
                            foreach (JsonElement seventhBranch in seventhFrontier.GetProperty("branches").EnumerateArray())
                            {
                                var seventhSession = CreateCapturedLevelThirteenSession(image, state);
                                if (!seventhSession.Move(fourthAction).Moved || !seventhSession.Move(action).Moved ||
                                    !seventhSession.Move(sixthAction).Moved)
                                    throw new InvalidDataException($"C2 level-thirteen seventh frontier {fourthAction}/{action}/{sixthAction} stopped during prefix replay.");
                                CompareCapturedLevelTwelveState(seventhSession, seventhSource,
                                    $"level-thirteen seventh frontier {fourthAction}/{action}/{sixthAction}");
                                ushort seventhAction = seventhBranch.GetProperty("action").GetUInt16();
                                EpisodeTwoMoveResult seventh = seventhSession.Move(seventhAction);
                                if (seventh.Moved != (seventhBranch.GetProperty("nativeReturn").GetInt32() == 1) || seventh.Message is not null)
                                    throw new InvalidDataException($"C2 level-thirteen seventh action {fourthAction}/{action}/{sixthAction}/{seventhAction} changed its native move/message result.");
                                CompareCapturedLevelTwelveState(seventhSession, seventhBranch.GetProperty("state"),
                                    $"level-thirteen seventh action {fourthAction}/{action}/{sixthAction}/{seventhAction}");
                                try
                                {
                                    _ = seventhSession.Move(1);
                                    throw new InvalidDataException("C2 uncaptured level-thirteen eighth action passed its continuation gate.");
                                }
                                catch (NotSupportedException exception) when (exception.Message.Contains(
                                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                                {
                                    CompareCapturedLevelTwelveState(seventhSession, seventhBranch.GetProperty("state"),
                                        $"unchanged refused level-thirteen eighth action after {fourthAction}/{action}/{sixthAction}/{seventhAction}");
                                }
                            }
                            continue;
                        }
                        try
                        {
                            _ = sixthSession.Move(1);
                            throw new InvalidDataException("C2 uncaptured level-thirteen seventh action passed its continuation gate after a blocked sixth action.");
                        }
                        catch (NotSupportedException exception) when (exception.Message.Contains(
                                   "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                        {
                            CompareCapturedLevelTwelveState(sixthSession, sixthBranch.GetProperty("state"),
                                $"unchanged refused level-thirteen seventh action after blocked sixth action {fourthAction}/{action}/{sixthAction}");
                        }
                    }
                    continue;
                }
                try
                {
                    _ = session.Move(1);
                    throw new InvalidDataException("C2 uncaptured level-thirteen sixth action passed its continuation gate after a blocked fifth action.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                        $"unchanged refused level-thirteen sixth action after blocked fifth action {fourthAction}/{action}");
                }
            }
        }
        Console.WriteLine("PASS C2 level-thirteen fourth through seventh movement: eight fourth, 24 fifth, 144 sixth and 840 seventh branches match; eighth actions refuse unchanged.");
    }

    static void ReplayLevelThirteenSearch(NeImage image)
    {
        string sourcePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-third-moves-oracle.json.gz"));
        byte[] sourceBytes = File.ReadAllBytes(sourcePath);
        if (Convert.ToHexStringLower(SHA256.HashData(sourceBytes)) !=
            "6f1c62033e0ca7040d2212183d589b7e245d1878b86370f16f479254e1c9d784")
            throw new InvalidDataException("C2 level-thirteen Search source fixture changed.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "c4e2e539cfb9380a18669e96f4fe39d514d31d1d9757f4e5c76c17febf9f3080")
            throw new InvalidDataException("C2 level-thirteen Search fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, source = root.GetProperty("source");
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(sourceBytes)) ||
            root.GetProperty("action").GetUInt16() != 42 || root.GetProperty("nativeReturn").GetInt32() != 1)
            throw new InvalidDataException("C2 level-thirteen Search fixture targets another executable or route state.");
        var session = CreateCapturedLevelThirteenSession(image, source);
        _ = session.Move(42);
        CompareCapturedLevelTwelveState(session, root.GetProperty("state"), "level-thirteen Search from 7/8/8");
        Console.WriteLine("PASS C2 level-thirteen Search matches native.");
    }

    static void ReplayLevelThirteenSearchAfterFirstMove(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "7aec529e53627db09929b066e99355984d35eb3d63a35ddd194d6070ad464da0")
            throw new InvalidDataException("C2 level-thirteen first-move Search fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("action").GetUInt16() != 42 || root.GetProperty("nativeReturn").GetInt32() != 1 ||
            root.GetProperty("sourceFixtureSha256").GetString() !=
                "aab9c340010fb1bd511c789da6f8bca1f9e4ca70ccef1227e43932c292160ae9")
            throw new InvalidDataException("C2 level-thirteen first-move Search fixture targets another executable or source.");
        var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
        EpisodeTwoMoveResult first = session.Move(1);
        if (!first.Moved || first.Message is not null)
            throw new InvalidDataException("C2 level-thirteen northward first movement changed its native result.");
        CompareCapturedLevelTwelveState(session, root.GetProperty("source"), "level-thirteen first-move Search source");
        _ = session.Move(42);
        CompareCapturedLevelTwelveState(session, root.GetProperty("state"), "level-thirteen Search after first movement");
        string movesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-moves-oracle.json.gz"));
        byte[] movesCompressed = File.ReadAllBytes(movesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(movesCompressed)) !=
            "565949cc45cccfdc646f2f7b0e8b41719dbb7eaca2b1b0da19b537223919688e")
            throw new InvalidDataException("C2 alternate level-thirteen Search movement fixture bytes changed.");
        using var movesStream = new MemoryStream(movesCompressed);
        using var movesGzip = new GZipStream(movesStream, CompressionMode.Decompress);
        using var movesOracle = JsonDocument.Parse(movesGzip);
        JsonElement movesRoot = movesOracle.RootElement;
        if (movesRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            movesRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "7aec529e53627db09929b066e99355984d35eb3d63a35ddd194d6070ad464da0" ||
            movesRoot.GetProperty("branches").GetArrayLength() != 8)
            throw new InvalidDataException("C2 alternate level-thirteen Search movement fixture targets another executable or source.");
        foreach (JsonElement branch in movesRoot.GetProperty("branches").EnumerateArray())
        {
            if (branch.GetProperty("nativeReturn").GetInt32() != 1 ||
                branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 22)
                throw new InvalidDataException("C2 alternate level-thirteen Search movement native branch changed.");
            var branchSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
            _ = branchSession.Move(1);
            _ = branchSession.Move(42);
            CompareCapturedLevelTwelveState(branchSession, root.GetProperty("state"),
                "alternate level-thirteen Search movement source");
            EpisodeTwoMoveResult movement = branchSession.Move(branch.GetProperty("action").GetUInt16());
            if (!movement.Moved || movement.Message is not null)
                throw new InvalidDataException($"C2 alternate level-thirteen Search action {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                $"alternate level-thirteen Search action {branch.GetProperty("action").GetUInt16()}");
        }
        string northPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-north-oracle.json.gz"));
        byte[] northCompressed = File.ReadAllBytes(northPath);
        if (Convert.ToHexStringLower(SHA256.HashData(northCompressed)) !=
            "532ad62d9b6c11051de67b45e84dcfc0a714cdeeff3e4a1602dedc91312881d7")
            throw new InvalidDataException("C2 alternate level-thirteen north-frontier fixture bytes changed.");
        using var northStream = new MemoryStream(northCompressed);
        using var northGzip = new GZipStream(northStream, CompressionMode.Decompress);
        using var northOracle = JsonDocument.Parse(northGzip);
        JsonElement northRoot = northOracle.RootElement;
        if (northRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            northRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "565949cc45cccfdc646f2f7b0e8b41719dbb7eaca2b1b0da19b537223919688e" ||
            northRoot.GetProperty("branches").GetArrayLength() != 8)
            throw new InvalidDataException("C2 alternate level-thirteen north-frontier fixture targets another executable or source.");
        foreach (JsonElement branch in northRoot.GetProperty("branches").EnumerateArray())
        {
            var branchSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
            _ = branchSession.Move(1);
            _ = branchSession.Move(42);
            _ = branchSession.Move(1);
            CompareCapturedLevelTwelveState(branchSession, northRoot.GetProperty("source"),
                "alternate level-thirteen Search north-frontier source");
            EpisodeTwoMoveResult movement = branchSession.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 alternate level-thirteen north-frontier action {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                $"alternate level-thirteen Search north-frontier action {branch.GetProperty("action").GetUInt16()}");
            if (!nativeMoved)
            {
                try
                {
                    _ = branchSession.Move(branch.GetProperty("action").GetUInt16());
                    throw new InvalidDataException("C2 alternate level-thirteen blocked action repeated from a spent fingerprint.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                        "unchanged refused repeated blocked action after alternate level-thirteen north frontier");
                }
            }
        }
        string secondMovesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-second-moves-oracle.json.gz"));
        byte[] secondMovesCompressed = File.ReadAllBytes(secondMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(secondMovesCompressed)) !=
            "813a1496cc4b1b5ccc713a86c34271f46ab788508c2f5f403eb3aacd4bda0364")
            throw new InvalidDataException("C2 alternate level-thirteen second-frontier fixture bytes changed.");
        using var secondMovesStream = new MemoryStream(secondMovesCompressed);
        using var secondMovesGzip = new GZipStream(secondMovesStream, CompressionMode.Decompress);
        using var secondMovesOracle = JsonDocument.Parse(secondMovesGzip);
        JsonElement secondMovesRoot = secondMovesOracle.RootElement;
        if (secondMovesRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            secondMovesRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "532ad62d9b6c11051de67b45e84dcfc0a714cdeeff3e4a1602dedc91312881d7" ||
            secondMovesRoot.GetProperty("parents").GetArrayLength() != 5)
            throw new InvalidDataException("C2 alternate level-thirteen second-frontier fixture targets another executable or source.");
        foreach (JsonElement parent in secondMovesRoot.GetProperty("parents").EnumerateArray())
        foreach (JsonElement branch in parent.GetProperty("branches").EnumerateArray())
        {
            var branchSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
            _ = branchSession.Move(1);
            _ = branchSession.Move(42);
            _ = branchSession.Move(1);
            _ = branchSession.Move(parent.GetProperty("parentAction").GetUInt16());
            CompareCapturedLevelTwelveState(branchSession, parent.GetProperty("source"),
                $"alternate level-thirteen second-frontier source after {parent.GetProperty("parentAction").GetUInt16()}");
            EpisodeTwoMoveResult movement = branchSession.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 alternate level-thirteen second-frontier action {parent.GetProperty("parentAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                $"alternate level-thirteen second-frontier action {parent.GetProperty("parentAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()}");
            if (!nativeMoved)
            {
                try
                {
                    _ = branchSession.Move(branch.GetProperty("action").GetUInt16());
                    throw new InvalidDataException("C2 alternate level-thirteen blocked action repeated from a spent second-frontier fingerprint.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                        "unchanged refused repeated blocked action after alternate level-thirteen second frontier");
                }
            }
        }
        string thirdMovesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-third-moves-oracle.json.gz"));
        byte[] thirdMovesCompressed = File.ReadAllBytes(thirdMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(thirdMovesCompressed)) !=
            "8ba5ee041f5307f4ff01f5907a6690ae7d2c5cc312c37180e176d1fb104e2ec5")
            throw new InvalidDataException("C2 alternate level-thirteen third-frontier fixture bytes changed.");
        using var thirdMovesStream = new MemoryStream(thirdMovesCompressed);
        using var thirdMovesGzip = new GZipStream(thirdMovesStream, CompressionMode.Decompress);
        using var thirdMovesOracle = JsonDocument.Parse(thirdMovesGzip);
        JsonElement thirdMovesRoot = thirdMovesOracle.RootElement;
        if (thirdMovesRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            thirdMovesRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "813a1496cc4b1b5ccc713a86c34271f46ab788508c2f5f403eb3aacd4bda0364" ||
            thirdMovesRoot.GetProperty("parents").GetArrayLength() != 34)
            throw new InvalidDataException("C2 alternate level-thirteen third-frontier fixture targets another executable or source.");
        foreach (JsonElement parent in thirdMovesRoot.GetProperty("parents").EnumerateArray())
        foreach (JsonElement branch in parent.GetProperty("branches").EnumerateArray())
        {
            var branchSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
            _ = branchSession.Move(1);
            _ = branchSession.Move(42);
            _ = branchSession.Move(1);
            _ = branchSession.Move(parent.GetProperty("parentAction").GetUInt16());
            _ = branchSession.Move(parent.GetProperty("action").GetUInt16());
            CompareCapturedLevelTwelveState(branchSession, parent.GetProperty("source"),
                $"alternate level-thirteen third-frontier source {parent.GetProperty("parentAction").GetUInt16()}/{parent.GetProperty("action").GetUInt16()}");
            EpisodeTwoMoveResult movement = branchSession.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 alternate level-thirteen third-frontier action {parent.GetProperty("parentAction").GetUInt16()}/{parent.GetProperty("action").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                $"alternate level-thirteen third-frontier action {parent.GetProperty("parentAction").GetUInt16()}/{parent.GetProperty("action").GetUInt16()}/{branch.GetProperty("action").GetUInt16()}");
            if (!nativeMoved)
            {
                try
                {
                    _ = branchSession.Move(branch.GetProperty("action").GetUInt16());
                    throw new InvalidDataException("C2 alternate level-thirteen blocked action repeated from a spent third-frontier fingerprint.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                        "unchanged refused repeated blocked action after alternate level-thirteen third frontier");
                }
            }
        }
        string fourthMovesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-fourth-moves-oracle.json.gz"));
        byte[] fourthMovesCompressed = File.ReadAllBytes(fourthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fourthMovesCompressed)) !=
            "3f80d71c049cee2985cb938e83487e4c5fde4bd21138f8b7a67b69004ab1becf")
            throw new InvalidDataException("C2 alternate level-thirteen fourth-frontier fixture bytes changed.");
        using var fourthMovesStream = new MemoryStream(fourthMovesCompressed);
        using var fourthMovesGzip = new GZipStream(fourthMovesStream, CompressionMode.Decompress);
        using var fourthMovesOracle = JsonDocument.Parse(fourthMovesGzip);
        JsonElement fourthMovesRoot = fourthMovesOracle.RootElement;
        if (fourthMovesRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            fourthMovesRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "8ba5ee041f5307f4ff01f5907a6690ae7d2c5cc312c37180e176d1fb104e2ec5" ||
            fourthMovesRoot.GetProperty("parents").GetArrayLength() != 192)
            throw new InvalidDataException("C2 alternate level-thirteen fourth-frontier fixture targets another executable or source.");
        foreach (JsonElement parent in fourthMovesRoot.GetProperty("parents").EnumerateArray())
        foreach (JsonElement branch in parent.GetProperty("branches").EnumerateArray())
        {
            var branchSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
            _ = branchSession.Move(1);
            _ = branchSession.Move(42);
            _ = branchSession.Move(1);
            _ = branchSession.Move(parent.GetProperty("parentAction").GetUInt16());
            _ = branchSession.Move(parent.GetProperty("action").GetUInt16());
            _ = branchSession.Move(parent.GetProperty("sourceAction").GetUInt16());
            CompareCapturedLevelTwelveState(branchSession, parent.GetProperty("source"),
                $"alternate level-thirteen fourth-frontier source {parent.GetProperty("parentAction").GetUInt16()}/{parent.GetProperty("action").GetUInt16()}/{parent.GetProperty("sourceAction").GetUInt16()}");
            EpisodeTwoMoveResult movement = branchSession.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 alternate level-thirteen fourth-frontier action {parent.GetProperty("parentAction").GetUInt16()}/{parent.GetProperty("action").GetUInt16()}/{parent.GetProperty("sourceAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                $"alternate level-thirteen fourth-frontier action {parent.GetProperty("parentAction").GetUInt16()}/{parent.GetProperty("action").GetUInt16()}/{parent.GetProperty("sourceAction").GetUInt16()}/{branch.GetProperty("action").GetUInt16()}");
            if (!nativeMoved)
            {
                try
                {
                    _ = branchSession.Move(branch.GetProperty("action").GetUInt16());
                    throw new InvalidDataException("C2 alternate level-thirteen blocked action repeated from a spent fourth-frontier fingerprint.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains(
                           "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                        "unchanged refused repeated blocked action after alternate level-thirteen fourth frontier");
                }
            }
        }
        string stairwardPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-stairward-frontier-oracle.json.gz"));
        byte[] stairwardCompressed = File.ReadAllBytes(stairwardPath);
        if (Convert.ToHexStringLower(SHA256.HashData(stairwardCompressed)) !=
            "abce7fb56633d8c0fa76046a029d4e01f14d3a39211da6c1ffcfc16f352b9679")
            throw new InvalidDataException("C2 alternate level-thirteen stairward-frontier fixture bytes changed.");
        using var stairwardStream = new MemoryStream(stairwardCompressed);
        using var stairwardGzip = new GZipStream(stairwardStream, CompressionMode.Decompress);
        using var stairwardOracle = JsonDocument.Parse(stairwardGzip);
        JsonElement stairwardRoot = stairwardOracle.RootElement;
        JsonElement stairwardFrontiers = stairwardRoot.GetProperty("frontiers");
        if (stairwardRoot.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            stairwardRoot.GetProperty("sourceFixtureSha256").GetString() !=
                "3f80d71c049cee2985cb938e83487e4c5fde4bd21138f8b7a67b69004ab1becf" ||
            stairwardFrontiers.GetArrayLength() != 76 || stairwardRoot.GetProperty("stairResult").ValueKind != JsonValueKind.Null)
            throw new InvalidDataException("C2 alternate level-thirteen stairward fixture targets another executable, source, or route extent.");
        foreach (JsonElement frontier in stairwardFrontiers.EnumerateArray())
        {
            if (frontier.GetProperty("branches").GetArrayLength() != 8)
                throw new InvalidDataException("C2 alternate level-thirteen stairward frontier is incomplete.");
            foreach (JsonElement branch in frontier.GetProperty("branches").EnumerateArray())
            {
                JsonElement pathActions = frontier.GetProperty("pathActions");
                if (pathActions.GetArrayLength() >= 55) continue;
                var branchSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("entry"));
                for (int pathIndex = 0; pathIndex < pathActions.GetArrayLength(); pathIndex++)
                {
                    try { _ = branchSession.Move(pathActions[pathIndex].GetUInt16()); }
                    catch (NotSupportedException exception) when (exception.Message.Contains(
                               "C2 movement day rollover with active time effects", StringComparison.Ordinal))
                    {
                        throw new InvalidDataException($"Native stairward route crossed the unrecovered timed-effect rollover at path step {pathIndex}, action {pathActions[pathIndex].GetUInt16()}.", exception);
                    }
                }
                CompareCapturedLevelTwelveState(branchSession, frontier.GetProperty("source"),
                    "alternate level-thirteen stairward frontier source");
                EpisodeTwoMoveResult movement = branchSession.Move(branch.GetProperty("action").GetUInt16());
                byte[] nativeSourceData = Convert.FromHexString(frontier.GetProperty("source").GetProperty("dataSegment").GetString()!);
                byte[] nativeResultData = Convert.FromHexString(branch.GetProperty("state").GetProperty("dataSegment").GetString()!);
                bool nativeMoved = nativeSourceData[0x4e23] != nativeResultData[0x4e23] ||
                    nativeSourceData[0x4e22] != nativeResultData[0x4e22];
                string nativeMessage = string.Join("\n", branch.GetProperty("messages").EnumerateArray()
                    .Select(message => message[1].GetString() ?? throw new InvalidDataException(
                        "C2 alternate level-thirteen stairward fixture has a null native status message.")));
                if (movement.Moved != nativeMoved || movement.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                    throw new InvalidDataException($"C2 alternate level-thirteen stairward route {string.Join('/', frontier.GetProperty("pathActions").EnumerateArray().Select(item => item.GetUInt16()))}, action {branch.GetProperty("action").GetUInt16()} returned moved={movement.Moved}, native={nativeMoved}, message={movement.Message ?? "<none>"}, nativeMessage={nativeMessage}.");
                CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                    $"alternate level-thirteen stairward action {branch.GetProperty("action").GetUInt16()}");
                if (!nativeMoved)
                {
                    try
                    {
                        _ = branchSession.Move(branch.GetProperty("action").GetUInt16());
                        throw new InvalidDataException("C2 alternate level-thirteen blocked stairward action repeated from a spent fingerprint.");
                    }
                    catch (NotSupportedException exception) when (exception.Message.Contains(
                               "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
                    {
                        CompareCapturedLevelTwelveState(branchSession, branch.GetProperty("state"),
                            "unchanged refused repeated blocked stairward action");
                    }
                }
            }
        }
        JsonElement rolloverFrontier = stairwardFrontiers[31];
        JsonElement rolloverBranch = rolloverFrontier.GetProperty("branches").EnumerateArray()
            .First(branch => branch.GetProperty("action").GetInt32() == 1);
        byte[] boundaryData = Convert.FromHexString(rolloverBranch.GetProperty("state").GetProperty("dataSegment").GetString()!);
        if (BinaryPrimitives.ReadUInt32LittleEndian(boundaryData.AsSpan(0x3d0a)) != 4201 ||
            boundaryData[0x4d5f] != 0 || BinaryPrimitives.ReadUInt16LittleEndian(boundaryData.AsSpan(0x040c)) != 0x67b8)
            throw new InvalidDataException("C2 level-thirteen stairward fixture lost the native day-rollover clock, expired timer, or active type32 queue.");
        Console.WriteLine("PASS C2 level-thirteen alternate Search route: 40 second-frontier, 272 third-frontier, 1536 fourth-frontier and all 608 stairward branches match native through clock 4601; that bounded search does not reach the stair.");
    }

    static void ReplayLevelThirteenUpStair(NeImage image)
    {
        string basePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-after-first-oracle.json.gz"));
        byte[] baseBytes = File.ReadAllBytes(basePath);
        if (Convert.ToHexStringLower(SHA256.HashData(baseBytes)) !=
            "7aec529e53627db09929b066e99355984d35eb3d63a35ddd194d6070ad464da0")
            throw new InvalidDataException("C2 level-thirteen up-stair entry fixture bytes changed.");
        using var baseStream = new MemoryStream(baseBytes);
        using var baseGzip = new GZipStream(baseStream, CompressionMode.Decompress);
        using var baseOracle = JsonDocument.Parse(baseGzip);
        JsonElement entry = baseOracle.RootElement.GetProperty("entry");

        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-up-stair-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "d0af5e1db2987261bfdb6f8d6b1a609e12716c1893fe7548c08ce0a0ce68d735")
            throw new InvalidDataException("C2 level-thirteen up-stair fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        JsonElement frontiers = root.GetProperty("frontiers");
        JsonElement stair = root.GetProperty("stairResult");
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceFixtureSha256").GetString() !=
                "3f80d71c049cee2985cb938e83487e4c5fde4bd21138f8b7a67b69004ab1becf" ||
            frontiers.GetArrayLength() != 4 || stair.GetProperty("action").GetInt32() != 9 ||
            stair.GetProperty("nativeReturn").GetInt32() != 1)
            throw new InvalidDataException("C2 level-thirteen up-stair fixture targets another executable, source, or transition.");

        foreach (JsonElement frontier in frontiers.EnumerateArray())
        {
            JsonElement pathActions = frontier.GetProperty("pathActions");
            foreach (JsonElement branch in frontier.GetProperty("branches").EnumerateArray())
            {
                var session = CreateCapturedLevelThirteenSession(image, entry);
                foreach (JsonElement action in pathActions.EnumerateArray()) _ = session.Move(action.GetUInt16());
                CompareCapturedLevelTwelveState(session, frontier.GetProperty("source"),
                    "level-thirteen up-stair frontier source");
                byte[] sourceData = Convert.FromHexString(frontier.GetProperty("source").GetProperty("dataSegment").GetString()!);
                byte[] resultData = Convert.FromHexString(branch.GetProperty("state").GetProperty("dataSegment").GetString()!);
                bool nativeMoved = sourceData[0x4e23] != resultData[0x4e23] || sourceData[0x4e22] != resultData[0x4e22];
                string nativeMessage = string.Join("\n", branch.GetProperty("messages").EnumerateArray()
                    .Select(message => message[1].GetString() ?? throw new InvalidDataException(
                        "C2 level-thirteen up-stair fixture has a null native status message.")));
                EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
                if (movement.Moved != nativeMoved || movement.Message != (nativeMessage.Length == 0 ? null : nativeMessage))
                    throw new InvalidDataException("C2 level-thirteen up-stair approach movement differs from native.");
                CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                    $"level-thirteen up-stair approach action {branch.GetProperty("action").GetUInt16()}");
            }
        }

        var stairSession = CreateCapturedLevelThirteenSession(image, entry);
        foreach (JsonElement action in stair.GetProperty("pathActions").EnumerateArray())
            _ = stairSession.Move(action.GetUInt16());
        CompareCapturedLevelTwelveState(stairSession, stair.GetProperty("source"),
            "level-thirteen up-stair source");
        EpisodeTwoMoveResult descent = stairSession.Move(9);
        string stairMessage = string.Join("\n", stair.GetProperty("messages").EnumerateArray()
            .Select(message => message[1].GetString() ?? throw new InvalidDataException(
                "C2 level-thirteen up-stair fixture has a null native transition message.")));
        if (!descent.Moved || descent.Message != (stairMessage.Length == 0 ? null : stairMessage))
            throw new InvalidDataException("C2 level-thirteen action9 did not match the native up-stair return.");
        CompareCapturedLevelTwelveState(stairSession, stair.GetProperty("state"),
            "level-thirteen up-stair cached level-twelve return");
        Console.WriteLine("PASS C2 level-thirteen up stair: all four exact approach frontiers and native action9 cached return to level12 match gameplay data, messages, caches and complete heap.");
    }

    static void ReplayLevelThirteenSearchMoves(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-search-moves-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "4620f4e0a8d33b6486d4aa6d2bf948f78fa49666be3f5e824b66ed350a1bac36")
            throw new InvalidDataException("C2 level-thirteen post-Search movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, searchSource = root.GetProperty("searchSource");
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("sourceSha256").GetString() != "c4e2e539cfb9380a18669e96f4fe39d514d31d1d9757f4e5c76c17febf9f3080" ||
            root.GetProperty("actions").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-thirteen post-Search movement fixture targets another executable or source.");
        foreach (JsonElement branch in root.GetProperty("actions").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            EpisodeTwoMoveResult search = session.Move(42);
            if (!search.Moved || search.Message is not null)
                throw new InvalidDataException("C2 level-thirteen Search changed its native handled/message result before movement.");
            CompareCapturedLevelTwelveState(session, searchSource, "post-Search movement source");
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 level-thirteen post-Search action {branch.GetProperty("action").GetUInt16()} changed its native movement/message result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen post-Search action {branch.GetProperty("action").GetUInt16()}");
        }
        JsonElement continuation = root.GetProperty("continuation");
        foreach (JsonElement branch in continuation.GetProperty("branches").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = session.Move(42);
            EpisodeTwoMoveResult first = session.Move(continuation.GetProperty("firstAction").GetUInt16());
            if (!first.Moved || first.Message is not null)
                throw new InvalidDataException("C2 level-thirteen post-Search south continuation changed its native result.");
            CompareCapturedLevelTwelveState(session, continuation.GetProperty("source"), "post-Search south continuation source");
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 level-thirteen post-Search south follow-up {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen post-Search south follow-up {branch.GetProperty("action").GetUInt16()}");
        }
        JsonElement thirdContinuation = root.GetProperty("thirdContinuation");
        foreach (JsonElement branch in thirdContinuation.GetProperty("branches").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = session.Move(42);
            EpisodeTwoMoveResult first = session.Move(continuation.GetProperty("firstAction").GetUInt16());
            EpisodeTwoMoveResult second = session.Move(continuation.GetProperty("firstAction").GetUInt16());
            if (!first.Moved || !second.Moved || first.Message is not null || second.Message is not null)
                throw new InvalidDataException("C2 level-thirteen post-Search south route changed its native result.");
            CompareCapturedLevelTwelveState(session, thirdContinuation.GetProperty("source"),
                "post-Search two-south continuation source");
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 level-thirteen post-Search two-south follow-up {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen post-Search two-south follow-up {branch.GetProperty("action").GetUInt16()}");
        }
        JsonElement fourthContinuation = root.GetProperty("fourthContinuation");
        foreach (JsonElement branch in fourthContinuation.GetProperty("branches").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = session.Move(42);
            EpisodeTwoMoveResult first = session.Move(continuation.GetProperty("firstAction").GetUInt16());
            EpisodeTwoMoveResult second = session.Move(continuation.GetProperty("firstAction").GetUInt16());
            EpisodeTwoMoveResult third = session.Move(continuation.GetProperty("firstAction").GetUInt16());
            if (!first.Moved || !second.Moved || !third.Moved || first.Message is not null ||
                second.Message is not null || third.Message is not null)
                throw new InvalidDataException("C2 level-thirteen post-Search three-south route changed its native result.");
            CompareCapturedLevelTwelveState(session, fourthContinuation.GetProperty("source"),
                "post-Search three-south continuation source");
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            if (movement.Moved != nativeMoved || movement.Message is not null)
                throw new InvalidDataException($"C2 level-thirteen post-Search three-south follow-up {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen post-Search three-south follow-up {branch.GetProperty("action").GetUInt16()}");
        }
        var southSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
        _ = southSession.Move(42);
        for (int step = 0; step < 4; step++)
            if (!southSession.Move(5).Moved)
                throw new InvalidDataException("C2 level-thirteen captured south route stopped before its corridor.");
        CompareCapturedLevelTwelveState(southSession, root.GetProperty("southRouteSource"),
            "post-Search south-corridor source");
        try
        {
            _ = southSession.Move(7);
            throw new InvalidDataException("C2 level-thirteen south-only corridor admitted an uncaptured direction.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains(
                   "Search route is recovered only for the captured south continuation", StringComparison.Ordinal))
        {
            CompareCapturedLevelTwelveState(southSession, root.GetProperty("southRouteSource"),
                "unchanged refused south-corridor direction");
        }
        int statusCount = root.GetProperty("southRouteSource").GetProperty("statusCalls").GetArrayLength();
        foreach (JsonElement step in root.GetProperty("southRoute").EnumerateArray())
        {
            EpisodeTwoMoveResult movement = southSession.Move(5);
            bool nativeMoved = step.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = step.GetProperty("state").GetProperty("statusCalls");
            string[] newMessages = statuses.EnumerateArray().Skip(statusCount).Select(item => item[1].GetString()!).ToArray();
            statusCount = statuses.GetArrayLength();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen south-corridor step {step.GetProperty("step").GetInt32()} changed its native result: moved {movement.Moved}/{nativeMoved}, message {movement.Message ?? "<null>"}.");
            CompareCapturedLevelTwelveState(southSession, step.GetProperty("state"),
                $"level-thirteen south-corridor step {step.GetProperty("step").GetInt32()}");
        }
        foreach (JsonElement branch in root.GetProperty("endpoint").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = session.Move(42);
            for (int step = 0; step < 10; step++)
                if (!session.Move(5).Moved)
                    throw new InvalidDataException("C2 level-thirteen south route stopped before its captured endpoint.");
            CompareCapturedLevelTwelveState(session, root.GetProperty("endpointSource"), "level-thirteen south-route endpoint");
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = branch.GetProperty("state").GetProperty("statusCalls");
            int endpointStatusCount = root.GetProperty("endpointSource").GetProperty("statusCalls").GetArrayLength();
            string[] newMessages = statuses.EnumerateArray().Skip(endpointStatusCount).Select(item => item[1].GetString()!).ToArray();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen south-route endpoint action {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"),
                $"level-thirteen south-route endpoint action {branch.GetProperty("action").GetUInt16()}");
        }
        foreach (JsonElement endpoint in root.GetProperty("endpointFollowups").EnumerateArray())
        foreach (JsonElement branch in endpoint.GetProperty("branches").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = session.Move(42);
            for (int step = 0; step < 10; step++)
                if (!session.Move(5).Moved)
                    throw new InvalidDataException("C2 level-thirteen south route stopped before its endpoint continuation.");
            EpisodeTwoMoveResult endpointMove = session.Move(endpoint.GetProperty("firstAction").GetUInt16());
            if (!endpointMove.Moved || endpointMove.Message is not null)
                throw new InvalidDataException("C2 level-thirteen endpoint continuation changed its native result.");
            CompareCapturedLevelTwelveState(session, endpoint.GetProperty("source"), "level-thirteen endpoint continuation source");
            int priorStatuses = endpoint.GetProperty("source").GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = branch.GetProperty("state").GetProperty("statusCalls");
            string[] newMessages = statuses.EnumerateArray().Skip(priorStatuses).Select(item => item[1].GetString()!).ToArray();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen endpoint follow-up action {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"), "level-thirteen endpoint follow-up");
        }
        foreach (JsonElement endpointContinuation in root.GetProperty("endpointFollowupContinuations").EnumerateArray())
        foreach (JsonElement branch in endpointContinuation.GetProperty("branches").EnumerateArray())
        {
            var session = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = session.Move(42);
            for (int step = 0; step < 10; step++)
                if (!session.Move(5).Moved)
                    throw new InvalidDataException("C2 level-thirteen south route stopped before its endpoint continuation.");
            EpisodeTwoMoveResult endpointMove = session.Move(endpointContinuation.GetProperty("firstAction").GetUInt16());
            EpisodeTwoMoveResult firstFollowup = session.Move(endpointContinuation.GetProperty("secondAction").GetUInt16());
            JsonElement firstFollowupFixture = root.GetProperty("endpointFollowups").EnumerateArray()
                .First(item => item.GetProperty("firstAction").GetUInt16() == endpointContinuation.GetProperty("firstAction").GetUInt16())
                .GetProperty("branches").EnumerateArray()
                .First(item => item.GetProperty("action").GetUInt16() == endpointContinuation.GetProperty("secondAction").GetUInt16());
            JsonElement endpointSource = root.GetProperty("endpointFollowups").EnumerateArray()
                .First(item => item.GetProperty("firstAction").GetUInt16() == endpointContinuation.GetProperty("firstAction").GetUInt16())
                .GetProperty("source");
            string[] firstMessages = firstFollowupFixture.GetProperty("state").GetProperty("statusCalls").EnumerateArray()
                .Skip(endpointSource.GetProperty("statusCalls").GetArrayLength()).Select(item => item[1].GetString()!).ToArray();
            string? expectedFirstMessage = firstMessages.Length == 0 ? null : string.Join("\n", firstMessages);
            if (!endpointMove.Moved || !firstFollowup.Moved || endpointMove.Message is not null || firstFollowup.Message != expectedFirstMessage)
                throw new InvalidDataException("C2 level-thirteen endpoint route changed before its second follow-up.");
            CompareCapturedLevelTwelveState(session, firstFollowupFixture.GetProperty("state"), "level-thirteen first follow-up source");
            CompareCapturedLevelTwelveState(session, endpointContinuation.GetProperty("source"), "level-thirteen second-follow-up source");
            int priorStatuses = endpointContinuation.GetProperty("source").GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult movement = session.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = branch.GetProperty("state").GetProperty("statusCalls");
            string[] newMessages = statuses.EnumerateArray().Skip(priorStatuses).Select(item => item[1].GetString()!).ToArray();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen second-follow-up action {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(session, branch.GetProperty("state"), "level-thirteen second follow-up");
            bool isStairApproach = endpointContinuation.GetProperty("firstAction").GetUInt16() == 2 &&
                endpointContinuation.GetProperty("secondAction").GetUInt16() == 2 &&
                branch.GetProperty("action").GetUInt16() == 2;
            if (!isStairApproach)
            {
                try
                {
                    _ = session.Move(1);
                    throw new InvalidDataException("C2 level-thirteen endpoint admitted an uncaptured third follow-up.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains("level-thirteen movement is recovered only for",
                           StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(session, branch.GetProperty("state"), "unchanged refused endpoint continuation");
                }
            }
        }
        JsonElement stairApproach = root.GetProperty("stairApproach");
        foreach (JsonElement branch in stairApproach.GetProperty("actions").EnumerateArray())
        {
            var stairSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = stairSession.Move(42);
            for (int step = 0; step < 10; step++)
                if (!stairSession.Move(5).Moved)
                    throw new InvalidDataException("C2 level-thirteen south route stopped before the stair approach.");
            EpisodeTwoMoveResult approachFirst = stairSession.Move(stairApproach.GetProperty("firstAction").GetUInt16());
            EpisodeTwoMoveResult approachSecond = stairSession.Move(stairApproach.GetProperty("secondAction").GetUInt16());
            EpisodeTwoMoveResult approachThird = stairSession.Move(stairApproach.GetProperty("thirdAction").GetUInt16());
            if (!approachFirst.Moved || !approachSecond.Moved || !approachThird.Moved || approachFirst.Message is not null ||
                approachSecond.Message is not null || approachThird.Message is not null)
                throw new InvalidDataException("C2 level-thirteen native stair-approach prefix changed its result.");
            CompareCapturedLevelTwelveState(stairSession, stairApproach.GetProperty("source"), "level-thirteen stair-approach source");
            int approachStatuses = stairApproach.GetProperty("source").GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult movement = stairSession.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = branch.GetProperty("state").GetProperty("statusCalls");
            string[] newMessages = statuses.EnumerateArray().Skip(approachStatuses).Select(item => item[1].GetString()!).ToArray();
            approachStatuses = statuses.GetArrayLength();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen stair-approach action {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(stairSession, branch.GetProperty("state"), "level-thirteen stair-approach direction");
            if (branch.GetProperty("action").GetUInt16() != 1)
            {
                try
                {
                    _ = stairSession.Move(1);
                    throw new InvalidDataException("C2 level-thirteen stair approach admitted an uncaptured follow-up.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains("level-thirteen movement is recovered only for",
                           StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(stairSession, branch.GetProperty("state"), "unchanged refused stair-approach follow-up");
                }
            }
        }
        foreach (JsonElement branch in stairApproach.GetProperty("northContinuation").EnumerateArray())
        {
            var stairSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
            _ = stairSession.Move(42);
            for (int step = 0; step < 10; step++)
                if (!stairSession.Move(5).Moved)
                    throw new InvalidDataException("C2 level-thirteen south route stopped before the north stair approach.");
            _ = stairSession.Move(2);
            _ = stairSession.Move(2);
            _ = stairSession.Move(2);
            EpisodeTwoMoveResult north = stairSession.Move(1);
            if (!north.Moved || north.Message is not null)
                throw new InvalidDataException("C2 level-thirteen north stair approach changed its native result.");
            CompareCapturedLevelTwelveState(stairSession, stairApproach.GetProperty("northSource"), "level-thirteen north stair-approach source");
            int priorStatuses = stairApproach.GetProperty("northSource").GetProperty("statusCalls").GetArrayLength();
            EpisodeTwoMoveResult movement = stairSession.Move(branch.GetProperty("action").GetUInt16());
            bool nativeMoved = branch.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = branch.GetProperty("state").GetProperty("statusCalls");
            string[] newMessages = statuses.EnumerateArray().Skip(priorStatuses).Select(item => item[1].GetString()!).ToArray();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen north stair follow-up {branch.GetProperty("action").GetUInt16()} changed its native result.");
            CompareCapturedLevelTwelveState(stairSession, branch.GetProperty("state"), "level-thirteen north stair follow-up");
            if (branch.GetProperty("action").GetUInt16() != 1)
            {
                try
                {
                    _ = stairSession.Move(1);
                    throw new InvalidDataException("C2 level-thirteen north stair follow-up admitted an uncaptured action.");
                }
                catch (NotSupportedException exception) when (exception.Message.Contains("level-thirteen movement is recovered only for",
                           StringComparison.Ordinal))
                {
                    CompareCapturedLevelTwelveState(stairSession, branch.GetProperty("state"), "unchanged refused north stair follow-up");
                }
            }
        }
        JsonElement northRoute = stairApproach.GetProperty("northRoute");
        var returnSession = CreateCapturedLevelThirteenSession(image, root.GetProperty("searchSourceBefore"));
        _ = returnSession.Move(42);
        for (int step = 0; step < 10; step++)
            if (!returnSession.Move(5).Moved)
                throw new InvalidDataException("C2 level-thirteen south route stopped before the north return route.");
        _ = returnSession.Move(2);
        _ = returnSession.Move(2);
        _ = returnSession.Move(2);
        if (!returnSession.Move(1).Moved)
            throw new InvalidDataException("C2 level-thirteen north-east route stopped before its return-stair approach.");
        int returnStatuses = stairApproach.GetProperty("northSource").GetProperty("statusCalls").GetArrayLength();
        foreach (JsonElement step in northRoute.EnumerateArray())
        {
            EpisodeTwoMoveResult movement = returnSession.Move(step.GetProperty("action").GetUInt16());
            bool nativeMoved = step.GetProperty("nativeReturn").GetInt32() != 0;
            JsonElement statuses = step.GetProperty("state").GetProperty("statusCalls");
            string[] newMessages = statuses.EnumerateArray().Skip(returnStatuses).Select(item => item[1].GetString()!).ToArray();
            returnStatuses = statuses.GetArrayLength();
            string? expectedMessage = newMessages.Length == 0 ? null : string.Join("\n", newMessages);
            if (movement.Moved != nativeMoved || movement.Message != expectedMessage)
                throw new InvalidDataException($"C2 level-thirteen north return route step {step.GetProperty("step").GetInt32()} changed its native result.");
            CompareCapturedLevelTwelveState(returnSession, step.GetProperty("state"), "level-thirteen north return route");
        }
        EpisodeTwoSessionSnapshot returnState = returnSession.Snapshot();
        byte[] returnData = Convert.FromHexString(northRoute.EnumerateArray().Last().GetProperty("state")
            .GetProperty("dataSegment").GetString()!);
        if (returnState.Y != 32 || returnState.X != 59 || returnData[0x0cf2 + (32 * 64 + 59) * 3] != 0x12)
            throw new InvalidDataException("C2 captured return route did not reach the native level-thirteen up stair at (32,59).");
        try
        {
            _ = returnSession.Move(1);
            throw new InvalidDataException("C2 level-thirteen up-stair arrival admitted an uncaptured movement.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains("level-thirteen movement is recovered only for",
                   StringComparison.Ordinal))
        {
            CompareCapturedLevelTwelveState(returnSession, northRoute.EnumerateArray().Last().GetProperty("state"),
                "unchanged refused movement from level-thirteen up stair");
        }
        Console.WriteLine("PASS C2 level-thirteen post-Search route: native south corridor, endpoint frontiers and return path reach the up stair at (32,59); uncaptured movement refuses.");
    }

    static void ReplayLevelThirteenSlowTrap(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-thirteen-slow-trap-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "445059e3a83805b95466193e092a9a6415133f43ccba72a252946ec0f27ce710")
            throw new InvalidDataException("C2 level-thirteen slow-trap fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, source = root.GetProperty("source");
        if (root.GetProperty("nativeSourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("action").GetByte() != 5 || root.GetProperty("parentActions").GetArrayLength() != 3 ||
            root.GetProperty("trap").GetProperty("before").GetProperty("hex").GetString() != "000000000d000000")
            throw new InvalidDataException("C2 level-thirteen kind-13 trap fixture targets another native state.");
        var session = CreateCapturedLevelThirteenSession(image, source);
        EpisodeTwoMoveResult trap = session.Move(5);
        if (!trap.Moved || trap.Message != OriginalTextRecovery.Read(image, 0x22d))
            throw new InvalidDataException("C2 level-thirteen native slow-trap movement or message changed.");
        CompareCapturedLevelTwelveState(session, root.GetProperty("state"), "level-thirteen kind-13 trap");
        EpisodeTwoMoveResult followup = session.Move(1);
        if (!followup.Moved || followup.Message is not null)
            throw new InvalidDataException("C2 level-thirteen slow-trap follow-up movement changed its native result.");
        CompareCapturedLevelTwelveState(session, root.GetProperty("followup").GetProperty("state"),
            "level-thirteen slow-trap first follow-up");
        try
        {
            _ = session.Move(1);
            throw new InvalidDataException("C2 uncaptured level-thirteen slow-trap continuation passed its frontier gate.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains(
                   "C2 level-thirteen movement is recovered only", StringComparison.Ordinal))
        {
            CompareCapturedLevelTwelveState(session, root.GetProperty("followup").GetProperty("state"),
                "unchanged refused level-thirteen slow-trap continuation");
        }
        Console.WriteLine("PASS C2 level-thirteen slow trap: native kind-13 crossing, type-32 timed queue insertion and one follow-up match; later actions refuse unchanged.");
    }

    static void ReplayLevelNineToTenStair(NeImage image, JsonElement descent)
    {
        JsonElement source = descent.GetProperty("source"), expected = descent.GetProperty("state");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-nine stair source has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
            new(data[0x4e23], data[0x4e22]), objects, handles);
        Dictionary<ushort, byte[]> caches = source.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        DateTime nativeClock = DateTime.ParseExact("2026-10-18 10:59:28", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        if (StartupClockRules.Sample(() => nativeClock, StartupClockRules.CompiledDefault) != 0xee80d900)
            throw new InvalidDataException("C2 level-ten stair fixture clock no longer yields its captured constructor seed.");
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches,
            capturedLevelNineFloor: true);
        EpisodeTwoMoveResult move;
        try { move = session.Move(10); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 captured level-nine down stair did not reach native level-ten construction.", exception);
        }

        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = expected.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
        Dictionary<ushort, byte[]> expectedCaches = expected.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            session.GeneratedFloorCaches.Count != expectedCaches.Count || expectedCaches.Any(pair =>
                !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) || !cache.AsSpan().SequenceEqual(pair.Value)) ||
            move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
            throw new InvalidDataException("C2 captured level-nine-to-ten stair action differs from native data, RNG, allocator, cache set, messages or complete heap.");
        Console.WriteLine("PASS C2 level-nine stair transition: native 1038:0bf6 cache save, level-ten construction and complete destination state match.");
    }

    static void ReplayLevelSevenStairEntry(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "4d8240ffd6720fbd5ffae3566fafb314b420c6eb014b9b7bd0011c0ac930c87c")
            throw new InvalidDataException("C2 level-seven transition fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, source = root.GetProperty("input").GetProperty("source");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "4a2e92da9e17f31cfc80eeea76b27fba45c009dec912d09a2e60e51c3cab7f49")
            throw new InvalidDataException("C2 level-seven fixture targets another executable or native result.");
        JsonElement nativeLevelSixReentry = root.GetProperty("level6Reentry");
        if (nativeLevelSixReentry.GetProperty("action").GetUInt16() != 10)
            throw new InvalidDataException("C2 level-six re-entry fixture no longer follows the captured down stair.");
        JsonElement[] nativeLevelSevenReentryMoves = root.GetProperty("level7ReentryMovement").EnumerateArray().ToArray();
        if (!nativeLevelSevenReentryMoves.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-seven re-entry fixture must cover each of the eight directions.");
        JsonElement[] nativeLevelSixMovementCases = root.GetProperty("level6Movement").EnumerateArray().ToArray();
        if (!nativeLevelSixMovementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 native level-six movement fixture must cover each of the eight directions.");
        JsonElement freshEntry = root.GetProperty("level6FreshEntry");
        JsonElement[] freshMovementCases = root.GetProperty("level6InitialMovement").EnumerateArray().ToArray();
        if (!freshMovementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 fresh level-six entry fixture must cover each of the eight directions.");
        JsonElement[] freshFollowupCases = root.GetProperty("level6InitialMovementFollowup").EnumerateArray().ToArray();
        if (!freshFollowupCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 fresh level-six follow-up fixture must cover each of the eight directions.");
        JsonElement freshSource = freshEntry.GetProperty("source");
        byte[] freshData = Convert.FromHexString(freshSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> freshRecords = freshSource.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var freshObjects = new Dictionary<byte, byte[]>();
        var freshHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(freshData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!freshRecords.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 fresh level-six source has unresolved map object {index}.");
            freshObjects.Add((byte)index, record);
            freshHandles.Add((byte)index, handle);
        }
        var freshWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(freshData, ItemStore.Word(freshData, 0x4ef0), freshRecords),
            (short)ItemStore.Word(freshData, 0x0388), (short)ItemStore.Word(freshData, 0x038a),
            new(freshData[0x4e23], freshData[0x4e22]), freshObjects, freshHandles);
        var freshCaches = new Dictionary<ushort, byte[]>();
        foreach (JsonElement allocation in freshSource.GetProperty("globalAllocations").EnumerateArray())
            if (allocation.GetProperty("handle").GetUInt16() is ushort cacheHandle &&
                cacheHandle is >= 0xa000 and <= 0xa006)
                freshCaches.Add(cacheHandle, Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
        DateTime freshClock = DateTime.ParseExact("2026-10-23 10:20:30", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        foreach (JsonElement movement in freshMovementCases)
        {
            RecoveredEpisodeTwoStartWorld attemptWorld = freshWorld with
            {
                Player = freshWorld.Player with
                {
                    Data = freshData.ToArray(),
                    Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var attempt = new EpisodeTwoStartSession(image, attemptWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
            attempt.Move(10);
            JsonElement nativeEntryState = freshEntry.GetProperty("state");
            byte[] expectedEntry = Convert.FromHexString(nativeEntryState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedEntryHeap = nativeEntryState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualEntryHeap = attempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in attempt.World.ObjectHandles)
                if (!actualEntryHeap.TryGetValue(pair.Value, out byte[]? record))
                    actualEntryHeap.Add(pair.Value, attempt.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(attempt.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 fresh level-six entry map-object heap copy differs.");
            if (!attempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedEntry.AsSpan(0, 0x6000)) ||
                actualEntryHeap.Count != expectedEntryHeap.Count || expectedEntryHeap.Any(pair =>
                    !actualEntryHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 fresh level-six public entry differs from its native source snapshot.");
            EpisodeTwoMoveResult move = attempt.Move(movement.GetProperty("action").GetUInt16());
            byte[] expected = Convert.FromHexString(movement.GetProperty("state").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = movement.GetProperty("state").GetProperty("allocations")
                .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualHeap = attempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in attempt.World.ObjectHandles)
                if (!actualHeap.TryGetValue(pair.Value, out byte[]? record))
                    actualHeap.Add(pair.Value, attempt.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(attempt.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 fresh level-six move map-object heap copy differs.");
            byte[] movementSourceData = Convert.FromHexString(movement.GetProperty("source").GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expected[0x4e23] != movementSourceData[0x4e23] || expected[0x4e22] != movementSourceData[0x4e22];
            if (move.Moved != expectedMoved ||
                !attempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(attempt.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                attempt.GeneratedFloorNextHandle != movement.GetProperty("state").GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 fresh level-six action{movement.GetProperty("action").GetUInt16()} differs from native data, result or complete heap.");
        }
        foreach (JsonElement movement in freshFollowupCases)
        {
            RecoveredEpisodeTwoStartWorld attemptWorld = freshWorld with
            {
                Player = freshWorld.Player with
                {
                    Data = freshData.ToArray(),
                    Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var attempt = new EpisodeTwoStartSession(image, attemptWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
            attempt.Move(10);
            attempt.Move(3);
            EpisodeTwoMoveResult move = attempt.Move(movement.GetProperty("action").GetUInt16());
            byte[] sourceData = Convert.FromHexString(movement.GetProperty("source").GetProperty("dataSegment").GetString()!);
            byte[] expected = Convert.FromHexString(movement.GetProperty("state").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = movement.GetProperty("state").GetProperty("allocations")
                .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualHeap = attempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in attempt.World.ObjectHandles)
                if (!actualHeap.TryGetValue(pair.Value, out byte[]? record))
                    actualHeap.Add(pair.Value, attempt.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(attempt.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 fresh level-six follow-up map-object heap copy differs.");
            bool expectedMoved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            if (move.Moved != expectedMoved ||
                !attempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(attempt.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                attempt.GeneratedFloorNextHandle != movement.GetProperty("state").GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 fresh level-six follow-up action{movement.GetProperty("action").GetUInt16()} differs from native data, result or complete heap.");
        }
        string movementTreePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-movement-tree-oracle.json.gz"));
        byte[] movementTreeCompressed = File.ReadAllBytes(movementTreePath);
        if (Convert.ToHexStringLower(SHA256.HashData(movementTreeCompressed)) != "fb889d78305d0459c398568debaeef5ede63742842caee9f9e7a2de310f7d6f4")
            throw new InvalidDataException("C2 level-six movement-tree fixture bytes changed.");
        using var movementTreeStream = new MemoryStream(movementTreeCompressed);
        using var movementTreeGzip = new GZipStream(movementTreeStream, CompressionMode.Decompress);
        using var movementTreeDocument = JsonDocument.Parse(movementTreeGzip);
        JsonElement movementTreeRoot = movementTreeDocument.RootElement;
        JsonElement[] movementTreeCases = movementTreeRoot.GetProperty("cases").EnumerateArray().ToArray();
        if (movementTreeRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            movementTreeRoot.GetProperty("entryStateSha256").GetString() != freshEntry.GetProperty("state").GetProperty("sha256").GetString() ||
            movementTreeRoot.GetProperty("resultSha256").GetString() != "39e45ee30e24193482ba9cc27f0d69f6a849f5812ce0e406380ffecf44fa4d44" ||
            !movementTreeCases.Select(item => (item.GetProperty("initialAction").GetUInt16(), item.GetProperty("action").GetUInt16()))
                .SequenceEqual(Enumerable.Range(1, 8).SelectMany(first => Enumerable.Range(1, 8)
                    .Select(second => ((ushort)first, (ushort)second)))))
            throw new InvalidDataException("C2 native level-six movement tree fixture changed or is incomplete.");
        foreach (JsonElement movement in movementTreeCases)
        {
            ushort firstAction = movement.GetProperty("initialAction").GetUInt16();
            if (movement.GetProperty("source").GetProperty("sha256").GetString() !=
                freshMovementCases[firstAction - 1].GetProperty("state").GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-six movement-tree source {firstAction} differs from its first-move result.");
            RecoveredEpisodeTwoStartWorld attemptWorld = freshWorld with
            {
                Player = freshWorld.Player with
                {
                    Data = freshData.ToArray(),
                    Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var attempt = new EpisodeTwoStartSession(image, attemptWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
            attempt.Move(10);
            attempt.Move(firstAction);
            EpisodeTwoMoveResult move = attempt.Move(movement.GetProperty("action").GetUInt16());
            JsonElement expectedState = movement.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualHeap = attempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in attempt.World.ObjectHandles)
                if (!actualHeap.TryGetValue(pair.Value, out byte[]? record))
                    actualHeap.Add(pair.Value, attempt.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(attempt.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 fresh level-six movement-tree map-object heap copy differs.");
            byte[] sourceData = Convert.FromHexString(movement.GetProperty("source").GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            string expectedMessage = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (move.Moved != expectedMoved ||
                !attempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(attempt.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                attempt.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 fresh level-six movement {firstAction}/{movement.GetProperty("action").GetUInt16()} differs from native data, RNG, message or complete heap.");
        }
        JsonElement[] thirdMovementCases = movementTreeRoot.GetProperty("thirdCases").EnumerateArray().ToArray();
        JsonElement[] fourthMovementCases = movementTreeRoot.GetProperty("fourthCases").EnumerateArray().ToArray();
        JsonElement[] fifthMovementCases = movementTreeRoot.GetProperty("fifthCases").EnumerateArray().ToArray();
        JsonElement[] sixthMovementCases = movementTreeRoot.GetProperty("sixthCases").EnumerateArray().ToArray();
        JsonElement[] seventhMovementCases = movementTreeRoot.GetProperty("seventhCases").EnumerateArray().ToArray();
        if (fourthMovementCases.Length != 8 || fourthMovementCases.Any(item =>
                item.GetProperty("firstAction").GetUInt16() != 3 ||
                item.GetProperty("secondAction").GetUInt16() != 3 ||
                item.GetProperty("thirdAction").GetUInt16() != 3) ||
            !fourthMovementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 native level-six fourth-action branch is incomplete.");
        if (fifthMovementCases.Length != 64 || fifthMovementCases.Any(item =>
                item.GetProperty("firstAction").GetUInt16() != 3 ||
                item.GetProperty("secondAction").GetUInt16() != 3 ||
                item.GetProperty("thirdAction").GetUInt16() != 3) ||
            !fifthMovementCases.Select(item => (item.GetProperty("fourthAction").GetUInt16(), item.GetProperty("action").GetUInt16()))
                .SequenceEqual(Enumerable.Range(1, 8).SelectMany(fourth => Enumerable.Range(1, 8)
                    .Select(fifth => ((ushort)fourth, (ushort)fifth)))))
            throw new InvalidDataException("C2 native level-six fifth-action branches are incomplete.");
        if (sixthMovementCases.Length != 8 || sixthMovementCases.Any(item =>
                item.GetProperty("firstAction").GetUInt16() != 3 ||
                item.GetProperty("secondAction").GetUInt16() != 3 ||
                item.GetProperty("thirdAction").GetUInt16() != 3 ||
                item.GetProperty("fourthAction").GetUInt16() != 3 ||
                item.GetProperty("fifthAction").GetUInt16() != 3) ||
            !sixthMovementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 native level-six sixth-action branch is incomplete.");
        if (seventhMovementCases.Length != 8 || seventhMovementCases.Any(item =>
                item.GetProperty("firstAction").GetUInt16() != 3 ||
                item.GetProperty("secondAction").GetUInt16() != 3 ||
                item.GetProperty("thirdAction").GetUInt16() != 3 ||
                item.GetProperty("fourthAction").GetUInt16() != 3 ||
                item.GetProperty("fifthAction").GetUInt16() != 3 ||
                item.GetProperty("sixthAction").GetUInt16() != 5) ||
            !seventhMovementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 native level-six seventh-action branch is incomplete.");
        if (thirdMovementCases.Length != 512 ||
            !thirdMovementCases.Select(item => (item.GetProperty("initialAction").GetUInt16(),
                item.GetProperty("secondAction").GetUInt16(), item.GetProperty("action").GetUInt16()))
                .SequenceEqual(Enumerable.Range(1, 8).SelectMany(first => Enumerable.Range(1, 8)
                    .SelectMany(second => Enumerable.Range(1, 8)
                        .Select(third => ((ushort)first, (ushort)second, (ushort)third))))))
            throw new InvalidDataException("C2 native level-six third-movement fixture must cover all512 direction triples.");
        int matchedThirdMoves = 0, explicitlyRefusedThirdMoves = 0;
        List<string> refusedThirdMoveCases = [];
        foreach (JsonElement movement in thirdMovementCases)
        {
            ushort firstAction = movement.GetProperty("initialAction").GetUInt16();
            ushort secondAction = movement.GetProperty("secondAction").GetUInt16();
            JsonElement priorState = movementTreeCases[(firstAction - 1) * 8 + secondAction - 1].GetProperty("state");
            if (movement.GetProperty("source").GetProperty("sha256").GetString() != priorState.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 level-six third-movement source {firstAction}/{secondAction} differs from the preceding native result.");
            RecoveredEpisodeTwoStartWorld attemptWorld = freshWorld with
            {
                Player = freshWorld.Player with
                {
                    Data = freshData.ToArray(),
                    Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var attempt = new EpisodeTwoStartSession(image, attemptWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
            attempt.Move(10);
            attempt.Move(firstAction);
            attempt.Move(secondAction);
            byte[] beforeThirdMove = attempt.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeThirdHeap = attempt.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort? beforeThirdHandle = attempt.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult move;
            try { move = attempt.Move(movement.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                if (string.IsNullOrWhiteSpace(exception.Message) ||
                    !attempt.World.Player.Data.AsSpan().SequenceEqual(beforeThirdMove) ||
                    attempt.GeneratedFloorNextHandle != beforeThirdHandle ||
                    beforeThirdHeap.Count != attempt.World.Player.Items.Count || beforeThirdHeap.Any(pair =>
                        !attempt.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 refused fresh level-six third action {firstAction}/{secondAction}/{movement.GetProperty("action").GetUInt16()} with an empty reason or after state mutation.", exception);
                explicitlyRefusedThirdMoves++;
                refusedThirdMoveCases.Add($"{firstAction}/{secondAction}/{movement.GetProperty("action").GetUInt16()}: {exception.Message}");
                continue;
            }
            matchedThirdMoves++;
            JsonElement expectedState = movement.GetProperty("state");
            byte[] expected = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = expectedState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualHeap = attempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in attempt.World.ObjectHandles)
                if (!actualHeap.TryGetValue(pair.Value, out byte[]? record))
                    actualHeap.Add(pair.Value, attempt.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(attempt.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 fresh level-six third-movement map-object heap copy differs.");
            byte[] sourceData = Convert.FromHexString(movement.GetProperty("source").GetProperty("dataSegment").GetString()!);
            bool expectedMoved = expected[0x4e23] != sourceData[0x4e23] || expected[0x4e22] != sourceData[0x4e22];
            string expectedMessage = string.Join("\n", expectedState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (move.Moved != expectedMoved ||
                !attempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(attempt.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                attempt.GeneratedFloorNextHandle != expectedState.GetProperty("nextHandle").GetUInt16() ||
                actualHeap.Count != expectedHeap.Count || expectedHeap.Any(pair =>
                    !actualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 fresh level-six third action {firstAction}/{secondAction}/{movement.GetProperty("action").GetUInt16()} differs from native data, RNG, message or complete heap.");
            byte[] afterThirdMove = attempt.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> afterThirdHeap = attempt.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            if (firstAction == 3 && secondAction == 3 && movement.GetProperty("action").GetUInt16() == 3)
            {
                foreach (JsonElement fourth in fourthMovementCases)
                {
                    if (fourth.GetProperty("source").GetProperty("sha256").GetString() != expectedState.GetProperty("sha256").GetString())
                        throw new InvalidDataException("C2 fourth-action source differs from the captured 3/3/3 movement result.");
                    RecoveredEpisodeTwoStartWorld fourthWorld = freshWorld with
                    {
                        Player = freshWorld.Player with
                        {
                            Data = freshData.ToArray(),
                            Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                        },
                        MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                        ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
                    };
                    var fourthAttempt = new EpisodeTwoStartSession(image, fourthWorld, importedPartOne: false,
                        showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                        startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
                    fourthAttempt.Move(10);
                    fourthAttempt.Move(3);
                    fourthAttempt.Move(3);
                    fourthAttempt.Move(3);
                    EpisodeTwoMoveResult fourthMove = fourthAttempt.Move(fourth.GetProperty("action").GetUInt16());
                    JsonElement fourthState = fourth.GetProperty("state");
                    byte[] fourthExpected = Convert.FromHexString(fourthState.GetProperty("dataSegment").GetString()!);
                    Dictionary<ushort, byte[]> fourthExpectedHeap = fourthState.GetProperty("allocations").EnumerateArray()
                        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                    Dictionary<ushort, byte[]> fourthActualHeap = fourthAttempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                    foreach (var pair in fourthAttempt.World.ObjectHandles)
                        if (!fourthActualHeap.TryGetValue(pair.Value, out byte[]? record))
                            fourthActualHeap.Add(pair.Value, fourthAttempt.World.MapObjects[pair.Key]);
                        else if (!record.AsSpan().SequenceEqual(fourthAttempt.World.MapObjects[pair.Key]))
                            throw new InvalidDataException("C2 fresh level-six fourth-movement map-object heap copy differs.");
                    string fourthMessage = string.Join("\n", fourthState.GetProperty("statusCalls").EnumerateArray()
                        .Select(call => call[1].GetString()));
                    byte[] fourthSourceData = Convert.FromHexString(fourth.GetProperty("source").GetProperty("dataSegment").GetString()!);
                    bool fourthExpectedMoved = fourthExpected[0x4e23] != fourthSourceData[0x4e23] || fourthExpected[0x4e22] != fourthSourceData[0x4e22];
                    if (fourthMove.Moved != fourthExpectedMoved ||
                        !fourthAttempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(fourthExpected.AsSpan(0, 0x6000)) ||
                        ItemStore.Read32(fourthAttempt.World.Player.Data, 0x4fca) != ItemStore.Read32(fourthExpected, 0x4fca) ||
                        fourthAttempt.GeneratedFloorNextHandle != fourthState.GetProperty("nextHandle").GetUInt16() ||
                        fourthActualHeap.Count != fourthExpectedHeap.Count || fourthExpectedHeap.Any(pair =>
                            !fourthActualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                        fourthMove.Message != (fourthMessage.Length == 0 ? null : fourthMessage))
                        throw new InvalidDataException($"C2 native fourth level-six action {fourth.GetProperty("action").GetUInt16()} differs in gameplay data, RNG, message or complete heap.");
                    foreach (JsonElement fifth in fifthMovementCases.Where(item =>
                                 item.GetProperty("fourthAction").GetUInt16() == fourth.GetProperty("action").GetUInt16()))
                    {
                        if (fifth.GetProperty("source").GetProperty("sha256").GetString() != fourthState.GetProperty("sha256").GetString())
                            throw new InvalidDataException("C2 level-six fifth-action source differs from the preceding native fourth-action result.");
                        RecoveredEpisodeTwoStartWorld fifthWorld = freshWorld with
                        {
                            Player = freshWorld.Player with
                            {
                                Data = freshData.ToArray(),
                                Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                            },
                            MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                            ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
                        };
                        var fifthAttempt = new EpisodeTwoStartSession(image, fifthWorld, importedPartOne: false,
                            showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
                        fifthAttempt.Move(10);
                        fifthAttempt.Move(3);
                        fifthAttempt.Move(3);
                        fifthAttempt.Move(3);
                        fifthAttempt.Move(fourth.GetProperty("action").GetUInt16());
                        EpisodeTwoMoveResult fifthMove = fifthAttempt.Move(fifth.GetProperty("action").GetUInt16());
                        JsonElement fifthState = fifth.GetProperty("state");
                        byte[] fifthExpected = Convert.FromHexString(fifthState.GetProperty("dataSegment").GetString()!);
                        Dictionary<ushort, byte[]> fifthExpectedHeap = fifthState.GetProperty("allocations").EnumerateArray()
                            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                        Dictionary<ushort, byte[]> fifthActualHeap = fifthAttempt.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                        foreach (var pair in fifthAttempt.World.ObjectHandles)
                            if (!fifthActualHeap.TryGetValue(pair.Value, out byte[]? record))
                                fifthActualHeap.Add(pair.Value, fifthAttempt.World.MapObjects[pair.Key]);
                            else if (!record.AsSpan().SequenceEqual(fifthAttempt.World.MapObjects[pair.Key]))
                                throw new InvalidDataException("C2 fresh level-six fifth-movement map-object heap copy differs.");
                        string fifthMessage = string.Join("\n", fifthState.GetProperty("statusCalls").EnumerateArray()
                            .Select(call => call[1].GetString()));
                        byte[] fifthSourceData = Convert.FromHexString(fifth.GetProperty("source").GetProperty("dataSegment").GetString()!);
                        bool fifthExpectedMoved = fifthExpected[0x4e23] != fifthSourceData[0x4e23] || fifthExpected[0x4e22] != fifthSourceData[0x4e22];
                        if (fifthMove.Moved != fifthExpectedMoved ||
                            !fifthAttempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(fifthExpected.AsSpan(0, 0x6000)) ||
                            ItemStore.Read32(fifthAttempt.World.Player.Data, 0x4fca) != ItemStore.Read32(fifthExpected, 0x4fca) ||
                            fifthAttempt.GeneratedFloorNextHandle != fifthState.GetProperty("nextHandle").GetUInt16() ||
                            fifthActualHeap.Count != fifthExpectedHeap.Count || fifthExpectedHeap.Any(pair =>
                                !fifthActualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                            fifthMove.Message != (fifthMessage.Length == 0 ? null : fifthMessage))
                            throw new InvalidDataException($"C2 native fifth level-six actions {fifth.GetProperty("fourthAction").GetUInt16()}/{fifth.GetProperty("action").GetUInt16()} differ in gameplay data, RNG, message or complete heap.");
                        if (fifth.GetProperty("fourthAction").GetUInt16() == 3 && fifth.GetProperty("action").GetUInt16() == 3)
                        {
                            foreach (JsonElement sixth in sixthMovementCases)
                            {
                                if (sixth.GetProperty("source").GetProperty("sha256").GetString() != fifthState.GetProperty("sha256").GetString())
                                    throw new InvalidDataException("C2 level-six sixth-action source differs from the captured 3/3/3/3/3 movement result.");
                                RecoveredEpisodeTwoStartWorld sixthWorld = freshWorld with
                                {
                                    Player = freshWorld.Player with
                                    {
                                        Data = freshData.ToArray(),
                                        Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                                    },
                                    MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                                    ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
                                };
                                var sixthAttempt = new EpisodeTwoStartSession(image, sixthWorld, importedPartOne: false,
                                    showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                                    startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
                                sixthAttempt.Move(10);
                                for (int step = 0; step < 5; step++) sixthAttempt.Move(3);
                                EpisodeTwoMoveResult sixthMove = sixthAttempt.Move(sixth.GetProperty("action").GetUInt16());
                                JsonElement sixthState = sixth.GetProperty("state");
                                byte[] sixthExpected = Convert.FromHexString(sixthState.GetProperty("dataSegment").GetString()!);
                                Dictionary<ushort, byte[]> sixthExpectedHeap = sixthState.GetProperty("allocations").EnumerateArray()
                                    .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                                        item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                                Dictionary<ushort, byte[]> sixthActualHeap = sixthAttempt.World.Player.Items
                                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                                foreach (var pair in sixthAttempt.World.ObjectHandles)
                                    if (!sixthActualHeap.TryGetValue(pair.Value, out byte[]? record))
                                        sixthActualHeap.Add(pair.Value, sixthAttempt.World.MapObjects[pair.Key]);
                                    else if (!record.AsSpan().SequenceEqual(sixthAttempt.World.MapObjects[pair.Key]))
                                        throw new InvalidDataException("C2 fresh level-six sixth-movement map-object heap copy differs.");
                                string sixthMessage = string.Join("\n", sixthState.GetProperty("statusCalls").EnumerateArray()
                                    .Select(call => call[1].GetString()));
                                byte[] sixthSourceData = Convert.FromHexString(sixth.GetProperty("source").GetProperty("dataSegment").GetString()!);
                                bool sixthExpectedMoved = sixthExpected[0x4e23] != sixthSourceData[0x4e23] || sixthExpected[0x4e22] != sixthSourceData[0x4e22];
                                if (sixthMove.Moved != sixthExpectedMoved ||
                                    !sixthAttempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(sixthExpected.AsSpan(0, 0x6000)) ||
                                    ItemStore.Read32(sixthAttempt.World.Player.Data, 0x4fca) != ItemStore.Read32(sixthExpected, 0x4fca) ||
                                    sixthAttempt.GeneratedFloorNextHandle != sixthState.GetProperty("nextHandle").GetUInt16() ||
                                    sixthActualHeap.Count != sixthExpectedHeap.Count || sixthExpectedHeap.Any(pair =>
                                        !sixthActualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                                    sixthMove.Message != (sixthMessage.Length == 0 ? null : sixthMessage))
                                    throw new InvalidDataException($"C2 native sixth level-six action {sixth.GetProperty("action").GetUInt16()} differs in gameplay data, RNG, message or complete heap.");
                                if (sixth.GetProperty("action").GetUInt16() == 5)
                                {
                                    foreach (JsonElement seventh in seventhMovementCases)
                                    {
                                        if (seventh.GetProperty("source").GetProperty("sha256").GetString() != sixthState.GetProperty("sha256").GetString())
                                            throw new InvalidDataException("C2 level-six seventh-action source differs from the captured 3/3/3/3/3/5 movement result.");
                                        RecoveredEpisodeTwoStartWorld seventhWorld = freshWorld with
                                        {
                                            Player = freshWorld.Player with
                                            {
                                                Data = freshData.ToArray(),
                                                Items = freshRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                                            },
                                            MapObjects = freshObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                                            ObjectHandles = freshHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
                                        };
                                        var seventhAttempt = new EpisodeTwoStartSession(image, seventhWorld, importedPartOne: false,
                                            showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
                                            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
                                        seventhAttempt.Move(10);
                                        for (int step = 0; step < 5; step++) seventhAttempt.Move(3);
                                        seventhAttempt.Move(5);
                                        EpisodeTwoMoveResult seventhMove = seventhAttempt.Move(seventh.GetProperty("action").GetUInt16());
                                        JsonElement seventhState = seventh.GetProperty("state");
                                        byte[] seventhExpected = Convert.FromHexString(seventhState.GetProperty("dataSegment").GetString()!);
                                        Dictionary<ushort, byte[]> seventhExpectedHeap = seventhState.GetProperty("allocations").EnumerateArray()
                                            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                                                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
                                        Dictionary<ushort, byte[]> seventhActualHeap = seventhAttempt.World.Player.Items
                                            .ToDictionary(pair => pair.Key, pair => pair.Value);
                                        foreach (var pair in seventhAttempt.World.ObjectHandles)
                                            if (!seventhActualHeap.TryGetValue(pair.Value, out byte[]? record))
                                                seventhActualHeap.Add(pair.Value, seventhAttempt.World.MapObjects[pair.Key]);
                                            else if (!record.AsSpan().SequenceEqual(seventhAttempt.World.MapObjects[pair.Key]))
                                                throw new InvalidDataException("C2 fresh level-six seventh-movement map-object heap copy differs.");
                                        string seventhMessage = string.Join("\n", seventhState.GetProperty("statusCalls").EnumerateArray()
                                            .Select(call => call[1].GetString()));
                                        byte[] seventhSourceData = Convert.FromHexString(seventh.GetProperty("source").GetProperty("dataSegment").GetString()!);
                                        bool seventhExpectedMoved = seventhExpected[0x4e23] != seventhSourceData[0x4e23] || seventhExpected[0x4e22] != seventhSourceData[0x4e22];
                                        if (seventhMove.Moved != seventhExpectedMoved ||
                                            !seventhAttempt.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(seventhExpected.AsSpan(0, 0x6000)) ||
                                            ItemStore.Read32(seventhAttempt.World.Player.Data, 0x4fca) != ItemStore.Read32(seventhExpected, 0x4fca) ||
                                            seventhAttempt.GeneratedFloorNextHandle != seventhState.GetProperty("nextHandle").GetUInt16() ||
                                            seventhActualHeap.Count != seventhExpectedHeap.Count || seventhExpectedHeap.Any(pair =>
                                                !seventhActualHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                                            seventhMove.Message != (seventhMessage.Length == 0 ? null : seventhMessage))
                                            throw new InvalidDataException($"C2 native seventh level-six action {seventh.GetProperty("action").GetUInt16()} differs in gameplay data, RNG, message or complete heap.");
                                    }
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                try
                {
                    attempt.Move(1);
                    throw new InvalidDataException("C2 fresh level-six movement tree admitted an uncaptured fourth action.");
                }
                catch (NotSupportedException) { }
                if (!attempt.World.Player.Data.AsSpan().SequenceEqual(afterThirdMove) ||
                    afterThirdHeap.Count != attempt.World.Player.Items.Count || afterThirdHeap.Any(pair =>
                        !attempt.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 refused fourth fresh level-six movement changed gameplay state or heap.");
            }
        }
        if (matchedThirdMoves + explicitlyRefusedThirdMoves != thirdMovementCases.Length)
            throw new InvalidDataException("C2 fresh level-six third-movement outcomes were not all matched or explicitly refused.");
        Console.WriteLine($"PASS C2 fresh level-six third movement: {matchedThirdMoves} native cases matched; {explicitlyRefusedThirdMoves} unsupported cases refused unchanged ({string.Join("; ", refusedThirdMoveCases)}).");
        Console.WriteLine("PASS C2 fresh level-six sixth movement: eight native direction cases after five east moves match gameplay data, RNG, messages and complete heap.");
        Console.WriteLine("PASS C2 fresh level-six seventh movement: eight native direction cases after five east moves then action5 match gameplay data, RNG, messages and complete heap.");
        JsonElement[] freshSouthRoute = movementTreeRoot.GetProperty("southRoute").EnumerateArray().ToArray();
        JsonElement trollBump = freshSouthRoute[3];
        if (freshSouthRoute.Length != 7 || freshSouthRoute.Any(item => item.GetProperty("action").GetUInt16() != 5) ||
            trollBump.GetProperty("source").GetProperty("sha256").GetString() !=
                thirdMovementCases[(4 * 8 + 4) * 8 + 4].GetProperty("state").GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 native level-six Troll bump does not follow the captured three-step source.");
        var trollSession = new EpisodeTwoStartSession(image, freshWorld, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, readLocalClock: () => freshClock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: freshCaches);
        trollSession.Move(10);
        trollSession.Move(5);
        trollSession.Move(5);
        trollSession.Move(5);
        EpisodeTwoMoveResult trollAttack = trollSession.Move(5);
        JsonElement trollState = trollBump.GetProperty("state");
        byte[] expectedTrollData = Convert.FromHexString(trollState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedTrollHeap = trollState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualTrollHeap = trollSession.World.Player.Items.ToDictionary(
            pair => pair.Key, pair => pair.Value);
        foreach (var pair in trollSession.World.ObjectHandles)
            if (!actualTrollHeap.TryGetValue(pair.Value, out byte[]? record))
                actualTrollHeap.Add(pair.Value, trollSession.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(trollSession.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-six Troll bump map-object heap copy differs.");
        string expectedTrollMessage = string.Join("\n", trollState.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        if (expectedTrollData[0x4fce] != 4 || trollAttack.Message != expectedTrollMessage ||
            !trollSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedTrollData.AsSpan(0, 0x6000)) ||
            ItemStore.Read32(trollSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedTrollData, 0x4fca) ||
            trollSession.GeneratedFloorNextHandle != trollState.GetProperty("nextHandle").GetUInt16() ||
            actualTrollHeap.Count != expectedTrollHeap.Count || expectedTrollHeap.Any(pair =>
                !actualTrollHeap.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-six Gruesome Troll bump differs from native combat, death, RNG, messages or complete heap.");
        Console.WriteLine("PASS C2 fresh level-six Troll encounter: native double-hit descriptor plus zero-repeat type-48 descriptor replay damage, death, RNG, messages and complete heap.");
        ReplayLevelSixEighthMovement(image, movementTreeRoot, freshWorld, freshCaches, freshClock);
        ReplayLevelSixNinthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixTenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixEleventhMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixTwelfthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixThirteenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixFourteenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixFifteenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixSixteenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixSeventeenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSixEighteenthMovement(image, freshWorld, freshCaches, freshClock);
        ReplayLevelSevenSouthwestEntryMovement(image, freshClock);
        ReplayLevelSixFreshSearch(image, root, freshWorld, freshCaches, freshClock);
        JsonElement[] nativeMovementCases = root.GetProperty("level7Movement").EnumerateArray().ToArray();
        if (!nativeMovementCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 native level-seven movement fixture must cover each of the eight directions.");
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = source.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-seven stair source has unresolved map object {index}.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var caches = new Dictionary<ushort, byte[]>();
        JsonElement[] nativeBlocks = source.GetProperty("globalAllocations").EnumerateArray().ToArray();
        for (int level = 3; level <= 5; level++)
        {
            ushort handle = ItemStore.Word(data, 0x3d9c + level * 36);
            if (handle != 0)
                caches.Add(handle, Convert.FromHexString(nativeBlocks.Single(item =>
                    item.GetProperty("handle").GetUInt16() == handle).GetProperty("hex").GetString()!));
        }
        DateTime nativeClock = DateTime.ParseExact("2026-10-18 10:59:28", "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture);
        if (StartupClockRules.Sample(() => nativeClock, StartupClockRules.CompiledDefault) != 0xee80d900)
            throw new InvalidDataException("C2 level-seven fixture clock no longer yields its captured native floor seed.");
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault, generatedFloorCaches: caches);
        try { session.Move(10); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 recorded level-six down stair did not reach captured level-seven construction.", exception);
        }

        byte[] expectedData = Convert.FromHexString(root.GetProperty("level7").GetProperty("state")
            .GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = root.GetProperty("level7").GetProperty("state")
            .GetProperty("allocations").EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-seven stair map-object heap copy differs from its world record.");
        if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            ItemStore.Word(session.World.Player.Data, 0x0096) != 7 ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 public level-six-to-seven stair replay differs from native gameplay data, RNG or complete heap.");

        EpisodeTwoStartSession CreateLevelSevenSession()
        {
            var movementWorld = world with
            {
                Player = world.Player with
                {
                    Data = data.ToArray(),
                    Items = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var movementSession = new EpisodeTwoStartSession(image, movementWorld,
                importedPartOne: false, showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches);
            movementSession.Move(10);
            return movementSession;
        }

        foreach (JsonElement movement in nativeMovementCases)
        {
            var movementSession = CreateLevelSevenSession();
            EpisodeTwoMoveResult movementResult = movementSession.Move(movement.GetProperty("action").GetUInt16());
            byte[] movementExpectedData = Convert.FromHexString(movement.GetProperty("state")
                .GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> movementExpectedRecords = movement.GetProperty("state")
                .GetProperty("allocations").EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> movementActualRecords = movementSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                if (!movementActualRecords.TryGetValue(pair.Value, out byte[]? record))
                    movementActualRecords.Add(pair.Value, movementSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(movementSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException($"C2 level-seven action{movement.GetProperty("action").GetUInt16()} map-object heap copy differs.");
            bool expectedMoved = movementExpectedData[0x4e23] != expectedData[0x4e23] ||
                movementExpectedData[0x4e22] != expectedData[0x4e22];
            if (movementResult.Moved != expectedMoved ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(movementExpectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(movementSession.World.Player.Data, 0x4fca) != ItemStore.Read32(movementExpectedData, 0x4fca) ||
                movementActualRecords.Count != movementExpectedRecords.Count || movementExpectedRecords.Any(pair =>
                    !movementActualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven action{movement.GetProperty("action").GetUInt16()} differs from native data, RNG, result or complete heap.");
        }

        JsonElement[] nativeMovementFollowups = root.GetProperty("level7MovementFollowups").EnumerateArray().ToArray();
        if (nativeMovementFollowups.Length != 64)
            throw new InvalidDataException("C2 level-seven movement follow-up fixture must cover 64 second actions.");
        foreach (JsonElement followup in nativeMovementFollowups)
        {
            var followupSession = CreateLevelSevenSession();
            ushort firstAction = followup.GetProperty("firstAction").GetUInt16();
            _ = followupSession.Move(firstAction);
            EpisodeTwoMoveResult managed = followupSession.Move(followup.GetProperty("action").GetUInt16());
            byte[] before = Convert.FromHexString(followup.GetProperty("source").GetProperty("dataSegment").GetString()!);
            byte[] expected = Convert.FromHexString(followup.GetProperty("state").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedItems = followup.GetProperty("state").GetProperty("allocations")
                .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualItems = followupSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in followupSession.World.ObjectHandles)
                if (!actualItems.TryGetValue(pair.Value, out byte[]? record))
                    actualItems.Add(pair.Value, followupSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(followupSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-seven follow-up map-object heap copy differs from its world record.");
            string[] expectedMessages = followup.GetProperty("state").GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expected[0x4e23] != before[0x4e23] || expected[0x4e22] != before[0x4e22];
            if (managed.Moved != expectedMoved || managed.Message !=
                    (expectedMessages.Length == 0 ? null : string.Join("\n", expectedMessages)) ||
                !followupSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(followupSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                actualItems.Count != expectedItems.Count || expectedItems.Any(pair =>
                    !actualItems.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven follow-up {firstAction}/{followup.GetProperty("action").GetUInt16()} differs from native data, RNG, result, messages or complete heap.");
        }

        JsonElement[] nativeMovementThirdActions = root.GetProperty("level7MovementThirdActions").EnumerateArray().ToArray();
        if (nativeMovementThirdActions.Length != 512)
            throw new InvalidDataException("C2 level-seven movement fixture must cover 512 third actions.");
        foreach (JsonElement thirdAction in nativeMovementThirdActions)
        {
            var thirdSession = CreateLevelSevenSession();
            ushort firstAction = thirdAction.GetProperty("firstAction").GetUInt16();
            ushort secondAction = thirdAction.GetProperty("secondAction").GetUInt16();
            _ = thirdSession.Move(firstAction);
            _ = thirdSession.Move(secondAction);
            EpisodeTwoMoveResult managed = thirdSession.Move(thirdAction.GetProperty("action").GetUInt16());
            byte[] before = Convert.FromHexString(thirdAction.GetProperty("source").GetProperty("dataSegment").GetString()!);
            byte[] expected = Convert.FromHexString(thirdAction.GetProperty("state").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedItems = thirdAction.GetProperty("state").GetProperty("allocations")
                .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualItems = thirdSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in thirdSession.World.ObjectHandles)
                if (!actualItems.TryGetValue(pair.Value, out byte[]? record))
                    actualItems.Add(pair.Value, thirdSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(thirdSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-seven third-action map-object heap copy differs from its world record.");
            string[] expectedMessages = thirdAction.GetProperty("state").GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expected[0x4e23] != before[0x4e23] || expected[0x4e22] != before[0x4e22];
            if (managed.Moved != expectedMoved || managed.Message !=
                    (expectedMessages.Length == 0 ? null : string.Join("\n", expectedMessages)) ||
                !thirdSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(thirdSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                actualItems.Count != expectedItems.Count || expectedItems.Any(pair =>
                    !actualItems.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven third action {firstAction}/{secondAction}/{thirdAction.GetProperty("action").GetUInt16()} differs from native data, RNG, result, messages or complete heap.");
        }

        JsonElement[] routeFourthActions = root.GetProperty("level7RouteFourthActions").EnumerateArray().ToArray();
        if (routeFourthActions.Length != 8)
            throw new InvalidDataException("C2 level-seven route fork fixture must cover all eight fourth actions.");
        foreach (JsonElement fourthAction in routeFourthActions)
        {
            var routeSession = CreateLevelSevenSession();
            _ = routeSession.Move(5);
            _ = routeSession.Move(5);
            _ = routeSession.Move(5);
            EpisodeTwoMoveResult managed = routeSession.Move(fourthAction.GetProperty("action").GetUInt16());
            byte[] before = Convert.FromHexString(fourthAction.GetProperty("source").GetProperty("dataSegment").GetString()!);
            byte[] expected = Convert.FromHexString(fourthAction.GetProperty("state").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedItems = fourthAction.GetProperty("state").GetProperty("allocations")
                .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualItems = routeSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in routeSession.World.ObjectHandles)
                if (!actualItems.TryGetValue(pair.Value, out byte[]? record))
                    actualItems.Add(pair.Value, routeSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(routeSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-seven route-fork map-object heap copy differs from its world record.");
            string[] expectedMessages = fourthAction.GetProperty("state").GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
            bool expectedMoved = expected[0x4e23] != before[0x4e23] || expected[0x4e22] != before[0x4e22];
            ushort action = fourthAction.GetProperty("action").GetUInt16();
            if (managed.Moved != expectedMoved || managed.Message !=
                    (expectedMessages.Length == 0 ? null : string.Join("\n", expectedMessages)) ||
                !routeSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(routeSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expected, 0x4fca) ||
                actualItems.Count != expectedItems.Count || expectedItems.Any(pair =>
                    !actualItems.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 level-seven route-fork fourth action {action} differs from native data, RNG, result, messages or complete heap.");
        }

        var approachWorld = world with
        {
            Player = world.Player with
            {
                Data = data.ToArray(),
                Items = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
            },
            MapObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            ObjectHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value)
        };
        var approachSession = new EpisodeTwoStartSession(image, approachWorld,
            importedPartOne: false, showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: caches);
        approachSession.Move(10);
        JsonElement[] approachCases = root.GetProperty("level7SecretApproach").EnumerateArray().ToArray();
        if (!approachCases.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(new ushort[] { 5, 5, 5, 4, 4, 4, 42, 42 }))
            throw new InvalidDataException("C2 level-seven hidden-wall approach fixture actions changed.");
        JsonElement[] searchEntries = root.GetProperty("level7SearchHandlerEntries").EnumerateArray().ToArray();
        if (searchEntries.Length != 2 || searchEntries[0].GetProperty("x").GetInt32() != 52 ||
            searchEntries[0].GetProperty("y").GetInt32() != 8 || searchEntries[0].GetProperty("clock").GetUInt32() != 201 ||
            searchEntries[1].GetProperty("clock").GetUInt32() != 801)
            throw new InvalidDataException("C2 level-seven Search fixture did not enter the native handler at the captured wall approach.");
        foreach (JsonElement approach in approachCases)
        {
            EpisodeTwoMoveResult result = approachSession.Move(approach.GetProperty("action").GetUInt16());
            JsonElement expected = approach.GetProperty("state");
            expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            expectedRecords = expected.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = approachSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in approachSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, approachSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(approachSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-seven hidden-wall approach map-object heap differs.");
            string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            int firstDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
                approachSession.World.Player.Data[index] != expectedData[index], -1);
            string recordDifference = string.Join(",", expectedRecords.Where(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
                .Take(5).Select(pair => $"{pair.Key:x4}"));
            if (!approachSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(approachSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                result.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-seven hidden-wall approach action{approach.GetProperty("action").GetUInt16()} differs: data@{firstDataDifference:x4} actual={(firstDataDifference < 0 ? "same" : approachSession.World.Player.Data[firstDataDifference].ToString("x2"))} expected={(firstDataDifference < 0 ? "same" : expectedData[firstDataDifference].ToString("x2"))}, records={recordDifference}, message={result.Message ?? "<null>"}/{expectedMessage}.");
        }
        byte[] revealedWall = approachSession.World.Player.Data.AsSpan(0x0cf2 + (9 * 64 + 52) * 3, 3).ToArray();
        if (!revealedWall.AsSpan().SequenceEqual(new byte[] { 0x10, 0x02, 0x00 }))
            throw new InvalidDataException("C2 level-seven native Search no longer reveals the captured secret wall as a closed door.");

        var doorSession = new EpisodeTwoStartSession(image, approachWorld,
            importedPartOne: false, showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorCaches: caches);
        doorSession.Move(10);
        foreach (ushort action in new ushort[] { 5, 5, 5, 4, 4, 4, 42 }) doorSession.Move(action);
        EpisodeTwoMoveResult doorStep = doorSession.Move(root.GetProperty("level7SecretDoorEntry").GetProperty("action").GetUInt16());
        JsonElement doorState = root.GetProperty("level7SecretDoorEntry").GetProperty("state");
        expectedData = Convert.FromHexString(doorState.GetProperty("dataSegment").GetString()!);
        expectedRecords = doorState.GetProperty("allocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in doorSession.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-seven hidden-door entry map-object heap differs.");
        int doorDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            doorSession.World.Player.Data[index] != expectedData[index], -1);
        string doorRecordDifference = string.Join(",", expectedRecords.Where(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
            .Take(5).Select(pair => $"{pair.Key:x4}"));
        if (!doorStep.Moved || doorStep.Message is not null ||
            !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            doorSession.World.Player.Data[0x4e23] != 52 || doorSession.World.Player.Data[0x4e22] != 9 ||
            doorSession.World.Player.Data[0x0cf2 + (9 * 64 + 52) * 3] != 0x11)
            throw new InvalidDataException($"C2 level-seven movement through the native revealed secret door differs: data@{doorDataDifference:x4} actual={(doorDataDifference < 0 ? "same" : doorSession.World.Player.Data[doorDataDifference].ToString("x2"))} expected={(doorDataDifference < 0 ? "same" : expectedData[doorDataDifference].ToString("x2"))}, records={doorRecordDifference}, moved={doorStep.Moved}, message={doorStep.Message ?? "<null>"}, player={doorSession.World.Player.Data[0x4e23]},{doorSession.World.Player.Data[0x4e22]}.");

        JsonElement[] descentRoute = root.GetProperty("level7DescentRoute").EnumerateArray().ToArray();
        if (descentRoute.Length != 46)
            throw new InvalidDataException("C2 level-seven stair route fixture must cover its 46 captured native actions.");
        for (int routeIndex = 0; routeIndex < descentRoute.Length; routeIndex++)
        {
            JsonElement routeStep = descentRoute[routeIndex];
            JsonElement nativeStep = routeStep.GetProperty("state");
            expectedData = Convert.FromHexString(nativeStep.GetProperty("dataSegment").GetString()!);
            expectedRecords = nativeStep.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            EpisodeTwoMoveResult routeMove;
            try { routeMove = doorSession.Move(routeStep.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-seven route action {routeIndex + 1} was refused at ({doorSession.World.Player.Data[0x4e23]},{doorSession.World.Player.Data[0x4e22]}).", exception);
            }
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-seven descent route map-object heap differs from its world record.");
            string routeMessage = string.Join("\n", nativeStep.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            int routeDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
                doorSession.World.Player.Data[index] != expectedData[index], -1);
            string routeRecordDifference = string.Join(",", expectedRecords.Where(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
                .Take(5).Select(pair => $"{pair.Key:x4}"));
            if (!routeMove.Moved ||
                !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                routeMove.Message != (routeMessage.Length == 0 ? null : routeMessage))
                throw new InvalidDataException($"C2 level-seven captured route step {routeIndex + 1} action{routeStep.GetProperty("action").GetUInt16()} differs: data@{routeDataDifference:x4}, rng {ItemStore.Read32(doorSession.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, records={routeRecordDifference}, counts={actualRecords.Count}/{expectedRecords.Count}, extra handles={string.Join(",", actualRecords.Keys.Except(expectedRecords.Keys).Select(handle => $"{handle:x4}"))}, moved={routeMove.Moved}, message={routeMove.Message ?? "<null>"}/{routeMessage}.");
        }
        if (doorSession.World.Player.Data[0x4e23] != 30 || doorSession.World.Player.Data[0x4e22] != 12)
            throw new InvalidDataException("C2 level-seven native route no longer ends at the second level-eight stair.");

        JsonElement nativeLevelEight = root.GetProperty("level8Descent");
        JsonElement[] nativeLevelEightHiddenWallRoute = nativeLevelEight.GetProperty("hiddenWallRoute")
            .EnumerateArray().ToArray();
        if (!nativeLevelEightHiddenWallRoute.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(new ushort[] { 1, 1, 1, 3, 3, 1 }))
            throw new InvalidDataException("C2 level-eight hidden-wall approach must match the six captured native actions.");
        JsonElement[] nativeLevelEightHiddenWallSearches = nativeLevelEight.GetProperty("hiddenWallSearches")
            .EnumerateArray().ToArray();
        if (nativeLevelEightHiddenWallSearches.Length != 2)
            throw new InvalidDataException("C2 level-eight hidden-wall fixture must include the miss and revealing Search.");
        EpisodeTwoMoveResult levelEightMove;
        try { levelEightMove = doorSession.Move(10); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 captured second level-seven down stair did not construct level eight.", exception);
        }
        expectedData = Convert.FromHexString(nativeLevelEight.GetProperty("state").GetProperty("dataSegment").GetString()!);
        expectedRecords = nativeLevelEight.GetProperty("state").GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in doorSession.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-eight descent map-object heap copy differs from its world record.");
        int levelEightDataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            doorSession.World.Player.Data[index] != expectedData[index], -1);
        string levelEightStatus = string.Join("\n", nativeLevelEight.GetProperty("state").GetProperty("statusCalls")
            .EnumerateArray().Select(call => call[1].GetString()));
        if (!levelEightMove.Moved || ItemStore.Word(doorSession.World.Player.Data, 0x0096) != 8 ||
            !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            levelEightMove.Message != (levelEightStatus.Length == 0 ? null : levelEightStatus))
            throw new InvalidDataException($"C2 captured level-eight descent differs: data@{levelEightDataDifference:x4}, RNG {ItemStore.Read32(doorSession.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, heap {actualRecords.Count}/{expectedRecords.Count}, moved={levelEightMove.Moved}, message={levelEightMove.Message ?? "<null>"}/{levelEightStatus}.");

        JsonElement[] levelEightMovement = nativeLevelEight.GetProperty("movement").EnumerateArray().ToArray();
        if (!levelEightMovement.Select(item => item.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-eight entry fixture must cover each of the eight directions.");
        foreach (JsonElement movement in levelEightMovement)
        {
            var movementWorld = world with
            {
                Player = world.Player with
                {
                    Data = data.ToArray(),
                    Items = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var movementSession = new EpisodeTwoStartSession(image, movementWorld,
                importedPartOne: false, showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
            movementSession.Move(10);
            foreach (JsonElement approach in root.GetProperty("level7SecretApproach").EnumerateArray().Take(7))
                movementSession.Move(approach.GetProperty("action").GetUInt16());
            movementSession.Move(root.GetProperty("level7SecretDoorEntry").GetProperty("action").GetUInt16());
            foreach (JsonElement routeStep in root.GetProperty("level7DescentRoute").EnumerateArray())
                movementSession.Move(routeStep.GetProperty("action").GetUInt16());
            movementSession.Move(10);
            EpisodeTwoMoveResult movementResult = movementSession.Move(movement.GetProperty("action").GetUInt16());
            JsonElement movementState = movement.GetProperty("state");
            byte[] movementData = Convert.FromHexString(movementState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> movementRecords = movementState.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = movementSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, movementSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(movementSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-eight movement map-object heap copy differs.");
            bool expectedMoved = movementData[0x4e23] != expectedData[0x4e23] ||
                movementData[0x4e22] != expectedData[0x4e22];
            string movementStatus = string.Join("\n", movementState.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (movementResult.Moved != expectedMoved ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(movementData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(movementSession.World.Player.Data, 0x4fca) != ItemStore.Read32(movementData, 0x4fca) ||
                actualRecords.Count != movementRecords.Count || movementRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                movementResult.Message != (movementStatus.Length == 0 ? null : movementStatus))
                throw new InvalidDataException($"C2 level-eight action{movement.GetProperty("action").GetUInt16()} differs from native data, RNG, result or complete heap.");
        }

        JsonElement[] levelEightEastRoute = nativeLevelEight.GetProperty("eastRoute").EnumerateArray().ToArray();
        if (levelEightEastRoute.Length != 12 || levelEightEastRoute.Any(item => item.GetProperty("action").GetUInt16() != 3))
            throw new InvalidDataException("C2 level-eight native east-corridor fixture must contain twelve east actions.");
        foreach (JsonElement step in levelEightEastRoute)
        {
            EpisodeTwoMoveResult move = doorSession.Move(step.GetProperty("action").GetUInt16());
            JsonElement state = step.GetProperty("state");
            expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            expectedRecords = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-eight east-route map-object heap copy differs.");
            string expectedMessage = string.Join("\n", state.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (!move.Moved || !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                doorSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-eight east action differs from native state at ({expectedData[0x4e23]},{expectedData[0x4e22]}).");
        }
        JsonElement[] levelEightEastContinuation = nativeLevelEight.GetProperty("eastContinuation").EnumerateArray().ToArray();
        if (levelEightEastContinuation.Length != 6 || levelEightEastContinuation.Any(item => item.GetProperty("action").GetUInt16() != 3))
            throw new InvalidDataException("C2 level-eight east-corridor continuation fixture changed.");
        foreach (JsonElement step in levelEightEastContinuation)
        {
            EpisodeTwoMoveResult move = doorSession.Move(3);
            JsonElement state = step.GetProperty("state"), sourceState = step.GetProperty("source");
            expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            byte[] sourceData = Convert.FromHexString(sourceState.GetProperty("dataSegment").GetString()!);
            expectedRecords = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-eight east-continuation map-object heap copy differs.");
            bool expectedMoved = expectedData[0x4e23] != sourceData[0x4e23] || expectedData[0x4e22] != sourceData[0x4e22];
            string expectedMessage = string.Join("\n", state.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (move.Moved != expectedMoved || !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                doorSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-eight east continuation differs from native at allocator handle 0x{state.GetProperty("nextHandle").GetUInt16():x4}.");
        }

        JsonElement[] postCorridorMovement = nativeLevelEight.GetProperty("postCorridorMovement").EnumerateArray().ToArray();
        JsonElement northMovement = postCorridorMovement.Single(item => item.GetProperty("action").GetUInt16() == 2);
        EpisodeTwoMoveResult northMove = doorSession.Move(2);
        JsonElement northState = northMovement.GetProperty("state");
        expectedData = Convert.FromHexString(northState.GetProperty("dataSegment").GetString()!);
        expectedRecords = northState.GetProperty("allocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in doorSession.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-eight north continuation map-object heap copy differs.");
        string northMessage = string.Join("\n", northState.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        if (!northMove.Moved || doorSession.World.Player.Data[0x4e23] != 52 || doorSession.World.Player.Data[0x4e22] != 34 ||
            !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            doorSession.GeneratedFloorNextHandle != northState.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            northMove.Message != (northMessage.Length == 0 ? null : northMessage))
            throw new InvalidDataException($"C2 level-eight north continuation differs from native at ({expectedData[0x4e23]},{expectedData[0x4e22]}).");

        JsonElement[] northEastRoute = nativeLevelEight.GetProperty("northEastRoute").EnumerateArray().ToArray();
        if (northEastRoute.Length != 9 || northEastRoute.Any(item => item.GetProperty("action").GetUInt16() != 3))
            throw new InvalidDataException("C2 level-eight north/east corridor fixture changed.");
        foreach (JsonElement step in northEastRoute)
        {
            EpisodeTwoMoveResult move = doorSession.Move(3);
            JsonElement state = step.GetProperty("state"), sourceState = step.GetProperty("source");
            expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            byte[] sourceData = Convert.FromHexString(sourceState.GetProperty("dataSegment").GetString()!);
            expectedRecords = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-eight north/east map-object heap copy differs.");
            bool expectedMoved = expectedData[0x4e23] != sourceData[0x4e23] || expectedData[0x4e22] != sourceData[0x4e22];
            string expectedMessage = string.Join("\n", state.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (move.Moved != expectedMoved || !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                doorSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-eight north/east action differs from native at ({expectedData[0x4e23]},{expectedData[0x4e22]}).");
        }
        JsonElement northOfNorthEast = nativeLevelEight.GetProperty("afterNorthEastMovement").EnumerateArray()
            .Single(item => item.GetProperty("action").GetUInt16() == 1);
        EpisodeTwoMoveResult upperMove = doorSession.Move(1);
        JsonElement upperState = northOfNorthEast.GetProperty("state");
        expectedData = Convert.FromHexString(upperState.GetProperty("dataSegment").GetString()!);
        expectedRecords = upperState.GetProperty("allocations").EnumerateArray().ToDictionary(
            item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in doorSession.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-eight upper-corridor map-object heap copy differs.");
        string upperMessage = string.Join("\n", upperState.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()));
        if (!upperMove.Moved || doorSession.World.Player.Data[0x4e23] != 60 || doorSession.World.Player.Data[0x4e22] != 33 ||
            !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            doorSession.GeneratedFloorNextHandle != upperState.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
            upperMove.Message != (upperMessage.Length == 0 ? null : upperMessage))
            throw new InvalidDataException("C2 level-eight upper-corridor move differs from native.");

        JsonElement[] upperCorridorWestRoute = nativeLevelEight.GetProperty("upperCorridorWestRoute").EnumerateArray().ToArray();
        if (upperCorridorWestRoute.Length != 7 || upperCorridorWestRoute.Any(item => item.GetProperty("action").GetUInt16() != 7))
            throw new InvalidDataException("C2 level-eight upper-corridor west route fixture changed.");
        foreach (JsonElement step in upperCorridorWestRoute)
        {
            EpisodeTwoMoveResult move = doorSession.Move(7);
            JsonElement state = step.GetProperty("state"), sourceState = step.GetProperty("source");
            expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            byte[] sourceData = Convert.FromHexString(sourceState.GetProperty("dataSegment").GetString()!);
            expectedRecords = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-eight west-route map-object heap copy differs.");
            bool expectedMoved = expectedData[0x4e23] != sourceData[0x4e23] || expectedData[0x4e22] != sourceData[0x4e22];
            string expectedMessage = string.Join("\n", state.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (move.Moved != expectedMoved || !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                doorSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-eight west action differs from native at ({expectedData[0x4e23]},{expectedData[0x4e22]}).");
        }

        var southSpurSteps = new List<(JsonElement Step, ushort Action)>();
        southSpurSteps.Add((nativeLevelEight.GetProperty("afterWestMovement").EnumerateArray()
            .Single(item => item.GetProperty("action").GetUInt16() == 6), 6));
        southSpurSteps.Add((nativeLevelEight.GetProperty("afterWestRouteMovement").EnumerateArray()
            .Single(item => item.GetProperty("action").GetUInt16() == 4), 4));
        southSpurSteps.Add((nativeLevelEight.GetProperty("afterWestSouthMovement").EnumerateArray()
            .Single(item => item.GetProperty("action").GetUInt16() == 5), 5));
        southSpurSteps.AddRange(nativeLevelEight.GetProperty("westSouthRoute").EnumerateArray()
            .Select(item => (item, (ushort)5)));
        foreach ((JsonElement step, ushort action) in southSpurSteps)
        {
            byte oldX = doorSession.World.Player.Data[0x4e23], oldY = doorSession.World.Player.Data[0x4e22];
            EpisodeTwoMoveResult move = doorSession.Move(action);
            JsonElement state = step.GetProperty("state");
            expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            expectedRecords = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-eight south-spur map-object heap copy differs.");
            bool expectedMoved = expectedData[0x4e23] != oldX || expectedData[0x4e22] != oldY;
            string expectedMessage = string.Join("\n", state.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            if (move.Moved != expectedMoved || !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                doorSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-eight south-spur action{action} differs from native at ({expectedData[0x4e23]},{expectedData[0x4e22]}).");
        }

        JsonElement nativeLevelEightSearch = nativeLevelEight.GetProperty("search");
        JsonElement levelEightSearchState = nativeLevelEightSearch.GetProperty("state");
        EpisodeTwoMoveResult levelEightSearch = doorSession.Move(42);
        expectedData = Convert.FromHexString(levelEightSearchState.GetProperty("dataSegment").GetString()!);
        expectedRecords = levelEightSearchState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in doorSession.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-eight Search map-object heap copy differs.");
        string levelEightSearchStatus = string.Join("\n", levelEightSearchState.GetProperty("statusCalls")
            .EnumerateArray().Select(call => call[1].GetString()));
        int levelEightSearchDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
            doorSession.World.Player.Data[index] != expectedData[index], -1);
        string levelEightSearchRecordDifference = string.Join(",", expectedRecords.Where(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
            .Take(5).Select(pair => $"{pair.Key:x4}"));
        if (!levelEightSearch.Moved || levelEightSearch.Message != (levelEightSearchStatus.Length == 0 ? null : levelEightSearchStatus) ||
            doorSession.GeneratedFloorNextHandle != levelEightSearchState.GetProperty("nextHandle").GetUInt16() ||
            !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level-eight Search differs from native: data@{levelEightSearchDifference:x4}, RNG={ItemStore.Read32(doorSession.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, clock={ItemStore.Read32(doorSession.World.Player.Data, 0x3d0a):x8}/{ItemStore.Read32(expectedData, 0x3d0a):x8}, record={levelEightSearchRecordDifference}, cursor={doorSession.GeneratedFloorNextHandle:x4}/{levelEightSearchState.GetProperty("nextHandle").GetUInt16():x4}, message={levelEightSearch.Message ?? "<null>"}/{levelEightSearchStatus}, heap={actualRecords.Count}/{expectedRecords.Count}.");

        void CompareCapturedLevelEightAction(EpisodeTwoMoveResult actual, JsonElement state, string label)
        {
            expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            expectedRecords = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            actualRecords = doorSession.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in doorSession.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualRecords.Add(pair.Value, doorSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(doorSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException($"C2 {label} map-object heap copy differs.");
            string status = string.Join("\n", state.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index =>
                doorSession.World.Player.Data[index] != expectedData[index], -1);
            string recordDifference = string.Join(",", expectedRecords.Where(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value))
                .Take(4).Select(pair => $"{pair.Key:x4}"));
            if (!actual.Moved || actual.Message != (status.Length == 0 ? null : status) ||
                doorSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                !doorSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(doorSession.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 {label} differs from native: data@{difference:x4}, RNG={ItemStore.Read32(doorSession.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, cursor={doorSession.GeneratedFloorNextHandle:x4}/{state.GetProperty("nextHandle").GetUInt16():x4}, records={actualRecords.Count}/{expectedRecords.Count} ({recordDifference}), moved={actual.Moved}, message={actual.Message ?? "<null>"}/{status}.");
        }

        foreach (JsonElement routeStep in nativeLevelEightHiddenWallRoute)
            CompareCapturedLevelEightAction(doorSession.Move(routeStep.GetProperty("action").GetUInt16()),
                routeStep.GetProperty("state"), "level-eight hidden-wall approach");
        for (int searchIndex = 0; searchIndex < nativeLevelEightHiddenWallSearches.Length; searchIndex++)
            CompareCapturedLevelEightAction(doorSession.Move(42),
                nativeLevelEightHiddenWallSearches[searchIndex].GetProperty("state"),
                $"level-eight hidden-wall Search {searchIndex + 1}");
        CompareCapturedLevelEightAction(doorSession.Move(1),
            nativeLevelEight.GetProperty("hiddenDoorAttempt").GetProperty("state"),
            "level-eight hidden-door movement attempt");
        if (doorSession.World.Player.Data[0x4e23] != 56 || doorSession.World.Player.Data[0x4e22] != 32 ||
            doorSession.World.Player.Data[0x0cf2 + (32 * 64 + 56) * 3] != 0x11)
            throw new InvalidDataException("C2 level-eight second Search no longer reveals the door that the north move opens and enters at (56,32).");

        try { session.Move(9); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 recorded level-seven up stair did not restore the cached level-six floor.", exception);
        }
        expectedData = Convert.FromHexString(root.GetProperty("level7Return").GetProperty("state")
            .GetProperty("dataSegment").GetString()!);
        byte[] levelSixReturnData = expectedData;
        expectedRecords = root.GetProperty("level7Return").GetProperty("state").GetProperty("allocations")
            .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-seven return map-object heap copy differs from its world record.");
        if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            ItemStore.Word(session.World.Player.Data, 0x0096) != 6 ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 public level-seven-to-six stair replay differs from native gameplay data, RNG or complete heap.");

        var reentryCacheSnapshot = caches.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        EpisodeTwoMoveResult reentryMove = session.Move(10);
        JsonElement nativeReentryState = nativeLevelSixReentry.GetProperty("state");
        expectedData = Convert.FromHexString(nativeReentryState.GetProperty("dataSegment").GetString()!);
        expectedRecords = nativeReentryState.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record))
                actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 cached level-seven re-entry map-object heap differs.");
        if (!reentryMove.Moved || reentryMove.Message is not null ||
            !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            ItemStore.Word(session.World.Player.Data, 0x0096) != 7 ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 cached level-six-to-seven re-entry differs from native gameplay data, RNG or complete heap.");
        foreach (JsonElement movement in nativeLevelSevenReentryMoves)
        {
            var movementWorld = world with
            {
                Player = world.Player with
                {
                    Data = data.ToArray(),
                    Items = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var movementSession = new EpisodeTwoStartSession(image, movementWorld,
                importedPartOne: false, showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches);
            movementSession.Move(10);
            movementSession.Move(9);
            movementSession.Move(10);
            EpisodeTwoMoveResult movementResult = movementSession.Move(movement.GetProperty("action").GetUInt16());
            JsonElement nativeMovement = movement.GetProperty("state");
            byte[] movementData = Convert.FromHexString(nativeMovement.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> movementRecords = nativeMovement.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualMovementRecords = movementSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                if (!actualMovementRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualMovementRecords.Add(pair.Value, movementSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(movementSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-seven re-entry map-object heap differs.");
            byte[] nativeReentryData = Convert.FromHexString(nativeLevelSixReentry.GetProperty("state")
                .GetProperty("dataSegment").GetString()!);
            bool expectedMoved = movementData[0x4e23] != nativeReentryData[0x4e23] ||
                movementData[0x4e22] != nativeReentryData[0x4e22];
            string[] capturedMessages = nativeMovement.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            if (!capturedMessages.SequenceEqual(["No stairs down here"]))
                throw new InvalidDataException("C2 level-seven re-entry movement fixture lost its stair-prelude status call.");
            if (movementResult.Moved != expectedMoved ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(movementData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(movementSession.World.Player.Data, 0x4fca) != ItemStore.Read32(movementData, 0x4fca) ||
                actualMovementRecords.Count != movementRecords.Count || movementRecords.Any(pair =>
                    !actualMovementRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                movementResult.Message is not null)
                throw new InvalidDataException($"C2 cached level-seven action{movement.GetProperty("action").GetUInt16()} differs from native gameplay data, RNG or complete heap.");
        }
        caches.Clear();
        foreach (var pair in reentryCacheSnapshot) caches.Add(pair.Key, pair.Value);

        foreach (JsonElement movement in nativeLevelSixMovementCases)
        {
            var movementWorld = world with
            {
                Player = world.Player with
                {
                    Data = data.ToArray(),
                    Items = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
                },
                MapObjects = objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
                ObjectHandles = handles.ToDictionary(pair => pair.Key, pair => pair.Value)
            };
            var movementSession = new EpisodeTwoStartSession(image, movementWorld,
                importedPartOne: false, showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorCaches: caches);
            movementSession.Move(10);
            movementSession.Move(9);
            EpisodeTwoMoveResult move = movementSession.Move(movement.GetProperty("action").GetUInt16());
            JsonElement expectedMove = movement.GetProperty("state");
            byte[] movementData = Convert.FromHexString(expectedMove.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> movementRecords = expectedMove.GetProperty("allocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualMovementRecords = movementSession.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in movementSession.World.ObjectHandles)
                if (!actualMovementRecords.TryGetValue(pair.Value, out byte[]? record))
                    actualMovementRecords.Add(pair.Value, movementSession.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(movementSession.World.MapObjects[pair.Key]))
                    throw new InvalidDataException("C2 level-six movement map-object heap copy differs from its world record.");
            bool expectedMoved = movementData[0x4e23] != levelSixReturnData[0x4e23] || movementData[0x4e22] != levelSixReturnData[0x4e22];
            if (!expectedMove.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(["No stairs down here"]))
                throw new InvalidDataException("C2 level-six return movement fixture lost its stair-prelude status call.");
            if (move.Moved != expectedMoved ||
                !movementSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(movementData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(movementSession.World.Player.Data, 0x4fca) != ItemStore.Read32(movementData, 0x4fca) ||
                actualMovementRecords.Count != movementRecords.Count || movementRecords.Any(pair =>
                    !actualMovementRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)) ||
                move.Message is not null)
            {
                throw new InvalidDataException($"C2 captured level-six action{movement.GetProperty("action").GetUInt16()} differs from native gameplay data, RNG, message or complete heap.");
            }
        }
    }

    static void ReplayLevelEightHiddenGlyphFrontier(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eight-hidden-glyph-frontier-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "6692cbc684aa05a0fde12c97d63b2da3a8e175aeacee82ec228697f65ef8c020")
            throw new InvalidDataException("C2 level-eight hidden-glyph fixture bytes changed.");
        using var stream = new MemoryStream(compressed); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        string parentPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        byte[] parentBytes = File.ReadAllBytes(parentPath);
        using var parentStream = new MemoryStream(parentBytes); using var parentGzip = new GZipStream(parentStream, CompressionMode.Decompress);
        using var parent = JsonDocument.Parse(parentGzip);
        JsonElement source = parent.RootElement.GetProperty("level8Descent").GetProperty("hiddenDoorAttempt").GetProperty("state");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(parentBytes)) ||
            root.GetProperty("resultSha256").GetString() != "403990fd85038f6c820791c79a6b9139340bac0fef1ad8433b9b72659a7452e2" ||
            root.GetProperty("sourceStateSha256").GetString() != source.GetProperty("sha256").GetString() ||
            root.GetProperty("entry").GetProperty("sourceSha256").GetString() != source.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 level-eight hidden-glyph fixture lineage or source state changed.");
        if (Convert.ToHexStringLower(SHA256.HashData(image.Data(image.Segments[15]).AsSpan(0x1d60, 680))) !=
            "d8b162fb95ef2c792c6c6c0427f19a07d5f9a3f82d2303e4a579681bf7414d62")
            throw new InvalidDataException("C2 level-eight Wizard handler instructions changed.");

        RecoveredEpisodeTwoStartWorld BuildWorld(JsonElement state)
        {
            byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            var records = state.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                    throw new InvalidDataException($"C2 level-eight glyph state has unresolved map object {index}.");
                objects.Add((byte)index, record); handles.Add((byte)index, handle); records.Remove(handle);
            }
            return new(new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records), 64, 64,
                new(data[0x4e23], data[0x4e22]), objects, handles);
        }

        void Compare(EpisodeTwoStartSession session, JsonElement expectedState, string label)
        {
            byte[] expectedData = Convert.FromHexString(expectedState.GetProperty("dataSegment").GetString()!);
            var expectedRecords = expectedState.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            var actualRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                if (!actualRecords.TryGetValue(pair.Value, out byte[]? record)) actualRecords.Add(pair.Value, session.World.MapObjects[pair.Key]);
                else if (!record.AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                    throw new InvalidDataException($"C2 {label} map-object heap copy differs.");
            ushort nextHandle = expectedState.GetProperty("nextHandle").GetUInt16();
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
                ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(expectedData, 0x4fca) ||
                session.GeneratedFloorNextHandle != nextHandle || actualRecords.Count != expectedRecords.Count ||
                expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException($"C2 {label} differs from native data, RNG, allocator or complete heap.");
        }

        DateTime nativeClock = DateTime.ParseExact("2026-10-18 10:59:28", "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        JsonElement entry = root.GetProperty("entry");
        JsonElement entryState = entry.GetProperty("state");
        var session = new EpisodeTwoStartSession(image, BuildWorld(source), false, false, true,
            readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
            capturedLevelEightFloor: true, generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult entryResult = session.Move(entry.GetProperty("action").GetUInt16());
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        byte[] entryData = Convert.FromHexString(entryState.GetProperty("dataSegment").GetString()!);
        bool entryMoved = sourceData[0x4e23] != entryData[0x4e23] || sourceData[0x4e22] != entryData[0x4e22];
        Compare(session, entryState, "level-eight hidden glyph");
        string[] entryMessages = entryState.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
        if (entryResult.Moved != entryMoved || !entryMessages.SequenceEqual((entryResult.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries)))
            throw new InvalidDataException("C2 level-eight hidden-glyph movement result or message differs from native.");

        void ReplayFrontier(JsonElement frontierSource, JsonElement[] frontier, string sourceHash, string label)
        {
            if (sourceHash != frontierSource.GetProperty("sha256").GetString() || frontier.Length != 8 ||
                !frontier.Select(item => item.GetProperty("action").GetUInt16())
                    .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
                throw new InvalidDataException($"C2 level-eight {label} lineage or directions changed.");
            byte[] before = Convert.FromHexString(frontierSource.GetProperty("dataSegment").GetString()!);
            foreach (JsonElement branch in frontier)
            {
                JsonElement expected = branch.GetProperty("state");
                byte[] after = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
                bool moved = before[0x4e23] != after[0x4e23] || before[0x4e22] != after[0x4e22];
                var branchSession = new EpisodeTwoStartSession(image, BuildWorld(frontierSource), false, false, true,
                    readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
                    capturedLevelEightFloor: true, generatedFloorNextHandle: frontierSource.GetProperty("nextHandle").GetUInt16());
                EpisodeTwoMoveResult result = branchSession.Move(branch.GetProperty("action").GetUInt16());
                Compare(branchSession, expected, $"level-eight {label} action{branch.GetProperty("action").GetUInt16()}");
                string[] messages = expected.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
                if (result.Moved != moved || !messages.SequenceEqual((result.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries)))
                    throw new InvalidDataException($"C2 level-eight {label} result or message differs from native.");
            }
        }

        JsonElement[] branches = root.GetProperty("branches").EnumerateArray().ToArray();
        ReplayFrontier(entryState, branches, entryState.GetProperty("sha256").GetString()!, "post-glyph frontier");
        JsonElement[] northContinuation = root.GetProperty("northContinuation").EnumerateArray().ToArray();
        JsonElement northSource = branches[0].GetProperty("state");
        ReplayFrontier(northSource, northContinuation, root.GetProperty("northContinuationSourceSha256").GetString()!, "north continuation");
        JsonElement[] farNorthContinuation = root.GetProperty("farNorthContinuation").EnumerateArray().ToArray();
        JsonElement farNorthSource = northContinuation[0].GetProperty("state");
        ReplayFrontier(farNorthSource, farNorthContinuation, root.GetProperty("farNorthContinuationSourceSha256").GetString()!, "far-north continuation");
        JsonElement[] finalNorthContinuation = root.GetProperty("finalNorthContinuation").EnumerateArray().ToArray();
        JsonElement finalNorthSource = farNorthContinuation[0].GetProperty("state");
        ReplayFrontier(finalNorthSource, finalNorthContinuation,
            root.GetProperty("finalNorthContinuationSourceSha256").GetString()!, "final-north continuation");
        JsonElement[] nextNorthContinuation = root.GetProperty("nextNorthContinuation").EnumerateArray().ToArray();
        JsonElement nextNorthSource = finalNorthContinuation[0].GetProperty("state");
        ReplayFrontier(nextNorthSource, nextNorthContinuation,
            root.GetProperty("nextNorthContinuationSourceSha256").GetString()!, "next-north continuation");
        JsonElement[] topNorthContinuation = root.GetProperty("topNorthContinuation").EnumerateArray().ToArray();
        JsonElement topNorthSource = nextNorthContinuation[0].GetProperty("state");
        if (root.GetProperty("topNorthContinuationSourceSha256").GetString() != topNorthSource.GetProperty("sha256").GetString() ||
            topNorthContinuation.Length != 8 || topNorthContinuation[0].GetProperty("state").GetProperty("statusCalls")[0][1].GetString() != "The Wizard dodges your attack!" ||
            topNorthContinuation[0].GetProperty("state").GetProperty("statusCalls")[1][1].GetString() != "The Wizard hits you!" ||
            topNorthContinuation[0].GetProperty("state").GetProperty("statusCalls")[2][1].GetString() != "The Wizard hits you!")
            throw new InvalidDataException("C2 level-eight sixth frontier no longer records the native Wizard collision.");
        ReplaySelectedFrontier(topNorthSource, topNorthContinuation, "top-north continuation");

        void ReplaySelectedFrontier(JsonElement frontierSource, IEnumerable<JsonElement> branchesToReplay, string label)
        {
            foreach (JsonElement branch in branchesToReplay)
            {
                JsonElement expected = branch.GetProperty("state");
                var branchSession = new EpisodeTwoStartSession(image, BuildWorld(frontierSource), false, false, true,
                    readLocalClock: () => nativeClock, startupTimeZone: StartupClockRules.CompiledDefault,
                    capturedLevelEightFloor: true, generatedFloorNextHandle: frontierSource.GetProperty("nextHandle").GetUInt16());
                EpisodeTwoMoveResult result = branchSession.Move(branch.GetProperty("action").GetUInt16());
                Compare(branchSession, expected, $"level-eight {label} action{branch.GetProperty("action").GetUInt16()}");
                string[] messages = expected.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!).Where(message => message.Length != 0).ToArray();
                if (!messages.SequenceEqual((result.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries)))
                    throw new InvalidDataException($"C2 level-eight {label} message differs from native.");
            }
        }
        Console.WriteLine("PASS C2 level-eight hidden glyph: native trap crossing and six all-direction frontiers match gameplay data, RNG, messages, allocator and complete heap, including the Wizard collision and due actor turns.");
    }

    static void ReplayLevelEightBaseRoom(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement stages = oracle.RootElement.GetProperty("level8Descent").GetProperty("specialRoomDispatcherStages");
        JsonElement before = stages.GetProperty("before"), after = stages.GetProperty("after");
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-eight base-room input has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(before.GetProperty("nextHandle").GetUInt16());
        uint random = ItemStore.Read32(data, 0x4fca);
        if (!EpisodeTwoSpecialRoomBuilder.ApplyLevelEightBaseRoom(image, data, items, objects, handles, ref random))
            throw new InvalidDataException("C2 native level-eight special room has no managed placement.");
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in handles) actualRecords[pair.Value] = objects[pair.Key];
        int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(i => data[i] != expectedData[i], -1);
        ushort recordDifference = expectedRecords.Keys.FirstOrDefault(handle =>
            !actualRecords.TryGetValue(handle, out byte[]? actual) || !actual.AsSpan().SequenceEqual(expectedRecords[handle]));
        string levelEightActorPositions = string.Join(",", actualRecords.Where(pair => pair.Value.Length > 23 && pair.Value[1] == 98)
            .OrderBy(pair => pair.Key).Select(pair => $"{pair.Key:x4}:{pair.Value[23]},{pair.Value[22]}"));
        if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            random != ItemStore.Read32(expectedData, 0x4fca) || items.NextHandle != after.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level-eight base-room replay differs: data@{difference:x4} {(difference < 0 ? "--" : data[difference].ToString("x2"))}/{(difference < 0 ? "--" : expectedData[difference].ToString("x2"))}, RNG {random:x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, handles {items.NextHandle:x4}/{after.GetProperty("nextHandle").GetUInt16():x4}, records {actualRecords.Count}/{expectedRecords.Count}, record {recordDifference:x4} {Convert.ToHexString(actualRecords.GetValueOrDefault(recordDifference) ?? [])}/{Convert.ToHexString(expectedRecords.GetValueOrDefault(recordDifference) ?? [])}, species98 positions {levelEightActorPositions}.");
    }

    static void ReplayLevelEightRandomRoom(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement call = oracle.RootElement.GetProperty("level8Descent").GetProperty("specialRoomStages")[1];
        JsonElement before = call.GetProperty("before"), after = call.GetProperty("after");
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-eight random-room input has unresolved map object {index}.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(before.GetProperty("nextHandle").GetUInt16());
        uint random = ItemStore.Read32(data, 0x4fca);
        ushort[] arguments = call.GetProperty("arguments").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        bool applied = EpisodeTwoSpecialRoomBuilder.ApplyRandom(image, data, items, objects, handles,
            arguments[0] != 0, arguments[5], ref random, out _);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in handles) actualRecords[pair.Value] = objects[pair.Key];
        int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(i => data[i] != expectedData[i], -1);
        if (applied || !data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            random != ItemStore.Read32(expectedData, 0x4fca) || items.NextHandle != after.GetProperty("nextHandle").GetUInt16() ||
            actualRecords.Count != expectedRecords.Count || expectedRecords.Any(pair =>
                !actualRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException($"C2 level-eight random-room replay differs: data@{difference:x4}, RNG {random:x8}/{ItemStore.Read32(expectedData, 0x4fca):x8}, handles {items.NextHandle:x4}/{after.GetProperty("nextHandle").GetUInt16():x4}, records {actualRecords.Count}/{expectedRecords.Count}.");
    }

    static void ReplayLevelSixBaseRoom(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-transition-episode-2.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) !=
            "25d136fae61136ab252600484d3858e01ea0bb238eb644b551846b27a613b071")
            throw new InvalidDataException("C2 level-six transition fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "3ca3a0b90cf83f2d7b12ca4d898d776e9d67570032740aece2b7fde6b7b4e7e4")
            throw new InvalidDataException("C2 level-six transition evidence targets a different image or result.");
        JsonElement special = root.GetProperty("level6Generation").GetProperty("specialRoomStages")[0];
        JsonElement before = special.GetProperty("before"), after = special.GetProperty("after");
        byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> records = before.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException($"C2 level-six base-room input has an unresolved map object at {index}.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        byte[] code = image.Data(image.Segments[7]);
        JsonElement roomTable = root.GetProperty("baseRoom");
        ushort tablePointer = ItemStore.Word(code, 0x9f + 6 * 0x24);
        byte[] table = Convert.FromHexString(roomTable.GetProperty("bytes").GetString()!);
        if (tablePointer != roomTable.GetProperty("pointer").GetUInt16() ||
            !code.AsSpan(tablePointer, table.Length).SequenceEqual(table))
            throw new InvalidDataException("C2 level-six base-room table differs from the original code segment.");

        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(before.GetProperty("nextHandle").GetUInt16());
        uint random = ItemStore.Read32(data, 0x4fca);
        _ = EpisodeTwoSpecialRoomBuilder.ApplyLevelSixBaseRoom(image, data, items, objects, handles,
            ref random, out MapPosition origin);
        int[] spawnRectangle = root.GetProperty("level6Generation").GetProperty("specialRoomPlacementCalls")[0]
            .GetProperty("rectangle").EnumerateArray().Select(value => value.GetInt32()).ToArray();
        byte[] roomHeader = Convert.FromHexString(root.GetProperty("specialRoomAsset").GetProperty("header").GetString()!);
        if (spawnRectangle.Length != 4 || spawnRectangle[0] != origin.X || spawnRectangle[1] != origin.Y ||
            spawnRectangle[2] != origin.X + roomHeader[1] || spawnRectangle[3] != origin.Y + roomHeader[0])
            throw new InvalidDataException("C2 level-six creature placement rectangle differs from the native base-room origin and dimensions.");
        Dictionary<ushort, byte[]> actual = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in handles) actual.TryAdd(pair.Value, objects[pair.Key]);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
        Dictionary<ushort, byte[]> expected = after.GetProperty("allocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            random != ItemStore.Read32(expectedData, 0x4fca) || actual.Count != expected.Count ||
            expected.Any(pair => !actual.TryGetValue(pair.Key, out byte[]? value) ||
                !value.AsSpan().SequenceEqual(pair.Value)) ||
            items.NextHandle != after.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-six template14 base-room application differs from native map, RNG, allocator or complete heap.");

        byte[] tileData = image.Data(image.Segments[17]);
        foreach (JsonElement search in root.GetProperty("level6Generation").GetProperty("specialRoomPlacementCalls").EnumerateArray())
        {
            byte[] searchData = data.ToArray();
            Convert.FromHexString(search.GetProperty("map").GetString()!).CopyTo(searchData, 0x0cf2);
            Dictionary<byte, byte[]> searchObjects = search.GetProperty("objects").EnumerateArray().ToDictionary(
                item => item.GetProperty("index").GetByte(), item => Convert.FromHexString(item.GetProperty("record").GetString()!));
            int[] rectangle = search.GetProperty("rectangle").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            uint searchRandom = search.GetProperty("randomBefore").GetUInt32();
            MapPosition? selected = EpisodeTwoRoomSpawnRules.Find(searchData, tileData, 1,
                (ushort)rectangle[0], (ushort)rectangle[1], (ushort)rectangle[2], (ushort)rectangle[3],
                index =>
                {
                    byte[] record = searchObjects[index];
                    return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6));
                }, ref searchRandom);
            if (selected is not MapPosition point || point.X != search.GetProperty("x").GetInt32() ||
                point.Y != search.GetProperty("y").GetInt32() || searchRandom != search.GetProperty("randomAfter").GetUInt32())
                throw new InvalidDataException("C2 level-six room creature search differs from native 1040:0a50 selection or RNG.");
        }

        JsonElement creatureCalls = root.GetProperty("level6Generation").GetProperty("specialRoomCreatureCalls");
        EpisodeTwoSpecialRoomBuilder.PopulateLevelSixBaseRoom(image, data, items, objects, handles, origin, ref random);
        byte[] finalData = Convert.FromHexString(root.GetProperty("level6").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> finalRecords = root.GetProperty("level6").GetProperty("allocations")
            .EnumerateArray().ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        if (random != creatureCalls[creatureCalls.GetArrayLength() - 1].GetProperty("randomAfter").GetUInt32())
            throw new InvalidDataException($"C2 level-six room creature population ended at RNG {random:x8}, expected {creatureCalls[creatureCalls.GetArrayLength() - 1].GetProperty("randomAfter").GetUInt32():x8}.");
        foreach (JsonElement call in creatureCalls.EnumerateArray())
        {
            ushort actor = call.GetProperty("result").GetUInt16();
            byte[] expectedActor = Convert.FromHexString(call.GetProperty("record").GetString()!);
            expectedActor[27] |= 2;
            if (!items.Records.TryGetValue(actor, out byte[]? actualActor) ||
                !actualActor.AsSpan().SequenceEqual(expectedActor) ||
                !finalRecords.TryGetValue(actor, out byte[]? finalActor) || !finalActor.AsSpan().SequenceEqual(expectedActor))
                throw new InvalidDataException($"C2 level-six room creature {call.GetProperty("species").GetByte()} handle {actor:x4} at ({call.GetProperty("x").GetByte()},{call.GetProperty("y").GetByte()}) differs from its native construction record: actual {Convert.ToHexStringLower(actualActor ?? [])}, expected {Convert.ToHexStringLower(expectedActor)}.");
            int x = call.GetProperty("x").GetInt32(), y = call.GetProperty("y").GetInt32();
            int cell = 0x0cf2 + (y * 64 + x) * 3;
            byte objectIndex = finalData[cell + 2];
            ushort objectHandle = ItemStore.Word(finalData, 0x4a66 + objectIndex * 2);
            if (objectIndex == 0 || data[cell + 2] != objectIndex ||
                !objects.TryGetValue(objectIndex, out byte[]? actualObject) ||
                !finalRecords.TryGetValue(objectHandle, out byte[]? finalObject) ||
                !actualObject.AsSpan().SequenceEqual(finalObject) || ItemStore.Word(actualObject, 0) != actor ||
                actualActor[22] != y || actualActor[23] != x)
                throw new InvalidDataException("C2 level-six room creature placement differs from the native map-object state.");
            ushort loot = ItemStore.Word(actualActor, 8);
            if (loot != 0) CompareLoot(loot, new HashSet<ushort>());
        }
        JsonElement levelSixStages = root.GetProperty("level6").GetProperty("stages");
        ReplayContainers(image, levelSixStages.GetProperty("beforeContainers"), levelSixStages.GetProperty("floorItems"), 6);
        ReplayFloorItems(image, levelSixStages.GetProperty("floorItems"), levelSixStages.GetProperty("beforeTraps"), 6);
        ReplayTraps(image, levelSixStages.GetProperty("beforeTraps"), levelSixStages.GetProperty("afterTraps"), 6);

        void CompareLoot(ushort handle, HashSet<ushort> visited)
        {
            if (!visited.Add(handle)) throw new InvalidDataException("C2 level-six creature loot contains a cycle or shared record.");
            byte[] actual = items.Record(handle);
            if (!finalRecords.TryGetValue(handle, out byte[]? expected) || !actual.AsSpan().SequenceEqual(expected))
                throw new InvalidDataException($"C2 level-six creature loot record {handle:x4} differs from the native final heap.");
            if ((actual[9] & 0x80) == 0) return;
            foreach (ushort child in items.Contents(handle)) if (child != 0) CompareLoot(child, visited);
        }
    }

    static void ReplayLevelSixGeneratedBuilder(NeImage image, string fixtureName, string fixtureSha256,
        string resultSha256, uint expectedSeed)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra", fixtureName));
        if (!Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))).Equals(fixtureSha256,
                StringComparison.Ordinal))
            throw new InvalidDataException("C2 level-six generated-builder compressed fixture digest differs.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, stages = root.GetProperty("level6Generation").GetProperty("builderStages");
        if (image.Sha256 != root.GetProperty("sourceSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != resultSha256)
            throw new InvalidDataException("C2 level-six generated-builder fixture targets a different executable.");
        foreach ((string name, int segment, int offset, int length) in new[]
                 { ("baseRoomStateEffect", 7, 0x2012, 0x15a), ("timedEffectInsertion", 14, 0, 0x1a3) })
        {
            JsonElement slice = root.GetProperty("instructionSlices").GetProperty(name);
            byte[] code = image.Data(image.Segments[segment]);
            if (slice.GetProperty("segmentIndex").GetInt32() != segment ||
                slice.GetProperty("offset").GetInt32() != offset || slice.GetProperty("length").GetInt32() != length ||
                !Convert.ToHexString(SHA256.HashData(code.AsSpan(offset, length))).Equals(
                    slice.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"C2 level-six builder instruction slice {name} differs from CASTLE2.");
        }
        JsonElement input = stages.GetProperty("input"), output = stages.GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
        var world = new RecoveredEpisodeTwoStartWorld(player, 64, 64,
            new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var items = new ItemStore(world, image);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
        uint seed = ItemStore.Read32(expectedData, 0x4f48 + 6 * 4);
        if (seed != expectedSeed) throw new InvalidDataException("C2 level-six builder seed differs from the captured native clock sample.");
        RecoveredEpisodeTwoStartWorld generated = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        Dictionary<ushort, byte[]> expectedRecords = output.GetProperty("allocations").EnumerateArray()
            .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in generated.ObjectHandles)
            if (!actualRecords.TryGetValue(pair.Value, out byte[]? record)) actualRecords.Add(pair.Value, generated.MapObjects[pair.Key]);
            else if (!record.AsSpan().SequenceEqual(generated.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-six map-object heap record differs from its world record.");
        if (!data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            items.NextHandle != output.GetProperty("nextHandle").GetUInt16() || actualRecords.Count != expectedRecords.Count ||
            expectedRecords.Any(pair => !actualRecords.TryGetValue(pair.Key, out byte[]? actual) ||
                !actual.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 captured level-six builder replay differs from native map, RNG, allocator or complete heap.");

        byte[] rejectedData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> rejectedRecords = input.GetProperty("allocations").EnumerateArray()
            .ToDictionary(record => record.GetProperty("handle").GetUInt16(),
                record => Convert.FromHexString(record.GetProperty("hex").GetString()!));
        var rejectedPlayer = new RecoveredEpisodeTwoNewPlayer(rejectedData, ItemStore.Word(rejectedData, 0x4ef0), rejectedRecords);
        var rejectedWorld = new RecoveredEpisodeTwoStartWorld(rejectedPlayer, 64, 64,
            new(rejectedData[0x4e23], rejectedData[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var rejectedItems = new ItemStore(rejectedWorld, image);
        rejectedItems.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        string rejectedDigest = rejectedItems.StateSha256();
        bool refused = false;
        try { _ = EpisodeTwoGeneratedLevelBuilder.Create(image, rejectedWorld, rejectedItems, seed ^ 1); }
        catch (NotSupportedException) { refused = true; }
        if (!refused || rejectedItems.StateSha256() != rejectedDigest ||
            rejectedItems.NextHandle != input.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 level-six generated builder did not refuse an uncaptured seed before mutation.");
    }

    static string NativeStateDigest(byte[] data, Dictionary<ushort, byte[]> allocations)
    {
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[4];
        digest.AppendData(data);
        foreach (var pair in allocations.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            digest.AppendData(header); digest.AppendData(pair.Value);
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }
}
