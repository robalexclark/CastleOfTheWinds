using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class CreatureDamageSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] code = games[0].Data(games[0].Segments[18]);
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int cases = 0, immuneCases = 0, halvedCases = 0;
        foreach (byte species in EntityDataRecovery.ReadTemplates(games[0]).Keys.Order())
        {
            ushort traits = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc7 + species * 18));
            ushort secondary = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xc9 + species * 18));
            ushort vulnerable = BinaryPrimitives.ReadUInt16LittleEndian(code.AsSpan(0xcb + species * 18));
            for (ushort attack = 0; attack < 37; attack++)
            foreach (ushort damage in new ushort[] { 0, 1, 3, 100, 32768, 65535 })
            {
                bool immune = CreatureDamageRules.IsImmune(attack, traits, secondary);
                var modified = CreatureDamageRules.Modify(attack, damage, traits, vulnerable);
                var bytes = new byte[4]; bytes[0] = immune ? (byte)1 : (byte)0; BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(1), modified.Amount); bytes[3] = modified.Halved ? (byte)1 : (byte)0;
                digest.AppendData(bytes); cases++; if (immune) immuneCases++; if (modified.Halved) halvedCases++;
            }
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "b779ba065278316d8b25748ff03d6f8a45a4945cbebf5075a2fdebcf31b1c731" || cases != 11322 || immuneCases != 348 || halvedCases != 204)
            throw new InvalidDataException($"Creature damage modifiers differ from native1c7a/1d44: {actual}.");
        Console.WriteLine("PASS creature damage modifiers: 11,322 native cases across51 species/all37 attack types match immunity, halving and wrapped vulnerability arithmetic.");
    }
}
