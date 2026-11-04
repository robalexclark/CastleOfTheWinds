using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoGeneratedExpiryMovementSelfTest
{
    internal static void Run(NeImage image)
    {
        string directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        string path = Path.Combine(directory, "episode-2-generated-expiry-movement-oracle.json.gz");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) ==
            "21d8f08da46e724fb16113af4b4a6a12253b9282643a79cce551eb506cbff695", "C2 expiry movement fixture changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        Require(image.Sha256 == root.GetProperty("sourceSha256").GetString(), "C2 expiry movement executable changed.");
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(directory,
                    "episode-2-generated-level-movement-oracle.json.gz")))) == root.GetProperty("inputFixtureSha256").GetString(),
            "C2 expiry movement input fixture changed.");
        foreach (JsonElement slice in root.GetProperty("instructionSlices").EnumerateArray())
        {
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(slice.GetProperty("offset").GetInt32(),
                    slice.GetProperty("length").GetInt32()))) == slice.GetProperty("sha256").GetString(),
                "C2 expiry movement native instructions changed.");
        }
        JsonElement traces = root.GetProperty("traces");
        Require(traces.GetArrayLength() == 53 && traces.EnumerateArray().Count(trace => trace.GetProperty("pending").GetBoolean()) == 12 &&
                traces.EnumerateArray().Select(trace => trace.GetProperty("effectType").GetUInt16()).Distinct().Order().SequenceEqual(new ushort[] { 3, 35, 36, 37, 62, 93 }),
            "C2 current and pending expiry movement traces are incomplete.");
        Require(traces.EnumerateArray().Where(trace => trace.GetProperty("pending").GetBoolean())
                .GroupBy(trace => trace.GetProperty("effectType").GetUInt16())
                .All(group => group.Count() == 2 && group.Select(trace => trace.GetProperty("actors").GetBoolean()).Distinct().Count() == 2),
            "C2 pending expiry movement must cover each supported effect with and without actors.");
        Require(traces.EnumerateArray().Where(trace => trace.TryGetProperty("trap", out JsonElement isTrap) && isTrap.GetBoolean())
                    .Select(trace => trace.GetProperty("trapKind").GetByte()).Distinct().Order().SequenceEqual(Enumerable.Range(1, 10).Select(value => (byte)value)),
            "C2 generated trap expiry movement cases are incomplete.");
        JsonElement[] lethalTraces = traces.EnumerateArray().Where(trace => trace.TryGetProperty("lethal", out JsonElement isLethal) && isLethal.GetBoolean()).ToArray();
        Require(lethalTraces.Length == 18 && lethalTraces.Select(trace => trace.GetProperty("trapKind").GetByte()).Distinct().Order()
                    .SequenceEqual(new byte[] { 1, 2, 4, 5, 6, 7, 8, 9, 10 }) &&
                lethalTraces.GroupBy(trace => trace.GetProperty("trapKind").GetByte())
                    .All(group => group.Count() == 2 && group.Select(trace => trace.GetProperty("actors").GetBoolean()).Distinct().Count() == 2),
            "C2 lethal trap timing must cover every captured damaging trap with and without actors.");
        foreach (JsonElement trace in traces.EnumerateArray())
        {
            string[] order = trace.GetProperty("order").EnumerateArray().Select(value => value.GetString()!).ToArray();
            bool trap = trace.TryGetProperty("trap", out JsonElement isTrap) && isTrap.GetBoolean();
            bool lethal = trace.TryGetProperty("lethal", out JsonElement isLethal) && isLethal.GetBoolean();
            byte[] traceBefore = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
            byte[] traceAfter = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            if (lethal)
            {
                Require(trap && order[0] == "trap" && order.Count(value => value == "expiry") == 0 &&
                        order.Count(value => value == "actor") == (trace.GetProperty("actors").GetBoolean() ? 1 : 0) &&
                        trace.GetProperty("schedulerEntries").EnumerateArray().Single().GetUInt32() ==
                            System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(traceBefore.AsSpan(0x3D0A)) &&
                        trace.GetProperty("expiryClock").GetArrayLength() == 0 && traceAfter[0x4FCE] == 4 &&
                        traceAfter.AsSpan(0x4D5B, 4).SequenceEqual(traceBefore.AsSpan(0x4D5B, 4)) &&
                        traceAfter.AsSpan(0x4F1E, 10).SequenceEqual(traceBefore.AsSpan(0x4F1E, 10)),
                    "C2 native lethal-trap scheduler stopped at a different actor or expiry boundary.");
            }
            else
                Require(order.Count(value => value == "expiry") == 1 &&
                        (!trace.GetProperty("actors").GetBoolean() || Array.IndexOf(order, "actor") < Array.IndexOf(order, "expiry")),
                    "C2 native actor and expiry order changed.");
            Require(trap == (order.Count(value => value == "trap") == 1) &&
                    (!trap || order[0] == "trap" && (lethal ? order[^1] == "actor" || order.Length == 1 : order[^1] == "expiry") &&
                     trace.GetProperty("trapClock").GetArrayLength() == 1 &&
                     trace.GetProperty("trapClock")[0].GetProperty("clock").GetUInt32() ==
                         System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(traceBefore.AsSpan(0x3D0A)) &&
                     trace.GetProperty("trapClock")[0].GetProperty("calendar").GetString() ==
                         Convert.ToHexStringLower(traceBefore.AsSpan(0x4D5B, 4)) &&
                     trace.GetProperty("trapClock")[0].GetProperty("position")[0].GetInt32() == trace.GetProperty("trapPosition")[1].GetInt32() &&
                     trace.GetProperty("trapClock")[0].GetProperty("position")[1].GetInt32() == trace.GetProperty("trapPosition")[0].GetInt32() &&
                     trace.GetProperty("expiryClock").GetArrayLength() == (lethal ? 0 : 1) &&
                     (lethal || trace.GetProperty("expiryClock")[0].GetUInt32() ==
                         System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(traceAfter.AsSpan(0x3D0A))) &&
                     trace.GetProperty("actorClocks").EnumerateArray().All(clock => clock.GetUInt32() ==
                         System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(traceAfter.AsSpan(0x3D0A))) &&
                     trace.GetProperty("actorPositions").EnumerateArray().All(position =>
                         position[0].GetInt32() == traceAfter[0x4E23] && position[1].GetInt32() == traceAfter[0x4E22])),
                "C2 native trap, actor and expiry order changed.");
            var world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoMoveResult result = session.Move(trace.GetProperty("action").GetUInt16());
            JsonElement expected = trace.GetProperty("after");
            byte[] nativeData = traceAfter;
            byte[] actualData = session.World.Player.Data;
            Require(result.Moved && actualData.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)),
                "C2 generated movement with queued expiry differs from native gameplay data.");
            var expectedRecords = expected.GetProperty("allocations").EnumerateArray().ToDictionary(
                item => item.GetProperty("handle").GetUInt16(), item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Require(session.World.Player.Items.Count == expectedRecords.Count && expectedRecords.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)),
                "C2 generated movement with queued expiry differs from native heap records.");
            string[] messages = trace.GetProperty("statusCalls").EnumerateArray().Select(value => value[1].GetString()!).ToArray();
            Require((result.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).SequenceEqual(messages),
                "C2 generated movement with queued expiry differs from native messages.");
        }
        JsonElement unsupportedTrace = traces.EnumerateArray().First(trace => trace.GetProperty("pending").GetBoolean() &&
            trace.GetProperty("effectType").GetUInt16() == 35);
        var unsupportedWorld = EpisodeTwoFloorPickupSelfTest.RestoreWorld(unsupportedTrace.GetProperty("before"));
        ItemStore.Put(unsupportedWorld.Player.Data, 0x4F20, 0x7777);
        var guarded = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: false, showPartOneStory: false);
        byte[] beforeData = guarded.World.Player.Data.ToArray();
        var beforeItems = guarded.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var beforeObjects = guarded.World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { guarded.Move(3); }
        catch (NotSupportedException) { refused = true; }
        Require(refused && guarded.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                beforeItems.Count == guarded.World.Player.Items.Count && beforeItems.All(pair =>
                    guarded.World.Player.Items.TryGetValue(pair.Key, out byte[]? value) && value.AsSpan().SequenceEqual(pair.Value)) &&
                beforeObjects.Count == guarded.World.MapObjects.Count && beforeObjects.All(pair =>
                    guarded.World.MapObjects.TryGetValue(pair.Key, out byte[]? value) && value.AsSpan().SequenceEqual(pair.Value)),
            "C2 movement with an unsupported pending expiry did not refuse atomically.");
        Console.WriteLine("PASS C2 generated movement: current/pending expiry for six effects and lethal/nonlethal trap timing for kinds1-10 match native.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
