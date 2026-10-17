using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ShopStockSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunPhase(games[0], false, "f064ecbeb174679e8b60f251961c0e9a2f9002e707c369129c04a2fbc679d1c9");
        RunPhase(games[0], true, "3cf2dce436136a87880d6b6bc596db32eb1b7e8bb30f99e6b4b04c51cd223854");
        uint random = 5; bool called = false;
        try
        {
            ShopStockRules.Create(2, 0, new byte[22], ShopDataRecovery.ReadFixedItems(games[0]), ref random,
                () => { called = true; return 1; }, _ => 0, _ => { }, (_, _) => false);
            throw new InvalidOperationException("Invalid shop accepted.");
        }
        catch (ArgumentOutOfRangeException) { }
        Require(!called && random == 5, "Invalid stock input mutated callbacks/RNG.");
        var stock = Enumerable.Range(0, 14).Select(i => (ushort)i).ToList();
        try
        {
            ShopStockRules.Restock(0, 0, 1769472000, 0, 0x6000, stock, ShopDataRecovery.ReadCounts(games[0], 0),
                ref random, _ => { called = true; return 0; }, _ => { called = true; }, (_, _) => { called = true; return false; }, _ => { called = true; });
            throw new InvalidOperationException("Native out-of-bounds removal was accepted.");
        }
        catch (NotSupportedException) { }
        Require(!called && random == 5 && stock.SequenceEqual(Enumerable.Range(0, 14).Select(i => (ushort)i)), "Overflow guard partially mutated stock.");
        Console.WriteLine("PASS episode-one shop stock: 4,096 initial-stock and 4,096 restock cases match native requests, identification, failures, stock handles and RNG state.");
    }
    static void RunPhase(NeImage image, bool restock, string expected)
    {
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        ushort[] shops = [0, 1, 4, 5, 6, 7]; var fixedItems = ShopDataRecovery.ReadFixedItems(image);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var output = new byte[16];
        void Word(ushort value) { BinaryPrimitives.WriteUInt16LittleEndian(output, value); hash.AppendData(output.AsSpan(0, 2)); }
        for (int test = 0; test < 4096; test++)
        {
            ushort shop = shops[Rand() % 6], level = (ushort)(Rand() % 26); uint stamp = Rand(), randomDelta = Rand();
            uint[] elapsedValues = [0, 53999, 54000, 810000, 1769472000, uint.MaxValue, randomDelta]; uint elapsed = elapsedValues[test % 7];
            uint random = Rand(); int count = (int)(Rand() % 40), createFail = (int)(Rand() % 40), appendFail = (int)(Rand() % 40);
            if (test % 3 == 0) createFail = 65535;
            if (test % 4 == 0) appendFail = 65535;
            if (restock && unchecked((short)(elapsed / 54000)) < 0) count = Math.Max(count, 15);
            int created = 0, inserted = 0;
            var stock = restock ? Enumerable.Range(0, count).Select(i => (ushort)(0x6200 + i * 2)).ToList() : [];
            var events = new List<ushort[]>(); var flags = new Dictionary<ushort, byte>();
            void Event(params ushort[] row) { var full = new ushort[8]; row.CopyTo(full, 0); events.Add(full); }
            ushort Allocate() { ushort handle = test % 17 == 0 ? (ushort)0 : (ushort)0x6000; Event(1, handle); return handle; }
            ushort Create(ShopItemRequest request)
            {
                ushort handle = created == createFail ? (ushort)0 : (ushort)(0x6100 + created * 2); created++;
                Event(3, request.Mode, request.Subtype, request.Kind, request.Level, handle);
                if (handle != 0) flags[handle] = (byte)((handle >> 1) & 254);
                return handle;
            }
            void Identify(ushort handle) => flags[handle] |= 1;
            bool Append(ushort container, ushort handle)
            {
                bool accepted = inserted++ != appendFail;
                Event(4, container, handle, flags[handle], accepted ? (ushort)1 : (ushort)0);
                if (accepted) stock.Add(handle);
                return accepted;
            }
            var counts = ShopDataRecovery.ReadCounts(image, shop); ushort returned = 0;
            if (restock) ShopStockRules.Restock(shop, level, unchecked(stamp + elapsed), stamp, 0x6000, stock, counts,
                ref random, Create, Identify, Append, handle => Event(6, handle));
            else returned = ShopStockRules.Create(shop, level, counts, fixedItems, ref random, Allocate, Create, Identify, Append);
            BinaryPrimitives.WriteUInt32LittleEndian(output, random); hash.AppendData(output.AsSpan(0, 4)); Word(returned); Word((ushort)stock.Count);
            foreach (ushort handle in stock) Word(handle);
            Word((ushort)events.Count);
            foreach (var row in events)
            {
                for (int i = 0; i < 8; i++) BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(i * 2), row[i]);
                hash.AppendData(output);
            }
        }
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        Require(actual == expected, $"Shop {(restock ? "restock" : "creation")} differs from native execution: {actual}.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
