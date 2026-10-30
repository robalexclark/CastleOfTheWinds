using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningHealthRestSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-1-health-rest-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != "30445ae6af101e291133e6582946d6eeede4d42cd74a12a4ea51a10fc85548dc")
            throw new InvalidDataException("Episode I health-rest fixture bytes changed.");
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 || root.GetProperty("instructionSlices").GetArrayLength() != 6 ||
            root.GetProperty("traces").GetArrayLength() != 7)
            throw new InvalidDataException("Episode I health-rest oracle source or instruction coverage changed.");
        foreach (JsonElement slice in root.GetProperty("instructionSlices").EnumerateArray())
        {
            int segment = slice.GetProperty("segment").GetInt32() - 1, offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[segment]).AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException("Episode I health-rest native instruction slice changed.");
        }
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] before = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            byte[] after = Convert.FromHexString(trace.GetProperty("after").GetString()!);
            string name = trace.GetProperty("name").GetString()!;
            int health = ItemStore.Word(before, 0x4cfc), maximum = ItemStore.Word(before, 0x4cfe);
            int expectedSteps = name switch
            {
                "already-full" => 0,
                "visible-near-actor-interrupts" or "distant-actor-visible-cell-interrupts" => 1,
                _ => (maximum - health) * 12
            };
            bool interrupted = name is "visible-near-actor-interrupts" or "distant-actor-visible-cell-interrupts";
            int steps = trace.GetProperty("schedulerCalls").GetInt32();
            if (steps != expectedSteps || trace.GetProperty("scanCalls").GetInt32() != steps ||
                trace.GetProperty("messageProbes").GetArrayLength() != (interrupted ? 0 : steps * 2) ||
                trace.GetProperty("messages").GetArrayLength() != (interrupted ? 1 : 0) ||
                interrupted && trace.GetProperty("messages")[0].GetString() != OriginalTextRecovery.Read(games[0], 0x27f))
                throw new InvalidDataException($"Episode I native health-rest loop or visibility outcome changed in {name}.");
            int probeIndex = 0;
            foreach (JsonElement probe in trace.GetProperty("messageProbes").EnumerateArray())
            {
                ushort[] words = new ushort[7]; byte[] stack = Convert.FromHexString(probe.GetString()!);
                for (int i = 0; i < words.Length; i++) words[i] = BinaryPrimitives.ReadUInt16LittleEndian(stack.AsSpan(i * 2));
                ushort[] filter = probeIndex++ % 2 == 0 ? [0, 0x100, 0x100, 0] : [0, 0x209, 0x201, 0];
                ushort expectedUserArgument = name is "distant-actor-outside-display-range" or "opaque-tile-hides-near-actor" ? (ushort)0x6006 : (ushort)4;
                if (!words.AsSpan(0, 4).SequenceEqual(filter) || words[5] != 0xd000 || words[6] != expectedUserArgument)
                    throw new InvalidDataException($"Episode I native health-rest message filters changed in {name}: {string.Join(',', words.Select(value => value.ToString("x4")))}.");
            }
            var expectedMessages = trace.GetProperty("messages").EnumerateArray().Select(value => value.GetString()).ToArray();
            if (trace.GetProperty("recordsBefore").EnumerateObject().Count() > 21)
                ReplayRosterTrace(games[0], trace, before, after, expectedMessages!);
            else
                ReplayEmptyRosterTrace(games[0], trace, before, after);
        }
        Console.WriteLine("PASS Episode I rest for health: native 0→3, already-full, 2→3 and species54 visibility/range/opaque-tile traces match data, clock, messages and heap.");
    }

    static void ReplayEmptyRosterTrace(NeImage image, JsonElement trace, byte[] before, byte[] after)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45]);
        if (ItemStore.Word(session.Data, 0x4eba) != 0) throw new InvalidDataException("Episode I health-rest empty-roster fixture requires an empty creature list.");
        foreach (int offset in new[] { 0x4cfc, 0x4cfe, 0x4d00, 0x4d02 }) before.AsSpan(offset, 2).CopyTo(session.Data[offset..]);
        BinaryPrimitives.WriteUInt32LittleEndian(session.Data[0x3cfa..], ItemStore.Read32(before, 0x3cfa));
        before.AsSpan(0x4c52, 7).CopyTo(session.Data[0x4c52..]);
        byte[] managedBefore = session.Data.ToArray();
        var heapBefore = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var result = session.MovePlayerInput(59);
        VerifyDataDiff(trace, before, after, managedBefore, session.Data, result.Message);
        if (heapBefore.Count != session.ItemRecords.Count || heapBefore.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out byte[]? record) || !pair.Value.AsSpan().SequenceEqual(record)))
            throw new InvalidDataException("Episode I empty-roster rest changed an unrelated heap record.");
        VerifyNativeHeapUnchanged(trace);
    }

    static void ReplayRosterTrace(NeImage image, JsonElement trace, byte[] before, byte[] after, string?[] expectedMessages)
    {
        var records = trace.GetProperty("recordsBefore").EnumerateObject()
            .ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(before, 0x4960 + index * 2);
            if (handle == 0) continue;
            if (!records.Remove(handle, out byte[]? record)) throw new InvalidDataException("Episode I health-rest map-object record is missing.");
            objects.Add((byte)index, record); handles.Add((byte)index, handle);
        }
        var player = new RecoveredStartingPlayer(before.ToArray(), ItemStore.Word(before, 0x4dea), records, []);
        var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(before, 0x482), (short)ItemStore.Word(before, 0x480), objects);
        var items = new ItemStore(world, image, trace.GetProperty("nextHandle").GetUInt16());
        var levels = new LevelWorld(world, items, image, handles);
        byte[] managedBefore = world.Player.Data.ToArray();
        levels.RestUntilHealed();
        VerifyDataDiff(trace, before, after, managedBefore, world.Player.Data, string.Join("\r\n", levels.Messages));
        var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        VerifyHeap(trace, actual);
        if (items.NextHandle != trace.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("Episode I native rest changed the next item handle unexpectedly.");
        if (!levels.Messages.SequenceEqual(expectedMessages!)) throw new InvalidDataException("Episode I health-rest interruption text order differs from native.");
    }

    static void VerifyDataDiff(JsonElement trace, byte[] before, byte[] after, byte[] managedBefore, ReadOnlySpan<byte> managedAfter, string message)
    {
        for (int offset = 0; offset < 0x6000; offset++)
        {
            if (before[offset] != after[offset])
            {
                if (managedBefore[offset] != before[offset] || managedAfter[offset] != after[offset])
                    throw new InvalidDataException($"Episode I rest-for-health case {trace.GetProperty("name").GetString()} differs at {offset:x}: managed {managedBefore[offset]:x2}->{managedAfter[offset]:x2}, native {before[offset]:x2}->{after[offset]:x2}.");
            }
            else if (managedAfter[offset] != managedBefore[offset])
                throw new InvalidDataException($"Episode I rest-for-health changed unchanged native byte {offset:x}: {managedBefore[offset]:x2}->{managedAfter[offset]:x2}, native {before[offset]:x2}->{after[offset]:x2}.");
        }
        string expected = string.Join("\r\n", trace.GetProperty("messages").EnumerateArray().Select(value => value.GetString()));
        if (message != expected) throw new InvalidDataException("Episode I rest-for-health message differs from native.");
    }

    static void VerifyHeap(JsonElement trace, IReadOnlyDictionary<ushort, byte[]> actual)
    {
        JsonElement expected = trace.GetProperty("records");
        if (actual.Count != expected.EnumerateObject().Count()) throw new InvalidDataException("Episode I health-rest logical heap count differs from native.");
        foreach (JsonProperty record in expected.EnumerateObject())
            if (!actual.TryGetValue(ushort.Parse(record.Name), out byte[]? value) || !value.AsSpan().SequenceEqual(Convert.FromHexString(record.Value.GetString()!)))
                throw new InvalidDataException($"Episode I health-rest heap record {record.Name} differs from native.");
    }

    static void VerifyNativeHeapUnchanged(JsonElement trace)
    {
        var before = trace.GetProperty("recordsBefore"); var after = trace.GetProperty("records");
        if (before.EnumerateObject().Count() != after.EnumerateObject().Count() ||
            before.EnumerateObject().Any(pair => after.GetProperty(pair.Name).GetString() != pair.Value.GetString()))
            throw new InvalidDataException("Episode I native rest-for-health modified its logical heap.");
    }
}
