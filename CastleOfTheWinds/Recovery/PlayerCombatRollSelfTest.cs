using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PlayerCombatRollSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] code = games[0].Data(games[0].Segments[18]); byte[] species = [7, 6, 51];
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int i = 0; i < 4096; i++)
        {
            var data = new byte[65536];
            foreach (var (offset, value) in new (int, int)[] { (0x4d04, i % 20), (0x4c60, i % 30), (0xa6, i % 5), (0x4d10, i * 17 % 301 - 150),
                (0x4d12, i % 31 - 15), (0x92, i % 5), (0x90, i % 12), (0x94, i % 7) })
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), unchecked((ushort)value));
            data[0x4d26] = (byte)((i >> 3) & 1);
            for (int row = 0; row < 4; row++)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4d70 + row * 6), (ushort)(1 << row * 3));
                data[0x4d72 + row * 6] = (byte)((i + row * 7) % 256); data[0x4d73 + row * 6] = (byte)((i + row * 11) % 256);
            }
            short defense = BinaryPrimitives.ReadInt16LittleEndian(code.AsSpan(0xbf + species[i % 3] * 18));
            ushort traits = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xcb + species[i % 3] * 18));
            uint random = unchecked(0x12345678u + (uint)i * 1234567);
            var hit = CombatRules.CheckPlayerHit(data, defense, traits, unchecked((sbyte)(i * 13)), random);
            digest.AppendData(new byte[] { hit.Hit ? (byte)1 : (byte)0 });
            var bytes = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(bytes, hit.RandomState); digest.AppendData(bytes);
            var damage = CombatRules.RollPlayerDamage(data, traits, hit.RandomState);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, damage.Amount); digest.AppendData(bytes.AsSpan(0, 2));
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, damage.RandomState); digest.AppendData(bytes);
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "ec280ba6e461459469ded2e189a77af6c43f9c26e6efedf44c046fce67a2f26e")
            throw new InvalidDataException($"Player hit/weapon damage differs from native1372/140c: {actual}.");
        byte[] speciesIds = EntityDataRecovery.ReadTemplates(games[0]).Keys.Order().ToArray();
        byte[] missTable = CombatDataRecovery.ReadPlayerNarratives(games[0], false), hitTable = CombatDataRecovery.ReadPlayerNarratives(games[0], true);
        byte[] weapons = games[0].Data(games[0].Segments[15]); var selected = new HashSet<ushort>();
        for (int i = 0; i < 8192; i++)
        {
            ushort traits = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xcd + speciesIds[i % speciesIds.Length] * 18));
            int kind = i % 19; byte weaponClass = kind == 18 ? (byte)2 : weapons[0x460 + kind * 13];
            bool hit = (i & 1) != 0;
            var choice = PlayerAttackNarrativeRules.Choose(hit, ((i >> 1) & 1) != 0, (short)(i % 31 - 5), weaponClass, traits,
                hit ? hitTable : missTable, unchecked(0x12345678u + (uint)i * 1234567));
            var bytes = new byte[6]; BinaryPrimitives.WriteUInt16LittleEndian(bytes, choice.Message); BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(2), choice.RandomState);
            digest.AppendData(bytes); selected.Add(choice.Message);
            byte[] text = System.Text.Encoding.Latin1.GetBytes(PlayerAttackTextRecovery.Read(games[0], choice.Message, speciesIds[i % speciesIds.Length]));
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)text.Length); digest.AppendData(bytes.AsSpan(0, 2)); digest.AppendData(text);
        }
        string narrative = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (narrative != "0a22e5f57837d5e953ed33b8498db986a00b154499fb8ccc4bd3ca79353d0e29" || selected.Count != 75)
            throw new InvalidDataException($"Player attack narrative selection/RNG differs from native340a/3148: {narrative}.");
        Console.WriteLine("PASS player attack narratives: 8,192 native choices/RNG states across all51 species,18 weapon types and unarmed, selecting75 original messages.");
        Console.WriteLine("PASS player combat rolls: 4,096 native hit/damage/RNG cases with source defense/traits, signed penalties, difficulty, dice and four conditional bonuses.");
    }
}
