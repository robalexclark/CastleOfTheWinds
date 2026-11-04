using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoTableItemNameSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ContainerHash = "b01e77187632bc9e70db91d3b7f8e23f5fb2fd9a94f6b03f652cbbecb096a324";
    const string ChargedHash = "d8c9d99c17b0954dc16801a3ea367cae13e377056b83cf6557effa38f1cf2535";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash, "C2 table item-name fixtures belong to a different executable.");
        using JsonDocument container = Load("episode-2-container-item-names.json.gz");
        using JsonDocument charged = Load("episode-2-charged-item-names.json.gz");
        using JsonDocument fixedNames = Load("episode-2-fixed-item-names.json.gz");
        int containerCases = Replay(image, container.RootElement, ContainerHash, 214, "cloak/container");
        int chargedCases = Replay(image, charged.RootElement, ChargedHash, 404, "wand/staff");
        int fixedNameCases = Replay(image, fixedNames.RootElement,
            "cff1dde1291072ab938b9a7ed8cfe26e53a69653a8e973901fa4a8f143f166ef", 32, "fixed item");

        byte[] unsupportedCloak = new byte[22]; unsupportedCloak[0] = 12; unsupportedCloak[1] = 8; unsupportedCloak[9] = 1;
        byte[] unsupportedContainer = new byte[45]; unsupportedContainer[0] = 16; unsupportedContainer[1] = 14;
        unsupportedContainer[9] = 0x81;
        byte[] unsupportedWand = new byte[42]; unsupportedWand[0] = 3; unsupportedWand[1] = 20; unsupportedWand[9] = 1;
        byte[] unsupportedStaff = new byte[42]; unsupportedStaff[0] = 4; unsupportedStaff[1] = 17; unsupportedStaff[9] = 1;
        byte[] unsupportedFood = new byte[22]; unsupportedFood[0] = 17; unsupportedFood[1] = 1;
        byte[] unsupportedDevice = new byte[22]; unsupportedDevice[0] = 19; unsupportedDevice[1] = 2;
        byte[] capturedParchment = Convert.FromHexString("14000000000000000000000000000000000000000000");
        byte[] otherParchment = capturedParchment.ToArray(); otherParchment[2] = 1;
        Require(!EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedCloak) &&
                !EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedContainer) &&
                !EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedWand) &&
                !EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedStaff) &&
                !EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedFood) &&
                !EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedDevice) &&
                EpisodeTwoTableItemNameRecovery.IsGetNameSupported(capturedParchment, []) &&
                !EpisodeTwoTableItemNameRecovery.IsGetNameSupported(otherParchment, []),
            "C2 unsupported item subtype or untraced parchment record was admitted.");

        RunSnapshotWiring(image, container.RootElement.GetProperty("names"), charged.RootElement.GetProperty("names"),
            fixedNames.RootElement.GetProperty("names"));
        Console.WriteLine($"PASS C2 table item names: {containerCases} cloak/container, {chargedCases} wand/staff and {fixedNameCases} fixed item native subtype/flag cases match; carried-item snapshot wiring also matches.");
    }

    static JsonDocument Load(string name)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra", name));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        return JsonDocument.Parse(gzip);
    }

    static int Replay(NeImage image, JsonElement root, string resultHash, int expectedCases, string label)
    {
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultsSha256").GetString() == resultHash &&
                root.GetProperty("cases").GetInt32() == expectedCases &&
                root.GetProperty("names").GetArrayLength() == expectedCases,
            $"C2 native {label} name fixture identity or case count changed.");
        foreach (string sliceName in new[] { "factorySlice", "namingSlice" })
        {
            JsonElement slice = root.GetProperty(sliceName);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 {label} {sliceName} changed.");
        }

        int cases = 0;
        foreach (JsonElement row in root.GetProperty("names").EnumerateArray())
        {
            byte kind = row.GetProperty("kind").GetByte(), subtype = row.GetProperty("subtype").GetByte();
            byte flags = row.GetProperty("flags").GetByte();
            byte[] item = Convert.FromHexString(row.GetProperty("itemHex").GetString()!);
            string expected = row.GetProperty("text").GetString()!;
            bool tableNameMode = row.TryGetProperty("tableNameMode", out JsonElement mode) && mode.GetBoolean();
            bool getNameMode = row.TryGetProperty("getNameMode", out JsonElement getMode) && getMode.GetBoolean();
            bool fixedNameItem = item.Length >= 10 && item[0] is 17 or 19 or 20;
            bool supported = fixedNameItem || (tableNameMode || getNameMode
                ? EpisodeTwoTableItemNameRecovery.IsTableNameSupported(item, [])
                : EpisodeTwoTableItemNameRecovery.IsSupported(item));
            string actual = getNameMode
                ? ReplayCustomName(image, item, row.GetProperty("customText").GetString()!)
                : tableNameMode
                ? EpisodeTwoTableItemNameRecovery.ReadTableName(image, item, [])
                : EpisodeTwoTableItemNameRecovery.ReadName(image, item);
            Require(item[0] == kind && item[1] == subtype && item[9] == flags && supported &&
                    actual == expected,
                $"C2 native kind{kind} subtype{subtype} flags{flags} name changed.");
            cases++;
        }
        return cases;
    }

    static string ReplayCustomName(NeImage image, byte[] item, string text)
    {
        using JsonDocument itemUse = Load("episode-2-item-use-oracle.json.gz");
        JsonElement before = itemUse.RootElement.GetProperty("traces").EnumerateArray()
            .First(trace => trace.GetProperty("name").GetString() == "generated-teleport-scroll-cancel").GetProperty("before");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(before);
        ushort customHandle = 0xA000;
        ItemStore.Put(item, 6, customHandle);
        var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        records.Add(customHandle, System.Text.Encoding.Latin1.GetBytes(text + "\0"));
        var namedWorld = world with { Player = new RecoveredEpisodeTwoNewPlayer(world.Player.Data, world.Player.PlayerHandle, records) };
        return EpisodeTwoTableItemNameRecovery.ReadGetName(image, item, world.Player.Data, new ItemStore(namedWorld, image));
    }

    static void RunSnapshotWiring(NeImage image, JsonElement containers, JsonElement charged, JsonElement fixedNames)
    {
        string itemUsePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-item-use-oracle.json.gz"));
        using var file = File.OpenRead(itemUsePath); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument itemUse = JsonDocument.Parse(gzip);
        JsonElement before = itemUse.RootElement.GetProperty("traces").EnumerateArray()
            .First(trace => trace.GetProperty("name").GetString() == "generated-teleport-scroll-cancel").GetProperty("before");

        JsonElement cloak = containers.EnumerateArray().First(row => row.GetProperty("kind").GetByte() == 12 &&
            row.GetProperty("subtype").GetByte() == 2 && row.GetProperty("flags").GetByte() == 0);
        RecoveredEpisodeTwoStartWorld world = AddBagItem(RestoreWorld(before), Convert.FromHexString(cloak.GetProperty("itemHex").GetString()!));
        ushort handle = OnlyBagItem(world);
        EpisodeTwoSessionSnapshot state = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false).Snapshot();
        Require(state.Bag.Any(item => item.Handle == handle && item.Name == "A Cloak") &&
                state.IdentifyTargets is not null && state.IdentifyTargets.Any(item => item.Handle == handle && item.Name == "A Cloak"),
            "C2 unidentified cloak is not exposed in the bag and identification targets.");

        JsonElement customCloak = containers.EnumerateArray().Single(row =>
            row.TryGetProperty("tableNameMode", out JsonElement mode) && mode.GetBoolean());
        byte[] customCloakRecord = Convert.FromHexString(customCloak.GetProperty("itemHex").GetString()!);
        Require(!EpisodeTwoTableItemNameRecovery.IsSupported(customCloakRecord) &&
                EpisodeTwoTableItemNameRecovery.IsTableNameSupported(customCloakRecord, []) &&
                EpisodeTwoTableItemNameRecovery.ReadTableName(image, customCloakRecord, []) == customCloak.GetProperty("text").GetString(),
            "C2 custom-name handle was not kept distinct between table-name mode and floor-name mode.");
        world = AddBagItem(RestoreWorld(before), customCloakRecord);
        handle = OnlyBagItem(world);
        state = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false).Snapshot();
        Require(state.Bag.Any(item => item.Handle == handle && item.Name == customCloak.GetProperty("text").GetString()),
            "C2 table-name snapshot did not ignore the native custom-name handle.");

        JsonElement container = containers.EnumerateArray().First(row => row.GetProperty("kind").GetByte() == 16 &&
            row.GetProperty("subtype").GetByte() == 10 && row.GetProperty("flags").GetByte() == 0xB3);
        world = AddBagItem(RestoreWorld(before), Convert.FromHexString(container.GetProperty("itemHex").GetString()!));
        handle = OnlyBagItem(world);
        state = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false).Snapshot();
        Require(state.Bag.Any(item => item.Handle == handle && item.Name == "Enchanted Small Pack Of Holding") &&
                state.IdentifyTargets is not null && state.IdentifyTargets.All(item => item.Handle != handle),
            "C2 identified container is not exposed in the bag or was offered as an identification target.");

        JsonElement wand = charged.EnumerateArray().First(row => row.GetProperty("kind").GetByte() == 3 &&
            row.GetProperty("subtype").GetByte() == 5 && row.GetProperty("flags").GetByte() == 2);
        world = AddBagItem(RestoreWorld(before), Convert.FromHexString(wand.GetProperty("itemHex").GetString()!));
        handle = OnlyBagItem(world);
        state = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false).Snapshot();
        Require(state.Bag.Any(item => item.Handle == handle && item.Name == "Wand"),
            "C2 unidentified wand is not exposed in the bag.");

        JsonElement staff = charged.EnumerateArray().First(row => row.GetProperty("kind").GetByte() == 4 &&
            row.GetProperty("subtype").GetByte() == 1 && row.GetProperty("flags").GetByte() == 1);
        world = AddBagItem(RestoreWorld(before), Convert.FromHexString(staff.GetProperty("itemHex").GetString()!));
        handle = OnlyBagItem(world);
        state = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false).Snapshot();
        Require(state.Bag.Any(item => item.Handle == handle && item.Name == "Staff of Heal Medium Wounds 6 charges"),
            "C2 identified staff is not exposed in the bag.");

        foreach ((byte kind, string name) in new (byte Kind, string Name)[] { (17, "Food"), (19, "A magical device"), (20, "A scrap of parchment") })
        {
            JsonElement row = fixedNames.EnumerateArray().First(item => item.GetProperty("kind").GetByte() == kind &&
                item.GetProperty("flags").GetByte() == 0);
            world = AddBagItem(RestoreWorld(before), Convert.FromHexString(row.GetProperty("itemHex").GetString()!));
            handle = OnlyBagItem(world);
            state = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false).Snapshot();
            Require(state.Bag.Any(item => item.Handle == handle && item.Name == name),
                $"C2 kind{kind} fixed name is not exposed in the bag.");
        }
    }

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

    static ushort OnlyBagItem(RecoveredEpisodeTwoStartWorld world)
    {
        ushort playerHandle = ItemStore.Word(world.Player.Data, 0x4EF0);
        ushort bag = ItemStore.Word(world.Player.Items[playerHandle], 43 + 13 * 5);
        return ItemStore.Word(world.Player.Items[bag], 43);
    }

    static RecoveredEpisodeTwoStartWorld AddBagItem(RecoveredEpisodeTwoStartWorld world, byte[] item)
    {
        ushort playerHandle = ItemStore.Word(world.Player.Data, 0x4EF0);
        var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort bag = ItemStore.Word(records[playerHandle], 43 + 13 * 5);
        byte[] bagRecord = records[bag];
        Require(ItemStore.Word(bagRecord, 36) == 0 && ItemStore.Word(bagRecord, 38) == 1 && bagRecord.Length >= 45,
            "C2 snapshot-wiring bag is not the captured empty one-slot bag.");
        ushort next = checked((ushort)(Math.Max(records.Keys.Max(), world.ObjectHandles.Values.Max()) + 2));
        records.Add(next, item);
        ItemStore.Put(bagRecord, 36, 1); ItemStore.Put(bagRecord, 43, next);
        return world with { Player = new RecoveredEpisodeTwoNewPlayer(world.Player.Data, playerHandle, records) };
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
