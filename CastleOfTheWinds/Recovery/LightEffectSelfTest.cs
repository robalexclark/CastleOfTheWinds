using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LightEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/light-effect-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); byte[] code = games[0].Data(games[0].Segments[20]);
        byte[] markers = Enumerable.Range(0, 256).Select(i => code[0x10d + i * 4]).ToArray(), definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray(); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] map = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            MapPosition Point(string name) => new(trace.GetProperty(name)[0].GetInt16(), trace.GetProperty(name)[1].GetInt16());
            LightSpellRules.Apply(map, trace.GetProperty("width").GetInt32(), trace.GetProperty("height").GetInt32(), Point("player"), Point("target"), markers, definitions);
            if (!map.SequenceEqual(Convert.FromHexString(trace.GetProperty("after").GetString()!))) throw new InvalidDataException($"Light effect case{count} map mutation differs from complete native effect.");
            count++;
        }
        byte[] guarded = new byte[8 * 192]; guarded[(2 * 64 + 2) * 3 + 1] = 32; guarded[1] = 32; byte[] before = guarded.ToArray(); bool rejected = false;
        try { LightSpellRules.Apply(guarded, 8, 8, new(2, 2), new(2, 2), markers, definitions); } catch (ArgumentException) { rejected = true; }
        if (!rejected || !guarded.SequenceEqual(before)) throw new InvalidDataException("Unsupported Light room partially mutated terrain/flags.");
        if (count != 256) throw new InvalidDataException("Light effect cases missing.");
        Console.WriteLine($"PASS Light effect: {count} complete native clipping/3x3/room/inside-outside-player/partial-light maps; unsupported room state rejects atomically.");
    }
}
