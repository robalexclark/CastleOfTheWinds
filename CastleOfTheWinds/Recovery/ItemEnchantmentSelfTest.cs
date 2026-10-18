using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ItemEnchantmentSelfTest
{
    public static void Run()
    {
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var result = new byte[6];
        for (int test = 0; test < 8192; test++)
        {
            ushort mode = (ushort)Rand(), threshold = (ushort)Rand(), level = (ushort)Rand(); uint random = Rand();
            if (test < 4096)
            {
                mode = (ushort)(test % 16);
                threshold = new ushort[] { 0, 1, 2, 8, 16, 65535 }[test % 6];
                level = new ushort[] { 0, 1, 3, 7, 8, 16, 32768, 65535 }[test % 8];
            }
            var item = new byte[22];
            for (int i = 0; i < item.Length; i++) item[i] = (byte)Rand();
            if (test % 8 < 4) BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), new uint[] { 0, 4999, 5000, uint.MaxValue }[test % 8]);
            short strength = ItemEnchantmentRules.Apply(mode, threshold, level, item, ref random);
            hash.AppendData(item);
            BinaryPrimitives.WriteInt16LittleEndian(result, strength); BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(2), random); hash.AppendData(result);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "c5af23fb8bece35baf2a0f283f5a43efaddbac6749e5f2ff4ad982e8a33ed10a")
            throw new InvalidDataException("Item enchantment strength/value/flags/RNG differ from original 258e execution.");
        Console.WriteLine("PASS episode-one item enchantment: 8,192 native strength, price, flag preservation and RNG cases.");
    }
}
