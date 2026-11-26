using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EquipmentSelfTest
{
    public static void Run(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (14, 0x134c, 0x1522, "dd45cf69784cb48a3ceecc4591f8376e50e7d5db9dcec14e9efc74391632fbd6"),
            (14, 0x1956, 0x19b8, "99a691342b89cea5f7878b89a1b63ea8530116ba3e7a6dab6eb7a5baec0a6c6c"),
            (17, 0x070a, 0x147a, "c67c7d7426b451b90c524c3be7f3048e93af1a3ee949b8b24232c996b10045ab")];
        foreach (var range in ranges)
            Require(Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start))) == range.Hash, "Equipment source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(seed * 1664525 + 1013904223); return (int)((seed >> 8) % n); }
        string[] expected = ["b0d4dd1093e8fd186c3c4c0254621ea747064a24eeaaf4fe24790b7d64275a53", "6f4fcab506455720f57bd5041dd63be26d26d73d3ed7feca42f843ab19ec2aec"];
        byte[] player = new byte[65536], inventory = new byte[16], output = new byte[16];
        for (int mode = 0; mode < 2; mode++)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            for (int test = 0; test < 4096; test++)
            {
                ushort slot = (ushort)Rand(17); bool activate = Rand(2) != 0;
                var item = new byte[52]; for (int i = 0; i < item.Length; i++) item[i] = (byte)Rand(256);
                item[0] = (byte)(6 + Rand(6)); item[10] = (byte)Rand(5);
                for (int i = 0; i < 4; i++)
                    if (mode != 0)
                    {
                        int offset = 12 + i * 10;
                        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(offset));
                        BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(offset), (ushort)((flags & 0x7c00) | (Rand(2) == 0 ? 13 : 56)));
                    }
                for (int i = 0; i < 8; i++) player[i < 6 ? 0x90 + i : 0x4d0e + i - 6] = (byte)Rand(256);
                var effects = new List<EquipmentEffect>();
                var dispatched = mode == 0 ? item : item.ToArray();
                EquipmentRules.Process(slot, dispatched, activate, effect => { effects.Add(effect); return test % 3 != 0; });
                if (mode != 0)
                {
                    EquipmentRules.ApplyPlain(slot, item, player, inventory, activate);
                    Require(item.AsSpan().SequenceEqual(dispatched), "Effect application changed dispatch identification behavior.");
                }
                hash.AppendData(item); hash.AppendData(player.AsSpan(0x90, 6)); hash.AppendData(player.AsSpan(0x4d0e, 2));
                output[0] = (byte)effects.Count; hash.AppendData(output.AsSpan(0, 1));
                foreach (var effect in effects)
                {
                    ushort[] words = [effect.Kind, effect.Parameter, effect.Arg0, effect.Arg1, effect.Duration, effect.MessageMode, effect.Reverse, effect.Scheduled ? (ushort)1 : (ushort)0];
                    for (int i = 0; i < words.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(i * 2), words[i]);
                    hash.AppendData(output);
                }
            }
            Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == expected[mode], $"Equipment mode {mode} differs from original instructions.");
        }
        var unsupported = new byte[22]; unsupported[0] = 6; unsupported[8] = 0x81; unsupported[10] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(unsupported.AsSpan(12), 0x40f);
        var before = unsupported.ToArray(); var previousPlayer = player.ToArray();
        EquipmentRules.ApplyPlain(2, unsupported, player, inventory, true);
        Require(player.AsSpan().SequenceEqual(previousPlayer), "Native15 equipment epilogue changed player state.");
        unsupported = before.ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(unsupported.AsSpan(12), 0x478);
        before = unsupported.ToArray(); bool rejected = false;
        try { EquipmentRules.ApplyPlain(2, unsupported, player, inventory, true); } catch (NotSupportedException) { rejected = true; }
        Require(rejected && unsupported.AsSpan().SequenceEqual(before) && player.AsSpan().SequenceEqual(previousPlayer), "Unsupported equipment changed state.");
        unsupported[9] = 4;
        Require(EquipmentRules.CannotRemove(2, unsupported) && !EquipmentRules.CannotRemove(7, unsupported), "Curse/applicability gate differs.");
        string fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-1-equipment/oracle.json"));
        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllText(fixturePath));
        var nativeRow = fixture.RootElement.GetProperty("conditionalWeaponBonus");
        var conditional = new byte[22]; conditional[0] = 6; conditional[8] = 0x83; conditional[10] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(conditional.AsSpan(12), 0xc0e);
        BinaryPrimitives.WriteUInt16LittleEndian(conditional.AsSpan(16), 0x48);
        BinaryPrimitives.WriteUInt16LittleEndian(conditional.AsSpan(18), 0x1234);
        BinaryPrimitives.WriteUInt16LittleEndian(conditional.AsSpan(20), 0xabcd);
        Array.Clear(player); EquipmentRules.ApplyPlain(2, conditional, player, inventory, true);
        Require(BinaryPrimitives.ReadUInt16LittleEndian(player.AsSpan(0x4d26)) == nativeRow.GetProperty("count").GetUInt16() &&
            Convert.ToHexStringLower(player.AsSpan(0x4d70, 6)) == nativeRow.GetProperty("row").GetString(), "Conditional weapon row differs from native append fixture.");
        EquipmentRules.ApplyPlain(2, conditional, player, inventory, false);
        Require(BinaryPrimitives.ReadUInt16LittleEndian(player.AsSpan(0x4d26)) == 0, "Conditional weapon row was not removed.");
        Array.Clear(player); BinaryPrimitives.WriteUInt16LittleEndian(player.AsSpan(0x4d26), 3);
        Convert.FromHexString("080001000b00480002001600800003002100a00004002c00").CopyTo(player, 0x4d70);
        EquipmentRules.ApplyPlain(2, conditional, player, inventory, false);
        var nativeRemoval = fixture.RootElement.GetProperty("conditionalWeaponRemoval");
        Require(BinaryPrimitives.ReadUInt16LittleEndian(player.AsSpan(0x4d26)) == nativeRemoval.GetProperty("count").GetUInt16() &&
            Convert.ToHexStringLower(player.AsSpan(0x4d70, 24)) == nativeRemoval.GetProperty("table").GetString(), "Conditional weapon row removal differs from native compaction fixture.");
        JsonElement dispatcher = fixture.RootElement.GetProperty("conditionalWeaponDispatcher");
        JsonElement nativeEquip = dispatcher.GetProperty("append"), nativeUnequip = dispatcher.GetProperty("removal");
        Require(nativeEquip.GetProperty("count").GetUInt16() == 1 && nativeEquip.GetProperty("row").GetString() == nativeRow.GetProperty("row").GetString() &&
            nativeEquip.GetProperty("events")[0][0].GetUInt16() == 14 && nativeUnequip.GetProperty("count").GetUInt16() == 0 &&
            nativeUnequip.GetProperty("table").GetString() == new string('0', 48) && nativeUnequip.GetProperty("events")[0][0].GetUInt16() == 14,
            "Complete native item equip/unequip dispatch did not apply the conditional weapon effect.");
        var weightEffect = new byte[22]; weightEffect[0] = 6; weightEffect[8] = 3; weightEffect[10] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(weightEffect.AsSpan(12), 0xc39);
        foreach (uint weight in new[] { 0u, 1u, 0xfffffff0u, 0xffffffffu })
        {
            BinaryPrimitives.WriteUInt32LittleEndian(inventory.AsSpan(12), weight);
            EquipmentRules.ApplyPlain(2, weightEffect, player, inventory, true);
            Require(BinaryPrimitives.ReadUInt32LittleEndian(inventory.AsSpan(12)) == unchecked(weight + 20_000), "Native weight effect equip delta differs.");
            EquipmentRules.ApplyPlain(2, weightEffect, player, inventory, false);
            Require(BinaryPrimitives.ReadUInt32LittleEndian(inventory.AsSpan(12)) == weight, "Native weight effect unequip delta differs.");
        }
        CheckPublicRingAndBootChoices(games[0]);
        CheckFixedEquipmentToHand(games[0]);
        Console.WriteLine("PASS episode-one equipment: native dispatch/identification, immediate weapon/defense and conditional weapon rows, plus original-factory rings/boots through explicit public slots, native removal timing and save/load.");
    }
    static void CheckFixedEquipmentToHand(NeImage image)
    {
        for (int difficulty = 0; difficulty < 4; difficulty++)
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new EquipmentClock());
            ItemStore.Put(session.Data, 0x4c60, (ushort)difficulty);
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
            uint random = ItemStore.Read32(session.Data, 0x4eb2);
            ushort ring = new GeneratedItemFactory(items, image, session.Data.ToArray()).Create(new(2,1,13,8), ref random);
            Require(items.Append(items.PlayerSlot(13), ring), "Transfer ring setup failed.");
            ItemStore.Put32(session.Data, 0x4eb2, random);
            ushort defense = ItemStore.Word(session.Data, 0x4d0e);
            var equipped = session.Equip(ring, 8);
            ushort[] bag = items.Contents(items.PlayerSlot(13));
            var held = session.TransferItem(ring, "hand");
            Require(held.Clock == equipped.Clock + 50 && items.PlayerSlot(8) == 0 && items.PlayerSlot(7) == ring &&
                ItemStore.Word(session.Data, 0x4d0e) == defense && items.Contents(items.PlayerSlot(13)).SequenceEqual(bag),
                "Fixed equipment transfer used a temporary bag, retained its bonus or charged extra time.");
            var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider: new EquipmentClock());
            Require(restored.Snapshot().Equipment.Single(slot => slot.Slot == 7).Name == held.Equipment.Single(slot => slot.Slot == 7).Name &&
                restored.Snapshot().Equipment.Single(slot => slot.Slot == 8).Handle == 0 &&
                ItemStore.Word(restored.Data, 0x4d0e) == defense && restored.Snapshot().Clock == held.Clock,
                "Save/load lost the directly held equipment or restored its removed bonus.");
            Require(held.Equipment.Single(slot => slot.Slot == 7).EquipmentSlots!.Contains((ushort)3) && held.Equipment.Single(slot => slot.Slot == 7).EquipmentSlots!.Contains((ushort)8),
                "Held ring did not expose its native empty equipment positions.");
            var worn = session.TransferItem(ring, "equipment", 3);
            ushort bonus = ItemStore.Word(items.Record(ring), 16);
            Require(worn.Clock == held.Clock + 50 && items.PlayerSlot(7) == 0 && items.PlayerSlot(3) == ring &&
                ItemStore.Word(session.Data, 0x4d0e) == defense + bonus,
                "Hand-to-equipment did not activate once after insertion at native fixed-source cost.");
            var moved = session.TransferItem(ring, "equipment", 8);
            Require(moved.Clock == worn.Clock + 50 && items.PlayerSlot(3) == 0 && items.PlayerSlot(8) == ring &&
                ItemStore.Word(session.Data, 0x4d0e) == defense + bonus && items.Contents(items.PlayerSlot(13)).SequenceEqual(bag),
                "Ring-position transfer used the bag, duplicated its effect or charged two actions.");
            Require(session.TransferItem(ring, "equipment", 8).Clock == moved.Clock,
                "Same-slot transfer charged time.");
        }
    }
    static void CheckPublicRingAndBootChoices(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new EquipmentClock());
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        ItemStore Store(OpeningGameSession current) => (ItemStore)typeof(OpeningGameSession).GetField("items", fields)!.GetValue(current)!;
        var items = Store(session);
        var factory = new GeneratedItemFactory(items, image, session.Data.ToArray());
        uint random = ItemStore.Read32(session.Data, 0x4eb2);
        ushort Add(ushort mode, ushort kind, ushort subtype)
        {
            ushort handle = factory.Create(new(mode, subtype, kind, 8), ref random);
            Require(items.Append(items.PlayerSlot(13), handle), "Original ring/boot factory item did not fit the bag.");
            return handle;
        }
        ushort first = Add(2, 13, 1), second = Add(2, 13, 1);
        Add(0, 14, 6); Add(0, 14, 5);
        Add(65, 9, 5); Add(65, 9, 6);
        ItemStore.Put32(session.Data, 0x4eb2, random);
        // Prepared original-factory component input, saved at the normal phase1 start; not a campaign checkpoint.
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "equipment-ring-boots.sav"), session.EncodeApplicationSave());
        }
        ushort defense = ItemStore.Word(session.Data, 0x4d0e);
        ushort firstBonus = ItemStore.Word(items.Record(first), 16), secondBonus = ItemStore.Word(items.Record(second), 16);
        uint clock = session.Snapshot().Clock;
        var right = session.Equip(first, 8);
        Require(right.Equipment.Single(slot => slot.Slot == 8).Handle == first &&
                right.Equipment.Single(slot => slot.Slot == 3).Handle == 0 && right.Clock == clock + 100 &&
                ItemStore.Word(session.Data, 0x4d0e) == defense + firstBonus,
            "Explicit ring slot8 was ignored or its native defense/time changed.");
        var both = session.Equip(second, 3);
        Require(both.Equipment.Single(slot => slot.Slot == 3).Handle == second && both.Clock == clock + 200 &&
                ItemStore.Word(session.Data, 0x4d0e) == defense + firstBonus + secondBonus,
            "The second native ring did not retain both slots and additive defense.");
        session = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), 0x12345678, new EquipmentClock());
        items = Store(session);
        var resumed = session.Snapshot();
        Require(resumed.Clock == both.Clock && resumed.Health == both.Health && resumed.Mana == both.Mana &&
                resumed.Equipment.Select(slot => (slot.Slot, slot.Name)).SequenceEqual(both.Equipment.Select(slot => (slot.Slot, slot.Name))) &&
                ItemStore.Word(session.Data, 0x4d0e) == defense + firstBonus + secondBonus,
            "Save/load lost equipped ring slots, names or derived stats.");
        var one = session.Unequip(8);
        Require(one.Clock == resumed.Clock + 50 && one.Equipment.Single(slot => slot.Slot == 8).Handle == 0 &&
                ItemStore.Word(session.Data, 0x4d0e) == defense + secondBonus,
            "Ring removal did not reverse only its effect and charge the native50.");
        var none = session.Unequip(3);
        Require(none.Clock == one.Clock + 50 && ItemStore.Word(session.Data, 0x4d0e) == defense,
            "The second ring removal did not restore baseline defense and native time.");
        ushort Boots(byte subtype) => session.Snapshot().Bag.Single(entry => items.Record(entry.Handle)[0] == 14 && items.Record(entry.Handle)[1] == subtype).Handle;
        ushort speed = ItemStore.Word(session.Data, 0x4d14);
        var fast = session.Equip(Boots(6), 9);
        Require(ItemStore.Word(session.Data, 0x4d14) == speed + 25 && fast.Clock == none.Clock + 80,
            "Native speed boots did not affect the equip caller's post-effect time.");
        var slower = session.Unequip(9);
        Require(ItemStore.Word(session.Data, 0x4d14) == speed && slower.Clock == fast.Clock + 50,
            "Native boots removal used the old speed or a100-time bag-list cost.");
        var cursed = session.Equip(Boots(5), 9);
        byte[] cursedData = session.Data.ToArray();
        var cursedRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var refused = session.Unequip(9);
        Require(refused.Message == OriginalTextRecovery.Read(image, 0x28d) && refused.Clock == cursed.Clock &&
                !refused.Equipment.Single(slot => slot.Slot == 9).CanRemove && session.Data.SequenceEqual(cursedData) &&
                session.ItemRecords.Count == cursedRecords.Count && cursedRecords.All(pair => session.ItemRecords[pair.Key].SequenceEqual(pair.Value)),
            "Native cursed-boot removal did not preserve state and return its28d notice.");
        foreach (byte subtype in new byte[] { 5, 6 })
        {
            ushort helmet = session.Snapshot().Bag.Single(entry => items.Record(entry.Handle)[0] == 9 && items.Record(entry.Handle)[1] == subtype).Handle;
            ushort before = ItemStore.Word(session.Data, 0x4d0e);
            Require(session.Snapshot().Bag.Single(entry => entry.Handle == helmet).EquipmentSlots!.Contains((ushort)12),
                "Original helmet90/97 was hidden from equipment choices.");
            _ = session.Equip(helmet, 12);
            Require(items.PlayerSlot(12) == helmet && ItemStore.Word(session.Data, 0x4d0e) == before + 9,
                "Original helmet no-op prevented its real protection effect.");
            _ = session.Unequip(12);
            Require(items.PlayerSlot(12) == 0 && ItemStore.Word(session.Data, 0x4d0e) == before,
                "Original helmet removal failed to reverse protection.");
        }
    }
    sealed class EquipmentClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
