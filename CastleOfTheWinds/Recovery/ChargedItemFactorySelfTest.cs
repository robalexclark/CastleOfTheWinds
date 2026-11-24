using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ChargedItemFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int test = 0; test < 8192; test++)
        {
            ushort kind = test % 2 == 0 ? (ushort)3 : (ushort)4;
            ushort subtype = (ushort)((Rand() >> 16) % (kind == 3 ? 20u : 7u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 65 }[test % 5]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = ChargedItemFactoryRules.Create(new(mode, subtype, kind, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "9b580aa47163eed7db8e7bd04806ed3e20b98ca9541086e9a3f7b47dcca0111b")
            throw new InvalidDataException("Charged item records/RNG differ from original factory execution.");
        foreach (var request in new ShopItemRequest[]
        {
            new(3, 1, 3, 8), new(10, 1, 3, 8), new(12, 7, 3, 8),
            new(4, 0, 3, 0), new(4, 6, 3, 0), new(68, 15, 3, 0)
        })
        {
            uint random = 0x12345678; bool refused = false;
            try { ChargedItemFactoryRules.Create(request, definitions, ref random); }
            catch (NotSupportedException error) when (error.Message.StartsWith("Native1070:", StringComparison.Ordinal)) { refused = true; }
            if (!refused || random != 0x12345678)
                throw new InvalidDataException("The structurally nonterminating native charged selection must refuse atomically.");
        }
        Console.WriteLine("PASS episode-one charged-item factories: 8,192 native complete records, subtype selection, wrapped charge counts, prices, effects and RNG cases.");
    }
}
