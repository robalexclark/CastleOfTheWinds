using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoImportInventorySelfTest
{
    public static void Run(NeImage[] games)
    {
        const string saveHash = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419";
        Require(games[1].Sha256 == "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e",
            "Episode II inventory fixture belongs to a different executable.");
        string evidence = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] save = File.ReadAllBytes(Path.Combine(evidence, "application-save-stream-episode-1.bin"));
        Require(Convert.ToHexStringLower(SHA256.HashData(save)) == saveHash, "Native Episode I application-save fixture changed.");
        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(evidence, "episode-2-import-inventory-oracle.json")));
        JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == games[1].Sha256 && root.GetProperty("saveSha256").GetString() == saveHash,
            "Episode II inventory oracle source identity changed.");

        byte[] decoder = games[1].Data(games[1].Segments[19]);
        byte[] allocator = games[1].Data(games[1].Segments[8]);
        CheckSlice(root, "1098:0ba6 root assignment", decoder, 0x1006, 0x100c, "12501164342c09ced76982a5454321977543b8ea36b01a857f4337c6a967c6ed");
        CheckSlice(root, "1098:1a1c", decoder, 0x1a1c, 0x1b82, "f8bda5d6fd680f43ec0c79eeb67a75d92878c4c445a643871ce5d385eeda301b");
        CheckSlice(root, "1098:1b82", decoder, 0x1b82, 0x1ca0, "991d46a0e15defc40dbd0d50913a32f425161170bd55c1873cf9a14c47457654");
        CheckSlice(root, "1098:1ca0", decoder, 0x1ca0, 0x1d1e, "4478f83780d6039e5485c63eea91dd4f1bf71f7563abb13e5780df0d18f85fb9");
        CheckSlice(root, "1040:1f56", allocator, 0x1f56, 0x1faa, "539cda9f36c5778a0b95654b879cfdc5162b9c105e48d4aa3ddb7178c730c085");

        int start = 128 + 128 + 80 + 64 + 6 + 24 + 480 + 20 + 80;
        int end = Word(save, 12) - 15;
        ReadOnlySpan<byte> inventory = save.AsSpan(start, end - start);
        JsonElement nativeInventory = root.GetProperty("inventory");
        Require(start == nativeInventory.GetProperty("saveRange")[0].GetInt32() &&
                end == nativeInventory.GetProperty("saveRange")[1].GetInt32() &&
                inventory.Length == nativeInventory.GetProperty("byteCount").GetInt32() &&
                Convert.ToHexStringLower(SHA256.HashData(inventory)) == nativeInventory.GetProperty("sha256").GetString(),
            "Episode II inventory oracle no longer uses the captured player inventory block.");

        ItemStore StoreFor(byte[] data, ushort nextHandle = 0x6000)
        {
            var player = new RecoveredStartingPlayer(data, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
            var world = new RecoveredOpeningGame(player, 1, 1, new Dictionary<byte, byte[]>());
            return new ItemStore(world, games[0], nextHandle);
        }

        JsonElement success = root.GetProperty("success");
        Require(success.GetProperty("return").GetUInt16() != 0 && success.GetProperty("position").GetInt32() == inventory.Length &&
                success.GetProperty("allocations").GetInt32() == 8,
            "Native Episode II inventory reader did not consume and allocate the captured graph.");
        JsonElement events = success.GetProperty("events");
        Require(events.EnumerateArray().Count(item => item.GetProperty("op").GetString() == "read") == 12 &&
                events.EnumerateArray().Count(item => item.GetProperty("op").GetString() == "seek") == 2,
            "Native Episode II inventory reader's recursive stream operations changed.");
        byte[] importedData = new byte[65536];
        var importedItems = StoreFor(importedData);
        int importedBytes = EpisodeTwoImportRules.ApplyInventoryBlock(importedData, importedItems, inventory);
        Require(importedBytes == inventory.Length && Word(importedData, 0x4ef0) == success.GetProperty("return").GetUInt16() &&
                importedItems.Records.Count == success.GetProperty("allocations").GetInt32(),
            "Managed Episode Two import did not store the native inventory root at DS:4ef0.");
        JsonElement shortHeader = root.GetProperty("shortHeader");
        Require(shortHeader.GetProperty("return").GetInt32() == 0 && shortHeader.GetProperty("position").GetInt32() == 44 &&
                shortHeader.GetProperty("allocations").GetInt32() == 0,
            "Native Episode II inventory reader did not refuse a truncated root record.");

        VerifyManagedGraph(inventory, success.GetProperty("graph"), 8, "captured");
        JsonElement nameProbe = root.GetProperty("syntheticNameProbe");
        var namedInventory = new List<byte>(inventory.ToArray());
        int rootRecordEnd = (Word(inventory, 36) + 8) * 5;
        namedInventory[6] = 1;
        namedInventory.InsertRange(rootRecordEnd, [1, 0x52]);
        int firstItem = rootRecordEnd + 2;
        namedInventory[firstItem + 6] = 1;
        namedInventory.InsertRange(firstItem + 22, [1, 0x49]);
        byte[] namedBytes = namedInventory.ToArray();
        Require(namedBytes.Length == nameProbe.GetProperty("inputByteCount").GetInt32() &&
                Convert.ToHexStringLower(SHA256.HashData(namedBytes)) == nameProbe.GetProperty("inputSha256").GetString() &&
                nameProbe.GetProperty("allocations").GetInt32() == 10 &&
                nameProbe.GetProperty("position").GetInt32() == namedBytes.Length,
            "Synthetic custom-name stream differs from the native probe.");
        Require(nameProbe.GetProperty("events").EnumerateArray().Count(item => item.GetProperty("op").GetString() == "read") == 16,
            "Native custom-name reader did not consume both length-prefixed strings.");
        VerifyManagedGraph(namedBytes, nameProbe.GetProperty("graph"), 10, "named");
        byte[] namedCapacityData = new byte[65536];
        var namedCapacityItems = StoreFor(namedCapacityData, 0xffec);
        bool namedCapacityRejected = false;
        try { EpisodeTwoImportRules.ApplyInventoryBlock(namedCapacityData, namedCapacityItems, namedBytes); }
        catch (NotSupportedException) { namedCapacityRejected = true; }
        Require(namedCapacityRejected && namedCapacityItems.Records.Count == 0 && Word(namedCapacityData, 0x4ef0) == 0,
            "Managed inventory import did not reserve handles for custom-name records before allocation.");

        byte[] truncatedData = new byte[65536];
        var truncatedItems = StoreFor(truncatedData);
        bool truncatedRejected = false;
        try { EpisodeTwoImportRules.ApplyInventoryBlock(truncatedData, truncatedItems, inventory[..44]); }
        catch (InvalidDataException) { truncatedRejected = true; }
        Require(truncatedRejected && truncatedItems.Records.Count == 0 && Word(truncatedData, 0x4ef0) == 0,
            "Managed inventory import accepted a truncated root or mutated before refusing it.");
        byte[] exhaustedData = new byte[65536];
        var exhaustedItems = StoreFor(exhaustedData, 0xfffc);
        bool exhaustedRejected = false;
        try { EpisodeTwoImportRules.ApplyInventoryBlock(exhaustedData, exhaustedItems, inventory); }
        catch (NotSupportedException) { exhaustedRejected = true; }
        Require(exhaustedRejected && exhaustedItems.Records.Count == 0 && Word(exhaustedData, 0x4ef0) == 0,
            "Managed inventory import allocated a partial graph when handles were exhausted.");
        Console.WriteLine("PASS Episode II recursive inventory block: native decoder and DS:4ef0 root hookup, 8-record graph, names, 12 reads, 2 nested-container seeks, truncation and handle-capacity refusal.");
    }

    static void VerifyManagedGraph(ReadOnlySpan<byte> inventory, JsonElement expected, int expectedRecordCount, string label)
    {
        var records = new Dictionary<ushort, byte[]>();
        ushort nextHandle = 0x6000;
        ushort Allocate(byte[] record)
        {
            ushort handle = nextHandle;
            nextHandle = checked((ushort)(nextHandle + 2));
            records.Add(handle, record);
            return handle;
        }
        ushort managedRoot = InventoryStorage.Decode(inventory, Allocate, out int consumed);
        Require(consumed == inventory.Length, $"Managed {label} inventory decoder left bytes after the native fixture.");
        var visited = new HashSet<ushort>();
        CompareNode(expected, managedRoot, 0, records, visited);
        Require(visited.Count == 8 && records.Count == expectedRecordCount,
            $"Managed {label} inventory graph ownership differs from native allocation count.");
    }

    static void CompareNode(JsonElement expected, ushort handle, ushort parent, Dictionary<ushort, byte[]> records, HashSet<ushort> visited)
    {
        Require(handle != 0 && visited.Add(handle) && records.ContainsKey(handle), "Managed inventory ownership is cyclic or missing.");
        byte[] raw = records[handle];
        bool container = (raw[9] & 0x80) != 0;
        Require(expected.GetProperty("container").GetBoolean() == container, "Managed inventory item/container classification differs from native import.");
        ushort nameHandle = Word(raw, 6);
        string? name = null;
        if (nameHandle != 0)
        {
            Require(records.ContainsKey(nameHandle), "Managed inventory custom name handle is missing.");
            byte[] text = records[nameHandle];
            int terminator = Array.IndexOf(text, (byte)0);
            Require(terminator >= 0, "Managed inventory custom name is not terminated.");
            name = Convert.ToHexStringLower(text.AsSpan(0, terminator));
        }
        JsonElement expectedName = expected.GetProperty("name");
        Require(expectedName.ValueKind == JsonValueKind.Null ? name is null : expectedName.GetString() == name,
            "Managed inventory custom name differs from native import.");

        byte[] normalized = raw.ToArray();
        normalized.AsSpan(6, 2).Clear();
        var children = new List<(int Slot, ushort Handle)>();
        if (container)
        {
            Require(Word(raw, 10) == parent, "Managed nested container parent handle differs from native import.");
            normalized.AsSpan(10, 2).Clear();
            int count = Word(raw, 36);
            for (int slot = 0; slot < count; slot++)
            {
                int offset = 43 + slot * 5;
                ushort child = Word(raw, offset);
                normalized.AsSpan(offset, 2).Clear();
                if (child != 0) children.Add((slot, child));
            }
        }
        else normalized[10] = (byte)((raw[10] & 15) * 17);
        Require(expected.GetProperty("record").GetString() == Convert.ToHexStringLower(normalized),
            "Managed imported inventory record differs from native instructions.");

        JsonElement expectedChildren = expected.GetProperty("contents");
        Require(expectedChildren.GetArrayLength() == children.Count, "Managed inventory slot ownership differs from native import.");
        for (int index = 0; index < children.Count; index++)
        {
            JsonElement edge = expectedChildren[index];
            Require(edge.GetProperty("slot").GetInt32() == children[index].Slot, "Managed inventory child slot differs from native import.");
            CompareNode(edge.GetProperty("item"), children[index].Handle, handle, records, visited);
        }
    }

    static void CheckSlice(JsonElement root, string entry, byte[] code, int start, int end, string expectedHash)
    {
        string actual = Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(start, end - start)));
        JsonElement slice = root.GetProperty("instructionSlices").EnumerateArray().Single(item => item.GetProperty("entry").GetString() == entry);
        Require(actual == expectedHash && slice.GetProperty("startOffset").GetInt32() == start &&
                slice.GetProperty("endOffsetExclusive").GetInt32() == end && slice.GetProperty("sha256").GetString() == actual,
            $"Episode II inventory instruction slice {entry} changed.");
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
