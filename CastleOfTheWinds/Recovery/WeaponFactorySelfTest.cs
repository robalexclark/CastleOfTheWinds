using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class WeaponFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int profile = 0; profile < 2; profile++)
        {
            seed = 0x12345678;
            for (int test = 0; test < 8192; test++)
            {
                uint subtypeRoll = Rand();
                ushort subtype = (ushort)((profile == 0 ? subtypeRoll : subtypeRoll >> 16) % 18), level = (ushort)Rand();
                ushort mode = profile == 0 ? new ushort[] { 0, 32, 64, 1, 3, 65, 67 }[test % 7] : (ushort)Rand(); uint random = Rand();
                if (profile == 0 && test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
                if (profile == 1 && test < 4096)
                {
                    mode = (ushort)(test % 128);
                    level = new ushort[] { 0, 1, 4, 7, 8, 14, 15, 24, 25, 32768, 65534, 65535 }[test % 12];
                }
                byte[] item = WeaponFactoryRules.Create(new(mode, subtype, 6, level), definitions, ref random);
                hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
            }
            string digest = Convert.ToHexStringLower(hash.GetHashAndReset());
            string expected = profile == 0 ? "8c432791bef7f03a84fc282edb09195a1c0499775ef4f6ec9a358ae14d3089b1" : "e4ee2f5370d665f3ac433d97697fa0e95de170dc63f8eb55a811d4c51c1e1f7f";
            if (digest != expected) throw new InvalidDataException($"Weapon records/RNG profile {profile} differs from original factory execution: {digest}.");
        }
        Console.WriteLine("PASS episode-one weapon factory: 16,384 native complete records and forced-mode/level boundaries, curses, distributed enchantments, special effects, price and RNG cases.");
    }
}
