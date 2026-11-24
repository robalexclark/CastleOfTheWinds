using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ConsumableItemFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]), spells = StartingSpellRecovery.ReadTable(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int test = 0; test < 8192; test++)
        {
            ushort kind = test % 2 == 0 ? (ushort)1 : (ushort)2;
            ushort subtype = (ushort)((Rand() >> 16) % (kind == 1 ? 43u : 39u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 65 }[test % 5]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = ConsumableItemFactoryRules.Create(new(mode, subtype, kind, level), definitions, spells, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "f527a8a7179163ad52dcbf05815919c25c2b9c41c91acb068a29a7d691b3b111")
            throw new InvalidDataException("Consumable item records/RNG differ from original factory execution.");
        Console.WriteLine("PASS episode-one consumable-item factories: 8,192 native complete records, subtype selection, spell selection and timed reversal pairs, prices, effects and RNG cases.");
        seed = 0x12345678;
        for (int test = 0; test < 8192; test++)
        {
            Rand(); ushort subtype = test % 2 == 0 ? (ushort)1 : (ushort)0, level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 64, 1, 65 }[test % 5]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            uint mask = (random ^ unchecked((uint)test * 2654435761)) & 0xfffffffe;
            for (int spell = 0; spell < 32; spell++) spells[spell * 12 + 4] = (mask & (1u << spell)) != 0 ? (byte)0xfe : (byte)0;
            byte[] item = ConsumableItemFactoryRules.Create(new(mode, subtype, 2, level), definitions, spells, ref random);
            hash.AppendData(item); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "4372b3f524222d77b2829003cdb56c6e836795fa782e188a8b66a2fd4e690f5e")
            throw new InvalidDataException("Spell-item availability selection differs from original factory execution.");
        for (int spell = 0; spell < 32; spell++) spells[spell * 12 + 4] = 0xfe;
        uint guarded = 0x12345678; bool rejected = false;
        try { ConsumableItemFactoryRules.Create(new(64, 1, 2, 0), definitions, spells, ref guarded); }
        catch (ArgumentException) { rejected = true; }
        if (!rejected || guarded != 0x12345678) throw new InvalidDataException("Unavailable spell selection must reject without changing RNG.");
        Console.WriteLine("PASS spell-item availability: 8,192 native live-table selection cases and nonterminating-table rejection without RNG mutation.");
        CheckSpellLearningProducers(games[0], definitions, StartingSpellRecovery.ReadTable(games[0]));
        CheckNonterminatingNativeModes(definitions, spells);
    }

    static void CheckNonterminatingNativeModes(byte[] definitions, byte[] spells)
    {
        foreach (var request in new ShopItemRequest[]
        {
            new(3, 1, 1, 8), new(10, 1, 1, 8), new(3, 1, 2, 8),
            new(4, 0, 1, 0), new(4, 6, 1, 0), new(68, 6, 1, 0)
        })
        {
            uint random = 0x12345678; bool refused = false;
            try { ConsumableItemFactoryRules.Create(request, definitions, spells, ref random); }
            catch (NotSupportedException error) when (error.Message.StartsWith("Native1070:", StringComparison.Ordinal)) { refused = true; }
            if (!refused || random != 0x12345678)
                throw new InvalidDataException("The structurally nonterminating native selection must refuse atomically.");
        }
    }

    static void CheckSpellLearningProducers(NeImage image, byte[] definitions, byte[] spells)
    {
        List<(byte Kind, byte Subtype)> producers = [];
        void Check(byte[] item)
        {
            for (int i = 0; i < (item[10] & 15); i++)
                if ((BinaryPrimitives.ReadUInt16LittleEndian(item.AsSpan(12 + i * 10)) & 0x3ff) == 0x68)
                    producers.Add((item[0], item[1]));
        }
        uint random = 0x68123456;
        for (ushort kind = 1; kind <= 2; kind++)
            for (ushort subtype = 0; subtype < (kind == 1 ? 43 : 39); subtype++)
                Check(ConsumableItemFactoryRules.Create(new(64, subtype, kind, 20), definitions, spells, ref random));
        for (ushort kind = 5; kind <= 14; kind++)
        {
            ushort count = kind switch { 5 or 7 => 11, 8 => 14, 9 => 9, 10 => 3, 12 => 8, 14 => 10, _ => 7 };
            if (kind == 6) continue;
            for (ushort subtype = 0; subtype < count; subtype++)
                Check(EffectItemFactoryRules.Create(new(64, subtype, kind, 20), definitions, ref random));
        }
        for (ushort kind = 3; kind <= 4; kind++)
            for (ushort subtype = 0; subtype < (kind == 3 ? 20 : 7); subtype++)
                Check(ChargedItemFactoryRules.Create(new(64, subtype, kind, 20), definitions, ref random));
        for (ushort subtype = 0; subtype < 18; subtype++)
            Check(WeaponFactoryRules.Create(new(64, subtype, 6, 20), definitions, ref random));
        if (!producers.SequenceEqual([(Kind: (byte)2, Subtype: (byte)1)]))
            throw new InvalidDataException("Spell-learning effect producers are not fully accounted for in Episode I item factories.");
        Console.WriteLine("PASS Episode I spell-learning producer audit: all consumable, effect, charged and weapon factory subtypes reduce to kind2/subtype1.");
    }
}
