using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ShopFourStockSelfTest
{
    public static void Run(NeImage[] games)
    {
        const string expectedHash = "7c4fb8cb83b5f461fd61608ab8be35b2c2e6abe006db6700fd877bfe1fa7a453";
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shop4-stock-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path));
        var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 ||
            root.GetProperty("shop").GetUInt16() != 4 || root.GetProperty("cases").GetInt32() != 128 ||
            root.GetProperty("itemsPerStock").GetInt32() != 14 ||
            root.GetProperty("resultsSha256").GetString() != expectedHash)
            throw new InvalidDataException("Shop-4 native stock fixture does not match the original executable and stock table.");

        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] word = new byte[4];
        for (int test = 0; test < 128; test++)
        {
            ushort level = (ushort)((Rand() >> 8) % 26); uint random = Rand();
            var records = new Dictionary<ushort, byte[]>(); var stock = new List<ushort>(); ushort next = 0x6100;
            ushort Create(ShopItemRequest request)
            {
                ushort handle = next; next += 2;
                records.Add(handle, EffectItemFactoryRules.Create(request, definitions, ref random));
                return handle;
            }
            ushort container = ShopStockRules.Create(4, level, ShopDataRecovery.ReadCounts(games[0], 4), ShopDataRecovery.ReadFixedItems(games[0]),
                ref random, () => 0x6000, Create, handle => records[handle][9] |= 1, (_, handle) => { stock.Add(handle); return true; });
            if (container != 0x6000 || stock.Count != 14 || stock.Any(handle => records[handle][0] is < 7 or > 11 || (records[handle][9] & 1) == 0))
                throw new InvalidDataException($"Shop-4 stock case {test} contains an unsupported or unidentified item.");
            BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)stock.Count); hash.AppendData(word.AsSpan(0, 2));
            foreach (ushort handle in stock)
            {
                byte[] item = records[handle];
                BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)item.Length); hash.AppendData(word.AsSpan(0, 2)); hash.AppendData(item);
            }
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expectedHash)
            throw new InvalidDataException("Shop-4 complete stock records or final RNG differ from original execution.");
        uint unsupportedRandom = 5; bool refused = false;
        try { EffectItemFactoryRules.Create(new(2, 0, 5, 3), definitions, ref unsupportedRandom); }
        catch (NotSupportedException) { refused = true; }
        if (!refused || unsupportedRandom != 5)
            throw new InvalidDataException("Shop-4 mode2 leaked into a non-equipment item family or consumed RNG before refusal.");
        Console.WriteLine("PASS shop-4 initial stock: 128 native complete stocks, 14 identified equipment items each, exact records and RNG.");
    }
}
