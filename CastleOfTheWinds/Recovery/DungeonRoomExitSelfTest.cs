using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DungeonRoomExitSelfTest
{
    public static void Run()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-room-exits-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        byte[] graphics = Convert.FromHexString(oracle.RootElement.GetProperty("graphics").GetString()!); int count = 0, traps = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after"); var args = trace.GetProperty("args");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            var objects = before.GetProperty("objects").EnumerateObject().ToDictionary(pair => byte.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            uint random = Read32(data, 0x4eb2);
            DungeonCorridorRules.FromRoom(data, graphics, new(args[4].GetInt16(), args[5].GetInt16()),
                args[2].GetInt16(), args[3].GetInt16(), args[1].GetUInt16(), args[0].GetUInt16() == 0 ? ReadOnlySpan<byte>.Empty : data.AsSpan(args[0].GetUInt16(), 12), (point, kind) =>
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
        byte[] blocked = new byte[65536];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(blocked.AsSpan(0x480), 24);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(blocked.AsSpan(0x482), 24);
        for (int offset = 1; offset < 4; offset++)
        {
            foreach (var point in new[] { new MapPosition((short)(8 + offset), 7), new MapPosition((short)(8 + offset), 12), new MapPosition(7, (short)(8 + offset)), new MapPosition(12, (short)(8 + offset)) })
                blocked[0xce2 + (point.Y * 64 + point.X) * 3] = 1;
        }
        byte[] unchanged = blocked.ToArray(); uint rejectedRandom = 123; bool rejected = false;
        try { DungeonCorridorRules.FromRoom(blocked, graphics, new(8, 8), 4, 4, 4, [], (_, _) => throw new InvalidDataException("Blocked exit allocated a trap."), ref rejectedRandom); }
        catch (NotSupportedException) { rejected = true; }
        if (!rejected || rejectedRandom != 123 || !blocked.SequenceEqual(unchanged)) throw new InvalidDataException("Blocked room exit mutated state.");
        if (count != 148 || traps != 26) throw new InvalidDataException("Corridor fixtures missing.");
        Console.WriteLine($"PASS dungeon room exits: {count} native exit/axis/door retries with complete corridor terrain, {traps} trap records and exact RNG.");
    }
    static uint Read32(byte[] data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
}
