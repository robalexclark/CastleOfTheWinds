using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class FloorPlacementSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/floor-placement-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] map = Convert.FromHexString(trace.GetProperty("map").GetString()!); byte[] unchanged = map.ToArray(); var player = trace.GetProperty("player"); uint random = trace.GetProperty("random").GetUInt32();
            var point = FloorPlacementRules.Find(map, trace.GetProperty("width").GetInt16(), trace.GetProperty("height").GetInt16(), new(player[0].GetInt16(), player[1].GetInt16()), trace.GetProperty("mode").GetUInt16(),
                index => new((ushort)(index & 1), (ushort)(index & 2), 0, 0, 0), ref random); var native = trace.GetProperty("point");
            if (point.HasValue != trace.GetProperty("success").GetBoolean() || point.HasValue && point != new MapPosition(native[0].GetInt16(), native[1].GetInt16()) || random != trace.GetProperty("afterRandom").GetUInt32() || !map.SequenceEqual(unchanged)) throw new InvalidDataException($"Floor placement case{count} differs from native.");
            count++;
        }
        if (count != 1024) throw new InvalidDataException("Floor placement cases missing.");
        Console.WriteLine($"PASS floor placement: {count} native random/cyclic searches, floor predicate, object/player exclusions, failed scans and exact RNG.");
    }
}
