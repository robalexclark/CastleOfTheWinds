using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ShopSevenStockSelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0];
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/shop7-stock-oracle-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path));
        var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 || root.GetProperty("shop").GetUInt16() != 7 ||
            root.GetProperty("cases").GetInt32() != 128 || root.GetProperty("itemsPerStock").GetInt32() != 15)
            throw new InvalidDataException("Shop-seven native stock fixture does not match the original executable and stock table.");
        var expectedCases = root.GetProperty("caseHashes").EnumerateArray().Select(value => value.GetString()).ToArray();
        var expectedRandoms = root.GetProperty("caseRandoms").EnumerateArray().Select(value => value.GetUInt32()).ToArray();
        var diagnosticSamples = root.GetProperty("samples").EnumerateArray().ToDictionary(value => value.GetProperty("test").GetInt32());
        if (expectedCases.Length != 128 || expectedRandoms.Length != 128) throw new InvalidDataException("Shop-seven native stock fixture is incomplete.");
        var initial = OpeningGameRecovery.Create(image, [45, 45, 45, 45]);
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
            ushort container = ShopStockRules.Create(7, level, ShopDataRecovery.ReadCounts(image, 7),
                ShopDataRecovery.ReadFixedItems(image), ref random, store.CreateContainer, Create,
                handle => store.Record(handle)[9] |= 1, (destination, handle) =>
                {
                    if (!store.Append(destination, handle)) return false;
                    stock.Add(handle); return true;
                });
            if (container != 0x602a || stock.Count != 15 || !stock.Select(handle => store.Record(handle)[0]).ToHashSet().SetEquals([1, 2, 12, 14, 15, 16]))
                throw new InvalidDataException($"Shop-seven stock case {test} contains an unexpected kind or item count.");
            if (random != expectedRandoms[test])
                throw new InvalidDataException($"Shop-seven stock case {test} RNG differs from native: expected {expectedRandoms[test]:x8}, actual {random:x8}.");
            if (diagnosticSamples.TryGetValue(test, out var sample))
            {
                var expectedItems = sample.GetProperty("items").EnumerateArray().Select(value => Convert.FromHexString(value.GetString()!)).ToArray();
                for (int i = 0; i < stock.Count; i++)
                {
                    byte[] actualItem = store.Record(stock[i]);
                    if (!expectedItems[i].AsSpan().SequenceEqual(actualItem))
                        throw new InvalidDataException($"Shop-seven stock case {test} item {i} differs from native: expected {Convert.ToHexString(expectedItems[i])}, actual {Convert.ToHexString(actualItem)}.");
                }
            }
            using var caseHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word); caseHash.AppendData(word);
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)stock.Count); hash.AppendData(word.AsSpan(0, 2)); caseHash.AppendData(word.AsSpan(0, 2));
            foreach (ushort handle in stock)
            {
                byte[] item = store.Record(handle);
                BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)item.Length); hash.AppendData(word.AsSpan(0, 2)); hash.AppendData(item);
                caseHash.AppendData(word.AsSpan(0, 2)); caseHash.AppendData(item);
            }
            string actualCase = Convert.ToHexStringLower(caseHash.GetHashAndReset());
            if (actualCase != expectedCases[test])
                throw new InvalidDataException($"Shop-seven stock case {test} differs from native: expected {expectedCases[test]}, actual {actualCase}, final RNG {random:x8}.");
        }
        string expected = root.GetProperty("resultsSha256").GetString()!;
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (actual != expected)
            throw new InvalidDataException($"Shop-seven complete stock records or final RNG differ from native execution: {actual}.");
        Console.WriteLine("PASS shop-seven initial stock: 128 native complete stocks, 15 identified mixed items each, exact records and RNG.");
    }
}
