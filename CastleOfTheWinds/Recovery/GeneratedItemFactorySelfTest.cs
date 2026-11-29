using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class GeneratedItemFactorySelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0];
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/generated-item-factory-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Generated-item fixture source mismatch.");
        int cases = 0, records = 0, mode162Cases = 0, mode6Cases = 0;
        foreach (var trace in oracle.RootElement.GetProperty("cases").EnumerateArray())
        {
            var data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0); data[0x4eb7] = 128;
            var store = new ItemStore(new(new(data, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>()), 1, 1, new Dictionary<byte, byte[]>()), image, 0x6000);
            ushort mode = trace.GetProperty("mode").GetUInt16(), subtype = trace.GetProperty("subtype").GetUInt16(), kind = trace.GetProperty("kind").GetUInt16(), level = trace.GetProperty("level").GetUInt16();
            if (mode == 162)
            {
                if (level != 7 || !((kind == 16 && subtype is 8 or 9) || (kind == 3 && subtype == 7) || (kind == 4 && subtype == 3)))
                    throw new InvalidDataException("Unexpected native mode162 item request.");
                mode162Cases++;
            }
            else if (mode == 6)
            {
                if (level != 8 || kind != 5 || subtype != 10) throw new InvalidDataException("Unexpected native mode6 item request.");
                mode6Cases++;
            }
            var factory = new GeneratedItemFactory(store, image, data); uint random = trace.GetProperty("beforeRandom").GetUInt32();
            ushort returned = factory.Create(new(mode, subtype, kind, level), ref random);
            if (returned != trace.GetProperty("returned").GetUInt16() || random != trace.GetProperty("afterRandom").GetUInt32())
                throw new InvalidDataException($"Complete generated item case {cases} return/RNG differs from native: expected {trace.GetProperty("returned").GetUInt16():x4}/{trace.GetProperty("afterRandom").GetUInt32():x8}, actual {returned:x4}/{random:x8}; records {string.Join(';', store.Records.Select(pair => $"{pair.Key:x4}:{Convert.ToHexString(pair.Value)}"))}.");
            int expectedRecords = 0;
            foreach (var record in trace.GetProperty("records").EnumerateObject())
            {
                ushort handle = ushort.Parse(record.Name); byte[] expected = Convert.FromHexString(record.Value.GetString()!);
                if (!store.Records.TryGetValue(handle, out var actual) || !expected.SequenceEqual(actual))
                    throw new InvalidDataException($"Complete generated item case {cases} record {handle:x4} differs from native: expected {Convert.ToHexString(expected)}, actual {(actual is null ? "missing" : Convert.ToHexString(actual))}.");
                expectedRecords++;
            }
            if (store.Records.Count != expectedRecords) throw new InvalidDataException($"Complete generated item case {cases} retains extra records.");
            if (mode == 6)
            {
                uint alternateRandom = trace.GetProperty("beforeRandom").GetUInt32();
                ushort alternate = factory.Create(new(6, 10, 5, 7), ref alternateRandom);
                if (alternateRandom != random || !store.Records[alternate].AsSpan().SequenceEqual(store.Records[returned]))
                    throw new InvalidDataException("Native fixed-subtype amulet construction unexpectedly depends on depth.");
            }
            records += expectedRecords; cases++;
        }
        if (cases != 4105 || records != 6264 || mode162Cases != 4 || mode6Cases != 1)
            throw new InvalidDataException("Complete generated-item fixture cases missing.");
        CheckAtomicRefusal(image);
        Console.WriteLine("PASS bounded recorded recursive dungeon item factory: 4,096 native random/recursive calls, four fixed-room parchment calls, two level17 mode162 container calls, two charged-item subtype retries and one level20 Hrungnir mode6 item, with exact live records, nested contents, insertion/disposal, totals, parent links and final RNG.");
    }
    static void CheckAtomicRefusal(NeImage image)
    {
        foreach (var request in new ShopItemRequest[] { new(160, 1, 15, 0), new(5, 65535, 0, 1), new(64, 65535, 1, 1), new(64, 65535, 3, 1), new(64, 65535, 5, 1), new(64, 65535, 6, 1) })
        {
            var data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0);
            StartingSpellRecovery.ReadTable(image).CopyTo(data, 0x63a);
            for (int i = 0; i < 32; i++) data[0x63a + i * 12 + 4] = 0xfe;
            byte[] retained = new byte[22]; retained[0] = 17; retained[10] = 0x10;
            var world = new RecoveredOpeningGame(new(data, 0, new Dictionary<ushort, byte[]> { [0x6000] = retained }, []), 1, 1, new Dictionary<byte, byte[]>());
            var items = new ItemStore(world, image, 0x6002); List<string> published = [];
            Action<ushort> observer = handle => published.Add($"free:{handle}"); items.FreeObserver = observer;
            var factory = new GeneratedItemFactory(items, image, data, published.Add);
            string before = items.StateSha256(); ushort next = items.NextHandle; uint random = 0; bool refused = false;
            try { factory.Create(request, ref random); }
            catch (ArgumentException error) when (request.Kind == 15 && error.Message.Contains("No eligible spell", StringComparison.Ordinal)) { refused = true; }
            catch (ArgumentException error) when (request.Kind is 1 or 3 or 5 && error.Message.Contains("Invalid subtype", StringComparison.Ordinal)) { refused = true; }
            catch (ArgumentException error) when (request.Kind == 6 && error.Message.Contains("Invalid weapon subtype", StringComparison.Ordinal)) { refused = true; }
            catch (NotSupportedException error) when (request.Kind == 0 && error.Message.StartsWith("Native1070:", StringComparison.Ordinal)) { refused = true; }
            if (!refused || random != 0 || items.NextHandle != next || items.StateSha256() != before || published.Count != 0 ||
                !ReferenceEquals(items.Record(0x6000), retained) || !ReferenceEquals(items.FreeObserver, observer))
                throw new InvalidDataException("Factory refusal must restore DS, prior record identities/order, allocator, RNG and deferred notifications.");
        }
    }

}
