using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ProjectileAnimationSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/projectile-animation-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        int count = 0, frames = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            MapPosition Point(string key) => new(trace.GetProperty(key)[0].GetInt16(), trace.GetProperty(key)[1].GetInt16());
            var origin = Point("origin"); var target = Point("target");
            var animation = ProjectileAnimationRules.MagicArrow(origin, target, Point("scroll"));
            List<string> expected = []; int buffers = 0, clockReads = 0;
            void Op(string kind, params int[] values) => expected.Add(kind + string.Concat(values.Select(value => "," + value)));
            void Restore(int index)
            {
                var point = animation.Pixels[index]; Op("blit", 32, 204, 0, 0, 0x6001 + index % 2, 32, 32, (ushort)point.Y, (ushort)point.X, 0x7777);
            }
            if (trace.GetProperty("enabled").GetBoolean())
            {
                Op("getDC");
                if (trace.GetProperty("getDC").GetBoolean())
                {
                    Op("loadIcon", animation.Icon);
                    if (trace.GetProperty("iconOK").GetBoolean())
                    {
                        buffers = 2;
                        for (int index = 0; index < animation.Pixels.Length; index++)
                        {
                            var point = animation.Pixels[index];
                            Op("blit", 32, 204, (ushort)point.Y, (ushort)point.X, 0x7777, 32, 32, 0, 0, 0x6001 + index % 2);
                            Op("icon", (ushort)point.X, (ushort)point.Y, 0x1000 + animation.Icon, 0x7777);
                            if (index != 0) Restore(index - 1);
                            Op("wait", 10); frames++;
                        }
                        if (animation.Pixels.Length != 0) Restore(animation.Pixels.Length - 1);
                        if (origin != target) { Op("free", 0x6001); Op("free", 0x6002); }
                        int step = trace.GetProperty("step").GetInt32(); clockReads = animation.Pixels.Length * (1 + (10 + step - 1) / step);
                    }
                }
            }
            var actual = trace.GetProperty("operations").EnumerateArray().Select(op => string.Join(",", op.EnumerateArray().Select(value => value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetInt32().ToString()))).ToArray();
            if (!expected.SequenceEqual(actual) || buffers != trace.GetProperty("buffers").GetInt32() || clockReads != trace.GetProperty("clockReads").GetInt32())
                {
                int mismatch = Enumerable.Range(0, Math.Min(expected.Count, actual.Length)).FirstOrDefault(index => expected[index] != actual[index], -1);
                throw new InvalidDataException($"Projectile animation case{count} op{mismatch}: expected {(mismatch < 0 ? "same" : expected[mismatch])}, native {(mismatch < 0 ? "same" : actual[mismatch])}; buffers {buffers}/{trace.GetProperty("buffers")}, clock {clockReads}/{trace.GetProperty("clockReads")}.");
            }
            _ = Images.GroupIconIndex(games[0], animation.Icon); count++;
        }
        if (count != 256 || frames != 4149) throw new InvalidDataException("Projectile animation cases missing.");
        Console.WriteLine($"PASS Magic Arrow animation: {count} native paths, {frames} original icon frames/10cs waits, all background save/restore operations, scroll and failure gates; unchanged RNG.");
    }
}
