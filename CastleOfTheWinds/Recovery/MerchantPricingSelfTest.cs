using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class MerchantPricingSelfTest
{
    static void CheckEpisodeTwoSales(NeImage image)
    {
        byte[] definitions = image.Data(image.Segments[11]), shops = image.Data(image.Segments[14]);
        var knowledge = new byte[65536];
        byte[] item = [1, 1, 0x90, 1, 0, 0, 0, 0, 0, 0];
        uint Offer(ushort shop) => MerchantPricingRules.Sell(item, definitions, knowledge, shop, 1, 2, episodeTwo: true);
        if (Offer(4) != 200 || Offer(11) != 25 ||
            MerchantPricingRules.AcceptanceWeight(4, 1, shops, episodeTwo: true) != 1 ||
            MerchantPricingRules.AcceptanceWeight(4, 6, shops, episodeTwo: true) != 0)
            throw new InvalidDataException("Episode II unknown potion or shop weights differ.");
        EpisodeTwoItemKnowledgeRules.Apply(2, knowledge, item);
        if (Offer(4) != 232 || Offer(3) != 232 || Offer(11) != 25)
            throw new InvalidDataException("Episode II known potion offer differs.");
        foreach (var kind in new byte[] { 6, 7, 8, 9 })
        {
            item[0] = kind;
            if (Offer(4) != (kind switch { 6 => 20u, 7 => 200u, _ => 100u }))
                throw new InvalidDataException("Episode II unidentified equipment value differs.");
        }
    }

    public static void Run(NeImage[] games)
    {
        CheckEpisodeTwoSales(games[1]);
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
        Require(MerchantPricingRules.IdentificationFee(0) == 65535 &&
            MerchantPricingRules.IdentificationFee(19) == 18 && MerchantPricingRules.IdentificationFee(20) == 19 &&
            MerchantPricingRules.IdentificationFee(19, 0xabcd) == 0xabcd0012 && MerchantPricingRules.IdentificationFee(6, 0xabcd) == 500,
            "Native default fee must retain caller DX while table cases clear it.");
        CheckIdentificationFixture(games[0]);
        Console.WriteLine("PASS episode-one merchant pricing and identification: 8,192 buy/sale/knowledge/fee cases, all 176 merchant-kind acceptance weights and 18 native identification mutations.");
    }
    static void CheckIdentificationFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/merchant-pricing-oracle-episode-1.json"));
        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllText(path)); var root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == image.Sha256 &&
            root.GetProperty("identificationResultsSha256").GetString() == "efd48a8c8ffd99149426ae23194a9c8f4f706767098e87e597f23871445089b4",
            "Native merchant identification fixture identity changed.");
        var cases = root.GetProperty("identificationCases"); Require(cases.GetArrayLength() == 18, "Native merchant identification cases are incomplete.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); Span<byte> metadata = stackalloc byte[7];
        foreach (JsonElement test in cases.EnumerateArray())
        {
            byte kind = test.GetProperty("kind").GetByte(), subtype = test.GetProperty("subtype").GetByte();
            byte[] item = Convert.FromHexString(test.GetProperty("before").GetString()!);
            int knowledgeOffset = test.GetProperty("knowledgeOffset").GetInt32(); byte[] data = new byte[65536];
            if (knowledgeOffset >= 0) data[knowledgeOffset] = 0xa0;
            byte result = MerchantIdentificationRules.Apply(item, data);
            byte knowledge = knowledgeOffset < 0 ? (byte)0xff : data[knowledgeOffset];
            Require(result == test.GetProperty("returnValue").GetByte() &&
                item.AsSpan().SequenceEqual(Convert.FromHexString(test.GetProperty("after").GetString()!)) &&
                (knowledgeOffset < 0 || knowledge == test.GetProperty("knowledgeByte").GetByte()),
                $"Merchant identification kind{kind} differs from native mode3.");
            metadata[0] = kind; metadata[1] = subtype; BinaryPrimitives.WriteInt32LittleEndian(metadata[2..], knowledgeOffset); metadata[6] = result;
            hash.AppendData(metadata); hash.AppendData(item);
            if (knowledgeOffset >= 0) hash.AppendData(data.AsSpan(knowledgeOffset, 1));
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == root.GetProperty("identificationResultsSha256").GetString(),
            "Managed merchant identification digest differs from native fixture.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
