using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoEquipmentTransferSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-equipment-transfer-core-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(games[1].Sha256 == root.GetProperty("sourceSha256").GetString(), "C2 equipment-transfer fixture source changed.");
        foreach (JsonElement slice in root.GetProperty("instructionSlices").EnumerateArray())
        {
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 equipment-transfer helper changed.");
        }

        JsonElement input = root.GetProperty("input");
        var world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(input);
        var items = new ItemStore(world, games[1]);
        byte[] weapon = Convert.FromHexString(input.GetProperty("itemHex").GetString()!);
        ushort handle = items.Allocate(weapon);
        ushort bag = items.PlayerSlot(13);
        Require(handle == input.GetProperty("itemHandle").GetUInt16() && bag == input.GetProperty("bagHandle").GetUInt16() &&
                items.PlayerHandle == input.GetProperty("playerHandle").GetUInt16(), "C2 transfer setup handles changed.");

        JsonElement stages = root.GetProperty("stages");
        Require(stages.GetArrayLength() == 5, "C2 transfer fixture stage count changed.");
        MatchStage(0, "bag-append", () => Require(items.Append(bag, handle), "C2 checked bag append refused the captured item."));
        MatchStage(1, "bag-remove", () => items.Remove(bag, handle));
        MatchStage(2, "root-insert", () => Require(items.InsertPlayer(2, handle), "C2 checked root slot insertion refused the captured weapon."));
        MatchStage(3, "activated", () => EpisodeTwoEquipmentEffectRules.ApplyItemEffects(world.Player.Data, 2, items.Record(handle), true));
        MatchStage(4, "unequipped", () =>
        {
            items.Remove(items.PlayerHandle, handle);
            Require(items.Append(bag, handle), "C2 checked bag restore refused the captured weapon.");
            EpisodeTwoEquipmentEffectRules.ApplyItemEffects(world.Player.Data, 2, items.Record(handle), false);
        });
        Require(stages.GetArrayLength() == 5 && Convert.ToHexStringLower(HashStages(stages)) == root.GetProperty("resultsSha256").GetString(),
            "C2 equipment-transfer stage digest changed.");
        Console.WriteLine("PASS episode-two equipment transfer core: native bag/root append, removal and slot insertion plus both effect callbacks match five gameplay-data/retained-heap snapshots.");

        MatchPlayerEquipmentSlots(games[1]);

        void MatchStage(int index, string name, Action operation)
        {
            JsonElement expected = stages[index];
            Require(expected.GetProperty("name").GetString() == name, "C2 equipment-transfer stage order changed.");
            operation();
            JsonElement state = expected.GetProperty("state");
            byte[] expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            if (!world.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)))
            {
                int offset = Enumerable.Range(0, 0x6000).First(index => world.Player.Data[index] != expectedData[index]);
                throw new InvalidDataException($"C2 equipment-transfer {name} data differs at DS:{offset:x4}: managed={world.Player.Data[offset]:x2}, native={expectedData[offset]:x2}.");
            }
            JsonElement allocations = state.GetProperty("allocations");
            Require(items.Records.Count == allocations.GetArrayLength(), $"C2 equipment-transfer {name} heap count differs from native.");
            foreach (JsonElement allocation in allocations.EnumerateArray())
            {
                ushort key = allocation.GetProperty("handle").GetUInt16();
                byte[] expectedRecord = Convert.FromHexString(allocation.GetProperty("hex").GetString()!);
                if (!items.Records.TryGetValue(key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(expectedRecord))
                {
                    int offset = actual is null ? -1 : Enumerable.Range(0, Math.Min(actual.Length, expectedRecord.Length)).FirstOrDefault(index => actual[index] != expectedRecord[index], -1);
                    throw new InvalidDataException($"C2 equipment-transfer {name} record {key:x4} differs at {offset}: managed={Convert.ToHexStringLower(actual ?? [])}, native={Convert.ToHexStringLower(expectedRecord)}.");
                }
            }
        }
    }

    static void MatchPlayerEquipmentSlots(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-player-equipment-slots-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement slots = fixture.RootElement.GetProperty("slots");
        ushort[] typedSlots = [0, 1, 3, 5, 6, 8, 9, 10, 11, 12];
        byte[] kinds = [7, 10, 13, 8, 11, 13, 14, 5, 12, 9];
        Require(slots.GetArrayLength() == 13, "C2 player slot oracle must cover all thirteen root equipment slots.");
        for (int index = 0; index < slots.GetArrayLength(); index++)
        {
            JsonElement slot = slots[index];
            byte[] descriptor = Convert.FromHexString(slot.GetProperty("descriptor").GetString()!);
            HashSet<byte> nativeKinds = slot.GetProperty("acceptedKinds").EnumerateArray().Select(value => value.GetByte()).ToHashSet();
            for (byte kind = 0; kind < 22; kind++)
            {
                bool nativeAccepts = nativeKinds.Contains(kind);
                bool managedAccepts = InventorySlotRules.Check(index,
                    new InventorySlot(descriptor[0], descriptor[2], false), kind, descriptor[2],
                    false, null, false, 0).Allowed;
                Require(managedAccepts == nativeAccepts,
                    $"C2 native player slot {index} kind {kind} admission differs from the managed rule.");
            }
        }
        for (int index = 0; index < typedSlots.Length; index++)
        {
            JsonElement slot = slots[typedSlots[index]];
            byte[] descriptor = Convert.FromHexString(slot.GetProperty("descriptor").GetString()!);
            byte kind = kinds[index];
            Require(descriptor[0] == kind && slot.GetProperty("acceptedKinds").EnumerateArray().Any(value => value.GetByte() == kind),
                $"C2 native player slot {typedSlots[index]} no longer accepts its recorded equipment kind {kind}.");
            InventoryEntry managed = InventorySlotRules.Check(typedSlots[index],
                new InventorySlot(descriptor[0], descriptor[2], false), kind, descriptor[2],
                false, null, false, 0);
            Require(managed.Allowed, $"Managed C2 slot validation refused native equipment kind {kind} in slot {typedSlots[index]}.");
        }
        foreach ((int slotIndex, byte kind) in new[] { (2, (byte)6), (4, (byte)15) })
        {
            byte[] descriptor = Convert.FromHexString(slots[slotIndex].GetProperty("descriptor").GetString()!);
            Require(slots[slotIndex].GetProperty("acceptedKinds").EnumerateArray().Any(value => value.GetByte() == kind) &&
                    InventorySlotRules.Check(slotIndex, new InventorySlot(descriptor[0], descriptor[2], false),
                        kind, 0, false, null, false, 0).Allowed,
                $"C2 native slot {slotIndex} no longer accepts equipment kind {kind}.");
        }

        string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-generator-oracle.json.gz"));
        using var constructorFile = File.OpenRead(constructorPath);
        using var constructorGzip = new GZipStream(constructorFile, CompressionMode.Decompress);
        using JsonDocument constructor = JsonDocument.Parse(constructorGzip);
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor.RootElement);
        var items = new ItemStore(world, image);
        ushort bag = items.PlayerSlot(13);
        ushort equippedAmulet = items.PlayerSlot(10);
        if (equippedAmulet != 0)
        {
            items.Remove(items.PlayerHandle, equippedAmulet);
            Require(items.Append(bag, equippedAmulet), "C2 equipment-slot test could not clear its occupied amulet destination.");
        }
        var equipmentHandles = new Dictionary<byte, ushort>();
        byte[] equipmentKinds = [5, 12, 13, 14, 15];
        foreach (byte kind in equipmentKinds)
        {
            byte[] item = new byte[22]; item[0] = kind;
            ushort handle = items.Allocate(item);
            Require(items.Append(bag, handle), $"C2 equipment kind {kind} did not fit the captured bag.");
            equipmentHandles.Add(kind, handle);
        }
        var mapHandles = world.ObjectHandles.Values.ToHashSet();
        world = world with { Player = world.Player with { Items = items.Records.Where(pair => !mapHandles.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSessionSnapshot snapshot = session.Snapshot();
        ushort[][] targets = [[10], [11], [3, 8], [9], [4]];
        for (int index = 0; index < equipmentKinds.Length; index++)
        {
            byte kind = equipmentKinds[index];
            ItemView view = snapshot.Bag.Single(item => item.Handle == equipmentHandles[kind]);
            Require(view.EquipmentSlots is { } offered && offered.SequenceEqual(targets[index]),
                $"C2 equipment kind {kind} UI did not offer its native destination slot(s).");
        }
        Require((snapshot.Equipment ?? []).Where(gear => gear.Slot is 3 or 8).Select(gear => gear.Label)
                    .SequenceEqual(new[] { "Ring (slot 3)", "Ring (slot 8)" }),
            "C2 two ring destinations are not distinguishable in the equipment list.");
        ushort ringHandle = equipmentHandles[13];
        _ = session.Equip(ringHandle, 8);
        Require(new ItemStore(session.World, image).PlayerSlot(8) == ringHandle,
            "C2 explicit ring-slot Equip did not occupy the selected native slot.");
        Console.WriteLine("PASS C2 player equipment slots: all 286 native slot-kind admissions and recovered equipment destinations match.");
    }

    static byte[] HashStages(JsonElement stages)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[4];
        foreach (JsonElement stage in stages.EnumerateArray())
        {
            hash.AppendData(Encoding.UTF8.GetBytes(stage.GetProperty("name").GetString()!));
            JsonElement state = stage.GetProperty("state");
            hash.AppendData(Convert.FromHexString(state.GetProperty("dataSegment").GetString()!));
            foreach (JsonElement allocation in state.GetProperty("allocations").EnumerateArray())
            {
                ushort handle = allocation.GetProperty("handle").GetUInt16();
                byte[] raw = Convert.FromHexString(allocation.GetProperty("hex").GetString()!);
                BinaryPrimitives.WriteUInt16LittleEndian(header, handle);
                BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)raw.Length));
                hash.AppendData(header);
                hash.AppendData(raw);
            }
        }
        return hash.GetHashAndReset();
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
