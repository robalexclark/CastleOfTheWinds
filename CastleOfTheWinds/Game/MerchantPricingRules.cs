using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class MerchantPricingRules
{
    // Episode I 1088:1a74. Each product/addition wraps before its unsigned division.
    public static uint Buy(uint value, short markup, ushort playerLevel, ushort levelGrowth)
    {
        uint surcharge = unchecked(value * (uint)(int)markup) / 100;
        ushort factor = unchecked((ushort)(100 + (playerLevel - 1) * levelGrowth));
        return unchecked(unchecked(value + surcharge) * factor) / 100;
    }

    // Episode I 1070:2a9c, including the merchant-three cap omitted by the provisional decompilation.
    // CASTLE2 11:2a6e uses its own knowledge and value tables and caps shop 11.
    public static uint Sell(ReadOnlySpan<byte> item, ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> knowledge,
        ushort merchant, ushort playerLevel, ushort levelDiscount, bool episodeTwo = false)
    {
        if (item.Length < 10 || item[0] > 20 || definitions.Length < (episodeTwo ? 0x2bd0 : 0x2bfe) || knowledge.Length != 65536 || merchant > (episodeTwo ? 11 : 7))
            throw new ArgumentException("Expected a supported item, original builder definitions, knowledge data and merchant.");
        byte kind = item[0], subtype = item[1];
        int maximum = kind switch { 6 => 18, 7 => 11, 8 => 14, 9 => 9, _ => 256 };
        if (subtype >= maximum) throw new ArgumentOutOfRangeException(nameof(item));
        bool identified = (item[9] & 1) != 0;
        int knownOffset = kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
        bool known = identified || (episodeTwo ? EpisodeTwoItemKnowledgeRules.IsKnown(knowledge, kind, subtype) : knownOffset >= 0 && (knowledge[knownOffset + (subtype >> 3)] & (1 << (subtype & 7))) != 0);
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(item[2..]), offer;
        if (known)
        {
            ushort factor = unchecked((ushort)(60 - levelDiscount * playerLevel));
            offer = unchecked(value * factor) / 100;
        }
        else if (kind is >= 6 and <= 9)
        {
            int entry = kind switch { 6 => (episodeTwo ? 0x24ae : 0x24dc) + subtype * 10, 7 => 0x426 + subtype * 6,
                8 => (episodeTwo ? 0x1d84 : 0x1d50) + subtype * 6, _ => 0x1290 + subtype * 8 };
            offer = BinaryPrimitives.ReadUInt32LittleEndian(definitions[entry..]) / 5;
        }
        else offer = (uint)(BinaryPrimitives.ReadUInt16LittleEndian(definitions[((episodeTwo ? 0x2ba6 : 0x2bd4) + kind * 2)..]) >> 1);
        if (merchant == (episodeTwo ? 11 : 3) && (!identified || unchecked((int)value) <= 0 || offer >= 25)) return 25;
        return offer;
    }

    // Episode I 1088:0b2e. This is the stock-table weight, not an inferred boolean category list.
    // CASTLE2 14:0c2f indexes twelve rows from 00b2.
    public static byte AcceptanceWeight(ushort merchant, byte kind, ReadOnlySpan<byte> shopDefinitions, bool episodeTwo = false)
    {
        if (merchant > (episodeTwo ? 11 : 7) || kind > 21 || shopDefinitions.Length < (episodeTwo ? 0x1ba : 0x152)) throw new ArgumentOutOfRangeException(nameof(merchant));
        return merchant == (episodeTwo ? 11 : 3) ? kind == 18 ? (byte)0 : (byte)1 : shopDefinitions[(episodeTwo ? 0xb2 : 0xa2) + merchant * 22 + kind];
    }

    // Episode I 1088:0250. Default kinds retain the caller high return word.
    // 1088:0250 leaves caller DX intact only on its default branch.
    public static uint IdentificationFee(byte kind, ushort callerHighWord = 0) => kind switch
    {
        1 or 2 or 15 or 17 or 18 => 100,
        3 or 5 or 6 or 7 or 8 or 13 => 500,
        4 => 1000,
        9 or 10 or 11 or 12 or 14 or 16 => 200,
        _ => (uint)callerHighWord << 16 | unchecked((ushort)(kind - 1))
    };
}
