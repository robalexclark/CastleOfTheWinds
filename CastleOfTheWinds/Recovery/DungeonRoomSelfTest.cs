using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DungeonRoomSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-rooms-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        int count = 0, placed = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            short Read(string key) => trace.GetProperty(key).GetInt16();
            short width=Read("width"),height=Read("height"),rw=Read("roomWidth"),rh=Read("roomHeight");
            var origin=new MapPosition(Read("left"),Read("top")); byte[] map=Convert.FromHexString(trace.GetProperty("before").GetString()!);
            DungeonRoomRules.Carve(map,width,height,origin,rw,rh);
            if(!map.SequenceEqual(Convert.FromHexString(trace.GetProperty("carved").GetString()!)))throw new InvalidDataException("Dungeon room carving differs from native.");
            DungeonRoomRules.Light(map,width,height,origin,rw,rh);byte[] lit=Convert.FromHexString(trace.GetProperty("lit").GetString()!);
            if(!map.SequenceEqual(lit))throw new InvalidDataException("Dungeon initial room lighting differs from native.");
            var test=trace.GetProperty("test");
            if(DungeonRoomRules.CanPlace(map,width,height,new(test[0].GetInt16(),test[1].GetInt16()),rw,rh)!=trace.GetProperty("canPlace").GetBoolean())throw new InvalidDataException("Dungeon clearance differs from native.");
            uint random=trace.GetProperty("random").GetUInt32();var point=DungeonRoomRules.TryPlace(map,width,height,rw,rh,ref random);var native=trace.GetProperty("point");
            if(point.HasValue!=trace.GetProperty("placed").GetBoolean()||point.HasValue&&point.Value!=new MapPosition(native[0].GetInt16(),native[1].GetInt16())||random!=trace.GetProperty("afterRandom").GetUInt32()||!map.SequenceEqual(lit))throw new InvalidDataException($"Dungeon placement/RNG case{count} differs from native.");
            if(point.HasValue)placed++;count++;
        }
        byte[] unchanged=new byte[48*192];bool rejected=false;
        try{DungeonRoomRules.Carve(unchanged,48,48,new(47,47),4,4);}catch(ArgumentOutOfRangeException){rejected=true;}
        if(!rejected||unchanged.Any(value=>value!=0)||count!=1024)throw new InvalidDataException("Invalid dungeon room changed terrain or fixtures missing.");
        Console.WriteLine($"PASS dungeon rooms: {count} native carve/initial-light/clearance and ten-attempt placement cases, {placed} successful placements, exact RNG and unchanged padding/object indices.");
    }
}
