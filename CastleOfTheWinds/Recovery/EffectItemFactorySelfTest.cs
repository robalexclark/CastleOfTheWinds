using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EffectItemFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int test = 0; test < 4096; test++)
        {
            ushort subtype = (ushort)(Rand() % 7), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 3, 65, 67 }[test % 7]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = EffectItemFactoryRules.Create(new(mode, subtype, 13, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "54ddff2b9aa3242f8e7810695fe7b675f593268b833b90235ea1702f86f726ea")
            throw new InvalidDataException("Kind-13 item records/RNG differ from original factory execution.");
        Console.WriteLine("PASS episode-one kind-13 factory: 4,096 native complete records, subtype/enchantment/effect selection and RNG cases.");
        seed = 0x12345678;
        for (int test = 0; test < 8192; test++)
        {
            ushort kind = test % 2 == 0 ? (ushort)10 : (ushort)11;
            ushort subtype = (ushort)(Rand() % (kind == 10 ? 3u : 7u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 3, 65, 67 }[test % 7]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = EffectItemFactoryRules.Create(new(mode, subtype, kind, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "8a6d0563ce4567629b91315795e707f76bc44b739a7116bf8d129ffa1d4eb019")
            throw new InvalidDataException("Kind-10/11 item records/RNG differ from original factory execution.");
        Console.WriteLine("PASS episode-one kind-10/11 factories: 8,192 native complete records, subtype/enchantment/effect selection and RNG cases.");
        seed = 0x12345678;
        for (int test = 0; test < 12288; test++)
        {
            ushort kind = (ushort)(7 + test % 3);
            ushort subtype = (ushort)(Rand() % (kind == 7 ? 11u : kind == 8 ? 14u : 9u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 3, 65, 67 }[test % 7]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = EffectItemFactoryRules.Create(new(mode, subtype, kind, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "78fd777b6eb798244e5a484d879815f25d29fa55c583dec6302999ee3e397a15")
            throw new InvalidDataException("Kind-7/8/9 item records/RNG differ from original factory execution.");
        Console.WriteLine("PASS episode-one kind-7/8/9 factories: 12,288 native complete records, enchantments, additional effects, price and RNG cases.");
        seed = 0x12345678;
        for (int test = 0; test < 8192; test++)
        {
            ushort kind = test % 2 == 0 ? (ushort)12 : (ushort)14;
            ushort subtype = (ushort)((Rand() >> 16) % (kind == 12 ? 8u : 10u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 3, 65, 67 }[test % 7]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = EffectItemFactoryRules.Create(new(mode, subtype, kind, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "1a3436818beedff5a25b93993facca9bd3febf8364bf26bf5738a00874f28d0c")
            throw new InvalidDataException("Kind-12/14 item records/RNG differ from original factory execution.");
        Console.WriteLine("PASS episode-one kind-12/14 factories: 8,192 native complete records, subtype rerolls, effects, flags, price and RNG cases.");
        seed = 0x12345678;
        for (int test = 0; test < 8192; test++)
        {
            ushort subtype = (ushort)((Rand() >> 16) % 11), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 3, 65, 67 }[test % 7]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = EffectItemFactoryRules.Create(new(mode, subtype, 5, level), definitions, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "3390b2ed88586eea44a523bd43c0a6ed13dfa5e4f11b47df0f9a8a3a1c82b6ef")
            throw new InvalidDataException("Kind-5 item records/RNG differ from original factory execution.");
        Console.WriteLine("PASS episode-one kind-5 factory: 8,192 native complete records, curses, price, additional effects and RNG cases.");
        foreach (var request in new ShopItemRequest[]
        {
            new(4, 0, 12, 0), new(6, 1, 12, 0), new(5, 7, 12, 0), new(13, 65535, 12, 0),
            new(5, 1, 13, 8), new(9, 6, 13, 8), new(4, 0, 13, 0), new(8, 0, 13, 0), new(68, 0, 13, 0)
        })
        {
            uint random = 0x12345678; bool refused = false;
            try { EffectItemFactoryRules.Create(request, definitions, ref random); }
            catch (NotSupportedException error) when (error.Message.StartsWith("Native1070:", StringComparison.Ordinal)) { refused = true; }
            if (!refused || random != 0x12345678)
                throw new InvalidDataException("A structurally nonterminating native accessory loop must refuse atomically.");
        }
        foreach (var request in new ShopItemRequest[] { new(0, 8, 12, 8), new(0, 7, 13, 8), new(4, 10, 14, 8) })
        {
            uint random = 0x12345678; bool refused = false;
            try { EffectItemFactoryRules.Create(request, definitions, ref random); }
            catch (ArgumentException) { refused = true; }
            if (!refused || random != 0x12345678)
                throw new InvalidDataException("Unmodified out-of-table accessory subtypes must retain validation.");
        }

    }
}
