using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class RoomLightingSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/room-lighting-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); byte[] code = games[0].Data(games[0].Segments[20]);
        byte[] markers = Enumerable.Range(0, 256).Select(i => code[0x10d + i * 4]).ToArray(); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] map = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            RoomLightingRules.Illuminate(map, trace.GetProperty("width").GetInt32(), trace.GetProperty("height").GetInt32(),
                new(trace.GetProperty("x").GetInt16(), trace.GetProperty("y").GetInt16()), markers);
            if (!map.SequenceEqual(Convert.FromHexString(trace.GetProperty("after").GetString()!))) throw new InvalidDataException($"Room lighting case{count} terrain/flags/padding differ from native.");
            count++;
        }
        byte[] guarded = new byte[8 * 192]; guarded[1] = 32; bool rejected = false;
        try { RoomLightingRules.Illuminate(guarded, 8, 8, new(2, 2), markers); } catch (ArgumentException) { rejected = true; }
        if (!rejected || guarded[1] != 32 || guarded.Count(value => value != 0) != 1) throw new InvalidDataException("Open room border partially mutated lighting.");
        if (count != 256) throw new InvalidDataException("Room lighting cases missing.");
        Console.WriteLine($"PASS room lighting: {count} native flood fills, dark/lit seeds, fragmented rooms, terrain changes, light/reveal flags and unchanged padding; native peak{oracle.RootElement.GetProperty("peakPendingSpans").GetInt32()} pending spans.");
    }
}
