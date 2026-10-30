using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedSearchSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "868d7349a42213856d9870d82bfa5e598c1275781f95b8036a171ef51b363405";
    const string NoEffectFixtureHash = "955dda3fd9a2783286b9d4095b503b341ba8d312fd26f8c6f758f2116f0f4349";
    const string CommonMeleeFixtureHash = "46f682f848beed35288875e45ad40bf365bdf15a191c7bfbc01c2a10c5f7a9f8";
    const string PoisonGasFixtureHash = "5e3d40f678f79ec4d683798a4a0c3f291d42e3ee96882a756db6e68035d7b8a0";
    const string EffectMovementFixtureHash = "7a851ef0a76b7d497dde3d84818fe2a851c4c0c7730ddacdb3cf6541bc25ddc5";
    const string LevelTenFixtureHash = "00c5034e1e0d6f299463bf1604bd48dacb1aa6724504ea090b810d5d9b7519f8";
    const string InputHash = "ff90c10ecf623431be85d93b1b2264c44e01e9b98a3b5c1a2afcd59cc07000de";
    const string ResultHash = "6a82a087e7c60b2ed53f8ae6b157962694f2a648c84d60f13af588ed24f1b15b";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-search-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        string fixtureHash = Convert.ToHexStringLower(SHA256.HashData(compressed));
        Require(fixtureHash == FixtureHash, $"C2 generated Search fixture bytes changed: expected {FixtureHash}, got {fixtureHash}.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("inputSha256").GetString() == InputHash &&
                root.GetProperty("resultsSha256").GetString() == ResultHash,
            "C2 generated Search fixture targets a different executable or state.");
        ReplayModeFiveSpawnFallback(games[1], root.GetProperty("spawnModeFiveFallback"));
        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        Require(root.GetProperty("handlerCalls").GetArrayLength() == 227 &&
                root.GetProperty("randomCalls").GetArrayLength() == 40 &&
                sourceRecords.Count == 80 && nativeRecords.Count == sourceRecords.Count &&
                BinaryPrimitives.ReadUInt32LittleEndian(nativeData.AsSpan(0x3d0a)) == 601,
            "C2 native Search trace no longer covers its scheduler, RNG or level-five state.");

        EpisodeTwoStartSession session = CreateSession(games[1], sourceData, sourceRecords);
        EpisodeTwoMoveResult managed;
        try { managed = session.Move(42); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 generated-floor Search did not replay its captured scheduler path.", exception);
        }
        byte[] managedData = session.World.Player.Data;
        int dataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => managedData[index] != nativeData[index], -1);
        if (dataDifference >= 0)
        {
            string differences = string.Join(", ", Enumerable.Range(0, 0x6000)
                .Where(index => managedData[index] != nativeData[index]).Take(40)
                .Select(index => $"{index:x4}:{managedData[index]:x2}/{nativeData[index]:x2}"));
            string recordDifferences = string.Join(", ", nativeRecords.OrderBy(pair => pair.Key)
                .Where(pair => !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                .Take(20).Select(pair =>
                {
                    if (!session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual))
                        return $"{pair.Key:x4}[missing]";
                    string changed = string.Join("/", Enumerable.Range(0, Math.Min(actual.Length, pair.Value.Length))
                        .Where(index => actual[index] != pair.Value[index]).Select(index => $"{index:x2}:{actual[index]:x2}>{pair.Value[index]:x2}"));
                    return $"{pair.Key:x4}[{changed}]";
                }));
            throw new InvalidDataException($"C2 generated-floor Search data differs: {differences}; records: {recordDifferences}.");
        }
        foreach (var pair in nativeRecords.OrderBy(pair => pair.Key))
            if (!session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) || !raw.AsSpan().SequenceEqual(pair.Value))
            {
                int difference = raw is null ? -1 : Enumerable.Range(0, Math.Min(raw.Length, pair.Value.Length))
                    .FirstOrDefault(index => raw[index] != pair.Value[index], -1);
                throw new InvalidDataException($"C2 generated-floor Search retained record {pair.Key} differs at {difference}.");
            }
        Require(managed.Moved && managed.Message is null && session.World.Player.Items.Count == nativeRecords.Count,
            "C2 generated-floor Search message, action result or retained heap count differs from native.");
        ReplayScanCases(games[1], root.GetProperty("scanCases"));
        ReplayLevelCases(games[1], root.GetProperty("levelCases"));
        ReplayGrowthCases(games[1], root.GetProperty("growthCases"));
        ReplayThiefCases(games[1], root.GetProperty("thiefCases"));
        ReplayThiefHealCases(games[1], root.GetProperty("thiefHealCases"));
        ReplayThiefTeleportCases(games[1], root.GetProperty("thiefTeleportCases"));
        ReplayThiefAction3Cases(games[1], root.GetProperty("thiefAction3Cases"));
        string noEffectPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-wizard-no-effect-oracle.json.gz"));
        byte[] noEffectCompressed = File.ReadAllBytes(noEffectPath);
        Require(Convert.ToHexStringLower(SHA256.HashData(noEffectCompressed)) == NoEffectFixtureHash,
            "C2 Wizard no-effect fixture bytes changed.");
        using (var noEffectStream = new MemoryStream(noEffectCompressed))
        using (var noEffectGzip = new GZipStream(noEffectStream, CompressionMode.Decompress))
        using (JsonDocument noEffectDocument = JsonDocument.Parse(noEffectGzip))
        {
            JsonElement noEffectRoot = noEffectDocument.RootElement;
            Require(noEffectRoot.GetProperty("sourceSha256").GetString() == SourceHash &&
                    noEffectRoot.GetProperty("searchFixtureSha256").GetString() == FixtureHash,
                "C2 Wizard no-effect fixture does not match its source Search fixture.");
            ReplayThiefActionNoEffectCases(games[1], noEffectRoot.GetProperty("cases"));
            ReplayThiefEmptySelectorLoop(games[1], noEffectRoot.GetProperty("selectorLoopCases"));
            ReplayThiefEmptySelectorFallback(games[1], noEffectRoot.GetProperty("selectorDefaultCases"));
        }
        ReplayThiefAction9Cases(games[1], root.GetProperty("thiefAction9Cases"));
        ReplayThiefSummonCases(games[1], root.GetProperty("thiefSummonCases"));
        ReplayThiefBoltCases(games[1], root.GetProperty("thiefBoltCases"));
        ReplayThiefNoCastCases(games[1], root.GetProperty("thiefNoCastCases"));
        ReplayThiefSlowExpiryCases(root.GetProperty("thiefSlowExpiryCases"));
        ReplayThiefSlowTickCases(root.GetProperty("thiefSlowTickCases"));
        ReplayThiefSlowDayAdvanceCases(root.GetProperty("thiefSlowDayAdvanceCases"));
        ReplayCommonMeleeCase(games[1]);
        ReplayPoisonGasCase(games[1]);
        ReplayPoisonMovementCase(games[1]);
        ReplayLevelTenSearch(games[1]);

        byte[] guardedData = sourceData.ToArray();
        Dictionary<ushort, byte[]> guardedRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort scheduler = Word(guardedData, 0x4fd2);
        ushort specialActor = Word(guardedRecords[scheduler], 6);
        guardedRecords[specialActor][36] |= 1;
        byte[] guardedBefore = guardedData.ToArray();
        Dictionary<ushort, byte[]> guardedRecordsBefore = guardedRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        EpisodeTwoStartSession guarded = CreateSession(games[1], guardedData, guardedRecords);
        try
        {
            guarded.Move(42);
            throw new InvalidDataException("C2 generated Search accepted an actor descriptor with an unrecovered special route.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains("turn is unrecovered", StringComparison.Ordinal)) { }
        Require(guarded.World.Player.Data.AsSpan().SequenceEqual(guardedBefore) && guardedRecordsBefore.All(pair =>
                guarded.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 generated Search changed the source world before refusing an unsupported actor.");

        byte[] customData = sourceData.ToArray();
        Dictionary<ushort, byte[]> customRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort customActor = Word(customRecords[Word(customData, 0x4fd2)], 6);
        customRecords[customActor][1] = 132;
        EpisodeTwoStartSession customHandler = CreateSession(games[1], customData, customRecords);
        try
        {
            customHandler.Move(42);
            throw new InvalidDataException("C2 generated Search routed an unrecovered custom-handler species through default AI.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains("turn is unrecovered", StringComparison.Ordinal)) { }
        Require(customHandler.World.Player.Data.AsSpan().SequenceEqual(customData) && customRecords.All(pair =>
                customHandler.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 generated Search changed the source world before refusing a custom-handler species.");

        Console.WriteLine("PASS C2 generated-floor Search and movement: exact captured level-ten Search with species77's native default-turn fallthrough, 12 native empty-mask selector refusals, all 12 valid Wizard Summon Undead selectors, no-effect melee fallthrough, captured floors, creature turns, Poison Gas damage/resistance/death and elapsed movement ticks match.");
    }

    static void ReplayModeFiveSpawnFallback(NeImage image, JsonElement item)
    {
        JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        byte[] tiles = image.Data(image.Segments[17]);
        uint random = input.GetProperty("random").GetUInt32();
        MapObjectRecord Resolve(byte index)
        {
            ushort handle = Word(data, 0x4a66 + index * 2);
            if (!records.TryGetValue(handle, out byte[]? record) || record.Length != 8)
                throw new InvalidDataException("C2 mode-five native fixture references an unresolved map object.");
            return new(Word(record, 0), Word(record, 2), record[4], record[5], Word(record, 6));
        }
        MapPosition? point = EpisodeTwoRoomSpawnRules.FindRandom(data, tiles, 5, Resolve, ref random);
        Require(native.GetProperty("found").GetInt32() == 1 && point is MapPosition selected &&
                selected.X == native.GetProperty("x").GetInt16() && selected.Y == native.GetProperty("y").GetInt16() &&
                random == native.GetProperty("random").GetUInt32() &&
                native.GetProperty("randomBounds").EnumerateArray().Select(value => value.GetUInt16())
                    .SequenceEqual(new ushort[] { 64, 64 }) &&
                selected.X == 60 && selected.Y == 32 && (data[0x4e23] != selected.X || data[0x4e22] != selected.Y),
            "C2 mode-five full-map fallback differs from the native generated-floor scan.");
    }

    static void ReplayThiefSummonCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 16, "C2 species-zero summon fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ?? throw new InvalidDataException("C2 species-zero summon actor is missing.");
            ushort state = Word(actor, 30);
            int action = state == 0x400 ? 10 : state == 0x800 ? 11 : 0;
            JsonElement native = item.GetProperty("result");
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            ushort rosterHandle = Word(sourceData, 0x4fd2);
            byte[] sourceRoster = sourceRecords[rosterHandle], nativeRoster = nativeRecords[rosterHandle];
            ushort sourceCount = Word(sourceRoster, 0), nativeCount = Word(nativeRoster, 0);
            ushort summonedHandle = Word(nativeRoster, 4 + sourceCount * 2);
            byte[] summoned = nativeRecords[summonedHandle];
            string spell = action == 10 ? "Summon Monster" : "Summon Undead";
            uint summonDelay = Math.Max(1, (uint)summoned[7] * 50 / summoned[6]);
            string caseName = item.GetProperty("name").GetString()!;
            bool fullMapFallback = caseName.Contains("-full-map-fallback-", StringComparison.Ordinal);
            byte expectedSpecies = item.TryGetProperty("expectedSummonedSpecies", out JsonElement expected)
                ? expected.GetByte() : (byte)74;
            Require((action == 10 && caseName == "adjacent-wizard-selector-action10-counter4-health20" ||
                    action == 11 && (caseName == "adjacent-wizard-selector-action11-counter4-health20" ||
                        caseName.StartsWith("adjacent-wizard-selector-action11-seed", StringComparison.Ordinal))) &&
                    actor[1] == 0 && Word(actor, 2) == 20 && Word(actor, 30) == state && action is 10 or 11 &&
                    Word(actor, 32) == 4 && actor[23] == 28 && actor[22] == 32 && Word(actor, 14) == 50 &&
                    item.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                        call.GetProperty("handler").GetString() == "thief") &&
                    (action != 10 || item.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                        call.GetProperty("handle").GetUInt16() == summonedHandle &&
                        call.GetProperty("mode").GetUInt16() == 1 && call.GetProperty("clock").GetUInt32() == 84)) &&
                    native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                        .Take(2).SequenceEqual(new ushort[] { 4, 1 }) &&
                    (action != 11 || item.GetProperty("speciesSelectionCalls").EnumerateArray()
                        .Where(call => call.GetProperty("function").GetString() == "species-table")
                        .Select(call => call.GetProperty("index").GetUInt16())
                        .SequenceEqual(item.GetProperty("expectedSelectionIndices").EnumerateArray()
                            .Select(index => index.GetUInt16()))) &&
                    (action != 11 || native.GetProperty("randomCalls").EnumerateArray()
                        .Select(call => call.GetProperty("bound").GetUInt16()).Skip(fullMapFallback ? 4 : 2)
                        .Take(item.GetProperty("expectedSelectionIndices").GetArrayLength() - 1)
                        .All(bound => bound == 21)) &&
                    (action != 11 || fullMapFallback == (item.GetProperty("spawnScanCalls").GetArrayLength() == 1 &&
                        item.GetProperty("spawnScanCalls")[0].GetProperty("mode").GetUInt16() == 5)) &&
                    native.GetProperty("statusCalls")[0][1].GetString() == $"The Wizard casts {spell}!" &&
                    native.GetProperty("statusCalls")[1][1].GetString() == "You are interrupted!" &&
                    nativeCount == sourceCount + 1 && summoned[1] ==
                        (action == 10 ? (byte)0 : expectedSpecies) &&
                    summoned[10] == 0x0f && (fullMapFallback
                        ? summoned[22] == 10 && summoned[23] == 21
                        : summoned[22] == 32 && summoned[23] == 30) &&
                    BinaryPrimitives.ReadUInt32LittleEndian(summoned.AsSpan(14)) ==
                        (action == 10 ? 51u : unchecked(51u + summonDelay)) &&
                    ItemStore.Read32(nativeData, 0x3d0a) == 51,
                "C2 species-zero summon probe did not reach its seeded native selector.");

            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            if (action is 10 or 11)
            {
                EpisodeTwoMoveResult managed;
                try { managed = session.Move(42); }
                catch (NotSupportedException exception)
                {
                    throw new InvalidDataException($"C2 generated Search did not replay the captured Summon {(action == 10 ? "Monster" : "Undead")} transaction.", exception);
                }
                string expectedMessage = string.Join("\n", native.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()));
                bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
                bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
                Require(managed.Moved && managed.Message == expectedMessage && dataMatches && heapMatches,
                    $"C2 Summon {(action == 10 ? "Monster" : "Undead")} differs from native state.");
                continue;
            }
            byte[] beforeData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            try
            {
                session.Move(42);
                throw new InvalidDataException($"C2 species-zero summon action{action} was not refused while its native spawn transaction is unrecovered.");
            }
            catch (NotSupportedException exception) when (exception.Message.Contains("turn is unrecovered", StringComparison.Ordinal)) { }
            Require(session.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                    session.World.Player.Items.Count == beforeRecords.Count && beforeRecords.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 species-zero summon action{action} mutated the session before its explicit refusal.");
        }
    }

    static void ReplayThiefBoltCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 4, "C2 Wizard bolt fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            byte[] actor = sourceRecords[item.GetProperty("actorHandle").GetUInt16()];
            int action = Word(actor, 30) switch { 0x10 => 4, 0x20 => 5, 0x40 => 6, _ => 0 };
            string caseName = item.GetProperty("name").GetString()!;
            Require(action is 4 or 5 or 6 && actor[1] == 0 && Word(actor, 2) == 30 &&
                    Word(actor, 32) == 4 && Word(actor, 14) == 50 &&
                    caseName.StartsWith($"adjacent-wizard-bolt-action{action}-health30-mana", StringComparison.Ordinal),
                $"C2 Wizard bolt fixture state is invalid: {caseName}.");
            Require(native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                        .Take(2).SequenceEqual(new ushort[] { 4, 1 }),
                $"C2 Wizard bolt action{action} selector RNG differs from its captured one-bit native path.");
            string nativeCast = native.GetProperty("statusCalls")[0][1].GetString()!;
            string managedCast = EpisodeTwoCreatureAttackTextRecovery.ReadWizardSpell(image, 0, (ushort)(0x206 + action));
            Require(nativeCast == managedCast,
                $"C2 Wizard bolt action{action} message differs: native '{nativeCast}', recovered '{managedCast}'.");
            Require(Word(nativeData, 0x4e02) == unchecked((ushort)(Word(sourceData, 0x4e02) - (action switch { 4 => 8, 5 => 10, _ => 12 }))),
                $"C2 Wizard bolt action{action} mana debit differs from native.");
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(42); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 generated Search did not replay Wizard bolt action{action}.", exception);
            }
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
            bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
            string expectedMessage = string.Join("\n", native.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            string? expectedDeathReason = nativeData[0x4fce] == 4
                ? Encoding.Latin1.GetString(nativeData.AsSpan(0x4e94, 80)).Split('\0')[0] : null;
            if (!managed.Moved || managed.Message != expectedMessage || !dataMatches || !heapMatches)
            {
                int firstDataDifference = Enumerable.Range(0, 0x6000)
                    .FirstOrDefault(index => session.World.Player.Data[index] != nativeData[index], -1);
                string recordDifferences = string.Join(",", nativeRecords.Where(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) || !raw.AsSpan().SequenceEqual(pair.Value))
                    .Take(5).Select(pair =>
                    {
                        if (!session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw)) return $"{pair.Key:x4}:missing";
                        int offset = Enumerable.Range(0, Math.Min(raw.Length, pair.Value.Length))
                            .FirstOrDefault(index => raw[index] != pair.Value[index], -1);
                        return $"{pair.Key:x4}:{offset} managed={Convert.ToHexString(raw)} native={Convert.ToHexString(pair.Value)}";
                    }));
                throw new InvalidDataException($"C2 Wizard bolt action{action} differs: moved={managed.Moved}, message={managed.Message ?? "<null>"}/{expectedMessage}, data={dataMatches}@0x{firstDataDifference:x4}:{sourceData[firstDataDifference]:x2}/{session.World.Player.Data[firstDataDifference]:x2}/{nativeData[firstDataDifference]:x2}, heap={heapMatches}, records={recordDifferences}.");
            }
            Require(managed.State.DeathReason == expectedDeathReason,
                $"C2 Wizard bolt action{action} death reason differs: {managed.State.DeathReason ?? "<none>"}/{expectedDeathReason ?? "<none>"}.");
        }
    }

    static void ReplayThiefNoCastCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 2, "C2 Wizard no-cast fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            string name = item.GetProperty("name").GetString()!;
            bool miss = name.Contains("-miss-", StringComparison.Ordinal);
            uint seed = miss ? 9u : 0u;
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            byte[] actor = sourceRecords[actorHandle];
            string expectedAttack = miss ? "The Wizard missed you!" : "The Wizard hits you!";
            Require(name == (miss ? "adjacent-wizard-bolt-no-cast-miss-seed00000009-defense0300"
                    : "adjacent-wizard-bolt-no-cast-seed00000000") &&
                    Word(actor, 30) == 0x10 && Word(actor, 32) == 4 &&
                    native.GetProperty("randomCalls")[0].GetProperty("bound").GetUInt16() == 4 &&
                    native.GetProperty("randomCalls")[0].GetProperty("state").GetUInt32() == seed &&
                    native.GetProperty("randomCalls")[1].GetProperty("bound").GetUInt16() == 100 &&
                    Word(nativeRecords[actorHandle], 32) == 4 &&
                    item.GetProperty("descriptorAttacks").GetArrayLength() == 1 &&
                    item.GetProperty("descriptorAttacks")[0].GetProperty("descriptorIndex").GetInt32() == 1 &&
                    item.GetProperty("descriptorAttacks")[0].GetProperty("descriptor").GetString() == "04000061" &&
                    item.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                        call.GetProperty("handler").GetString() == "default" &&
                        call.GetProperty("species").GetInt32() == 0 && call.GetProperty("mode").GetInt32() == 1) &&
                    native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                        .SequenceEqual(new[] { expectedAttack, "You are interrupted!" }),
                "C2 Wizard zero-roll fixture no longer rotates through the captured type-zero hit/miss descriptor path.");

            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(42); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException("C2 generated Search did not replay the Wizard no-cast descriptor attack.", exception);
            }
            string expectedMessage = string.Join("\n", native.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            Require(managed.Moved && managed.Message == expectedMessage &&
                    session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                    nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                        session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 Wizard no-cast descriptor attack differs from native: '{managed.Message ?? "<null>"}'/'{expectedMessage}'.");
        }
    }

    static void ReplayGrowthCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-20 growth fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            byte[] sourceData = Convert.FromHexString(item.GetProperty("input").GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(item.GetProperty("result").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(item.GetProperty("input").GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(item.GetProperty("result").GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            Require(item.GetProperty("name").GetString() == "wounded-species20" && actorHandle != 0 &&
                    sourceRecords.TryGetValue(actorHandle, out byte[]? wounded) && wounded[1] == 20 &&
                    wounded[2] + 1 == wounded[4] && Word(wounded, 30) == 0,
                "C2 species-20 growth probe no longer starts one health below maximum with an empty timer.");
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(42); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException("C2 generated Search did not replay the captured species-20 regeneration turn.", exception);
            }
            Require(managed.Moved && managed.Message is null &&
                    session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                    nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                        session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)) &&
                    item.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                        call.GetProperty("handler").GetString() == "type20" && call.GetProperty("mode").GetInt32() == 1) &&
                    Word(nativeData, 0x3d0a) == 601,
                "C2 native species-20 regeneration timer, health, common turn, clock or heap differs.");
        }
    }

    static void ReplayThiefCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 5, "C2 species-zero common-handler fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            byte[] thief = sourceRecords.GetValueOrDefault(actorHandle) ?? throw new InvalidDataException("C2 species-zero Wizard common-handler actor is missing.");
            ushort health = Word(thief, 2), state = Word(thief, 30);
            ushort actionCounter = Word(thief, 32);
            Require(item.GetProperty("name").GetString() == $"thief-counter-{actionCounter}-health{health}-state{state:x4}-common-handler" &&
                    health is 20 or 30 && state is 0 or 0x80 or 0x200 && thief[1] == 0 &&
                    (Word(thief, 10) & 0x201) == 1 &&
                    actionCounter is 0 or 10 && Word(thief, 14) == 50 && item.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                        call.GetProperty("handler").GetString() == "thief" && call.GetProperty("mode").GetInt32() == 1) &&
                    item.GetProperty("result").GetProperty("randomCalls").EnumerateArray().All(call =>
                        call.GetProperty("bound").GetUInt16() != 4),
                "C2 species-zero Wizard probe no longer isolates an active zero-counter common-handler state.");
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(42); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException("C2 generated Search did not replay the captured species-zero common-handler path.", exception);
            }
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
            bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
            Require(managed.Moved && managed.Message is null && dataMatches && heapMatches &&
                    item.GetProperty("handlerCalls").EnumerateArray().Count(call =>
                        call.GetProperty("handler").GetString() == "thief") == 12 &&
                    native.GetProperty("randomCalls").GetArrayLength() == 50 && Word(nativeData, 0x3d0a) == 601,
                $"C2 native species-zero default path differs at counter{actionCounter}: moved={managed.Moved}, message={managed.Message ?? "<null>"}, data={dataMatches}, heap={heapMatches}, managedClock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}, nativeClock={ItemStore.Read32(nativeData, 0x3d0a)}, records={session.World.Player.Items.Count}/{nativeRecords.Count}.");
        }
    }

    static void ReplayThiefHealCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 11, "C2 species-zero healing fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            string name = item.GetProperty("name").GetString()!;
            bool major = name.Contains("action7-", StringComparison.Ordinal);
            ushort state = sourceRecords.TryGetValue(actorHandle, out byte[]? sourceThief) ? Word(sourceThief, 30) : (ushort)0;
            ushort actionCounter = sourceThief is null ? (ushort)0 : Word(sourceThief, 32);
            short startingHealth = sourceThief is null ? (short)0 : unchecked((short)Word(sourceThief, 2));
            short maximum = sourceThief is null ? (short)0 : unchecked((short)Word(sourceThief, 4));
            short scaledMaximum = major ? unchecked((short)(maximum << 1)) : maximum;
            short healing = (short)Math.Max(major ? 16 : 8, scaledMaximum / 5);
            short missing = unchecked((short)(maximum - startingHealth));
            short healed = unchecked((short)(startingHealth + Math.Min(missing, healing)));
            string narrative = major ? "The Wizard casts Heal Medium Wounds!" : "The Wizard casts Heal Minor Wounds!";
            string expectedName = $"adjacent-thief-healing-action{(major ? 7 : 2)}-counter{actionCounter}-health{startingHealth}" +
                (maximum == 30 ? "" : $"-max{maximum}");
            Require(name == expectedName &&
                    sourceThief is not null && sourceThief[1] == 0 &&
                    startingHealth is -5 or 8 or 20 && maximum is 30 or 20000 &&
                    (maximum != 20000 || major) && (Word(sourceThief, 10) & 0x81) == 0x81 &&
                    Word(sourceThief, 30) == state && (major ? state is 0x80 or 0x94 : state is 4 or 0x14) &&
                    actionCounter is >= 1 and < 10 &&
                    sourceThief[23] == 28 && sourceThief[22] == 32 && Word(sourceThief, 14) == 50 &&
                    sourceData[0x4e23] == 29 && sourceData[0x4e22] == 32 &&
                    native.GetProperty("statusCalls").GetArrayLength() == 2 &&
                    native.GetProperty("statusCalls")[0][1].GetString() == narrative &&
                    native.GetProperty("statusCalls")[1][1].GetString() == "You are interrupted!" &&
                    native.GetProperty("randomCalls").EnumerateArray().First().GetProperty("bound").GetUInt16() == 4,
                $"C2 species-zero Wizard healing probe no longer selects native action{(major ? 7 : 2)}.");
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(42); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 generated Search did not replay the captured Wizard action{(major ? 7 : 2)}.", exception);
            }
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
            int firstDifference = dataMatches ? -1 : Enumerable.Range(0, 0x6000)
                .First(index => session.World.Player.Data[index] != nativeData[index]);
            bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
            if (!(managed.Moved && managed.Message == narrative + "\nYou are interrupted!" && dataMatches && heapMatches &&
                  Word(nativeRecords[actorHandle], 2) == healed && Word(nativeRecords[actorHandle], 30) == state &&
                  Word(nativeRecords[actorHandle], 32) == actionCounter - 1 && Word(nativeRecords[actorHandle], 14) == 105 &&
                  Word(nativeData, 0x3d0a) == 51 && item.GetProperty("handlerCalls").EnumerateArray().Count(call =>
                      call.GetProperty("handler").GetString() == "thief") == 1 &&
                  native.GetProperty("randomCalls").EnumerateArray().First().GetProperty("bound").GetUInt16() == 4))
                throw new InvalidDataException($"C2 species-zero Wizard action{(major ? 7 : 2)} differs: moved={managed.Moved}, message=[{managed.Message}], dataDiff={firstDifference:x4}, heap={heapMatches}, actorHp={Word(session.World.Player.Items[actorHandle], 2)}/{Word(nativeRecords[actorHandle], 2)}, actorCounter={Word(session.World.Player.Items[actorHandle], 32)}/{Word(nativeRecords[actorHandle], 32)}, actorClock={ItemStore.Read32(session.World.Player.Items[actorHandle], 14)}/{ItemStore.Read32(nativeRecords[actorHandle], 14)}, rng={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
        }
    }

    static void ReplayThiefTeleportCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-zero teleport fixture count changed.");
        JsonElement item = cases[0], input = item.GetProperty("input"), native = item.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
        byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ?? throw new InvalidDataException("C2 species-zero teleport actor is missing.");
        Require(item.GetProperty("name").GetString() == "adjacent-thief-healing-action8-counter4-health8" &&
                actor[1] == 0 && Word(actor, 2) == 8 && Word(actor, 30) == 0x100 && Word(actor, 32) == 4 &&
                actor[23] == 28 && actor[22] == 32 && Word(actor, 14) == 50 &&
                native.GetProperty("statusCalls")[0][1].GetString() == "The Wizard casts Teleport!" &&
                native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                    .SequenceEqual(new ushort[] { 4, 48, 48, 8, 8 }),
            "C2 species-zero teleport probe no longer selects native action8 or its seeded destination.");
        EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
        EpisodeTwoMoveResult managed = session.Move(42);
        bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
        bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
        byte[] nativeActor = nativeRecords[actorHandle];
        if (!(managed.Moved && managed.Message == "The Wizard casts Teleport!\nYou are interrupted!" && dataMatches && heapMatches &&
              nativeActor[23] == 6 && nativeActor[22] == 13 && Word(nativeActor, 32) == 3 && Word(nativeActor, 14) == 106 &&
              ItemStore.Read32(nativeData, 0x3d0a) == 51))
            throw new InvalidDataException($"C2 species-zero action8 teleport differs: moved={managed.Moved}, message=[{managed.Message}], data={dataMatches}, heap={heapMatches}, actor=({session.World.Player.Items[actorHandle][23]},{session.World.Player.Items[actorHandle][22]})/{(nativeActor[23], nativeActor[22])}, clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}/{ItemStore.Read32(nativeData, 0x3d0a)}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
    }

    static void ReplayThiefAction3Cases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 2, "C2 species-zero action3 fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ?? throw new InvalidDataException("C2 species-zero action3 actor is missing.");
            bool distanceTwo = item.GetProperty("name").GetString() ==
                "distance-two-thief-selector-action3-capability8-counter4-health20";
            ushort expectedX = distanceTwo ? (ushort)27 : (ushort)28;
            ushort[] expectedBounds = distanceTwo ? [4, 1, 20, 2, 8, 8, 8] : [4, 20, 14, 8, 8];
            Require((distanceTwo || item.GetProperty("name").GetString() == "adjacent-thief-selector-action3-counter4-health20") &&
                    actor[1] == 0 && Word(actor, 2) == 20 && Word(actor, 30) == 8 && Word(actor, 32) == 4 &&
                    actor[23] == expectedX && actor[22] == 32 && Word(actor, 14) == 50 &&
                    native.GetProperty("statusCalls")[0][1].GetString() == "The Wizard casts Phase Door!" &&
                    native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                        .SequenceEqual(expectedBounds),
                "C2 species-zero action3 probe no longer selects native Phase Door or its seeded destination.");
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed = session.Move(42);
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
            bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
            byte[] nativeActor = nativeRecords[actorHandle];
            if (!(managed.Moved && managed.Message == "The Wizard casts Phase Door!\nYou are interrupted!" && dataMatches && heapMatches &&
                  Word(nativeActor, 32) == 3 && Word(nativeActor, 14) == 106 && ItemStore.Read32(nativeData, 0x3d0a) == 51))
                throw new InvalidDataException($"C2 species-zero action3 Phase Door differs: moved={managed.Moved}, message=[{managed.Message}], data={dataMatches}, heap={heapMatches}, actor=({session.World.Player.Items[actorHandle][23]},{session.World.Player.Items[actorHandle][22]})/{(nativeActor[23], nativeActor[22])}, clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}/{ItemStore.Read32(nativeData, 0x3d0a)}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
        }
    }

    static void ReplayThiefActionNoEffectCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 5, "C2 species-zero no-effect selector fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ?? throw new InvalidDataException("C2 Wizard no-effect actor is missing.");
            int action = item.GetProperty("name").GetString() switch
            {
                "adjacent-thief-selector-action3-no-effect-seed00000000" => 3,
                "adjacent-thief-selector-action8-no-effect-seed00000000" => 8,
                "adjacent-thief-selector-action9-no-effect-seed00000000" => 9,
                "adjacent-thief-selector-action2-no-effect-seed00000000" => 2,
                "adjacent-thief-selector-action7-no-effect-seed00000000" => 7,
                _ => throw new InvalidDataException("C2 Wizard no-effect fixture name is unknown.")
            };
            ushort state = action switch { 2 => (ushort)4, 3 => 8, 7 => 0x80, 8 => 0x100, _ => 0x200 };
            ushort health = action == 8 ? (ushort)8 : (ushort)20;
            Require(actor[1] == 0 && Word(actor, 2) == health && Word(actor, 30) == state && Word(actor, 32) == 4 &&
                    actor[23] == 28 && actor[22] == 32 && Word(actor, 14) == 50 && ItemStore.Read32(sourceData, 0x4fca) == 0 &&
                    native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                        .SequenceEqual(new ushort[] { 4, 100, 6, 6, 8, 8, 8 }) &&
                    native.GetProperty("statusCalls")[0][1].GetString() == "The Wizard hits you!" &&
                    native.GetProperty("statusCalls")[1][1].GetString() == "You are interrupted!" &&
                    item.GetProperty("handlerCalls").EnumerateArray().Any(call => call.GetProperty("handle").GetUInt16() == actorHandle &&
                        call.GetProperty("handler").GetString() == "default"),
                $"C2 Wizard action{action} no-effect trace no longer follows the native default attack.");

            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed = session.Move(42);
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
            bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
            if (!(managed.Moved && managed.Message == "The Wizard hits you!\nYou are interrupted!" && dataMatches && heapMatches))
                throw new InvalidDataException($"C2 Wizard action{action} no-effect default attack differs: moved={managed.Moved}, message=[{managed.Message}], data={dataMatches}, heap={heapMatches}, clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}/{ItemStore.Read32(nativeData, 0x3d0a)}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
        }
    }

    static void ReplayThiefEmptySelectorLoop(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 12, "C2 species-zero empty selector fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            JsonElement input = item.GetProperty("input");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
            byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ??
                throw new InvalidDataException("C2 species-zero empty selector actor is missing.");
            ushort state = Word(actor, 30), health = Word(actor, 2);
            RandomStep selector = EpisodeTwoRandomRules.Next(ItemStore.Read32(sourceData, 0x4fca), 4);
            RandomStep emptyMask = EpisodeTwoRandomRules.Next(selector.State, 0);
            JsonElement loop = item.GetProperty("selectorLoop")[0];
            Require(state <= 7 && (Word(actor, 30) & 0xfff8) == 0 && (health >= 25 || (state & 4) == 0) &&
                    item.GetProperty("name").GetString() == $"adjacent-wizard-empty-selector-state{state:x4}-health{health}-seed00004000" &&
                    actor[1] == 0 && Word(actor, 10) == 0x008f && Word(actor, 32) == 4 && actor[23] == 28 && actor[22] == 32 &&
                    Word(actor, 14) == 50 && selector.Value != 0 &&
                    loop.GetProperty("offset").GetInt32() == 0x1cb2 &&
                    loop.GetProperty("arguments")[0].GetUInt16() == 1 && loop.GetProperty("arguments")[1].GetUInt16() == 0 &&
                    loop.GetProperty("entries").GetInt32() == 17 && loop.GetProperty("startingBit").GetUInt16() == 1 &&
                    loop.GetProperty("endingBit").GetUInt16() == 0 &&
                    loop.GetProperty("randomState").GetUInt32() == emptyMask.State,
                "C2 native species-zero selector no longer reaches the empty-mask nonterminating scan.");

            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            byte[] beforeData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            try
            {
                session.Move(42);
                throw new InvalidDataException("C2 species-zero selector silently substituted a default turn for the native nonterminating path.");
            }
            catch (NotSupportedException exception) when (exception.Message.Contains("native zero-mask loop", StringComparison.Ordinal)) { }
            Require(session.World.Player.Data.AsSpan().SequenceEqual(beforeData) && beforeRecords.Count == session.World.Player.Items.Count &&
                    beforeRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                "C2 species-zero empty selector refusal changed the source world.");
        }
    }

    static void ReplayThiefEmptySelectorFallback(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-zero zero-roll selector fixture count changed.");
        JsonElement item = cases[0], input = item.GetProperty("input"), native = item.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
        byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ??
            throw new InvalidDataException("C2 species-zero zero-roll actor is missing.");
        RandomStep selector = EpisodeTwoRandomRules.Next(ItemStore.Read32(sourceData, 0x4fca), 4);
        Require(item.GetProperty("name").GetString() == "adjacent-wizard-random-selector-zero-roll-default-seed00000000" &&
                selector.Value == 0 && actor[1] == 0 && Word(actor, 2) == 20 && Word(actor, 10) == 0x008f &&
                Word(actor, 30) == 0 && Word(actor, 32) == 4 && actor[23] == 28 && actor[22] == 32 &&
                native.GetProperty("statusCalls")[0][1].GetString() == "The Wizard hits you!" &&
                native.GetProperty("statusCalls")[1][1].GetString() == "You are interrupted!" &&
                item.GetProperty("descriptorAttacks")[0].GetProperty("descriptor").GetString() == "04000061" &&
                ItemStore.Read32(nativeData, 0x4fca) == 0xe3cc94b3,
            "C2 native zero-roll empty-selector trace changed its default melee fallback.");
        EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
        EpisodeTwoMoveResult managed = session.Move(42);
        bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
        bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
        if (!(managed.Moved && managed.Message == "The Wizard hits you!\nYou are interrupted!" && dataMatches && heapMatches))
            throw new InvalidDataException($"C2 zero-roll species-zero selector fallback differs: moved={managed.Moved}, message=[{managed.Message}], data={dataMatches}, heap={heapMatches}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
    }

    static void ReplayThiefSlowExpiryCases(JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-zero Slow expiry fixture count changed.");
        JsonElement item = cases[0], native = item.GetProperty("result");
        byte[] data = Convert.FromHexString(item.GetProperty("input").GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> inputRecords = ReadAllocations(item.GetProperty("input").GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        List<string> messages = [];
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 50, dayEffectExpired: messages.Add);
        bool heapMatches = inputRecords.Count == nativeRecords.Count && inputRecords.All(pair =>
            nativeRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
        byte[] inputData = Convert.FromHexString(item.GetProperty("input").GetProperty("dataSegment").GetString()!);
        bool dataMatches = Word(data, 0x4e1c) == Word(nativeData, 0x4e1c) && Word(data, 0x4f1e) == Word(nativeData, 0x4f1e) &&
            data.AsSpan(0x4d5b, 4).SequenceEqual(new byte[] { 2, 0, 4, 5 }) &&
            ItemStore.Read32(data, 0x3d0a) == ItemStore.Read32(inputData, 0x3d0a) + 50;
        if (!(item.GetProperty("name").GetString() == "slow-expiry-callback" &&
              native.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.SlowExpiredMessage &&
              messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.SlowExpiredMessage }) &&
              dataMatches && heapMatches &&
              Word(data, 0x4e1c) == 100 && Word(data, 0x4f1e) == 0))
            throw new InvalidDataException($"C2 species-zero Slow expiry differs: message=[{string.Join("|", messages)}], data={dataMatches}, heap={heapMatches}, slowFactor={Word(data, 0x4e1c)}, remaining={Word(data, 0x4f1e)}.");
    }

    static void ReplayThiefSlowDayAdvanceCases(JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-zero Slow day-advance fixture count changed.");
        JsonElement item = cases[0], native = item.GetProperty("result");
        byte[] data = Convert.FromHexString(item.GetProperty("input").GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        List<string> messages = [];
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 50, dayEffectExpired: messages.Add);
        bool dataMatches = data.AsSpan(0x3d0a, 4).SequenceEqual(nativeData.AsSpan(0x3d0a, 4)) &&
            data.AsSpan(0x4d5b, 4).SequenceEqual(nativeData.AsSpan(0x4d5b, 4)) &&
            data.AsSpan(0x4e1c, 2).SequenceEqual(nativeData.AsSpan(0x4e1c, 2)) &&
            data.AsSpan(0x4f1e, 2).SequenceEqual(nativeData.AsSpan(0x4f1e, 2));
        if (!(item.GetProperty("name").GetString() == "slow-expires-on-native-day-rollover" &&
              native.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.SlowExpiredMessage &&
              messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.SlowExpiredMessage }) && dataMatches))
            throw new InvalidDataException($"C2 Slow day advancement differs: message=[{string.Join("|", messages)}], data={dataMatches}, calendar={Convert.ToHexString(data.AsSpan(0x4d5b, 4))}/{Convert.ToHexString(nativeData.AsSpan(0x4d5b, 4))}, clock={ItemStore.Read32(data, 0x3d0a)}/{ItemStore.Read32(nativeData, 0x3d0a)}.");
    }

    static void ReplayThiefSlowTickCases(JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-zero Slow decrement fixture count changed.");
        JsonElement item = cases[0], native = item.GetProperty("result");
        byte[] data = Convert.FromHexString(item.GetProperty("input").GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        List<string> messages = [];
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, 50, dayEffectExpired: messages.Add);
        bool dataMatches = Word(data, 0x4f1e) == 9 && Word(data, 0x4f1e) == Word(nativeData, 0x4f1e) &&
            Word(data, 0x4e1c) == Word(nativeData, 0x4e1c) && data.AsSpan(0x4d5b, 4).SequenceEqual(new byte[] { 2, 0, 4, 5 });
        if (!(item.GetProperty("name").GetString() == "slow-decrements-without-expiring" &&
              native.GetProperty("statusCalls").GetArrayLength() == 0 && messages.Count == 0 && dataMatches))
            throw new InvalidDataException($"C2 Slow decrement differs: message=[{string.Join("|", messages)}], data={dataMatches}, factor={Word(data, 0x4e1c)}/{Word(nativeData, 0x4e1c)}, remaining={Word(data, 0x4f1e)}/{Word(nativeData, 0x4f1e)}.");
    }

    static void ReplayThiefAction9Cases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 1, "C2 species-zero action9 fixture count changed.");
        JsonElement item = cases[0], input = item.GetProperty("input"), native = item.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        ushort actorHandle = item.GetProperty("actorHandle").GetUInt16();
        byte[] actor = sourceRecords.GetValueOrDefault(actorHandle) ?? throw new InvalidDataException("C2 species-zero action9 actor is missing.");
        Require(item.GetProperty("name").GetString() == "adjacent-thief-selector-action9-counter4-health20" &&
                actor[1] == 0 && Word(actor, 2) == 20 && Word(actor, 30) == 0x200 && Word(actor, 32) == 4 &&
                actor[23] == 28 && actor[22] == 32 && Word(actor, 14) == 50 && actor[31] == 2 &&
                native.GetProperty("statusCalls")[0][1].GetString() == "The Wizard casts Slow!" &&
                native.GetProperty("statusCalls")[1][1].GetString() == "You feel slower" &&
                native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                    .SequenceEqual(new ushort[] { 4, 8, 8, 8 }),
            "C2 species-zero action9 probe no longer selects native Slow or its seeded effect.");
        EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
        EpisodeTwoMoveResult managed = session.Move(42);
        bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000));
        bool heapMatches = nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value));
        byte[] nativeActor = nativeRecords[actorHandle];
        if (!(managed.Moved && managed.Message == "The Wizard casts Slow!\nYou feel slower\nYou are interrupted!" && dataMatches && heapMatches &&
              Word(nativeData, 0x4e1c) == 150 &&
              nativeData.AsSpan(0x4f1e, 10).SequenceEqual(new byte[] { 10, 0, 64, 0, 0xce, 0xff, 0, 0, 0, 0 }) &&
              nativeActor[31] == 0 && Word(nativeActor, 30) == 0 && Word(nativeActor, 32) == 3 && Word(nativeActor, 14) == 105 &&
              ItemStore.Read32(nativeData, 0x3d0a) == 51))
            throw new InvalidDataException($"C2 species-zero action9 Slow differs: moved={managed.Moved}, message=[{managed.Message}], data={dataMatches}, heap={heapMatches}, actorFlags={nativeActor[31]:x2}, actorState={Word(nativeActor, 30):x4}, actorCounter={Word(nativeActor, 32)}, actorClock={Word(nativeActor, 14)}, slowFactor={Word(nativeData, 0x4e1c)}, clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}/{ItemStore.Read32(nativeData, 0x3d0a)}, RNG={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
    }

    static void ReplayLevelCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 2, "C2 generated Search level fixture count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            int level = item.GetProperty("level").GetInt32();
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            byte[] beforeData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeRecords = session.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value.ToArray());
            if (level == 4)
            {
                EpisodeTwoMoveResult managed;
                try { managed = session.Move(42); }
                catch (NotSupportedException exception)
                {
                    throw new InvalidDataException($"C2 generated-floor Search level four did not stop at its native interruption: {exception.Message}", exception);
                }
                Require(managed.Moved && managed.Message == OriginalTextRecovery.Read(image, 0x27f) &&
                        session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                        nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)) &&
                        item.GetProperty("handlerCalls").GetArrayLength() == 68 &&
                        item.GetProperty("dispatchReturns").GetArrayLength() == 33 &&
                        native.GetProperty("returnValue").GetInt32() == 0 &&
                        native.GetProperty("messageCalls").GetArrayLength() == 1 &&
                        native.GetProperty("messageCalls")[0].GetProperty("textId").GetInt32() == 0x27f &&
                        native.GetProperty("randomCalls").GetArrayLength() == 2 &&
                        Word(nativeData, 0x3d0a) == 151,
                    "C2 generated-floor Search level-four interrupt, state, heap or message differs from native.");
                return;
            }
            if (level == 3)
            {
                EpisodeTwoMoveResult managed;
                try { managed = session.Move(42); }
                catch (NotSupportedException exception)
                {
                    throw new InvalidDataException($"C2 generated-floor Search level three did not replay the captured scheduler path: {exception.Message}", exception);
                }
                string stateDiffs = string.Join(",", Enumerable.Range(0, 0x6000)
                    .Where(index => session.World.Player.Data[index] != nativeData[index]).Take(24)
                    .Select(index => $"{index:x4}:{session.World.Player.Data[index]:x2}/{nativeData[index]:x2}"));
                string recordDiffs = string.Join(",", nativeRecords.Where(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) || !raw.AsSpan().SequenceEqual(pair.Value))
                    .Take(12).Select(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw)
                        ? $"{pair.Key:x4}:{Convert.ToHexString(raw)}>{Convert.ToHexString(pair.Value)}"
                        : $"{pair.Key:x4}:missing>{Convert.ToHexString(pair.Value)}"));
                string extraRecords = string.Join(",", session.World.Player.Items.Keys.Except(nativeRecords.Keys).Select(handle => handle.ToString("x4")));
                string actorObjects = string.Join(",", nativeRecords.Where(pair => pair.Value.Length >= 34 && pair.Value[1] != 0)
                    .Select(pair =>
                    {
                        byte[] actor = pair.Value;
                        int cell = 0x0cf4 + (actor[22] * 64 + actor[23]) * 3;
                        byte actual = session.World.Player.Data[cell], expected = nativeData[cell];
                        return actual == expected ? null : $"{pair.Key:x4}@{actor[23]},{actor[22]}:{actual:x2}/{expected:x2}";
                    }).Where(value => value is not null));
                Require(managed.Moved && managed.Message is null &&
                        session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                        nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)) &&
                        item.GetProperty("handlerCalls").GetArrayLength() == 204 &&
                        item.GetProperty("dispatchReturns").GetArrayLength() == 96 &&
                        native.GetProperty("returnValue").GetInt32() == 0 &&
                        native.GetProperty("randomCalls").GetArrayLength() == 38 &&
                        native.GetProperty("messageCalls").GetArrayLength() == 0 && Word(nativeData, 0x3d0a) == 601,
                    $"C2 generated-floor Search level-three map, actor state, heap, clock, RNG or message differs from native: data={stateDiffs}, records={recordDiffs}, actorObjects={actorObjects}, extra={extraRecords}, heap={session.World.Player.Items.Count}/{nativeRecords.Count}, clock={ItemStore.Read32(session.World.Player.Data, 0x3d0a)}/{ItemStore.Read32(nativeData, 0x3d0a)}, rng={ItemStore.Read32(session.World.Player.Data, 0x4fca):x8}/{ItemStore.Read32(nativeData, 0x4fca):x8}.");
                return;
            }
            string refusal = string.Empty;
            try
            {
                session.Move(42);
                throw new InvalidDataException($"C2 generated-floor Search level {level} accepted an unrecovered scheduler path.");
            }
            catch (NotSupportedException exception) { refusal = exception.Message; }
            Require((refusal.Contains("unrecovered for species", StringComparison.Ordinal) ||
                     refusal.Contains("unrecovered scheduled actor turn", StringComparison.Ordinal)) &&
                    session.World.Player.Data.AsSpan().SequenceEqual(beforeData) && beforeRecords.All(pair =>
                        session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)) &&
                    item.GetProperty("handlerCalls").GetArrayLength() == 204 &&
                    item.GetProperty("dispatchReturns").GetArrayLength() == 96 &&
                    nativeRecords.Count == 74 &&
                    Word(nativeData, 0x3d0a) == 601 &&
                    native.GetProperty("randomCalls").GetArrayLength() == 38 &&
                    native.GetProperty("messageCalls").GetArrayLength() == 0,
                $"C2 generated-floor Search level {level} lost native trace coverage or mutated state before refusing: {refusal}.");
        }
    }

    static void ReplayScanCases(NeImage image, JsonElement cases)
    {
        Require(cases.GetArrayLength() == 4, "C2 Search reveal fixture case count changed.");
        foreach (JsonElement item in cases.EnumerateArray())
        {
            string name = item.GetProperty("name").GetString()!;
            string outcome = item.GetProperty("outcome").GetString()!;
            uint seed = item.GetProperty("seed").GetUInt32();
            int textId = outcome == "success" ? name switch
            {
                "hidden-reveal" => 0x23b,
                "secret-terrain" => 0x23c,
                _ => throw new InvalidDataException($"Unknown C2 Search reveal case {name}.")
            } : 0;
            JsonElement input = item.GetProperty("input"), native = item.GetProperty("result");
            byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
            byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
            EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(42); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 Search scan case {name}/{outcome} did not replay.", exception);
            }
            Require(managed.Moved && session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                    nativeRecords.Count == sourceRecords.Count && nativeRecords.All(pair =>
                        session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 Search scan state differs for {name}/{outcome}.");
            string? expectedMessage = textId == 0 ? null : OriginalTextRecovery.Read(image, (ushort)textId);
            JsonElement calls = native.GetProperty("messageCalls");
            JsonElement statuses = native.GetProperty("statusCalls");
            JsonElement randomCalls = native.GetProperty("randomCalls");
            Require(managed.Message == expectedMessage && calls.GetArrayLength() == (textId == 0 ? 0 : 1) &&
                    (textId == 0 || calls[0].GetProperty("textId").GetInt32() == textId) &&
                    statuses.GetArrayLength() == (textId == 0 ? 0 : 1) &&
                    (textId == 0 || statuses[0][1].GetString() == expectedMessage) &&
                    randomCalls.GetArrayLength() == 1 && randomCalls[0].GetProperty("bound").GetUInt16() == 100 &&
                    randomCalls[0].GetProperty("state").GetUInt32() == seed,
                $"C2 Search scan message differs for {name}/{outcome}.");
        }
    }

    static EpisodeTwoStartSession CreateSession(NeImage image, byte[] data, Dictionary<ushort, byte[]> records)
    {
        ushort playerHandle = Word(data, 0x4ef0);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = Word(data, 0x4a66 + index * 2);
            if (handle == 0 || !records.TryGetValue(handle, out byte[]? record)) continue;
            objectHandles.Add((byte)index, handle);
            mapObjects.Add((byte)index, record);
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)Word(data, 0x0388), (short)Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
        return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
    }

    static void ReplayLevelTenSearch(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-ten-search-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == LevelTenFixtureHash,
            "C2 level-ten Search fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("inputSha256").GetString() == "75c147b8776aa996fa32ecbf6c93ea189bed2930952892c72677c15f686f28c4" &&
                root.GetProperty("resultsSha256").GetString() == "c6e066d5928181d69da6ac6b815aee941165d0011b2945b1f5cc3d77dc7da50e",
            "C2 level-ten Search fixture targets a different executable or captured state.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = image.Data(image.Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    value.GetProperty("sha256").GetString(),
                $"C2 level-ten Search native {slice.Name} instructions changed.");
        }
        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0 || !sourceRecords.TryGetValue(handle, out byte[]? record)) continue;
            mapObjects.Add((byte)index, record);
            objectHandles.Add((byte)index, handle);
        }
        var player = new RecoveredEpisodeTwoNewPlayer(sourceData, Word(sourceData, 0x4ef0), sourceRecords);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)Word(sourceData, 0x0388),
            (short)Word(sourceData, 0x038a), new(sourceData[0x4e23], sourceData[0x4e22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, capturedLevelTenFloor: true);
        EpisodeTwoMoveResult managed = session.Move(42);
        string dataDiff = string.Join(",", Enumerable.Range(0, 0x6000)
            .Where(index => session.World.Player.Data[index] != nativeData[index]).Take(20)
            .Select(index => $"{index:x4}:{session.World.Player.Data[index]:x2}/{nativeData[index]:x2}"));
        string recordDiff = string.Join(",", nativeRecords.Where(pair =>
                !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) || !raw.AsSpan().SequenceEqual(pair.Value))
            .Take(10).Select(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw)
                ? $"{pair.Key:x4}:{Convert.ToHexString(raw)}>{Convert.ToHexString(pair.Value)}"
                : $"{pair.Key:x4}:missing>{Convert.ToHexString(pair.Value)}"));
        Require(managed.Moved && managed.Message is null && native.GetProperty("returnValue").GetInt32() == 0 &&
                session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                nativeRecords.Count == session.World.Player.Items.Count && nativeRecords.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)) &&
                native.GetProperty("statusCalls").GetArrayLength() == 0 && native.GetProperty("userCalls").GetArrayLength() == 0,
            $"C2 level-ten Search state, message, or heap differs from native: moved={managed.Moved}, message={managed.Message}, data={dataDiff}, records={recordDiff}, heap={session.World.Player.Items.Count}/{nativeRecords.Count}, status={native.GetProperty("statusCalls").GetArrayLength()}, user={native.GetProperty("userCalls").GetArrayLength()}.");
        Require(input.GetProperty("globalAllocations").GetRawText() == native.GetProperty("globalAllocations").GetRawText() &&
                input.GetProperty("nextGlobalHandle").GetUInt16() == native.GetProperty("nextGlobalHandle").GetUInt16() &&
                input.GetProperty("nextGlobalOffset").GetUInt16() == native.GetProperty("nextGlobalOffset").GetUInt16() &&
                input.GetProperty("nextGlobalSegment").GetUInt16() == native.GetProperty("nextGlobalSegment").GetUInt16(),
            "C2 level-ten Search changed captured global allocations or their allocator cursors.");
        byte[] after = session.World.Player.Data.ToArray();
        Dictionary<ushort, byte[]> afterRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
            pair => pair.Value.ToArray());
        try
        {
            session.Move(42);
            throw new InvalidDataException("C2 level-ten Search accepted a second uncaptured action.");
        }
        catch (NotSupportedException exception) when (exception.Message ==
            "C2 level-ten Search is recovered only once from the captured descent state.") { }
        Require(session.World.Player.Data.AsSpan().SequenceEqual(after) && afterRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 second level-ten Search refusal mutated the world.");
    }

    static void ReplayCommonMeleeCase(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-common-melee-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == CommonMeleeFixtureHash,
            "C2 generated common-handler melee fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == root.GetProperty("sourceSha256").GetString() &&
                root.GetProperty("sourceFixtureSha256").GetString() == FixtureHash,
            "C2 generated common-handler melee fixture targets a different executable or source fixture.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = image.Data(image.Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    value.GetProperty("sha256").GetString(),
                $"C2 generated common-handler native instruction slice {slice.Name} changed.");
        }

        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        JsonElement attacks = root.GetProperty("descriptorAttacks"), handlers = root.GetProperty("handlerCalls");
        Require(handlers.GetArrayLength() == 2 && handlers[1].GetProperty("mode").GetInt32() == 1 &&
                handlers[1].GetProperty("species").GetInt32() == 53 &&
                handlers[1].GetProperty("actionCounter").GetInt32() == 6 && attacks.GetArrayLength() == 2 &&
                attacks[0].GetProperty("descriptor").GetString() == "02380061" &&
                attacks[1].GetProperty("descriptor").GetString() == "022c0081" &&
                root.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetInt32())
                    .SequenceEqual(new[] { 100, 6, 100, 8 }) &&
                root.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Young Green Dragon lashes you!", "The Young Green Dragon tramples you!", "You are interrupted!" }),
            "C2 full common-handler melee trace changed.");

        EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
        EpisodeTwoMoveResult managed;
        try { managed = session.Move(42); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 generated Search did not replay the captured due adjacent common-handler attack.", exception);
        }
        byte[] managedData = session.World.Player.Data;
        Require(managedData.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                nativeRecords.Count == sourceRecords.Count && nativeRecords.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                managed.Moved && managed.Message == string.Join("\n", root.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString())) &&
                Word(managedData, 0x4e02) == 0xfffe && Word(managedData, 0x4fce) == 4,
            "C2 full common-handler attack differs from native gameplay state, retained heap, death or messages.");
    }

    static void ReplayPoisonGasCase(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-poison-gas-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == PoisonGasFixtureHash,
            "C2 generated Poison Gas fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == root.GetProperty("sourceSha256").GetString() &&
                root.GetProperty("sourceFixtureSha256").GetString() == FixtureHash,
            "C2 generated Poison Gas fixture targets a different executable or source fixture.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = image.Data(image.Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == value.GetProperty("sha256").GetString(),
                $"C2 generated Poison Gas native instruction slice {slice.Name} changed.");
        }

        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] sourceData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        Require(root.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                    call.GetProperty("species").GetInt32() == 53 && call.GetProperty("mode").GetInt32() == 1 &&
                    call.GetProperty("actionCounter").GetInt32() == 1) &&
                root.GetProperty("descriptors")[0].GetProperty("descriptor").GetString() == "01360000" &&
                root.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetInt32()).SequenceEqual(new[] { 4 }) &&
                root.GetProperty("effectCalls")[0].EnumerateArray().Select(value => value.GetString()).SequenceEqual(
                    new[] { "0x4576", "0x32cb", "0x0", "0x0", "0x1", "0x20", "0x18", "0x40e" }) &&
                root.GetProperty("effectTicks")[0].GetProperty("count").GetInt32() == 1 &&
                root.GetProperty("effectTicks")[0].GetProperty("pointer").GetInt32() == 0x40e &&
                root.GetProperty("damageCalls")[0].EnumerateArray().Select(value => value.GetString()).SequenceEqual(
                    new[] { "0x942", "0x2eb0", "0x27d", "0x1" }) &&
                ItemStore.Word(nativeData, 0x4e02) == 9 && ItemStore.Word(nativeData, 0x40e) != 0 &&
                ItemStore.Word(nativeRecords[ItemStore.Word(nativeData, 0x40e)], 0) == 1 &&
                ItemStore.Word(nativeRecords[ItemStore.Word(nativeData, 0x40e)], 4) == 23 &&
                ItemStore.Word(nativeRecords[ItemStore.Word(nativeData, 0x40e)], 6) == 32 &&
                root.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Young Green Dragon breathes Poison Gas!", "You are interrupted!" }),
            "C2 native generated Poison Gas branch, timed event or first damage tick changed.");

        EpisodeTwoStartSession session = CreateSession(image, sourceData, sourceRecords);
        EpisodeTwoMoveResult managed;
        try { managed = session.Move(42); }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 generated-floor Search did not replay the captured Poison Gas turn.", exception);
        }
        byte[] managedData = session.World.Player.Data;
        int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => managedData[index] != nativeData[index], -1);
        if (difference >= 0)
            throw new InvalidDataException($"C2 generated Poison Gas data differs first at 0x{difference:x4}: {managedData[difference]:x2}/{nativeData[difference]:x2}.");
        foreach (var pair in nativeRecords)
            if (!session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
            {
                int recordDifference = actual is null ? -1 : Enumerable.Range(0, Math.Min(actual.Length, pair.Value.Length))
                    .FirstOrDefault(index => actual[index] != pair.Value[index], -1);
                throw new InvalidDataException($"C2 generated Poison Gas retained record 0x{pair.Key:x4} differs at byte {recordDifference}: " +
                    (recordDifference < 0 ? $"length {actual?.Length ?? -1}/{pair.Value.Length}." :
                        $"{actual![recordDifference]:x2}/{pair.Value[recordDifference]:x2}."));
            }
        foreach (JsonElement callbackCase in root.GetProperty("callbackCases").EnumerateArray())
            ReplayPoisonGasCallbackCase(image, callbackCase);
        Require(managed.Moved && managed.Message == string.Join("\n", root.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString())) && session.World.Player.Items.Count == nativeRecords.Count,
            $"C2 generated Poison Gas message, action result or retained heap count differs from native: moved={managed.Moved}, " +
            $"message={managed.Message ?? "<null>"}, records={session.World.Player.Items.Count}/{nativeRecords.Count}.");
    }

    static void ReplayPoisonGasCallbackCase(NeImage image, JsonElement callbackCase)
    {
        string name = callbackCase.GetProperty("name").GetString()!;
        byte[] inputData = Convert.FromHexString(callbackCase.GetProperty("inputDataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(callbackCase.GetProperty("resultDataSegment").GetString()!);
        Dictionary<ushort, byte[]> inputRecords = ReadAllocations(callbackCase.GetProperty("inputAllocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(callbackCase.GetProperty("resultAllocations"));
        JsonElement damageCalls = callbackCase.GetProperty("damageCalls");
        bool lethal = name == "lethal";
        Require(name is "lethal" or "resisted" && callbackCase.GetProperty("resistanceIndex").GetInt32() == 8 &&
                callbackCase.GetProperty("effectTicks").GetArrayLength() == 2 &&
                callbackCase.GetProperty("effectTicks")[0].GetProperty("count").GetInt32() == 1 &&
                callbackCase.GetProperty("effectTicks")[0].GetProperty("pointer").GetInt32() == 0x40e &&
                (lethal ? damageCalls.GetArrayLength() == 1 && damageCalls[0].EnumerateArray()
                    .Select(value => value.GetString()).SequenceEqual(new[] { "0x942", "0x2eb0", "0x27d", "0x1" })
                    : damageCalls.GetArrayLength() == 0) &&
                Word(nativeData, 0x40e) == 0 &&
                (lethal ? Word(nativeData, 0x4e02) == 0 && nativeData[0x4fce] == 4 &&
                    Encoding.Latin1.GetString(nativeData.AsSpan(0x4e94, 80)).TrimEnd('\0') == "Killed by a poison"
                    : Word(nativeData, 0x4e02) == 10 && nativeData[0x4fce] == 1),
            $"C2 native Poison Gas {name} callback or resistance branch changed.");

        EpisodeTwoStartSession session = CreateSession(image, inputData, inputRecords);
        byte[] data = session.World.Player.Data;
        var items = new ItemStore(session.World, image);
        bool expired = TimedDamageQueue.Advance(data, items, 0x40e, 1,
            effect => EpisodeTwoCreatureAttackActions.ApplyTimedPoisonGas(data, image, effect));
        int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => data[index] != nativeData[index], -1);
        if (difference >= 0)
            throw new InvalidDataException($"C2 generated Poison Gas {name} data differs at 0x{difference:x4}: {data[difference]:x2}/{nativeData[difference]:x2}.");
        foreach (var pair in nativeRecords)
            if (!items.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                throw new InvalidDataException($"C2 generated Poison Gas {name} retained record 0x{pair.Key:x4} differs.");
        Require(expired && items.Records.Count == nativeRecords.Count,
            $"C2 generated Poison Gas {name} effect expiry or retained heap count differs from native.");
    }

    static void ReplayPoisonMovementCase(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-effect-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == EffectMovementFixtureHash,
            "C2 generated effect movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(image.Sha256 == root.GetProperty("sourceSha256").GetString() &&
                root.GetProperty("sourceMovementFixtureSha256").GetString() == "50290b7e64b2c2d8be3a2d7e2a0b8677cd42a52a74844ff6649d3abd75f5e523" &&
                root.GetProperty("sourcePoisonFixtureSha256").GetString() == PoisonGasFixtureHash,
            "C2 generated effect movement fixture targets different native sources.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = image.Data(image.Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == value.GetProperty("sha256").GetString(),
                $"C2 generated effect movement native instruction slice {slice.Name} changed.");
        }

        JsonElement input = root.GetProperty("input");
        byte[] inputData = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> inputRecords = ReadAllocations(input.GetProperty("allocations"));
        ushort effectHandle = Word(inputData, 0x40e);
        Require(effectHandle != 0 && inputRecords.ContainsKey(effectHandle) &&
                Word(inputRecords[effectHandle], 0) == 1 && Word(inputRecords[effectHandle], 2) == 1 &&
                Word(inputRecords[effectHandle], 4) == 24 && Word(inputRecords[effectHandle], 6) == 32 &&
                Word(inputRecords[effectHandle], 8) == 1 &&
                root.GetProperty("effectCalls")[0].EnumerateArray().Select(value => value.GetString())
                    .Skip(2).SequenceEqual(new[] { "0x0", "0x0", "0x1", "0x20", "0x18", "0x40e" }),
            "C2 native movement input does not carry the captured type-32 creature timer.");

        EpisodeTwoStartSession session = CreateSession(image, inputData, inputRecords);
        JsonElement[] steps = root.GetProperty("steps").EnumerateArray().ToArray();
        Require(steps.Select(step => step.GetProperty("action").GetUInt16()).SequenceEqual(new ushort[] { 1, 3 }) &&
                steps[0].GetProperty("effectTicks").GetArrayLength() == 0 &&
                steps[1].GetProperty("effectTicks").GetArrayLength() == 1 &&
                steps[1].GetProperty("effectTicks")[0].EnumerateArray().Select(value => value.GetString())
                    .SequenceEqual(new[] { "0xdca", "0x21bb", "0x1", "0x40e" }),
            "C2 native movement tick order or two-step elapsed-time boundary changed.");
        foreach (JsonElement step in steps)
        {
            EpisodeTwoMoveResult managed = session.Move(step.GetProperty("action").GetUInt16());
            byte[] expectedData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            byte[] actualData = session.World.Player.Data;
            int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(index => actualData[index] != expectedData[index], -1);
            if (difference >= 0)
                throw new InvalidDataException($"C2 Poison Gas movement data differs at 0x{difference:x4}: {actualData[difference]:x2}/{expectedData[difference]:x2}.");
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(step.GetProperty("allocations"));
            foreach (var pair in expectedRecords)
                if (!session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                    throw new InvalidDataException($"C2 Poison Gas movement retained record 0x{pair.Key:x4} differs.");
            Require(managed.Moved && managed.Message is null && session.World.Player.Items.Count == expectedRecords.Count,
                "C2 Poison Gas movement action, message or retained heap differs from native.");
        }
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations)
    {
        var result = new Dictionary<ushort, byte[]>();
        foreach (JsonElement item in allocations.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16();
            byte[] raw = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            Require(raw.Length == item.GetProperty("length").GetInt32() && result.TryAdd(handle, raw),
                "C2 generated Search fixture has an invalid or duplicate local block.");
        }
        return result;
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
