using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonSchedulerSpawningSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0, spawned = 0, singles = 0, doubles = 0, level9Cases = 0, level9Hourly = 0, hrungnirCases = 0;
        int level10Cases = 0, level10Hourly = 0, level10Spawned = 0, level10Singles = 0, level10Doubles = 0; int level11Cases = 0, level11Hourly = 0, level11Spawned = 0, level11Singles = 0, level11Doubles = 0;
        int level12Cases = 0, level12Hourly = 0, level12Spawned = 0, level12Singles = 0, level12Doubles = 0;
        int level13Cases = 0, level13Hourly = 0, level13Spawned = 0, level13Singles = 0, level13Doubles = 0;
        int level14Cases = 0, level14Hourly = 0, level14Spawned = 0, level14Singles = 0, level14Doubles = 0;
        int level15Cases = 0, level15Hourly = 0, level15Spawned = 0, level15Singles = 0, level15Doubles = 0;
        int level16Cases = 0, level16Hourly = 0, level16Spawned = 0, level16Singles = 0, level16Doubles = 0;
        int level17Cases = 0, level17Hourly = 0, level17Spawned = 0, level17Singles = 0, level17Doubles = 0;
        int level18Cases = 0, level18Hourly = 0, level18Spawned = 0, level18Singles = 0, level18Doubles = 0;
        int level19Cases = 0, level19Hourly = 0, level19Spawned = 0, level19Singles = 0, level19Doubles = 0;
        int level20Cases = 0, level20Hourly = 0;
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Dungeon scheduler fixture source mismatch.");
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            ushort originalRegistry = ItemStore.Word(data, 0x4eba);
            int originalCreatures = originalRegistry == 0 ? 0 : ItemStore.Word(records[originalRegistry], 0);
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, games[0], handles);
            bool hasHrungnir = originalRegistry != 0 && Enumerable.Range(0, originalCreatures)
                .Any(i => records[ItemStore.Word(records[originalRegistry], 4 + i * 2)][1] == 74);
            if (hasHrungnir)
            {
                if (ItemStore.Word(data, 0x96) != 20) throw new InvalidDataException("Hrungnir appeared outside its fixed level20 room.");
                hrungnirCases++;
            }
            var result = levels.AdvanceTurns(trace.GetProperty("elapsed").GetUInt16(), trace.GetProperty("stop").GetBoolean());
            if (result.NativeResult != trace.GetProperty("success").GetBoolean())
                throw new InvalidDataException($"Dungeon scheduler case{count} result/message order differs from native.");
            var nativeMessages = trace.GetProperty("messages").EnumerateArray().Select(message => message.GetString()!).ToArray();
            if (!levels.Messages.SequenceEqual(nativeMessages))
                throw new InvalidDataException($"Dungeon scheduler case{count} native messages [{string.Join(" | ", nativeMessages)}] differ from managed [{string.Join(" | ", levels.Messages)}].");
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expected[offset]) throw new InvalidDataException($"Dungeon scheduler case{count} state{offset:x4} differs: {data[offset]:x2}/{expected[offset]:x2}.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            if (actual.Count != after.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Dungeon scheduler heap count differs from native.");
            foreach (var pair in after.GetProperty("records").EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Dungeon scheduler case{count} heap record{pair.Name} differs from native.");
            if (items.ReserveHandle() != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Dungeon scheduler allocation counter differs from native.");
            ushort registry = ItemStore.Word(data, 0x4eba);
            int creatures = registry == 0 ? 0 : ItemStore.Word(items.Record(registry), 0);
            int addedCreatures = creatures - originalCreatures;
            ushort level = ItemStore.Word(data, 0x96);
            if (level is >= 3 and <= 5)
            { spawned += addedCreatures; if (addedCreatures == 1) singles++; if (addedCreatures == 2) doubles++; }
            if (level == 9)
            {
                level9Cases++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000)
                {
                    level9Hourly++;
                    int width = ItemStore.Word(expected, 0x482), height = ItemStore.Word(expected, 0x480);
                    if (Enumerable.Range(0, width * height).Any(cell => expected[0xce2 + cell * 3] is 1 or 2))
                        throw new InvalidDataException("Native fixed level9 gained a procedural spawn tile.");
                }
            }
            if (level == 10)
            {
                level10Cases++; level10Spawned += addedCreatures;
                if (addedCreatures == 1) level10Singles++;
                if (addedCreatures == 2) level10Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level10Hourly++;
            }
            if (level == 11)
            {
                level11Cases++; level11Spawned += addedCreatures;
                if (addedCreatures == 1) level11Singles++;
                if (addedCreatures == 2) level11Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level11Hourly++;
            }
            if (level == 12)
            {
                level12Cases++; level12Spawned += addedCreatures;
                if (addedCreatures == 1) level12Singles++;
                if (addedCreatures == 2) level12Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level12Hourly++;
            }
            if (level == 13)
            {
                level13Cases++; level13Spawned += addedCreatures;
                if (addedCreatures == 1) level13Singles++;
                if (addedCreatures == 2) level13Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level13Hourly++;
            }
            if (level == 14)
            {
                level14Cases++; level14Spawned += addedCreatures;
                if (addedCreatures == 1) level14Singles++;
                if (addedCreatures == 2) level14Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level14Hourly++;
            }
            if (level == 15)
            {
                level15Cases++; level15Spawned += addedCreatures;
                if (addedCreatures == 1) level15Singles++;
                if (addedCreatures == 2) level15Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level15Hourly++;
            }
            if (level == 16)
            {
                level16Cases++; level16Spawned += addedCreatures;
                if (addedCreatures == 1) level16Singles++;
                if (addedCreatures == 2) level16Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level16Hourly++;
            }
            if (level == 17)
            {
                level17Cases++; level17Spawned += addedCreatures;
                if (addedCreatures == 1) level17Singles++;
                if (addedCreatures == 2) level17Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level17Hourly++;
            }
            if (level == 18)
            {
                level18Cases++; level18Spawned += addedCreatures;
                if (addedCreatures == 1) level18Singles++;
                if (addedCreatures == 2) level18Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level18Hourly++;
            }
            if (level == 19)
            {
                level19Cases++; level19Spawned += addedCreatures;
                if (addedCreatures == 1) level19Singles++;
                if (addedCreatures == 2) level19Doubles++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level19Hourly++;
            }
            if (level == 20)
            {
                level20Cases++;
                if (trace.GetProperty("elapsed").GetUInt16() == 36000) level20Hourly++;
            }
            count++;
        }
        if (count != 608 || spawned != 68 || singles != 28 || doubles != 20 || level9Cases != 40 || level9Hourly != 8 ||
            level10Cases != 40 || level10Hourly != 8 || level10Spawned != 15 || level10Singles != 7 || level10Doubles != 4 ||
            level11Cases != 40 || level11Hourly != 8 || level11Spawned != 18 || level11Singles != 10 || level11Doubles != 4 ||
            level12Cases != 40 || level12Hourly != 8 || level12Spawned != 18 || level12Singles != 10 || level12Doubles != 4 ||
            level13Cases != 40 || level13Hourly != 8 || level13Spawned != 18 || level13Singles != 6 || level13Doubles != 6 ||
            level14Cases != 40 || level14Hourly != 8 || level14Spawned != 19 || level14Singles != 11 || level14Doubles != 4 ||
            level15Cases != 40 || level15Hourly != 8 || level15Spawned != 23 || level15Singles != 9 || level15Doubles != 7 ||
            level16Cases != 40 || level16Hourly != 8 || level16Spawned != 23 || level16Singles != 7 || level16Doubles != 8 ||
            level17Cases != 40 || level17Hourly != 8 || level17Spawned != 19 || level17Singles != 7 || level17Doubles != 6 ||
            level18Cases != 40 || level18Hourly != 8 || level18Spawned != 23 || level18Singles != 13 || level18Doubles != 5 ||
            level19Cases != 40 || level19Hourly != 8 || level19Spawned != 27 || level19Singles != 3 || level19Doubles != 12 ||
            level20Cases != 40 || level20Hourly != 8 || hrungnirCases != 24)
            throw new InvalidDataException("Dungeon scheduler cases missing.");
        Console.WriteLine($"PASS live dungeon spawning: all{count} native scheduler states replayed, including {hrungnirCases} level20 Hrungnir rosters.");
    }
}
