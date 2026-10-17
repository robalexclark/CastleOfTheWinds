using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SpellLearningSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] original = StartingSpellRecovery.ReadTable(games[0]); byte[] states = [255, 254, 1];
        using var learnedHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); using var choiceHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int fullLearned = 0;
        for (int i = 0; i < 4096; i++)
        {
            byte[] table = original.ToArray(); var slots = new short[10];
            for (int j = 0; j < 36; j++)
            {
                table[j * 12 + 2] = (byte)(j / 3 + 1); table[j * 12 + 3] = unchecked((byte)(i * 7 + j * 13));
                table[j * 12 + 4] = i % 17 == 0 ? (j >= 32 ? (byte)255 : (byte)1) : states[(i + j) % 3];
            }
            for (int j = 0; j < 10; j++) slots[j] = j < i % 11 ? (short)j : (short)-1;
            ushort level = unchecked((ushort)(i * 73)); var choices = SpellLearningRules.Choices(table, level);
            var bytes = new byte[20]; BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)choices.Length); choiceHash.AppendData(bytes.AsSpan(0, 2)); choiceHash.AppendData(choices.Select(c => (byte)c).ToArray());
            var learned = SpellLearningRules.Learn(table, slots, i % 7 == 0 ? -1 : i % 36, level);
            learnedHash.AppendData(table);
            for (int j = 0; j < slots.Length; j++) BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(j * 2), slots[j]);
            learnedHash.AppendData(bytes); bytes[0] = learned.RefreshMenu ? (byte)1 : (byte)0; BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(1), learned.Message); BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(3), learned.NameId); learnedHash.AppendData(bytes.AsSpan(0, 5));
            if (i % 11 == 10 && learned.NewlyLearned) fullLearned++;
        }
        string learnedDigest = Convert.ToHexStringLower(learnedHash.GetHashAndReset()), choiceDigest = Convert.ToHexStringLower(choiceHash.GetHashAndReset());
        if (learnedDigest != "549c9f5753b49a70c2947298793e0aad0f3b7824990955c82712f1b304d4630e" || choiceDigest != "cf74db683ccef2bdc278a15232e23132fe1f50fde2da8f586461e6ebc026e0c5" || fullLearned != 151)
            throw new InvalidDataException($"General spell learning differs from native0000/066c: {learnedDigest}; choices {choiceDigest}.");
        Console.WriteLine("PASS general spell learning: 4,096 native choice/learning cases match all spell/slot bytes, repeated/disabled spells, automatic selection and151 full-shortcut-list learns.");
    }
}
