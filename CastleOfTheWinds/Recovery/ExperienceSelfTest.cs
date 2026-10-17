using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ExperienceSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] code = games[0].Data(games[0].Segments[18]), species = EntityDataRecovery.ReadTemplates(games[0]).Keys.Order().ToArray(), data = new byte[65536];
        void Word(int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), unchecked((ushort)value));
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var bytes = new byte[4];
        for (int i = 0; i < 4096; i++)
        {
            ushort basis = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc3 + species[i % species.Length] * 18));
            ushort award = ExperienceRules.KillAward(basis, (ushort)(i % 257), (ushort)(i % 37));
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, award); digest.AppendData(bytes.AsSpan(0, 2));
            uint threshold = ExperienceRules.Threshold((ushort)(i % 40), (ushort)(i % 257), (ushort)(i % 29));
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, threshold); digest.AppendData(bytes);
            bool capped = i % 2 == 1; Word(0x4d04, capped ? 29 : 1); Word(0x4c60, 1); Word(0xae, 0);
            uint current = capped ? unchecked(i % 4 == 1 ? 0xffffff00u + (uint)i * 1000 : 0xffff0000u + (uint)i * 10) : (uint)(i % 8);
            ushort addition = (ushort)(capped ? i % 500 : i % 8);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4d06), current); BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4d0a), (uint)(i * 12345));
            ExperienceRules.AwardWithoutLevelUp(data, addition); digest.AppendData(data.AsSpan(0x4d06, 8));
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "a6ff039c3f899907a59382abe66fbde7e9bf75cd3437c887e197efbaff96fc63") throw new InvalidDataException($"Experience award/threshold/current-best differs from native: {actual}.");
        for (int i = 0; i < 4096; i++)
        {
            data[0x4cee] = (byte)i; data[0x4ced] = unchecked((byte)(i * 73));
            Word(0x4cfc, i * 97); Word(0x4cfe, i * 131); Word(0x4d00, i * 19); Word(0x4d02, i * 53); Word(0x4d04, 1 + i % 29);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4eb2), unchecked(0x12345678u + (uint)i * 1234567));
            ExperienceRules.GainLevelStatistics(data); digest.AppendData(data.AsSpan(0x4cfc, 10)); digest.AppendData(data.AsSpan(0x4eb2, 4));
        }
        string growth = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (growth != "e53e01b9de99727930735d8ccd6eb8be9a1da4274e39c2c9326a69264601adc8") throw new InvalidDataException($"Level statistics/RNG differ from native1398: {growth}.");
        byte[] choiceCosts = [255, 254, 1, 2, 3]; int offered = 0;
        for (int i = 0; i < 4096; i++)
        {
            var spells = new byte[432];
            for (int j = 0; j < 36; j++)
            {
                spells[j * 12 + 2] = (byte)(i % 7 == 0 && j == 1 ? 99 : j / 3 + 1);
                spells[j * 12 + 4] = i % 13 == 0 ? (j >= 32 ? (byte)255 : (byte)1) : i % 11 == 0 ? (j == 31 ? (byte)255 : (byte)1) : choiceCosts[(i + j) % 5];
            }
            bool choice = StartingSpellRules.HasLevelUpChoice(spells, (ushort)(2 + i % 29));
            digest.AppendData(new byte[] { choice ? (byte)1 : (byte)0 }); if (choice) offered++;
        }
        string choices = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (choices != "5ab16ef75826de5f640edd449dc9068930b4560cf3bb23da32891780ff01bdc5" || offered != 3053)
            throw new InvalidDataException($"Level-up spell-choice gate differs from native1398: {choices}.");
        byte[] costStates = [255, 254, 1, 200];
        for (int i = 0; i < 4096; i++)
        {
            var spells = new byte[432];
            for (int k = 0; k < spells.Length; k++) spells[k] = unchecked((byte)(i * 7 + k * 13));
            for (int j = 0; j < 36; j++) spells[j * 12 + 4] = costStates[(i + j) % 4];
            StartingSpellRules.RefreshLearnedCosts(spells, unchecked((ushort)(i * 73))); digest.AppendData(spells);
        }
        string costs = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (costs != "6c62deaa0782db7d814757f7cf08e31c03b4fad3296efc5303c23c17e483d3dd") throw new InvalidDataException($"Learned spell costs differ from native3914: {costs}.");
        Console.WriteLine("PASS learned spell costs: 4,096 native36-record refreshes preserve unknown/disabled entries and exact signed-byte rounding/wrapping.");
        Console.WriteLine("PASS level-up spell gate: 4,096 native decisions match tier cutoff, unknown/disabled costs and the32-record scan boundary.");
        Console.WriteLine("PASS level growth: 4,096 native health/mana/level/RNG cases, signed attributes and16-bit stat wrapping.");
        Console.WriteLine("PASS experience: 4,096 native kill awards,32-bit thresholds, addition/carry and signed current-best comparisons without level-up.");
    }
}
