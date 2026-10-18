using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class CurrencyFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int test = 0; test < 4096; test++)
        {
            int denomination = 1 + (int)(Rand() % 4); ushort level = (ushort)Rand(), priceLevel = (ushort)Rand(), discount = (ushort)Rand(); uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = CurrencyFactoryRules.Create(denomination, level, priceLevel, discount, definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "e1e5c511248c63a45e361ae4acdde2c1eb5280012aa81fb3eb003d08ff1bbf5f") throw new InvalidDataException("Random currency records/RNG differ from native factory execution.");
        Console.WriteLine("PASS episode-one currency factory: 4,096 native fixed-denomination coin record, scaling and RNG cases.");
        seed = 0x12345678;
        for (int test = 0; test < 4096; test++)
        {
            Rand(); ushort level = (ushort)Rand(), priceLevel = (ushort)Rand(), discount = (ushort)Rand(); uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = CurrencyFactoryRules.CreateRandom(32, level, priceLevel, discount, definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "0492c408fb3b400b6d7ec8dd14e3dc672299a7d46916bf18748866904804f577") throw new InvalidDataException("Random-denomination currency records/RNG differ from native factory execution.");
        Console.WriteLine("PASS episode-one currency factory: 4,096 native random-denomination coin record, scaling and RNG cases.");
    }
}
