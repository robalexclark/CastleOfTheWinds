using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EntityDefaultCreationSelfTest
{
    public static void Run(NeImage[] games)
    {
        var templates = EntityDataRecovery.ReadTemplates(games[0]); var buffer = new byte[4];
        byte[] eligible = templates.Where(pair => pair.Key != 0 &&
            BinaryPrimitives.ReadUInt16LittleEndian(pair.Value.AsSpan(8)) is 0 or 6 or 7 or 8 or 9 or 10).Select(pair => pair.Key).Order().ToArray();
        Require(eligible.Length == 45, "No-op-initializer zero/coin species coverage changed.");
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var created = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 8192; test++)
        {
            byte species = eligible[test % eligible.Length]; ushort group = (ushort)(Rand() % 17), level = (ushort)Rand(), priceLevel = (ushort)Rand(), discount = (ushort)Rand(); uint clock = Rand(), random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            var store = new ItemStore(world, games[0]);
            ushort handle = EntityCreationRules.Create(templates[species], group, level, priceLevel, discount, clock, definitions, ref random,
                store.Allocate, store.CreateContainer, (container, item) => store.Append(container, item, false), store.Free);
            var records = store.Records.Where(pair => pair.Key >= 0x602a).OrderBy(pair => pair.Key).ToArray();
            Require(handle == 0x602a, "Entity allocation order differs.");
            BinaryPrimitives.WriteUInt16LittleEndian(buffer, (ushort)records.Length); created.AppendData(buffer.AsSpan(0, 2));
            foreach (var pair in records)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(buffer, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(2), (ushort)pair.Value.Length);
                created.AppendData(buffer); created.AppendData(pair.Value);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(buffer, random); created.AppendData(buffer);
        }
        Require(Convert.ToHexStringLower(created.GetHashAndReset()) == "8fd4187ea125f783aa2db62a9b2ec2703cd96911b2e9ad3e1db1513833baba72", "Native entity health/loot/record/handle/RNG state differs.");
        VerifyGlobRandomLoot(games[0], templates, definitions);
        VerifyThiefCreation(games[0], templates, definitions);
        Console.WriteLine("PASS creature creation: 8,192 default native heap/HP/coin-loot/RNG cases across45 species,15 Glob random-item-loot cases and12 Thief purse-initializer cases.");
    }

    static void VerifyGlobRandomLoot(NeImage image, IReadOnlyDictionary<byte, byte[]> templates, byte[] definitions)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/entity-glob-creation-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        Require(oracle.RootElement.GetProperty("sourceSha256").GetString() == image.Sha256, "Glob creation fixture executable differs.");
        int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var scenario = trace.GetProperty("scenario");
            var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); byte[] data = world.Player.Data;
            ushort worldLevel = scenario.GetProperty("worldLevel").GetUInt16(), depth = scenario.GetProperty("depth").GetUInt16();
            ItemStore.Put(data, 0x96, worldLevel); ItemStore.Put(data, 0x3d88 + worldLevel * 36, depth);
            ItemStore.Put(data, 0x4c60, scenario.GetProperty("playerLevel").GetUInt16()); ItemStore.Put(data, 0xa8, scenario.GetProperty("discount").GetUInt16());
            ItemStore.Put32(data, 0x3cfa, scenario.GetProperty("clock").GetUInt32());
            uint random = scenario.GetProperty("seed").GetUInt32(); var store = new ItemStore(world, image, 0x602a);
            var factory = new GeneratedItemFactory(store, image, data);
            ushort actor = EntityCreationRules.Create(templates[36], scenario.GetProperty("group").GetUInt16(), depth,
                ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa8), ItemStore.Read32(data, 0x3cfa), definitions, ref random,
                store.Allocate, store.CreateContainer, (container, item) => store.Append(container, item, false), store.Free, factory.Create);
            Require(actor == trace.GetProperty("actor").GetUInt16() && store.NextHandle == trace.GetProperty("nextHandle").GetUInt16(), $"Glob creation case{count} handle allocation differs.");
            Require(random == trace.GetProperty("random").GetUInt32(), $"Glob creation case{count} RNG differs.");
            var expected = trace.GetProperty("records").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!));
            var actual = store.Records.Where(p => p.Key >= 0x602a).ToDictionary(p => p.Key, p => p.Value);
            Require(actual.Count == expected.Count && actual.All(p => expected.TryGetValue(p.Key, out byte[]? raw) && p.Value.SequenceEqual(raw)), $"Glob creation case{count} heap records differ.");
            byte[] entity = store.Record(actor); ushort loot = ItemStore.Word(entity, 8); ushort item = ItemStore.Word(store.Record(loot), 43);
            Require(store.Record(item)[0] == trace.GetProperty("itemKind").GetByte(), $"Glob creation case{count} random item category differs.");
            count++;
        }
        Require(count == 15, "Glob random-item-loot fixture case count changed.");
    }

    static void VerifyThiefCreation(NeImage image, IReadOnlyDictionary<byte, byte[]> templates, byte[] definitions)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/entity-thief-creation-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        Require(oracle.RootElement.GetProperty("sourceSha256").GetString() == image.Sha256, "Thief creation fixture executable differs.");
        int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var scenario = trace.GetProperty("scenario");
            var world = OpeningGameRecovery.Create(image, [45, 45, 45, 45]); byte[] data = world.Player.Data;
            ushort worldLevel = scenario.GetProperty("worldLevel").GetUInt16(), depth = scenario.GetProperty("depth").GetUInt16();
            ItemStore.Put(data, 0x96, worldLevel); ItemStore.Put(data, 0x3d88 + worldLevel * 36, depth);
            ItemStore.Put32(data, 0x3cfa, scenario.GetProperty("clock").GetUInt32());
            uint random = scenario.GetProperty("seed").GetUInt32(); var store = new ItemStore(world, image, 0x602a);
            CreateThiefContents contents = (ref uint state) => ThiefInventoryFactory.Create(store, definitions, ref state);
            ushort actor = EntityCreationRules.Create(templates[0], scenario.GetProperty("group").GetUInt16(), depth,
                0, 0, ItemStore.Read32(data, 0x3cfa), definitions, ref random, store.Allocate,
                store.CreateContainer, (container, item) => store.Append(container, item, false), store.Free,
                createThiefContents: contents);
            Require(actor == trace.GetProperty("actor").GetUInt16() && store.NextHandle == trace.GetProperty("nextHandle").GetUInt16(), $"Thief creation case{count} handle allocation differs.");
            Require(random == trace.GetProperty("random").GetUInt32(), $"Thief creation case{count} RNG differs.");
            var expected = trace.GetProperty("records").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!));
            var actual = store.Records.Where(p => p.Key >= 0x602a).ToDictionary(p => p.Key, p => p.Value);
            if (actual.Count != expected.Count) throw new InvalidDataException($"Thief creation case{count} retains{actual.Count} heap records; native retains{expected.Count}.");
            foreach (var pair in expected)
            {
                if (!actual.TryGetValue(pair.Key, out byte[]? raw)) throw new InvalidDataException($"Thief creation case{count} omitted native record{pair.Key:x4}.");
                if (!raw.SequenceEqual(pair.Value))
                {
                    int offset = Enumerable.Range(0, Math.Min(raw.Length, pair.Value.Length)).FirstOrDefault(i => raw[i] != pair.Value[i], -1);
                    throw new InvalidDataException($"Thief creation case{count} record{pair.Key:x4} length{raw.Length}/{pair.Value.Length} first differs at{offset:x}: managed{Convert.ToHexString(raw)} native{Convert.ToHexString(pair.Value)}.");
                }
            }
            byte[] entity = store.Record(actor); ushort inventory = ItemStore.Word(entity, 8);
            ushort purse = ItemStore.Word(store.Record(inventory), 43);
            Require(purse == trace.GetProperty("purse").GetUInt16() && store.Record(purse)[1] == 13, $"Thief creation case{count} purse differs.");
            for (int denomination = 0; denomination < 4; denomination++)
            {
                ushort coin = ItemStore.Word(store.Record(purse), 43 + denomination * 5);
                uint quantity = ItemStore.Read32(store.Record(coin), 18);
                if (quantity != trace.GetProperty("quantities")[denomination].GetUInt32()) throw new InvalidDataException($"Thief creation case{count} denomination{denomination + 1} differs.");
            }
            count++;
        }
        Require(count == 12, "Thief purse-initializer fixture case count changed.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
