using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class FountainDrinkSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/fountain-drink-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(input);
        var root = oracle.RootElement; byte[] code = games[0].Data(games[0].Segments[17]);
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 ||
            root.GetProperty("commandSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x2134, 0x200))) ||
            root.GetProperty("category9HealingEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x233e, 9)) ||
            root.GetProperty("category9MediumHealingEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2386, 9)) ||
            root.GetProperty("category9SummonEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2347, 9)) ||
            root.GetProperty("category5HealingEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2431, 9)) ||
            root.GetProperty("category5MediumHealingEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2470, 9)) ||
            root.GetProperty("category5SpeedEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2479, 9)) ||
            root.GetProperty("category5PoisonCureEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x243a, 9)) ||
            root.GetProperty("category9Type32Entry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2350, 9)) ||
            root.GetProperty("category9RuneOfReturnEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2359, 9)) ||
            root.GetProperty("category9ClairvoyanceEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2362, 9)) ||
            root.GetProperty("category5Type32Entry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2443, 9)) ||
            root.GetProperty("category5ObjectRevealEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x245e, 9)) ||
            root.GetProperty("category9ObjectRevealEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2374, 9)) ||
            root.GetProperty("category5TrapRevealEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2467, 9)) ||
            root.GetProperty("category5MonsterDetectionEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x2455, 9)) ||
            root.GetProperty("category9MonsterDetectionEntry").GetString() != Convert.ToHexStringLower(code.AsSpan(0x236b, 9)))
            throw new InvalidDataException("Fountain command fixture source differs from the original executable.");

        int count = 0;
        foreach (var trace in root.GetProperty("traces").EnumerateArray())
        {
            string traceName = trace.GetProperty("name").GetString()!;
            var before = trace.GetProperty("before"); var after = trace.GetProperty("after");
            var drinkState = trace.TryGetProperty("pending", out var pending) ? pending : after;
            byte[] initialData = Convert.FromHexString(before.GetProperty("data").GetString()!);
            byte[] data = initialData.ToArray();
            if (traceName.StartsWith("category9-thief-summon-", StringComparison.Ordinal))
            {
                string[] expectedSearches = traceName.EndsWith("adjacent-remains", StringComparison.Ordinal)
                    ? ["adjacent"] : ["adjacent", "fallback"];
                int height = ItemStore.Word(data, 0x480), width = ItemStore.Word(data, 0x482);
                int[] expectedBounds = traceName.EndsWith("adjacent-remains", StringComparison.Ordinal)
                    ? [6, 6, 100, 10, 100]
                    : traceName.EndsWith("fallback-removed", StringComparison.Ordinal)
                        ? [height, width, 6, 6, 100, 10, 100] : [height, width, 100];
                string[] searches = trace.GetProperty("searches").EnumerateArray().Select(value => value.GetString()!).ToArray();
                int[] bounds = trace.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetInt32()).ToArray();
                if (!searches.SequenceEqual(expectedSearches) || !bounds.SequenceEqual(expectedBounds))
                    throw new InvalidDataException($"Fountain native summon case {traceName} has an unexpected search/RNG path.");
                int roll = trace.GetProperty("roll").GetInt32();
                if (traceName.EndsWith("adjacent-remains", StringComparison.Ordinal) && roll <= 33 ||
                    traceName.EndsWith("fallback-removed", StringComparison.Ordinal) && roll > 33)
                    throw new InvalidDataException($"Fountain native summon case {traceName} has an unexpected depletion outcome.");
            }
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
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, games[0], handles);
            if (traceName == "category5-poison-cure-remains")
            {
                ushort listHandle = ItemStore.Word(data, TimedDamageQueue.SlowPointer);
                foreach (ushort callback in new ushort[] { 31, 120 })
                {
                    ItemStore.Put(items.Record(listHandle), TimedEffectRules.HeaderBytes + 2, callback);
                    Action restore = levels.CaptureRollback();
                    levels.DrinkFromFountain();
                    if (ItemStore.Word(items.Record(listHandle), TimedEffectRules.HeaderBytes + 2) != callback)
                        throw new InvalidDataException($"Fountain poison cure consumed retained native type{callback} row.");
                    restore();
                }
                byte[] list = items.Record(listHandle);
                ItemStore.Put(list, TimedEffectRules.HeaderBytes + 2, 124);
                byte[] savedData = data.ToArray(); var savedRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool refused = false;
                try { levels.DrinkFromFountain(); }
                catch (NotSupportedException ex) { refused = ex.Message.Contains("additional effect integration", StringComparison.OrdinalIgnoreCase); }
                if (!refused || !data.SequenceEqual(savedData) || items.NextHandle != before.GetProperty("nextHandle").GetUInt16() ||
                    savedRecords.Count != items.Records.Count || savedRecords.Any(pair => !items.Records.TryGetValue(pair.Key, out var value) || !pair.Value.SequenceEqual(value)))
                    throw new InvalidDataException("Fountain poison-cure preflight mutated unsupported timed effects.");
                ItemStore.Put(list, TimedEffectRules.HeaderBytes + 2, TimedDamageQueue.Damage32);
            }
            string[] messages = levels.DrinkFromFountain();
            var startMessages = trace.TryGetProperty("startMessages", out var nativeStartMessages) ? nativeStartMessages : trace.GetProperty("messages");
            var expectedMessages = startMessages.EnumerateArray().Select(message =>
            {
                if (message.GetProperty("kind").GetString() == "id")
                {
                    int mode = message.GetProperty("mode").GetInt32(); ushort id = message.GetProperty("id").GetUInt16();
                    if (mode is not (0 or 1)) throw new InvalidDataException("Fountain message mode is not recovered.");
                    return OriginalTextRecovery.Read(games[0], id);
                }
                if (message.GetProperty("kind").GetString() == "text" && message.GetProperty("mode").GetInt32() == 1)
                    return message.GetProperty("text").GetString()!;
                if (message.GetProperty("kind").GetString() == "modal") return message.GetProperty("text").GetString()!;
                throw new InvalidDataException("Unknown native fountain message capture.");
            }).ToArray();
            if (!messages.SequenceEqual(expectedMessages)) throw new InvalidDataException($"Fountain case{count} message order differs from native.");
            byte[] expectedData = Convert.FromHexString(drinkState.GetProperty("data").GetString()!);
            if (traceName == "category9-thief-summon-closed-door-no-safe-cell")
            {
                int doorCell = 0xce2 + ((trace.GetProperty("y").GetInt32() - 1) * 64 + trace.GetProperty("x").GetInt32()) * 3;
                if (initialData[doorCell] != 16 || expectedData[doorCell] != 16 ||
                    !expectedMessages.SequenceEqual(["No space"]) ||
                    before.GetProperty("records").EnumerateObject().Count() != after.GetProperty("records").EnumerateObject().Count())
                    throw new InvalidDataException("Fountain summon must reject a closed door as a Thief destination.");
            }
            if ((traceName == "category5-medium-healing-minimum-remains" && ItemStore.Word(expectedData, 0x4cfc) != 17) ||
                (traceName == "category9-medium-healing-capped-removed" && ItemStore.Word(expectedData, 0x4cfc) != 100))
                throw new InvalidDataException($"Fountain medium-healing case {traceName} has unexpected health.");
            if (trace.TryGetProperty("revealObject", out var reveal) && reveal.GetBoolean())
            {
                int offset = 0xce2 + trace.GetProperty("revealedCell").GetInt32() * 3;
                if (initialData[offset + 1] != 0 || (expectedData[offset + 1] & 2) == 0 ||
                    initialData[offset + 2] != trace.GetProperty("revealedObjectIndex").GetByte())
                    throw new InvalidDataException($"Fountain object-reveal case {traceName} does not expose a hidden floor pile.");
            }
            if (trace.TryGetProperty("trapReveal", out var revealTraps) && revealTraps.GetBoolean())
            {
                int[] bounds = trace.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetInt32()).ToArray();
                int[] values = trace.GetProperty("randomValues").EnumerateArray().Select(value => value.GetInt32()).ToArray();
                bool removed = traceName.EndsWith("removed", StringComparison.Ordinal);
                if (!bounds.SequenceEqual(new[] { 100, 100, 100 }) || values[0] <= 2 || values[1] > 4 || (values[2] <= 33) != removed)
                    throw new InvalidDataException($"Fountain trap-reveal case {traceName} has an unexpected trap/depletion RNG path.");
                int trapIndex = 0;
                foreach (var trap in trace.GetProperty("trapCells").EnumerateArray())
                {
                    int offset = 0xce2 + (trap[1].GetInt32() * 64 + trap[0].GetInt32()) * 3;
                    bool shouldReveal = trapIndex == 0 || trapIndex == 1 && values[0] > 2 || trapIndex == 2 && values[1] > 4;
                    byte flags = expectedData[offset + 1];
                    if (shouldReveal ? (flags & 2) == 0 || (flags & 0x10) != 0 : flags != trap[2].GetByte())
                        throw new InvalidDataException($"Fountain trap-reveal case {traceName} has an unexpected trap flag update.");
                    trapIndex++;
                }
            }
            if (traceName.StartsWith("category5-type32-damage-", StringComparison.Ordinal) ||
                traceName.StartsWith("category9-type32-damage-", StringComparison.Ordinal))
            {
                if (trace.GetProperty("randomBounds").GetArrayLength() != 1 || trace.GetProperty("randomBounds")[0].GetInt32() != 100)
                    throw new InvalidDataException($"Fountain type32 case {traceName} has an unexpected RNG path.");
                string expectedHealth = traceName.EndsWith("lethal", StringComparison.Ordinal) ? "0000" :
                    traceName.EndsWith("resistant-removed", StringComparison.Ordinal) ? "3200" : "2d00";
                if (!expectedData.AsSpan(0x4cfc, 2).SequenceEqual(Convert.FromHexString(expectedHealth)) ||
                    expectedData[0x4eb6] != (traceName.EndsWith("lethal", StringComparison.Ordinal) ? 4 : 1))
                    throw new InvalidDataException($"Fountain type32 case {traceName} has unexpected health or death state.");
                if (traceName.EndsWith("lethal", StringComparison.Ordinal) &&
                    !System.Text.Encoding.Latin1.GetString(expectedData.AsSpan(0x4d8e, 80)).Split('\0')[0].Equals("Killed by a poison", StringComparison.Ordinal))
                    throw new InvalidDataException("Lethal fountain type32 case has an unexpected death reason.");
            }
            if (traceName == "category9-rune-of-return-remains")
            {
                int[] bounds = trace.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetInt32()).ToArray();
                int[] values = trace.GetProperty("randomValues").EnumerateArray().Select(value => value.GetInt32()).ToArray();
                if (!bounds.SequenceEqual([2, 100]) || !values.SequenceEqual([0, 1]) ||
                    !expectedData.AsSpan(0x4e1e, 10).SequenceEqual(new byte[] { 1, 0, 127, 0, 0, 0, 0, 0, 0, 0 }) ||
                    ItemStore.Word(expectedData, 0x508) != 1 || expectedMessages.Length != 1 ||
                    expectedMessages[0] != OriginalTextRecovery.Read(games[0], 0x2b3))
                    throw new InvalidDataException("Fountain Rune of Return duration, pending flag, depletion RNG or message differs from native.");
            }
            if (traceName == "category5-speed-increase-remains")
            {
                int[] bounds = trace.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetInt32()).ToArray();
                if (!bounds.SequenceEqual([100]) || trace.GetProperty("randomValues")[0].GetInt32() != 34 ||
                    ItemStore.Word(expectedData, 0x4d14) != unchecked((ushort)(ItemStore.Word(initialData, 0x4d14) + 50)) ||
                    expectedMessages.Length != 1 || expectedMessages[0] != OriginalTextRecovery.Read(games[0], 0x2ba))
                    throw new InvalidDataException("Fountain speed increase, depletion RNG or message differs from native.");
            }
            for (int offset = 0; offset < 0x6000; offset++)
                if (data[offset] != expectedData[offset]) throw new InvalidDataException($"Fountain case{count} data{offset:x4} differs from native: {data[offset]:x2}/{expectedData[offset]:x2}.");
            if (items.NextHandle != drinkState.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException($"Fountain case{count} handle allocation differs from native.");
            var actualRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actualRecords.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = drinkState.GetProperty("records");
            if (actualRecords.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException($"Fountain case{count} heap count differs from native.");
            foreach (var pair in expectedRecords.EnumerateObject())
                if (!actualRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Fountain case{count} heap record{pair.Name} differs from native.");

            if (trace.TryGetProperty("pending", out _))
            {
                if (ItemStore.Word(data, 0x98) != 6 || ItemStore.Word(data, 0x830) != 6 || ItemStore.Word(data, 0x32a) != 0x29 ||
                    ItemStore.Word(data, 0x32e) != 0 || !trace.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual([100]))
                    throw new InvalidDataException("Fountain Clairvoyance pending state or depletion RNG differs from native.");
                var nativeTargetMessages = trace.GetProperty("targetMessages").EnumerateArray().Select(message =>
                    OriginalTextRecovery.Read(games[0], message.GetProperty("id").GetUInt16())).ToArray();
                if (trace.TryGetProperty("target", out var target))
                    levels.CompleteClairvoyanceTarget(new(target[0].GetInt16(), target[1].GetInt16()));
                else
                    levels.CancelClairvoyanceTarget();
                if (!levels.Messages.SequenceEqual(nativeTargetMessages))
                    throw new InvalidDataException($"Fountain case{count} target message differs from native.");
                byte[] finalData = Convert.FromHexString(after.GetProperty("data").GetString()!);
                for (int offset = 0; offset < 0x6000; offset++)
                    if (data[offset] != finalData[offset]) throw new InvalidDataException($"Fountain case{count} target data{offset:x4} differs from native.");
                if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException($"Fountain case{count} target handle allocation differs from native.");
                var finalRecords = after.GetProperty("records");
                actualRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) actualRecords.Add(levels.FreeObjectHandle, new byte[8]);
                if (actualRecords.Count != finalRecords.EnumerateObject().Count() || finalRecords.EnumerateObject().Any(pair =>
                    !actualRecords.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))))
                    throw new InvalidDataException($"Fountain case{count} target heap differs from native.");

                if (traceName is "category5-clairvoyance-target-remains" or "category9-clairvoyance-target-remains")
                {
                    var sessionData = initialData.ToArray();
                    var sessionRecords = before.GetProperty("records").EnumerateObject()
                        .ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
                    var sessionObjects = new Dictionary<byte, byte[]>();
                    ushort playerHandle = ItemStore.Word(sessionData, 0x4dea);
                    for (int index = 1; index < 256; index++)
                    {
                        ushort handle = ItemStore.Word(sessionData, 0x4960 + index * 2);
                        if (handle == 0) continue;
                        sessionObjects.Add((byte)index, sessionRecords[handle]); sessionRecords.Remove(handle);
                    }
                    var sessionPlayer = new RecoveredStartingPlayer(sessionData, playerHandle, sessionRecords, []);
                    var sessionWorld = new RecoveredOpeningGame(sessionPlayer, (short)ItemStore.Word(sessionData, 0x482), (short)ItemStore.Word(sessionData, 0x480), sessionObjects);
                    var session = new OpeningGameSession(games[0], sessionWorld, false, null, null);
                    var pendingView = session.DrinkFromFountain();
                    if (pendingView.Casting is not { Phase: "target", SpellIndex: 6, Text: "Command Pending: Magic Spell..." } targetView ||
                        pendingView.Message != OriginalTextRecovery.Read(games[0], 0x206))
                        throw new InvalidDataException("Fountain Clairvoyance session did not enter native target mode.");
                    var completedView = session.TargetSpell(targetView.Id, trace.GetProperty("target")[0].GetInt32(), trace.GetProperty("target")[1].GetInt32());
                    byte[] sessionNativeData = Convert.FromHexString(after.GetProperty("data").GetString()!);
                    if (completedView.Casting is not null || completedView.Message != nativeTargetMessages.Single() ||
                        !session.Data.Slice(0xce2, 0x3000).SequenceEqual(sessionNativeData.AsSpan(0xce2, 0x3000)) ||
                        ItemStore.Word(session.Data, 0x98) != ItemStore.Word(sessionNativeData, 0x98) ||
                        ItemStore.Word(session.Data, 0x830) != ItemStore.Word(sessionNativeData, 0x830) ||
                        ItemStore.Word(session.Data, 0x32a) != ItemStore.Word(sessionNativeData, 0x32a) ||
                        ItemStore.Read32(session.Data, 0x4eb2) != ItemStore.Read32(sessionNativeData, 0x4eb2))
                        throw new InvalidDataException("Fountain Clairvoyance session target view, map, RNG or pending state differs from native.");
                    if (traceName == "category9-clairvoyance-target-remains")
                        CheckNextLevelChoiceBoundary(session, trace.GetProperty("objectIndex").GetByte());
                }
            }

            if (traceName == "healing-fountain-remains")
            {
                byte index = trace.GetProperty("objectIndex").GetByte();
                byte[] savedData = data.ToArray(); var savedRecords = actualRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                uint unsupportedRandom = ItemStore.Read32(data, 0x4eb2);
                bool refused = false;
                try { FountainDrinkRules.Apply(5, data, levels.World.MapObjects[index], [0xff,0xff,0,0,0,0,0,0,0], ref unsupportedRandom); }
                catch (NotSupportedException ex) { refused = ex.Message.Contains("fountain effect", StringComparison.OrdinalIgnoreCase); }
                if (unsupportedRandom != ItemStore.Read32(data, 0x4eb2)) throw new InvalidDataException("Unknown fountain descriptor consumed RNG.");
                var currentRecords = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) currentRecords.Add(levels.FreeObjectHandle, new byte[8]);
                if (!refused || !data.SequenceEqual(savedData) || items.NextHandle != after.GetProperty("nextHandle").GetUInt16() ||
                    savedRecords.Count != currentRecords.Count || savedRecords.Any(pair => !currentRecords.TryGetValue(pair.Key, out var value) || !pair.Value.SequenceEqual(value)))
                    throw new InvalidDataException("Unsupported fountain effect did not refuse before mutation.");
            }
            count++;
        }
        if (count != 35) throw new InvalidDataException("Fountain fixture must cover its thirty-five captured command/target cases.");
        WritePreparedNextLevelSave(games[0]);
        Console.WriteLine($"PASS fountain legacy body captures: {count} cases match their animation-skipping data/heap/RNG/message contract; public Clairvoyance and next-level choice boundaries pass. Whole original command comparisons run in the native step suite.");
    }
    static void CheckNextLevelChoiceBoundary(OpeningGameSession session, byte index)
    {
        session.MapObject(index)[4] = 25;
        byte[] fountain = session.MapObject(index).ToArray();
        var pending = session.DrinkFromFountain();
        if (pending.SpellChoice is null || !session.MapObject(index).SequenceEqual(fountain))
            throw new InvalidDataException("Fountain next-level award depleted before its spell choice.");
        byte[] State() => session.Data.ToArray().Concat(BitConverter.GetBytes(session.NextHandle))
            .Concat(session.ItemRecords.OrderBy(pair => pair.Key).SelectMany(pair => BitConverter.GetBytes(pair.Key).Concat(pair.Value)))
            .Concat(session.MapObject(index).ToArray()).ToArray();
        byte[] before = State();
        foreach (Action command in new Action[] { () => session.MovePlayerInput(40), () => session.EncodeApplicationSave() })
        {
            bool refused = false;
            try { command(); }
            catch (NotSupportedException error) when (error.Message.Contains("spell", StringComparison.OrdinalIgnoreCase)) { refused = true; }
            if (!refused || !State().SequenceEqual(before) || session.Snapshot().SpellChoice is null)
                throw new InvalidDataException("Pending fountain choice did not atomically block command/save.");
        }
        bool invalidRefused = false;
        try { session.ChooseSpell(-1); }
        catch (ArgumentOutOfRangeException) { invalidRefused = true; }
        if (!invalidRefused || !State().SequenceEqual(before) || session.Snapshot().SpellChoice is null)
            throw new InvalidDataException("Invalid fountain choice changed its retained continuation.");
        if (session.ChooseSpell(pending.SpellChoice.Choices[0].Index).SpellChoice is not null)
            throw new InvalidDataException("Fountain level-up continuation did not finish after a valid choice.");
    }

    static void WritePreparedNextLevelSave(NeImage image)
    {
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is not { Length: > 0 } endingPath) return;
        // Prepared HTTP component: a real clean-start cache model with one original water-fountain descriptor.
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var world = (RecoveredOpeningGame)typeof(OpeningGameSession).GetProperty("world", flags)!.GetValue(session)!;
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", flags)!.GetValue(session)!;
        byte index = (byte)Enumerable.Range(1,255).First(i => ItemStore.Word(session.Data,0x4960+i*2)==0);
        ushort handle = items.ReserveHandle();
        ((Dictionary<byte,byte[]>)world.MapObjects).Add(index, [0,0,0,0,25,0,0,0]);
        ((Dictionary<byte,ushort>)session.ObjectHandles).Add(index,handle);
        ItemStore.Put(session.Data,0x4960+index*2,handle);
        byte[] terrain = image.Data(image.Segments[20]);
        int cell=0xce2+(session.Data[0x4d1c]*64+session.Data[0x4d1d])*3;
        if (session.Data[cell+2]!=0) throw new InvalidDataException("Prepared fountain would overwrite an original object.");
        session.Data[cell]=(byte)Enumerable.Range(0,256).First(tile => terrain[0x10f+tile*4]==9);
        session.Data[cell+1]|=1;session.Data[cell+2]=index;
        string path=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(endingPath))!,"fountain-next-level.sav");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path,session.EncodeApplicationSave());
    }
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993,8,7,14,22,9,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

}
