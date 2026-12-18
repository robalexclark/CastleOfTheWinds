using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoFloorPickupSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "c94d283ad32bde0f605a5f891bf3ae8f0f41e0ab4414ccf627ff085b87a922cc";
    const string GeneratedResultHash = "a80e78350995456965073ecf88f0a84a63765b705a66c000b0091d032330130c";
    const string GeneratedOffhandFixtureHash = "e8a1232f5bca1804f5969b185d4485938f56026e07392623ad6337b01584e7a0";
    const string GeneratedOffhandResultHash = "371f53272ead1fcaa6bd295cda054f10ea3481f61f56fc20a319dd65b5f016a4";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1]; Require(image.Sha256 == SourceHash, "C2 floor pickup fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-floor-pickup-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        string potionAmuletPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-floor-potion-amulet-get-oracle.json.gz");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(potionAmuletPath))) ==
            "2cdbd6748a003720bc43c8357b4c37a3e130b6ed9b8c56b69436f827c9239208",
            "C2 potion-and-amulet Get fixture bytes changed.");
        using var potionAmuletFile = File.OpenRead(potionAmuletPath);
        using var potionAmuletGzip = new GZipStream(potionAmuletFile, CompressionMode.Decompress);
        using JsonDocument potionAmuletFixture = JsonDocument.Parse(potionAmuletGzip);
        JsonElement potionAmuletRoot = potionAmuletFixture.RootElement;
        string twoPotionsPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-floor-two-potions-get-oracle.json.gz");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(twoPotionsPath))) ==
            "87a65a755a1d70ecdc7870479833f699843deae626abe6bcbe33cc154819d692",
            "C2 two-potion Get fixture bytes changed.");
        using var twoPotionsFile = File.OpenRead(twoPotionsPath);
        using var twoPotionsGzip = new GZipStream(twoPotionsFile, CompressionMode.Decompress);
        using JsonDocument twoPotionsFixture = JsonDocument.Parse(twoPotionsGzip);
        JsonElement twoPotionsRoot = twoPotionsFixture.RootElement;
        string threePotionsPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-floor-three-potions-get-oracle.json.gz");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(threePotionsPath))) ==
            "7ba3271f63214116942e9f0294697daa133d1e4624d5e49e3284c5ce24a81064",
            "C2 three-potion Get fixture bytes changed.");
        using var threePotionsFile = File.OpenRead(threePotionsPath);
        using var threePotionsGzip = new GZipStream(threePotionsFile, CompressionMode.Decompress);
        using JsonDocument threePotionsFixture = JsonDocument.Parse(threePotionsGzip);
        JsonElement threePotionsRoot = threePotionsFixture.RootElement;
        string twoScrollsPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-floor-two-scrolls-get-oracle.json.gz");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(twoScrollsPath))) ==
            "bf62b6480b11f000a6b2598742437e516f4697fc1cd33e5081065de37a8a18d8",
            "C2 two-scroll Get fixture bytes changed.");
        using var twoScrollsFile = File.OpenRead(twoScrollsPath);
        using var twoScrollsGzip = new GZipStream(twoScrollsFile, CompressionMode.Decompress);
        using JsonDocument twoScrollsFixture = JsonDocument.Parse(twoScrollsGzip);
        JsonElement twoScrollsRoot = twoScrollsFixture.RootElement;
        string fixedItemGetPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-fixed-item-get-oracle.json.gz");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixedItemGetPath))) ==
            "e16fd6713b2dee134f097426fcce5eb52bd8b3dafc7a89f73f1498c2c281b532",
            "C2 fixed-item Get fixture bytes changed.");
        using var fixedItemGetFile = File.OpenRead(fixedItemGetPath);
        using var fixedItemGetGzip = new GZipStream(fixedItemGetFile, CompressionMode.Decompress);
        using JsonDocument fixedItemGetFixture = JsonDocument.Parse(fixedItemGetGzip);
        JsonElement fixedItemGetRoot = fixedItemGetFixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash && root.GetProperty("traces").GetArrayLength() == 47 &&
                potionAmuletRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                potionAmuletRoot.GetProperty("baseFixtureSha256").GetString() == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) &&
                potionAmuletRoot.GetProperty("resultSha256").GetString() == "f88040f300225906fa56b240dce8bca7c190df27dfa1f0ebdaea2ba2c6440338" &&
                twoPotionsRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                twoPotionsRoot.GetProperty("baseFixtureSha256").GetString() == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) &&
                twoPotionsRoot.GetProperty("resultSha256").GetString() == "0b3377093dfaf320100b4ed67bddbe80859ee4e2db95f02140c8ea13cc6f85c7" &&
                twoPotionsRoot.GetProperty("cases").GetArrayLength() == 3699 &&
                threePotionsRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                threePotionsRoot.GetProperty("baseFixtureSha256").GetString() == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) &&
                threePotionsRoot.GetProperty("resultSha256").GetString() == "ca2c66f21bd6857fd507c8858a7e5e7c4f3aff9058fae7d73d9069f04f2f45a9" &&
                threePotionsRoot.GetProperty("trace").GetProperty("name").GetString() == "three-potion-pile" &&
                twoScrollsRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                twoScrollsRoot.GetProperty("baseFixtureSha256").GetString() == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) &&
                twoScrollsRoot.GetProperty("resultSha256").GetString() == "ffcb38970403a5e450bb753b4dde9fb4a56327f5183ff36bd10f5e36f69db45a" &&
                twoScrollsRoot.GetProperty("cases").GetArrayLength() == 2889 &&
                fixedItemGetRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                fixedItemGetRoot.GetProperty("baseFixtureSha256").GetString() == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) &&
                fixedItemGetRoot.GetProperty("resultSha256").GetString() == "3c665e6e15dc2fe6d88b48cbb1dea5483e55efd4b54ce702f9c13232905e109a" &&
                fixedItemGetRoot.GetProperty("cases").GetArrayLength() == 4,
            "C2 native floor pickup fixture identity or case count changed.");

        var instructionSegments = new Dictionary<int, byte[]>();
        byte[] InstructionSegment(JsonElement slice)
        {
            int index = slice.GetProperty("segmentIndex").GetInt32();
            if (!instructionSegments.TryGetValue(index, out byte[]? code))
                instructionSegments.Add(index, code = image.Data(image.Segments[index]));
            return code;
        }

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray().Concat(
                     [potionAmuletRoot.GetProperty("trace"), twoPotionsRoot.GetProperty("trace"), threePotionsRoot.GetProperty("trace")])
                     .Concat(twoPotionsRoot.GetProperty("cases").EnumerateArray())
                     .Concat(twoScrollsRoot.GetProperty("cases").EnumerateArray())
                     .Concat(ReadMixedPairCases(Path.GetDirectoryName(path)!, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)))))
                     .Concat(fixedItemGetRoot.GetProperty("cases").EnumerateArray()))
        {
            JsonElement setup = trace.GetProperty("setup"), instructions = setup.GetProperty("instructionSlice");
            byte[] code = InstructionSegment(instructions);
            int offset = instructions.GetProperty("offset").GetInt32(), length = instructions.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == instructions.GetProperty("sha256").GetString(),
                "C2 native Get instruction slice changed.");
            string caseName = trace.GetProperty("name").GetString()!;
            if (caseName.StartsWith("two-scroll-pair-", StringComparison.Ordinal) ||
                caseName.StartsWith("two-mixed-pair-", StringComparison.Ordinal) ||
                caseName.StartsWith("two-potion-pair-", StringComparison.Ordinal) ||
                caseName.StartsWith("two-potion-unknown-pair-", StringComparison.Ordinal) ||
                caseName == "two-potion-mixed-knowledge-pair" || caseName == "three-potion-pile")
            {
                JsonElement factorySlice = setup.GetProperty("factoryInstructionSlice");
                byte[] factoryCode = InstructionSegment(factorySlice);
                int factoryOffset = factorySlice.GetProperty("offset").GetInt32();
                int factoryLength = factorySlice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(factoryCode.AsSpan(factoryOffset, factoryLength))) == factorySlice.GetProperty("sha256").GetString(),
                    $"C2 native item factory instruction slice changed for {caseName}.");
                JsonElement[] floorItems = setup.GetProperty("floorContents").EnumerateArray().ToArray();
                JsonElement[] factoryCalls = setup.GetProperty("factoryCalls").EnumerateArray().ToArray();
                JsonElement[] beforeItems = trace.GetProperty("before").GetProperty("allocations").EnumerateArray().ToArray();
                int expectedFactoryCount = caseName == "three-potion-pile" ? 3 : 2;
                Require(factoryCalls.Length == expectedFactoryCount && floorItems.Length == expectedFactoryCount &&
                        factoryCalls.Select((call, index) =>
                        {
                            byte expectedKind = floorItems[index].GetProperty("kind").GetByte();
                            byte subtype = floorItems[index].GetProperty("subtype").GetByte();
                            ushort handle = call.GetProperty("handle").GetUInt16();
                            JsonElement allocation = beforeItems.Single(row => row.GetProperty("handle").GetUInt16() == handle);
                            byte[] item = Convert.FromHexString(allocation.GetProperty("hex").GetString()!);
                            return call.GetProperty("arguments")[0].GetInt32() == 0x40 &&
                                call.GetProperty("arguments")[1].GetByte() == subtype &&
                                call.GetProperty("arguments")[2].GetByte() == expectedKind &&
                                call.GetProperty("arguments")[3].GetInt32() == 0 &&
                                item[0] == expectedKind && item[1] == subtype &&
                                Convert.ToHexStringLower(SHA256.HashData(item)) == call.GetProperty("recordSha256").GetString() &&
                                call.GetProperty("recordSha256").GetString() == floorItems[index].GetProperty("recordSha256").GetString();
                        }).All(valid => valid),
                    $"C2 native Get pair {caseName} was not constructed from its captured factory records.");
            }
            if (caseName == "custom-cloak-get")
            {
                JsonElement factorySlice = setup.GetProperty("factoryInstructionSlice");
                byte[] factoryCode = InstructionSegment(factorySlice);
                int factoryOffset = factorySlice.GetProperty("offset").GetInt32();
                int factoryLength = factorySlice.GetProperty("length").GetInt32();
                JsonElement[] allocations = trace.GetProperty("before").GetProperty("allocations").EnumerateArray().ToArray();
                byte[] item = Convert.FromHexString(allocations.Single(row =>
                    row.GetProperty("handle").GetUInt16() == setup.GetProperty("factoryHandle").GetUInt16()).GetProperty("hex").GetString()!);
                byte[] name = Convert.FromHexString(allocations.Single(row =>
                    row.GetProperty("handle").GetUInt16() == setup.GetProperty("customNameHandle").GetUInt16()).GetProperty("hex").GetString()!);
                Require(Convert.ToHexStringLower(SHA256.HashData(factoryCode.AsSpan(factoryOffset, factoryLength))) == factorySlice.GetProperty("sha256").GetString() &&
                        setup.GetProperty("factoryArguments")[0].GetInt32() == 0x40 && setup.GetProperty("factoryArguments")[1].GetByte() == 2 &&
                        setup.GetProperty("factoryArguments")[2].GetByte() == 12 && setup.GetProperty("factoryArguments")[3].GetInt32() == 0 &&
                        item[0] == 12 && item[1] == 2 && ItemStore.Word(item, 6) == setup.GetProperty("customNameHandle").GetUInt16() &&
                        name.AsSpan().SequenceEqual(System.Text.Encoding.Latin1.GetBytes("Oracle Custom Cloak\0")),
                    "C2 custom-name Get did not use the captured native factory item and allocated name record.");
            }
            if (caseName.StartsWith("kind-17-fixed-get-", StringComparison.Ordinal) ||
                caseName.StartsWith("kind-19-fixed-get-", StringComparison.Ordinal))
            {
                JsonElement factorySlice = setup.GetProperty("factoryInstructionSlice");
                byte[] factoryCode = InstructionSegment(factorySlice);
                int factoryOffset = factorySlice.GetProperty("offset").GetInt32();
                int factoryLength = factorySlice.GetProperty("length").GetInt32();
                JsonElement factoryRecord = trace.GetProperty("before").GetProperty("allocations").EnumerateArray()
                    .Single(row => row.GetProperty("handle").GetUInt16() == setup.GetProperty("factoryHandle").GetUInt16());
                byte[] item = Convert.FromHexString(factoryRecord.GetProperty("hex").GetString()!);
                byte kind = setup.GetProperty("itemKind").GetByte(), subtype = setup.GetProperty("itemSubtype").GetByte();
                Require(Convert.ToHexStringLower(SHA256.HashData(factoryCode.AsSpan(factoryOffset, factoryLength))) == factorySlice.GetProperty("sha256").GetString() &&
                        setup.GetProperty("factoryArguments")[0].GetInt32() == 0x40 &&
                        setup.GetProperty("factoryArguments")[1].GetByte() == subtype &&
                        setup.GetProperty("factoryArguments")[2].GetByte() == kind &&
                        setup.GetProperty("factoryArguments")[3].GetInt32() == 0 &&
                        item[0] == kind && item[1] == subtype &&
                        Convert.ToHexStringLower(SHA256.HashData(item)) == setup.GetProperty("factoryRecordSha256").GetString() &&
                        setup.GetProperty("floorContents")[0].GetProperty("recordSha256").GetString() == setup.GetProperty("factoryRecordSha256").GetString(),
                    $"C2 fixed-item Get {caseName} did not use its captured native factory record.");
            }
            if (caseName == "kind-20-fixed-get-0")
            {
                JsonElement synthetic = setup.GetProperty("syntheticRecord");
                byte[] record = Convert.FromHexString(trace.GetProperty("before").GetProperty("allocations").EnumerateArray()
                    .Single(row => row.GetProperty("handle").GetUInt16() == synthetic.GetProperty("handle").GetUInt16())
                    .GetProperty("hex").GetString()!);
                Require(record.Length == 22 && record.AsSpan().SequenceEqual(Convert.FromHexString("14000000000000000000000000000000000000000000")) &&
                        Convert.ToHexStringLower(SHA256.HashData(record)) == synthetic.GetProperty("recordSha256").GetString() &&
                        synthetic.GetProperty("reason").GetString() == "C2 has no recovered kind20 item factory.",
                    "C2 kind20 Get probe no longer matches its labeled synthetic record.");
            }
            if (trace.TryGetProperty("itemNameCases", out JsonElement itemNameCases))
            {
                Require(itemNameCases.GetArrayLength() == 756, "C2 native item-name matrix case count changed.");
                JsonElement discoverySlice = trace.GetProperty("discoveryInstructionSlice");
                byte[] discoveryCode = InstructionSegment(discoverySlice);
                int discoveryOffset = discoverySlice.GetProperty("offset").GetInt32(), discoveryLength = discoverySlice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(discoveryCode.AsSpan(discoveryOffset, discoveryLength))) == discoverySlice.GetProperty("sha256").GetString(),
                    "C2 native item-discovery instruction slice changed.");
                byte[] discoveryData = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
                foreach (JsonElement itemNameCase in itemNameCases.EnumerateArray())
                {
                    byte[] nameCode = InstructionSegment(itemNameCase);
                    int nameOffset = itemNameCase.GetProperty("offset").GetInt32(), nameLength = itemNameCase.GetProperty("length").GetInt32();
                    byte[] item = Convert.FromHexString(itemNameCase.GetProperty("itemHex").GetString()!);
                    bool supported = itemNameCase.GetProperty("managedSupported").GetBoolean();
                    byte[] itemData = discoveryData.ToArray();
                    if (itemNameCase.TryGetProperty("knowledgeByteOffset", out JsonElement byteOffset))
                        itemData[byteOffset.GetInt32()] |= itemNameCase.GetProperty("knowledgeMask").GetByte();
                    if (itemNameCase.TryGetProperty("spellKnowledgeByteOffset", out JsonElement spellOffset))
                        itemData[spellOffset.GetInt32()] = itemNameCase.GetProperty("spellKnowledgeValue").GetByte();
                    Require(Convert.ToHexStringLower(SHA256.HashData(nameCode.AsSpan(nameOffset, nameLength))) == itemNameCase.GetProperty("sha256").GetString() &&
                    (supported ? EpisodeTwoTableItemNameRecovery.IsSupported(item, itemData) &&
                                             EpisodeTwoTableItemNameRecovery.ReadName(image, item, itemData) == itemNameCase.GetProperty("text").GetString() :
                                itemNameCase.GetProperty("nativeFallback").GetString() is "A Scroll" or "A Book of Spells"
                                    ? EpisodeTwoTableItemNameRecovery.IsSupported(item, itemData) &&
                                      EpisodeTwoTableItemNameRecovery.ReadName(image, item, itemData) == itemNameCase.GetProperty("nativeFallback").GetString()
                                    : !EpisodeTwoTableItemNameRecovery.IsSupported(item, itemData) &&
                                      itemNameCase.GetProperty("text").GetString() == itemNameCase.GetProperty("nativeFallback").GetString()),
                        $"C2 native kind{itemNameCase.GetProperty("kind").GetByte()} subtype{itemNameCase.GetProperty("subtype").GetByte()} flags{itemNameCase.GetProperty("flags").GetByte()} name changed.");
                }
                JsonElement knowledgeCases = trace.GetProperty("knowledgeCases");
                Require(knowledgeCases.GetArrayLength() == 4120, "C2 native item-knowledge matrix case count changed.");
                byte[] knowledgeData = new byte[0x10000], knowledgeItem = new byte[22];
                foreach (JsonElement knowledgeCase in knowledgeCases.EnumerateArray())
                {
                    Array.Clear(knowledgeData); Array.Clear(knowledgeItem);
                    byte kind = knowledgeCase.GetProperty("kind").GetByte(), subtype = knowledgeCase.GetProperty("subtype").GetByte();
                    ushort mode = knowledgeCase.GetProperty("mode").GetUInt16();
                    knowledgeItem[0] = kind; knowledgeItem[1] = subtype; knowledgeItem[9] = knowledgeCase.GetProperty("flags").GetByte();
                    int table = kind switch { 1 => 0x3D7C, 2 => 0x3D8C, 3 => 0x41F2, 4 => 0x3D91, _ => -1 };
                    int knowledgeOffset = table + (subtype >> 3), knowledgeMask = 1 << (subtype & 7);
                    if (table >= 0) knowledgeData[knowledgeOffset] = knowledgeCase.GetProperty("beforeByte").GetByte();
                    byte result = EpisodeTwoItemKnowledgeRules.Apply(mode, knowledgeData, knowledgeItem);
                    int expectedResult = table < 0 ? 0 : (mode & 2) != 0 ? 1 : knowledgeCase.GetProperty("beforeByte").GetByte() & knowledgeMask;
                    bool dataChanged = table >= 0 && (mode & 2) != 0 && (knowledgeCase.GetProperty("beforeByte").GetByte() & knowledgeMask) == 0;
                    bool itemChanged = (mode & 1) != 0 && (knowledgeCase.GetProperty("flags").GetByte() & 1) == 0;
                    JsonElement changedDataOffsets = knowledgeCase.GetProperty("changedDataOffsets");
                    JsonElement changedItemOffsets = knowledgeCase.GetProperty("changedItemOffsets");
                    Require(result == expectedResult && knowledgeCase.GetProperty("returnValue").GetInt32() == expectedResult &&
                            (table < 0 || knowledgeData[knowledgeOffset] == knowledgeCase.GetProperty("afterByte").GetByte()) &&
                            knowledgeItem[9] == knowledgeCase.GetProperty("afterFlags").GetByte() &&
                            changedDataOffsets.GetArrayLength() == (dataChanged ? 1 : 0) &&
                            (!dataChanged || changedDataOffsets[0].GetInt32() == knowledgeOffset) &&
                            changedItemOffsets.GetArrayLength() == (itemChanged ? 1 : 0) &&
                            (!itemChanged || changedItemOffsets[0].GetInt32() == 9),
                        $"C2 native item knowledge kind{kind} subtype{subtype} mode{mode} differs.");
                }
            }
            string[] nativeMessages = trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            int expectedStatusMode = caseName is "coin-player-capacity" or "coin-purse-capacity" ? 1 : 0;
            Require(trace.GetProperty("statusCalls").EnumerateArray().All(call => call[0].GetInt32() == expectedStatusMode),
                "C2 native Get status mode changed.");
            string[] expectedMessages = caseName == "three-potion-pile" || caseName.StartsWith("two-scroll-pair-", StringComparison.Ordinal) ||
                                        caseName.StartsWith("two-mixed-pair-", StringComparison.Ordinal) ||
                                        caseName.StartsWith("two-potion-pair-", StringComparison.Ordinal) ||
                                        caseName.StartsWith("two-potion-unknown-pair-", StringComparison.Ordinal) ||
                                        caseName == "two-potion-mixed-knowledge-pair"
                ? ExpectedPotionPairMessages(image, trace)
                : caseName switch
                {
                    "wand" => ["Wand"],
                    "wand-bag-expand" => ["Wand"],
                    "potion-get" => ["Elixir of Heal Minor Wounds"],
                    "potion-known-get" => ["Elixir of Heal Minor Wounds"],
                    "potion-unknown-get" => ["A Potion"],
                    "scroll-identified-get" => ["Scroll of Cold Bolt"],
                    "scroll-identified-get-bag-expand" => ["Scroll of Cold Bolt"],
                    "scroll-known-get" => ["Scroll of Cold Bolt"],
                    "scroll-unknown-get" => ["A Scroll"],
                    "named-wand-get" => ["Wand"],
                    "named-staff-get" => ["Staff"],
                    _ when caseName.StartsWith("named-staff-", StringComparison.Ordinal) => ["Staff"],
                    "named-amulet-get" => ["An Amulet"],
                    "named-cloak-get" => ["A Cloak"],
                    "named-ring-get" => ["A Ring"],
                    "named-boots-get" => ["Boots"],
                    "named-belt-get" => ["2 Slot Belt"],
                    "custom-cloak-get" => ["Oracle Custom Cloak"],
                    "kind-17-fixed-get-0" => ["Food"],
                    "kind-19-fixed-get-0" or "kind-19-fixed-get-1" => ["A magical device"],
                    "kind-20-fixed-get-0" => ["A scrap of parchment"],
                    "two-item-pile" => ["Enchanted Amulet of Kings", "Wand"],
                    "two-staff-amulet-pile" => ["Enchanted Amulet of Kings", "Staff"],
                    "two-potion-amulet-pile" => ["Enchanted Amulet of Kings", "Elixir of Heal Minor Wounds"],
                    "two-potion-pile" => ["Potion of Levitation", "Elixir of Heal Minor Wounds"],
                    "wand-full-bag" => [],
                    "coin-no-purse-full-bag" => ["You have no purse!"],
                    "coin-player-capacity" => ["It's too heavy for you"],
                    "coin-purse-capacity" => ["It's too heavy for your Purse"],
                    "coin-purse-no-bag" => ["7 pieces of Copper"],
                    "coin-no-purse-no-bag" => ["You have no purse!", "You have no pack!"],
                    "chain-mail" => ["Suit of Chain Mail"],
                    "empty-floor" => ["Floor is Empty!"],
                    "coin-no-purse" or "coin-no-purse-bag-expand" => ["You have no purse!", "7 pieces of Copper"],
                    _ when caseName.StartsWith("coin-", StringComparison.Ordinal) => [ExpectedCoinName(caseName)],
                    _ => throw new InvalidDataException("Unknown C2 native Get case.")
                };
            Require(nativeMessages.SequenceEqual(expectedMessages),
                $"C2 native Get {caseName} text changed: native=[{string.Join("|", nativeMessages)}], expected=[{string.Join("|", expectedMessages)}].");
            Require(trace.GetProperty("nativeReturn").GetInt32() == (caseName == "empty-floor" ? 0 : 1),
                "C2 native Get return value changed.");

            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            world.Player.Data[0x4E22] = setup.GetProperty("y").GetByte();
            world.Player.Data[0x4E23] = setup.GetProperty("x").GetByte();
            byte[] before = world.Player.Data.ToArray();
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (caseName == "wand-bag-expand") RequireNativeBagExpansion(trace);
            var pickup = session.Pickup(); world = session.World;
            JsonElement after = trace.GetProperty("after"); byte[] expectedData = Convert.FromHexString(after.GetProperty("dataSegment").GetString()!);
            if (caseName is "coin-purse-no-bag" or "coin-player-capacity" or "coin-purse-capacity")
            {
                for (ushort level = 6; level <= 27; level++)
                {
                    var dungeon = RestoreWorld(trace.GetProperty("before"));
                    dungeon.Player.Data[0x4E22] = before[0x4E22];
                    dungeon.Player.Data[0x4E23] = before[0x4E23];
                    ItemStore.Put(dungeon.Player.Data, 0x96, level);
                    var player = new EpisodeTwoStartSession(image, dungeon, importedPartOne: false, showPartOneStory: false);
                    var result = player.Pickup();
                    Require(result.Messages.SequenceEqual(nativeMessages) &&
                            result.State.Ground.Length == pickup.State.Ground.Length &&
                            player.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)),
                        $"C2 level {level} {caseName} changed coin pickup or refusal.");
                    CompareRecords(new ItemStore(player.World, image).Records, after.GetProperty("allocations"));
                }
            }
            if (caseName == "wand-full-bag")
            {
                Require(pickup.Messages.Length == 0 &&
                        pickup.State.Bag.Select(item => item.Name).SequenceEqual(["Enchanted Amulet of Kings"]) &&
                        pickup.State.Ground.Select(item => item.Name).SequenceEqual(["Wand"]) &&
                        pickup.State.X == setup.GetProperty("x").GetByte() && pickup.State.Y == setup.GetProperty("y").GetByte(),
                    "C2 full fixed-capacity bag Get did not leave the item on the floor without a message.");
                Require(world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                        world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expectedData.AsSpan(0x4A66, 512)) &&
                        world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expectedData.AsSpan(0x4E22, 2)) &&
                        world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)),
                    "C2 full fixed-capacity bag Get changed gameplay data beyond the captured position.");
                CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
                continue;
            }
            if (caseName == "coin-no-purse-full-bag")
            {
                Require(pickup.Messages.SequenceEqual(["You have no purse!"]) &&
                        pickup.State.Bag.Select(item => item.Name).SequenceEqual(["Enchanted Amulet of Kings"]) &&
                        pickup.State.Ground.Select(item => item.Name).SequenceEqual(["7 pieces of Copper"]) &&
                        pickup.State.X == setup.GetProperty("x").GetByte() && pickup.State.Y == setup.GetProperty("y").GetByte(),
                    "C2 no-purse Get into a full fixed-capacity bag changed the floor or feedback.");
                Require(world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                        world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expectedData.AsSpan(0x4A66, 512)) &&
                        world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expectedData.AsSpan(0x4E22, 2)) &&
                        world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)),
                    "C2 no-purse Get into a full fixed-capacity bag changed gameplay data beyond the captured position.");
                CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
                continue;
            }
            if (caseName == "coin-no-purse-no-bag")
            {
                Require(pickup.Messages.SequenceEqual(nativeMessages) && pickup.State.Bag.Length == 0 &&
                        pickup.State.Ground.Length == 1 && pickup.State.X == setup.GetProperty("x").GetByte() &&
                        pickup.State.Y == setup.GetProperty("y").GetByte(),
                    "C2 no-purse/no-backpack Get did not preserve the native floor item and messages.");
                Require(world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                        world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expectedData.AsSpan(0x4A66, 512)) &&
                        world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expectedData.AsSpan(0x4E22, 2)) &&
                        world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                    "C2 no-purse/no-backpack Get changed gameplay data beyond its captured feedback.");
                CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
                continue;
            }
            if (caseName is "coin-player-capacity" or "coin-purse-capacity")
            {
                Require(pickup.Messages.SequenceEqual(nativeMessages) && pickup.State.Ground.Length == 1 &&
                        pickup.State.X == setup.GetProperty("x").GetByte() && pickup.State.Y == setup.GetProperty("y").GetByte(),
                    $"C2 {caseName} Get did not leave the coin on the floor with native feedback.");
                Require(world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                        world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expectedData.AsSpan(0x4A66, 512)) &&
                        world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expectedData.AsSpan(0x4E22, 2)) &&
                        world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                    $"C2 {caseName} Get changed gameplay data beyond its captured feedback.");
                CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
                continue;
            }
            if (caseName == "empty-floor")
            {
                Require(pickup.Messages.SequenceEqual(nativeMessages) &&
                        world.Player.Data.AsSpan(0, 0xDDB2).SequenceEqual(expectedData.AsSpan(0, 0xDDB2)) &&
                        world.Player.Data.AsSpan(0xE004).SequenceEqual(expectedData.AsSpan(0xE004)),
                    "C2 empty-floor Get message or no-mutation result differs from native.");
                CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
                continue;
            }
            bool noPurse = caseName is "coin-no-purse" or "coin-no-purse-bag-expand" or "coin-no-purse-full-bag" or "coin-no-purse-no-bag";
            string? expectedCoinName = caseName == "coin-purse-no-bag" ? "7 pieces of Copper" :
                caseName.StartsWith("coin-", StringComparison.Ordinal) && !noPurse ? ExpectedCoinName(caseName) : null;
            bool itemInBag = caseName is "two-item-pile" or "two-staff-amulet-pile" or "two-potion-amulet-pile"
                ? pickup.State.Bag.Select(item => item.Name).SequenceEqual(["Enchanted Amulet of Kings", caseName switch
                    { "two-item-pile" => "Wand", "two-staff-amulet-pile" => "Staff", _ => "Elixir of Heal Minor Wounds" }])
                : caseName == "two-potion-pile" || caseName == "three-potion-pile" || caseName.StartsWith("two-scroll-pair-", StringComparison.Ordinal) ||
                  caseName.StartsWith("two-mixed-pair-", StringComparison.Ordinal) ||
                  caseName.StartsWith("two-potion-pair-", StringComparison.Ordinal) ||
                  caseName.StartsWith("two-potion-unknown-pair-", StringComparison.Ordinal) ||
                  caseName == "two-potion-mixed-knowledge-pair"
                ? pickup.State.Bag.Select(item => item.Name).SequenceEqual(nativeMessages)
                : caseName is "potion-get" or "potion-known-get" or "potion-unknown-get" or
                "scroll-identified-get" or "scroll-identified-get-bag-expand" or "scroll-known-get" or "scroll-unknown-get"
                or "named-wand-get" or "named-staff-get" or "named-amulet-get" or "named-cloak-get" or
                "named-ring-get" or "named-boots-get" or "named-belt-get" or "custom-cloak-get"
                or "kind-17-fixed-get-0" or "kind-19-fixed-get-0" or "kind-19-fixed-get-1" or "kind-20-fixed-get-0"
                || caseName.StartsWith("named-staff-", StringComparison.Ordinal)
                ? pickup.State.Bag.Any(item => item.Name == (caseName == "custom-cloak-get" ? "A Cloak" : nativeMessages[0]))
                : caseName == "wand-bag-expand"
                ? pickup.State.Bag.Select(item => item.Name).SequenceEqual(["Enchanted Amulet of Kings", "Wand"])
                : noPurse
                ? pickup.State.Bag.Any(item => item.Name == nativeMessages[1])
                : expectedCoinName is null
                    ? pickup.State.Bag.Any(item => item.Name == nativeMessages[0])
                    : pickup.State.Bag.All(item => item.Name != expectedCoinName);
            Require(pickup.Messages.SequenceEqual(nativeMessages) && itemInBag &&
                    pickup.State.Ground.Length == 0 && pickup.State.X == setup.GetProperty("x").GetByte() &&
                    pickup.State.Y == setup.GetProperty("y").GetByte(),
                $"C2 managed Get {trace.GetProperty("name").GetString()} message, bag, floor or position differs from native: messages=[{string.Join("|", pickup.Messages)}], bag=[{string.Join("|", pickup.State.Bag.Select(item => item.Name))}], ground={pickup.State.Ground.Length}, position=({pickup.State.X},{pickup.State.Y}).");
            Require(world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expectedData.AsSpan(0x4A66, 512)) &&
                    world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expectedData.AsSpan(0x4E22, 2)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                $"C2 managed Get {trace.GetProperty("name").GetString()} map, object ownership, position or clock differs from native.");
            CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
        }

        RecoveredEpisodeTwoStartWorld unsupportedWorld = RestoreWorld(root.GetProperty("traces")[0].GetProperty("before"));
        unsupportedWorld.Player.Data[0x4E22] = 21;
        unsupportedWorld.Player.Data[0x4E23] = 17;
        ItemStore.Put(unsupportedWorld.Player.Data, 0x0096, 1);
        byte[] unsupportedData = unsupportedWorld.Player.Data.ToArray();
        var unsupportedRecords = new ItemStore(unsupportedWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { _ = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: false, showPartOneStory: false).Pickup(); }
        catch (NotSupportedException ex) when (ex.Message.Contains("levels six through twenty", StringComparison.Ordinal)) { refused = true; }
        var unchanged = new ItemStore(unsupportedWorld, image).Records;
        Require(refused && unsupportedWorld.Player.Data.AsSpan().SequenceEqual(unsupportedData) &&
                unchanged.Count == unsupportedRecords.Count && unsupportedRecords.All(pair => unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "Unsupported C2 Get state did not refuse before changing the world.");
        RunFreeHandPickup(image);
        RunGeneratedFreeHandPickup(image);
        RunGeneratedLevels(image);
        RunLevelElevenGeneratedPickup(image);
        RunLevelTwelveGeneratedPickup(image);
        RunGeneratedDeepPickup(image);
        Console.WriteLine("PASS C2 item names/knowledge and floor Get: all 4120 native discovery cases, 215 discovered/identified and 43 generic unknown-potion names, 114 scroll-name states, 72 identified/learned valid spellbook names, 36 unlearned valid spellbooks and four invalid indexes guarded, 272 other table-name cases, 47 base Get traces, 3699 known/unknown potion pairs, 2889 native scroll pairs, all 13072 potion-scroll ordering and knowledge cases and four fixed-item Get cases match native behavior.");
    }

    static string[] ExpectedPotionPairMessages(NeImage image, JsonElement trace)
    {
        byte[] data = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
        return trace.GetProperty("setup").GetProperty("floorContents").EnumerateArray().Select(row =>
        {
            byte[] item = new byte[22];
            item[0] = row.GetProperty("kind").GetByte();
            item[1] = row.GetProperty("subtype").GetByte();
            item[9] = row.GetProperty("flags").GetByte();
            return EpisodeTwoTableItemNameRecovery.ReadName(image, item, data);
        }).Reverse().ToArray();
    }

    static IEnumerable<JsonElement> ReadMixedPairCases(string directory, string baseFixtureHash)
    {
        string[] compressedHashes = [
            "6146d812af8bea85d6796b2179cfb274a3e8348f8d2611c952f3d13addfc1d92",
            "4a3c9220e2683788c0b1db4a0d6c681e3d238d8b89188f490bc458cf0feabca3",
            "2d569094ef4bd34c0623fa5891f671336cd4bcafa3dec49b3cfd0922034a3ab4",
            "7d60f35f558f03cfeab114034f9adb6026a2a5d8cf18087b8239d4c20edc9b09",
            "97868eb01f8d6ebbc4ce4ab3214eecfc6a980d22e6eb89a1a48b36ca85ce59a7",
            "790f7ee88e3fc31a197b9af3d2c8ab38da81e9b2cdccefa2fa2585e59d2628db",
            "00f3815a1f63401a531a8b1f49fb386da2bd4e86c42174333b28c499d7072bee",
            "08d6dc66b744163540f3ecdff07e8c9e505385b4a64b9a6562a37d8b7b61588c",
            "332cdfc5affdd179febbc92e486846304adc89bd19928a473a55a07feca41595",
            "e202dea35bc6dd2b666908a0db1865159ee74c0c522956c363c52f6625a372e3",
            "810dc2208a4e726cdb031d2f8bd48ea93c5c0ae156ec48d152d5e08d010f1968",
            "979cdcc8695b606695733c703e992fb17c1cafb11a0e57818c616067071c363b",
            "fabc3ab7001cc263e7d8b92ce9afe9c58a77269439d27096eaa3f11e16cd686a",
            "95c4e8e84998c7606fd290883809a17225931ceba401fad06e28295f204a8af8"];
        string[] resultHashes = [
            "5ffce64e028cec60b7c1a323bdc9e83fb4716d5451e26cb600c2b0df827e33ca",
            "4380e76498ce1ed99748c336c5f1399e1146ed86356e9d2f510dccf685940343",
            "68b08ae004646541abd3f972fafb79bc2bc225c082a07235299066d80c105912",
            "84a5823f2fd5bad625f8e580857cd2d644d52e5a9c4613bb26512d6f05975570",
            "04d5fbf34c397823e5fc4eb5fe46c99ee3c81364874d6125d55a33ff7bb36709",
            "d681dafb45d3187159b52530073a7baf4add972bc7dc13541f5e94eb4c481e7b",
            "5b7d2a29de3ab1fb037ee79e8e5c41019334fede08653c2166f5facac381e1bf",
            "1aef8343d5894b82d534e5271fd426ef98ea784e69ce77e485aac24b84c4076a",
            "b18a3347382fb1670c03c6ba95260e9a4782abb416af604f433648110719efd1",
            "88fca654179629bd0b9b53036d2449ac2051be06f838b25b54c369e13b3e86a2",
            "262820dbff4070aadb817f108d3b21b1242961d8282123016bbb6d69a106989a",
            "98d74bd620db9732838bee7bb3cec3f460684ca0edfc8817a627c63bfb3fce5e",
            "defd1bf76f4089259f4d50c107a486335b94e142d1b28fe249abbeaf5660a0b3",
            "602ac277ae5533ab07a9317bfce143d61825d71dac8ca0a3f31b999f2b35a876"];
        int total = 0;
        for (int i = 0; i < compressedHashes.Length; i++)
        {
            string path = Path.Combine(directory, $"episode-2-floor-two-mixed-get-oracle-{i + 1:00}.json.gz");
            byte[] compressed = File.ReadAllBytes(path);
            Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == compressedHashes[i],
                $"C2 mixed potion-and-scroll Get fixture chunk {i + 1} bytes changed.");
            using var gzip = new GZipStream(new MemoryStream(compressed), CompressionMode.Decompress);
            using JsonDocument document = JsonDocument.Parse(gzip);
            JsonElement root = document.RootElement;
            JsonElement cases = root.GetProperty("cases");
            int expectedCount = i == compressedHashes.Length - 1 ? 72 : 1000;
            Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                    root.GetProperty("baseFixtureSha256").GetString() == baseFixtureHash &&
                    root.GetProperty("resultSha256").GetString() == resultHashes[i] &&
                    cases.GetArrayLength() == expectedCount,
                $"C2 mixed potion-and-scroll Get fixture chunk {i + 1} identity or case count changed.");
            var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (JsonElement item in cases.EnumerateArray())
            {
                digest.AppendData(Convert.FromHexString(item.GetProperty("resultSha256").GetString()!));
                yield return item;
            }
            Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == resultHashes[i],
                $"C2 mixed potion-and-scroll Get fixture chunk {i + 1} case digest changed.");
            total += expectedCount;
        }
        Require(total == 13072, "C2 mixed potion-and-scroll Get fixture total case count changed.");
    }

    static void RunFreeHandPickup(NeImage image)
    {
        const string fixtureHash = "83eb1576c9ee4fc8fc841437442ad4c5ef507b740dead2890347ac4d35d14d35";
        const string resultHash = "c701d65aee86773e733c3f2555f2edb5200dcf229c0be00978ef911f9ac082fc";
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-offhand-pickup-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) == fixtureHash &&
                root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash && root.GetProperty("cases").GetArrayLength() == 6,
            "C2 native free-hand pickup fixture identity or case count changed.");
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
        {
            JsonElement slice = root.GetProperty("instructionSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 native free-hand pickup instruction slice changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("input"));
            var items = new ItemStore(world, image);
            var result = EpisodeTwoFloorPickupActions.TakeToFreeHand(world, items, image);
            var objectHandles = result.World.ObjectHandles.Values.ToHashSet();
            world = result.World with { Player = result.World.Player with { Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
            JsonElement output = trace.GetProperty("output");
            byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            string[] nativeMessages = trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            Require(world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expectedData.AsSpan(0x4A66, 512)) &&
                    world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expectedData.AsSpan(0x4E22, 2)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    result.Messages.SequenceEqual(nativeMessages),
                $"C2 free-hand pickup {trace.GetProperty("name").GetString()} logical map, ownership, position, clock, or message differs from native.");
            CompareRecords(items.Records, output.GetProperty("allocations"));

            var session = new EpisodeTwoStartSession(image, RestoreWorld(trace.GetProperty("input")), importedPartOne: false, showPartOneStory: false);
            EpisodeTwoPickupResult sessionResult = session.TakeFloorItemToFreeHand();
            string[] messages = trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            string name = trace.GetProperty("name").GetString()!;
            Require(sessionResult.Messages.SequenceEqual(messages) &&
                    (name.StartsWith("custom-cloak-to-slot-seven", StringComparison.Ordinal)
                        ? sessionResult.State.FreeHand?.Name == "A Cloak" && sessionResult.State.Ground.Length == 0
                        : name.StartsWith("wand-to-slot-seven", StringComparison.Ordinal)
                        ? sessionResult.State.FreeHand?.Name == "Wand" && sessionResult.State.Ground.Length == 0
                        : name.EndsWith("slot-seven-occupied", StringComparison.Ordinal)
                            ? sessionResult.State.FreeHand is not null
                            : sessionResult.State.FreeHand is null),
                $"C2 session free-hand pickup {name} differs from native.");
        }
        Console.WriteLine("PASS C2 native free-hand pickup: Wand transfers at both captured coordinates, custom cloak naming, occupied slot, and both empty-floor precedence cases match all six native traces.");
    }

    static void RunGeneratedLevels(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-generated-floor-pickup-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == GeneratedResultHash &&
                    root.GetProperty("traces").GetArrayLength() == 61,
            "C2 generated-floor Get fixture identity or trace count changed.");
        var constructors = new Dictionary<int, string>
        {
            [3] = "98308c760917a3bb0d0018cccc18d1d4ba6809285999193c9594b0e6c621dc7a",
            [4] = "ed019f404a42a5e0aacfb02252be4ce767dfda86f75d29a6d9f2b84062700f90",
            [5] = "92a0d463a8f54ae7abde9c95a30272f860159c8ca59163aed3ae3e4ceb73efc6",
            [6] = "73345e2c811c3d9887ebecd8c0a31e2e43c50eb41ad4cb6c8c1b06ccc7c8f9a7",
            [7] = "7b9c30a30a7acee1c16ddbb81a39c9b377f4a49d5c993eb7b3feece0b9b1ac7f",
            [8] = "22843db0b64d3a8e2a8f72ad5e0dec0e8728d729ff1ffc12686e77b2c3970c28",
            [9] = "0db91f6a5e5b8b54468e1d32a2906cac22ea61195590a18dbcd1bac25e55a703",
            [10] = "4a2e92da9e17f31cfc80eeea76b27fba45c009dec912d09a2e60e51c3cab7f49",
            [11] = "860f0c35b83f68de6445dd6a9da49ebbb34fa05f9bb0e1548e948a01c9f23b67",
            [12] = "5a11f60f603fc1810eba78a47fdc705697a06e1795436d10aab06a838a0b9bd0",
            [13] = "bd60dc40429c0b4e943369a0b3c22d14cbc9a0c89fcee554f871ed68cdb7fc0f",
            [14] = "ce91d7614771d9f3629cbfe4cdfac17b85c96ba8823c26db07f15c1b00c845ad",
            [15] = "6359192a1339a525431ce4a1c0a5d5ebd427d31f2d48176e00c66c4dfb4d1744",
            [16] = "144a10755133e95fabd3cc095d526161a236ccae0b2c4f8a1421cd27488b1da8",
            [17] = "75cf6694bcc2cbe356f116d43a03bf93cece9b620717b7b099ac6ed2dc12ffec",
            [18] = "89e299f445584a8957dc31b314b5181d2fbc7c25094e66b23df4c5ca1ef7b8c9",
            [19] = "c58380e45b73a13579153d6463742f3ca6abc201c42d541215a08ea314c3e2f0",
            [20] = "ed7d0c9079bed213f43e22e38e1b798fc65e7f94c4d72e23dbef41c58e8be9a0"
        };
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            int level = trace.GetProperty("level").GetInt32(); byte y = trace.GetProperty("y").GetByte(), x = trace.GetProperty("x").GetByte();
            byte index = trace.GetProperty("objectIndex").GetByte(); string[] nativeMessages = trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            JsonElement instruction = trace.GetProperty("instructionSlice");
            byte[] code = image.Data(image.Segments[instruction.GetProperty("segmentIndex").GetInt32()]);
            int offset = instruction.GetProperty("offset").GetInt32(), length = instruction.GetProperty("length").GetInt32();
            Require(constructors.TryGetValue(level, out string? constructorHash) &&
                    trace.GetProperty("constructorResultSha256").GetString() == constructorHash &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == instruction.GetProperty("sha256").GetString() &&
                    trace.GetProperty("nativeReturn").GetInt32() == 1 && nativeMessages.Length == 1,
                $"C2 generated-floor Get level {level} native identity or result changed.");

            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] data = world.Player.Data; int cell = 0x0CF4 + (y * 64 + x) * 3;
            Require(ItemStore.Word(data, 0x0096) == level && data[cell] == index &&
                    data[0x4E22] == y && data[0x4E23] == x,
                $"C2 generated-floor Get level {level} input state changed.");
            byte[] before = data.ToArray();
            var beforeRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (trace.GetProperty("statusCalls")[0][0].GetInt32() == 1)
            {
                bool refused = false;
                try { _ = session.Pickup(); }
                catch (NotSupportedException ex) when (ex.Message.Contains("admission", StringComparison.Ordinal)) { refused = true; }
                var unchangedRecords = new ItemStore(session.World, image).Records;
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(before) && unchangedRecords.Count == beforeRecords.Count &&
                        beforeRecords.All(pair => unchangedRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
                    $"C2 level-twelve floor Get {trace.GetProperty("name").GetString()} did not refuse unsupported container admission unchanged.");
                CompareRecords(unchangedRecords, trace.GetProperty("after").GetProperty("allocations"));
                continue;
            }
            var pickup = session.Pickup(); world = session.World;
            data = world.Player.Data;
            JsonElement after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("dataSegment").GetString()!);
            Require(pickup.Messages.SequenceEqual(nativeMessages) && pickup.State.Ground.Length == 0 &&
                    pickup.State.Bag.Any(item => item.Name == nativeMessages[0]) && pickup.State.Level == level &&
                    pickup.State.X == x && pickup.State.Y == y && data[cell] == 0 && !world.MapObjects.ContainsKey(index) &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x4A66, 512).SequenceEqual(expected.AsSpan(0x4A66, 512)) &&
                    world.Player.Data.AsSpan(0x4E22, 2).SequenceEqual(expected.AsSpan(0x4E22, 2)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                $"C2 generated-floor Get level {level} message, inventory, map, object ownership, position or clock differs from native.");
            var actualRecords = new ItemStore(world, image).Records;
            ushort[] expectedHandles = after.GetProperty("allocations").EnumerateArray().Select(allocation => allocation.GetProperty("handle").GetUInt16()).ToArray();
            Require(actualRecords.Count == expectedHandles.Length && actualRecords.Keys.Order().SequenceEqual(expectedHandles.Order()),
                $"C2 generated-floor Get {trace.GetProperty("name").GetString()} heap ownership differs from native: extra=[{string.Join(",", actualRecords.Keys.Except(expectedHandles))}], missing=[{string.Join(",", expectedHandles.Except(actualRecords.Keys))}].");
            CompareRecords(actualRecords, after.GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 generated-floor Get: 61 native single-item pickups from levels3–10, including an item on a non-captured floor cell, match names, inventory, maps, object handles, heap and unchanged time.");
    }

    static void RunLevelElevenGeneratedPickup(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-floor-get-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) ==
                "e3efe64d7d441ad72512a3fc1e81df7b3d4f1d4dbf33c86326e4073e360eb7ce",
            "C2 level-eleven floor Get fixture bytes changed.");
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == "ca243f3c4ee88507d9046b6ec05179bc05b048060e70ecaf249b822587c7db93" &&
                root.GetProperty("traces").GetArrayLength() == 13,
            "C2 level-eleven floor Get fixture identity or native result changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement instruction = trace.GetProperty("instructionSlice");
            byte[] code = image.Data(image.Segments[instruction.GetProperty("segmentIndex").GetInt32()]);
            int offset = instruction.GetProperty("offset").GetInt32(), length = instruction.GetProperty("length").GetInt32();
            string[] nativeMessages = trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            Require(trace.GetProperty("transitionFixtureSha256").GetString() == "cd32a94630953b1cc2a706576aae6a2c19d760e519b5aabf1aceaf51229773a0" &&
                    trace.GetProperty("transitionResultSha256").GetString() == "860f0c35b83f68de6445dd6a9da49ebbb34fa05f9bb0e1548e948a01c9f23b67" &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == instruction.GetProperty("sha256").GetString() &&
                    trace.GetProperty("nativeReturn").GetInt32() == 1 && nativeMessages.Length == 1 &&
                    trace.GetProperty("statusCalls")[0][0].GetInt32() == 0,
                $"C2 level-eleven floor Get {trace.GetProperty("name").GetString()} native identity or result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] data = world.Player.Data;
            int x = trace.GetProperty("x").GetByte(), y = trace.GetProperty("y").GetByte();
            int cell = 0x0CF4 + (y * 64 + x) * 3;
            ushort objectIndex = trace.GetProperty("objectIndex").GetByte();
            ushort itemHandle = trace.GetProperty("itemHandle").GetUInt16();
            byte[] item = world.Player.Items[itemHandle];
            Require(ItemStore.Word(data, 0x0096) == 11 && data[0x4E22] == y && data[0x4E23] == x &&
                    data[cell] == objectIndex && item[0] == trace.GetProperty("itemKind").GetByte() &&
                    item[1] == trace.GetProperty("itemSubtype").GetByte(),
                $"C2 level-eleven floor Get {trace.GetProperty("name").GetString()} input state changed.");
            byte[] before = data.ToArray();
            var beforeRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (trace.GetProperty("statusCalls")[0][0].GetInt32() == 1)
            {
                bool refused = false;
                try { _ = session.Pickup(); }
                catch (NotSupportedException ex) when (ex.Message.Contains("admission", StringComparison.Ordinal)) { refused = true; }
                var unchangedRecords = new ItemStore(session.World, image).Records;
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(before) && unchangedRecords.Count == beforeRecords.Count &&
                        beforeRecords.All(pair => unchangedRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
                    $"C2 level-twelve floor Get {trace.GetProperty("name").GetString()} did not refuse unsupported container admission unchanged.");
                CompareRecords(unchangedRecords, trace.GetProperty("after").GetProperty("allocations"));
                continue;
            }
            var pickup = session.Pickup(); world = session.World;
            data = world.Player.Data;
            JsonElement after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("dataSegment").GetString()!);
            byte expectedFloorIndex = expected[cell];
            Require(pickup.Messages.SequenceEqual(nativeMessages) && pickup.State.Ground.Length == 0 &&
                    pickup.State.Bag.Any(entry => entry.Name == nativeMessages[0]) && pickup.State.Level == 11 &&
                    data[cell] == expectedFloorIndex && world.MapObjects.ContainsKey((byte)objectIndex) == (expectedFloorIndex != 0) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4A66, 512).SequenceEqual(expected.AsSpan(0x4A66, 512)) &&
                    data.AsSpan(0x4E22, 2).SequenceEqual(expected.AsSpan(0x4E22, 2)) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                $"C2 level-eleven floor Get {trace.GetProperty("name").GetString()} message, inventory, map, object ownership or unchanged time differs from native.");
            CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 level-eleven floor Get: thirteen native potion, scroll, ring, helmet, bracer, gauntlet and spellbook pickups match message, gameplay data and complete heap.");
    }

    static void RunLevelTwelveGeneratedPickup(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-floor-get-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) ==
                "30b7da31f4ecaad0bfa4b3fcf26f2b1186a350f4ad06802d16497a67c75052d5",
            "C2 level-twelve floor Get fixture bytes changed.");
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == "8acd42f953fa4c5d3b1ec51423edeaa3a91467c4f567da248b5ce061a0ea07f4" &&
                root.GetProperty("traces").GetArrayLength() == 19,
            "C2 level-twelve floor Get fixture identity or native result changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement instruction = trace.GetProperty("instructionSlice");
            byte[] code = image.Data(image.Segments[instruction.GetProperty("segmentIndex").GetInt32()]);
            int offset = instruction.GetProperty("offset").GetInt32(), length = instruction.GetProperty("length").GetInt32();
            string[] nativeMessages = trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            Require(trace.GetProperty("transitionFixtureSha256").GetString() == "709f1386cd9bfc332d9813e7946b4f3c229061fdc812de072dee0e9b52d32c42" &&
                    trace.GetProperty("transitionResultSha256").GetString() == "5a11f60f603fc1810eba78a47fdc705697a06e1795436d10aab06a838a0b9bd0" &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == instruction.GetProperty("sha256").GetString() &&
                    trace.GetProperty("nativeReturn").GetInt32() == 1 && nativeMessages.Length == 1 &&
                    trace.GetProperty("statusCalls")[0][0].GetInt32() is 0 or 1,
                $"C2 level-twelve floor Get {trace.GetProperty("name").GetString()} native identity or result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] data = world.Player.Data;
            int x = trace.GetProperty("x").GetByte(), y = trace.GetProperty("y").GetByte();
            int cell = 0x0CF4 + (y * 64 + x) * 3;
            ushort objectIndex = trace.GetProperty("objectIndex").GetByte();
            ushort itemHandle = trace.GetProperty("itemHandle").GetUInt16();
            byte[] item = world.Player.Items[itemHandle];
            Require(ItemStore.Word(data, 0x0096) == 12 && data[0x4E22] == y && data[0x4E23] == x &&
                    data[cell] == objectIndex && item[0] == trace.GetProperty("itemKind").GetByte() &&
                    item[1] == trace.GetProperty("itemSubtype").GetByte(),
                $"C2 level-twelve floor Get {trace.GetProperty("name").GetString()} input state changed.");
            byte[] before = data.ToArray();
            var beforeRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (trace.GetProperty("statusCalls")[0][0].GetInt32() == 1)
            {
                bool refused = false;
                try { _ = session.Pickup(); }
                catch (NotSupportedException ex) when (ex.Message.Contains("admission", StringComparison.Ordinal)) { refused = true; }
                var unchangedRecords = new ItemStore(session.World, image).Records;
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(before) && unchangedRecords.Count == beforeRecords.Count &&
                        beforeRecords.All(pair => unchangedRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
                    $"C2 level-twelve floor Get {trace.GetProperty("name").GetString()} did not refuse unsupported container admission unchanged.");
                CompareRecords(unchangedRecords, trace.GetProperty("after").GetProperty("allocations"));
                continue;
            }
            var pickup = session.Pickup(); world = session.World;
            data = world.Player.Data;
            JsonElement after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("dataSegment").GetString()!);
            byte expectedFloorIndex = expected[cell];
            Require(pickup.Messages.SequenceEqual(nativeMessages) && pickup.State.Ground.Length == 0 &&
                    pickup.State.Bag.Any(entry => entry.Name == nativeMessages[0]) && pickup.State.Level == 12 &&
                    data[cell] == expectedFloorIndex && world.MapObjects.ContainsKey((byte)objectIndex) == (expectedFloorIndex != 0) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4A66, 512).SequenceEqual(expected.AsSpan(0x4A66, 512)) &&
                    data.AsSpan(0x4E22, 2).SequenceEqual(expected.AsSpan(0x4E22, 2)) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                $"C2 level-twelve floor Get {trace.GetProperty("name").GetString()} message, inventory, map, object ownership or unchanged time differs from native.");
            CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 level-twelve floor Get: sixteen native successful pickups plus three explicit container-admission refusals match message, gameplay data and complete heap.");
    }

    static void RunGeneratedDeepPickup(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-thirteen-to-twenty-get-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == "90d61f3f16f88ec7764edfbd45914659840d2480377bbe06b488f4ef2c6fcdf4",
            "C2 level-thirteen-to-twenty Get fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == "7397149c7e2416b03d4e75105e4a0b9a367348260035086ff792054533e04d77" &&
                root.GetProperty("traces").GetArrayLength() == 159,
            "C2 level-thirteen-to-twenty Get fixture identity or case count changed.");
        var constructorHashes = new Dictionary<int, string>
        {
            [13] = "bd60dc40429c0b4e943369a0b3c22d14cbc9a0c89fcee554f871ed68cdb7fc0f",
            [14] = "ce91d7614771d9f3629cbfe4cdfac17b85c96ba8823c26db07f15c1b00c845ad",
            [15] = "6359192a1339a525431ce4a1c0a5d5ebd427d31f2d48176e00c66c4dfb4d1744",
            [16] = "144a10755133e95fabd3cc095d526161a236ccae0b2c4f8a1421cd27488b1da8",
            [17] = "75cf6694bcc2cbe356f116d43a03bf93cece9b620717b7b099ac6ed2dc12ffec",
            [18] = "89e299f445584a8957dc31b314b5181d2fbc7c25094e66b23df4c5ca1ef7b8c9",
            [19] = "c58380e45b73a13579153d6463742f3ca6abc201c42d541215a08ea314c3e2f0",
            [20] = "ed7d0c9079bed213f43e22e38e1b798fc65e7f94c4d72e23dbef41c58e8be9a0"
        };
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            int level = trace.GetProperty("level").GetInt32();
            JsonElement instruction = trace.GetProperty("instructionSlice");
            byte[] code = image.Data(image.Segments[instruction.GetProperty("segmentIndex").GetInt32()]);
            int offset = instruction.GetProperty("offset").GetInt32(), length = instruction.GetProperty("length").GetInt32();
            JsonElement status = trace.GetProperty("statusCalls");
            string[] nativeMessages = status.EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            Require(constructorHashes.TryGetValue(level, out string? constructorHash) &&
                    constructorHash == trace.GetProperty("constructorResultSha256").GetString() &&
                    Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == instruction.GetProperty("sha256").GetString() &&
                    trace.GetProperty("nativeReturn").GetInt32() == 1 && status.GetArrayLength() == 1 &&
                    status[0][0].GetInt32() is 0 or 1,
                $"C2 deep floor Get {trace.GetProperty("name").GetString()} native identity or result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] data = world.Player.Data;
            int x = trace.GetProperty("x").GetByte(), y = trace.GetProperty("y").GetByte();
            int cell = 0x0CF4 + (y * 64 + x) * 3;
            byte objectIndex = trace.GetProperty("objectIndex").GetByte();
            ushort itemHandle = trace.GetProperty("itemHandle").GetUInt16();
            byte[] item = world.Player.Items[itemHandle];
            Require(ItemStore.Word(data, 0x0096) == level && data[0x4E22] == y && data[0x4E23] == x &&
                    data[cell] == objectIndex && item[0] == trace.GetProperty("itemKind").GetByte() &&
                    item[1] == trace.GetProperty("itemSubtype").GetByte(),
                $"C2 deep floor Get {trace.GetProperty("name").GetString()} input state changed.");
            byte[] before = data.ToArray();
            var beforeRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (status[0][0].GetInt32() == 1)
            {
                bool refused = false;
                try { _ = session.Pickup(); }
                catch (NotSupportedException ex) when (!string.IsNullOrWhiteSpace(ex.Message)) { refused = true; }
                var unchanged = new ItemStore(session.World, image).Records;
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(before) && unchanged.Count == beforeRecords.Count &&
                        beforeRecords.All(pair => unchanged.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
                    $"C2 deep floor Get {trace.GetProperty("name").GetString()} refusal changed state or did not explain the unsupported admission.");
                CompareRecords(unchanged, trace.GetProperty("after").GetProperty("allocations"));
                continue;
            }
            var pickup = session.Pickup(); world = session.World;
            data = world.Player.Data;
            JsonElement after = trace.GetProperty("after");
            byte[] expected = Convert.FromHexString(after.GetProperty("dataSegment").GetString()!);
            byte expectedFloorIndex = expected[cell];
            bool collected = item[0] == 15
                ? new ItemStore(world, image).PlayerSlot(4) == itemHandle || pickup.State.Bag.Any(entry => entry.Name == nativeMessages[0])
                : pickup.State.Bag.Any(entry => entry.Name == nativeMessages[0]);
            Require(pickup.Messages.SequenceEqual(nativeMessages) && pickup.State.Ground.Length == 0 &&
                    collected && pickup.State.Level == level &&
                    data[cell] == expectedFloorIndex && world.MapObjects.ContainsKey(objectIndex) == (expectedFloorIndex != 0) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4A66, 512).SequenceEqual(expected.AsSpan(0x4A66, 512)) &&
                    data.AsSpan(0x4E22, 2).SequenceEqual(expected.AsSpan(0x4E22, 2)) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(before.AsSpan(0x3D0A, 4)),
                $"C2 deep floor Get {trace.GetProperty("name").GetString()} message, inventory, map, object ownership or unchanged time differs from native.");
            CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 generated level-thirteen-to-twenty Get: 145 native pickups and 14 explicit bag-capacity refusals match.");
    }

    static void RunGeneratedFreeHandPickup(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-offhand-pickup-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == GeneratedOffhandFixtureHash,
            "C2 generated free-hand fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == GeneratedOffhandResultHash &&
                root.GetProperty("traces").GetArrayLength() == 123,
            "C2 generated free-hand fixture identity or case count changed.");
        JsonElement slice = root.GetProperty("instructionSlice");
        byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
            "C2 generated free-hand native instructions changed.");
        var constructors = new Dictionary<int, string>
        {
            [3] = "98308c760917a3bb0d0018cccc18d1d4ba6809285999193c9594b0e6c621dc7a",
            [4] = "ed019f404a42a5e0aacfb02252be4ce767dfda86f75d29a6d9f2b84062700f90",
            [5] = "92a0d463a8f54ae7abde9c95a30272f860159c8ca59163aed3ae3e4ceb73efc6",
            [6] = "73345e2c811c3d9887ebecd8c0a31e2e43c50eb41ad4cb6c8c1b06ccc7c8f9a7",
            [7] = "7b9c30a30a7acee1c16ddbb81a39c9b377f4a49d5c993eb7b3feece0b9b1ac7f",
            [8] = "22843db0b64d3a8e2a8f72ad5e0dec0e8728d729ff1ffc12686e77b2c3970c28",
            [9] = "0db91f6a5e5b8b54468e1d32a2906cac22ea61195590a18dbcd1bac25e55a703",
            [10] = "4a2e92da9e17f31cfc80eeea76b27fba45c009dec912d09a2e60e51c3cab7f49",
            [11] = "860f0c35b83f68de6445dd6a9da49ebbb34fa05f9bb0e1548e948a01c9f23b67",
            [12] = "5a11f60f603fc1810eba78a47fdc705697a06e1795436d10aab06a838a0b9bd0",
            [13] = "bd60dc40429c0b4e943369a0b3c22d14cbc9a0c89fcee554f871ed68cdb7fc0f",
            [14] = "ce91d7614771d9f3629cbfe4cdfac17b85c96ba8823c26db07f15c1b00c845ad",
            [15] = "6359192a1339a525431ce4a1c0a5d5ebd427d31f2d48176e00c66c4dfb4d1744",
            [16] = "144a10755133e95fabd3cc095d526161a236ccae0b2c4f8a1421cd27488b1da8",
            [17] = "75cf6694bcc2cbe356f116d43a03bf93cece9b620717b7b099ac6ed2dc12ffec",
            [18] = "89e299f445584a8957dc31b314b5181d2fbc7c25094e66b23df4c5ca1ef7b8c9",
            [19] = "c58380e45b73a13579153d6463742f3ca6abc201c42d541215a08ea314c3e2f0",
            [20] = "ed7d0c9079bed213f43e22e38e1b798fc65e7f94c4d72e23dbef41c58e8be9a0"
        };
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            int level = trace.GetProperty("level").GetInt32();
            Require(constructors[level] == trace.GetProperty("constructorResultSha256").GetString() &&
                    trace.GetProperty("nativeReturn").GetInt32() == 1,
                "C2 generated free-hand trace targets a different constructor or native result.");
            JsonElement input = trace.GetProperty("before"), output = trace.GetProperty("after");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(input);
            var items = new ItemStore(world, image);
            var direct = EpisodeTwoFloorPickupActions.TakeToFreeHand(world, items, image);
            byte[] expectedData = Convert.FromHexString(output.GetProperty("dataSegment").GetString()!);
            string[] nativeMessages = trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            Require(direct.Messages.SequenceEqual(nativeMessages) &&
                    world.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)),
                $"C2 generated free-hand pickup {trace.GetProperty("name").GetString()} differs: messages={string.Join("|", direct.Messages)}/{string.Join("|", nativeMessages)}, item={Convert.ToHexStringLower(Convert.FromHexString(trace.GetProperty("itemHex").GetString()!))}, data@0x{Enumerable.Range(0, 0x6000).FirstOrDefault(i => world.Player.Data[i] != expectedData[i], -1):x}, managed={Convert.ToHexStringLower(world.Player.Data.AsSpan(0x4d10, 32))}, native={Convert.ToHexStringLower(expectedData.AsSpan(0x4d10, 32))}.");
            CompareRecords(items.Records, output.GetProperty("allocations"));

            var session = new EpisodeTwoStartSession(image, RestoreWorld(input), importedPartOne: false, showPartOneStory: false);
            EpisodeTwoPickupResult sessionResult = session.TakeFloorItemToFreeHand();
            Require(sessionResult.Messages.SequenceEqual(nativeMessages) && sessionResult.State.FreeHand?.Name == nativeMessages.Single() &&
                    sessionResult.State.Ground.Length == 0,
                $"C2 generated free-hand session state {trace.GetProperty("name").GetString()} differs from native.");
        }
        Console.WriteLine("PASS C2 generated free-hand pickup: 123 native items from generated levels3–20, including the relocated Boots item, match data, heap, message and session slot state.");
    }

    static string ExpectedCoinName(string caseName)
    {
        string[] parts = caseName.Split('-');
        if (parts.Length != 3 || !int.TryParse(parts[1], out int denomination) || !int.TryParse(parts[2], out int quantity) ||
            denomination is < 1 or > 4 || quantity is not (1 or 7))
            throw new InvalidDataException("Unknown C2 native coin Get case.");
        string material = denomination switch { 1 => "Copper", 2 => "Silver", 3 => "Gold", 4 => "Platinum", _ => throw new InvalidDataException() };
        return $"{quantity} piece{(quantity == 1 ? "" : "s")} of {material}";
    }

    static void RequireNativeBagExpansion(JsonElement trace)
    {
        JsonElement setup = trace.GetProperty("setup");
        byte[] data = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
        var before = ReadAllocations(trace.GetProperty("before").GetProperty("allocations"));
        var after = ReadAllocations(trace.GetProperty("after").GetProperty("allocations"));
        ushort player = ItemStore.Word(data, 0x4EF0), bag = ItemStore.Word(before[player], 43 + 13 * 5);
        ushort existing = ItemStore.Word(before[bag], 43);
        byte objectIndex = setup.GetProperty("objectIndex").GetByte();
        ushort floor = ItemStore.Word(before[ItemStore.Word(data, 0x4A66 + objectIndex * 2)], 2);
        ushort wand = ItemStore.Word(before[floor], 43);
        byte[] expanded = after[bag];
        Require(ItemStore.Word(expanded, 36) == 2 && ItemStore.Word(expanded, 38) == 3 &&
                ItemStore.Word(expanded, 43) == existing && ItemStore.Word(expanded, 48) == wand &&
                trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "Wand",
            "C2 native occupied-bag Get trace no longer matches its captured item transfer and capacity growth.");
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations) => allocations.EnumerateArray().ToDictionary(
        item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    internal static RecoveredEpisodeTwoStartWorld RestoreWorld(JsonElement input)
    {
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        var records = input.GetProperty("allocations").EnumerateArray().ToDictionary(
            allocation => allocation.GetProperty("handle").GetUInt16(),
            allocation => Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (handle == 0) continue;
            handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4EF0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        return new(player, checked((short)ItemStore.Word(data, 0x038A)), checked((short)ItemStore.Word(data, 0x0388)),
            new(data[0x4E23], data[0x4E22]), objects, handles);
    }

    static void CompareRecords(IReadOnlyDictionary<ushort, byte[]> actual, JsonElement expected)
    {
        Require(actual.Count == expected.GetArrayLength(), "C2 Get heap ownership count differs from native.");
        foreach (JsonElement item in expected.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16(); byte[] wanted = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            Require(actual.TryGetValue(handle, out byte[]? raw) && raw.AsSpan().SequenceEqual(wanted),
                $"C2 Get record {handle:x4} differs from native: actual {Convert.ToHexStringLower(raw ?? [])}, expected {Convert.ToHexStringLower(wanted)}.");
        }
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
