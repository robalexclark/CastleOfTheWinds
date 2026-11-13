using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityRelocationSelfTest
{
    public static void Run(NeImage[] games)
    {
        (int Segment, int Start, int End, string Hash)[] ranges = [
            (19, 0x190d, 0x1943, "8d29ee8f1e19648bb8d15ad81b7cdd7a7bc191fa6a813cfb7ff28a31ddf3946d"),
            (19, 0x19c6, 0x1b0d, "ef81f6c7951ce43bf8382db6fdb8ef60a99ed91ee6f153c1dbe3059b65c24fba"),
            (19, 0x2bae, 0x2c0c, "f342b2771dc20a398dd0d36142ee39fdbdd850e8f6d38957bebd12af27b70531"),
            (18, 0, 0x5b, "668c031a8b1729d3b40a82466b9b0d83a363b8c6e1b4639732ec8734d91af0da"),
            (18, 0x1a2a, 0x1a73, "37561051afac60b2337dd976bd2dd53e724591d4ba8c5400391580951a6c2801"),
            (12, 0x1140, 0x1177, "92f49275848c9c8a4b1644d73d4ed75d3f2161fabd4add8242ff8d98125eb352")];
        foreach (var range in ranges)
            Require(Hash(games[0].Data(games[0].Segments[range.Segment - 1]).AsSpan(range.Start, range.End - range.Start)) == range.Hash, "Relocation source changed.");
        byte[] directions = games[0].Data(games[0].Segments[18]).AsSpan(0x627, 49).ToArray();
        Require(Hash(directions) == "c73f2a05a3dc4230a0a22494d0d350feb2a365cc3c8b121d13e7e7f1bf8a8121", "Entity direction table changed.");
        MapObjectRecord?[] kinds = [null, new(), new(0, 0, 128, 3, 0), new(0, 0, 1, 0, 0),
            new(0, 0, 0, 4, 0), new(0, 0, 0, 0, 1), new(0, 0x6900, 0, 0, 0), new(0, 0x6900, 0, 0, 0, 1)];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[11];
        int cases = 0, failures = 0;
        for (int kind = 0; kind < kinds.Length; kind++)
        foreach (int destinationKind in new[] { 0, 1, 2, 3 })
        foreach (bool full in new[] { false, true })
        foreach (uint clock in new uint[] { 0, 65535, uint.MaxValue })
        foreach (byte factor in new byte[] { 0, 1, 255 })
        foreach (byte divisor in new byte[] { 1, 100 })
        foreach (var destination in new MapPosition[] { new(0, 0), new(2, 3), new(7, 7), new(1, 0), new(1, 1) })
        {
            MapObjectRecord?[] objects = new MapObjectRecord?[256];
            if (full) for (int index = 1; index < 256; index++) objects[index] = new MapObjectRecord();
            byte[] indices = new byte[8 * 64];
            MapPosition? origin = null;
            if (kinds[kind] is MapObjectRecord old)
            {
                origin = new(1, 1);
                objects[1] = old with { EntityReference = 0x7777 };
                indices[65] = 1;
            }
            bool sameCell = origin is not null && destination == origin.Value;
            if (sameCell && destinationKind != 0) continue;
            if (destinationKind != 0 && !sameCell)
            {
                indices[destination.Y * 64 + destination.X] = 2;
                objects[2] = destinationKind switch
                {
                    2 => new(0, 0, 128, 5, 123),
                    3 => new(0x8888, 0, 0, 0, 0),
                    _ => new MapObjectRecord()
                };
            }
            var result = EntityRelocationRules.Commit(origin, destination, 8, 8, 0xbeef, 12, clock, factor, divisor,
                indices, objects, directions, allowNativeCollision: true);
            if (!result.Success) failures++;
            output[0] = result.Success ? (byte)1 : (byte)0;
            output[1] = (byte)(result.Position?.Y ?? 255); output[2] = (byte)(result.Position?.X ?? 255);
            output[3] = result.Direction;
            BinaryPrimitives.WriteUInt32LittleEndian(output[4..], result.Clock);
            output[8] = indices[65]; output[9] = indices[destination.Y * 64 + destination.X]; output[10] = result.FreedIndex;
            hash.AppendData(output);
            for (int index = 1; index < 256; index++)
            {
                output.Clear();
                if (objects[index] is MapObjectRecord record)
                {
                    output[0] = 1;
                    BinaryPrimitives.WriteUInt16LittleEndian(output[1..], record.EntityReference);
                    BinaryPrimitives.WriteUInt16LittleEndian(output[3..], record.ContentsReference);
                    output[5] = record.Flags4; output[6] = record.Flags5;
                    BinaryPrimitives.WriteUInt16LittleEndian(output[7..], record.Word6);
                }
                hash.AppendData(output[..9]);
            }
            cases++;
        }
        Require(cases == 5004 && failures == 378 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "0a14d45e338122875e8d36ab2afdae1e82b8f53db8beb350d373d7932d49f753", "Entity relocation differs from native trace.");
        var detachedObjects = new MapObjectRecord?[256]; byte[] detachedCells = new byte[8 * 64];
        var detached = EntityRelocationRules.Commit(new(1, 1), new(2, 3), 8, 8, 0xbeef, 12, 100, 1, 1,
            detachedCells, detachedObjects, directions);
        Require(detached.Success && detached.Clock == 150 && detachedCells[65] == 0 &&
                detachedCells[3 * 64 + 2] != 0 && detachedObjects[detachedCells[3 * 64 + 2]]!.Value.EntityReference == 0xbeef,
            "A detached actor did not acquire a new map object at its destination.");
        // Modern invalid-input guards run before changing a valid origin record.
        MapObjectRecord?[] guarded = new MapObjectRecord?[256]; guarded[1] = new(123, 0, 0, 0, 0);
        byte[] cells = new byte[8 * 64]; cells[65] = 1;
        Reject(() => EntityRelocationRules.Commit(new(1, 1), new(2, 3), 8, 8, 1, 0, 0, 1, 0, cells, guarded, directions));
        Reject(() => EntityRelocationRules.Commit(new(1, 1), new(8, 3), 8, 8, 1, 0, 0, 1, 1, cells, guarded, directions));
        Reject(() => EntityRelocationRules.Commit(new(1, 1), new(1, 1), 8, 8, 1, 0, 0, 1, 1, cells, guarded, directions));
        var occupied = new MapObjectRecord?[256]; occupied[1] = new(123, 0, 0, 0, 0); occupied[2] = new(456, 0, 0, 0, 0);
        byte[] occupiedCells = new byte[8 * 64]; occupiedCells[65] = 1; occupiedCells[3 * 64 + 2] = 2;
        Reject(() => EntityRelocationRules.Commit(new(1, 1), new(2, 3), 8, 8, 1, 0, 0, 1, 1, occupiedCells, occupied, directions));
        Require(guarded[1]!.Value.EntityReference == 123 && cells[65] == 1, "Invalid relocation partially mutated state.");
        Require(occupied[1]!.Value.EntityReference == 123 && occupied[2]!.Value.EntityReference == 456 && occupiedCells[65] == 1 && occupiedCells[3 * 64 + 2] == 2,
            "Default relocation collision guard partially mutated state.");
        Console.WriteLine("PASS episode-one entity relocation: 5,004 native cases, including fallback collisions and 378 exhausted-slot cases, match; invalid inputs leave state intact.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Reject(Action action)
    {
        try { action(); } catch (ArgumentException) { return; }
        throw new InvalidOperationException("Invalid relocation accepted.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
