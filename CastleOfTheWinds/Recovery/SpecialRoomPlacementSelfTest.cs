using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SpecialRoomPlacementSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/special-room-placement-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        byte[] graphics = Convert.FromHexString(oracle.RootElement.GetProperty("graphics").GetString()!); int count = 0, traps = 0, successes = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after"); var args = trace.GetProperty("args");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            var objects = before.GetProperty("objects").EnumerateObject().ToDictionary(pair => byte.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            uint random = Read32(data, 0x4eb2);
            (byte Index, byte[] Record) Allocate()
            {
                bool[] occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
                byte slot = MapObjectAllocation.FindFreeSlot(occupied); byte[] record = new byte[8]; objects.Add(slot, record); return (slot, record);
            }
            var result = SpecialRoomBuilder.TryPlace(games[0], data, args[0].GetUInt16() != 0, unchecked((short)args[5].GetUInt16()), 255 - objects.Count, Allocate,
                (point, kind) => { var allocated = Allocate(); allocated.Record[4] = kind; traps++; return allocated.Index; }, ref random);
            if (result.HasValue != trace.GetProperty("success").GetBoolean()) throw new InvalidDataException("Special-room placement result differs.");
            if (result is { } room)
            {
                successes++;
                var rectangle = trace.GetProperty("rectangle");
                if (room.Origin != new MapPosition(rectangle[2].GetInt16(), rectangle[3].GetInt16()) || room.Origin.X + room.Width != rectangle[0].GetInt16() || room.Origin.Y + room.Height != rectangle[1].GetInt16())
                    throw new InvalidDataException("Special-room result rectangle differs from native.");
            }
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
        if (count != 18 || traps != 1 || successes != 6) throw new InvalidDataException("Corridor fixtures missing.");
        Console.WriteLine($"PASS special-room placement: {count} complete native selection/placement/application/connection calls with complete corridor terrain, {traps} trap records and exact RNG.");
    }
    static uint Read32(byte[] data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
}
