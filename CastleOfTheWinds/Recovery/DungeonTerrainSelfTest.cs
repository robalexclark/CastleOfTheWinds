using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonTerrainSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-terrain-episode-1.json.gz"));
        byte[] graphics = games[0].Data(games[0].Segments[20]);
        byte[] definitions = Enumerable.Range(0, 256).Select(i => graphics[0x10e + i * 4]).ToArray();
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip); int count = 0, reachableDownConnections = 0, levelsWithoutReachableDownStair = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("before").GetString()!); ushort level = ItemStore.Word(data, 0x96);
            var objects = DungeonTerrainBuilder.Create(games[0], data, trace.GetProperty("seed").GetUInt32());
            if (!data.AsSpan(0xce2, 0x3000).SequenceEqual(Convert.FromHexString(trace.GetProperty("map").GetString()!))) throw new InvalidDataException($"Dungeon terrain case{count} level{level} differs from native.");
            if (!data.AsSpan(0x3d86 + level * 36, 36).SequenceEqual(Convert.FromHexString(trace.GetProperty("metadata").GetString()!)) || !data.AsSpan(0x4e48 + level * 4, 4).SequenceEqual(Convert.FromHexString(trace.GetProperty("savedSeed").GetString()!)) || ItemStore.Read32(data, 0x4eb2) != trace.GetProperty("random").GetUInt32() || data[0x4eb7] != trace.GetProperty("flags").GetByte()) throw new InvalidDataException($"Dungeon metadata/seed/RNG case{count} differs from native.");
            if (objects.Count != trace.GetProperty("objects").EnumerateObject().Count()) throw new InvalidDataException("Dungeon object count differs.");
            foreach (var record in trace.GetProperty("objects").EnumerateObject()) if (!objects[byte.Parse(record.Name)].SequenceEqual(Convert.FromHexString(record.Value.GetString()!))) throw new InvalidDataException("Dungeon object record differs from native.");
            int metadata = 0x3d86 + level * 36;
            var start = new MapPosition(data[metadata + 13], data[metadata + 12]);
            var pending = new Queue<MapPosition>(); var visited = new HashSet<MapPosition> { start }; pending.Enqueue(start);
            while (pending.TryDequeue(out var point))
            for (ushort action = 1; action <= 8; action++)
            {
                MapPosition next = MovementRules.GetBoundedDestination(action, point, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), 0)!.Value.Position;
                if (next == point || visited.Contains(next)) continue;
                int cell = 0xce2 + (next.Y * 64 + next.X) * 3; byte tile = data[cell];
                if (tile != 0x10 && !TerrainRules.CanEnter(1, tile, definitions[tile], data[0x4037 + tile], data[cell + 2])) continue;
                visited.Add(next); pending.Enqueue(next);
            }
            int reachable = 0;
            for (int connection = 2; connection <= 3; connection++)
            {
                int link = metadata + 12 + connection * 4;
                if (visited.Contains(new MapPosition(data[link + 1], data[link]))) reachable++;
            }
            reachableDownConnections += reachable;
            if (reachable == 0) levelsWithoutReachableDownStair++;
            count++;
        }
        byte[] initial = Convert.FromHexString(oracle.RootElement.GetProperty("traces")[0].GetProperty("before").GetString()!);
        foreach (bool quest in new[] { false, true })
        {
            byte[] rejectedData = initial.ToArray();
            if (quest) ItemStore.Put(rejectedData, 0x96, 6); else rejectedData[0xce2] = 1;
            byte[] unchanged = rejectedData.ToArray(); bool rejected = false;
            try { DungeonTerrainBuilder.Create(games[0], rejectedData, 123); }
            catch (ArgumentException) { rejected = true; } catch (NotSupportedException) { rejected = true; }
            if (!rejected || !rejectedData.SequenceEqual(unchanged)) throw new InvalidDataException("Unsupported dungeon constructor changed input state.");
        }
        if (count != 48) throw new InvalidDataException("Dungeon terrain fixtures missing.");
        Console.WriteLine($"PASS dungeon terrain: {count} complete native level3/4/5 maps, all room/corridor/special-room/stair bytes, connection metadata, object records, saved seeds and RNG; {reachableDownConnections}/96 down-stair connections are walkable from the up stair and {levelsWithoutReachableDownStair} maps have neither down stair reachable; population excluded.");
    }
}
