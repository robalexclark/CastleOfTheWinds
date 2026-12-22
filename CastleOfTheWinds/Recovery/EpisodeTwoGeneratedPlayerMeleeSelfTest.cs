using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedPlayerMeleeSelfTest
{
    const string FixtureHash = "51b2e8d6ec0c3a763a074a7802d80edfa6b55d5a0e74279a3ea6ce223c7ea217";
    const string ResultHash = "2f38c397c38fec7b2303b1de2a8d5b4601d07f9b3de5ffd03872eaf0f552f7db";
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string LevelSixSourceHash = "25d136fae61136ab252600484d3858e01ea0bb238eb644b551846b27a613b071";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-player-melee-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 generated player-melee fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        NeImage image = games[1];
        Require(image.Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("sourceMovementFixtureSha256").GetString() ==
                    "304bca3c5d8dc48e98d70bdd510fd48ee0e7f6680622e0dfeeef464b44492d78" &&
                root.GetProperty("sourceTransitionFixtureSha256").GetString() ==
                    "b0170bb0c7585506891f3942a70d8a8dc49ba51ca97e669acc1f454c5dfcb1e1" &&
                root.GetProperty("sourceLevelEightFixtureSha256").GetString() ==
                    "4d8240ffd6720fbd5ffae3566fafb314b420c6eb014b9b7bd0011c0ac930c87c" &&
                root.GetProperty("sourceLevelThreeCreeperFixtureSha256").GetString() ==
                    "0219dbfd7dba004d35c6f67f2b59bf3fcead98a825d135f22e049a1a971bb61e" &&
                root.GetProperty("sourceLevelThreeManticoreFixtureSha256").GetString() ==
                    "88da85f16713de64264430f43b3eb32ef168a776479fd64fd7bfbd5fa79aba25" &&
                root.GetProperty("sourceLevelThreeViperFixtureSha256").GetString() ==
                    "6fa2f0916939737dcc19d5a45481277e8da0b159454efaf3354edf7f67ddb5d2" &&
                root.GetProperty("sourceLevelThreeAlt20261103FixtureSha256").GetString() ==
                    "1a28112361e2d6ebbdf704c348cd4c230a244ae31ebd2b1228c928355f0b31a1" &&
                root.GetProperty("sourceLevelThreeAlt20261029FixtureSha256").GetString() ==
                    "8cba5a158bc200f2922ad8cce2f6d8c9d9933de91d8760f78c80675a1c4ec0d4" &&
                root.GetProperty("sourceLevelThreeAlt20261030FixtureSha256").GetString() ==
                    "0e2ed4b31b1f0fe80538d577992f27a9e45b30d1ccabcea5bc9ddbae16845799" &&
                root.GetProperty("sourceLevelThreeAlt20261102FixtureSha256").GetString() ==
                    "7bc2aa8bdc209248879e44a9421403fc05d0489476bbb7cba013ec77de71d328" &&
                root.GetProperty("sourceLevelThreeAltCandidateFixtureSha256").GetString() ==
                    "84782fa906e61ac4a122f513b2d52a5e9a6a69ff2d30f75d3d8af375a2bd722a" &&
                root.GetProperty("sourceLevelThreeDragonCandidateFixtureSha256").GetString() ==
                    "0c2ce405831dd7e53fccc981173acfda2b59c8dde7788b7440e054d76d558648" &&
                root.GetProperty("sourceLevelThreeSpecies53FixtureSha256").GetString() ==
                    "ebcd38014be0c0f8f4dcb12b02339864873a80a48ad3dee55e751f9ea6c7aa96" &&
                root.GetProperty("sourceLevelFourAlt20261106FixtureSha256").GetString() ==
                    "fa2963ae163b12bc0bfeddeb0a1659eecb31b9e9a27d7ca73e688be910958fcd" &&
                root.GetProperty("sourceLevelFourAltClockFixtureSha256").GetString() ==
                    "1d69e2ae5577e66a840a50a08a53ca069a72986b8e4c0260a0c4abcb3733545b" &&
                root.GetProperty("sourceLevelFourAlt20261031FixtureSha256").GetString() ==
                    "4a89bf2f32ae8d72d4f355366f6f98dbe8908c2fcc43a84255c82aa731b1e59b" &&
                root.GetProperty("sourceLevelFourAlt20261028FixtureSha256").GetString() ==
                    "1eb52f6a2975c3e9cb1db4e5f3bd27e2a78f0ad8bc23627700fd9bc772ccba33" &&
                root.GetProperty("sourceLevelFourAlt20261024FixtureSha256").GetString() ==
                    "6c57051f61eab20a6f5556ec189a995f35e2e4016c634ff318c2182defec862b" &&
                root.GetProperty("sourceLevelFourAlt20261103FixtureSha256").GetString() ==
                    "0c23496cc424d97a39eb15acd940b632402fef67240537853b0c01447a96e4f2" &&
                root.GetProperty("sourceLevelFiveAlt20261026FixtureSha256").GetString() ==
                    "c4658329d468b9763ad7ec8aadcacc0e5f6f0b1c2f1b7466f4986a76e283edb9" &&
                root.GetProperty("sourceLevelFiveAlt20261028FixtureSha256").GetString() ==
                    "644506a68c4ccc43edd618f42be0ca60438ffba5a36088a23c799dfc6fcab779" &&
                root.GetProperty("sourceLevelFiveAlt20261107FixtureSha256").GetString() ==
                    "8b2fcbb4861b2949d8c62fcb6f7a204e87f6495d74b7ac9b954d323598397528" &&
                root.GetProperty("sourceLevelFiveAltClockFixtureSha256").GetString() ==
                    "63d7d8dd9f334c147714cac7c41a975705885fa4b77b3d11501d3e640845c993" &&
                root.GetProperty("sourceLevelFiveAlt20261101FixtureSha256").GetString() ==
                    "5df06a439e592e9acaa7726da10be476bef1622df2c2d68c1c2a23d24d6a2d31" &&
                root.GetProperty("sourceLevelFiveAlt20261104FixtureSha256").GetString() ==
                    "6d5a3f0dbca040d1256b77dfd15f70038ec917becd2d95525c743a393c0166b2",
            "C2 generated player-melee fixture source identity changed.");
        Require(root.GetProperty("sourceLevelSixFixtureSha256").GetString() == LevelSixSourceHash,
            "C2 level-six melee source fixture identity changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] segment = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 generated player-melee native {property.Name} bytes changed.");
        }

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
            Replay(image, trace);
        CheckLevelFourThiefHealingPotionTheft(image);
        CheckLevelFourThiefScrollTheft(image);
        CheckLevelFourThiefTrapPotionTheft(image);
        CheckLevelFourThiefBlindnessPotionTheft(image);
        CheckLevelFourThiefEmptyPurseAttempt(image);
        CheckLevelFourThiefCurrencySuccess(image);
        CheckLevelFourThiefKind7Theft(image);
        JsonElement[] exactLevelFiveRecords = root.GetProperty("traces").EnumerateArray().Where(trace =>
        {
            byte[] input = Convert.FromHexString(trace.GetProperty("input").GetProperty("dataSegment").GetString()!);
            return BinaryPrimitives.ReadUInt16LittleEndian(input.AsSpan(0x0096)) == 5 &&
                trace.GetProperty("targetSpecies").GetInt32() is 3 or 12 or 19 or 31 or 35 or 47 or 53 or 83 or 106;
        }).ToArray();
        Require(exactLevelFiveRecords.Length == 22,
            "C2 native level-five melee records selected for exact descriptor admission changed.");
        foreach (JsonElement trace in exactLevelFiveRecords)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            Require(EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(5, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(4, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(5, unsupported),
                $"C2 level-five species{record[1]} melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] additional = root.GetProperty("additionalLevelTraces").EnumerateArray().ToArray();
        JsonElement[] statueMelee = additional.Where(trace => trace.GetProperty("targetSpecies").GetInt32() == 129 &&
            trace.GetProperty("level").GetInt32() == 3).ToArray();
        Require(statueMelee.Length == 2 && statueMelee.All(trace => trace.GetProperty("level").GetInt32() == 3 &&
                    trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 23, 30 }) &&
                    trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 22, 29 })) &&
                statueMelee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                statueMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] { "You hit the Animated Wooden Statue!", "The Animated Wooden Statue parries your strike." }),
            "C2 native level-three Animated Wooden Statue melee hit/miss captures changed.");
        JsonElement statueInput = statueMelee[0].GetProperty("input");
        ushort statueHandle = statueMelee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] statueRecord = ReadAllocations(statueInput.GetProperty("allocations"))[statueHandle];
        byte[] unsupportedStatue = statueRecord.ToArray();
        unsupportedStatue[37] ^= 1;
        Require(statueRecord.AsSpan(34, 4).SequenceEqual(Convert.FromHexString("04000061")) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeAnimatedWoodenStatue(3, statueRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeAnimatedWoodenStatue(4, statueRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeAnimatedWoodenStatue(3, unsupportedStatue),
            "C2 Animated Wooden Statue melee admission no longer matches the captured level-three descriptor.");
        JsonElement[] capturedLevelThreeMelee = additional.Where(trace => trace.GetProperty("level").GetInt32() == 3 &&
            trace.GetProperty("targetSpecies").GetInt32() is 8 or 10 or 14 or 29 or 41 or 100).ToArray();
        Require(capturedLevelThreeMelee.Length == 12 && capturedLevelThreeMelee.All(trace =>
                    trace.GetProperty("level").GetInt32() == 3 && trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("seed").GetUInt32() is 0 or 0x12345678) &&
                capturedLevelThreeMelee.GroupBy(trace => trace.GetProperty("targetSpecies").GetByte()).Count() == 6,
            "C2 native level-three melee captures for Goblin, Hobgoblin, Wolf-Man, Large Snake, Young Blue Dragon and Brown Bear changed.");
        foreach (JsonElement trace in capturedLevelThreeMelee)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            Require(EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(3, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(4, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(3, unsupported),
                $"C2 level-three species{record[1]} melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] exactLevelThreeMelee = additional.Where(trace => trace.GetProperty("level").GetInt32() == 3 &&
            trace.GetProperty("targetSpecies").GetInt32() is 1 or 2 or 3 or 20 or 31 or 35 or 47 or 53 or 65 or 73 or 83 or 96 or 101 or 104 or 106 or 115).ToArray();
        Require(exactLevelThreeMelee.Length == 32,
            "C2 native level-three Sneak Thief, Bandit, Evil Warrior, Gruesome Troll, Huge Lizard, Young Red, White and Green Dragons, Slime, Walking Corpse, Shadow, Giant Bat, Cave Bear, Giant Red Ant, Giant Scorpion and Dust Elemental melee captures changed.");
        foreach (JsonElement trace in exactLevelThreeMelee)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            byte[] unsupportedStatus = record.ToArray();
            unsupportedStatus[26] = 1;
            bool supported = record[1] == 96
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGiantBat(3, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(3, record);
            bool wrongLevel = record[1] == 96
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGiantBat(4, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(4, record);
            bool wrongDescriptor = record[1] == 96
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGiantBat(3, unsupported) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGiantBat(3, unsupportedStatus)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(3, unsupported);
            Require(supported && !wrongLevel && !wrongDescriptor,
                $"C2 level-three species{record[1]} melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] levelThreeOgre = additional.Where(trace => trace.GetProperty("level").GetInt32() == 3 &&
            trace.GetProperty("targetSpecies").GetInt32() == 19).ToArray();
        Require(levelThreeOgre.Length == 1,
            "C2 native level-three Huge Ogre melee capture changed.");
        CheckOgreDescriptor(levelThreeOgre[0], 3);
        JsonElement[] capturedLevelFourMelee = additional.Where(trace => trace.GetProperty("level").GetInt32() == 4 &&
            trace.GetProperty("targetSpecies").GetInt32() is 12 or 19 or 20 or 54 or 73 or 98 or 100 or 105).ToArray();
        Require(capturedLevelFourMelee.Length == 16 && capturedLevelFourMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 3 && trace.GetProperty("seed").GetUInt32() is 0 or 0x12345678) &&
                capturedLevelFourMelee.GroupBy(trace => trace.GetProperty("targetSpecies").GetByte()).Count() == 8,
            "C2 native level-four melee captures for Goblin Fighter, Huge Ogre, Gruesome Troll, Young Adult Green Dragon, Walking Corpse, Gray Wolf, Brown Bear and Giant Trapdoor Spider changed.");
        foreach (JsonElement trace in capturedLevelFourMelee)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            Require(EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(4, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(3, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(4, unsupported),
                $"C2 level-four species{record[1]} melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] exactLevelFourMelee = additional.Where(trace => trace.GetProperty("level").GetInt32() == 4 &&
            trace.GetProperty("targetSpecies").GetInt32() is 1 or 8 or 10 or 29 or 30 or 31 or 47 or 65 or 72 or 83 or 93 or 95 or 96 or 97 or 104 or 106 or 115 or 129).ToArray();
        Require(exactLevelFourMelee.Length == 38,
            "C2 native level-four melee captures changed.");
        foreach (JsonElement trace in exactLevelFourMelee)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            byte[] unsupportedStatus = record.ToArray();
            unsupportedStatus[26] = 1;
            bool supported = record[1] == 96
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourGiantBat(4, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(4, record);
            supported &= record[1] != 1 || EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourSneakThief(4, record);
            bool wrongLevel = record[1] == 96
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourGiantBat(3, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(3, record);
            wrongLevel |= record[1] == 1 && EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourSneakThief(3, record);
            bool wrongDescriptor = record[1] == 96
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourGiantBat(4, unsupported) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourGiantBat(4, unsupportedStatus)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFourCapturedMeleeRecords(4, unsupported);
            Require(supported && !wrongLevel && !wrongDescriptor,
                $"C2 level-four species{record[1]} melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] capturedLevelFiveMelee = additional.Where(trace => trace.GetProperty("level").GetInt32() == 5 &&
            trace.GetProperty("targetSpecies").GetInt32() is 2 or 4 or 8 or 10 or 14 or 15 or 29 or 66 or 74 or 83 or 93 or 100 or 101 or 105 or 115 or 126).ToArray();
        Require(capturedLevelFiveMelee.Length == 32 && capturedLevelFiveMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 3 && trace.GetProperty("seed").GetUInt32() is 0 or 0x12345678) &&
                capturedLevelFiveMelee.GroupBy(trace => trace.GetProperty("targetSpecies").GetByte()).Count() == 16,
            "C2 native level-five melee captures for Bandit, Berserker, Goblin, Hobgoblin, Wolf-Man, Bear-Man, Large Snake, Glob, Eerie Ghost, Shadow, Giant Rat, Brown Bear, Cave Bear, Giant Trapdoor Spider, Dust Elemental and Animated Bronze Statue changed.");
        foreach (JsonElement trace in capturedLevelFiveMelee)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            Require(EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(5, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(4, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(5, unsupported),
                $"C2 level-five species{record[1]} melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] levelFiveOgre = additional.Where(trace => trace.GetProperty("level").GetInt32() == 5 &&
            trace.GetProperty("targetSpecies").GetInt32() == 19).ToArray();
        Require(levelFiveOgre.Length == 2,
            "C2 native level-five Huge Ogre melee captures changed.");
        foreach (JsonElement trace in levelFiveOgre) CheckOgreDescriptor(trace, 5);

        void CheckOgreDescriptor(JsonElement trace, ushort level)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            bool admitted = level == 3
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(level, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(level, record);
            bool wrongLevel = level == 3
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(4, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(4, record);
            bool wrongDescriptor = level == 3
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCapturedMeleeRecords(level, unsupported)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveCapturedMeleeRecords(level, unsupported);
            Require(record.AsSpan(34, 4).SequenceEqual(Convert.FromHexString("06000041")) &&
                    admitted && !wrongLevel && !wrongDescriptor,
                $"C2 level-{level} Huge Ogre melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] greenDragonMelee = additional.Where(trace => trace.GetProperty("targetSpecies").GetInt32() == 54 &&
            trace.GetProperty("level").GetInt32() == 5).ToArray();
        Require(greenDragonMelee.Length == 2 && greenDragonMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 3 && trace.GetProperty("seed").GetUInt32() is 0 or 0x12345678) &&
                greenDragonMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] {
                        "You hit the Young Adult Green Dragon!",
                        "The Young Adult Green Dragon laughs fiendishly at your futile attack." }),
            "C2 native level-five Young Adult Green Dragon melee captures changed.");
        foreach (JsonElement trace in greenDragonMelee)
        {
            byte[] record = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[
                trace.GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16()];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            Require(EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveYoungAdultGreenDragon(5, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveYoungAdultGreenDragon(4, record) &&
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveYoungAdultGreenDragon(5, unsupported),
                "C2 level-five Young Adult Green Dragon melee admission no longer matches its captured descriptor.");
        }
        JsonElement[] creeperMelee = additional.Where(trace => trace.GetProperty("level").GetInt32() == 3 &&
            trace.GetProperty("targetSpecies").GetInt32() == 95).ToArray();
        Require(creeperMelee.Length == 2 && creeperMelee.All(trace => trace.GetProperty("level").GetInt32() == 3 &&
                    trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 47, 24 }) &&
                    trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 46, 23 })) &&
                creeperMelee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                creeperMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] { "You hit the Carrion Creeper!", "The Carrion Creeper dodges your attack!" }),
            "C2 native level-three Carrion Creeper melee hit/miss captures changed.");
        JsonElement creeperInput = creeperMelee[0].GetProperty("input");
        ushort creeperHandle = creeperMelee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] creeperRecord = ReadAllocations(creeperInput.GetProperty("allocations"))[creeperHandle];
        byte[] unsupportedCreeper = creeperRecord.ToArray();
        unsupportedCreeper[37] ^= 1;
        Require(creeperRecord.AsSpan(34, 4).SequenceEqual(Convert.FromHexString("02000026")) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCarrionCreeper(3, creeperRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCarrionCreeper(4, creeperRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeCarrionCreeper(3, unsupportedCreeper),
            "C2 Carrion Creeper melee admission no longer matches the captured level-three descriptor.");
        JsonElement[] manticoreMelee = additional.Where(trace => trace.GetProperty("targetSpecies").GetInt32() == 97 &&
            trace.GetProperty("level").GetInt32() == 3).ToArray();
        Require(manticoreMelee.Length == 2 && manticoreMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 2, 2 }) &&
                    trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 1, 1 })) &&
                manticoreMelee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                manticoreMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] { "You hit the Manticore!", "The Manticore avoids your blow." }),
            "C2 native level-three Manticore melee hit/miss captures changed.");
        JsonElement manticoreInput = manticoreMelee[0].GetProperty("input");
        ushort manticoreHandle = manticoreMelee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] manticoreRecord = ReadAllocations(manticoreInput.GetProperty("allocations"))[manticoreHandle];
        byte[] unsupportedManticore = manticoreRecord.ToArray();
        unsupportedManticore[41] ^= 1;
        Require(manticoreRecord.AsSpan(34, 8).SequenceEqual(Convert.FromHexString("02280032022a0081")) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeManticore(3, manticoreRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeManticore(4, manticoreRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeManticore(3, unsupportedManticore),
            "C2 level-three Manticore melee admission no longer matches the native descriptor.");
        JsonElement[] viperMelee = additional.Where(trace => trace.GetProperty("targetSpecies").GetInt32() == 30 &&
            trace.GetProperty("level").GetInt32() == 3).ToArray();
        Require(viperMelee.Length == 2 && viperMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 40, 19 }) &&
                    trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 39, 18 })) &&
                viperMelee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                viperMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] { "You hit the Viper!", "The Viper avoids your blow." }),
            "C2 native level-three Viper melee hit/miss captures changed.");
        byte[] ratMan = Convert.FromHexString("010d19001900323200000f010000c4f60100010001032629272a00007a620000000004000051");
        Require(EpisodeTwoGeneratedPlayerMeleeActions.SupportsFreshMidDungeonMelee(11, ratMan),
            "C2 Level 11 Rat-Man melee record rejected.");
        ratMan[37] ^= 1;
        Require(!EpisodeTwoGeneratedPlayerMeleeActions.SupportsFreshMidDungeonMelee(11, ratMan),
            "C2 Level 11 Rat-Man accepted a changed attack descriptor.");

        JsonElement viperInput = viperMelee[0].GetProperty("input");
        ushort viperHandle = viperMelee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] viperRecord = ReadAllocations(viperInput.GetProperty("allocations"))[viperHandle];
        byte[] unsupportedViper = viperRecord.ToArray();
        unsupportedViper[41] ^= 1;
        Require(viperRecord.AsSpan(34, 8).SequenceEqual(Convert.FromHexString("022a0061020a0081")) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeViper(3, viperRecord) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsFreshMidDungeonMelee(13, viperRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsFreshMidDungeonMelee(13, unsupportedViper) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeViper(4, viperRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeViper(3, unsupportedViper),
            "C2 level-three Viper melee admission no longer matches the native descriptor.");
        JsonElement[] globMelee = additional.Where(trace => trace.GetProperty("targetSpecies").GetInt32() == 66 &&
            trace.GetProperty("level").GetInt32() == 3).ToArray();
        Require(globMelee.Length == 2 && globMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 15, 13 }) &&
                    trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 14, 12 })) &&
                globMelee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                globMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] { "You hit the Gelatinous Glob!", "You miss the Gelatinous Glob by a league!" }),
            "C2 native level-three Gelatinous Glob melee hit/miss captures changed.");
        JsonElement globInput = globMelee[0].GetProperty("input");
        ushort globHandle = globMelee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] globRecord = ReadAllocations(globInput.GetProperty("allocations"))[globHandle];
        byte[] unsupportedGlob = globRecord.ToArray();
        unsupportedGlob[37] ^= 1;
        Require(globRecord.AsSpan(34, 4).SequenceEqual(Convert.FromHexString("04000041")) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGlob(3, globRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGlob(4, globRecord) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsFreshMidDungeonMelee(20, globRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsFreshMidDungeonMelee(20, unsupportedGlob) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGlob(3, unsupportedGlob),
            "C2 level-three Gelatinous Glob melee admission no longer matches the native descriptor.");
        JsonElement[] goblinMelee = additional.Where(trace => trace.GetProperty("targetSpecies").GetInt32() == 12 &&
            trace.GetProperty("level").GetInt32() == 3).ToArray();
        Require(goblinMelee.Length == 2 && goblinMelee.All(trace =>
                    trace.GetProperty("action").GetUInt16() == 8 &&
                    trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 15, 24 }) &&
                    trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(new byte[] { 14, 23 })) &&
                goblinMelee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                goblinMelee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                    .Select(call => call[1].GetString()).SequenceEqual(new[] { "You hit the Goblin Fighter!", "The Goblin Fighter cowers under its shield, barely avoiding your blows." }),
            "C2 native level-three Goblin Fighter melee hit/deflection captures changed.");
        JsonElement goblinInput = goblinMelee[0].GetProperty("input");
        ushort goblinHandle = goblinMelee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] goblinRecord = ReadAllocations(goblinInput.GetProperty("allocations"))[goblinHandle];
        byte[] unsupportedGoblin = goblinRecord.ToArray();
        unsupportedGoblin[37] ^= 1;
        Require(goblinRecord.AsSpan(34, 4).SequenceEqual(Convert.FromHexString("04000041")) &&
                EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGoblinFighter(3, goblinRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGoblinFighter(4, goblinRecord) &&
                !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGoblinFighter(3, unsupportedGoblin),
            "C2 level-three Goblin Fighter melee admission no longer matches the native descriptor.");
        foreach ((byte species, byte[] player, byte[] target, string[] messages, string descriptor) in new[]
        {
            ((byte)94, new byte[] { 15, 4 }, new byte[] { 14, 3 }, new[] { "You hit the Wild Dog!", "The Wild Dog dodges your attack!" }, "02280042022a0061"),
            ((byte)98, new byte[] { 3, 41 }, new byte[] { 2, 40 }, new[] { "You hit the Gray Wolf!", "The Gray Wolf dodges your attack!" }, "02280052042a0041"),
            ((byte)105, new byte[] { 14, 35 }, new byte[] { 13, 34 }, new[] { "You hit the Giant Trapdoor Spider!", "The Giant Trapdoor Spider dodges your attack!" }, "022a0081"),
        })
        {
            JsonElement[] melee = additional.Where(trace => trace.GetProperty("targetSpecies").GetByte() == species &&
                trace.GetProperty("level").GetUInt16() == 3).ToArray();
            Require(melee.Length == 2 && melee.All(trace => trace.GetProperty("action").GetUInt16() == 8 &&
                        trace.GetProperty("playerPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(player) &&
                        trace.GetProperty("targetPosition").EnumerateArray().Select(value => value.GetByte()).SequenceEqual(target)) &&
                    melee.Select(trace => trace.GetProperty("seed").GetUInt32()).Order().SequenceEqual(new uint[] { 0, 0x12345678 }) &&
                    melee.SelectMany(trace => trace.GetProperty("output").GetProperty("statusCalls").EnumerateArray())
                        .Select(call => call[1].GetString()).SequenceEqual(messages),
                $"C2 native level-three species{species} melee hit/miss captures changed.");
            JsonElement traceInput = melee[0].GetProperty("input");
            ushort handle = melee[0].GetProperty("output").GetProperty("target").GetProperty("actorHandle").GetUInt16();
            byte[] record = ReadAllocations(traceInput.GetProperty("allocations"))[handle];
            byte[] unsupported = record.ToArray();
            unsupported[^1] ^= 1;
            bool supported = species == 94
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeWildDog(3, record)
                : species == 98 ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGrayWolf(3, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeTrapdoorSpider(3, record);
            bool wrongLevel = species == 94
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeWildDog(4, record)
                : species == 98 ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGrayWolf(4, record)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeTrapdoorSpider(4, record);
            bool wrongDescriptor = species == 94
                ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeWildDog(3, unsupported)
                : species == 98 ? EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeGrayWolf(3, unsupported)
                : EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelThreeTrapdoorSpider(3, unsupported);
            Require(record.AsSpan(34, record[18] * 4).SequenceEqual(Convert.FromHexString(descriptor)) &&
                    supported && !wrongLevel && !wrongDescriptor,
                $"C2 level-three species{species} melee admission no longer matches its native descriptor.");
        }
        foreach (JsonElement trace in additional) Replay(image, trace);
        JsonElement[] conditionalBonuses = root.GetProperty("conditionalBonusTraces").EnumerateArray().ToArray();
        foreach (JsonElement trace in conditionalBonuses) Replay(image, trace);
        Replay(image, root.GetProperty("levelEightManticoreBump"));
        Replay(image, root.GetProperty("levelEightSpecies100Bump"));
        Replay(image, root.GetProperty("levelEightBrownBearLethalBump"));
        VerifyLevelUpCheckpoint(image, root.GetProperty("levelEightBrownBearLevelUpBump"));
        VerifyLevelUpSession(image, root.GetProperty("levelEightBrownBearLevelUpBump"));
        Replay(image, root.GetProperty("levelEightBrownBearApproach"));
        JsonElement[] levelSixRoster = root.GetProperty("levelSixRosterBumps").EnumerateArray().ToArray();
        Require(levelSixRoster.Length == 14 && levelSixRoster.Select(trace => trace.GetProperty("targetSpecies").GetByte())
                .Distinct().Order().SequenceEqual(new byte[] { 19, 31, 35, 47, 83, 97, 106 }) &&
                levelSixRoster.GroupBy(trace => trace.GetProperty("targetSpecies").GetByte())
                    .All(group => group.Select(trace => trace.GetProperty("seed").GetUInt32()).Order()
                        .SequenceEqual(new uint[] { 0, 0x12345678 })),
            "C2 native level-six melee fixture does not cover hit and miss for the eight captured species.");
        foreach (JsonElement trace in levelSixRoster) ReplayLevelSixRosterAttack(image, trace);
        Console.WriteLine("PASS C2 level-six player melee executor: 14 native hit/miss traces across seven captured species match narratives, actor records and RNG.");
        Require(conditionalBonuses.Length == 3 &&
                conditionalBonuses.Select(trace => trace.GetProperty("conditionalBonusMask").GetUInt16()).SequenceEqual(new ushort[] { 8, 8, 0 }) &&
                conditionalBonuses.Select(trace => trace.GetProperty("conditionalHitBonus").GetByte()).SequenceEqual(new byte[] { 0, 80, 0 }) &&
                conditionalBonuses.Select(trace => trace.GetProperty("conditionalDamageBonus").GetByte()).SequenceEqual(new byte[] { 3, 0, 0 }) &&
                conditionalBonuses[2].GetProperty("equippedWeapon").GetBoolean() &&
                conditionalBonuses[2].GetProperty("damageSides").GetUInt16() == 4 &&
                conditionalBonuses[2].GetProperty("damageDice").GetUInt16() == 2,
            "Native conditional player-melee bonus inputs changed.");
        JsonElement[] goblinRoutes = additional.Where(trace => trace.GetProperty("level").GetInt32() == 4 &&
            trace.GetProperty("targetSpecies").GetInt32() == 8).ToArray();
        JsonElement goblinRoute = goblinRoutes.Single(trace => trace.GetProperty("seed").GetUInt32() == 0x038f2185);
        ushort[] routeActions = goblinRoute.GetProperty("actions").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        ushort[] routeBounds = goblinRoute.GetProperty("output").GetProperty("randomCalls").EnumerateArray()
            .Select(call => call.GetProperty("bound").GetUInt16()).ToArray();
        string[] routeMessages = goblinRoute.GetProperty("output").GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        Require(goblinRoutes.Length == 3 && routeActions.SequenceEqual(new ushort[] { 6, 6, 6, 6, 6, 7, 7 }) &&
                routeBounds.SequenceEqual(new ushort[] { 8, 2, 100, 2, 100 }) &&
                routeMessages.SequenceEqual(["You missed the Goblin!", "The Goblin missed you!"]) &&
                goblinRoute.GetProperty("output").GetProperty("target").GetProperty("health").GetUInt16() == 4,
            "Native level-four Goblin route captures changed.");
        Console.WriteLine("PASS C2 generated player melee: level-three Giant Bat and Cave Bear; level-four Giant Bat, Smirking Sneak Thief hit/miss and item theft, Slime, Hobgoblin, Animated Wooden Statue, Giant Rat, Giant Scorpion, Carrion Creeper, Giant Red Ant, Huge Lizard, Skeleton and Young White Dragon; Gelatinous Glob, Goblin Fighter, Gray Wolf, Giant Trapdoor Spider, Manticore, Viper and Wild Dog hit/miss; other captured level-three/four/five targets, conditional bonuses, level-eight Manticore and Brown Bear bumps, lethal carried-loot transfer, lethal Brown Bear cleanup, the Brown Bear approach/death route, and an equipped two-die weapon match native gameplay state.");
    }

    static void VerifyLevelUpCheckpoint(NeImage image, JsonElement trace)
    {
        byte[] data = Convert.FromHexString(trace.GetProperty("input").GetProperty("dataSegment").GetString()!);
        byte[] native = Convert.FromHexString(trace.GetProperty("levelUpCheckpoint").GetProperty("dataSegment").GetString()!);
        byte[] nativeCompletion = Convert.FromHexString(trace.GetProperty("levelUpSelection").GetProperty("output")
            .GetProperty("dataSegment").GetString()!);
        uint beforeExperience = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4e0c));
        uint checkpointExperience = BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(0x4e0c));
        uint award = unchecked(checkpointExperience - beforeExperience);
        uint preLevelRandom = trace.GetProperty("output").GetProperty("randomCalls").EnumerateArray()
            .Single(call => call.GetProperty("bound").GetUInt16() == 5).GetProperty("state").GetUInt32();
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), preLevelRandom);
        var requests = new List<ExperienceRequest>();
        var progress = new EpisodeTwoExperienceProgress(data, award, requests.Add);
        foreach (var (offset, length) in new (int Offset, int Length)[] { (0x4e02, 0x0c), (0x4e0e, 2),
                     (0x4fca, 4), (0x558, 432), (0x73a, 20) })
            Require(data.AsSpan(offset, length).SequenceEqual(native.AsSpan(offset, length)),
                $"C2 native level-up checkpoint differs at DS:{offset:x4}.");
        int[] expectedChoices = SpellLearningRules.Choices(native.AsSpan(0x558, 432),
            BinaryPrimitives.ReadUInt16LittleEndian(native.AsSpan(0x4e0a)));
        Require(!progress.IsComplete && progress.Level == 2 && progress.Choices.SequenceEqual(expectedChoices) &&
                requests.SequenceEqual([new(ExperienceCall.RefreshStatus, 0), new(ExperienceCall.RefreshStatus, 1),
                    new(ExperienceCall.LevelMessage, 2)]),
            "C2 level-up did not stop at the native spell-choice boundary.");
        byte[] beforeInvalid = data.ToArray(); int requestCount = requests.Count; bool refused = false;
        try { progress.Choose(36); } catch (ArgumentOutOfRangeException) { refused = true; }
        Require(refused && data.SequenceEqual(beforeInvalid) && requests.Count == requestCount,
            "Invalid C2 level-up spell choice mutated native checkpoint state.");
        int choice = progress.Choices[0];
        Require(choice == trace.GetProperty("levelUpSelection").GetProperty("choice").GetInt32(),
            "C2 native level-up selection is outside the captured offer order.");
        progress.Choose(choice);
        Require(progress.IsComplete && progress.Choices.Count == 0 &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4e10)) == checkpointExperience &&
                BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x73a)) == choice &&
                data[0x55c + choice * 12] != 0xff &&
                data.AsSpan(0x4e02, 0x12).SequenceEqual(nativeCompletion.AsSpan(0x4e02, 0x12)) &&
                data.AsSpan(0x4fca, 4).SequenceEqual(nativeCompletion.AsSpan(0x4fca, 4)) &&
                data.AsSpan(0x558, 432).SequenceEqual(nativeCompletion.AsSpan(0x558, 432)) &&
                data.AsSpan(0x73a, 20).SequenceEqual(nativeCompletion.AsSpan(0x73a, 20)) &&
                ProgressionTextRecovery.Read(image, requests.Single(request => request.Kind == ExperienceCall.LearnMessage)) ==
                    trace.GetProperty("levelUpSelection").GetProperty("statusCalls")[0][1].GetString(),
            "C2 level-up spell choice did not learn the selected spell and finish the award.");
        Console.WriteLine("PASS C2 level-up: native pause and selected-spell continuation match XP, stats, RNG, spell table and shortcut state; invalid choice is atomic.");
    }

    static void VerifyLevelUpSession(NeImage image, JsonElement trace)
    {
        JsonElement input = trace.GetProperty("input");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, capturedLevelEightFloor: true);
        EpisodeTwoMoveResult paused = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativePause = Convert.FromHexString(trace.GetProperty("levelUpCheckpoint").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativePauseRecords = ReadAllocations(
            trace.GetProperty("levelUpCheckpoint").GetProperty("allocations"));
        Dictionary<ushort, byte[]> pauseRecords = SessionRecords(session);
        int[] choices = SpellLearningRules.Choices(nativePause.AsSpan(0x558, 432),
            BinaryPrimitives.ReadUInt16LittleEndian(nativePause.AsSpan(0x4e0a)));
        string[] nativePauseMessages = trace.GetProperty("output").GetProperty("statusCalls")
            .EnumerateArray().Select(call => call[1].GetString()!).ToArray();
        if (paused.Moved || !paused.State.LevelUpChoices!.Select(choice => choice.Index).SequenceEqual(choices) ||
            paused.State.CharacterLevel != ItemStore.Word(nativePause, 0x4e0a) ||
            paused.State.Experience != ItemStore.Read32(nativePause, 0x4e0c) ||
            !(paused.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).SequenceEqual(nativePauseMessages) ||
            !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativePause.AsSpan(0, 0x6000)) ||
            !SameHeap(pauseRecords, nativePauseRecords))
            throw new InvalidDataException("C2 generated-floor melee session differs from the native level-up pause.");

        byte[] beforeInvalid = session.World.Player.Data.ToArray();
        bool refused = false;
        try { _ = session.ChooseLevelUpSpell(36); } catch (ArgumentOutOfRangeException) { refused = true; }
        if (!refused || !session.World.Player.Data.AsSpan().SequenceEqual(beforeInvalid) ||
            !session.Snapshot().LevelUpChoices!.Select(choice => choice.Index).SequenceEqual(choices))
            throw new InvalidDataException("Invalid C2 session spell choice mutated or dismissed the pending level-up.");

        EpisodeTwoLevelUpResult completed = session.ChooseLevelUpSpell(choices[0]);
        JsonElement nativeSelection = trace.GetProperty("levelUpSelection");
        JsonElement nativeOutput = nativeSelection.GetProperty("output");
        byte[] expected = Convert.FromHexString(nativeOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(nativeOutput.GetProperty("allocations"));
        string[] expectedMessages = nativeSelection.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        Dictionary<ushort, byte[]> completedRecords = SessionRecords(session);
        bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000));
        bool heapMatches = SameHeap(completedRecords, expectedRecords);
        string dataDiff = string.Join(',', session.World.Player.Data.AsSpan(0, 0x6000).ToArray()
            .Select((value, offset) => (value, offset)).Where(pair => pair.value != expected[pair.offset])
            .Take(12).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expected[pair.offset]:x2}"));
        string heapDiff = string.Join(',', expectedRecords.Where(pair =>
                !completedRecords.TryGetValue(pair.Key, out byte[]? value) || !value.AsSpan().SequenceEqual(pair.Value))
            .Take(8).Select(pair => $"{pair.Key:x4}:{(completedRecords.TryGetValue(pair.Key, out byte[]? value) ? Convert.ToHexString(value) : "missing")}/{Convert.ToHexString(pair.Value)}"));
        if (completed.State.LevelUpChoices is { Length: > 0 } ||
            !completed.Messages.SequenceEqual(expectedMessages) ||
            !dataMatches || !heapMatches)
            throw new InvalidDataException($"C2 generated-floor level-up completion differs: messages [{string.Join('|', completed.Messages)}]/[{string.Join('|', expectedMessages)}], data [{dataDiff}], heap [{heapDiff}], count {completedRecords.Count}/{expectedRecords.Count}.");
        Console.WriteLine("PASS playable C2 level-up melee: native pause, spell-choice lock, invalid-choice refusal, learning, lethal cleanup and resumed turn match.");
    }

    static Dictionary<ushort, byte[]> SessionRecords(EpisodeTwoStartSession session)
    {
        var records = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!records.TryAdd(pair.Value, session.World.MapObjects[pair.Key]) &&
                !records[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 level-up session has conflicting map-object records.");
        return records;
    }

    static bool SameHeap(Dictionary<ushort, byte[]> actual, Dictionary<ushort, byte[]> expected) =>
        actual.Count == expected.Count && expected.All(pair =>
            actual.TryGetValue(pair.Key, out byte[]? value) && value.AsSpan().SequenceEqual(pair.Value));

    static void CheckLevelFourThiefHealingPotionTheft(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-healing-potion-theft-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) ==
                "c0a85130588d2832d1e0b77505f2cf31c694b3848317a101d947bc851ca58e1e",
            "C2 level-four Thief Healing potion fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceItemUseFixtureSha256").GetString() ==
                    "b69e76eb51c13e71b194eba3a5f58e6e5778f0ff0090d1980a3031bd1df53c69",
            "C2 level-four Thief Healing potion fixture sources changed.");
        JsonElement trace = root.GetProperty("trace");
        Require(trace.GetProperty("routeKind").GetString() == "level-four-thief-healing-potion-theft",
            "C2 level-four Thief Healing potion route changed.");
        ushort itemHandle = 0x6004;
        byte[] itemRecord = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[itemHandle];
        Require(EpisodeTwoItemUseRules.IsHealMediumWoundsPotion(itemRecord),
            "C2 level-four Thief fixture no longer carries the native Healing potion record.");
        Replay(image, trace);
        Console.WriteLine("PASS C2 level-four Thief steals the captured Healing potion from player slot4.");
    }

    static void CheckLevelFourThiefScrollTheft(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-scroll-theft-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) ==
                "ad847869e14994d509b9f5bf218e764cf034140b586224834d2a5afe0e2531d3",
            "C2 level-four Thief Scroll fixture bytes changed.");
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceGeneratedScrollFixtureSha256").GetString() ==
                    "efbd3ad8cd0a7f3fef469e68e53d7ddf51df85c7167d8e1083b3900b38ba8d2b",
            "C2 level-four Thief Scroll fixture sources changed.");
        JsonElement trace = root.GetProperty("trace");
        Require(trace.GetProperty("routeKind").GetString() == "level-four-thief-scroll-theft",
            "C2 level-four Thief Scroll route changed.");
        byte[] itemRecord = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[0x6004];
        Require(itemRecord.AsSpan().SequenceEqual(Convert.FromHexString("0208e803000000005402110069100000080000000000")),
            "C2 level-four Thief fixture no longer carries the native kind2/subtype8 Scroll record.");
        Replay(image, trace);
        Console.WriteLine("PASS C2 level-four Thief steals the captured subtype8 Scroll from player slot4.");
    }

    static void CheckLevelFourThiefTrapPotionTheft(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-trap-potion-theft-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        string fixtureHash = Convert.ToHexStringLower(SHA256.HashData(compressed));
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceGeneratedTrapPotionFixtureSha256").GetString() ==
                    "23f3f8e4c8088f5d6da26147745e47254b3d7e5c4cbbbcc7c2838ebae50778e3",
            "C2 level-four Thief Trap potion fixture sources changed.");
        JsonElement trace = root.GetProperty("trace");
        Require(trace.GetProperty("routeKind").GetString() == "level-four-thief-trap-potion-theft",
            "C2 level-four Thief Trap potion route changed.");
        byte[] itemRecord = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[0x6004];
        Require(itemRecord.AsSpan().SequenceEqual(Convert.FromHexString("0108e80300000000540211005f100000010000000000")),
            "C2 level-four Thief fixture no longer carries the native kind1/subtype8 Trap potion record.");
        Replay(image, trace);
        Require(fixtureHash == "21b19dc28c827cadc2ae3044a673b506ec64a5e06e316cde33b33c0e5895a5ce",
            "C2 level-four Thief Trap potion fixture bytes changed.");
        Console.WriteLine("PASS C2 level-four Thief steals the captured subtype8 Trap potion from player slot4.");
    }

    static void CheckLevelFourThiefBlindnessPotionTheft(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-blindness-potion-theft-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        string fixtureHash = Convert.ToHexStringLower(SHA256.HashData(compressed));
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceGeneratedBlindnessPotionFixtureSha256").GetString() ==
                    "ed7719d4937b4cda0b35565a07baf29ca249dac5a021118a1ad2c787f11a48aa",
            "C2 level-four Thief Blindness potion fixture sources changed.");
        JsonElement trace = root.GetProperty("trace");
        Require(trace.GetProperty("routeKind").GetString() == "level-four-thief-blindness-potion-theft",
            "C2 level-four Thief Blindness potion route changed.");
        byte[] itemRecord = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"))[0x6004];
        Require(itemRecord.AsSpan().SequenceEqual(Convert.FromHexString("01039001000000005402320066907800ffff000000006610000001000000000000000000000000000000")),
            "C2 level-four Thief fixture no longer carries the native 42-byte kind1/subtype3 Blindness potion record.");
        Replay(image, trace);
        Require(fixtureHash == "e1cf0db089e6124bd604113eef21fd7fc573c62c3f4139a1726f97ca50acae01",
            "C2 level-four Thief Blindness potion fixture bytes changed.");
        Console.WriteLine("PASS C2 level-four Thief steals the captured subtype3 Blindness potion from player slot4.");
    }

    static void CheckLevelFourThiefEmptyPurseAttempt(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-currency-failure-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        string fixtureHash = Convert.ToHexStringLower(SHA256.HashData(compressed));
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceLevelFourFixtureSha256").GetString() ==
                    "fa2963ae163b12bc0bfeddeb0a1659eecb31b9e9a27d7ca73e688be910958fcd",
            "C2 level-four Thief empty-purse fixture sources changed.");
        JsonElement trace = root.GetProperty("trace");
        Require(trace.GetProperty("routeKind").GetString() == "level-four-thief-currency-failure",
            "C2 level-four Thief empty-purse route changed.");
        byte[] data = Convert.FromHexString(trace.GetProperty("input").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"));
        byte[] player = records[ItemStore.Word(data, 0x4ef0)];
        ushort purse = ItemStore.Word(player, 43 + 14 * 5);
        Require(purse != 0 && ItemStore.Word(records[purse], 36) == 4 &&
                Enumerable.Range(0, 4).All(index => ItemStore.Read32(records[ItemStore.Word(records[purse], 43 + index * 5)], 18) == 0),
            "C2 empty-purse attempt no longer starts with the captured four zero-quantity coin records.");
        Replay(image, trace);
        Require(fixtureHash == "69517c2ebc7a46f2bde6d03dd3a9546ce1b813b751d57e2baf446a074898cc7e",
            "C2 level-four Thief empty-purse fixture bytes changed.");
        Console.WriteLine("PASS C2 level-four Thief empty-purse attempt matches the native no-theft result.");
    }

    static void CheckLevelFourThiefCurrencySuccess(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-currency-success-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        string fixtureHash = Convert.ToHexStringLower(SHA256.HashData(compressed));
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceLevelFourFixtureSha256").GetString() ==
                    "fa2963ae163b12bc0bfeddeb0a1659eecb31b9e9a27d7ca73e688be910958fcd",
            "C2 level-four Thief currency-success fixture sources changed.");
        JsonElement[] traces = root.GetProperty("additionalTraces").EnumerateArray()
            .Prepend(root.GetProperty("trace")).ToArray();
        Require(traces.Length == 4, "C2 level-four Thief currency-success denomination captures changed.");
        for (int index = 0; index < traces.Length; index++)
        {
            JsonElement trace = traces[index];
            int denomination = trace.GetProperty("coinDenomination").GetInt32();
            Require(denomination == index + 1 && trace.GetProperty("routeKind").GetString() ==
                    "level-four-thief-currency-success",
                "C2 level-four Thief currency-success denomination route changed.");
            byte[] data = Convert.FromHexString(trace.GetProperty("input").GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"));
            byte[] player = records[ItemStore.Word(data, 0x4ef0)];
            ushort purse = ItemStore.Word(player, 43 + 14 * 5);
            Require(purse != 0 && ItemStore.Word(records[purse], 36) == 4 &&
                    ItemStore.Read32(records[ItemStore.Word(records[purse], 43 + (denomination - 1) * 5)], 18) == 10000 &&
                    Enumerable.Range(0, 4).Where(coin => coin != denomination - 1).All(coin =>
                        ItemStore.Read32(records[ItemStore.Word(records[purse], 43 + coin * 5)], 18) == 0),
                $"C2 denomination-{denomination} currency-success trace does not have its single funded coin.");
            Replay(image, trace);
        }
        Require(fixtureHash == "2b5e09d63e933b8697a5cff275889f2bd88d1eff8b93d4b336622210fd1af230",
            "C2 level-four Thief currency-success fixture bytes changed.");
        Console.WriteLine("PASS C2 level-four Thief currency theft matches native for all four denominations.");
    }

    static void CheckLevelFourThiefKind7Theft(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-four-thief-kind7-item-theft-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        string fixtureHash = Convert.ToHexStringLower(SHA256.HashData(compressed));
        using var input = new MemoryStream(compressed);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourcePlayerMeleeFixtureSha256").GetString() == FixtureHash &&
                root.GetProperty("sourceLevelFourFixtureSha256").GetString() ==
                    "fa2963ae163b12bc0bfeddeb0a1659eecb31b9e9a27d7ca73e688be910958fcd" &&
                root.GetProperty("sourceItemUseFixtureSha256").GetString() ==
                    "f625f2ede1b7881e33156b862115362860ef9c58270ff037092be8619c0d196c",
            "C2 level-four Thief kind7 fixture sources changed.");
        JsonElement trace = root.GetProperty("trace");
        Require(trace.GetProperty("routeKind").GetString() == "level-four-thief-kind7-item-theft",
            "C2 level-four Thief kind7 route changed.");
        byte[] data = Convert.FromHexString(trace.GetProperty("input").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("input").GetProperty("allocations"));
        byte[] player = records[ItemStore.Word(data, 0x4ef0)];
        ushort item = ItemStore.Word(player, 43 + 4 * 5);
        Require(item == 0x6004 && records[item].AsSpan().SequenceEqual(
                Convert.FromHexString("0705983a0000000083001100380c00001e0000000000")),
            "C2 level-four Thief no longer starts with the captured kind7/subtype5 slot4 item.");
        Replay(image, trace);
        Require(fixtureHash == "96d0bb6dc3e19c08c6e5b0281bea291d0dd8f72b9d915ef39f9502e427380f5e",
            "C2 level-four Thief kind7 fixture bytes changed.");
        Console.WriteLine("PASS C2 level-four Thief steals the captured kind7/subtype5 item.");
    }

    static void Replay(NeImage image, JsonElement trace)
    {
        byte species = trace.GetProperty("targetSpecies").GetByte();
        int level = trace.TryGetProperty("level", out JsonElement levelValue) ? levelValue.GetInt32() : 5;
        JsonElement state = trace.GetProperty("input");
        byte[] data = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(state.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            capturedLevelEightFloor: level == 8 && species is 97 or 100);
        bool hasActionSequence = trace.TryGetProperty("actions", out JsonElement actionSequence);
        bool goblinRoute = trace.TryGetProperty("routeKind", out JsonElement routeKind) &&
            routeKind.GetString() == "level-four-goblin";
        ushort[] actions = hasActionSequence
            ? actionSequence.EnumerateArray().Select(value => value.GetUInt16()).ToArray()
            : [trace.GetProperty("action").GetUInt16()];
        var replayed = new EpisodeTwoMoveResult[actions.Length];
        byte previousX = data[0x4e23], previousY = data[0x4e22];
        bool hasStepSnapshots = trace.TryGetProperty("stepSnapshots", out JsonElement stepSnapshots);
        for (int index = 0; index < actions.Length; index++)
        {
            replayed[index] = session.Move(actions[index]);
            if (hasStepSnapshots)
            {
                JsonElement nativeStep = stepSnapshots[index];
                byte[] nativeStepData = Convert.FromHexString(nativeStep.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> nativeStepRecords = ReadAllocations(nativeStep.GetProperty("allocations"));
                var actualStepRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.World.ObjectHandles)
                    if (!actualStepRecords.TryAdd(pair.Value, session.World.MapObjects[pair.Key]) &&
                        !actualStepRecords[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                        throw new InvalidDataException("C2 generated player-melee route has conflicting map-object records.");
                bool stepActorsMatch = Actors(nativeStepRecords).All(pair =>
                    actualStepRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
                    Actors(actualStepRecords).All(pair => nativeStepRecords.TryGetValue(pair.Key, out byte[]? record) &&
                        record.AsSpan().SequenceEqual(pair.Value));
                bool nativeMoved = trace.GetProperty("output").TryGetProperty("stepMoved", out JsonElement stepMoved)
                    ? stepMoved[index].GetBoolean()
                    : nativeStepData[0x4e23] != previousX || nativeStepData[0x4e22] != previousY;
                if (replayed[index].Moved != nativeMoved ||
                    !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeStepData.AsSpan(0, 0x6000)) || !stepActorsMatch)
                    throw new InvalidDataException($"C2 generated player-melee route action {index + 1} differs from native gameplay state.");
                string[] nativeStepMessages = trace.GetProperty("output").GetProperty("stepStatusCalls")[index]
                    .EnumerateArray().Select(call => call[1].GetString()!).ToArray();
                string[] managedStepMessages = (replayed[index].Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
                if (!nativeStepMessages.SequenceEqual(managedStepMessages))
                    throw new InvalidDataException($"C2 generated player-melee route action {index + 1} messages differ from native.");
                previousX = nativeStepData[0x4e23];
                previousY = nativeStepData[0x4e22];
            }
        }
        EpisodeTwoMoveResult[] moveResults = replayed;
        EpisodeTwoMoveResult moved = moveResults[^1];
        JsonElement native = trace.GetProperty("output");
        byte[] expected = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(native.GetProperty("allocations"));
        IReadOnlyDictionary<ushort, byte[]> actualRecords = session.World.Player.Items;
        var allActual = actualRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            if (!allActual.TryAdd(pair.Value, session.World.MapObjects[pair.Key]) &&
                !allActual[pair.Value].AsSpan().SequenceEqual(session.World.MapObjects[pair.Key]))
                throw new InvalidDataException("C2 generated player melee map-object record conflicts with its item heap record.");
        JsonElement target = native.GetProperty("target");
        ushort targetHandle = target.GetProperty("actorHandle").GetUInt16();
        byte[] actor = expectedRecords.GetValueOrDefault(targetHandle) ?? [];
        uint seed = trace.GetProperty("seed").GetUInt32();
        if (trace.TryGetProperty("routeKind", out JsonElement capturedRoute) &&
            capturedRoute.GetString() == "brown-bear-approach")
        {
            string[] routeNativeMessages = native.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            string[] managedMessages = moveResults.SelectMany(result =>
                (result.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries)).ToArray();
            ushort[][] expectedStepBounds =
            [
                [8, 8, 8, 8, 8, 8],
                [8, 8, 8, 8, 8, 8, 8, 8, 8],
                [8, 8, 8, 8, 8],
                [8, 100, 8],
                [100, 2, 2, 100, 6]
            ];
            bool boundsMatch = native.GetProperty("stepRandomCalls").EnumerateArray().Select((step, index) =>
                step.EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                    .SequenceEqual(expectedStepBounds[index])).All(match => match);
            if (actions.Length != 5 || !moveResults.Select(result => result.Moved).SequenceEqual([true, true, true, true, false]) ||
                !routeNativeMessages.SequenceEqual(managedMessages) || !boundsMatch ||
                native.GetProperty("target").GetProperty("health").GetUInt16() != 37 ||
                ItemStore.Word(actor, 2) != 37 || expected[0x4fce] != 4 ||
                !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000)) ||
                !Actors(expectedRecords).All(pair => allActual.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) ||
                !Actors(allActual).All(pair => expectedRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-eight Brown Bear approach differs from native movement, death, actor, text or RNG state.");
            return;
        }
        if (trace.TryGetProperty("routeKind", out capturedRoute) &&
            capturedRoute.GetString() is "lethal-carried-loot" or "lethal-carried-loot-merge")
        {
            bool merge = capturedRoute.GetString() == "lethal-carried-loot-merge";
            string[] messages = native.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            Dictionary<ushort, byte[]> inputRecords = ReadAllocations(state.GetProperty("allocations"));
            byte[] inputData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            ushort loot = ItemStore.Word(inputRecords[targetHandle], 8);
            ushort mapHandle = ItemStore.Word(expected, 0x4a66 + target.GetProperty("objectIndex").GetByte() * 2);
            byte[] mapObject = expectedRecords[mapHandle];
            byte sourceObjectIndex = inputData[0x0cf2 + (1 * 64 + 19) * 3 + 2];
            ushort sourceMapHandle = ItemStore.Word(inputData, 0x4a66 + sourceObjectIndex * 2);
            ushort expectedFloor = merge ? ItemStore.Word(inputRecords[mapHandle], 2) : loot;
            byte[] outputSourceMap = expectedRecords[sourceMapHandle];
            string[] expectedMessages = species switch
            {
                19 => ["You hit the Huge Ogre!", "The Huge Ogre is dead!"],
                53 => ["You hit the Young Green Dragon!", "The Young Green Dragon is dead!"],
                _ => throw new InvalidDataException("C2 carried-loot fixture has an unknown generated species.")
            };
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000));
            bool carriedLootHeapMatches = allActual.Count == expectedRecords.Count && expectedRecords.All(pair =>
                allActual.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            if (actions.Length != 1 || moved.Moved || moved.Message != string.Join("\n", messages) ||
                !target.GetProperty("removed").GetBoolean() ||
                !messages.SequenceEqual(expectedMessages) ||
                !native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                    .SequenceEqual(new ushort[] { 100, 2, 2 }) || ItemStore.Word(mapObject, 0) != 0 ||
                ItemStore.Word(mapObject, 2) != expectedFloor || merge && expectedRecords.ContainsKey(loot) ||
                merge && ItemStore.Word(outputSourceMap, 2) != 0 ||
                !dataMatches || !carriedLootHeapMatches)
                throw new InvalidDataException("C2 lethal generated-floor loot transfer differs from the captured native state.");
            return;
        }
        if (trace.TryGetProperty("routeKind", out capturedRoute) &&
            capturedRoute.GetString() == "brown-bear-lethal")
        {
            string[] lethalMessages = native.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()!).ToArray();
            ushort[] bounds = native.GetProperty("randomCalls").EnumerateArray()
                .Select(call => call.GetProperty("bound").GetUInt16()).ToArray();
            bool lethalDataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000));
            bool lethalHeapMatches = allActual.Count == expectedRecords.Count && expectedRecords.All(pair =>
                allActual.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
                allActual.All(pair => expectedRecords.ContainsKey(pair.Key));
            if (actions.Length != 1 || moved.Moved || moved.Message != string.Join("\n", lethalMessages) ||
                !bounds.SequenceEqual(new ushort[] { 100, 2, 2 }) ||
                !target.GetProperty("removed").GetBoolean() || target.GetProperty("health").GetUInt16() != 0 ||
                expected[0x4e0c] != 17 || !lethalDataMatches || !lethalHeapMatches || allActual.ContainsKey(targetHandle))
            {
                string dataDiff = string.Join(',', session.World.Player.Data.AsSpan(0, 0x6000).ToArray()
                    .Select((value, offset) => (value, offset)).Where(pair => pair.value != expected[pair.offset])
                    .Take(12).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expected[pair.offset]:x2}"));
                string heapDiff = string.Join(',', expectedRecords.Where(pair =>
                        !allActual.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                    .Take(8).Select(pair => $"{pair.Key:x4}:{(allActual.TryGetValue(pair.Key, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}/{Convert.ToHexString(pair.Value)}"));
                throw new InvalidDataException($"C2 level-eight lethal Brown Bear melee differs: message '{moved.Message}', bounds [{string.Join(',', bounds)}], data[{dataDiff}], heap[{heapDiff}], counts {allActual.Count}/{expectedRecords.Count}, target {allActual.ContainsKey(targetHandle)}.");
            }
            return;
        }
        short strengthBonus = trace.TryGetProperty("strengthBonus", out JsonElement strengthValue)
            ? strengthValue.GetInt16() : (short)0;
        ushort damageBase = trace.TryGetProperty("damageBase", out JsonElement damageBaseValue)
            ? damageBaseValue.GetUInt16() : (ushort)0;
        byte conditionalHitBonus = trace.TryGetProperty("conditionalHitBonus", out JsonElement hitBonusValue)
            ? hitBonusValue.GetByte() : (byte)0;
        byte conditionalDamageBonus = trace.TryGetProperty("conditionalDamageBonus", out JsonElement damageBonusValue)
            ? damageBonusValue.GetByte() : (byte)0;
        (ushort Health, string Message, ushort[] Bounds, byte ObjectIndex) expectedCase = level switch
        {
            4 when species == 1 && trace.TryGetProperty("routeKind", out JsonElement thiefRoute) && thiefRoute.GetString() is "level-four-thief-item-theft" or "level-four-thief-healing-potion-theft" or "level-four-thief-scroll-theft" or "level-four-thief-trap-potion-theft" or "level-four-thief-blindness-potion-theft" or "level-four-thief-kind7-item-theft" => (32, "You hit the Smirking Sneak Thief in the arm!\nSomething seems missing...", [100, 2, 2, 10, 8, 8, 8, 2, 2, 2], 26),
            4 when species == 1 && trace.TryGetProperty("routeKind", out JsonElement currencyRoute) && currencyRoute.GetString() == "level-four-thief-currency-failure" => (32, "You hit the Smirking Sneak Thief in the arm!\nYou feel a tug on your purse", [100, 2, 2, 10, 8, 8, 8, 2, 2, 2], 26),
            4 when species == 1 && trace.TryGetProperty("routeKind", out JsonElement currencySuccessRoute) && currencySuccessRoute.GetString() == "level-four-thief-currency-success" => (32, "You hit the Smirking Sneak Thief!\nYour purse feels lighter...", [100, 2, 2, 8, 2, 2, 2, 100], 26),
            4 when species == 1 && seed == 0 => (32, "You hit the Smirking Sneak Thief!\nThe Smirking Sneak Thief hits you!", [100, 2, 2, 8, 8, 8, 2, 2, 100, 8], 26),
            4 when species == 1 && seed == 0x12345678 => (33, "The Smirking Sneak Thief cowers under its shield, barely avoiding your blows.\nThe Smirking Sneak Thief missed you!", [100, 2, 28, 8, 8, 8, 2, 2, 100], 26),
            3 when species == 65 && seed == 0 => (10, "You hit the Slime!\nThe Slime is immune to the attack!", [100, 2, 2, 8, 8, 8], 16),
            3 when species == 65 && seed == 0x12345678 => (10, "You miss the Slime by a league!", [100, 2, 2, 8, 8, 8], 16),
            3 when species == 115 && seed == 0 => (57, "You hit the Dust Elemental!\nThe Dust Elemental buffets you!", [100, 2, 2, 100, 8, 8], 22),
            3 when species == 115 && seed == 0x12345678 => (58, "The Dust Elemental dodges your attack!\nThe Dust Elemental buffets you!", [100, 2, 10, 100, 8, 8], 22),
            3 when species == 93 && seed == 0 => (1, "You hit the Giant Rat!\nThe Giant Rat missed you!", [100, 2, 2, 100, 8, 8, 8], 18),
            3 when species == 93 && seed == 0x12345678 => (2, "The Giant Rat dodges your attack!\nThe Giant Rat bites you!", [100, 2, 10, 100, 2, 8, 8, 8], 18),
            3 when species == 2 && seed == 0 => (23, "You hit the Bandit!", [100, 2, 2, 8, 8, 8], 5),
            3 when species == 2 && seed == 0x12345678 => (24, "The Bandit cowers under its shield, barely avoiding your blows.", [100, 2, 28, 8, 8, 8], 5),
            3 when species == 19 && seed == 0xa2ed986c => (21, "You smite the Huge Ogre, driving it back a step.", [100, 2, 2, 10, 8], 8),
            3 when species == 73 && seed == 0 => (16, "You hit the Walking Corpse!", [100, 2, 2, 8, 8, 8], 21),
            3 when species == 73 && seed == 0x12345678 => (17, "The Walking Corpse parries your strike.", [100, 2, 16, 8, 8, 8], 21),
            3 when species == 31 && seed == 0 => (20, "You hit the Huge Lizard!", [100, 2, 2], 24),
            3 when species == 31 && seed == 0x12345678 => (21, "The Huge Lizard avoids your blow.", [100, 2, 12], 24),
            3 when species == 83 && seed == 0 => (44, "You hit the Shadow!", [100, 2, 2], 22),
            3 when species == 83 && seed == 0x12345678 => (45, "The Shadow ignores your puny attack.", [100, 2, 12], 22),
            3 when species == 3 && seed == 0 => (40, "You hit the Evil Warrior!", [100, 2, 2], 22),
            3 when species == 3 && seed == 0x12345678 => (41, "The Evil Warrior cowers under its shield, barely avoiding your blows.", [100, 2, 28], 22),
            3 when species == 106 && seed == 0 => (20, "You hit the Giant Scorpion!", [100, 2, 2], 12),
            3 when species == 106 && seed == 0x12345678 => (21, "The Giant Scorpion dodges your attack!", [100, 2, 10], 12),
            3 when species == 35 && seed == 0 => (25, "You hit the Young Red Dragon!", [100, 2, 2], 19),
            3 when species == 35 && seed == 0x12345678 => (26, "The Young Red Dragon laughs fiendishly at your futile attack.", [100, 2, 13], 19),
            3 when species == 47 && seed == 0 => (23, "You hit the Young White Dragon!", [100, 2, 2], 20),
            3 when species == 47 && seed == 0x12345678 => (24, "The Young White Dragon laughs fiendishly at your futile attack.", [100, 2, 13], 20),
            3 when species == 53 && seed == 0 => (23, "You hit the Young Green Dragon!", [100, 2, 2], 18),
            3 when species == 53 && seed == 0x12345678 => (24, "The Young Green Dragon laughs fiendishly at your futile attack.", [100, 2, 13], 18),
            3 when species == 1 && seed == 0 => (32, "You hit the Smirking Sneak Thief!\nYou feel a tug on your purse", [100, 2, 2, 2, 2], 26),
            3 when species == 1 && seed == 0x12345678 => (33, "The Smirking Sneak Thief cowers under its shield, barely avoiding your blows.\nThe Smirking Sneak Thief hits you!", [100, 2, 28, 2, 100, 8], 26),
            3 when species == 20 && seed == 0 => (29, "You hit the Gruesome Troll!", [100, 2, 2, 8, 8, 8], 19),
            3 when species == 20 && seed == 0x12345678 => (30, "The Gruesome Troll ignores your puny attack.", [100, 2, 19, 8, 8, 8], 19),
            3 when species == 104 && seed == 0 => (10, "You hit the Giant Red Ant!", [100, 2, 2, 8, 8, 8], 20),
            3 when species == 104 && seed == 0x12345678 => (11, "The Giant Red Ant dodges your attack!", [100, 2, 10, 8, 8, 8], 20),
            3 when species == 95 && seed == 0 => (21, "You hit the Carrion Creeper!", [100, 2, 2], 10),
            3 when species == 95 && seed == 0x12345678 => (22, "The Carrion Creeper dodges your attack!", [100, 2, 10], 10),
            3 when species == 97 && seed == 0 => (47, "You hit the Manticore!", [100, 2, 2], 27),
            3 when species == 97 && seed == 0x12345678 => (48, "The Manticore avoids your blow.", [100, 2, 11], 27),
            3 when species == 30 && seed == 0 => (8, "You hit the Viper!", [100, 2, 2], 27),
            3 when species == 30 && seed == 0x12345678 => (9, "The Viper avoids your blow.", [100, 2, 12], 27),
            3 when species == 66 && seed == 0 => (22, "You hit the Gelatinous Glob!", [100, 2, 2], 23),
            3 when species == 66 && seed == 0x12345678 => (23, "You miss the Gelatinous Glob by a league!", [100, 2, 2], 23),
            3 when species == 12 && seed == 0 => (9, "You hit the Goblin Fighter!", [100, 2, 2], 25),
            3 when species == 12 && seed == 0x12345678 => (10, "The Goblin Fighter cowers under its shield, barely avoiding your blows.", [100, 2, 28], 25),
            3 when species == 94 && seed == 0 => (5, "You hit the Wild Dog!", [100, 2, 2], 18),
            3 when species == 94 && seed == 0x12345678 => (6, "The Wild Dog dodges your attack!", [100, 2, 10], 18),
            3 when species == 98 && seed == 0 => (25, "You hit the Gray Wolf!", [100, 2, 2], 20),
            3 when species == 98 && seed == 0x12345678 => (26, "The Gray Wolf dodges your attack!", [100, 2, 10], 20),
            3 when species == 105 && seed == 0 => (22, "You hit the Giant Trapdoor Spider!", [100, 2, 2, 2], 11),
            3 when species == 105 && seed == 0x12345678 => (23, "The Giant Trapdoor Spider dodges your attack!", [100, 2, 10, 2], 11),
            3 when species == 129 && seed == 0 => (37, "You hit the Animated Wooden Statue!", [100, 2, 2], 19),
            3 when species == 129 && seed == 0x12345678 => (38, "The Animated Wooden Statue parries your strike.", [100, 2, 16], 19),
            3 when species == 10 && seed == 0 => (6, "You hit the Hobgoblin!", [100, 2, 2], 27),
            3 when species == 10 && seed == 0x12345678 => (7, "The Hobgoblin cowers under its shield, barely avoiding your blows.", [100, 2, 28], 27),
            3 when species == 14 && seed == 0 => (37, "You hit the Wolf-Man!", [100, 2, 2], 22),
            3 when species == 14 && seed == 0x12345678 => (38, "The Wolf-Man cowers under its shield, barely avoiding your blows.", [100, 2, 28], 22),
            3 when species == 41 && seed == 0 => (25, "You hit the Young Blue Dragon!", [100, 2, 2], 25),
            3 when species == 41 && seed == 0x12345678 => (26, "The Young Blue Dragon laughs fiendishly at your futile attack.", [100, 2, 13], 25),
            3 when species == 100 && seed == 0 => (43, "You hit the Brown Bear!", [100, 2, 2], 23),
            3 when species == 100 && seed == 0x12345678 => (44, "The Brown Bear dodges your attack!", [100, 2, 10], 23),
            3 when species == 8 && seed == 0 => (3, "You hit the Goblin!", [100, 2, 2], 19),
            3 when species == 8 && seed == 0x12345678 => (4, "The Goblin cowers under its shield, barely avoiding your blows.", [100, 2, 28], 19),
            3 when species == 29 && seed == 0 => (4, "You hit the Large Snake!\nThe Large Snake missed you!", [100, 2, 2, 100], 28),
            3 when species == 29 && seed == 0x12345678 => (5, "The Large Snake avoids your blow.\nThe Large Snake bites you!", [100, 2, 12, 100, 5], 28),
            3 when species == 96 && seed == 0 => (4, "You hit the Giant Bat!", [100, 2, 2, 2, 8], 23),
            3 when species == 96 && seed == 0x12345678 => (5, "The Giant Bat dodges your attack!\nThe Giant Bat bites you!", [100, 2, 10, 2, 100, 2], 23),
            3 when species == 101 && seed == 0 => (49, "You hit the Cave Bear!", [100, 2, 2], 21),
            3 when species == 101 && seed == 0x12345678 => (50, "The Cave Bear dodges your attack!", [100, 2, 10], 21),
            4 when species == 8 && seed == 0x038f2185 => (4, "You missed the Goblin!\nThe Goblin missed you!", [8, 2, 100, 2, 100], 22),
            4 when species == 8 && seed == 2 => (3, "You hit the Goblin!\nThe Goblin missed you!", [8, 8, 8, 8, 8, 8, 2, 8, 100, 2, 2, 100, 8], 22),
            4 when species == 8 && seed == 4 => (4, "You missed the Goblin!\nThe Goblin hits you!", [8, 8, 8, 8, 8, 2, 8, 100, 2, 100, 3, 8, 8, 8], 22),
            4 when species == 29 && seed == 0 => (7, "You hit the Large Snake!\nThe Large Snake missed you!", [100, 2, 2, 100, 8], 4),
            4 when species == 29 && seed == 0x12345678 => (8, "The Large Snake avoids your blow.\nThe Large Snake bites you!", [100, 2, 12, 100, 5, 8, 8, 8], 4),
            4 when species == 30 && seed == 0 => (8, "You hit the Viper!\nThe Large Snake missed you!", [100, 2, 2, 100, 8], 6),
            4 when species == 30 && seed == 0x12345678 => (9, "The Viper avoids your blow.\nThe Large Snake bites you!", [100, 2, 12, 100, 5, 8, 8, 8], 6),
            4 when species == 83 && seed == 0 => (49, "You hit the Shadow!", [100, 2, 2, 8, 8], 24),
            4 when species == 83 && seed == 0x12345678 => (50, "The Shadow ignores your puny attack.", [100, 2, 12, 8], 24),
            4 when species == 115 && seed == 0 => (57, "You hit the Dust Elemental!\nThe Dust Elemental buffets you!", [100, 2, 2, 100, 8, 8], 23),
            4 when species == 115 && seed == 0x12345678 => (58, "The Dust Elemental dodges your attack!\nThe Dust Elemental buffets you!", [100, 2, 10, 100, 8, 8], 23),
            4 when species == 97 && seed == 0 => (46, "You hit the Manticore!", [100, 2, 2, 8, 8], 14),
            4 when species == 97 && seed == 0x12345678 => (47, "The Manticore avoids your blow.", [100, 2, 11, 8], 14),
            4 when species == 96 && seed == 0 => (4, "You hit the Giant Bat!", [100, 2, 2, 2, 8, 8, 8], 30),
            4 when species == 96 && seed == 0x12345678 => (5, "The Giant Bat dodges your attack!\nThe Giant Bat bites you!", [100, 2, 10, 2, 100, 2], 30),
            4 when species == 65 && seed == 0 => (13, "You hit the Slime!\nThe Slime is immune to the attack!", [100, 2, 2, 8, 8, 8], 26),
            4 when species == 65 && seed == 0x12345678 => (13, "You miss the Slime by a league!", [100, 2, 2, 8, 8, 8], 26),
            4 when species == 10 && seed == 0 => (8, "You hit the Hobgoblin!", [100, 2, 2, 8, 8, 8], 27),
            4 when species == 10 && seed == 0x12345678 => (9, "The Hobgoblin cowers under its shield, barely avoiding your blows.", [100, 2, 28, 8, 8, 8], 27),
            4 when species == 129 && seed == 0 => (37, "You hit the Animated Wooden Statue!", [100, 2, 2, 8, 8, 8], 28),
            4 when species == 129 && seed == 0x12345678 => (38, "The Animated Wooden Statue parries your strike.", [100, 2, 16, 8, 8, 8], 28),
            4 when species == 73 && seed == 0 => (16, "You hit the Walking Corpse!", [100, 2, 2, 8, 8, 8], 13),
            4 when species == 73 && seed == 0x12345678 => (17, "The Walking Corpse parries your strike.", [100, 2, 16, 8, 8, 8], 13),
            4 when species == 98 && seed == 0 => (25, "You hit the Gray Wolf!", [100, 2, 2, 8, 8, 8, 8, 8], 23),
            4 when species == 98 && seed == 0x12345678 => (26, "The Gray Wolf dodges your attack!", [100, 2, 10, 8, 8, 8, 8], 23),
            4 when species == 20 && trace.TryGetProperty("level", out _) && seed == 0 => (36, "You hit the Gruesome Troll!", [100, 2, 2], 18),
            4 when species == 20 && trace.TryGetProperty("level", out _) && seed == 0x12345678 => (37, "The Gruesome Troll ignores your puny attack.", [100, 2, 19], 18),
            4 when species == 100 && trace.TryGetProperty("level", out _) && seed == 0 => (38, "You hit the Brown Bear!", [100, 2, 2, 2], 28),
            4 when species == 100 && trace.TryGetProperty("level", out _) && seed == 0x12345678 => (39, "The Brown Bear dodges your attack!", [100, 2, 10, 2], 28),
            4 when species == 105 && trace.TryGetProperty("level", out _) && seed == 0 => (27, "You hit the Giant Trapdoor Spider!", [100, 2, 2], 23),
            4 when species == 105 && trace.TryGetProperty("level", out _) && seed == 0x12345678 => (28, "The Giant Trapdoor Spider dodges your attack!", [100, 2, 10], 23),
            4 when species == 54 && trace.TryGetProperty("level", out _) && seed == 0 => (37, "You hit the Young Adult Green Dragon!", [100, 2, 2, 8, 8, 8], 22),
            4 when species == 54 && trace.TryGetProperty("level", out _) && seed == 0x12345678 => (38, "The Young Adult Green Dragon laughs fiendishly at your futile attack.", [100, 2, 13, 8, 8, 8], 22),
            4 when species == 12 && seed == 0 => (10, "You hit the Goblin Fighter!", [100, 2, 2], 26),
            4 when species == 12 && seed == 0x12345678 => (11, "The Goblin Fighter cowers under its shield, barely avoiding your blows.", [100, 2, 28], 26),
            4 when species == 19 && seed == 0 => (25, "You hit the Huge Ogre!", [100, 2, 2], 28),
            4 when species == 19 && seed == 0x12345678 => (26, "The Huge Ogre ignores your puny attack.", [100, 2, 19], 28),
            8 when species == 97 && seed == 0 => (41, "You hit the Manticore!\nThe Manticore attacks you 6 times and tailspikes hit you 2 times!", [100, 2, 2, 3, 100, 6, 100, 6], 10),
            8 when species == 100 && seed == 0 => (37, "You hit the Brown Bear!\nThe Brown Bear bites you!", [100, 2, 2, 8, 8, 100, 6, 6], 23),
            5 when species == 19 && trace.GetProperty("equippedWeapon").GetBoolean() =>
                (18, "The Huge Ogre staggers from your furious assault.", [100, 4, 4, 2, 14], 17),
            5 when species == 2 && seed == 0 => (21, "You hit the Bandit!", [100, 2, 2], 18),
            5 when species == 2 && seed == 0x12345678 => (22, "The Bandit cowers under its shield, barely avoiding your blows.", [100, 2, 28], 18),
            5 when species == 8 && seed == 0 => (3, "You hit the Goblin!", [100, 2, 2, 8], 22),
            5 when species == 8 && seed == 0x12345678 => (4, "The Goblin cowers under its shield, barely avoiding your blows.", [100, 2, 28, 8, 8], 22),
            5 when species == 10 && seed == 0 => (7, "You hit the Hobgoblin!", [100, 2, 2], 15),
            5 when species == 10 && seed == 0x12345678 => (8, "The Hobgoblin cowers under its shield, barely avoiding your blows.", [100, 2, 28], 15),
            5 when species == 66 && seed == 0 => (29, "You hit the Gelatinous Glob!", [100, 2, 2, 8, 8], 23),
            5 when species == 66 && seed == 0x12345678 => (30, "You miss the Gelatinous Glob by a league!", [100, 2, 2, 8], 23),
            5 when species == 100 && seed == 0 => (40, "You hit the Brown Bear!", [100, 2, 2], 16),
            5 when species == 100 && seed == 0x12345678 => (41, "The Brown Bear dodges your attack!", [100, 2, 10], 16),
            5 when species == 105 && seed == 0 => (25, "You hit the Giant Trapdoor Spider!", [100, 2, 2, 8], 21),
            5 when species == 105 && seed == 0x12345678 => (26, "The Giant Trapdoor Spider dodges your attack!", [100, 2, 10, 8, 8], 21),
            5 when species == 115 && seed == 0 => (55, "You hit the Dust Elemental!\nThe Dust Elemental buffets you!", [100, 2, 2, 100, 8, 8], 14),
            5 when species == 115 && seed == 0x12345678 => (56, "The Dust Elemental dodges your attack!\nThe Dust Elemental buffets you!", [100, 2, 10, 100, 8, 8], 14),
            5 when species == 126 && seed == 0 => (51, "You hit the Animated Bronze Statue!", [100, 2, 2], 18),
            5 when species == 126 && seed == 0x12345678 => (52, "The Animated Bronze Statue parries your strike.", [100, 2, 16], 18),
            5 when species == 4 && seed == 0 => (48, "You hit the Berserker!", [100, 2, 2], 15),
            5 when species == 4 && seed == 0x12345678 => (49, "The Berserker cowers under its shield, barely avoiding your blows.", [100, 2, 28], 15),
            5 when species == 14 && seed == 0 => (31, "You hit the Wolf-Man!", [100, 2, 2], 19),
            5 when species == 14 && seed == 0x12345678 => (32, "The Wolf-Man cowers under its shield, barely avoiding your blows.", [100, 2, 28], 19),
            5 when species == 15 && seed == 0 => (44, "You hit the Bear-Man!", [100, 2, 2, 8, 8], 21),
            5 when species == 15 && seed == 0x12345678 => (45, "The Bear-Man cowers under its shield, barely avoiding your blows.", [100, 2, 28, 8], 21),
            5 when species == 29 && seed == 0 => (5, "You hit the Large Snake!\nThe Large Snake missed you!", [100, 2, 2, 100, 8], 16),
            5 when species == 29 && seed == 0x12345678 => (6, "The Large Snake avoids your blow.\nThe Large Snake bites you!", [100, 2, 12, 100, 5, 8], 16),
            5 when species == 74 && seed == 0 => (40, "You hit the Eerie Ghost!", [100, 2, 2], 11),
            5 when species == 74 && seed == 0x12345678 => (41, "The Eerie Ghost ignores your puny attack.", [100, 2, 12], 11),
            5 when species == 83 && trace.TryGetProperty("level", out _) && seed == 0 => (42, "You hit the Shadow!", [100, 2, 2, 2, 8, 8, 8], 13),
            5 when species == 83 && trace.TryGetProperty("level", out _) && seed == 0x12345678 => (43, "The Shadow ignores your puny attack.", [100, 2, 12, 2, 8], 13),
            5 when species == 54 && seed == 0 => (35, "You hit the Young Adult Green Dragon!", [100, 2, 2, 8], 17),
            5 when species == 54 && seed == 0x12345678 => (36, "The Young Adult Green Dragon laughs fiendishly at your futile attack.", [100, 2, 13, 8, 8], 17),
            5 when species == 93 && trace.TryGetProperty("level", out _) && seed == 0 => (1, "You hit the Giant Rat!\nThe Giant Rat missed you!", [100, 2, 2, 100], 17),
            5 when species == 93 && trace.TryGetProperty("level", out _) && seed == 0x12345678 => (2, "The Giant Rat dodges your attack!\nThe Giant Rat bites you!", [100, 2, 10, 100, 2], 17),
            5 when species == 101 && seed == 0 => (48, "You hit the Cave Bear!", [100, 2, 2, 8], 20),
            5 when species == 101 && seed == 0x12345678 => (49, "The Cave Bear dodges your attack!", [100, 2, 10, 8, 8], 20),
            4 when species == 97 && seed == 0 => (46, "You hit the Manticore!", [100, 2, 2, 8, 8], 14),
            4 when species == 97 && seed == 0x12345678 => (47, "The Manticore avoids your blow.", [100, 2, 11, 8], 14),
            5 when species == 19 && conditionalDamageBonus == 3 => (21, "You strike the Huge Ogre a glancing blow.", [100, 2, 2, 11], 17),
            5 when species == 19 && conditionalHitBonus == 80 => (24, "You hit the Huge Ogre in the arm!", [100, 2, 2, 10], 17),
            4 when species == 93 && seed == 0 => (1, "You hit the Giant Rat!\nThe Giant Rat missed you!", [100, 2, 2, 100], 31),
            4 when species == 93 && seed == 0x12345678 => (2, "The Giant Rat dodges your attack!\nThe Giant Rat bites you!", [100, 2, 10, 100, 2], 31),
            4 when species == 106 && seed == 0 => (20, "You hit the Giant Scorpion!", [100, 2, 2, 8, 8, 8], 12),
            4 when species == 106 && seed == 0x12345678 => (21, "The Giant Scorpion dodges your attack!", [100, 2, 10, 8, 8, 8], 12),
            4 when species == 95 && seed == 0 => (21, "You hit the Carrion Creeper!", [100, 2, 2, 8, 8, 8], 23),
            4 when species == 95 && seed == 0x12345678 => (22, "The Carrion Creeper dodges your attack!", [100, 2, 10, 8, 8, 8], 23),
            4 when species == 104 && seed == 0 => (9, "You hit the Giant Red Ant!", [100, 2, 2, 8, 8, 8, 8, 8], 25),
            4 when species == 104 && seed == 0x12345678 => (10, "The Giant Red Ant dodges your attack!", [100, 2, 10, 8, 8, 8, 8], 25),
            4 when species == 31 && seed == 0 => (24, "You hit the Huge Lizard!", [100, 2, 2], 32),
            4 when species == 31 && seed == 0x12345678 => (25, "The Huge Lizard avoids your blow.", [100, 2, 12], 32),
            4 when species == 72 && seed == 0 => (11, "You hit the Skeleton!", [100, 2, 2], 27),
            4 when species == 72 && seed == 0x12345678 => (12, "The Skeleton parries your strike.", [100, 2, 16], 27),
            4 when species == 47 && seed == 0 => (21, "You hit the Young White Dragon!", [100, 2, 2], 26),
            4 when species == 47 && seed == 0x12345678 => (22, "The Young White Dragon laughs fiendishly at your futile attack.", [100, 2, 13], 26),
            5 => damageBase switch
            {
                3 when species == 19 && seed == 0xa2ed986c && strengthBonus == 32763 => (25, "You smite the Huge Ogre, driving it back a step.", [100, 2, 2, 10], 17),
                3 when species == 19 && seed == 0xa2ed986c => (21, "You strike the Huge Ogre a glancing blow.", [100, 2, 2, 11], 17),
                0 => ExpectedExistingCase(species, seed, strengthBonus),
                _ => throw new InvalidDataException("C2 generated player melee fixture has an unknown damage base.")
            },
            _ => throw new InvalidDataException("C2 generated player melee fixture has an unknown level, target or seed.")
        };
        (ushort Health, string Message, ushort[] Bounds, byte ObjectIndex) ExpectedExistingCase(byte targetSpecies, uint targetSeed, short targetStrength)
            => (targetSpecies, targetSeed, targetStrength) switch
            {
            (19, 0xa2ed986c, 0) => (24, "You smite the Huge Ogre, driving it back a step.", [100, 2, 2, 10], 17),
            (19, 0xa2ed986c, 2) => (22, "You smite the Huge Ogre, driving it back a step.", [100, 2, 2, 10], 17),
            (19, 0xa2ed986c, -2) => (25, "You smite the Huge Ogre, driving it back a step.", [100, 2, 2, 10], 17),
            (19, 0x12345678, 0) => (26, "The Huge Ogre ignores your puny attack.", [100, 2, 19], 17),
            (31, 0xa2ed986c, 0) => (21, "You smite the Huge Lizard, driving it back a step.", [100, 2, 2, 10], 20),
            (31, 0x12345678, 0) => (23, "The Huge Lizard avoids your blow.", [100, 2, 12], 20),
            (35, 0, 0) => (21, "You hit the Young Red Dragon!", [100, 2, 2], 9),
            (35, 0x5eedf00d, 0) => (22, "Your swing goes wide!", [100, 2, 13], 9),
            (53, 0, 0) => (23, "You hit the Young Green Dragon!", [100, 2, 2], 18),
            (53, 0x5eedf00d, 0) => (24, "Your swing goes wide!", [100, 2, 13], 18),
            (106, 0, 0) => (18, "You hit the Giant Scorpion!", [100, 2, 2], 22),
            (106, 0x12345678, 0) => (19, "The Giant Scorpion dodges your attack!", [100, 2, 10], 22),
            (83, 0, 0) => (48, "You hit the Shadow!", [100, 2, 2], 16),
            (83, 0x12345678, 0) => (49, "The Shadow ignores your puny attack.", [100, 2, 12], 16),
            (47, 0, 0) => (24, "You hit the Young White Dragon!", [100, 2, 2], 21),
            (47, 0x12345678, 0) => (25, "The Young White Dragon laughs fiendishly at your futile attack.", [100, 2, 13], 21),
            (12, 0, 0) => (9, "You hit the Goblin Fighter!", [100, 2, 2, 2], 11),
            (12, 0x12345678, 0) => (10, "The Goblin Fighter cowers under its shield, barely avoiding your blows.", [100, 2, 28, 2], 11),
            (3, 0, 0) => (40, "You hit the Evil Warrior!", [100, 2, 2, 2], 19),
            (3, 0x12345678, 0) => (41, "The Evil Warrior cowers under its shield, barely avoiding your blows.", [100, 2, 28, 2], 19),
                _ => throw new InvalidDataException("C2 generated player melee fixture has an unknown target or seed.")
            };
        ushort expectedHealth = expectedCase.Health;
        string expectedMessage = expectedCase.Message;
        ushort[] expectedBounds = expectedCase.Bounds;
        byte expectedObjectIndex = expectedCase.ObjectIndex;
        string[] nativeMessages = native.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        bool stepMessagesMatch = !native.TryGetProperty("stepStatusCalls", out JsonElement stepCalls) ||
            stepCalls.EnumerateArray().Select((step, index) => string.Join("\n",
                step.EnumerateArray().Select(call => call[1].GetString())) == (moveResults[index].Message ?? ""))
                .All(matches => matches);
        bool stateMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expected.AsSpan(0, 0x6000));
        // Native level-four narration rewrites Win16 message allocations; the managed session returns text, so compare its modeled actors.
        bool heapMatches = goblinRoute || level == 4 && species is 29 or 30 or 83 or 97 or 115 || level == 8 && species == 97
            ? Actors(expectedRecords).All(pair => allActual.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value)) &&
              Actors(allActual).All(pair => expectedRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value))
            : allActual.Count == expectedRecords.Count && expectedRecords.All(pair =>
                allActual.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        bool thiefItemTheft = trace.TryGetProperty("routeKind", out JsonElement thiefItemRoute) &&
            thiefItemRoute.GetString() is "level-four-thief-item-theft" or "level-four-thief-healing-potion-theft" or "level-four-thief-scroll-theft" or "level-four-thief-trap-potion-theft" or "level-four-thief-blindness-potion-theft" or "level-four-thief-kind7-item-theft";
        bool presentationShimMatches = !thiefItemTheft || native.TryGetProperty("presentationShims", out JsonElement shims) &&
            shims.GetArrayLength() == 1 && shims[0].GetProperty("segment").GetString() == "10d0" &&
            shims[0].GetProperty("offset").GetString() == "049e" && shims[0].GetProperty("operation").GetString() == "RETF";
        int expectedNativeReturn = level == 3 && species == 96 && seed == 0 ? 1 : 0;
        if (native.GetProperty("nativeReturn").GetInt32() != expectedNativeReturn || target.GetProperty("species").GetByte() != species ||
            target.GetProperty("objectIndex").GetByte() != expectedObjectIndex ||
            target.GetProperty("health").GetUInt16() != expectedHealth || actor[1] != species || ItemStore.Word(actor, 2) != expectedHealth ||
            !native.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetUInt16())
                .SequenceEqual(expectedBounds) || !nativeMessages.SequenceEqual(expectedMessage.Split('\n')) ||
            !stepMessagesMatch || moved.Moved || moved.Message != expectedMessage || !stateMatches || !heapMatches ||
            !presentationShimMatches)
        {
            string dataDiff = string.Join(',', session.World.Player.Data.AsSpan(0, 0x6000).ToArray()
                .Select((value, offset) => (value, offset)).Where(pair => pair.value != expected[pair.offset])
                .Take(12).Select(pair => $"{pair.offset:x}:{pair.value:x2}/{expected[pair.offset]:x2}"));
            string heapDiff = string.Join(',', expectedRecords.Where(pair =>
                    !allActual.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                .Take(5).Select(pair =>
                {
                    byte[] actual = allActual.GetValueOrDefault(pair.Key) ?? [];
                    string diff = string.Join(',', pair.Value.Select((value, offset) => (value, offset))
                        .Where(item => item.offset >= actual.Length || actual[item.offset] != item.value)
                        .Take(8).Select(item => $"{item.offset:x}:{(item.offset < actual.Length ? actual[item.offset] : (byte)0):x2}/{item.value:x2}"));
                    return $"{pair.Key:x4}[{diff}]";
                }));
            throw new InvalidDataException($"C2 generated player melee against species{species} seed 0x{seed:x8} differs: moved {moved.Moved}, message '{moved.Message}', data[{dataDiff}], heap[{heapDiff}], counts {allActual.Count}/{expectedRecords.Count}.");
        }
    }

    static void ReplayLevelSixRosterAttack(NeImage image, JsonElement trace)
    {
        JsonElement input = trace.GetProperty("input"), native = trace.GetProperty("output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            mapObjects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), mapObjects, handles);
        var items = new ItemStore(world, image);
        ushort actorHandle = native.GetProperty("target").GetProperty("actorHandle").GetUInt16();
        byte[] actor = items.Record(actorHandle);
        EpisodeTwoGeneratedMeleeResult result = EpisodeTwoGeneratedPlayerMeleeActions.Run(image, data, actor, items);
        byte[] expectedData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(native.GetProperty("allocations"));
        string[] messages = native.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        ushort[] bounds = native.GetProperty("randomCalls").EnumerateArray()
            .Select(call => call.GetProperty("bound").GetUInt16()).ToArray();
        Require(native.GetProperty("nativeReturn").GetInt32() == 0 && native.GetProperty("handlerCalls").GetArrayLength() == 0 &&
                result.AttackMessage == messages.Single() && !result.Killed &&
                actor.AsSpan().SequenceEqual(expectedRecords[actorHandle]) &&
                data.AsSpan(0x4fca, 4).SequenceEqual(expectedData.AsSpan(0x4fca, 4)) &&
                bounds.Length >= 3 && bounds[0] == 100 && bounds[1] == 2 &&
                expectedData[0x4fce] == data[0x4fce],
            $"C2 native level-six species{trace.GetProperty("targetSpecies").GetByte()} melee differs.");
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations)
    {
        var result = new Dictionary<ushort, byte[]>();
        foreach (JsonElement item in allocations.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16();
            byte[] bytes = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            Require(bytes.Length == item.GetProperty("length").GetInt32() && result.TryAdd(handle, bytes),
                "C2 generated player-melee fixture allocation is invalid.");
        }
        return result;
    }

    static Dictionary<ushort, byte[]> Actors(IReadOnlyDictionary<ushort, byte[]> records) => records
        .Where(pair => pair.Value.Length is 38 or 42 or 50 && ItemStore.Word(pair.Value, 28) == pair.Key)
        .ToDictionary(pair => pair.Key, pair => pair.Value);

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
