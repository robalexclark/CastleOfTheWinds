using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DungeonRoomConnectionSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-room-connections-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        byte[] graphics = Convert.FromHexString(oracle.RootElement.GetProperty("graphics").GetString()!); int count = 0, traps = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after"); var args = trace.GetProperty("args");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            var objects = before.GetProperty("objects").EnumerateObject().ToDictionary(pair => byte.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            uint random = Read32(data, 0x4eb2);
            DungeonCorridorRules.ConnectRoom(data, graphics, new(args[3].GetInt16(), args[4].GetInt16()),
                args[1].GetInt16(), args[2].GetInt16(), args[0].GetUInt16() == 0 ? ReadOnlySpan<byte>.Empty : data.AsSpan(args[0].GetUInt16(), 12), (point, kind) =>
                {
                    bool[] occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
                    byte slot = MapObjectAllocation.FindFreeSlot(occupied); if (slot == 0) return 0;
                    byte[] record = new byte[8]; record[4] = kind; objects.Add(slot, record); traps++; return slot;
                }, ref random);
            if (!data.AsSpan(0xce2, 0x3000).SequenceEqual(expected.AsSpan(0xce2, 0x3000)) || random != Read32(expected, 0x4eb2))
            {
                int offset = Enumerable.Range(0xce2, 0x3000).FirstOrDefault(offset => data[offset] != expected[offset], -1);
                throw new InvalidDataException($"Dungeon corridor case{count} map{offset:x}/RNG differs from native: {random:x8}/{Read32(expected, 0x4eb2):x8}.");
            }
            if (objects.Count != after.GetProperty("objects").EnumerateObject().Count()) throw new InvalidDataException("Corridor object count differs from native.");
            foreach (var pair in after.GetProperty("objects").EnumerateObject())
                if (!objects[byte.Parse(pair.Name)].SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException("Corridor trap record differs from native.");
            count++;
        }
        byte[] isolated = new byte[65536];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(isolated.AsSpan(0x480), 24);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(isolated.AsSpan(0x482), 24);
        byte[] unchanged = isolated.ToArray(); uint rejectedRandom = 456; bool rejected = false;
        try { DungeonCorridorRules.ConnectRoom(isolated, graphics, new(8, 8), 4, 4, [], (_, _) => throw new InvalidDataException("Unconnected room allocated a trap."), ref rejectedRandom); }
        catch (NotSupportedException) { rejected = true; }
        if (!rejected || rejectedRandom != 456 || !isolated.SequenceEqual(unchanged)) throw new InvalidDataException("Missing outside floor mutated state.");
        if (count != 116 || traps != 0) throw new InvalidDataException("Corridor fixtures missing.");
        Console.WriteLine($"PASS dungeon room connections: {count} native existing-floor search/port choices with complete corridor terrain, {traps} trap records and exact RNG.");
    }
    static uint Read32(byte[] data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
}
