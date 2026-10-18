using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DungeonLevelBuilderSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var image = games[0]; if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256) throw new InvalidDataException("Constructor fixture source mismatch.");
        int cases = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!), expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
            var baseline = ReadRecords(before); var unchanged = baseline.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()); var expectedRecords = ReadRecords(after);
            var current = new RecoveredOpeningGame(new(data, 0, baseline, Array.Empty<byte>()), (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
            var store = new ItemStore(current, image, before.GetProperty("nextHandle").GetUInt16());
            var result = DungeonLevelBuilder.Create(image, current, store, trace.GetProperty("seed").GetUInt32());
            var actualRecords = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in result.Handles) actualRecords.Add(pair.Value, result.World.MapObjects[pair.Key]);
            var mapping = baseline.Keys.ToDictionary(handle => handle, handle => handle);
            var used = baseline.Keys.ToHashSet();
            void Bind(ushort native, ushort managed, string kind)
            {
                if (native == 0 || managed == 0) { if (native != managed) throw new InvalidDataException("Null ownership differs."); return; }
                if (mapping.TryGetValue(native, out ushort known)) { if (known != managed) throw new InvalidDataException("Handle alias differs."); return; }
                if (!used.Add(managed) || !expectedRecords.TryGetValue(native, out var raw) || !actualRecords.TryGetValue(managed, out var actual)) throw new InvalidDataException("Unresolved or duplicate owned handle.");
                mapping.Add(native, managed); byte[] normalized = raw.ToArray();
                void Ref(int offset, string childKind)
                {
                    ushort n = ItemStore.Word(raw, offset), m = ItemStore.Word(actual, offset); Bind(n, m, childKind); ItemStore.Put(normalized, offset, m);
                }
                if (kind == "object") { Ref(0, "actor"); Ref(2, "item"); }
                else if (kind == "actor") { Ref(8, "item"); Ref(28, "actor"); }
                else if (kind == "registry")
                {
                    for (int i = 0; i < ItemStore.Word(raw, 0); i++) Ref(4 + i * 2, "actor");
                }
                else if (kind == "item")
                {
                    Ref(6, "name");
                    if ((raw[9] & 128) != 0)
                    {
                        ushort parent = ItemStore.Word(raw, 10), actualParent = ItemStore.Word(actual, 10);
                        if (parent == 0 ? actualParent != 0 : !mapping.TryGetValue(parent, out var mappedParent) || mappedParent != actualParent) throw new InvalidDataException("Container parent differs.");
                        ItemStore.Put(normalized, 10, actualParent);
                        for (int i = 0; i < ItemStore.Word(raw, 36); i++) Ref(43 + i * 5, "item");
                    }
                }
                if (!normalized.SequenceEqual(actual)) throw new InvalidDataException($"Constructor case {cases} {kind} record {native:x4}/{managed:x4} differs: expected {Convert.ToHexString(normalized)}, actual {Convert.ToHexString(actual)}.");
            }
            for (int index = 1; index < 256; index++)
            {
                ushort native = ItemStore.Word(expectedData, 0x4960 + index * 2), managed = result.Handles.TryGetValue((byte)index, out ushort handle) ? handle : (ushort)0;
                Bind(native, managed, "object"); ItemStore.Put(expectedData, 0x4960 + index * 2, managed);
            }
            ushort registry = ItemStore.Word(data, 0x4eba); Bind(ItemStore.Word(expectedData, 0x4eba), registry, "registry"); ItemStore.Put(expectedData, 0x4eba, registry);
            foreach (var pair in unchanged) if (!pair.Value.SequenceEqual(expectedRecords[pair.Key]) || !pair.Value.SequenceEqual(actualRecords[pair.Key])) throw new InvalidDataException("Constructor changed unrelated retained records.");
            if (mapping.Count != expectedRecords.Count || used.Count != actualRecords.Count) throw new InvalidDataException("Constructor retains unreachable or missing records.");
            for (int offset = 0; offset < 0x6000; offset++) if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Constructor case {cases} data {offset:x4} differs: {data[offset]:x2}/{expectedData[offset]:x2}.");
            cases++;
        }
        if (cases != 24) throw new InvalidDataException("Constructor cases missing.");
        var clockBefore = oracle.RootElement.GetProperty("traces")[0].GetProperty("before");
        byte[] clockData = Convert.FromHexString(clockBefore.GetProperty("data").GetString()!);
        var clockWorld = new RecoveredOpeningGame(new(clockData, 0, ReadRecords(clockBefore), Array.Empty<byte>()), (short)ItemStore.Word(clockData, 0x482), (short)ItemStore.Word(clockData, 0x480), new Dictionary<byte, byte[]>());
        var clockStore = new ItemStore(clockWorld, image, clockBefore.GetProperty("nextHandle").GetUInt16());
        DateTime[] samples = [new(2026, 10, 17), new(2026, 10, 17, 23, 59, 59), new(2026, 10, 18)]; int reads = 0;
        DungeonLevelBuilder.Create(image, clockWorld, clockStore, () =>
        {
            if ((clockData[0x4eb7] & 128) == 0 || clockData.AsSpan(0xce2, 0x3000).ContainsAnyExcept((byte)0))
                throw new InvalidDataException("Clock must be sampled under the generation flag before geometry.");
            return samples[reads++];
        });
        ushort clockLevel = ItemStore.Word(clockData, 0x96);
        if (reads != 3 || (clockData[0x4eb7] & 128) != 0 || ItemStore.Read32(clockData, 0x4e48 + clockLevel * 4) != StartupClockRules.ToSeed(2026, 10, 17, 23, 59, 59))
            throw new InvalidDataException("Clocked constructor seed/phase lifetime differs from original.");
        Console.WriteLine("PASS complete dungeon constructor: 24 native seeded geometry/item/creature/trap runs, all published data and owned records with heap-ID normalization, seed/RNG, generation flag and ownership.");
        Console.WriteLine("PASS clocked dungeon constructor: three original clock reads under the generation flag, midnight seed storage, and flag clearing after population.");
    }
    static Dictionary<ushort, byte[]> ReadRecords(JsonElement snapshot) => snapshot.GetProperty("records").EnumerateObject().ToDictionary(entry => ushort.Parse(entry.Name), entry => Convert.FromHexString(entry.Value.GetString()!));
}
