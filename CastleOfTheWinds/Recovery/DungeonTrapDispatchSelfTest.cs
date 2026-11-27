using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DungeonTrapDispatchSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-trap-dispatch-episode-1.json.gz"));
        string populationPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz"));
        string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz"));
        string fixedCampaignPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz"));
        string clockConstructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-level20-clock-constructor-episode-1.json.gz"));
        string clockTrapPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/dungeon-trap13-level20-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        using var clockTrapFile = File.OpenRead(clockTrapPath); using var clockTrapGzip = new GZipStream(clockTrapFile, CompressionMode.Decompress); using var clockTrapOracle = JsonDocument.Parse(clockTrapGzip);
        var root = oracle.RootElement; var clockTrapRoot = clockTrapOracle.RootElement; var image = games[0];
        byte[] code = image.Data(image.Segments[17]); string dispatcherHash = Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0xb70, 0x18f5 - 0xb70)));
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("populationSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(populationPath))) ||
            root.GetProperty("constructorSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(constructorPath))) ||
            root.GetProperty("fixedCampaignSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixedCampaignPath))) ||
            root.GetProperty("dispatcherSha256").GetString() != dispatcherHash || clockTrapRoot.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            clockTrapRoot.GetProperty("populationSha256").GetString() != root.GetProperty("populationSha256").GetString() ||
            clockTrapRoot.GetProperty("constructorSha256").GetString() != root.GetProperty("constructorSha256").GetString() ||
            clockTrapRoot.GetProperty("fixedCampaignSha256").GetString() != root.GetProperty("fixedCampaignSha256").GetString() ||
            clockTrapRoot.GetProperty("clockConstructorSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(clockConstructorPath))) ||
            clockTrapRoot.GetProperty("dispatcherSha256").GetString() != dispatcherHash)
            throw new InvalidDataException("Dungeon trap fixture source mismatch.");
        JsonElement[] clockTrapCases = clockTrapRoot.GetProperty("cases").EnumerateArray().ToArray();
        if (clockTrapCases.Length != 1 || clockTrapCases[0].GetProperty("level").GetUInt16() != 20 || clockTrapCases[0].GetProperty("kind").GetByte() != 13 ||
            clockTrapCases[0].GetProperty("x").GetInt32() != 26 || clockTrapCases[0].GetProperty("y").GetInt32() != 32)
            throw new InvalidDataException("Level20 kind13 fixture must target the native clock-seeded trap at (26,32).");
        int count = 0, level6Count = 0, level14Count = 0, level17Count = 0, level18Count = 0, level20Kind13Count = 0, fixedLevel8Count = 0; var kinds = new HashSet<byte>(); var levelsSeen = new HashSet<ushort>();
        var fixedLevel8Cells = new HashSet<(byte Kind, int X, int Y)>();
        foreach (var trace in root.GetProperty("cases").EnumerateArray().Concat(clockTrapCases))
        {
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle == 0) continue;
                handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle);
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, image, before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, image, handles);
            ushort level = ItemStore.Word(data, 0x96); levelsSeen.Add(level); if (level == 6) level6Count++; if (level == 14) level14Count++; if (level == 17) level17Count++; if (level == 18) level18Count++; if (level == 20) level20Kind13Count++;
            byte kind = trace.GetProperty("kind").GetByte(); kinds.Add(kind);
            if (kind == 12 && trace.GetProperty("branchId").GetString() != "episode1-trap-kind12-sleep")
                throw new InvalidDataException("Native trap kind12 capture is missing its branch ID.");
            if (kind == 12 && trace.GetProperty("messages").EnumerateArray().Last().GetProperty("mode").GetInt32() != 1)
                throw new InvalidDataException("Native sleep trap must retain its mode-one follow-up message.");
            if (level == 8)
            {
                fixedLevel8Count++;
                fixedLevel8Cells.Add((kind, trace.GetProperty("x").GetInt32(), trace.GetProperty("y").GetInt32()));
            }
            int cell = 0xce2 + (trace.GetProperty("y").GetInt32() * 64 + trace.GetProperty("x").GetInt32()) * 3;
            JsonElement terrainOverride = trace.GetProperty("terrainOverride");
            if (terrainOverride.ValueKind != JsonValueKind.Null)
            {
                int terrain = terrainOverride.GetInt32(); byte[] graphics = image.Data(image.Segments[20]);
                if (level != 18 || kind != 4 || data[cell] != terrain || terrain != 61 || graphics[0x10f + terrain * 4] != 11)
                    throw new InvalidDataException("Native level18 kind4 category11 trap must retain its terrain61 override.");
            }
            byte trapIndex = data[cell + 2];
            if ((levels.World.MapObjects[trapIndex][4] & 0x7f) != kind) throw new InvalidDataException($"Dungeon trap case{count} fixture kind differs from its native object.");
            string[] messages = levels.TriggerTrap(trapIndex);
            var expectedMessages = trace.GetProperty("messages").EnumerateArray().Select(message =>
            {
                if (message.GetProperty("mode").GetInt32() != (kind == 12 && message.GetProperty("id").GetUInt16() == 0x33c ? 1 : 0))
                    throw new InvalidDataException("Dungeon trap fixture includes an unrecovered message mode.");
                return message.GetProperty("kind").GetString() switch
                {
                    "id" => OriginalTextRecovery.Read(image, message.GetProperty("id").GetUInt16()),
                    "text" => message.GetProperty("text").GetString()!,
                    _ => throw new InvalidDataException("Unknown native trap-message capture.")
                };
            }).ToArray();
            if (!messages.SequenceEqual(expectedMessages)) throw new InvalidDataException($"Dungeon trap case{count} message order differs from native.");
            byte[] expectedData = Convert.FromHexString(after.GetProperty("data").GetString()!);
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Dungeon trap case{count} data{offset:x4} differs from native: {data[offset]:x2}/{expectedData[offset]:x2}.");
            if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException($"Dungeon trap case{count} allocation order differs from native.");
            var actualRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actualRecords.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = after.GetProperty("records");
            if (actualRecords.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException($"Dungeon trap case{count} heap count differs from native.");
            foreach (var pair in expectedRecords.EnumerateObject())
                if (!actualRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Dungeon trap case{count} heap record{pair.Name} differs from native.");
            if (kind == 18)
            {
                var expiryMessage = trace.GetProperty("expiryMessages").EnumerateArray().Single();
                ushort expiryText = expiryMessage.GetProperty("id").GetUInt16();
                if (expiryMessage.GetProperty("kind").GetString() != "id" || expiryMessage.GetProperty("mode").GetInt32() != 1 || expiryText != 0x2ba)
                    throw new InvalidDataException("Native kind18 expiry message differs from the type64 callback.");
                levels.AdvancePlayerExpiry(30);
                if (!levels.Messages.SequenceEqual([OriginalTextRecovery.Read(image, expiryText)]))
                    throw new InvalidDataException("Dungeon trap kind18 expiry message differs from native.");
                byte[] expiryData = Convert.FromHexString(trace.GetProperty("expiryAfter").GetProperty("data").GetString()!);
                for (int offset = 0; offset < 0x6000; offset++)
                    if (data[offset] != expiryData[offset]) throw new InvalidDataException($"Dungeon trap kind18 expiry data{offset:x4} differs from native.");
                if (items.NextHandle != trace.GetProperty("expiryAfter").GetProperty("nextHandle").GetUInt16())
                    throw new InvalidDataException("Dungeon trap kind18 expiry allocation position differs from native.");
                var expiryRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) expiryRecords.Add(levels.FreeObjectHandle, new byte[8]);
                var expectedExpiryRecords = trace.GetProperty("expiryAfter").GetProperty("records");
                if (expiryRecords.Count != expectedExpiryRecords.EnumerateObject().Count() || expectedExpiryRecords.EnumerateObject().Any(pair =>
                    !expiryRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))))
                    throw new InvalidDataException("Dungeon trap kind18 expiry heap differs from native.");
            }
            if (count == 0)
            {
                byte[] trap = levels.World.MapObjects[data[cell + 2]]; trap[4] = (byte)((trap[4] & 0x80) | 127);
                byte[] savedData = data.ToArray(); var savedRecords = actualRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                string[] defaultMessages = levels.TriggerTrap(data[cell + 2]);
                if (defaultMessages.Length != 0 || !data.SequenceEqual(savedData) || savedRecords.Any(pair =>
                    !actualRecords.TryGetValue(pair.Key, out var value) || !pair.Value.SequenceEqual(value)))
                    throw new InvalidDataException("Default kind127 changed its already-cleared trap state.");
                foreach (byte missingKind in new byte[] {22,23})
                {
                    trap[4] = (byte)((trap[4] & 0x80) | missingKind);
                    savedData = data.ToArray(); savedRecords = actualRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                    string? refusal = null; try { levels.TriggerTrap(data[cell + 2]); } catch (NotSupportedException error) { refusal = error.Message; }
                    var currentRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                        .ToDictionary(pair => pair.Key, pair => pair.Value);
                    if (levels.FreeObjectHandle != 0) currentRecords.Add(levels.FreeObjectHandle, new byte[8]);
                    if (refusal != "Trap dispatch 1088:0b70 needs its effect, storage or destination operation recovered." || !data.SequenceEqual(savedData) || items.NextHandle != after.GetProperty("nextHandle").GetUInt16() ||
                        savedRecords.Count != currentRecords.Count || savedRecords.Any(pair => !currentRecords.TryGetValue(pair.Key, out var value) || !pair.Value.SequenceEqual(value)))
                        throw new InvalidDataException("Unrecovered dungeon trap did not refuse before mutation.");
                }
            }
            count++;
        }
        int trapdoorCount = 0; var distances = new HashSet<int>();
        foreach (var trace in root.GetProperty("trapdoors").EnumerateArray())
        {
            if (!trace.GetProperty("syntheticType11").GetBoolean())
                throw new InvalidDataException("The level6 type11 probe must remain labelled synthetic.");
            int distance = trace.GetProperty("distance").GetInt32(); distances.Add(distance);
            byte[] beforeData = Convert.FromHexString(trace.GetProperty("before").GetProperty("data").GetString()!);
            byte[] afterData = Convert.FromHexString(trace.GetProperty("after").GetProperty("data").GetString()!);
            ushort destination = trace.GetProperty("destination").GetUInt16();
            var calls = trace.GetProperty("loaderCalls").EnumerateArray().Single().EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            uint random = trace.GetProperty("seed").GetUInt32();
            if (!calls.SequenceEqual(new ushort[] { 0, ushort.MaxValue, destination }) || destination != 6 + distance ||
                ItemStore.Word(beforeData, 0x96) != 6 || ItemStore.Word(afterData, 0x96) != 6 ||
                !LevelWorld.TryTrapdoorDestination(6, ref random, out ushort selected) || selected != destination ||
                ItemStore.Read32(afterData, 0x4eb2) != random)
                throw new InvalidDataException($"Native trapdoor prefix case {trapdoorCount} destination or RNG differs from original instructions.");
            int cell = 0xce2 + (trace.GetProperty("y").GetInt32() * 64 + trace.GetProperty("x").GetInt32()) * 3;
            byte index = beforeData[cell + 2]; ushort objectHandle = ItemStore.Word(beforeData, 0x4960 + index * 2);
            var beforeRecords = trace.GetProperty("before").GetProperty("records"); var afterRecords = trace.GetProperty("after").GetProperty("records");
            byte[] beforeTrap = Convert.FromHexString(beforeRecords.GetProperty(objectHandle.ToString()).GetString()!);
            byte[] afterTrap = Convert.FromHexString(afterRecords.GetProperty(objectHandle.ToString()).GetString()!);
            if ((beforeTrap[4] & 0x7f) != 11 || afterTrap[4] != (byte)(beforeTrap[4] | 0x80) ||
                afterData[cell + 1] != (byte)(beforeData[cell + 1] & 0xef) ||
                trace.GetProperty("messages").EnumerateArray().Single().GetProperty("id").GetUInt16() != 0x233 ||
                trace.GetProperty("messages").EnumerateArray().Single().GetProperty("mode").GetInt32() != 0 ||
                trace.GetProperty("before").GetProperty("nextHandle").GetUInt16() != trace.GetProperty("after").GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"Native trapdoor prefix case {trapdoorCount} object or message differs from the dispatcher.");
            foreach (var pair in beforeRecords.EnumerateObject())
                if (pair.Name != objectHandle.ToString() && afterRecords.GetProperty(pair.Name).GetString() != pair.Value.GetString())
                    throw new InvalidDataException($"Native trapdoor prefix case {trapdoorCount} changed an unrelated record.");
            trapdoorCount++;
        }
        if (count != 37 || level6Count != 14 || level14Count != 3 || level17Count != 1 || level18Count != 1 || level20Kind13Count != 1 || fixedLevel8Count != 2 ||
            !levelsSeen.SetEquals(new ushort[] { 3, 4, 6, 8, 14, 17, 18, 20 }) || kinds.Count != 14 ||
            !Enumerable.Range(1, 10).All(value => kinds.Contains((byte)value)) || !kinds.Contains(12) || !kinds.Contains(13) || !kinds.Contains(15) || !kinds.Contains(18) ||
            !fixedLevel8Cells.SetEquals([(1, 18, 9), (5, 5, 24)]))
            throw new InvalidDataException("Dungeon trap fixture must cover types1..10 on levels3/4/6, type15 on level14, kind13 on the native level20 map, and the fixed level8 traps.");
        if (trapdoorCount != 3 || !distances.SetEquals(new[] { 1, 2, 3 })) throw new InvalidDataException("Trapdoor fixture must cover destinations7/8/9 from level6.");
        Console.WriteLine($"PASS dungeon traps: {count} native cases cover kinds1..10,12,13,15 and18, including the sleep trap's delayed turn, the level20 slow type32 queue entry, level18 kind4 on terrain61/category11, level14, level17 expiry, both fixed level8 traps and all3 synthetic level6 target/RNG probes; unknown kinds refuse without mutation.");
    }

}
