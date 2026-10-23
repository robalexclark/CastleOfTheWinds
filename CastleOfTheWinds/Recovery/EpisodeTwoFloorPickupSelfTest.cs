using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoFloorPickupSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "418b7075a05533cbe28d4185137c2e55906bb5c409b4ca2aca80ce428e644e38";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1]; Require(image.Sha256 == SourceHash, "C2 floor pickup fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-floor-pickup-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash && root.GetProperty("traces").GetArrayLength() == 15,
            "C2 native floor pickup fixture identity or case count changed.");

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup"), instructions = setup.GetProperty("instructionSlice");
            byte[] code = image.Data(image.Segments[instructions.GetProperty("segmentIndex").GetInt32()]);
            int offset = instructions.GetProperty("offset").GetInt32(), length = instructions.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == instructions.GetProperty("sha256").GetString(),
                "C2 native Get instruction slice changed.");
            string caseName = trace.GetProperty("name").GetString()!;
            if (trace.TryGetProperty("itemNameCases", out JsonElement itemNameCases))
            {
                Require(itemNameCases.GetArrayLength() == 756, "C2 native item-name matrix case count changed.");
                JsonElement discoverySlice = trace.GetProperty("discoveryInstructionSlice");
                byte[] discoveryCode = image.Data(image.Segments[discoverySlice.GetProperty("segmentIndex").GetInt32()]);
                int discoveryOffset = discoverySlice.GetProperty("offset").GetInt32(), discoveryLength = discoverySlice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(discoveryCode.AsSpan(discoveryOffset, discoveryLength))) == discoverySlice.GetProperty("sha256").GetString(),
                    "C2 native item-discovery instruction slice changed.");
                byte[] discoveryData = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
                foreach (JsonElement itemNameCase in itemNameCases.EnumerateArray())
                {
                    byte[] nameCode = image.Data(image.Segments[itemNameCase.GetProperty("segmentIndex").GetInt32()]);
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
                                itemNameCase.GetProperty("nativeFallback").GetString() == "A Scroll"
                                    ? EpisodeTwoTableItemNameRecovery.IsSupported(item, itemData) &&
                                      EpisodeTwoTableItemNameRecovery.ReadName(image, item, itemData) == "A Scroll"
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
            Require(nativeMessages.SequenceEqual(caseName switch
                {
                    "wand" => ["Wand"],
                    "wand-bag-expand" => ["Wand"],
                    "potion-get" => ["Elixir of Heal Minor Wounds"],
                    "potion-known-get" => ["Elixir of Heal Minor Wounds"],
                    "chain-mail" => ["Suit of Chain Mail"],
                    "empty-floor" => ["Floor is Empty!"],
                    "coin-no-purse" => ["You have no purse!", "7 pieces of Copper"],
                    _ when caseName.StartsWith("coin-", StringComparison.Ordinal) => [ExpectedCoinName(caseName)],
                    _ => throw new InvalidDataException("Unknown C2 native Get case.")
                }), "C2 native Get text changed.");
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
            if (caseName == "empty-floor")
            {
                Require(pickup.Messages.SequenceEqual(nativeMessages) &&
                        world.Player.Data.AsSpan(0, 0xDDB2).SequenceEqual(expectedData.AsSpan(0, 0xDDB2)) &&
                        world.Player.Data.AsSpan(0xE004).SequenceEqual(expectedData.AsSpan(0xE004)),
                    "C2 empty-floor Get message or no-mutation result differs from native.");
                CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));
                continue;
            }
            bool noPurse = caseName == "coin-no-purse";
            string? expectedCoinName = caseName.StartsWith("coin-", StringComparison.Ordinal) && !noPurse ? ExpectedCoinName(caseName) : null;
            bool itemInBag = caseName is "potion-get" or "potion-known-get"
                ? pickup.State.Bag.Any(item => item.Name == nativeMessages[0])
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
        catch (NotSupportedException ex) when (ex.Message.Contains("captured level-two Wand, Chain Mail and identified-potion cases", StringComparison.Ordinal)) { refused = true; }
        var unchanged = new ItemStore(unsupportedWorld, image).Records;
        Require(refused && unsupportedWorld.Player.Data.AsSpan().SequenceEqual(unsupportedData) &&
                unchanged.Count == unsupportedRecords.Count && unsupportedRecords.All(pair => unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "Unsupported C2 Get state did not refuse before changing the world.");
        Console.WriteLine("PASS C2 item names/knowledge and floor Get: all 4120 native discovery cases, 215 discovered/identified potion names, 114 identified/discovered/unknown scroll names, 72 identified/learned valid spellbook names, 36 unlearned valid spellbooks and four invalid indexes guarded, 43 guarded unidentified-potion names, all 272 other table-name cases and all 15 Get traces match.");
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

    static RecoveredEpisodeTwoStartWorld RestoreWorld(JsonElement input)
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
