using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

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
        var before = unsupported.ToArray(); var previousPlayer = player.ToArray(); bool rejected = false;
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
        Console.WriteLine("PASS episode-one equipment: 4,096 native dispatch/identification, 4,096 immediate weapon/defense cases, and native conditional weapon-row append/removal through the equipment dispatcher.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
