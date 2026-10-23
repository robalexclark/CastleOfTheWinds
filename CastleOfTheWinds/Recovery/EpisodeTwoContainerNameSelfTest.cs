using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoContainerNameSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string ResultHash = "80d08592da3be24344a3b1ee7add9f659465ed1732fd9e2e4a5b757737fca165";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash, "C2 container-name fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-container-item-names.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultsSha256").GetString() == ResultHash &&
                root.GetProperty("cases").GetInt32() == 212 &&
                root.GetProperty("names").GetArrayLength() == 212,
            "C2 native cloak/container name fixture identity or case count changed.");
        foreach (string sliceName in new[] { "factorySlice", "namingSlice" })
        {
            JsonElement slice = root.GetProperty(sliceName);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 {sliceName} changed.");
        }

        int cases = 0;
        foreach (JsonElement row in root.GetProperty("names").EnumerateArray())
        {
            byte kind = row.GetProperty("kind").GetByte(), subtype = row.GetProperty("subtype").GetByte();
            byte flags = row.GetProperty("flags").GetByte();
            byte[] item = Convert.FromHexString(row.GetProperty("itemHex").GetString()!);
            string expected = row.GetProperty("text").GetString()!;
            Require(item[0] == kind && item[1] == subtype && item[9] == flags &&
                    EpisodeTwoTableItemNameRecovery.IsSupported(item) &&
                    EpisodeTwoTableItemNameRecovery.ReadName(image, item) == expected,
                $"C2 native kind{kind} subtype{subtype} flags{flags} name changed.");
            cases++;
        }

        byte[] unsupportedCloak = new byte[22]; unsupportedCloak[0] = 12; unsupportedCloak[1] = 8; unsupportedCloak[9] = 1;
        byte[] unsupportedContainer = new byte[45]; unsupportedContainer[0] = 16; unsupportedContainer[1] = 14;
        unsupportedContainer[9] = 0x81;
        Require(!EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedCloak) &&
                !EpisodeTwoTableItemNameRecovery.IsSupported(unsupportedContainer),
            "C2 unsupported cloak/container subtype was admitted.");
        RunSnapshotWiring(image, root.GetProperty("names"));
        Console.WriteLine($"PASS C2 cloak/container names: {cases} native subtype/flag records match the C2 naming formatter, including unidentified cloaks and all quality prefixes; carried cloak/container snapshot wiring also matches.");
    }

    static void RunSnapshotWiring(NeImage image, JsonElement names)
    {
        string itemUsePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-item-use-oracle.json.gz"));
        using var file = File.OpenRead(itemUsePath); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument itemUse = JsonDocument.Parse(gzip);
        JsonElement before = itemUse.RootElement.GetProperty("traces").EnumerateArray()
            .First(trace => trace.GetProperty("name").GetString() == "generated-teleport-scroll-cancel").GetProperty("before");

        JsonElement cloak = names.EnumerateArray().First(row => row.GetProperty("kind").GetByte() == 12 &&
            row.GetProperty("subtype").GetByte() == 2 && row.GetProperty("flags").GetByte() == 0);
        RecoveredEpisodeTwoStartWorld world = AddBagItem(RestoreWorld(before), Convert.FromHexString(cloak.GetProperty("itemHex").GetString()!));
        ushort cloakHandle = OnlyBagItem(world);
        var cloakSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSessionSnapshot cloakState = cloakSession.Snapshot();
        Require(cloakState.Bag.Any(item => item.Handle == cloakHandle && item.Name == "A Cloak") &&
                cloakState.IdentifyTargets is not null &&
                cloakState.IdentifyTargets.Any(item => item.Handle == cloakHandle && item.Name == "A Cloak"),
            "C2 unidentified cloak is not exposed in the bag and identification targets.");

        JsonElement container = names.EnumerateArray().First(row => row.GetProperty("kind").GetByte() == 16 &&
            row.GetProperty("subtype").GetByte() == 10 && row.GetProperty("flags").GetByte() == 0xB3);
        world = AddBagItem(RestoreWorld(before), Convert.FromHexString(container.GetProperty("itemHex").GetString()!));
        ushort containerHandle = OnlyBagItem(world);
        var containerSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSessionSnapshot containerState = containerSession.Snapshot();
        Require(containerState.Bag.Any(item => item.Handle == containerHandle && item.Name == "Enchanted Small Pack Of Holding") &&
                containerState.IdentifyTargets is not null &&
                containerState.IdentifyTargets.All(item => item.Handle != containerHandle),
            "C2 identified container is not exposed in the bag or was offered as an identification target.");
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
