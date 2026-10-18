using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class MagicArrowSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/magic-arrow-rules-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        int hits = 0, reactions = 0;
        foreach (var trace in oracle.RootElement.GetProperty("hits").EnumerateArray())
        {
            uint random = trace[1].GetUInt32();
            if (MagicArrowRules.Hits(trace[0].GetUInt16(), ref random) != trace[2].GetBoolean() || random != trace[3].GetUInt32())
                throw new InvalidDataException($"Magic Arrow hit/RNG differs from native case{hits}.");
            hits++;
        }
        foreach (var trace in oracle.RootElement.GetProperty("reactions").EnumerateArray())
        {
            byte[] entity = Convert.FromHexString(trace.GetProperty("before").GetString()!); var point = trace.GetProperty("player");
            MagicArrowRules.ReactToHit(entity, new(point[0].GetInt16(), point[1].GetInt16()));
            if (!entity.SequenceEqual(Convert.FromHexString(trace.GetProperty("after").GetString()!))) throw new InvalidDataException("Magic Arrow reaction differs from native.");
            reactions++;
        }
        if (hits != 8192 || reactions != 4096) throw new InvalidDataException("Magic Arrow fixtures missing.");
        Console.WriteLine($"PASS Magic Arrow rules: {hits} native distance/accuracy/RNG cases and {reactions} complete creature reaction records.");
    }
}
