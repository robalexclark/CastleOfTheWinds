using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PlainItemFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var output = new byte[6]; ushort[] modes = [1, 3, 65, 67]; int[] counts = [18, 11, 14, 9, 3, 7];
        void Item(byte[] item)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)item.Length); hash.AppendData(output.AsSpan(0, 2)); hash.AppendData(item);
        }
        for (int test = 0; test < 4096; test++)
        {
            ushort kind = (ushort)(6 + (Rand() >> 8) % 6), mode = modes[(Rand() >> 8) % 4], level = (ushort)((Rand() >> 8) % 41);
            ushort subtype = (ushort)((Rand() >> 8) % counts[kind - 6]); uint random = Rand();
            if (test % 3 == 0) subtype = 0;
            var item = PlainItemFactoryRules.Create(new(mode, subtype, kind, level), definitions, ref random);
            BinaryPrimitives.WriteUInt32LittleEndian(output, random); hash.AppendData(output.AsSpan(0, 4)); Item(item);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "e558558eb15e98728028e3a789cd808119f73a37d4b3c896d16886385e5e4405", "Plain factory differs from original item bytes/RNG.");
        seed = 0x12345678;
        for (int test = 0; test < 128; test++)
        {
            ushort level = (ushort)((Rand() >> 8) % 26); uint random = Rand();
            var records = new Dictionary<ushort, byte[]>(); var stock = new List<ushort>(); ushort next = 0x6100;
            ushort Create(ShopItemRequest request)
            {
                ushort handle = next; next += 2; records.Add(handle, PlainItemFactoryRules.Create(request, definitions, ref random)); return handle;
            }
            ushort container = ShopStockRules.Create(0, level, ShopDataRecovery.ReadCounts(games[0], 0), ShopDataRecovery.ReadFixedItems(games[0]),
                ref random, () => 0x6000, Create, handle => records[handle][9] |= 1, (_, handle) => { stock.Add(handle); return true; });
            Require(container == 0x6000 && stock.Count == 26, "First merchant stock is incomplete.");
            BinaryPrimitives.WriteUInt32LittleEndian(output, random); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(4), (ushort)stock.Count); hash.AppendData(output);
            foreach (ushort handle in stock) Item(records[handle]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "96c454db7e92163aee42935d235557b9419bf14468d5783667c5ddff0f5d5c12", "First merchant stock differs from complete native factory/stock generation.");
        uint guarded = 5; bool rejected = false;
        try { PlainItemFactoryRules.Create(new(2, 0, 7, 3), definitions, ref guarded); } catch (NotSupportedException) { rejected = true; }
        Require(rejected && guarded == 5, "Unsupported magic factory mode consumed RNG.");
        rejected = false;
        try { PlainItemFactoryRules.Create(new(3, 0, 7, 3), new byte[definitions.Length], ref guarded); } catch (ArgumentException) { rejected = true; }
        Require(rejected && guarded == 5, "Invalid selection table consumed RNG.");
        Console.WriteLine("PASS episode-one plain item factory: 4,096 complete native item byte/RNG cases and 128 complete first-merchant stock runs (26 items each).");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
