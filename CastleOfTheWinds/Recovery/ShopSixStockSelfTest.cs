using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ShopSixStockSelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0];
        var initial = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
        const string expectedHash = "6a8aebb90705737694d3beffc3cfe95d0ef2ab0b35042c46bfeb27d10ff1da9c";
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/shop6-stock-oracle-episode-1.json"));
        using JsonDocument oracle = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 || root.GetProperty("shop").GetUInt16() != 6 ||
            root.GetProperty("cases").GetInt32() != 128 || root.GetProperty("itemsPerStock").GetInt32() != 18 ||
            root.GetProperty("resultsSha256").GetString() != expectedHash)
            throw new InvalidDataException("Shop-6 native stock fixture does not match the original executable and stock table.");
        var expectedKinds = root.GetProperty("observedKinds").EnumerateArray().Select(value => value.GetUInt16()).ToHashSet();
        if (!expectedKinds.SetEquals([1, 2, 3, 4, 5, 13])) throw new InvalidDataException("Shop-6 fixture kind set changed.");
        var expectedCases = root.GetProperty("caseHashes").EnumerateArray().Select(value => value.GetString()).ToArray();
        var expectedRandoms = root.GetProperty("caseRandoms").EnumerateArray().Select(value => value.GetUInt32()).ToArray();
        if (expectedCases.Length != 128 || expectedRandoms.Length != 128)
            throw new InvalidDataException("Shop-6 native stock fixture is incomplete.");

        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] word = new byte[4];
        for (int test = 0; test < 128; test++)
        {
            ushort level = (ushort)((Rand() >> 8) % 26); uint random = Rand();
            var store = new ItemStore(initial, image);
            var factory = new GeneratedItemFactory(store, image, initial.Player.Data);
            var stock = new List<ushort>();
            ushort Create(ShopItemRequest request) => factory.Create(request, ref random);
            ushort container = ShopStockRules.Create(6, level, ShopDataRecovery.ReadCounts(image, 6),
                ShopDataRecovery.ReadFixedItems(image), ref random, store.CreateContainer, Create,
                handle => store.Record(handle)[9] |= 1, (destination, handle) =>
                {
                    if (!store.Append(destination, handle)) return false;
                    stock.Add(handle); return true;
                });
            if (container != 0x602a || stock.Count != 18 || stock.Any(handle => !expectedKinds.Contains(store.Record(handle)[0]) || (store.Record(handle)[9] & 1) == 0))
                throw new InvalidDataException($"Shop-6 stock case {test} contains an unexpected kind, count or unidentified item.");
            if (random != expectedRandoms[test])
                throw new InvalidDataException($"Shop-6 stock case {test} RNG differs from native: expected {expectedRandoms[test]:x8}, actual {random:x8}.");
            using var caseHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word); caseHash.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)stock.Count); hash.AppendData(word.AsSpan(0, 2)); caseHash.AppendData(word.AsSpan(0, 2));
            foreach (ushort handle in stock)
            {
                byte[] item = store.Record(handle);
                BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)item.Length);
                hash.AppendData(word.AsSpan(0, 2)); hash.AppendData(item);
                caseHash.AppendData(word.AsSpan(0, 2)); caseHash.AppendData(item);
            }
            string actualCase = Convert.ToHexStringLower(caseHash.GetHashAndReset());
            if (actualCase != expectedCases[test])
                throw new InvalidDataException($"Shop-6 stock case {test} differs from native: expected {expectedCases[test]}, actual {actualCase}, final RNG {random:x8}.");
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expectedHash)
            throw new InvalidDataException("Shop-6 complete stock records or final RNG differ from native execution.");
        Console.WriteLine("PASS shop-six initial stock: 128 native complete stocks, 18 identified mixed items each, exact records and RNG.");
    }
}
