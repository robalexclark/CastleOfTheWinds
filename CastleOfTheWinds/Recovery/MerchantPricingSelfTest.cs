using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class MerchantPricingSelfTest
{
    public static void Run(NeImage[] games)
    {
        var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); var shopDefinitions = games[0].Data(games[0].Segments[17]);
        var knowledge = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]).Player.Data;
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var output = new byte[13];
        for (int test = 0; test < 8192; test++)
        {
            byte kind = (byte)((Rand() >> 8) % 21); int count = kind switch { 6 => 18, 7 => 11, 8 => 14, 9 => 9, _ => 256 };
            byte subtype = (byte)((Rand() >> 8) % count), flags = (byte)(Rand() >> 8); uint value = Rand();
            ushort level = (ushort)Rand(), growth = (ushort)Rand(); short markup = (short)Rand(); ushort discount = (ushort)Rand(), merchant = (ushort)((Rand() >> 8) % 8); byte known = (byte)(Rand() >> 8);
            if (test % 8 < 4) value = (test % 8) switch { 0 => 0u, 1 => 1u, 2 => 24u, _ => uint.MaxValue };
            var item = new byte[22]; item[0] = kind; item[1] = subtype; item[9] = flags; BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(2), value);
            int offset = kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
            if (offset >= 0) knowledge[offset + (subtype >> 3)] = known;
            uint buy = MerchantPricingRules.Buy(value, markup, level, growth), sell = MerchantPricingRules.Sell(item, definitions, knowledge, merchant, level, discount);
            byte weight = MerchantPricingRules.AcceptanceWeight(merchant, kind, shopDefinitions);
            uint fee = kind is >= 1 and <= 18 ? MerchantPricingRules.IdentificationFee(kind) : 0;
            BinaryPrimitives.WriteUInt32LittleEndian(output, buy); BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(4), sell); output[8] = weight;
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(9), fee); hash.AppendData(output);
        }
        for (ushort merchant = 0; merchant < 8; merchant++)
            for (byte kind = 0; kind < 22; kind++) { output[0] = MerchantPricingRules.AcceptanceWeight(merchant, kind, shopDefinitions); hash.AppendData(output.AsSpan(0, 1)); }
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        Require(actual == "75d57ae2f47afcce3faf0c535e830ceadd29ce3d3ff35345d778177327dec582", $"Merchant pricing differs from native execution: {actual}.");
        bool rejected = false;
        try { MerchantPricingRules.IdentificationFee(0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Undefined native fee was exposed.");
        Console.WriteLine("PASS episode-one merchant pricing: 8,192 native buy/sale/knowledge/fee cases and all 176 merchant-kind acceptance weights.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
