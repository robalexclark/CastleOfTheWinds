using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SpellClippingSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/spell-clipping-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); int count = 0, queried = 0;
        // Synthetic high tile values can index relocated code; use the loaded bytes the native predicate actually read.
        byte[] definitions = oracle.RootElement.GetProperty("definitions").EnumerateArray().Select(value => value.GetByte()).ToArray();
        int clear = oracle.RootElement.GetProperty("clear").GetInt32(), opaque = oracle.RootElement.GetProperty("opaque").GetInt32();
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            MapPosition Point(string name) => new(trace.GetProperty(name)[0].GetInt16(), trace.GetProperty(name)[1].GetInt16());
            List<MapPosition> queries = [];
            var result = SpellTargetRules.Clip(Point("origin"), Point("target"), point =>
            {
                queries.Add(point); int value = point.X * 17 + point.Y * 31 + count;
                int tile = (count % 4) switch { 0 => clear, 1 => opaque, 2 => value % 256, _ => value % 29 == 0 ? opaque : clear };
                return (definitions[tile] & 64) != 0;
            });
            if (result != Point("result") || !queries.SequenceEqual(trace.GetProperty("queries").EnumerateArray().Select(point => new MapPosition(point[0].GetInt16(), point[1].GetInt16()))))
                throw new InvalidDataException($"Spell ray case{count} target/terrain query order differs from native.");
            queried += queries.Count; count++;
        }
        foreach (var point in new[] { new MapPosition(-1, 0), new MapPosition(0, 64) })
        {
            bool rejected = false; try { SpellTargetRules.Clip(point, new(0, 0), _ => throw new InvalidDataException("Invalid ray queried terrain.")); } catch (ArgumentOutOfRangeException) { rejected = true; }
            if (!rejected) throw new InvalidDataException("Invalid spell ray accepted.");
        }
        if (count != 4096) throw new InvalidDataException("Spell clipping cases missing.");
        Console.WriteLine($"PASS spell ray clipping: {count} native all-octant rays, {queried} exact terrain checks, first-blocking-cell result and endpoint exclusions.");
    }
}
