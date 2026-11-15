using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ShopEntrySelfTest
{
    public static void Run(NeImage[] games)
    {
        var initial = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]).Player.Data;
        var titleIds = ShopDataRecovery.ReadTitleIds(games[0]);
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var output = new byte[16]; int opened = 0, blocked = 0;
        void Put(byte[] target, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(target.AsSpan(offset), value);
        for (int test = 0; test < 4096; test++)
        {
            ushort shop = (ushort)((Rand() >> 8) % 8); bool blocking = (Rand() >> 8) % 3 == 0;
            bool cachedStock = (Rand() >> 8) % 2 != 0, cachedTitle = (Rand() >> 8) % 2 != 0; ushort originalLink = (ushort)Rand();
            ushort stockResult = test % 11 == 0 ? (ushort)0 : (ushort)0x6300, titleResult = test % 13 == 0 ? (ushort)0 : (ushort)0x6500;
            uint clock = Rand(); byte[] positions = Enumerable.Range(0, 4).Select(_ => (byte)((Rand() >> 8) % 64)).ToArray(); ushort window = (ushort)Rand();
            var data = initial.ToArray(); var mapObject = new byte[8];
            Put(data, 0x508, blocking ? (ushort)1 : (ushort)0); Put(data, 0x5ae, 0xffff); Put(data, 0x5b0, 0x7698); Put(data, 0x32c, 0x1234);
            positions.CopyTo(data, 0x4d1c); Put(data, 0x4cc0, window); Put(mapObject, 2, originalLink);
            Put(data, 0x522 + shop * 14 + 10, cachedTitle ? (ushort)0x6400 : (ushort)0); Put(data, 0x522 + shop * 14 + 12, cachedStock ? (ushort)0x6200 : (ushort)0);
            var events = new List<ushort[]>();
            void Event(params ushort[] row) { var full = new ushort[8]; row.CopyTo(full, 0); events.Add(full); }
            void Capture()
            {
                hash.AppendData(data.AsSpan(0x522, 112)); hash.AppendData(data.AsSpan(0x5ae, 4)); hash.AppendData(data.AsSpan(0x32c, 2)); hash.AppendData(mapObject);
                BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)events.Count); hash.AppendData(output.AsSpan(0, 2));
                foreach (var row in events)
                {
                    for (int i = 0; i < 8; i++) BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(i * 2), row[i]);
                    hash.AppendData(output);
                }
            }
            ShopEntryRules.Enter(shop, data, mapObject, titleIds,
                value => { Event(1, value, stockResult); return stockResult; }, value => Event(2, value),
                value => { Event(3, value, titleResult); return titleResult; }, value => Event(4, value),
                (target, message, command, parameter) => Event(5, target, message, command, (ushort)parameter, (ushort)(parameter >> 16)));
            Capture();
            if (!blocking)
            {
                opened++; events.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3cfa), clock);
                ShopEntryRules.Close(data, mapObject); Capture();
                Require(BinaryPrimitives.ReadUInt16LittleEndian(mapObject.AsSpan(2)) == originalLink, "Merchant close lost the prior object link.");
            }
            else blocked++;
        }
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        Require(actual == "09aacd8fe81605c761c77d5496459d9958a8a313c084b2bde44da31e80058489", $"Merchant entry/close differs from native execution: {actual}; opened {opened}, blocked {blocked}.");
        var guarded = initial.ToArray(); Put(guarded, 0x5ae, 0xffff); var before = guarded.ToArray(); var obj = new byte[8];
        bool rejected = false;
        try { ShopEntryRules.Close(guarded, obj); } catch (InvalidOperationException) { rejected = true; }
        Require(rejected && guarded.AsSpan().SequenceEqual(before) && obj.All(value => value == 0), "Inactive close partially mutated state.");
        bool called = false; rejected = false;
        try
        {
            ShopEntryRules.Enter(8, guarded, obj, titleIds, _ => { called = true; return 0; }, _ => { called = true; },
                _ => { called = true; return 0; }, _ => { called = true; }, (_, _, _, _) => { called = true; });
        }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected && !called && guarded.AsSpan().SequenceEqual(before) && obj.All(value => value == 0), "Invalid merchant entry partially mutated state.");
        CheckWindowCloseAtomicity();
        Console.WriteLine($"PASS episode-one merchant entry/close: 4,096 native cases ({opened} opened, {blocked} blocked) match cache selection, attachment, requests, timestamps and return actions.");
    }
    static void CheckWindowCloseAtomicity()
    {
        static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
        var data = new byte[65536]; Put(data, 0x4cbc, 4); Put(data, 0x4914, 2); data[0x4eb6] = 2;
        var records = new Dictionary<ushort, byte[]> { [0x6000] = new byte[115], [0x6002] = new byte[45], [0x6004] = new byte[45] };
        Put(records[0x6002], 10, 0x6000);
        ushort[] owners = [0x6002, 0x7334, 0x6004, 0x6004];
        for (int i = 0; i < owners.Length; i++) { int row = 0x4b60 + i * 17; Put(data, row, (ushort)(10+i)); Put(data, row+15, owners[i]); }
        data[0x4b60 + 2*17 + 11] = 1;
        byte[] before = data.ToArray(); var beforeRecords = records.ToDictionary(p => p.Key, p => p.Value.ToArray());
        bool refused = false;
        try { _ = ShopEntryRules.PreflightWindowClose(data, records, 0x6000); }
        catch (NotSupportedException error) { refused = error.Message.Contains("1018:0f06", StringComparison.Ordinal); }
        Require(refused && data.SequenceEqual(before) && records.Count == beforeRecords.Count &&
            beforeRecords.All(p => records[p.Key].SequenceEqual(p.Value)),
            "Late unresolved ancestry published an earlier staged removal/clear, count, active index or phase.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
