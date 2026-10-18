using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PhaseDoorAnimationSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/phase-animation-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        int cases = 0, pixels = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            short x = trace.GetProperty("x").GetInt16(), y = trace.GetProperty("y").GetInt16();
            var samples = trace.GetProperty("samples").EnumerateArray().ToArray(); var writes = new List<(int X, int Y, uint Color)>();
            for (int batch = 0; batch < 16; batch++)
            {
                var points = PhaseDoorAnimationRules.Batch(batch, x, y);
                for (int i = 0; i < points.Length; i++)
                {
                    var native = samples[batch * 64 + i]; int sx = native[0].GetInt32(), sy = native[1].GetInt32();
                    if (points[i] != new MapPosition((short)(sx + x), (short)(sy + y)) || native[2].GetUInt16() != 0x1111)
                        throw new InvalidDataException("Phase Door pixel order differs from native.");
                    if (!trace.GetProperty("invalid").GetBoolean() || (sx + sy * 32) % 7 != 0)
                        writes.Add((sx + x, sy + y, (uint)(sx | sy << 8 | (sx ^ sy) << 16)));
                    pixels++;
                }
            }
            var actualWrites = trace.GetProperty("writes").EnumerateArray().Select(write =>
            {
                if (write[3].GetUInt16() != 0x2222) throw new InvalidDataException("Phase Door destination DC differs.");
                return (write[0].GetInt32(), write[1].GetInt32(), write[2].GetUInt32());
            });
            if (!writes.SequenceEqual(actualWrites) || !trace.GetProperty("waits").EnumerateArray().Select(wait => wait.GetInt32()).SequenceEqual(Enumerable.Repeat(1, 16)) || trace.GetProperty("clockReads").GetInt32() != 32)
                throw new InvalidDataException("Phase Door pixel copy, skipped sample or wait cadence differs from native.");
            cases++;
        }
        if (cases != 12 || pixels != 12288) throw new InvalidDataException("Phase Door animation fixtures missing.");
        Console.WriteLine($"PASS Phase Door animation: {cases} native pixel-copy traces, {pixels} ordered samples, invalid-pixel skips and192 one-centisecond waits; no gameplay RNG.");
    }
}
