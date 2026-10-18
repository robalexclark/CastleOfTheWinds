using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PhaseDoorSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/phase-destination-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip); byte walk = oracle.RootElement.GetProperty("walk").GetByte(); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] map = Convert.FromHexString(trace.GetProperty("map").GetString()!); var origin = trace.GetProperty("origin");
            uint random = trace.GetProperty("random").GetUInt32();
            var point = PhaseDoorRules.ChooseDestination(trace.GetProperty("width").GetInt16(), trace.GetProperty("height").GetInt16(),
                new(origin[0].GetInt16(), origin[1].GetInt16()), p => map[(p.Y * 64 + p.X) * 3] == walk,
                p => map[(p.Y * 64 + p.X) * 3 + 2] == 1, ref random);
            var expected = trace.GetProperty("point");
            if (point != new MapPosition(expected[0].GetInt16(), expected[1].GetInt16()) || random != trace.GetProperty("afterRandom").GetUInt32())
                throw new InvalidDataException($"Phase Door destination/RNG differs from native case{count}.");
            count++;
        }
        uint unchanged = 123;
        try { PhaseDoorRules.ChooseDestination(2, 2, new(0, 0), _ => true, _ => true, ref unchanged); throw new InvalidDataException("Blocked Phase Door accepted."); }
        catch (NotSupportedException) { if (unchanged != 123) throw new InvalidDataException("Rejected Phase Door changed RNG."); }
        if (count != 1536) throw new InvalidDataException("Phase Door fixtures missing.");
        Console.WriteLine($"PASS Phase Door destinations: {count} native row sampling, occupied/floor rejection, nine near attempts and whole-map fallback cases with exact RNG.");
    }
}
