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
        (int alternateItemFactoryCases, int alternatePropertyCalls) = ReplayAlternateItemFactories(games[1]);
        ReplaySpecialRoom(games[1], oracle.RootElement.GetProperty("specialRoomStages"));
        int specialRoomSpawnSearches = ReplayLevelFourSpecialRoom(games[1]);
        int randomSpecialRooms = ReplayRandomSpecialRoomSelection(games[1]);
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
        Console.WriteLine($"PASS C2 generated stages: {generatedLevelBuilderRuns} full native level-builder replays; {alternateItemFactoryCases} alternate-seed item-factory calls and {alternatePropertyCalls} property appends; {specialRoomAssetCount} special-room catalog assets, {specialRoomSpawnSearches} level-four room-spawn searches, {randomSpecialRooms} random special-room selections/applications plus five full 21c4 replays, {geometryCount} room carve/light calls, {count} placements, {connectionCount} level-three room connections plus level-four/five variable-room connection snapshots, {passageCount} selected passages, {selectorProbeCount} selector probes, {floorSelectionCount} floor selections, 3 container stages plus {categoryFifteenStageVariants} seed-selected kind-fifteen full-stage replays, {itemSelectionCount} complete item graphs, {itemVisibilityCount} visibility checks, {dispatchedRecords} native item-factory records including {currencyRecords} currency and {nestedContainers} complete kind-sixteen constructions, {kindNineFactoryCount} kind-nine, {kindTwelveFactoryCount} kind-twelve and {kindFifteenFactoryCount} kind-fifteen native cases, 1 kind-three, 12 kind-one, 8 kind-two, 4 kind-six, 1 kind-seven, 6 kind-eight, 1 kind-eleven, 1 kind-thirteen, 4 kind-five, 4 kind-ten, 1 kind-fourteen and 3 kind-sixteen constructors, 48 native item-property appends, floor-item and trap stages for levels3–5 with exact map/heap/list/RNG; {stairSourceCaches} occupied stair-source caches match native GlobalAlloc bytes; {stairCacheRestores} C2 cache restores match map/local state and rebuild actor lists; {stairCacheCleanups} C2 active-floor teardowns match the native stair loader's retained heap/map; {generatedArrivalScenes} stair-arrival scene maps; corridors: {corridorCount} carvers plus seeded trap allocation with exact map, records, object handles and RNG.");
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
                EpisodeTwoSpecialRoomBuilder.ApplyMap(image, data, store, objects, handles, asset,
                    new((short)originX, (short)originY), roomStack[2] != 0);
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
            "episode-2-generated-level-generator-level4-alt-seed-20261024.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261026.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261028.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261031.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261103.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261104.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261101.json.gz",
            "episode-2-generated-level-generator-level3-alt-seed-20261105.json.gz",
            "episode-2-generated-level-generator-level4-alt-seed-20261106.json.gz",
            "episode-2-generated-level-generator-level5-alt-seed-20261107.json.gz"];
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
