using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DetectAnimationSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/detect-animation-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, arcs = 0, waits = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("step").GetInt32(), reads = 0;
            int Clock() => (start + reads++ * step) % 8640000;
            List<int[]> drawn = []; List<ushort> delays = [];
            if (trace.GetProperty("enabled").GetBoolean() && trace.GetProperty("phase").GetInt32() == 1)
            {
                int initial = Clock();
                if (trace.GetProperty("getDC").GetBoolean())
                    for (int frame = 0; frame < 12; frame++)
                    {
                        foreach (int radius in ObjectDetectionRules.AnimationRadii(frame))
                            drawn.Add(new[] { 300, 400 - radius, 300, 400 - radius, 300 + radius, 400 + radius, 300 - radius, 400 - radius });
                        ushort delay = ObjectDetectionRules.AnimationWait(initial, Clock(), frame);
                        if (delay == 0) continue;
                        delays.Add(delay); int waitingFrom = Clock();
                        while (ObjectDetectionRules.Waiting(waitingFrom, Clock(), delay)) { }
                    }
            }
            var native = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].ValueKind == JsonValueKind.Number && op[0].GetInt32() == 23).ToArray();
            if (native.Length != drawn.Count || drawn.Where((arc, i) => !arc.SequenceEqual(native[i].EnumerateArray().Skip(1).Take(8).Select(value => value.GetInt32()))).Any())
                throw new InvalidDataException($"Detect animation case{count} expansion/erasure geometry differs from native.");
            if (reads != trace.GetProperty("clockReads").GetInt32() || !delays.SequenceEqual(trace.GetProperty("waits").EnumerateArray().Select(value => value.GetUInt16())))
                throw new InvalidDataException($"Detect animation case{count} busy-wait deadlines/clock samples differ from native.");
            count++; arcs += drawn.Count; waits += delays.Count;
        }
        if (count != 36 || arcs != 528 || waits != 135) throw new InvalidDataException("Detect animation cases missing.");
        Console.WriteLine($"PASS Detect Objects animation: {count} native option/phase/device/clock cases, {arcs} arcs and {waits} complete busy-waits including midnight rollover.");

        path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-ring-animation-oracle.json.gz"));
        using var c2File = File.OpenRead(path); using var c2Input = new System.IO.Compression.GZipStream(c2File, System.IO.Compression.CompressionMode.Decompress);
        using var c2Oracle = JsonDocument.Parse(c2Input); count = arcs = waits = 0;
        foreach (var trace in c2Oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            int start = trace.GetProperty("start").GetInt32(), step = trace.GetProperty("clockStep").GetInt32(), reads = 0;
            int Clock() => (start + reads++ * step) % 8640000;
            List<int[]> drawn = []; List<ushort> delays = [];
            if (trace.GetProperty("display").GetBoolean() && trace.GetProperty("phase").GetInt32() == 1)
            {
                int initial = Clock();
                if (trace.GetProperty("getDC").GetBoolean())
                    for (int frame = 0; frame < 12; frame++)
                    {
                        foreach (int radius in ObjectDetectionRules.AnimationRadii(frame))
                            drawn.Add([300, 400 - radius, 300, 400 - radius, 300 + radius, 400 + radius, 300 - radius, 400 - radius]);
                        ushort delay = ObjectDetectionRules.AnimationWait(initial, Clock(), frame);
                        if (delay == 0) continue;
                        delays.Add(delay); int waitingFrom = Clock();
                        while (ObjectDetectionRules.Waiting(waitingFrom, Clock(), delay)) { }
                    }
            }
            var native = trace.GetProperty("operations").EnumerateArray().Where(op => op[0].GetString() == "ARC").ToArray();
            if (native.Length != drawn.Count || drawn.Where((arc, i) => !arc.SequenceEqual(native[i].EnumerateArray().Skip(1).Take(8).Select(value => value.GetInt32()))).Any())
                throw new InvalidDataException($"C2 ring animation case{count} gate/geometry differs from native.");
            if (reads != trace.GetProperty("clockReads").GetInt32() || !delays.SequenceEqual(trace.GetProperty("waits").EnumerateArray().Select(value => value.GetUInt16())))
                throw new InvalidDataException($"C2 ring animation case{count} busy-wait deadlines/clock samples differ from native.");
            if (trace.GetProperty("randomStart").GetUInt32() != trace.GetProperty("randomEnd").GetUInt32())
                throw new InvalidDataException($"C2 ring animation case{count} changed gameplay RNG.");
            count++; arcs += drawn.Count; waits += delays.Count;
        }
        if (count != 36 || arcs != 528 || waits != 135) throw new InvalidDataException("C2 ring animation cases missing.");
        Console.WriteLine($"PASS Episode II ring animation: {count} C2 native option/phase/device/clock cases, {arcs} arcs and {waits} complete waits including midnight rollover.");
    }
}
