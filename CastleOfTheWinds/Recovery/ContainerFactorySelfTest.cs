using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ContainerFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int test = 0; test < 8192; test++)
        {
            ushort kind = test % 2 == 0 ? (ushort)15 : (ushort)16;
            ushort subtype = (ushort)((Rand() >> 16) % (kind == 15 ? 6u : 14u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 65 }[test % 5]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = ContainerFactoryRules.CreateEmpty(new(mode, subtype, kind, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "089e7be3a4fccd8c923d6f7e39471cd7b77ff1469f13ce68d0099904e4d435c5")
            throw new InvalidDataException("Container header records/RNG differ from original factory execution.");
        foreach (var request in new ShopItemRequest[] { new(4, 0, 16, 9), new(68, 0, 16, 9), new(5, 10, 16, 15), new(5, 11, 16, 15) })
        {
            uint random = 0x12345678; bool refused = false;
            try { ContainerFactoryRules.CreateEmpty(request, definitions, ref random); }
            catch (NotSupportedException error) when (error.Message.StartsWith("Native1070:0a9d", StringComparison.Ordinal)) { refused = true; }
            if (!refused || random != 0x12345678) throw new InvalidDataException("The original unreachable container filter must refuse without RNG mutation.");
        }
        Console.WriteLine("PASS episode-one container headers: 8,192 native complete records, subtype selection, fixed slots, capacity, flags, prices and RNG cases.");
    }
}
