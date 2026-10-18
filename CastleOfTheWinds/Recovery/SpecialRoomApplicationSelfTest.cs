using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SpecialRoomApplicationSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/special-room-application-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        byte[] graphics = Convert.FromHexString(oracle.RootElement.GetProperty("graphics").GetString()!); int count = 0, allocations = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            uint random = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4eb2));
            var records = new Dictionary<byte, byte[]>();
            SpecialRoomRules.Apply(data, graphics, new(trace.GetProperty("x").GetInt16(), trace.GetProperty("y").GetInt16()),
                SpecialRoomRecovery.ReadShape(games[0], trace.GetProperty("shape").GetInt32()), Convert.FromHexString(trace.GetProperty("definitionData").GetString()!),
                trace.GetProperty("lit").GetBoolean(), () =>
                {
                    bool[] occupied = new bool[256]; foreach (byte index in records.Keys) occupied[index] = true;
                    byte slot = MapObjectAllocation.FindFreeSlot(occupied); byte[] record = new byte[8]; records.Add(slot, record); allocations++; return (slot, record);
                }, ref random);
            if (!data.AsSpan(0xce2, 48 * 192).SequenceEqual(Convert.FromHexString(trace.GetProperty("afterMap").GetString()!)) || random != trace.GetProperty("random").GetUInt32())
                throw new InvalidDataException($"Special-room map/RNG case{count} differs from native.");
            var objects = trace.GetProperty("objects");
            if (records.Count != objects.EnumerateObject().Count()) throw new InvalidDataException("Special-room allocation count differs from native.");
            foreach (var pair in objects.EnumerateObject())
                if (!records[byte.Parse(pair.Name)].SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException("Special-room event record differs from native.");
            count++;
        }
        byte[] invalid = new byte[65536];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(invalid.AsSpan(0x480), 48);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(invalid.AsSpan(0x482), 48);
        byte[] badDefinition = SpecialRoomRecovery.ReadDefinition(games[0], 0); badDefinition[1] = 127;
        byte[] unchanged = invalid.ToArray(); uint rejectedRandom = 123; bool rejected = false;
        try { SpecialRoomRules.Apply(invalid, graphics, new(10, 10), SpecialRoomRecovery.ReadShape(games[0], 0), badDefinition, true, () => throw new InvalidDataException("Invalid event allocated a record."), ref rejectedRandom); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        if (!rejected || rejectedRandom != 123 || !invalid.SequenceEqual(unchanged)) throw new InvalidDataException("Invalid special-room event changed map/RNG.");
        if (count != 344) throw new InvalidDataException("Special-room application fixtures missing.");
        Console.WriteLine($"PASS special-room application: {count} native complete map/lighting/event cases, {allocations} records, all18 random definitions, synthetic event packing, depth caps and exact RNG.");
    }
}
