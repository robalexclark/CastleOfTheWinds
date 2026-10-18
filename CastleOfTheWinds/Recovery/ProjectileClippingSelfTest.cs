using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ProjectileClippingSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/projectile-clipping-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip); int count = 0, queried = 0;
        // Synthetic high tile values can index relocated code; use the loaded bytes the native predicate actually read.
        byte[] definitions = oracle.RootElement.GetProperty("definitions").EnumerateArray().Select(value => value.GetByte()).ToArray();
        int clear = oracle.RootElement.GetProperty("clear").GetInt32(), opaque = oracle.RootElement.GetProperty("opaque").GetInt32();
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            MapPosition Point(string name) => new(trace.GetProperty(name)[0].GetInt16(), trace.GetProperty(name)[1].GetInt16());
            List<MapPosition> queries = [], actors = [];
            var result = SpellTargetRules.Clip(Point("origin"), Point("target"), point =>
            {
                queries.Add(point); int value = point.X * 17 + point.Y * 31 + count;
                int tile = (count % 4) switch { 0 => clear, 1 => opaque, 2 => value % 256, _ => value % 29 == 0 ? opaque : clear };
                if ((definitions[tile] & 64) != 0) return true;
                actors.Add(point); return (point.X * 13 + point.Y * 37 + count) % 11 == 0;
            });
            if (result != Point("result") || !queries.SequenceEqual(trace.GetProperty("queries").EnumerateArray().Select(point => new MapPosition(point[0].GetInt16(), point[1].GetInt16()))))
                throw new InvalidDataException($"Spell ray case{count} target/terrain query order differs from native.");
            if (!actors.SequenceEqual(trace.GetProperty("actorQueries").EnumerateArray().Select(point => new MapPosition(point[0].GetInt16(), point[1].GetInt16()))))
                throw new InvalidDataException($"Projectile ray case{count} actor query order differs from native.");
            queried += queries.Count; count++;
        }
        foreach (var point in new[] { new MapPosition(-1, 0), new MapPosition(0, 64) })
        {
            bool rejected = false; try { SpellTargetRules.Clip(point, new(0, 0), _ => throw new InvalidDataException("Invalid ray queried terrain.")); } catch (ArgumentOutOfRangeException) { rejected = true; }
            if (!rejected) throw new InvalidDataException("Invalid spell ray accepted.");
        }
        if (count != 2048) throw new InvalidDataException("Spell clipping cases missing.");
        Console.WriteLine($"PASS projectile clipping: {count} native all-octant rays, {queried} exact terrain checks, opacity-first actor checks, floor-only pass-through and endpoint exclusions.");
    }
}
